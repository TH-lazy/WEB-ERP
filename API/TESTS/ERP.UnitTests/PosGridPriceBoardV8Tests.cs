using System.Reflection;
using ERP.BuildingBlocks.Pricing;
using Microsoft.AspNetCore.Authorization;
using OrderService.Services;
using ProductService.Controllers;
using ProductService.Models;
using Xunit;

namespace ERP.UnitTests
{
    /// <summary>
    /// Bộ kiểm thử đơn vị ERP ELITE V8.0 (ERP-SPEC-002 v1.1.0):
    /// - FormulaPricingEngine (TLT/TLH/TLV, quy đổi LY/PHAN/CHI/LUONG/GRAM, Trade-In STORE_PAYS)
    /// - PaymentAppService (POS_FORMULA Auto-Issue + Split Payment Idempotency Guard)
    /// - PublicPriceBoardItemDto (AC-P04: Zero cost/margin/internal notes fields exposed)
    /// </summary>
    public class PosGridPriceBoardV8Tests
    {
        [Fact]
        public void V8_01_GoldTlvFormula_ComputesExactTlvAndUnitConversionLyToChi()
        {
            // TLT = 150 LY, TLH = 10 LY => TLV = 140 LY = 1.4 CHI
            // 1.4 CHI * 8,550,000 = 11,970,000 + Labor 250,000 = 12,220,000 + VAT 10% (1,222,000) = 13,442,000
            var res = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "JEWELRY_GOLD_CRAFT",
                CalculationMode = "GOLD_TLV_PLUS_LABOR",
                ItemName = "Nhẫn Vàng 9999 Đính Đá",
                UnitCode = "LY",
                ScheduleUnitCode = "CHI",
                TotalWeight = 150m,
                StoneWeight = 10m,
                UnitPrice = 8_550_000m,
                LaborFee = 250_000m,
                TaxRate = 0.10m
            });

