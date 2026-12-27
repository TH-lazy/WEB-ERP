using System.Reflection;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Validation;
using InventoryService.Controllers;
using Microsoft.AspNetCore.Authorization;
using ProductService.Controllers;
using Xunit;

namespace ERP.UnitTests
{
    public class ProductModuleUpgradeTests
    {
        [Theory]
        [InlineData("https://cdn.example.com/pc-storm-1.jpg")]
        [InlineData("http://localhost:5173/assets/ring-14k.png")]
        [InlineData("/uploads/products/img-01.webp")]
        public void PM01_ValidateSafeMediaUrl_AcceptsSafeHttpHttpsAndRelativePaths(string url)
        {
            var actual = ProductProfileValidator.ValidateSafeMediaUrl(url);
            Assert.Equal(url.Trim(), actual);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("javascript:alert(1)")]
        [InlineData("data:text/html,<script>alert(1)</script>")]
        [InlineData("vbscript:msgbox(1)")]
        [InlineData("//evil.example.com/tracker.png")]
        [InlineData("https://example.com/bad\nurl.png")]
        public void PM02_ValidateSafeMediaUrl_RejectsUnsafeSchemesAndXssPayloads(string unsafeUrl)
        {
            Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateSafeMediaUrl(unsafeUrl));
        }

        [Fact]
        public void PM03_ValidateAndNormalizeSpecificationsJson_SupportsLegacyFlatAndRichProfileV2()
        {
            var legacyFlat = """{"cpu":"Intel Core i3-12100F","ram":"16GB DDR4"}""";
            Assert.Equal(legacyFlat, ProductProfileValidator.ValidateAndNormalizeSpecificationsJson(legacyFlat));

            var richV2 = """
            {
              "cpu": "Intel Core i3-12100F",
              "_richProfile": {
                "version": 2,
                "galleryImages": [
                  { "url": "https://cdn.example.com/front.jpg", "tag": "PRIMARY" },
                  { "url": "/assets/inside.jpg", "tag": "CLOSEUP" }
                ],
                "richBlocks": [
                  { "type": "heading", "title": "Đánh giá chi tiết PC Storm" },
                  { "type": "image_text", "title": "Tản nhiệt", "body": "Mát mẻ", "imageUrl": "https://cdn.example.com/cooling.jpg" },
                  { "type": "gallery_grid", "images": [{ "url": "https://cdn.example.com/g1.jpg" }] }
                ]
              }
            }
            """;

            var normalized = ProductProfileValidator.ValidateAndNormalizeSpecificationsJson(richV2);
            Assert.NotNull(normalized);
            Assert.Contains("_richProfile", normalized);
        }

        [Fact]
        public void PM04_ValidateAndNormalizeSpecificationsJson_RejectsInvalidBlockTypesAndMaliciousImageUrls()
        {
            var badBlockType = """{"_richProfile":{"richBlocks":[{"type":"raw_html","body":"<script>x</script>"}]}}""";
            Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateAndNormalizeSpecificationsJson(badBlockType));

