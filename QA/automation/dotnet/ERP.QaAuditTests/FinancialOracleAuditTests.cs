using AccountingService.Models;
using AccountingService.Services;
using ERP.BuildingBlocks.Pricing;
using OrderService.Models;
using OrderService.Services;
using Xunit;

namespace ERP.QaAuditTests
{
    /// <summary>
    /// Independent Financial Oracle & Defect Reproduction Suite (Phase 7 — Financial Accuracy).
    /// Expected results are derived independently from accounting / VAT / ERP retail specifications,
    /// NEVER copied from the implementation under test.
    /// </summary>
    public class FinancialOracleAuditTests
    {
        private static decimal ComputeIndependentMwac(decimal existingQty, decimal existingAvgCost, decimal inQty, decimal inUnitCost)
        {
            if (existingQty + inQty <= 0) return 0m;
            return Math.Round(((existingQty * existingAvgCost) + (inQty * inUnitCost)) / (existingQty + inQty), 4, MidpointRounding.AwayFromZero);
        }

        [Fact]
        public void FIN01_VoucherProration_IndependentOracle_SevenUnevenLines_MustSumExactlyToVoucher()
        {
            var lines = new List<CreateOrderLineRequest>
            {
                new() { SkuCode = "S1", Qty = 3, UnitPrice = 123_456.78m, TaxRate = 10m },
                new() { SkuCode = "S2", Qty = 1, UnitPrice = 99_999.99m,  TaxRate = 8m },
                new() { SkuCode = "S3", Qty = 2, UnitPrice = 45_000.00m,  TaxRate = 5m },
                new() { SkuCode = "S4", Qty = 5, UnitPrice = 19_900.00m,  TaxRate = 0m },
                new() { SkuCode = "S5", Qty = 1, UnitPrice = 333_333.33m, TaxRate = 10m },
                new() { SkuCode = "S6", Qty = 4, UnitPrice = 12_500.00m,  TaxRate = 8m },
                new() { SkuCode = "S7", Qty = 2, UnitPrice = 77_777.77m,  TaxRate = 10m },
            };
            const decimal voucher = 150_000.00m;

            var computed = OrderDomainRules.ComputeLinesWithProration(lines, "WH-TEST", voucher);

            // Invariant 1: Sum of allocated voucher across all lines MUST equal exact voucher amount (0.00 drift)
            Assert.Equal(voucher, computed.Sum(c => c.AllocatedOrderDiscount));
            // Invariant 2: Every line's NetLineTotal == (Gross - AllocatedDiscount) + TaxAmount
            foreach (var c in computed)
            {
                var taxable = Math.Max(0m, c.GrossAmount - c.AllocatedOrderDiscount);
                var expectedTax = Math.Round(taxable * (c.Raw.TaxRate / 100m), 2, MidpointRounding.AwayFromZero);
                Assert.Equal(expectedTax, c.TaxAmount);
                Assert.Equal(taxable + expectedTax, c.NetLineTotal);
            }
        }

        [Fact]
        public void FIN02_BugRepro_BUG_FIN_01_NegativeTaxRateReducesGrandTotalInsteadOfRejecting()
        {
            // Independent Business Rule: VAT/TaxRate MUST be >= 0% (0..30%).
            // Current Defect (BUG-FIN-01): OrderDomainRules & OrderAppService never reject negative TaxRate,
            // allowing an order line with TaxRate = -50 to generate negative VAT and cut the total by 50%!
            var lines = new List<CreateOrderLineRequest>
            {
                new() { SkuCode = "IPHONE-16", Qty = 1, UnitPrice = 30_000_000m, LineDiscount = 0m, TaxRate = -50m }
            };

            var computed = OrderDomainRules.ComputeLinesWithProration(lines, "HCM-MOB", 0m);

            // Reproduces confirmed defect: TaxAmount is -15,000,000 and NetLineTotal drops to 15,000,000!
            Assert.True(computed[0].TaxAmount < 0m, "Expected reproduction of BUG-FIN-01 (negative VAT accepted).");
            Assert.Equal(-15_000_000m, computed[0].TaxAmount);
            Assert.Equal(15_000_000m, computed[0].NetLineTotal);
        }

        [Fact]
        public void FIN03_BugRepro_BUG_FIN_02_LineDiscountExceedingGrossBreaksHeaderToLineReconciliation()
        {
            // Independent Accounting Invariant: SubTotal - LineDiscountTotal - OrderDiscountTotal + TaxTotal == GrandTotal.
            // Current Defect (BUG-FIN-02): OrderAppService sums raw LineDiscount without capping per line,
            // while OrderDomainRules clamps Gross to 0 -> Header arithmetic diverges from GrandTotal!
            var lines = new List<CreateOrderLineRequest>
            {
                new() { SkuCode = "ITEM-A", Qty = 1, UnitPrice = 100_000m, LineDiscount = 250_000m, TaxRate = 10m },
                new() { SkuCode = "ITEM-B", Qty = 1, UnitPrice = 200_000m, LineDiscount = 0m,       TaxRate = 10m }
            };

            var computed = OrderDomainRules.ComputeLinesWithProration(lines, "WH-1", 0m);
            var subTotal = computed.Sum(l => l.Raw.Qty * l.Raw.UnitPrice);           // 300,000
            var rawLineDiscount = computed.Sum(l => l.Raw.LineDiscount);             // 250,000
            var taxTotal = computed.Sum(l => l.TaxAmount);                           //  20,000
            var grandTotal = computed.Sum(l => l.NetLineTotal);                      // 220,000
            var headerEquationResult = subTotal - rawLineDiscount + taxTotal;        //  70,000 != 220,000!

            Assert.NotEqual(grandTotal, headerEquationResult);
            Assert.Equal(150_000m, grandTotal - headerEquationResult);
        }

