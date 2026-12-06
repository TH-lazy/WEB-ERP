using System.Text.RegularExpressions;
using ERP.BuildingBlocks.Exceptions;

namespace ERP.BuildingBlocks.Validation
{
    /// <summary>
    /// Quy tắc kiểm tra dữ liệu Master Data chuẩn hóa toàn hệ thống ERP ELITE (8 ngành nghề):
    /// - Mã code: chỉ gồm chữ cái không dấu A-Z, số 0-9, dấu gạch ngang '-' và gạch dưới '_', dài 2-50 ký tự.
    /// - Mã số thuế (MST) Việt Nam: 10 chữ số hoặc 10 chữ số + '-' + 3 chữ số chi nhánh.
    /// - Giới hạn hợp lệ cho SLA (1.0..5.0), Thuế GTGT (0..100%), Lead Time, MOQ, Hạn mức công nợ.
    /// </summary>
    public static class MasterDataValidator
    {
        private static readonly Regex CodeRegex = new(@"^[A-Z0-9][A-Z0-9_-]{1,49}$", RegexOptions.Compiled);
        private static readonly Regex TaxCodeRegex = new(@"^\d{10}(-\d{3})?$", RegexOptions.Compiled);

        public static string ValidateCode(string? rawCode, string fieldLabel)
        {
            if (string.IsNullOrWhiteSpace(rawCode))
                throw new BusinessException($"{fieldLabel} không được để trống.");

            var normalized = rawCode.Trim().ToUpperInvariant();
            if (!CodeRegex.IsMatch(normalized))
                throw new BusinessException($"{fieldLabel} ('{rawCode}') không hợp lệ: chỉ dùng chữ không dấu A-Z, số 0-9, dấu '-' hoặc '_', không khoảng trắng (2–50 ký tự).");

            return normalized;
        }

        public static string ValidateOptionalCode(string? rawCode, string fieldLabel)
        {
            if (string.IsNullOrWhiteSpace(rawCode))
                return string.Empty;

            return ValidateCode(rawCode, fieldLabel);
        }

        public static void ValidateOptionalTaxCode(string? taxCode)
        {
            if (string.IsNullOrWhiteSpace(taxCode)) return;
            var clean = taxCode.Trim();
            if (!TaxCodeRegex.IsMatch(clean))
                throw new BusinessException($"Mã số thuế (MST) '{clean}' không đúng định dạng Việt Nam (10 số hoặc 10-3 số, VD: 0301445566 hoặc 0301445566-001).");
        }

        public static void ValidateSupplierMetrics(int paymentTermDays, decimal creditLimit, decimal rating, int leadTimeDays, decimal minOrderValue)
        {
            if (paymentTermDays < 0 || paymentTermDays > 365)
                throw new BusinessException("Số ngày công nợ thanh toán phải trong khoảng 0 – 365 ngày.");
            if (creditLimit < 0)
                throw new BusinessException("Hạn mức tín dụng không được âm.");
            if (rating < 1.0m || rating > 5.0m)
                throw new BusinessException("Điểm SLA nhà cung cấp phải trong khoảng 1.0 – 5.0.");
            if (leadTimeDays < 0 || leadTimeDays > 365)
                throw new BusinessException("Thời gian giao hàng dự kiến (Lead time) phải trong khoảng 0 – 365 ngày.");
            if (minOrderValue < 0)
                throw new BusinessException("Giá trị đặt tối thiểu (MOQ) không được âm.");
        }

        public static void ValidateVatRate(decimal vatRate)
        {
            if (vatRate < 0m || vatRate > 100m)
                throw new BusinessException("Mức thuế GTGT mặc định phải nằm trong khoảng 0% – 100%.");
        }

        public static void ValidateProductMetrics(int warrantyMonths, decimal reorderPoint, decimal? defaultPrice = null)
        {
            if (warrantyMonths < 0 || warrantyMonths > 240)
                throw new BusinessException("Thời hạn bảo hành phải nằm trong khoảng 0 – 240 tháng.");
            if (reorderPoint < 0)
                throw new BusinessException("Mức tồn kho tối thiểu (Reorder point) không được âm.");
            if (defaultPrice.HasValue && defaultPrice.Value < 0)
                throw new BusinessException("Giá bán mặc định không được âm.");
        }
    }
}
