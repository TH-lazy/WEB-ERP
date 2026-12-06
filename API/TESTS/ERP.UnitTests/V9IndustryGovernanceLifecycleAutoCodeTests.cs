using System.Collections.Generic;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Pricing;
using ERP.BuildingBlocks.Validation;
using ProductService.Services;
using Xunit;

namespace ERP.UnitTests
{
    /// <summary>
    /// Unit tests cho ERP ELITE V9.0 (ERP-SPEC-003 v1.1.0 + OBS-V8-001):
    /// - ValidateOptionalCode hỗ trợ Auto-Code khi bỏ trống và vẫn chặn định dạng sai khi nhập tay.
    /// - OBS-V8-001: Chuẩn hóa ngưỡng VAT <= 0.30 để thuế suất 1% không bị nhân 100 thành 100%.
    /// - Kiểm chứng tính nhất quán định dạng mã ngắn Auto-Code (SP-, DM-, KH-, NCC-, KHO-, CT-, BG-).
    /// </summary>
    public class V9IndustryGovernanceLifecycleAutoCodeTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void V9_01_ValidateOptionalCode_EmptyReturnsEmptyForAutoCode(string? raw)
        {
            var result = MasterDataValidator.ValidateOptionalCode(raw, "Mã sản phẩm");
            Assert.Equal(string.Empty, result);
        }

        [Theory]
        [InlineData("sp-000001", "SP-000001")]
        [InlineData("  kh-000042  ", "KH-000042")]
        [InlineData("ncc_001", "NCC_001")]
        public void V9_02_ValidateOptionalCode_NormalizesValidManualCode(string raw, string expected)
        {
            var result = MasterDataValidator.ValidateOptionalCode(raw, "Mã chứng từ");
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("SP 001")]
        [InlineData("SẢN-PHẨM")]
        [InlineData("A")]
        [InlineData("-BAD")]
        public void V9_03_ValidateOptionalCode_RejectsInvalidManualCode(string invalid)
        {
            Assert.Throws<BusinessException>(() => MasterDataValidator.ValidateOptionalCode(invalid, "Mã sản phẩm"));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(0.08, 0.08)]
        [InlineData(0.10, 0.10)]
        [InlineData(1.0, 0.01)]   // OBS-V8-001: 1% VAT stays 1% (0.01 decimal), NOT 100%!
        [InlineData(8.0, 0.08)]
        [InlineData(10.0, 0.10)]
        public void V9_04_FormulaPricingEngine_NormalizeTaxRate_HandlesOnePercentAndLegacyDecimal(decimal input, decimal expectedDecimal)
        {
            var actual = FormulaPricingEngine.NormalizeTaxRateToDecimal(input);
            Assert.Equal(expectedDecimal, actual);
        }

