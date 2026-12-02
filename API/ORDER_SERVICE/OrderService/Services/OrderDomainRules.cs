using OrderService.Models;

namespace OrderService.Services
{
    public record ComputedOrderLine(
        int LineNumber,
        string WarehouseRef,
        CreateOrderLineRequest Raw,
        decimal GrossAmount,
        decimal AllocatedOrderDiscount,
        decimal TaxAmount,
        decimal NetLineTotal
    );

    public static class OrderDomainRules
    {
        private static readonly Dictionary<string, HashSet<string>> AllowedOrderTransitions = new(StringComparer.OrdinalIgnoreCase)
        {
            ["PENDING_RESERVE"] = new() { "RESERVED", "CANCELLED" },
            ["RESERVED"] = new() { "CONFIRMED", "PARTIAL_SHIPPED", "SHIPPED", "CANCELLED" },
            ["CONFIRMED"] = new() { "PARTIAL_SHIPPED", "SHIPPED", "CANCELLED" },
            ["PARTIAL_SHIPPED"] = new() { "PARTIAL_SHIPPED", "SHIPPED", "COMPLETED", "RETURNED" },
            ["SHIPPED"] = new() { "COMPLETED", "RETURNED" },
            ["COMPLETED"] = new() { "RETURNED" },
            ["CANCELLED"] = new() { "PAID_OUT_OF_STOCK" }, // Late webhook phát hiện khách đã chuyển tiền sau khi hủy
            ["PAID_OUT_OF_STOCK"] = new() { "CANCELLED" }
        };

        public static bool CanTransitionOrder(string fromStatus, string toStatus)
        {
            return AllowedOrderTransitions.TryGetValue(fromStatus, out var targets) && targets.Contains(toStatus);
        }

        /// <summary>
        /// Phân bổ Voucher cấp đơn (Proration) xuống từng dòng hàng theo tỷ lệ doanh thu,
        /// gộp phần dư làm tròn vào dòng cuối để tổng không bao giờ lệch dù 1 đồng.
        /// </summary>
        public static List<ComputedOrderLine> ComputeLinesWithProration(
            IReadOnlyList<CreateOrderLineRequest> lines,
            string defaultWarehouse,
            decimal orderDiscountAmount)
        {
            var preLines = lines.Select((line, idx) =>
            {
                var gross = Math.Round(line.Qty * line.UnitPrice - line.LineDiscount, 2, MidpointRounding.AwayFromZero);
                return (Index: idx + 1, Warehouse: string.IsNullOrWhiteSpace(line.WarehouseRef) ? defaultWarehouse : line.WarehouseRef.Trim(), Line: line, Gross: Math.Max(0m, gross));
            }).ToList();

            var totalGross = preLines.Sum(x => x.Gross);
            var cappedDiscount = Math.Min(Math.Max(0m, orderDiscountAmount), totalGross);
            var remainingDiscount = cappedDiscount;
            var result = new List<ComputedOrderLine>(preLines.Count);

            for (var i = 0; i < preLines.Count; i++)
            {
                var item = preLines[i];
                decimal allocated;
                if (cappedDiscount <= 0 || totalGross <= 0)
                {
                    allocated = 0m;
                }
                else if (i == preLines.Count - 1)
                {
                    // Dồn phần dư làm tròn vào dòng cuối cùng
                    allocated = remainingDiscount;
                }
                else
                {
                    allocated = Math.Round(cappedDiscount * (item.Gross / totalGross), 2, MidpointRounding.AwayFromZero);
                    allocated = Math.Min(allocated, remainingDiscount);
                    remainingDiscount -= allocated;
                }

                var taxable = Math.Max(0m, item.Gross - allocated);
                var tax = Math.Round(taxable * (item.Line.TaxRate / 100m), 2, MidpointRounding.AwayFromZero);
                var netTotal = taxable + tax;

                result.Add(new ComputedOrderLine(item.Index, item.Warehouse, item.Line, item.Gross, allocated, tax, netTotal));
            }

            return result;
        }

        public static string ResolveOrderPaymentStatus(decimal grandTotal, decimal paidAmount, decimal refundedAmount)
        {
            if (refundedAmount > 0 && refundedAmount >= paidAmount) return "REFUNDED";
            if (refundedAmount > 0) return "PARTIAL_REFUNDED";
            if (paidAmount <= 0) return "UNPAID";
            if (paidAmount < grandTotal) return "PARTIAL_PAID";
            if (paidAmount > grandTotal) return "OVERPAID";
            return "PAID";
        }
    }
}
