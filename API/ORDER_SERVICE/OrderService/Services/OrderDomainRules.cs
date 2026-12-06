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
        decimal NetLineTotal,
        bool IsBuyback = false
    );

    public static class OrderDomainRules
    {
        private static readonly Dictionary<string, HashSet<string>> AllowedOrderTransitions = new(StringComparer.OrdinalIgnoreCase)
        {
            ["PENDING_CONFIRMATION"] = new() { "CONFIRMED", "CANCELLED" },
            ["PENDING_RESERVE"] = new() { "RESERVED", "CANCELLED" },
            ["RESERVED"] = new() { "CONFIRMED", "PARTIAL_SHIPPED", "SHIPPED", "CANCELLED" },
            ["CONFIRMED"] = new() { "PARTIAL_SHIPPED", "SHIPPED", "COMPLETED", "CANCELLED" },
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

        public static bool IsDeferredReserveChannel(string? channel, string? transactionType)
        {
            var ch = (channel ?? string.Empty).Trim().ToUpperInvariant();
            var tx = (transactionType ?? "SALE").Trim().ToUpperInvariant();
            return ch == "WEB" && tx != "BUYBACK";
        }

        public static bool CanCustomerCancelOrder(string? currentStatus)
        {
            return string.Equals((currentStatus ?? string.Empty).Trim(), "PENDING_CONFIRMATION", StringComparison.OrdinalIgnoreCase);
        }

        public static bool RequiresInventoryReleaseOnCancel(string? fromStatus)
        {
            var st = (fromStatus ?? string.Empty).Trim().ToUpperInvariant();
            return st is not ("PENDING_CONFIRMATION" or "PENDING_RESERVE");
        }

        /// <summary>
        /// DEF-V10-001: Chặn tuyệt đối ghi nhận thanh toán đối với đơn đang ở trạng thái PENDING_CONFIRMATION
        /// hoặc PENDING_RESERVE (chưa xác nhận & chưa giữ chỗ tồn kho) nhằm bảo toàn đồng nhất GL/BI/Inventory.
        /// </summary>
        public static bool CanRecordPaymentForOrderStatus(string? orderStatus)
        {
            var st = (orderStatus ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(st))
                return false;
            return st is not ("PENDING_CONFIRMATION" or "PENDING_RESERVE");
        }

        public static string ResolveTransactionType(string? requestedType, IReadOnlyList<CreateOrderLineRequest> lines)
        {
            var hasSale = lines.Any(l => !string.Equals(l.LineType, "BUYBACK", StringComparison.OrdinalIgnoreCase));
            var hasBuyback = lines.Any(l => string.Equals(l.LineType, "BUYBACK", StringComparison.OrdinalIgnoreCase));

            if (hasSale && hasBuyback) return "TRADE_IN";
            if (hasBuyback) return "BUYBACK";

            if (!string.IsNullOrWhiteSpace(requestedType))
            {
                var norm = requestedType.Trim().ToUpperInvariant();
                if (norm is "SALE" or "BUYBACK" or "TRADE_IN") return norm;
            }
            return "SALE";
        }

        /// <summary>
        /// Phân bổ Voucher cấp đơn (Proration) xuống từng dòng hàng SALE theo tỷ lệ doanh thu,
        /// gộp phần dư làm tròn vào dòng SALE cuối để tổng không bao giờ lệch dù 1 đồng.
        /// Dòng BUYBACK (thu mua / thu đổi theo BuyPrice) không nhận voucher giảm giá bán hàng.
        /// </summary>
        public static List<ComputedOrderLine> ComputeLinesWithProration(
            IReadOnlyList<CreateOrderLineRequest> lines,
            string defaultWarehouse,
            decimal orderDiscountAmount)
        {
            var preLines = lines.Select((line, idx) =>
            {
                var isBuyback = string.Equals(line.LineType, "BUYBACK", StringComparison.OrdinalIgnoreCase);
                var gross = Math.Round(line.Qty * line.UnitPrice - line.LineDiscount, 2, MidpointRounding.AwayFromZero);
                return (
                    Index: idx + 1,
                    Warehouse: string.IsNullOrWhiteSpace(line.WarehouseRef) ? defaultWarehouse : line.WarehouseRef.Trim(),
                    Line: line,
                    Gross: Math.Max(0m, gross),
                    IsBuyback: isBuyback
                );
            }).ToList();

            var saleIndices = preLines
                .Select((item, pos) => (item, pos))
                .Where(x => !x.item.IsBuyback)
                .Select(x => x.pos)
                .ToList();

            var totalSaleGross = preLines.Where(x => !x.IsBuyback).Sum(x => x.Gross);
            var cappedDiscount = Math.Min(Math.Max(0m, orderDiscountAmount), totalSaleGross);
            var remainingDiscount = cappedDiscount;
            var lastSalePos = saleIndices.Count > 0 ? saleIndices[^1] : -1;
            var result = new List<ComputedOrderLine>(preLines.Count);

            for (var i = 0; i < preLines.Count; i++)
            {
                var item = preLines[i];
                decimal allocated = 0m;

                if (!item.IsBuyback && cappedDiscount > 0 && totalSaleGross > 0)
                {
                    if (i == lastSalePos)
                    {
                        allocated = remainingDiscount;
                    }
                    else
                    {
                        allocated = Math.Round(cappedDiscount * (item.Gross / totalSaleGross), 2, MidpointRounding.AwayFromZero);
                        allocated = Math.Min(allocated, remainingDiscount);
                        remainingDiscount -= allocated;
                    }
                }

                var taxable = Math.Max(0m, item.Gross - allocated);
                var taxRate = item.IsBuyback ? 0m : item.Line.TaxRate;
                var tax = Math.Round(taxable * (taxRate / 100m), 2, MidpointRounding.AwayFromZero);
                var netTotal = taxable + tax;

                result.Add(new ComputedOrderLine(item.Index, item.Warehouse, item.Line, item.Gross, allocated, tax, netTotal, item.IsBuyback));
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
