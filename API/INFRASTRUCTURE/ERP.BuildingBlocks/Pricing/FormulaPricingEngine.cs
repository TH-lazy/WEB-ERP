namespace ERP.BuildingBlocks.Pricing;

/// <summary>
/// Động cơ tính giá bán biến động theo công thức & bảng giá theo thời điểm (V6.3):
/// - Ngành Vàng bạc / Đá quý: (Trọng lượng × Đơn giá vàng phiên × (1 + Hao hụt%)) + Tiền công + Tiền hột + Tiền chế tác − Chiết khấu + VAT
/// - Ngành Thịt / Cá / Rau cân ký: (Trọng lượng thực cân × Đơn giá ngày/khung giờ) + Phí sơ chế / cắt nhỏ / đóng khay − Chiết khấu + VAT
/// - Công thức tùy chỉnh đa ngành (may đo, cắt vật tư theo m²/kg/chỉ).
/// </summary>
public static class FormulaPricingEngine
{
    public sealed class CalculationInput
    {
        public string FormulaType { get; set; } = "JEWELRY_GOLD_CRAFT"; // JEWELRY_GOLD_CRAFT | FRESH_WEIGHT_PREP | CUSTOM_WEIGHT_FEE
        public string ItemName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "CHI";
        public decimal Weight { get; set; } = 1m;
        public decimal UnitPrice { get; set; }
        public decimal WastagePercent { get; set; }
        public decimal LaborFee { get; set; }
        public decimal StoneFee { get; set; }
        public decimal CraftFee { get; set; }
        public decimal PrepFee { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxRate { get; set; }
    }

    public sealed class CalculationResult
    {
        public string FormulaType { get; set; } = string.Empty;
        public string UnitCode { get; set; } = string.Empty;
        public decimal Weight { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal BaseMaterialAmount { get; set; }
        public decimal WastageAmount { get; set; }
        public decimal TotalFees { get; set; }
        public decimal SubTotalBeforeDiscount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxableAmount { get; set; }
        public decimal TaxRate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal GrandTotal { get; set; }
        public string BreakdownText { get; set; } = string.Empty;
    }

    public static CalculationResult Calculate(CalculationInput input)
    {
        if (input == null)
            throw new ArgumentNullException(nameof(input));
        if (input.Weight <= 0)
            throw new ArgumentOutOfRangeException(nameof(input.Weight), "Trọng lượng / số lượng phải lớn hơn 0.");
        if (input.UnitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(input.UnitPrice), "Đơn giá thời điểm không được âm.");
        if (input.WastagePercent < 0 || input.WastagePercent > 30)
            throw new ArgumentOutOfRangeException(nameof(input.WastagePercent), "Tỷ lệ hao hụt phải nằm trong khoảng 0% đến 30%.");
        if (input.LaborFee < 0 || input.StoneFee < 0 || input.CraftFee < 0 || input.PrepFee < 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Các khoản tiền công, tiền hột, tiền chế tác hoặc phí sơ chế không được âm.");
        if (input.DiscountAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(input.DiscountAmount), "Chiết khấu không được âm.");
        if (input.TaxRate < 0 || input.TaxRate > 0.30m)
            throw new ArgumentOutOfRangeException(nameof(input.TaxRate), "Thuế suất VAT phải nằm trong khoảng 0% đến 30%.");

        var baseMaterial = Math.Round(input.Weight * input.UnitPrice, 0, MidpointRounding.AwayFromZero);
        var wastage = Math.Round(baseMaterial * (input.WastagePercent / 100m), 0, MidpointRounding.AwayFromZero);
        var totalFees = Math.Round(input.LaborFee + input.StoneFee + input.CraftFee + input.PrepFee, 0, MidpointRounding.AwayFromZero);
        var subTotal = baseMaterial + wastage + totalFees;

        var effectiveDiscount = Math.Min(Math.Round(input.DiscountAmount, 0, MidpointRounding.AwayFromZero), subTotal);
        var taxable = Math.Max(0m, subTotal - effectiveDiscount);
        var taxAmount = Math.Round(taxable * input.TaxRate, 0, MidpointRounding.AwayFromZero);
        var grandTotal = taxable + taxAmount;

        var parts = new List<string>
        {
            $"{input.Weight:0.###} {input.UnitCode} × {input.UnitPrice:N0}đ = {baseMaterial:N0}đ"
        };
        if (wastage > 0) parts.Add($"Hao hụt ({input.WastagePercent:0.##}%) +{wastage:N0}đ");
        if (input.LaborFee > 0) parts.Add($"Công +{input.LaborFee:N0}đ");
        if (input.StoneFee > 0) parts.Add($"Hột/Đá +{input.StoneFee:N0}đ");
        if (input.CraftFee > 0) parts.Add($"Chế tác +{input.CraftFee:N0}đ");
        if (input.PrepFee > 0) parts.Add($"Sơ chế/Cắt nhỏ +{input.PrepFee:N0}đ");
        if (effectiveDiscount > 0) parts.Add($"Giảm -{effectiveDiscount:N0}đ");
        if (taxAmount > 0) parts.Add($"VAT ({input.TaxRate * 100:0.#}%) +{taxAmount:N0}đ");

        return new CalculationResult
        {
            FormulaType = input.FormulaType,
            UnitCode = input.UnitCode,
            Weight = input.Weight,
            UnitPrice = input.UnitPrice,
            BaseMaterialAmount = baseMaterial,
            WastageAmount = wastage,
            TotalFees = totalFees,
            SubTotalBeforeDiscount = subTotal,
            DiscountAmount = effectiveDiscount,
            TaxableAmount = taxable,
            TaxRate = input.TaxRate,
            TaxAmount = taxAmount,
            GrandTotal = grandTotal,
            BreakdownText = $"{string.Join(" | ", parts)} => {grandTotal:N0}đ"
        };
    }

    /// <summary>
    /// Kiểm tra xem một dòng bảng giá theo thời điểm có đang hiệu lực tại thời điểm utcNow hay không.
    /// </summary>
    public static bool IsScheduleEffectiveAt(DateTime effectiveFromUtc, DateTime? effectiveToUtc, bool isActive, DateTime utcNow)
        => isActive && effectiveFromUtc <= utcNow && (!effectiveToUtc.HasValue || effectiveToUtc.Value >= utcNow);
}
