namespace ERP.BuildingBlocks.Pricing;

/// <summary>
/// Động cơ tính giá đa ngành (V6.5):
/// - FIXED: Giá cố định (Số lượng × Đơn giá − Chiết khấu + VAT).
/// - WEIGHT_BASED / FRESH_WEIGHT_PREP: Hàng theo cân (kg/gram × Đơn giá ngày + Phí sơ chế − Chiết khấu + VAT).
/// - LENGTH_BASED: Hàng theo mét (m/m2 × Đơn giá + Phí cắt/gia công − Chiết khấu + VAT).
/// - PACKAGING_UOM: Hàng theo quy cách đóng gói (Số lượng bán × Hệ số quy đổi sang đơn vị cơ sở + Đơn giá quy cách).
/// - JEWELRY_GOLD_CRAFT: Vàng bạc tính theo Trọng lượng × Đơn giá vàng phiên (hỗ trợ hệ số Tuổi vàng % nếu áp dụng) × (1 + Hao hụt%) + Tiền công + Tiền hột/đá + Tiền chế tác − Chiết khấu + VAT.
/// - JEWELRY_BUYBACK / TRADE_IN: Thu mua & thu đổi vàng theo BuyPrice (trọng lượng × BuyPrice × hệ số tuổi vàng − phí kiểm định/khấu trừ).
/// </summary>
public static class FormulaPricingEngine
{
    public sealed class CalculationInput
    {
        public string FormulaType { get; set; } = "JEWELRY_GOLD_CRAFT";
        public string ItemName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "CHI";
        public string? BaseUnitCode { get; set; }
        public decimal ConversionFactor { get; set; } = 1m;
        public decimal Weight { get; set; } = 1m; // Số lượng / Trọng lượng / Chiều dài (m)
        public decimal UnitPrice { get; set; }
        public decimal? GoldPurityPercent { get; set; } // Tuổi vàng (%): VD 99.99 (24K), 75 (18K), 58.5 (14K)
        public string? GoldAgeLabel { get; set; }       // Nhãn tuổi vàng: VD "24K (9999)", "18K (750)"
        public bool ApplyPurityFactor { get; set; }     // True nếu UnitPrice là giá vàng chuẩn 24K cần nhân thêm tuổi vàng %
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
        public string BaseUnitCode { get; set; } = string.Empty;
        public decimal ConversionFactor { get; set; } = 1m;
        public decimal BaseQuantity { get; set; }
        public decimal Weight { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal EffectiveUnitPrice { get; set; }
        public decimal? GoldPurityPercent { get; set; }
        public string? GoldAgeLabel { get; set; }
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

    public sealed class BuybackInput
    {
        public string ItemName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "CHI";
        public decimal Weight { get; set; } = 1m;
        public decimal BuyPrice { get; set; }
        public decimal? GoldPurityPercent { get; set; }
        public string? GoldAgeLabel { get; set; }
        public bool ApplyPurityFactor { get; set; }
        public decimal DeductionAmount { get; set; }
    }

    public sealed class BuybackResult
    {
        public string UnitCode { get; set; } = string.Empty;
        public decimal Weight { get; set; }
        public decimal BuyPrice { get; set; }
        public decimal EffectiveBuyPrice { get; set; }
        public decimal? GoldPurityPercent { get; set; }
        public string? GoldAgeLabel { get; set; }
        public decimal GrossBuybackAmount { get; set; }
        public decimal DeductionAmount { get; set; }
        public decimal NetBuybackAmount { get; set; }
        public string BreakdownText { get; set; } = string.Empty;
    }

    public sealed class TradeInResult
    {
        public CalculationResult Sale { get; set; } = new();
        public BuybackResult Buyback { get; set; } = new();
        public decimal NetSettlementAmount { get; set; } // > 0: khách trả thêm; < 0: cửa hàng chi thêm cho khách
        public string SettlementDirection { get; set; } = "CUSTOMER_PAYS"; // CUSTOMER_PAYS | STORE_PAYS | EVEN_EXCHANGE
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
        if (input.ConversionFactor <= 0)
            throw new ArgumentOutOfRangeException(nameof(input.ConversionFactor), "Hệ số quy đổi đơn vị phải lớn hơn 0.");
        if (input.GoldPurityPercent.HasValue && (input.GoldPurityPercent.Value <= 0 || input.GoldPurityPercent.Value > 100))
            throw new ArgumentOutOfRangeException(nameof(input.GoldPurityPercent), "Tuổi vàng (%) phải nằm trong khoảng (0, 100].");
        if (input.WastagePercent < 0 || input.WastagePercent > 30)
            throw new ArgumentOutOfRangeException(nameof(input.WastagePercent), "Tỷ lệ hao hụt phải nằm trong khoảng 0% đến 30%.");
        if (input.LaborFee < 0 || input.StoneFee < 0 || input.CraftFee < 0 || input.PrepFee < 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Các khoản tiền công, tiền hột, tiền chế tác hoặc phí sơ chế không được âm.");
        if (input.DiscountAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(input.DiscountAmount), "Chiết khấu không được âm.");
        if (input.TaxRate < 0 || input.TaxRate > 0.30m)
            throw new ArgumentOutOfRangeException(nameof(input.TaxRate), "Thuế suất VAT phải nằm trong khoảng 0% đến 30%.");

        var purityFactor = input.ApplyPurityFactor && input.GoldPurityPercent.HasValue
            ? input.GoldPurityPercent.Value / 100m
            : 1m;
        var effectiveUnitPrice = Math.Round(input.UnitPrice * purityFactor, 2, MidpointRounding.AwayFromZero);

        var baseMaterial = Math.Round(input.Weight * effectiveUnitPrice, 0, MidpointRounding.AwayFromZero);
        var wastage = Math.Round(baseMaterial * (input.WastagePercent / 100m), 0, MidpointRounding.AwayFromZero);
        var totalFees = Math.Round(input.LaborFee + input.StoneFee + input.CraftFee + input.PrepFee, 0, MidpointRounding.AwayFromZero);
        var subTotal = baseMaterial + wastage + totalFees;

        var effectiveDiscount = Math.Min(Math.Round(input.DiscountAmount, 0, MidpointRounding.AwayFromZero), subTotal);
        var taxable = Math.Max(0m, subTotal - effectiveDiscount);
        var taxAmount = Math.Round(taxable * input.TaxRate, 0, MidpointRounding.AwayFromZero);
        var grandTotal = taxable + taxAmount;
        var baseQty = Math.Round(input.Weight * input.ConversionFactor, 6, MidpointRounding.AwayFromZero);
        var baseUnit = string.IsNullOrWhiteSpace(input.BaseUnitCode) ? input.UnitCode : input.BaseUnitCode.Trim().ToUpperInvariant();

        var purityPart = input.GoldPurityPercent.HasValue
            ? (input.ApplyPurityFactor
                ? $" [Tuổi {input.GoldAgeLabel ?? $"{input.GoldPurityPercent.Value:0.##}%"} × {input.GoldPurityPercent.Value:0.##}%]"
                : $" [Tuổi {input.GoldAgeLabel ?? $"{input.GoldPurityPercent.Value:0.##}%"}]")
            : string.Empty;

        var parts = new List<string>
        {
            $"{input.Weight:0.###} {input.UnitCode}{purityPart} × {effectiveUnitPrice:N0}đ = {baseMaterial:N0}đ"
        };
        if (input.ConversionFactor != 1m)
            parts.Add($"Quy đổi = {baseQty:0.###} {baseUnit}");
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
            BaseUnitCode = baseUnit,
            ConversionFactor = input.ConversionFactor,
            BaseQuantity = baseQty,
            Weight = input.Weight,
            UnitPrice = input.UnitPrice,
            EffectiveUnitPrice = effectiveUnitPrice,
            GoldPurityPercent = input.GoldPurityPercent,
            GoldAgeLabel = input.GoldAgeLabel,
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
    /// Tính giá trị thu mua lại vàng/hàng theo BuyPrice tại thời điểm giao dịch.
    /// </summary>
    public static BuybackResult CalculateBuyback(BuybackInput input)
    {
        if (input == null)
            throw new ArgumentNullException(nameof(input));
        if (input.Weight <= 0)
            throw new ArgumentOutOfRangeException(nameof(input.Weight), "Trọng lượng thu mua phải lớn hơn 0.");
        if (input.BuyPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(input.BuyPrice), "Đơn giá thu mua (BuyPrice) không được âm.");
        if (input.GoldPurityPercent.HasValue && (input.GoldPurityPercent.Value <= 0 || input.GoldPurityPercent.Value > 100))
            throw new ArgumentOutOfRangeException(nameof(input.GoldPurityPercent), "Tuổi vàng (%) phải nằm trong khoảng (0, 100].");
        if (input.DeductionAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(input.DeductionAmount), "Khoản khấu trừ thu mua không được âm.");

        var purityFactor = input.ApplyPurityFactor && input.GoldPurityPercent.HasValue
            ? input.GoldPurityPercent.Value / 100m
            : 1m;
        var effectiveBuyPrice = Math.Round(input.BuyPrice * purityFactor, 2, MidpointRounding.AwayFromZero);
        var gross = Math.Round(input.Weight * effectiveBuyPrice, 0, MidpointRounding.AwayFromZero);
        var deduction = Math.Min(Math.Round(input.DeductionAmount, 0, MidpointRounding.AwayFromZero), gross);
        var net = Math.Max(0m, gross - deduction);

        var purityPart = input.GoldPurityPercent.HasValue
            ? $" [Tuổi {input.GoldAgeLabel ?? $"{input.GoldPurityPercent.Value:0.##}%"}]"
            : string.Empty;

        var parts = new List<string>
        {
            $"Thu mua {input.Weight:0.###} {input.UnitCode}{purityPart} × BuyPrice {effectiveBuyPrice:N0}đ = {gross:N0}đ"
        };
        if (deduction > 0) parts.Add($"Khấu trừ -{deduction:N0}đ");

        return new BuybackResult
        {
            UnitCode = input.UnitCode,
            Weight = input.Weight,
            BuyPrice = input.BuyPrice,
            EffectiveBuyPrice = effectiveBuyPrice,
            GoldPurityPercent = input.GoldPurityPercent,
            GoldAgeLabel = input.GoldAgeLabel,
            GrossBuybackAmount = gross,
            DeductionAmount = deduction,
            NetBuybackAmount = net,
            BreakdownText = $"{string.Join(" | ", parts)} => {net:N0}đ"
        };
    }

    /// <summary>
    /// Tính chênh lệch giao dịch Thu Đổi (Bán mới − Thu mua cũ theo BuyPrice).
    /// </summary>
    public static TradeInResult CalculateTradeIn(CalculationInput saleItem, BuybackInput tradeInItem)
    {
        var sale = Calculate(saleItem);
        var buyback = CalculateBuyback(tradeInItem);
        var net = sale.GrandTotal - buyback.NetBuybackAmount;
        var dir = net > 0 ? "CUSTOMER_PAYS" : (net < 0 ? "STORE_PAYS" : "EVEN_EXCHANGE");
        var dirLabel = net > 0
            ? $"Khách bù thêm {net:N0}đ"
            : (net < 0 ? $"Cửa hàng chi trả khách {Math.Abs(net):N0}đ" : "Đổi ngang (0đ)");

        return new TradeInResult
        {
            Sale = sale,
            Buyback = buyback,
            NetSettlementAmount = net,
            SettlementDirection = dir,
            BreakdownText = $"Bán mới: {sale.GrandTotal:N0}đ − Thu đổi (BuyPrice): {buyback.NetBuybackAmount:N0}đ => {dirLabel}"
        };
    }

    /// <summary>
    /// Kiểm tra xem một dòng bảng giá theo thời điểm có đang hiệu lực tại thời điểm utcNow hay không.
    /// </summary>
    public static bool IsScheduleEffectiveAt(DateTime effectiveFromUtc, DateTime? effectiveToUtc, bool isActive, DateTime utcNow)
        => isActive && effectiveFromUtc <= utcNow && (!effectiveToUtc.HasValue || effectiveToUtc.Value >= utcNow);
}
