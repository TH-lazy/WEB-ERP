using OrderService.Models;
using OrderService.Services;
using Xunit;

namespace ERP.UnitTests
{
    public class TradingGridDomainEngineTests
    {
        [Fact]
        public void ComputeSaleLine_GoldTrading_MatchesRealReferenceInvoiceSample()
        {
            // Khớp chính xác số liệu dòng hóa đơn thật trong ảnh mẫu:
            // Vàng = 1996.50, Thêm/cắt Ni = +4.00 -> Vàng thực = 2000.50
            // Giá bán = 10,640, Công = 952,000 -> 2000.50 * 10,640 + 952,000 = 22,237,320 -> ROUND_1000 = 22,237,000
            var line = new TradingGridLineRequest
            {
                SkuCode = "HCL5014800",
                ProductName = "cn trà 4 chấu",
                StoneWeight = 1130.00m,
                NetWeight = 1996.50m,
                SizeAdjustWeight = 4.00m,
                StoneSizeAdjust = -24.00m,
                LaborFee = 952_000m,
                StoneFee = 0m,
                CraftFee = 0m,
                LineDiscount = 0m,
                Qty = 1m,
                UnitPrice = 10_640m
            };

            var computed = TradingGridDomainEngine.ComputeSaleLine(1, line, "GOLD_TRADING", "ROUND_1000");

            Assert.Equal(2000.50m, computed.EffectiveWeight);
            Assert.Equal(22_237_000m, computed.LineTotal);
        }

        [Fact]
        public void ComputeSettlement_TradeInWithLoyaltyAndPartialPayment_CreatesExactArDebt()
        {
            var req = new TradingSettleRequest
            {
                TradingProfileCode = "GOLD_TRADING",
                RoundingMode = "ROUND_1000",
                PrepaidAppliedAmount = 1_000_000m,
                LoyaltyPointsRedeemed = 200, // 200 * 1,000 = 200,000
                LoyaltyPointToVndRate = 1000m,
                OrderDiscountAmount = 300_000m,
                SaleLines = new List<TradingGridLineRequest>
                {
                    new() { NetWeight = 10m, UnitPrice = 1_000_000m, LaborFee = 500_000m, Qty = 1m } // 10,500,000
                },
                BuybackLines = new List<TradingGridLineRequest>
                {
                    new() { GrossWeight = 5m, StoneWeight = 0m, UnitPrice = 800_000m, ValueRetentionPct = 100m, BuybackDeduction = 0m } // 4,000,000
                },
                Payments = new List<TradingPaymentItemRequest>
                {
                    new() { PaymentMethod = "CARD", PaymentDirection = "INBOUND", Amount = 2_000_000m },
                    new() { PaymentMethod = "CASH", PaymentDirection = "INBOUND", Amount = 1_000_000m }
                }
            };

            var calc = TradingGridDomainEngine.ComputeSettlement(req);

            Assert.Equal("TRADE_IN", calc.TransactionType);
            Assert.Equal(10_500_000m, calc.SaleSubTotal);
            Assert.Equal(4_000_000m, calc.BuybackTotal);
            Assert.Equal(6_500_000m, calc.RemainderBeforeAdjust);
            Assert.Equal(200_000m, calc.LoyaltyDiscountAmount);
            // Net = 6,500,000 - 1,000,000 (prepaid) - 300,000 (disc) - 200,000 (loyalty) = 5,000,000
            Assert.Equal(5_000_000m, calc.NetSettlementAmount);
            Assert.Equal(3_000_000m, calc.TotalPaidAmount);
            Assert.Equal(2_000_000m, calc.DebtCreatedAmount);
        }

        [Fact]
        public void ComputeSettlement_PureBuybackPayout_ProducesNegativeNetAndZeroArDebt()
        {
            var req = new TradingSettleRequest
            {
                TradingProfileCode = "GOLD_TRADING",
                RoundingMode = "KEEP",
                BuybackLines = new List<TradingGridLineRequest>
                {
                    new() { GrossWeight = 2.5m, StoneWeight = 0.5m, UnitPrice = 7_500_000m, ValueRetentionPct = 98m, BuybackDeduction = 100_000m }
                    // NetWeight = 2.0 -> 2.0 * 7,500,000 * 0.98 - 100,000 = 14,600,000
                },
                Payments = new List<TradingPaymentItemRequest>
                {
                    new() { PaymentMethod = "CASH_PAYOUT", PaymentDirection = "OUTBOUND", Amount = 14_600_000m }
                }
            };

            var calc = TradingGridDomainEngine.ComputeSettlement(req);

            Assert.Equal("BUYBACK", calc.TransactionType);
            Assert.Equal(14_600_000m, calc.BuybackTotal);
            Assert.Equal(-14_600_000m, calc.NetSettlementAmount);
            Assert.Equal(14_600_000m, calc.TotalPaidAmount);
            Assert.Equal(0m, calc.DebtCreatedAmount);
        }

        [Fact]
        public void ComputeSaleLine_WholesaleB2B_AppliesDiscountAndVatAccurately()
        {
            var line = new TradingGridLineRequest
            {
                SkuCode = "CF-HAT-1KG",
                ProductName = "Cà phê hạt Arabica 1KG",
                Qty = 10m,
                UnitPrice = 250_000m,
                LineDiscount = 100_000m,
                TaxRate = 10m
            };

            // PreTax = 2,500,000 - 100,000 = 2,400,000; VAT 10% = 240,000; Total = 2,640,000
            var computed = TradingGridDomainEngine.ComputeSaleLine(1, line, "WHOLESALE_B2B", "KEEP");

            Assert.Equal(240_000m, computed.TaxAmount);
            Assert.Equal(2_640_000m, computed.LineTotal);
        }
    }
}
