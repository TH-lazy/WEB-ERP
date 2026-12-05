using System.Reflection;
using System.Security.Claims;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Pricing;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrderService.Models;
using OrderService.Services;
using ProductService.Controllers;
using ProductService.Models;
using ProductService.Services;
using Xunit;

namespace ERP.UnitTests
{
    /// <summary>
    /// Bộ kiểm thử nghiệm thu Danh mục Sản phẩm Đa cửa hàng (V6.5):
    /// - Kiểm soát phạm vi Tổ chức & Chi nhánh (fail-closed)
    /// - Trùng mã giữa các tổ chức, ghi đè mã chi nhánh, tra cứu POS tất định (1 đích / chọn biến thể / báo lỗi xung đột)
    /// - Đa chế độ giá: cố định, theo cân, theo mét, quy cách đóng gói, vàng (trọng lượng, tuổi vàng, tiền công) & thu mua/thu đổi theo BuyPrice
    /// </summary>
    public class MultiStoreCatalogAcceptanceTests
    {
        private static readonly Guid OrgA = Guid.Parse("70000000-0000-0000-0000-000000000006");
        private static readonly Guid OrgB = Guid.Parse("70000000-0000-0000-0000-000000000008");

        private sealed class StaticHttpContextAccessor : IHttpContextAccessor
        {
            public HttpContext? HttpContext { get; set; }
            public StaticHttpContextAccessor(HttpContext ctx) => HttpContext = ctx;
        }

