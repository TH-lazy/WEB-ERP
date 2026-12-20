namespace OrderService.Models
{
    public class CreateOrderLineRequest
    {
        public string? WarehouseRef { get; set; } // Cho phép tách nhiều kho trên từng dòng
        public string LineType { get; set; } = "SALE"; // SALE | BUYBACK
        public Guid ProductRef { get; set; }
        public Guid VariantRef { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public string? MatchedCodeSnapshot { get; set; }
        public string ProductNameSnapshot { get; set; } = string.Empty;
        public string UnitCodeSnapshot { get; set; } = "PCS";
        public string? BaseUnitCodeSnapshot { get; set; }
        public decimal? BaseQtySnapshot { get; set; }
        public decimal ConversionFactorSnapshot { get; set; } = 1m;
        public string PricingModeSnapshot { get; set; } = "FIXED";
        public string? PricingParametersJson { get; set; }
        public decimal Qty { get; set; }
        public decimal OriginalUnitPrice { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal? UnitCostSnapshot { get; set; }
        public decimal? MinSellingPrice { get; set; }
        public string? SerialNo { get; set; }
        public decimal LineDiscount { get; set; }
        public decimal TaxRate { get; set; } = 10m; // Hỗ trợ đa thuế suất 0 / 5 / 8 / 10%
    }

    public class CreateOrderRequest
    {
        public Guid IdempotencyKey { get; set; } = Guid.NewGuid(); // Chống tạo trùng đơn
        public Guid? OriginalOrderId { get; set; } // Liên kết đơn đổi hàng (Exchange)
        public string Channel { get; set; } = "POS";
        public string? TransactionType { get; set; } // SALE | BUYBACK | TRADE_IN (auto-inferred if omitted)
        public Guid OrganizationId { get; set; } = Guid.Parse("60000000-0000-0000-0000-000000000001");
        public string? BranchCode { get; set; }
        public string WarehouseRef { get; set; } = "HCM-MAIN";
        public string? CustomerRef { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? ShippingAddress { get; set; }
        public string CurrencyCode { get; set; } = "VND";
        public decimal ExchangeRate { get; set; } = 1m;
        public string? PromotionCode { get; set; }
        public decimal OrderDiscountAmount { get; set; } // Voucher cấp đơn (sẽ phân bổ Proration xuống từng dòng)
        public decimal ShippingFee { get; set; }
        public int ReservationMinutes { get; set; } = 30;
        public string? Notes { get; set; }
        public string? PreferredPaymentMethod { get; set; }
        public string? BelowCostReason { get; set; }
        public string? BelowCostPolicy { get; set; }
        public string? CostingMethodOverride { get; set; }
        public bool AutoIssueOnPos { get; set; } = true;
        public string? CreatedBy { get; set; } = "system";
        public List<CreateOrderLineRequest> Lines { get; set; } = new();
    }

    public class CancelOrderRequest
    {
        public string? Reason { get; set; }
        public string? Actor { get; set; } = "system";
    }

    public class ConfirmOrderRequest
    {
        public string? WarehouseRef { get; set; }
        public decimal? ShippingFee { get; set; }
        public decimal? OrderDiscountAmount { get; set; }
        public string? AdminNote { get; set; }
        public string? Actor { get; set; }
    }

    public class CompleteOrderRequest
    {
        public string? Note { get; set; }
        public string? Actor { get; set; }
    }

    public class OrderQueueSummaryDto
    {
        public int PendingWebCount { get; set; }
        public int PendingConfirmationCount { get; set; }
        public int ConfirmedCount { get; set; }
        public int ReservedCount { get; set; }
        public int ShippedCount { get; set; }
        public int CompletedCount { get; set; }
        public int CancelledCount { get; set; }
        public int AllCount { get; set; }
    }

    public class OrderPagedResult : ERP.BuildingBlocks.Common.PagedResult<dynamic>
    {
        public OrderQueueSummaryDto? Summary { get; set; }
    }

    public class ShipOrderLineRequest
    {
        public Guid OrderLineId { get; set; }
        public decimal ShipQty { get; set; }
        public string? SerialNo { get; set; }
        public string? LotNumber { get; set; }
    }

    public sealed record BulkReserveLinePayload(
        Guid MessageId,
        string WarehouseRef,
        int RefLine,
        Guid VariantRef,
        string SkuCode,
        decimal Qty);

    public sealed record IssueOrderLinePayload(
        Guid MessageId,
        string RefNo,
        string WarehouseRef,
        int RefLine,
        Guid VariantRef,
        decimal Qty,
        string? CostingMethodOverride,
        string? SerialNo,
        string? LotNumber,
        bool ConsumeReservation);

    public class ShipOrderRequest
    {
        public string WarehouseRef { get; set; } = "HCM-MAIN";
        public string? CarrierCode { get; set; }
        public string? TrackingNo { get; set; }
        public decimal CodAmount { get; set; }
        public string? CostingMethodOverride { get; set; }
        public string? Actor { get; set; } = "system";
        public List<ShipOrderLineRequest> Lines { get; set; } = new();
    }

    public class ReturnLineRequest
    {
        public Guid OrderLineId { get; set; }
        public decimal ReturnQty { get; set; }
        public string RestockType { get; set; } = "SELLABLE"; // SELLABLE / QUARANTINE / SCRAP
        public string? ItemCondition { get; set; }
    }

    public class CreateReturnRequest
    {
        public string? Reason { get; set; }
        public string? Actor { get; set; } = "system";
        public List<ReturnLineRequest> Lines { get; set; } = new();
    }

    public class RecordPaymentRequest
    {
        public Guid OrderId { get; set; }
        public Guid IdempotencyKey { get; set; } = Guid.NewGuid(); // Chống Double Charge
        public string PaymentMethod { get; set; } = "CASH"; // CASH / VIETQR / VNPAY / CARD / COD / LOYALTY / CASH_PAYOUT / BANK_TRANSFER_OUT
        public string PaymentDirection { get; set; } = "INBOUND"; // INBOUND | OUTBOUND
        public string? ProviderName { get; set; }
        public string? ProviderTxnId { get; set; }
        public decimal ExpectedAmount { get; set; }
        public decimal ActualReceivedAmount { get; set; } // Phát hiện Underpayment / Overpayment
        public decimal? TenderedAmount { get; set; } // Tiền khách đưa tại POS
        public decimal GatewayFee { get; set; }
        public string? CreatedBy { get; set; } = "system";
    }

    public class PaymentWebhookRequest
    {
        public string ProviderName { get; set; } = string.Empty;
        public string ProviderEventId { get; set; } = string.Empty;
        public string ProviderTxnId { get; set; } = string.Empty;
        public string OrderNo { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal GatewayFee { get; set; }
        public string Status { get; set; } = "CAPTURED"; // CAPTURED / FAILED / CHARGEBACK
        public bool SignatureVerified { get; set; } = true;
        public string? RawPayload { get; set; }
    }

    public class CreateRefundRequest
    {
        public Guid IdempotencyKey { get; set; } = Guid.NewGuid();
        public Guid? ReturnId { get; set; }
        public decimal RefundAmount { get; set; }
        public string? ProviderRefundId { get; set; }
        public string? Reason { get; set; }
        public string? CreatedBy { get; set; } = "system";
    }
}
