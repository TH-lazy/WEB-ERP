using System.ComponentModel.DataAnnotations;

namespace OrderService.Models
{
    public class UpsertDiningZoneRequest
    {
        public Guid? ZoneId { get; set; }

        [StringLength(50, ErrorMessage = "Mã chi nhánh tối đa 50 ký tự.")]
        public string BranchCode { get; set; } = "HQ";

        [Required(ErrorMessage = "Mã khu vực không được để trống.")]
        [StringLength(30, MinimumLength = 1, ErrorMessage = "Mã khu vực phải từ 1 đến 30 ký tự.")]
        public string ZoneCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên khu vực không được để trống.")]
        [StringLength(120, MinimumLength = 1, ErrorMessage = "Tên khu vực phải từ 1 đến 120 ký tự.")]
        public string ZoneName { get; set; } = string.Empty;

        [Range(0, 9999, ErrorMessage = "Thứ tự hiển thị phải từ 0 đến 9999.")]
        public int DisplayOrder { get; set; } = 10;
    }

    public class UpsertDiningTableRequest
    {
        public Guid? TableId { get; set; }

        [StringLength(50, ErrorMessage = "Mã chi nhánh tối đa 50 ký tự.")]
        public string BranchCode { get; set; } = "HQ";

        [Required(ErrorMessage = "Bắt buộc chọn khu vực bàn.")]
        public Guid ZoneId { get; set; }

        [Required(ErrorMessage = "Mã bàn không được để trống.")]
        [StringLength(30, MinimumLength = 1, ErrorMessage = "Mã bàn phải từ 1 đến 30 ký tự.")]
        public string TableCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên bàn không được để trống.")]
        [StringLength(100, MinimumLength = 1, ErrorMessage = "Tên bàn phải từ 1 đến 100 ký tự.")]
        public string TableName { get; set; } = string.Empty;

        [Range(1, 100, ErrorMessage = "Số ghế phải từ 1 đến 100.")]
        public int SeatCapacity { get; set; } = 4;

        [Required]
        [RegularExpression("^(SQUARE|ROUND|RECT)$", ErrorMessage = "Hình dạng bàn phải là SQUARE, ROUND hoặc RECT.")]
        public string Shape { get; set; } = "SQUARE";
    }

    public class OpenTabRequest
    {
        [StringLength(50, ErrorMessage = "Mã kho tối đa 50 ký tự.")]
        public string? WarehouseRef { get; set; }

        [Range(1, 200, ErrorMessage = "Số khách phải từ 1 đến 200.")]
        public int GuestCount { get; set; } = 2;

        [Required]
        [StringLength(20, MinimumLength = 1, ErrorMessage = "Kênh phục vụ tối đa 20 ký tự.")]
        public string Channel { get; set; } = "DINE_IN";
    }

    public class FnbSelectedModifierInput
    {
        [Required]
        [StringLength(50, MinimumLength = 1)]
        public string OptionCode { get; set; } = string.Empty;

        [Required]
        [StringLength(150, MinimumLength = 1)]
        public string OptionName { get; set; } = string.Empty;

        [Range(0, 1000000000, ErrorMessage = "Phụ thu topping không được âm.")]
        public decimal ExtraPrice { get; set; }

        [StringLength(30)]
        public string IngredientAction { get; set; } = "NONE";

        public Guid? TargetIngredientVariantId { get; set; }
        public Guid? IngredientVariantId { get; set; }

        [StringLength(50)]
        public string? IngredientSku { get; set; }

        [StringLength(200)]
        public string? IngredientName { get; set; }

        [Range(0, 1000000)]
        public decimal IngredientQty { get; set; }

        [StringLength(30)]
        public string IngredientUnitCode { get; set; } = "GRAM";
    }

    public class FnbOrderLineInput
    {
        [Required(ErrorMessage = "Thiếu ProductRef.")]
        public Guid ProductRef { get; set; }

        [Required(ErrorMessage = "Thiếu VariantRef.")]
        public Guid VariantRef { get; set; }