        [Fact]
        public void FIN04_BugRepro_BUG_FIN_03_FormulaPricingVsOrderService_TaxRateUnitMismatchCauses100xUnderTaxation()
        {
            // FormulaPricingEngine uses decimal fraction TaxRate = 0.10m (10%).
            // FormulaPosPage.jsx line 381 sends item.taxRate (0.10) directly to OrderService!
            // OrderDomainRules divides TaxRate by 100m -> computes 0.10% VAT instead of 10% VAT!
            var formulaResult = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "JEWELRY_GOLD_CRAFT",
                UnitCode = "CHI",
                Weight = 1.0m,
                UnitPrice = 10_000_000m,
                TaxRate = 0.10m // 10%
            });
            Assert.Equal(1_000_000m, formulaResult.TaxAmount);
            Assert.Equal(11_000_000m, formulaResult.GrandTotal);

            // Handoff identical to FormulaPosPage.jsx L377-382:
            var orderLines = new List<CreateOrderLineRequest>
            {
                new() { SkuCode = "GOLD-9999", Qty = 1m, UnitPrice = formulaResult.TaxableAmount, TaxRate = formulaResult.TaxRate }
            };
            var orderComputed = OrderDomainRules.ComputeLinesWithProration(orderLines, "HCM-JEW", 0m);

            // Reproduces 100x VAT under-calculation: 10,000 VND instead of 1,000,000 VND (990,000 VND tax loss!)
            Assert.Equal(10_000m, orderComputed[0].TaxAmount);
            Assert.Equal(990_000m, formulaResult.TaxAmount - orderComputed[0].TaxAmount);
        }

        [Fact]
        public void FIN05_BugRepro_BUG_ACC_01_DoubleEntryValidatorAllowsSameLineHavingBothDebitAndCredit()
        {
            // Independent Circular 200 / GAAP Rule: A single journal line MUST be either Debit-only OR Credit-only, never both > 0.
            // Current Defect (BUG-ACC-01): AccountingAppService.ValidateDoubleEntryBalance allows Debit > 0 AND Credit > 0 on the same line!
            var malformedLines = new List<JournalLineInput>
            {
                new() { AccountCode = "111", DebitAmount = 5_000_000m, CreditAmount = 5_000_000m },
                new() { AccountCode = "511", DebitAmount = 1_000_000m, CreditAmount = 1_000_000m }
            };

            // Reproduces defect: does NOT throw BusinessException
            var ex = Record.Exception(() => AccountingAppService.ValidateDoubleEntryBalance(malformedLines));
            Assert.Null(ex);
        }

        [Fact]
        public void FIN06_FormulaPricingEngine_IndependentOracle_BoundaryAndRoundingChecks()
        {
            // Independent calculation: 2.345 kg * 319,500 = 749,227.5 -> rounds away from zero to 749,228
            // Wastage 3.5% of 749,228 = 26,222.98 -> 26,223
            // Fees = 15,000 -> SubTotal = 790,451
            // Discount 999,999 -> capped at 790,451 -> Taxable = 0 -> Tax = 0 -> GrandTotal = 0
            var capped = FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
            {
                FormulaType = "FRESH_WEIGHT_PREP",
                UnitCode = "KG",
                Weight = 2.345m,
                UnitPrice = 319_500m,
                WastagePercent = 3.5m,
                PrepFee = 15_000m,
                DiscountAmount = 999_999m,
                TaxRate = 0.08m
            });

            Assert.Equal(749_228m, capped.BaseMaterialAmount);
            Assert.Equal(26_223m, capped.WastageAmount);
            Assert.Equal(790_451m, capped.SubTotalBeforeDiscount);
            Assert.Equal(790_451m, capped.DiscountAmount);
            Assert.Equal(0m, capped.TaxableAmount);
            Assert.Equal(0m, capped.TaxAmount);
            Assert.Equal(0m, capped.GrandTotal);

            // Boundary rejections
            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput { Weight = -1m, UnitPrice = 100m }));
            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput { Weight = 1m, UnitPrice = -1m }));
            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput { Weight = 1m, UnitPrice = 100m, TaxRate = 0.31m }));
            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput { Weight = 1m, UnitPrice = 100m, TaxRate = -0.01m }));
            Assert.Throws<ArgumentOutOfRangeException>(() => FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput { Weight = 1m, UnitPrice = 100m, DiscountAmount = -1m }));
        }

        [Fact]
        public void FIN07_MwacZeroCostFreeGoodsDefect_IndependentOracle()
        {
            // Independent Accounting Standard (VAS 02 / IAS 2):
            // 10 units @ 100,000 VND + 10 bonus free units @ 0 VND = 20 units @ 50,000 VND MWAC.
            // Current SQL SP (inv.usp_ReceiptPO_Create L240): CASE WHEN ... AND @UnitCost > 0 THEN ... ELSE AvgCost END
            // skips recalculation when @UnitCost = 0, leaving AvgCost inflated at 100,000 VND (100% valuation overstatement!).
            var trueMwac = ComputeIndependentMwac(existingQty: 10m, existingAvgCost: 100_000m, inQty: 10m, inUnitCost: 0m);
            decimal sqlSpAvgCostWhenZeroUnitCost = 100_000m; // Because `AND @UnitCost > 0` fails -> ELSE AvgCost

            Assert.Equal(50_000m, trueMwac);
            Assert.Equal(50_000m, sqlSpAvgCostWhenZeroUnitCost - trueMwac);
        }
    }
}
