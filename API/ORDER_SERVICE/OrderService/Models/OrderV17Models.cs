using System.ComponentModel.DataAnnotations;

namespace OrderService.Models
{
    public sealed class UpsertPromotionRequest
    {
        [Required, StringLength(50, MinimumLength = 2)]
        public string PromoCode { get; set; } = string.Empty;

        [Required, StringLength(200, MinimumLength = 2)]
        public string PromoName { get; set; } = string.Empty;

        [Required]
        public string DiscountType { get; set; } = "PERCENT"; // PERCENT | FIXED_AMOUNT | FREE_SHIPPING

        [Range(0, 1_000_000_000)]
        public decimal DiscountValue { get; set; }

        public decimal? MaxDiscountCap { get; set; }
        public decimal MinOrderAmount { get; set; }
        public int? MaxTotalUses { get; set; }
        public int MaxUsesPerCustomer { get; set; } = 5;
        public string ApplicableChannel { get; set; } = "ALL";
        public DateTime? ValidFromUtc { get; set; }
        public DateTime? ValidToUtc { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class EvaluatePromotionRequest
    {
        public Guid? OrganizationId { get; set; }
        [Required]
        public string PromoCode { get; set; } = string.Empty;
        [Range(0, 100_000_000_000)]
        public decimal Subtotal { get; set; }
        public decimal ShippingFee { get; set; }
        public string Channel { get; set; } = "WEB";
        public string? CustomerRef { get; set; }
    }

    public sealed class PromotionEvaluationResult
    {
        public bool IsValid { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal ShippingDiscount { get; set; }
        public string Message { get; set; } = string.Empty;
        public Guid? PromotionId { get; set; }
        public string PromoCode { get; set; } = string.Empty;
        public string? DiscountType { get; set; }
    }

    public sealed class QuarantineDecisionRequest
    {
        [Required]
        public string Decision { get; set; } = "APPROVED"; // APPROVED | REJECTED
        public string? Reason { get; set; }
    }

    public sealed class OpenPosShiftRequest
    {
        public string? BranchCode { get; set; } = "HQ";
        public string? RegisterCode { get; set; } = "POS-01";
        [Range(0, 100_000_000_000)]
        public decimal OpeningCash { get; set; }
        public string? OpeningNote { get; set; }
    }

    public sealed class PosShiftCashMovementRequest
    {
        [Required]
        public string MovementType { get; set; } = "PAY_OUT"; // PAY_IN | PAY_OUT
        [Range(1, 100_000_000_000)]
        public decimal Amount { get; set; }
        [Required, StringLength(400, MinimumLength = 2)]
        public string Reason { get; set; } = string.Empty;
    }

    public sealed class ClosePosShiftRequest
    {
        [Range(0, 100_000_000_000)]
        public decimal CountedCash { get; set; }
        public string? ClosingNote { get; set; }
    }

    public sealed class ShippingQuoteApiRequest
    {
        public string CarrierCode { get; set; } = "GHN";
        public string FromProvince { get; set; } = "TP.HCM";
        public string ToProvince { get; set; } = "TP.HCM";
        public int WeightGrams { get; set; } = 500;
        public decimal CodAmountVnd { get; set; }
        public decimal DeclaredValueVnd { get; set; }
    }
}
