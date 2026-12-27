namespace ERP.BuildingBlocks.Pricing
{
    /// <summary>
    /// Bộ tính toán thuần túy (Unit-testable) cho Cost Layers (FIFO / FEFO / MWAC / SPECIFIC_ID),
    /// Gợi ý giá bán (Markup / Target Margin), Margin Guard Policy và Lợi nhuận gộp trung thực (ERP-SPEC-001).
    /// </summary>
    public static class CostLayerPricingEngine
    {
        public sealed class CostLayerInput
        {
            public Guid CostLayerId { get; set; } = Guid.NewGuid();
            public string SourceDocumentNo { get; set; } = string.Empty;
            public decimal RemainingQty { get; set; }
            public decimal BaseUnitCost { get; set; }
            public decimal LandedCostPerUnit { get; set; }
            public decimal EffectiveUnitCost => BaseUnitCost + LandedCostPerUnit;
            public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
            public DateTime? ExpiryDate { get; set; }
            public string? SerialNo { get; set; }
        }

        public sealed class CostAllocationOutput
        {
            public Guid? CostLayerId { get; set; }
            public string SourceDocumentNo { get; set; } = string.Empty;
            public decimal AllocatedQty { get; set; }
            public decimal UnitCost { get; set; }
            public decimal TotalCost { get; set; }
        }

        public sealed class CostIssueResult
        {
            public string CostingMethodUsed { get; set; } = "FIFO";
            public decimal IssuedQty { get; set; }
            public decimal TotalCost { get; set; }
            public decimal EffectiveUnitCost { get; set; }
            public decimal RemainingValuation { get; set; }
            public decimal RemainingQty { get; set; }
            public List<CostAllocationOutput> Allocations { get; set; } = new();
        }

        public sealed class MarginGuardDecision
        {
            public bool Allowed { get; set; } = true;
            public bool RequiresApproval { get; set; }
            public string WarningLevel { get; set; } = "NONE"; // NONE | LOW_MARGIN | BELOW_MIN_PRICE | BELOW_COST
            public string? ErrorCode { get; set; }
            public string? Message { get; set; }
            public decimal NetUnitPrice { get; set; }
            public decimal GrossProfitPerUnit { get; set; }
            public decimal GrossMarginPct { get; set; }
        }

        public sealed class PurchasePriceVarianceResult
        {
            public decimal StandardInventoryAmount { get; set; }
            public decimal ActualPurchaseAmount { get; set; }
            public decimal PurchasePriceVariance { get; set; } // Actual - Standard (<0 favorable, >0 unfavorable)
            public bool IsFavorable => PurchasePriceVariance <= 0m;
            public decimal TotalDebit { get; set; }
            public decimal TotalCredit { get; set; }
        }

        public static PurchasePriceVarianceResult ComputePurchasePriceVariance(
            decimal receivedQty,
            decimal standardUnitCost,
            decimal actualUnitCost)
        {
            if (receivedQty <= 0m)
                throw new ArgumentException("Số lượng nhập kho phải lớn hơn 0.", nameof(receivedQty));
            if (standardUnitCost < 0m || actualUnitCost < 0m)
                throw new ArgumentException("Đơn giá định mức và thực tế không được âm.");

            var stdAmt = Math.Round(receivedQty * standardUnitCost, 2, MidpointRounding.AwayFromZero);
            var actAmt = Math.Round(receivedQty * actualUnitCost, 2, MidpointRounding.AwayFromZero);
            var ppv = actAmt - stdAmt;
            var totalSide = Math.Max(stdAmt, actAmt);

            return new PurchasePriceVarianceResult
            {
                StandardInventoryAmount = stdAmt,
                ActualPurchaseAmount = actAmt,
                PurchasePriceVariance = ppv,
                TotalDebit = totalSide,
                TotalCredit = totalSide
            };
        }

        /// <summary>
        /// Phân bổ giá vốn xuất kho theo FIFO / FEFO / MWAC / SPECIFIC_ID / STANDARD và giữ bất biến kế toán:
        /// Tồn đầu + Nhập = Xuất COGS + Tồn cuối.
        /// </summary>
        public static CostIssueResult AllocateCostLayers(
            IEnumerable<CostLayerInput> layers,
            decimal qtyToIssue,
            string costingMethod = "FIFO",
            string? serialNo = null,
            decimal? standardUnitCost = null)
        {
            if (qtyToIssue <= 0)
                throw new ArgumentException("Số lượng xuất kho phải lớn hơn 0.", nameof(qtyToIssue));

            var working = layers
                .Where(l => l.RemainingQty > 0)
                .Select(l => new CostLayerInput
                {
                    CostLayerId = l.CostLayerId,
                    SourceDocumentNo = l.SourceDocumentNo,
                    RemainingQty = l.RemainingQty,
                    BaseUnitCost = l.BaseUnitCost,
                    LandedCostPerUnit = l.LandedCostPerUnit,
                    ReceivedAtUtc = l.ReceivedAtUtc,
                    ExpiryDate = l.ExpiryDate,
                    SerialNo = l.SerialNo
                })
                .ToList();

            var totalAvail = working.Sum(x => x.RemainingQty);
            if (totalAvail < qtyToIssue)
                throw new InvalidOperationException($"Không đủ tồn kho khả dụng ({totalAvail}) để xuất {qtyToIssue}.");

            var method = !string.IsNullOrWhiteSpace(serialNo)
                ? "SPECIFIC_ID"
                : (string.IsNullOrWhiteSpace(costingMethod) ? "FIFO" : costingMethod.Trim().ToUpperInvariant());

            var allocations = new List<CostAllocationOutput>();
            decimal totalCost = 0m;

            if (method == "SPECIFIC_ID")
            {
                var target = working.FirstOrDefault(x =>
                    !string.IsNullOrWhiteSpace(x.SerialNo) &&
                    string.Equals(x.SerialNo.Trim(), serialNo!.Trim(), StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidOperationException($"Không tìm thấy lớp tồn kho khớp Serial/IMEI '{serialNo}'.");

                if (target.RemainingQty < qtyToIssue)
                    throw new InvalidOperationException($"Serial '{serialNo}' không đủ số lượng để xuất.");

                target.RemainingQty -= qtyToIssue;
                var lineTotal = Math.Round(qtyToIssue * target.EffectiveUnitCost, 2, MidpointRounding.AwayFromZero);
                allocations.Add(new CostAllocationOutput
                {
                    CostLayerId = target.CostLayerId,
                    SourceDocumentNo = target.SourceDocumentNo,
                    AllocatedQty = qtyToIssue,
                    UnitCost = target.EffectiveUnitCost,
                    TotalCost = lineTotal
                });
                totalCost = lineTotal;
            }
            else if (method == "MWAC")
            {
                var weightedAvg = Math.Round(
                    working.Sum(x => x.RemainingQty * x.EffectiveUnitCost) / totalAvail,
                    4, MidpointRounding.AwayFromZero);

                var rem = qtyToIssue;
                foreach (var layer in working.OrderBy(x => x.ReceivedAtUtc).ThenBy(x => x.CostLayerId))
                {
                    if (rem <= 0) break;
                    var take = Math.Min(layer.RemainingQty, rem);
                    layer.RemainingQty -= take;
                    var lineTotal = Math.Round(take * weightedAvg, 2, MidpointRounding.AwayFromZero);
                    allocations.Add(new CostAllocationOutput
                    {
                        CostLayerId = layer.CostLayerId,
                        SourceDocumentNo = layer.SourceDocumentNo,
                        AllocatedQty = take,
                        UnitCost = weightedAvg,
                        TotalCost = lineTotal
                    });
                    totalCost += lineTotal;
                    rem -= take;
                }

                var remQtyMwac = working.Sum(x => x.RemainingQty);
                return new CostIssueResult
                {
                    CostingMethodUsed = "MWAC",
                    IssuedQty = qtyToIssue,
                    TotalCost = totalCost,
                    EffectiveUnitCost = Math.Round(totalCost / qtyToIssue, 4, MidpointRounding.AwayFromZero),
                    RemainingQty = remQtyMwac,
                    RemainingValuation = Math.Round(remQtyMwac * weightedAvg, 2, MidpointRounding.AwayFromZero),
                    Allocations = allocations
                };
            }
            else if (method == "STANDARD")
            {
                var stdCost = standardUnitCost ?? working.First().EffectiveUnitCost;
                var rem = qtyToIssue;
                foreach (var layer in working.OrderBy(x => x.ReceivedAtUtc).ThenBy(x => x.CostLayerId))
                {
                    if (rem <= 0) break;
                    var take = Math.Min(layer.RemainingQty, rem);
                    layer.RemainingQty -= take;
                    var lineTotal = Math.Round(take * stdCost, 2, MidpointRounding.AwayFromZero);
                    allocations.Add(new CostAllocationOutput
                    {
                        CostLayerId = layer.CostLayerId,
                        SourceDocumentNo = layer.SourceDocumentNo,
                        AllocatedQty = take,
                        UnitCost = stdCost,
                        TotalCost = lineTotal
                    });
                    totalCost += lineTotal;
                    rem -= take;
                }

                var remQtyStd = working.Sum(x => x.RemainingQty);
                return new CostIssueResult
                {
                    CostingMethodUsed = "STANDARD",
                    IssuedQty = qtyToIssue,
                    TotalCost = totalCost,
                    EffectiveUnitCost = stdCost,
                    RemainingQty = remQtyStd,
                    RemainingValuation = Math.Round(remQtyStd * stdCost, 2, MidpointRounding.AwayFromZero),
                    Allocations = allocations
                };
            }
            else
            {
                var ordered = method == "FEFO"
                    ? working.OrderBy(x => x.ExpiryDate.HasValue ? 0 : 1).ThenBy(x => x.ExpiryDate).ThenBy(x => x.ReceivedAtUtc).ThenBy(x => x.CostLayerId)
                    : working.OrderBy(x => x.ReceivedAtUtc).ThenBy(x => x.CostLayerId);

                var rem = qtyToIssue;
                foreach (var layer in ordered)
                {
                    if (rem <= 0) break;
                    var take = Math.Min(layer.RemainingQty, rem);
                    layer.RemainingQty -= take;
                    var lineTotal = Math.Round(take * layer.EffectiveUnitCost, 2, MidpointRounding.AwayFromZero);
                    allocations.Add(new CostAllocationOutput
                    {
                        CostLayerId = layer.CostLayerId,
                        SourceDocumentNo = layer.SourceDocumentNo,
                        AllocatedQty = take,
                        UnitCost = layer.EffectiveUnitCost,
                        TotalCost = lineTotal
                    });
                    totalCost += lineTotal;
                    rem -= take;
                }
            }

            return new CostIssueResult
            {
                CostingMethodUsed = method,
                IssuedQty = qtyToIssue,
                TotalCost = totalCost,
                EffectiveUnitCost = Math.Round(totalCost / qtyToIssue, 4, MidpointRounding.AwayFromZero),
                RemainingQty = working.Sum(x => x.RemainingQty),
                RemainingValuation = Math.Round(working.Sum(x => x.RemainingQty * x.EffectiveUnitCost), 2, MidpointRounding.AwayFromZero),
                Allocations = allocations
            };
        }

        /// <summary>
        /// Tính giá bán gợi ý theo Markup (C * (1 + m/100)) hoặc Target Margin (C / (1 - m/100)).
        /// </summary>
        public static decimal CalculateSuggestedPrice(decimal unitCost, string pricingMode, decimal percent)
        {
            if (unitCost < 0) throw new ArgumentException("Giá vốn không được âm.", nameof(unitCost));
            var mode = (pricingMode ?? "MANUAL").Trim().ToUpperInvariant();
            if (mode == "TARGET_MARGIN")
            {
                if (percent < 0 || percent >= 100)
                    throw new ArgumentException("Biên lợi nhuận mục tiêu (Target Margin %) phải nằm trong [0, 100).", nameof(percent));
                return Math.Round(unitCost / (1m - (percent / 100m)), 0, MidpointRounding.AwayFromZero);
            }
            if (mode is "MARKUP" or "MARKUP_ON_AVG" or "MARKUP_ON_LATEST")
            {
                if (percent < 0)
                    throw new ArgumentException("Tỷ lệ cộng thêm (Markup %) không được âm.", nameof(percent));
                return Math.Round(unitCost * (1m + (percent / 100m)), 0, MidpointRounding.AwayFromZero);
            }
            return unitCost;
        }

        /// <summary>
        /// Tính Lợi nhuận gộp trung thực (KHÔNG kẹp về 0 khi bán lỗ!) và % biên lợi nhuận.
        /// </summary>
        public static (decimal GrossProfit, decimal GrossMarginPct) ComputeGrossMargin(decimal netRevenue, decimal netCogs)
        {
            var gp = Math.Round(netRevenue - netCogs, 2, MidpointRounding.AwayFromZero);
            var pct = netRevenue > 0m
                ? Math.Round((gp / netRevenue) * 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;
            return (gp, pct);
        }

        /// <summary>
        /// Đánh giá Margin Guard Policy tại POS / OrderService (BR-05 & BR-06).
        /// </summary>
        public static MarginGuardDecision EvaluateMarginGuard(
            decimal unitPrice,
            decimal qty,
            decimal lineDiscount,
            decimal allocatedOrderDiscount,
            decimal? estimatedUnitCost,
            decimal? minSellingPrice,
            string policy = "ALLOW_WITH_WARNING",
            bool hasOverridePermission = false,
            string? belowCostReason = null,
            decimal lowMarginThresholdPct = 10m,
            bool revealCostInMessage = false)
        {
            var safeQty = qty <= 0 ? 1m : qty;
            var netUnitPrice = Math.Round(((unitPrice * safeQty) - lineDiscount - allocatedOrderDiscount) / safeQty, 2, MidpointRounding.AwayFromZero);
            var cost = estimatedUnitCost ?? 0m;
            var (gpPerUnit, marginPct) = ComputeGrossMargin(netUnitPrice, cost);

            var isBelowCost = estimatedUnitCost.HasValue && estimatedUnitCost.Value > 0 && netUnitPrice < estimatedUnitCost.Value;
            var isBelowMin = minSellingPrice.HasValue && minSellingPrice.Value > 0 && netUnitPrice < minSellingPrice.Value;

            if (!isBelowCost && !isBelowMin)
            {
                var isLowMargin = estimatedUnitCost.HasValue && estimatedUnitCost.Value > 0 && marginPct < lowMarginThresholdPct;
                return new MarginGuardDecision
                {
                    Allowed = true,
                    WarningLevel = isLowMargin ? "LOW_MARGIN" : "NONE",
                    Message = isLowMargin ? $"Biên lợi nhuận thấp hơn ngưỡng {lowMarginThresholdPct:0.#}%." : null,
                    NetUnitPrice = netUnitPrice,
                    GrossProfitPerUnit = gpPerUnit,
                    GrossMarginPct = marginPct
                };
            }

            var normPolicy = string.IsNullOrWhiteSpace(policy) ? "ALLOW_WITH_WARNING" : policy.Trim().ToUpperInvariant();
            var warnLevel = isBelowCost ? "BELOW_COST" : "BELOW_MIN_PRICE";
            var detailMsg = isBelowCost
                ? (revealCostInMessage
                    ? $"Giá bán thuần ({netUnitPrice:N0} ₫) thấp hơn giá vốn lô xuất ({cost:N0} ₫, lỗ {Math.Abs(gpPerUnit):N0} ₫/đơn vị)."
                    : "Giá bán sau chiết khấu thấp hơn giá vốn quy định (Cảnh báo Margin Guard).")
                : $"Giá bán thuần ({netUnitPrice:N0} ₫) thấp hơn giá sàn tối thiểu ({minSellingPrice!.Value:N0} ₫).";

            if (normPolicy == "BLOCK")
            {
                return new MarginGuardDecision
                {
                    Allowed = false,
                    WarningLevel = warnLevel,
                    ErrorCode = "ERR_BELOW_COST_BLOCKED",
                    Message = $"{detailMsg} Chính sách tổ chức chặn giao dịch bán dưới giá vốn/giá sàn.",
                    NetUnitPrice = netUnitPrice,
                    GrossProfitPerUnit = gpPerUnit,
                    GrossMarginPct = marginPct
                };
            }

            if (normPolicy == "REQUIRE_MANAGER_APPROVAL")
            {
                if (!hasOverridePermission || string.IsNullOrWhiteSpace(belowCostReason))
                {
                    return new MarginGuardDecision
                    {
                        Allowed = false,
                        RequiresApproval = true,
                        WarningLevel = warnLevel,
                        ErrorCode = "ERR_BELOW_COST_APPROVAL_REQUIRED",
                        Message = $"{detailMsg} Yêu cầu quyền duyệt 'pricing.below_cost.override' kèm lý do xả hàng/giảm giá.",
                        NetUnitPrice = netUnitPrice,
                        GrossProfitPerUnit = gpPerUnit,
                        GrossMarginPct = marginPct
                    };
                }
            }

            return new MarginGuardDecision
            {
                Allowed = true,
                WarningLevel = warnLevel,
                Message = detailMsg,
                NetUnitPrice = netUnitPrice,
                GrossProfitPerUnit = gpPerUnit,
                GrossMarginPct = marginPct
            };
        }
    }
}