        [Fact]
        public void V9_05_FormulaPricingEngine_FixedUnitPrice_WithOnePercentVat_ComputesExactTotal()
        {
            var res = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                CalculationMode = "FIXED_UNIT_PRICE",
                Weight = 2m,
                UnitCode = "PCS",
                UnitPrice = 1_000_000m,
                TaxRate = 1m, // 1% VAT
            });

            Assert.Equal(2_000_000m, res.TaxableAmount);
            Assert.Equal(20_000m, res.TaxAmount);
            Assert.Equal(2_020_000m, res.GrandTotal);
        }

        [Theory]
        [InlineData("SP", 6, 1, "SP-000001")]
        [InlineData("DM", 5, 12, "DM-00012")]
        [InlineData("KH", 6, 999, "KH-000999")]
        [InlineData("NCC", 5, 7, "NCC-00007")]
        [InlineData("KHO", 3, 5, "KHO-005")]
        [InlineData("CT", 4, 3, "CT-0003")]
        [InlineData("BG", 4, 15, "BG-0015")]
        public void V9_06_ShortAutoCodeFormat_MatchesApprovedPrefixAndPadding(string prefix, int pad, long seq, string expected)
        {
            var formatted = $"{prefix}-{seq.ToString().PadLeft(pad, '0')}";
            Assert.Equal(expected, formatted);
            Assert.Equal(expected, MasterDataValidator.ValidateCode(formatted, "AutoCode"));
        }

        [Theory]
        [InlineData(false, false, false, true)]  // DEF-V9-001: Anonymous requesting ForStorefront=false MUST be forced true
        [InlineData(false, false, true, true)]
        [InlineData(true, false, false, true)]   // Authenticated WITHOUT product.products.view MUST be forced true
        [InlineData(true, false, true, true)]
        [InlineData(true, true, false, false)]   // Authorized staff WITH product.products.view may query internal catalog
        [InlineData(true, true, true, true)]
        public void V9_07_StorefrontVisibilityGuard_EnforcesFailClosedForAnonymousAndUnauthorizedCallers(
            bool isAuthenticated,
            bool hasProductViewPermission,
            bool requestedForStorefront,
            bool expectedEnforced)
        {
            var actual = StorefrontVisibilityGuard.ShouldEnforceStorefrontFilter(
                isAuthenticated,
                hasProductViewPermission,
                requestedForStorefront);
            Assert.Equal(expectedEnforced, actual);
        }

        [Theory]
        [InlineData("ACTIVE", "PUBLISHED", true, true)]
        [InlineData("INCOMING_HOLD", "COMING_SOON", true, true)]
        [InlineData("ACTIVE", "COMING_SOON", true, true)]
        [InlineData("DRAFT", "HIDDEN", true, false)]
        [InlineData("DRAFT", "PUBLISHED", true, false)]
        [InlineData("ACTIVE", "HIDDEN", true, false)]
        [InlineData("ACTIVE", "POS_ONLY", true, false)]
        [InlineData("INCOMING_HOLD", "HIDDEN", true, false)]
        [InlineData("SUSPENDED", "PUBLISHED", true, false)]
        [InlineData("SUSPENDED", "HIDDEN", true, false)]
        [InlineData("DISCONTINUED", "PUBLISHED", true, false)]
        [InlineData("DISCONTINUED", "HIDDEN", true, false)]
        [InlineData("ACTIVE", "PUBLISHED", false, false)]
        [InlineData(null, null, true, false)]
        public void V9_08_StorefrontVisibilityGuard_FiltersLifecycleAndVisibilityMatrix(
            string? lifecycleStatus,
            string? storefrontVisibility,
            bool isActive,
            bool expectedVisible)
        {
            var actual = StorefrontVisibilityGuard.IsProductVisibleOnStorefront(
                lifecycleStatus,
                storefrontVisibility,
                isActive);
            Assert.Equal(expectedVisible, actual);
        }

        [Fact]
        public void V9_09_StorefrontVisibilityGuard_DynamicPayload_IsFailClosed()
        {
            Assert.False(StorefrontVisibilityGuard.IsDynamicProductVisibleOnStorefront(null));
            Assert.False(StorefrontVisibilityGuard.IsDynamicProductVisibleOnStorefront(new Dictionary<string, object>()));

            var published = new Dictionary<string, object>
            {
                ["LifecycleStatus"] = "ACTIVE",
                ["StorefrontVisibility"] = "PUBLISHED",
                ["IsActive"] = true
            };
            Assert.True(StorefrontVisibilityGuard.IsDynamicProductVisibleOnStorefront(published));

            var comingSoon = new Dictionary<string, object>
            {
                ["lifecycleStatus"] = "INCOMING_HOLD",
                ["storefrontVisibility"] = "COMING_SOON",
                ["isActive"] = 1
            };
            Assert.True(StorefrontVisibilityGuard.IsDynamicProductVisibleOnStorefront(comingSoon));

            var posOnly = new Dictionary<string, object>
            {
                ["LifecycleStatus"] = "ACTIVE",
                ["StorefrontVisibility"] = "POS_ONLY",
                ["IsActive"] = true
            };
            Assert.False(StorefrontVisibilityGuard.IsDynamicProductVisibleOnStorefront(posOnly));

            var draft = new Dictionary<string, object>
            {
                ["LifecycleStatus"] = "DRAFT",
                ["StorefrontVisibility"] = "HIDDEN",
                ["IsActive"] = true
            };
            Assert.False(StorefrontVisibilityGuard.IsDynamicProductVisibleOnStorefront(draft));
        }
    }
}
