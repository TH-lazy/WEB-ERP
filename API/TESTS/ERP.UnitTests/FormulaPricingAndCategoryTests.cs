using ERP.BuildingBlocks.Pricing;
using Xunit;

namespace ERP.UnitTests
{
    /// <summary>
    /// Bộ kiểm thử V6.3 — Động cơ tính giá biến động theo công thức (Vàng bạc / Thịt cá cân ký) & Bảng giá theo thời điểm.
    /// </summary>
    public class FormulaPricingAndCategoryTests
    {
        [Fact]
        public void F01_JewelryGoldCraftFormula_ShouldComputeExactWeightPlusLaborStoneCraftAndVat()
        {
            // 1.85 chỉ × 6.240.000 = 11.544.000
            // + Công 450.000 + Hột 1.200.000 + Chế tác 350.000 = 2.000.000 => Tạm tính = 13.544.000
            // + VAT 10% = 1.354.400 => Tổng thanh toán = 14.898.400
            var res = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "JEWELRY_GOLD_CRAFT",
                ItemName = "Nhẫn Kim Cương Vàng 18K",
                UnitCode = "CHI",
                Weight = 1.85m,
                UnitPrice = 6_240_000m,
                LaborFee = 450_000m,
                StoneFee = 1_200_000m,
                CraftFee = 350_000m,
                TaxRate = 0.10m
            });

            Assert.Equal(11_544_000m, res.BaseMaterialAmount);
            Assert.Equal(2_000_000m, res.TotalFees);
            Assert.Equal(13_544_000m, res.TaxableAmount);
            Assert.Equal(1_354_400m, res.TaxAmount);
            Assert.Equal(14_898_400m, res.GrandTotal);
            Assert.Contains("Công +450", res.BreakdownText);
            Assert.Contains("Hột/Đá +1", res.BreakdownText);
            Assert.Contains("Chế tác +350", res.BreakdownText);
        }

        [Fact]
        public void F02_FreshWeightPrepFormula_ShouldComputeExactWeightCutFeeAndDiscount()
        {
            // 0.65 kg × 485.000 = 315.250
            // + Sơ chế phi-lê 25.000 = 340.250
            // - Giảm 10.250 = 330.000
            // + VAT 8% = 26.400 => Tổng = 356.400
            var res = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "FRESH_WEIGHT_PREP",
                ItemName = "Cá hồi Na Uy Fillet",
                UnitCode = "KG",
                Weight = 0.65m,
                UnitPrice = 485_000m,
                PrepFee = 25_000m,
                DiscountAmount = 10_250m,
                TaxRate = 0.08m
            });

            Assert.Equal(315_250m, res.BaseMaterialAmount);
            Assert.Equal(25_000m, res.TotalFees);
            Assert.Equal(330_000m, res.TaxableAmount);
            Assert.Equal(26_400m, res.TaxAmount);
            Assert.Equal(356_400m, res.GrandTotal);
            Assert.Contains("Sơ chế/Cắt nhỏ", res.BreakdownText);
        }

        [Fact]
        public void F03_WastagePercentage_ShouldApplyOnBaseMaterialBeforeFees()
        {
            // 2.0 chỉ × 8.000.000 = 16.000.000; Hao hụt 2.5% = 400.000; Công 300.000 => Tổng = 16.700.000
            var res = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "JEWELRY_GOLD_CRAFT",
                UnitCode = "CHI",
                Weight = 2m,
                UnitPrice = 8_000_000m,
                WastagePercent = 2.5m,
                LaborFee = 300_000m
            });

            Assert.Equal(16_000_000m, res.BaseMaterialAmount);
            Assert.Equal(400_000m, res.WastageAmount);
            Assert.Equal(16_700_000m, res.GrandTotal);
        }

        [Fact]
        public void F04_FormulaValidation_ShouldRejectInvalidWeightNegativeFeesOrExcessiveWastage()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                Weight = 0m,
                UnitPrice = 100_000m
            }));

            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                Weight = 1m,
                UnitPrice = 100_000m,
                LaborFee = -50_000m
            }));

            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                Weight = 1m,
                UnitPrice = 100_000m,
                WastagePercent = 35m
            }));
        }

        [Fact]
        public void F05_PriceScheduleTimeWindow_ShouldMatchOnlyWhenActiveAndWithinEffectiveRange()
        {
            var now = new DateTime(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc);

            // Đang hiệu lực trong khung giờ sáng
            Assert.True(FormulaPricingEngine.IsScheduleEffectiveAt(now.AddHours(-2), now.AddHours(4), true, now));
            // Hiệu lực mở (không có ngày kết thúc)
            Assert.True(FormulaPricingEngine.IsScheduleEffectiveAt(now.AddDays(-1), null, true, now));
            // Đã hết khung giờ (hết hạn 1 phút trước)
            Assert.False(FormulaPricingEngine.IsScheduleEffectiveAt(now.AddHours(-5), now.AddMinutes(-1), true, now));
            // Chưa đến giờ áp dụng (khung xả hàng chiều)
            Assert.False(FormulaPricingEngine.IsScheduleEffectiveAt(now.AddHours(2), now.AddHours(6), true, now));
            // Đã bị tắt IsActive = false
            Assert.False(FormulaPricingEngine.IsScheduleEffectiveAt(now.AddHours(-1), now.AddHours(2), false, now));
        }
    }
}