            Assert.Equal("GOLD_TLV_PLUS_LABOR", res.CalculationMode);
            Assert.Equal(150m, res.TotalWeight);
            Assert.Equal(10m, res.StoneWeight);
            Assert.Equal(140m, res.GoldWeight);
            Assert.Equal(140m, res.Weight);
            Assert.Equal(11_970_000m, res.BaseMaterialAmount);
            Assert.Equal(250_000m, res.TotalFees);
            Assert.Equal(12_220_000m, res.TaxableAmount);
            Assert.Equal(1_222_000m, res.TaxAmount);
            Assert.Equal(13_442_000m, res.GrandTotal);
        }

        [Fact]
        public void V8_02_GoldTlvFormula_RejectsStoneWeightGreaterThanTotalWeight()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                CalculationMode = "GOLD_TLV_PLUS_LABOR",
                UnitCode = "CHI",
                TotalWeight = 1.2m,
                StoneWeight = 1.5m,
                UnitPrice = 6_280_000m
            }));

            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                CalculationMode = "GOLD_TLV_PLUS_LABOR",
                UnitCode = "CHI",
                TotalWeight = 1.2m,
                StoneWeight = 1.2m, // TLV = 0 -> invalid
                UnitPrice = 6_280_000m
            }));
        }

        [Fact]
        public void V8_03_ConvertGoldWeight_ExactStandardVietnameseRatios()
        {
            Assert.Equal(10m, FormulaPricingEngine.ConvertGoldWeight(1m, "LUONG", "CHI"));
            Assert.Equal(100m, FormulaPricingEngine.ConvertGoldWeight(1m, "LUONG", "PHAN"));
            Assert.Equal(1000m, FormulaPricingEngine.ConvertGoldWeight(1m, "LUONG", "LY"));
            Assert.Equal(37.5m, FormulaPricingEngine.ConvertGoldWeight(1m, "LUONG", "GRAM"));
            Assert.Equal(1m, FormulaPricingEngine.ConvertGoldWeight(3.75m, "GRAM", "CHI"));
            Assert.Equal(1.25m, FormulaPricingEngine.ConvertGoldWeight(1250m, "GRAM", "KG"));
        }

        [Fact]
        public void V8_04_GoldBuybackTlv_AndTradeInStorePays()
        {
            // Bán mới: 0.5 CHI * 6,280,000 + Công 200,000 = 3,340,000
            // Thu mua: TLT 1.1 CHI - TLH 0.1 CHI = TLV 1.0 CHI * BuyPrice 5,850,000 = 5,850,000
            // NetSettlement = 3,340,000 - 5,850,000 = -2,510,000 => STORE_PAYS
            var tradeIn = FormulaPricingEngine.CalculateTradeIn(
                new FormulaPricingEngine.CalculationInput
                {
                    CalculationMode = "GOLD_TLV_PLUS_LABOR",
                    UnitCode = "CHI",
                    TotalWeight = 0.5m,
                    StoneWeight = 0m,
                    UnitPrice = 6_280_000m,
                    LaborFee = 200_000m,
                    TaxRate = 0m
                },
                new FormulaPricingEngine.BuybackInput
                {
                    UnitCode = "CHI",
                    TotalWeight = 1.1m,
                    StoneWeight = 0.1m,
                    BuyPrice = 5_850_000m
                });

            Assert.Equal(3_340_000m, tradeIn.Sale.GrandTotal);
            Assert.Equal(1.0m, tradeIn.Buyback.GoldWeight);
            Assert.Equal(5_850_000m, tradeIn.Buyback.NetBuybackAmount);
            Assert.Equal(-2_510_000m, tradeIn.NetSettlementAmount);
            Assert.Equal("STORE_PAYS", tradeIn.SettlementDirection);
        }

        [Fact]
        public void V8_05_PaymentAppService_AcceptsPosFormulaAndSplitPaymentAutoIssueGuard()
        {
            Assert.True(PaymentAppService.IsPosAutoIssueChannel("POS"));
            Assert.True(PaymentAppService.IsPosAutoIssueChannel("FORMULA"));
            Assert.True(PaymentAppService.IsPosAutoIssueChannel("POS_FORMULA"));
            Assert.False(PaymentAppService.IsPosAutoIssueChannel("STOREFRONT"));

            // Split payment leg 1 (PARTIAL_PAID) must NOT prematurely auto-issue
            Assert.False(PaymentAppService.ShouldTriggerPosAutoIssue("POS_FORMULA", "PARTIAL_PAID"));
            Assert.False(PaymentAppService.ShouldTriggerPosAutoIssue("POS", "UNPAID"));

            // Split payment leg 2 (PAID) or OVERPAID triggers Auto-Issue once
            Assert.True(PaymentAppService.ShouldTriggerPosAutoIssue("POS_FORMULA", "PAID"));
            Assert.True(PaymentAppService.ShouldTriggerPosAutoIssue("POS", "OVERPAID"));
        }

        [Fact]
        public void V8_06_PublicPriceBoardItemDto_MustExposeZeroCostOrMarginOrInternalFields()
        {
            var props = typeof(PublicPriceBoardItemDto)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(p => p.Name)
                .ToList();

            var forbiddenFragments = new[] { "Cost", "Margin", "Profit", "Cogs", "Note", "CreatedBy" };
            foreach (var prop in props)
            {
                foreach (var forbidden in forbiddenFragments)
                {
                    Assert.DoesNotContain(forbidden, prop, StringComparison.OrdinalIgnoreCase);
                }
            }

            // Verify essential public display fields exist
            Assert.Contains("ItemCode", props);
            Assert.Contains("ItemName", props);
            Assert.Contains("BuyPrice", props);
            Assert.Contains("SellPrice", props);
            Assert.Contains("PriceSourceStatus", props);
        }

        [Fact]
        public void V8_07_PaymentAppService_SplitPaymentAndOutboundOrderPaidGuard()
        {
            // DEF-V8-001: Split Payment chặng 1 (PARTIAL_PAID) không phát OrderPaid -> tránh hạch toán đúp 511/3331/111
            Assert.False(PaymentAppService.ShouldEnqueueOrderPaidEvent("PARTIAL_PAID", "INBOUND"));
            Assert.False(PaymentAppService.ShouldEnqueueOrderPaidEvent("UNPAID", "INBOUND"));

            // Chặng cuối (PAID / OVERPAID) phát OrderPaid đúng 1 lần duy nhất
            Assert.True(PaymentAppService.ShouldEnqueueOrderPaidEvent("PAID", "INBOUND"));
            Assert.True(PaymentAppService.ShouldEnqueueOrderPaidEvent("OVERPAID", "INBOUND"));

            // OUTBOUND payout (BUYBACK / TRADE_IN cửa hàng chi trả khách) tuyệt đối không phát OrderPaid thu doanh thu bán hàng
            Assert.False(PaymentAppService.ShouldEnqueueOrderPaidEvent("PAID", "OUTBOUND"));
            Assert.False(PaymentAppService.ShouldEnqueueOrderPaidEvent("OVERPAID", "OUTBOUND"));
        }

        [Fact]
        public void V8_08_FormulaPricingEngine_NormalizesBothDecimalAndPercentTaxRate()
        {
            // DEF-V8-004: TaxRate dạng % (10) và thập phân V6 (0.10) đều cho kết quả VAT 10% giống hệt nhau
            var resDecimal = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                CalculationMode = "FIXED_UNIT_PRICE",
                Weight = 1m,
                UnitPrice = 10_000_000m,
                TaxRate = 0.10m
            });
            var resPercent = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                CalculationMode = "FIXED_UNIT_PRICE",
                Weight = 1m,
                UnitPrice = 10_000_000m,
                TaxRate = 10m
            });

            Assert.Equal(1_000_000m, resDecimal.TaxAmount);
            Assert.Equal(resDecimal.TaxAmount, resPercent.TaxAmount);
            Assert.Equal(resDecimal.GrandTotal, resPercent.GrandTotal);
            Assert.Equal(0.08m, FormulaPricingEngine.NormalizeTaxRateToDecimal(8m));

            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.NormalizeTaxRateToDecimal(-1m));
            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.NormalizeTaxRateToDecimal(0.35m));
            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.NormalizeTaxRateToDecimal(35m));
        }

        [Fact]
        public void V8_09_PricingController_AllScheduleAndFormulaMutationsRequirePricingManagePolicy()
        {
            // DEF-V8-003: Đồng nhất RBAC policy pricing.prices.manage trên mọi mutation quản lý giá & công thức
            var methods = new[]
            {
                nameof(PricingController.UpsertSchedule),
                nameof(PricingController.DeactivateSchedule),
                nameof(PricingController.UpsertFormula),
                nameof(PricingController.BulkPublishSchedules),
                nameof(PricingController.BindFormulaCategories)
            };

            foreach (var name in methods)
            {
                var mi = typeof(PricingController).GetMethod(name);
                Assert.NotNull(mi);
                var attr = mi!.GetCustomAttribute<AuthorizeAttribute>();
                Assert.NotNull(attr);
                Assert.Equal("pricing.prices.manage", attr!.Policy);
            }
        }
    }
}