            var badGalleryUrl = """{"_richProfile":{"galleryImages":[{"url":"javascript:alert(1)"}]}}""";
            Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateAndNormalizeSpecificationsJson(badGalleryUrl));

            var badInlineImg = """{"_richProfile":{"richBlocks":[{"type":"image","imageUrl":"data:text/html,xss"}]}}""";
            Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateAndNormalizeSpecificationsJson(badInlineImg));
        }

        [Fact]
        public void PM05_ValidateStorefrontConfigJson_ValidatesPresetAndBlocksSensitiveInternalFields()
        {
            var validCfg = """
            {
              "layoutPreset": "TECH_SHOWCASE",
              "publicSpecKeys": ["cpu", "ram", "gpu"],
              "sections": { "showRepeatingTables": true, "showRichDescription": true }
            }
            """;
            var clean = ProductProfileValidator.ValidateStorefrontConfigJson(validCfg, out var preset);
            Assert.Equal("TECH_SHOWCASE", preset);
            Assert.NotEmpty(clean);

            var invalidPreset = """{"layoutPreset":"UNKNOWN_LAYOUT"}""";
            Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateStorefrontConfigJson(invalidPreset, out _));

            foreach (var forbiddenKey in new[] { "warehouseLocation", "locationCode", "binCode", "costPrice", "avgCost" })
            {
                var leakingCfg = $"{{\"layoutPreset\":\"MARKETPLACE_FULL\",\"publicSpecKeys\":[\"cpu\",\"{forbiddenKey}\"]}}";
                Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateStorefrontConfigJson(leakingCfg, out _));
            }
        }

        [Theory]
        [InlineData("khu-a-ke01-t2", "Khu A Kệ 01 Tầng 2", "shelf", "KHU-A-KE01-T2", "SHELF")]
        [InlineData("ket-01-nhan", "Két 01 Khay Nhẫn", "VAULT", "KET-01-NHAN", "VAULT")]
        public void PM06_ValidateStorageLocation_NormalizesValidLocationAndType(
            string rawCode, string name, string rawType, string expectedCode, string expectedType)
        {
            var (code, type) = ProductProfileValidator.ValidateStorageLocation(rawCode, name, rawType);
            Assert.Equal(expectedCode, code);
            Assert.Equal(expectedType, type);
        }

        [Fact]
        public void PM07_ValidateStorageLocation_RejectsInvalidCodeOrType()
        {
            Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateStorageLocation("KE CÓ DẤU", "Kệ A", "SHELF"));
            Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateStorageLocation("KE-01", "", "SHELF"));
            Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateStorageLocation("KE-01", "Kệ A", "INVALID_TYPE"));
        }

        [Fact]
        public void PM08_NewProductAndInventoryEndpoints_EnforceProperAuthorizationPolicies()
        {
            // Storefront public reads remain AllowAnonymous
            var getImagesAuth = typeof(ProductsController).GetMethod(nameof(ProductsController.GetImages))!
                .GetCustomAttribute<AllowAnonymousAttribute>();
            var getStorefrontCfgAuth = typeof(ProductsController).GetMethod(nameof(ProductsController.GetStorefrontConfig))!
                .GetCustomAttribute<AllowAnonymousAttribute>();
            Assert.NotNull(getImagesAuth);
            Assert.NotNull(getStorefrontCfgAuth);

            // Mutations on product images & storefront config require product.products.update
            foreach (var methodName in new[]
            {
                nameof(ProductsController.AddImage),
                nameof(ProductsController.ReorderImages),
                nameof(ProductsController.DeleteImage),
                nameof(ProductsController.UpsertStorefrontConfig)
            })
            {
                var attr = typeof(ProductsController).GetMethod(methodName)!.GetCustomAttribute<AuthorizeAttribute>();
                Assert.NotNull(attr);
                Assert.Equal("product.products.update", attr!.Policy);
            }

            // Internal warehouse bin/location endpoints NEVER AllowAnonymous (must require inventory.stock.view / adjust)
            foreach (var (methodName, expectedPolicy) in new[]
            {
                (nameof(InventoryBalanceController.GetStorageLocations), "inventory.stock.view"),
                (nameof(InventoryBalanceController.GetProductLocations), "inventory.stock.view"),
                (nameof(InventoryBalanceController.GetVariantLocations), "inventory.stock.view"),
                (nameof(InventoryBalanceController.UpsertStorageLocation), "inventory.stock.adjust"),
                (nameof(InventoryBalanceController.AssignStockLocation), "inventory.stock.adjust")
            })
            {
                var method = typeof(InventoryBalanceController).GetMethod(methodName)!;
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                var auth = method.GetCustomAttribute<AuthorizeAttribute>();
                Assert.NotNull(auth);
                Assert.Equal(expectedPolicy, auth!.Policy);
            }
        }

        [Fact]
        [Trait("Category", "PrivateSql")]
        public void PM09_SqlMigrationScript_EnforcesSqlcmdSetOptionsStockUnitIsolationAndEncumberedQtyGuards()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            string? repoRoot = null;
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
                {
                    repoRoot = dir.FullName;
                    break;
                }
                dir = dir.Parent;
            }
            Assert.NotNull(repoRoot);

            var sqlPath = Path.Combine(repoRoot!, "docs", "database", "migrations", "20261202_ProductModuleUpgrade_Idempotent.sql");
            Assert.True(File.Exists(sqlPath), $"Không tìm thấy script migration tại {sqlPath}");
            var sql = File.ReadAllText(sqlPath);

            // HIGH-1: Tương thích sqlcmd mặc định (không cần cờ -I)
            Assert.Contains("SET ANSI_NULLS ON;", sql);
            Assert.Contains("SET QUOTED_IDENTIFIER ON;", sql);

            // HIGH-2: Tách biệt tuyệt đối theo StockUnitRef, khớp UX_InventoryBalances_Key
            Assert.Contains("@StockUnitRef     UNIQUEIDENTIFIER = NULL", sql);
            Assert.Contains("AND StockUnitRef = @RowStockUnitRef;", sql);

            // HIGH-3: Kiểm tra đầy đủ QtyAllocated, QtyBlocked và tồn khả dụng
            Assert.Contains("AND @QtyAllocated = 0", sql);
            Assert.Contains("AND @QtyBlocked = 0", sql);
            Assert.Contains("QtyOnHand - QtyReserved - QtyAllocated - QtyBlocked", sql);

            // MEDIUM-1/2/3/4: Không trùng IX_cat_ProductImages_Product_Order, ISJSON guard, ParentLocationId guard, MWAC AvgCost
            Assert.Contains("N'IX_cat_ProductImages_Product_Order'", sql);
            Assert.Contains("ISJSON(@OrderedIdsJson)", sql);
            Assert.Contains("ISJSON(@ConfigJson)", sql);
            Assert.Contains("ParentLocationId", sql);
            Assert.Contains("((QtyOnHand * AvgCost) + (@ActualMoveQty * @AvgCost))", sql);
        }

        [Fact]
        public void PM10_InventoryLocationContracts_ExposeStockUnitAndEncumberedQuantities()
        {
            var reqProps = typeof(InventoryService.Models.AssignStockLocationRequest).GetProperties();
            Assert.Contains(reqProps, p => p.Name == "StockUnitRef" && p.PropertyType == typeof(Guid?));

            var resProps = typeof(InventoryService.Models.AssignStockLocationResult).GetProperties();
            Assert.Contains(resProps, p => p.Name == "StockUnitRef" && p.PropertyType == typeof(Guid));

            var locProps = typeof(InventoryService.Models.ProductWarehouseLocationDto).GetProperties();
            Assert.Contains(locProps, p => p.Name == "StockUnitRef" && p.PropertyType == typeof(Guid));
            Assert.Contains(locProps, p => p.Name == "QtyAllocated" && p.PropertyType == typeof(decimal));
            Assert.Contains(locProps, p => p.Name == "QtyBlocked" && p.PropertyType == typeof(decimal));
        }
    }
}
