namespace OrderService.Models
{
    public class TradingGridLineRequest
    {
        public string LineType { get; set; } = "SALE"; // SALE | BUYBACK
        public string? WarehouseRef { get; set; }
        public Guid? ProductRef { get; set; }
        public Guid? VariantRef { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "PCS";
        public string? CertificateNo { get; set; }
        public string? ItemGroupName { get; set; }
        public string? MaterialTypeName { get; set; }
        public string? ModelCode { get; set; }
        public decimal Qty { get; set; } = 1m;
        public decimal? GrossWeight { get; set; }
        public decimal? StoneWeight { get; set; }
        public decimal? NetWeight { get; set; }
        public decimal? SizeAdjustWeight { get; set; }
        public decimal? StoneSizeAdjust { get; set; }
        public decimal LaborFee { get; set; }
        public decimal StoneFee { get; set; }
        public decimal CraftFee { get; set; }
        public decimal? PurityPercent { get; set; }
        public bool ApplyPurityFactor { get; set; }
        public decimal? ValueRetentionPct { get; set; }
        public decimal BuybackDeduction { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineDiscount { get; set; }
        public decimal TaxRate { get; set; }
        public string? LineNotes { get; set; }
    }

    public class TradingPaymentItemRequest
    {
        public string PaymentMethod { get; set; } = "CASH"; // CASH | CARD | VIETQR | BANK_TRANSFER | CASH_PAYOUT | BANK_TRANSFER_OUT
        public string PaymentDirection { get; set; } = "INBOUND"; // INBOUND | OUTBOUND
        public decimal Amount { get; set; }
        public decimal? TenderedAmount { get; set; }
        public string? ProviderName { get; set; }
        public string? ProviderTxnId { get; set; }
    }

    public class TradingSettleRequest
    {
        public Guid IdempotencyKey { get; set; } = Guid.NewGuid();
        public string TradingProfileCode { get; set; } = "GOLD_TRADING"; // GOLD_TRADING | TECH_TRADE_IN | WHOLESALE_B2B
        public string WarehouseRef { get; set; } = "HCM-MAIN";
        public Guid? CustomerId { get; set; }
        public string? CustomerRef { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public Guid? SalespersonUserId { get; set; }
        public string? SalespersonName { get; set; }
        public Guid? PreOrderRefId { get; set; }
        public string? PreOrderNoSnapshot { get; set; }
        public string RoundingMode { get; set; } = "KEEP"; // KEEP | ROUND_1000 | FLOOR_1000 | CEIL_1000
        public decimal PrepaidAppliedAmount { get; set; }
        public decimal PreviousDebtSnapshot { get; set; }
        public decimal ExtraMaterialAmount { get; set; }
        public decimal ExtraLaborAmount { get; set; }
        public decimal OrderDiscountPct { get; set; }
        public decimal OrderDiscountAmount { get; set; }
        public int LoyaltyPointsRedeemed { get; set; }
        public decimal LoyaltyPointToVndRate { get; set; } = 1000m;
        public string? Notes { get; set; }
        public List<TradingGridLineRequest> SaleLines { get; set; } = new();
        public List<TradingGridLineRequest> BuybackLines { get; set; } = new();
        public List<TradingPaymentItemRequest> Payments { get; set; } = new();
    }

    public sealed record ComputedTradingLine(
        int LineNumber,
        string LineType,
        TradingGridLineRequest Source,
        decimal? NetWeight,
        decimal? EffectiveWeight,
        decimal TaxAmount,
        decimal LineTotal);

    public sealed record TradingSettlementCalculation(
        string TransactionType,
        decimal SaleSubTotal,
        decimal BuybackTotal,
        decimal RemainderBeforeAdjust,
        decimal LineDiscountTotal,
        decimal OrderPercentDiscount,
        decimal EffectiveOrderDiscount,
        decimal LoyaltyDiscountAmount,
        decimal TotalTaxAmount,
        decimal GrandTotal,
        decimal NetSettlementAmount,
        decimal TotalPaidAmount,
        decimal DebtCreatedAmount,
        IReadOnlyList<ComputedTradingLine> ComputedLines);
}