        private static CurrentUserContext BuildUser(
            string accountType,
            Guid? orgId,
            string? productScope = "TENANT",
            IEnumerable<string>? allowedBranches = null,
            IEnumerable<string>? perms = null)
        {
            var claims = new List<Claim>
            {
                new("sub", Guid.NewGuid().ToString()),
                new("account_type", accountType),
                new(ClaimTypes.Name, "tester")
            };
            if (orgId.HasValue) claims.Add(new Claim("org_id", orgId.Value.ToString()));
            if (!string.IsNullOrWhiteSpace(productScope)) claims.Add(new Claim("data_scope", $"PRODUCT:{productScope}"));
            if (allowedBranches != null)
            {
                foreach (var b in allowedBranches) claims.Add(new Claim("br_scope", b));
            }
            if (perms != null)
            {
                foreach (var p in perms) claims.Add(new Claim("perm", p));
            }

            var ctx = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, accountType == "ANONYMOUS" ? null : "Bearer"))
            };
            return new CurrentUserContext(new StaticHttpContextAccessor(ctx));
        }

        [Fact]
        public void MSC01_ScopeGuard_StaffCannotCrossOrganizationOrLookupWithoutOrg()
        {
            var staffOrgA = BuildUser("STAFF", OrgA, "TENANT");
            var tenantA = new TenantContext { OrganizationId = OrgA, AccountType = "STAFF" };

            // Truy cập đúng OrgA -> Hợp lệ
            var resolved = CatalogScopeGuard.ResolveAndAuthorize(tenantA, staffOrgA, OrgA, "BR-Q1", requireOrganization: true);
            Assert.Equal(OrgA, resolved.OrganizationId);
            Assert.Equal("BR-Q1", resolved.BranchCode);

            // Cố truyền OrganizationId = OrgB -> PHẢI CHẶN 403 Forbidden
            Assert.Throws<ForbiddenException>(() =>
                CatalogScopeGuard.ResolveAndAuthorize(tenantA, staffOrgA, OrgB, null, requireOrganization: true));

            // Staff không có org_id trong JWT -> PHẢI CHẶN 403 Forbidden
            var staffNoOrg = BuildUser("STAFF", null, "TENANT");
            Assert.Throws<ForbiddenException>(() =>
                CatalogScopeGuard.ResolveAndAuthorize(new TenantContext { AccountType = "STAFF" }, staffNoOrg, OrgA, null, requireOrganization: true));

            // Anonymous tra mã mà không có OrganizationId -> PHẢI CHẶN 400 BusinessException
            var anon = BuildUser("ANONYMOUS", null, null);
            Assert.Throws<BusinessException>(() =>
                CatalogScopeGuard.ResolveAndAuthorize(new TenantContext(), anon, null, null, requireOrganization: true));
        }

        [Fact]
        public void MSC02_ScopeGuard_BranchScopedStaffFailClosedAndBlocksOrgLevelMutations()
        {
            var tenantA = new TenantContext { OrganizationId = OrgA, AccountType = "STAFF" };

            // 1. Scope BRANCH nhưng chưa được gán chi nhánh nào -> Fail-Closed 403
            var branchEmptyStaff = BuildUser("STAFF", OrgA, "BRANCH", Array.Empty<string>());
            Assert.False(PermissionEvaluator.CanAccessBranch("BRANCH", Array.Empty<string>(), "BR-Q1"));
            Assert.Throws<ForbiddenException>(() =>
                CatalogScopeGuard.ResolveAndAuthorize(tenantA, branchEmptyStaff, OrgA, "BR-Q1", requireOrganization: true));

            // 2. Scope BRANCH chỉ có BR-Q1 -> truy cập BR-Q3 phải bị chặn 403
            var branchQ1Staff = BuildUser("STAFF", OrgA, "BRANCH", new[] { "BR-Q1" });
            Assert.True(PermissionEvaluator.CanAccessBranch("BRANCH", new[] { "BR-Q1" }, "br-q1"));
            Assert.False(PermissionEvaluator.CanAccessBranch("BRANCH", new[] { "BR-Q1" }, "BR-Q3"));
            Assert.Throws<ForbiddenException>(() =>
                CatalogScopeGuard.ResolveAndAuthorize(tenantA, branchQ1Staff, OrgA, "BR-Q3", requireOrganization: true));

            // 3. Scope BRANCH không được phép sửa danh mục chung cấp tổ chức (isOrgLevelMutation = true, branchCode = null)
            Assert.Throws<ForbiddenException>(() =>
                CatalogScopeGuard.ResolveAndAuthorize(tenantA, branchQ1Staff, OrgA, null, requireOrganization: true, isOrgLevelMutation: true));

            // 4. Scope BRANCH thao tác đúng chi nhánh BR-Q1 -> Hợp lệ
            var okScope = CatalogScopeGuard.ResolveAndAuthorize(tenantA, branchQ1Staff, OrgA, "br-q1", requireOrganization: true, requireExplicitBranch: true);
            Assert.Equal("BR-Q1", okScope.BranchCode);
        }

        [Fact]
        public void MSC03_PosLookup_BranchOverrideTakesPrecedenceOverOrgSharedCode_NT1C()
        {
            var prodOrg = Guid.NewGuid();
            var varOrg = Guid.NewGuid();
            var prodBranch = Guid.NewGuid();
            var varBranch = Guid.NewGuid();

            var candidates = new List<CatalogLookupCandidate>
            {
                new()
                {
                    MatchedScope = "ORGANIZATION", CodeType = "SKU", TargetType = "VARIANT",
                    OrganizationId = OrgA, ProductId = prodOrg, ProductCode = "NT1C", ProductName = "Nhẫn trơn 1 chỉ 9999 (Chung)",
                    VariantId = varOrg, VariantCode = "NT1C", VariantName = "Nhẫn trơn 1 chỉ 9999", SkuCode = "NT1C",
                    CurrentPrice = 8_540_000m, BuyPrice = 8_220_000m, ProductIsSellable = true, IsSellable = true
                },
                new()
                {
                    MatchedScope = "BRANCH", BranchCode = "BR-Q1", CodeType = "SKU", TargetType = "VARIANT", OverridesOrgCode = true,
                    OrganizationId = OrgA, ProductId = prodBranch, ProductCode = "NT1C-Q1", ProductName = "Nhẫn trơn 1 chỉ phiên bản riêng Q1",
                    VariantId = varBranch, VariantCode = "NT1C-Q1", VariantName = "Nhẫn trơn 1 chỉ VIP Q1", SkuCode = "NT1C",
                    CurrentPrice = 8_790_000m, BuyPrice = 8_300_000m, ProductIsSellable = true, IsSellable = true
                }
            };

            // Tại BR-Q1 -> POS PHẢI ưu tiên mã chi nhánh
            var hitBranch = ProductCatalogService.ResolveLookupCandidates("NT1C", "BR-Q1", candidates, Array.Empty<CatalogLookupVariantOption>(), Array.Empty<UnitConversionEdge>());
            Assert.Equal("RESOLVED_VARIANT", hitBranch.ResolutionStatus);
            Assert.False(hitBranch.RequiresVariantSelection);
            Assert.Equal("BRANCH", hitBranch.MatchedScope);
            Assert.True(hitBranch.OverridesOrgCode);
            Assert.Equal(prodBranch, hitBranch.ProductId);
            Assert.Equal(varBranch, hitBranch.VariantId);
            Assert.Equal(8_790_000m, hitBranch.CurrentPrice);

            // Tại BR-Q3 (không có bản ghi nhánh) -> fallback mã chung cấp tổ chức
            var orgOnly = candidates.Where(c => c.MatchedScope == "ORGANIZATION").ToList();
            var hitOrg = ProductCatalogService.ResolveLookupCandidates("NT1C", "BR-Q3", orgOnly, Array.Empty<CatalogLookupVariantOption>(), Array.Empty<UnitConversionEdge>());
            Assert.Equal("ORGANIZATION", hitOrg.MatchedScope);
            Assert.Equal(prodOrg, hitOrg.ProductId);
            Assert.Equal(varOrg, hitOrg.VariantId);
        }

        [Fact]
        public void MSC04_PosLookup_MultiVariantProductRequiresVariantSelection()
        {
            var prodId = Guid.NewGuid();
            var candidates = new List<CatalogLookupCandidate>
            {
                new()
                {
                    MatchedScope = "ORGANIZATION", CodeType = "PRODUCT_CODE", TargetType = "PRODUCT",
                    OrganizationId = OrgA, ProductId = prodId, ProductCode = "NT1C-MV", ProductName = "Nhẫn trơn 1 chỉ nhiều ni",
                    HasVariant = true, ProductIsSellable = true, IsSellable = true
                }
            };
            var variants = new List<CatalogLookupVariantOption>
            {
                new() { VariantId = Guid.NewGuid(), ProductId = prodId, VariantCode = "NT1C-NI12", VariantName = "Ni 12", SkuCode = "NT1C-NI12", CurrentPrice = 8_540_000m, IsSellable = true },
                new() { VariantId = Guid.NewGuid(), ProductId = prodId, VariantCode = "NT1C-NI14", VariantName = "Ni 14", SkuCode = "NT1C-NI14", CurrentPrice = 8_560_000m, IsSellable = true }
            };

            var res = ProductCatalogService.ResolveLookupCandidates("NT1C-MV", "BR-Q1", candidates, variants, Array.Empty<UnitConversionEdge>());
            Assert.Equal("REQUIRES_VARIANT_SELECTION", res.ResolutionStatus);
            Assert.True(res.RequiresVariantSelection);
            Assert.Null(res.VariantId);
            Assert.Equal(2, res.Variants.Count);
        }

        [Fact]
        public void MSC05_PosLookup_ConflictingTargetsMustThrowAmbiguousCodeError()
        {
            var conflictProducts = new List<CatalogLookupCandidate>
            {
                new() { MatchedScope = "ORGANIZATION", TargetType = "PRODUCT", OrganizationId = OrgA, ProductId = Guid.NewGuid(), ProductCode = "P1", ProductName = "SP 1" },
                new() { MatchedScope = "ORGANIZATION", TargetType = "PRODUCT", OrganizationId = OrgA, ProductId = Guid.NewGuid(), ProductCode = "P2", ProductName = "SP 2" }
            };

            var ex1 = Assert.Throws<BusinessException>(() =>
                ProductCatalogService.ResolveLookupCandidates("NT1C", null, conflictProducts, Array.Empty<CatalogLookupVariantOption>(), Array.Empty<UnitConversionEdge>()));
            Assert.Equal(ErrorCodes.AmbiguousCode, ex1.ErrorCode);

            var sharedProd = Guid.NewGuid();
            var conflictVariants = new List<CatalogLookupCandidate>
            {
                new() { MatchedScope = "ORGANIZATION", TargetType = "VARIANT", OrganizationId = OrgA, ProductId = sharedProd, ProductCode = "P1", ProductName = "SP 1", VariantId = Guid.NewGuid(), VariantCode = "V1", VariantName = "Biến thể 1" },
                new() { MatchedScope = "ORGANIZATION", TargetType = "VARIANT", OrganizationId = OrgA, ProductId = sharedProd, ProductCode = "P1", ProductName = "SP 1", VariantId = Guid.NewGuid(), VariantCode = "V2", VariantName = "Biến thể 2" }
            };

            var ex2 = Assert.Throws<BusinessException>(() =>
                ProductCatalogService.ResolveLookupCandidates("NT1C", null, conflictVariants, Array.Empty<CatalogLookupVariantOption>(), Array.Empty<UnitConversionEdge>()));
            Assert.Equal(ErrorCodes.AmbiguousCode, ex2.ErrorCode);
        }

        [Fact]
        public void MSC06_PricingEngine_SupportsFixedWeightLengthAndPackagingUom()
        {
            // 1. Hàng giá cố định (FIXED)
            var fixedRes = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "FIXED",
                ItemName = "Chuột không dây",
                UnitCode = "PCS",
                Weight = 3m,
                UnitPrice = 250_000m,
                TaxRate = 0.10m
            });
            Assert.Equal(750_000m, fixedRes.TaxableAmount);
            Assert.Equal(825_000m, fixedRes.GrandTotal);

            // 2. Hàng theo cân (WEIGHT_BASED)
            var weightRes = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "WEIGHT_BASED",
                ItemName = "Thịt ba rọi",
                UnitCode = "KG",
                Weight = 1.35m,
                UnitPrice = 168_000m,
                PrepFee = 15_000m,
                TaxRate = 0.08m
            });
            // 1.35 * 168,000 = 226,800 + 15,000 = 241,800; VAT 8% = 19,344 => 261,144
            Assert.Equal(226_800m, weightRes.BaseMaterialAmount);
            Assert.Equal(241_800m, weightRes.TaxableAmount);
            Assert.Equal(261_144m, weightRes.GrandTotal);

            // 3. Hàng theo mét (LENGTH_BASED)
            var lengthRes = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "LENGTH_BASED",
                ItemName = "Dây điện Cadivi 2x2.5",
                UnitCode = "M",
                Weight = 12.5m,
                UnitPrice = 42_000m,
                PrepFee = 20_000m,
                TaxRate = 0.10m
            });
            // 12.5 * 42,000 = 525,000 + 20,000 = 545,000; VAT 10% = 54,500 => 599,500
            Assert.Equal(525_000m, lengthRes.BaseMaterialAmount);
            Assert.Equal(599_500m, lengthRes.GrandTotal);

            // 4. Hàng theo quy cách đóng gói (PACKAGING_UOM): 2 CARTON = 48 CAN
            var packRes = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "PACKAGING_UOM",
                ItemName = "Bia Tiger Thùng 24 Lon",
                UnitCode = "CARTON",
                BaseUnitCode = "CAN",
                ConversionFactor = 24m,
                Weight = 2m,
                UnitPrice = 385_000m,
                TaxRate = 0.10m
            });
            Assert.Equal(48m, packRes.BaseQuantity);
            Assert.Equal("CAN", packRes.BaseUnitCode);
            Assert.Equal(770_000m, packRes.TaxableAmount);
            Assert.Equal(847_000m, packRes.GrandTotal);
        }

        [Fact]
        public void MSC07_PricingEngine_GoldPurityLabor_BuybackAndTradeInByBuyPrice()
        {
            // Vàng 18K (tuổi 75%) quy đổi từ giá nền 24K (8,400,000/chỉ) + công 450,000đ
            var gold18k = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "JEWELRY_GOLD_CRAFT",
                ItemName = "Nhẫn Vàng 18K",
                UnitCode = "CHI",
                Weight = 2.0m,
                UnitPrice = 8_400_000m,
                GoldPurityPercent = 75m,
                GoldAgeLabel = "18K (750)",
                ApplyPurityFactor = true,
                LaborFee = 450_000m,
                TaxRate = 0m
            });
            // EffectiveUnitPrice = 6,300,000; 2 * 6,300,000 = 12,600,000 + 450,000 = 13,050,000
            Assert.Equal(6_300_000m, gold18k.EffectiveUnitPrice);
            Assert.Equal(13_050_000m, gold18k.GrandTotal);

            // Thu mua NT1C (1 chỉ 9999) theo BuyPrice = 8,220,000đ
            var buyback = FormulaPricingEngine.CalculateBuyback(new FormulaPricingEngine.BuybackInput
            {
                ItemName = "NT1C Nhẫn trơn 1 chỉ 9999",
                UnitCode = "CHI",
                Weight = 1.0m,
                BuyPrice = 8_220_000m,
                GoldPurityPercent = 99.99m,
                GoldAgeLabel = "24K (9999)"
            });
            Assert.Equal(8_220_000m, buyback.NetBuybackAmount);

            // Thu đổi: Khách mua mới 2 chỉ (13,050,000đ) và đổi 1 chỉ cũ (8,220,000đ) -> Khách bù 4,830,000đ
            var tradeIn = FormulaPricingEngine.CalculateTradeIn(
                new FormulaPricingEngine.CalculationInput
                {
                    FormulaType = "JEWELRY_GOLD_CRAFT",
                    ItemName = "Nhẫn Vàng 18K 2 chỉ",
                    UnitCode = "CHI",
                    Weight = 2.0m,
                    UnitPrice = 8_400_000m,
                    GoldPurityPercent = 75m,
                    GoldAgeLabel = "18K (750)",
                    ApplyPurityFactor = true,
                    LaborFee = 450_000m
                },
                new FormulaPricingEngine.BuybackInput
                {
                    ItemName = "NT1C Nhẫn trơn cũ 1 chỉ",
                    UnitCode = "CHI",
                    Weight = 1.0m,
                    BuyPrice = 8_220_000m,
                    GoldPurityPercent = 99.99m,
                    GoldAgeLabel = "24K (9999)"
                });
            Assert.Equal(4_830_000m, tradeIn.NetSettlementAmount);
            Assert.Equal("CUSTOMER_PAYS", tradeIn.SettlementDirection);

            // Thu đổi ngược: món mới rẻ hơn món cũ -> cửa hàng chi trả chênh lệch
            var reverseTradeIn = FormulaPricingEngine.CalculateTradeIn(
                new FormulaPricingEngine.CalculationInput
                {
                    FormulaType = "JEWELRY_GOLD_CRAFT",
                    ItemName = "Nhẫn 0.5 chỉ",
                    UnitCode = "CHI",
                    Weight = 0.5m,
                    UnitPrice = 8_390_000m,
                    LaborFee = 100_000m
                },
                new FormulaPricingEngine.BuybackInput
                {
                    ItemName = "NT1C 1 chỉ cũ",
                    UnitCode = "CHI",
                    Weight = 1.0m,
                    BuyPrice = 8_220_000m
                });
            Assert.True(reverseTradeIn.NetSettlementAmount < 0);
            Assert.Equal("STORE_PAYS", reverseTradeIn.SettlementDirection);
        }

        [Fact]
        public void MSC08_OrderDomainRules_TradeInAndBuybackIsolateVoucherProrationAndTax()
        {
            var lines = new List<CreateOrderLineRequest>
            {
                new()
                {
                    LineType = "SALE",
                    ProductRef = Guid.NewGuid(),
                    VariantRef = Guid.NewGuid(),
                    SkuCode = "NT2C-NEW",
                    UnitCodeSnapshot = "CHI",
                    Qty = 2m,
                    UnitPrice = 8_500_000m,
                    TaxRate = 0m
                },
                new()
                {
                    LineType = "BUYBACK",
                    ProductRef = Guid.NewGuid(),
                    VariantRef = Guid.NewGuid(),
                    SkuCode = "NT1C",
                    UnitCodeSnapshot = "CHI",
                    Qty = 1m,
                    UnitPrice = 8_220_000m,
                    TaxRate = 10m // Dòng BUYBACK luôn không chịu VAT bán hàng và không chia voucher
                }
            };

            Assert.Equal("TRADE_IN", OrderDomainRules.ResolveTransactionType(null, lines));
            var computed = OrderDomainRules.ComputeLinesWithProration(lines, "WH-JEW", 200_000m);

            var saleLine = computed.Single(l => !l.IsBuyback);
            var buybackLine = computed.Single(l => l.IsBuyback);

            Assert.Equal(200_000m, saleLine.AllocatedOrderDiscount);
            Assert.Equal(16_800_000m, saleLine.NetLineTotal);
            Assert.Equal(0m, buybackLine.AllocatedOrderDiscount);
            Assert.Equal(0m, buybackLine.TaxAmount);
            Assert.Equal(8_220_000m, buybackLine.NetLineTotal);
        }

        [Fact]
        public void MSC09_MultiStoreCatalogEndpoints_EnforceStrictAuthorizationPolicies()
        {
            foreach (var (methodName, expectedPolicy) in new[]
            {
                (nameof(ProductsController.UpsertBranchVariantCatalog), "product.products.update"),
                (nameof(ProductsController.GetBranchCatalog), "product.products.view"),
                (nameof(ProductsController.ListCatalogCodes), "product.products.view"),
                (nameof(ProductsController.AssignCatalogCode), "product.products.update"),
                (nameof(ProductsController.RetireCatalogCode), "product.products.update")
            })
            {
                var method = typeof(ProductsController).GetMethod(methodName)!;
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                var auth = method.GetCustomAttribute<AuthorizeAttribute>();
                Assert.NotNull(auth);
                Assert.Equal(expectedPolicy, auth!.Policy);
            }
        }
    }
}