        [StringLength(50, ErrorMessage = "Mã SKU tối đa 50 ký tự.")]
        public string SkuCode { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Tên món tối đa 200 ký tự.")]
        public string ProductName { get; set; } = string.Empty;

        [StringLength(30, ErrorMessage = "Đơn vị tính tối đa 30 ký tự.")]
        public string UnitCode { get; set; } = "CUP";

        [Range(0.001, 10000, ErrorMessage = "Số lượng phải lớn hơn 0 và không vượt quá 10.000.")]
        public decimal Qty { get; set; } = 1m;

        [Range(0, 10000000000, ErrorMessage = "Đơn giá không được âm.")]
        public decimal UnitPrice { get; set; }

        public string? ModifiersJson { get; set; }

        [StringLength(500, ErrorMessage = "Mô tả topping tối đa 500 ký tự.")]
        public string? ModifiersText { get; set; }

        public List<FnbSelectedModifierInput>? Modifiers { get; set; }

        [StringLength(500, ErrorMessage = "Ghi chú món tối đa 500 ký tự.")]
        public string? LineNotes { get; set; }

        [StringLength(30, ErrorMessage = "Mã trạm bếp tối đa 30 ký tự.")]
        public string PrepStationCode { get; set; } = "BAR";
    }

    public class AddRoundRequest
    {
        public Guid? IdempotencyKey { get; set; }

        [StringLength(50, ErrorMessage = "Mã chi nhánh tối đa 50 ký tự.")]
        public string BranchCode { get; set; } = "HQ";

        [Required(ErrorMessage = "Danh sách món không được trống.")]
        [MinLength(1, ErrorMessage = "Đợt gọi món phải có ít nhất 1 món.")]
        public List<FnbOrderLineInput> Lines { get; set; } = new();
    }

    public class VoidFnbLineRequest
    {
        [Required(ErrorMessage = "Bắt buộc nhập lý do hủy món.")]
        [StringLength(300, MinimumLength = 2, ErrorMessage = "Lý do hủy món phải từ 2 đến 300 ký tự.")]
        public string VoidReason { get; set; } = string.Empty;
    }

    public class TablePairRequest
    {
        [Required(ErrorMessage = "Thiếu mã bàn nguồn.")]
        public Guid SourceTableId { get; set; }

        [Required(ErrorMessage = "Thiếu mã bàn đích.")]
        public Guid TargetTableId { get; set; }
    }

    public class SplitBillRequest
    {
        [Required(ErrorMessage = "Danh sách dòng món tách bill không được trống.")]
        [MinLength(1, ErrorMessage = "Phải chọn ít nhất 1 dòng món để tách bill.")]
        public List<Guid> OrderLineIds { get; set; } = new();
    }

    public class FnbCheckoutRequest
    {
        public Guid? IdempotencyKey { get; set; }

        [StringLength(50, ErrorMessage = "Mã kho tối đa 50 ký tự.")]
        public string? WarehouseCode { get; set; }

        [Required(ErrorMessage = "Phương thức thanh toán không được trống.")]
        [StringLength(30, MinimumLength = 1, ErrorMessage = "Phương thức thanh toán tối đa 30 ký tự.")]
        public string PaymentMethod { get; set; } = "CASH";

        [Range(0, 100000000000, ErrorMessage = "Số tiền khách thanh toán không được âm.")]
        public decimal PaidAmount { get; set; }

        [Range(0, 100000000000, ErrorMessage = "Số tiền giảm giá không được âm.")]
        public decimal DiscountAmount { get; set; }
    }

    public class UpdateKdsStatusRequest
    {
        [Required(ErrorMessage = "Trạng thái KDS mới không được để trống.")]
        [RegularExpression("^(IN_PROGRESS|READY|BUMPED|VOIDED)$", ErrorMessage = "Trạng thái KDS phải là IN_PROGRESS, READY, BUMPED hoặc VOIDED.")]
        public string NewStatus { get; set; } = "IN_PROGRESS";
    }

    public sealed class ServerCatalogPriceSnapshot
    {
        public Guid ProductId { get; set; }
        public Guid VariantId { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string PrepStationCode { get; set; } = "BAR";
        public string UnitCode { get; set; } = "CUP";
        public decimal EffectivePrice { get; set; }
    }

    public sealed class DeferredBomBackflushPayload
    {
        public Guid MessageId { get; set; }
        public Guid OrganizationId { get; set; }
        public Guid OrderId { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public string WarehouseCode { get; set; } = "WH-FNB";
        public string Channel { get; set; } = "DINE_IN";
        public List<DeferredBomLineItem> Lines { get; set; } = new();
    }

    public sealed class DeferredBomLineItem
    {
        public Guid VariantRef { get; set; }
        public decimal Qty { get; set; }
        public string? ModifiersJson { get; set; }
    }
}
