using OrderService.Models;

namespace OrderService.Services
{
    /// <summary>
    /// Pure server-side domain calculator cho Màn hình Mua Bán Dạng Lưới đa ngành (V13.0).
    /// Đảm bảo 100% đồng nhất công thức giữa Backend và Frontend, chống Price Tampering.
    /// </summary>
    public static class TradingGridDomainEngine
    {
        public static decimal ApplyRounding(decimal amount, string? roundingMode)
        {
            var mode = (roundingMode ?? "KEEP").Trim().ToUpperInvariant();
            return mode switch
            {
                "ROUND_1000" => Math.Round(amount / 1000m, 0, MidpointRounding.AwayFromZero) * 1000m,
                "FLOOR_1000" => Math.Floor(amount / 1000m) * 1000m,
                "CEIL_1000" => Math.Ceiling(amount / 1000m) * 1000m,
                _ => Math.Round(amount, 0, MidpointRounding.AwayFromZero)
            };
        }

        public static ComputedTradingLine ComputeSaleLine(
            int lineNumber,
            TradingGridLineRequest line,
            string profileCode,
            string roundingMode)
        {
            var qty = line.Qty <= 0 ? 1m : line.Qty;
            var isGold = string.Equals(profileCode, "GOLD_TRADING", StringComparison.OrdinalIgnoreCase);

            decimal? netWeight = line.NetWeight;
            decimal? effectiveWeight = null;
            decimal preTax;

            if (isGold)
            {
                var baseGold = netWeight ?? (line.GrossWeight.HasValue ? Math.Max(0m, line.GrossWeight.Value - (line.StoneWeight ?? 0m)) : 0m);
                netWeight = baseGold;
                var sizeAdj = line.SizeAdjustWeight ?? 0m;
                effectiveWeight = Math.Max(0m, baseGold + sizeAdj);
                var raw = (effectiveWeight.Value * line.UnitPrice) + line.LaborFee + line.StoneFee + line.CraftFee - line.LineDiscount;
                preTax = Math.Max(0m, raw * (qty > 1m ? qty : 1m));
            }
            else
            {
                var raw = (qty * line.UnitPrice) + line.LaborFee + line.StoneFee + line.CraftFee - line.LineDiscount;
                preTax = Math.Max(0m, raw);
            }

            var taxAmount = line.TaxRate > 0m ? Math.Round(preTax * line.TaxRate / 100m, 0, MidpointRounding.AwayFromZero) : 0m;
            var lineTotal = ApplyRounding(preTax + taxAmount, roundingMode);

            return new ComputedTradingLine(
                lineNumber,
                "SALE",
                line,
                netWeight,
                effectiveWeight,
                taxAmount,
                lineTotal);
        }

        public static ComputedTradingLine ComputeBuybackLine(
            int lineNumber,
            TradingGridLineRequest line,
            string profileCode,
            string roundingMode)
        {
            var qty = line.Qty <= 0 ? 1m : line.Qty;
            var isGold = string.Equals(profileCode, "GOLD_TRADING", StringComparison.OrdinalIgnoreCase);
            var retentionPct = line.ValueRetentionPct ?? 100m;
            if (retentionPct < 0m) retentionPct = 0m;

            decimal? netWeight = line.NetWeight;
            decimal? effectiveWeight = null;
            decimal raw;

            if (isGold)
            {
                var goldWeight = line.GrossWeight.HasValue && line.GrossWeight.Value > 0m
                    ? Math.Max(0m, line.GrossWeight.Value - (line.StoneWeight ?? 0m))
                    : (line.NetWeight ?? 0m);
                netWeight = goldWeight;
                effectiveWeight = goldWeight;

                var purityFactor = line.ApplyPurityFactor && line.PurityPercent.HasValue && line.PurityPercent.Value > 0m
                    ? line.PurityPercent.Value / 100m
                    : 1m;
                raw = (goldWeight * line.UnitPrice * (retentionPct / 100m) * purityFactor) - line.BuybackDeduction;
            }
            else
            {
                raw = (qty * line.UnitPrice * (retentionPct / 100m)) - line.BuybackDeduction;
            }

            var lineTotal = ApplyRounding(Math.Max(0m, raw), roundingMode);

            return new ComputedTradingLine(
                lineNumber,
                "BUYBACK",
                line,
                netWeight,
                effectiveWeight,
                0m,
                lineTotal);
        }

        public static TradingSettlementCalculation ComputeSettlement(TradingSettleRequest req)
        {
            var profile = string.IsNullOrWhiteSpace(req.TradingProfileCode) ? "GOLD_TRADING" : req.TradingProfileCode.Trim().ToUpperInvariant();
            var rounding = string.IsNullOrWhiteSpace(req.RoundingMode) ? "KEEP" : req.RoundingMode.Trim().ToUpperInvariant();

            var computed = new List<ComputedTradingLine>();
            int lineNo = 1;

            foreach (var s in req.SaleLines)
                computed.Add(ComputeSaleLine(lineNo++, s, profile, rounding));
            foreach (var b in req.BuybackLines)
                computed.Add(ComputeBuybackLine(lineNo++, b, profile, rounding));

            var saleLines = computed.Where(x => x.LineType == "SALE").ToList();
            var buybackLines = computed.Where(x => x.LineType == "BUYBACK").ToList();

            var saleTotal = saleLines.Sum(x => x.LineTotal);
            var buybackTotal = buybackLines.Sum(x => x.LineTotal);
            var lineDiscountTotal = saleLines.Sum(x => x.Source.LineDiscount);
            var totalTax = saleLines.Sum(x => x.TaxAmount);

            var txnType = (saleLines.Count > 0, buybackLines.Count > 0) switch
            {
                (true, true) => "TRADE_IN",
                (false, true) => "BUYBACK",
                _ => "SALE"
            };

            var remainder = saleTotal - buybackTotal;
            var pctDiscount = req.OrderDiscountPct > 0m && remainder > 0m
                ? Math.Round(remainder * req.OrderDiscountPct / 100m, 0, MidpointRounding.AwayFromZero)
                : 0m;
            var loyaltyDiscount = req.LoyaltyPointsRedeemed > 0
                ? Math.Round(req.LoyaltyPointsRedeemed * (req.LoyaltyPointToVndRate <= 0m ? 1000m : req.LoyaltyPointToVndRate), 0, MidpointRounding.AwayFromZero)
                : 0m;

            var effectiveOrderDiscount = pctDiscount + Math.Max(0m, req.OrderDiscountAmount);
            var netRaw = remainder
                         - Math.Max(0m, req.PrepaidAppliedAmount)
                         + req.ExtraMaterialAmount
                         + req.ExtraLaborAmount
                         - effectiveOrderDiscount
                         - loyaltyDiscount;
            var netSettlement = ApplyRounding(netRaw, rounding);

            var totalInbound = req.Payments.Where(p => string.Equals(p.PaymentDirection, "INBOUND", StringComparison.OrdinalIgnoreCase)).Sum(p => Math.Max(0m, p.Amount));
            var totalOutbound = req.Payments.Where(p => string.Equals(p.PaymentDirection, "OUTBOUND", StringComparison.OrdinalIgnoreCase)).Sum(p => Math.Max(0m, p.Amount));
            var totalPaid = netSettlement >= 0m ? totalInbound : totalOutbound;

            // Chỉ ghi nhận công nợ AR khi khách phải trả (NetSettlement > 0) nhưng trả ít hơn số phải thu
            var debtCreated = netSettlement > 0m && totalPaid < netSettlement
                ? (netSettlement - totalPaid)
                : 0m;

            return new TradingSettlementCalculation(
                TransactionType: txnType,
                SaleSubTotal: saleTotal,
                BuybackTotal: buybackTotal,
                RemainderBeforeAdjust: remainder,
                LineDiscountTotal: lineDiscountTotal,
                OrderPercentDiscount: pctDiscount,
                EffectiveOrderDiscount: effectiveOrderDiscount,
                LoyaltyDiscountAmount: loyaltyDiscount,
                TotalTaxAmount: totalTax,
                GrandTotal: Math.Max(0m, saleTotal),
                NetSettlementAmount: netSettlement,
                TotalPaidAmount: totalPaid,
                DebtCreatedAmount: debtCreated,
                ComputedLines: computed);
        }
    }
}
