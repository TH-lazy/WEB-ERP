namespace ERP.BuildingBlocks.Pricing;

/// <summary>
/// Động cơ tính giá đa ngành (V8.0 — ERP-SPEC-002):
/// - FIXED_UNIT_PRICE / FIXED: Giá cố định (Số lượng × Đơn giá − Chiết khấu + VAT).
/// - GOLD_TLV_PLUS_LABOR / JEWELRY_GOLD_CRAFT: Vàng bạc tính theo Trọng lượng vàng (TLV = TLT − TLH)
///   có quy đổi đơn vị vàng (LUONG / CHI / PHAN / LY / GRAM) × Đơn giá vàng phiên (hỗ trợ hệ số Tuổi vàng % nếu áp dụng)
///   × (1 + Hao hụt%) + Tiền công + Tiền hột/đá + Tiền chế tác − Chiết khấu + VAT.
/// - GOLD_GRAM_QTY_PRICE: Vàng cân Gram / số lượng × Đơn giá + Tiền công − Chiết khấu + VAT.
/// - FRESH_WEIGHT_PLUS_PREP / FRESH_WEIGHT_PREP: Hàng tươi sống cân ký (KG/GRAM × Đơn giá ngày + Phí sơ chế − Chiết khấu + VAT).
/// - LENGTH_AREA_PLUS_FEE / LENGTH_BASED: Hàng theo mét/m2 (Chiều dài × Đơn giá + Phí cắt/gia công − Chiết khấu + VAT).
/// - JEWELRY_BUYBACK / TRADE_IN: Thu mua & thu đổi vàng theo BuyPrice (hỗ trợ TLV = TLT − TLH và quy đổi đơn vị vàng).
/// </summary>
public static class FormulaPricingEngine
{
    private static readonly Dictionary<string, decimal> WeightUnitToGram = new(StringComparer.OrdinalIgnoreCase)
    {
        ["LUONG"] = 37.5m,
        ["CAY"]   = 37.5m,
        ["CHI"]   = 3.75m,
        ["PHAN"]  = 0.375m,
        ["LY"]    = 0.0375m,
        ["GRAM"]  = 1m,
        ["G"]     = 1m,
        ["KG"]    = 1000m
    };

    /// <summary>
    /// Quy đổi trọng lượng vàng / hàng cân giữa các đơn vị chuẩn (LUONG = 10 CHI = 100 PHAN = 1000 LY = 37.5 GRAM; KG = 1000 GRAM).
    /// Nếu đơn vị không thuộc nhóm trọng lượng hoặc trùng nhau, trả nguyên giá trị gốc.
    /// </summary>
    public static decimal ConvertGoldWeight(decimal weight, string? fromUnit, string? toUnit)
    {
        if (string.IsNullOrWhiteSpace(fromUnit) || string.IsNullOrWhiteSpace(toUnit))
            return weight;

        var f = fromUnit.Trim().ToUpperInvariant();
        var t = toUnit.Trim().ToUpperInvariant();
        if (f == t) return weight;

        if (WeightUnitToGram.TryGetValue(f, out var fromGram) && WeightUnitToGram.TryGetValue(t, out var toGram))
        {
            try
            {
                return (weight * fromGram) / toGram;
            }
            catch (OverflowException)
            {
                throw new ArgumentOutOfRangeException(nameof(weight), "Trọng lượng quy đổi vượt quá giới hạn tính toán cho phép.");
            }
        }

        return weight;
    }

    /// <summary>
    /// DEF-V8-004: Chuẩn hóa thuế suất VAT về hệ số thập phân [0..0.30].
    /// Hỗ trợ cả định dạng chuẩn DB/OrderService dạng % (VD: 10 -> 0.10, 8 -> 0.08) lẫn định dạng thập phân V6 (VD: 0.10 -> 0.10).
    /// Từ chối giá trị âm, (0.30, 1] hoặc > 30%.
    /// </summary>
    public static decimal NormalizeTaxRateToDecimal(decimal rawTaxRate)
    {
        if (rawTaxRate < 0m)
            throw new ArgumentOutOfRangeException(nameof(rawTaxRate), "Thuế suất VAT không được âm.");
        if (rawTaxRate == 0m)
            return 0m;
        if (rawTaxRate <= 0.30m)
            return rawTaxRate;
        if (rawTaxRate >= 1m && rawTaxRate <= 30m)
            return rawTaxRate / 100m;

        throw new ArgumentOutOfRangeException(nameof(rawTaxRate), "Thuế suất VAT phải nằm trong khoảng 0% đến 30% (0..0.30 hoặc 0..30).");
    }

    public static string NormalizeCalculationMode(string? calculationMode, string? formulaType)
    {
        if (!string.IsNullOrWhiteSpace(calculationMode))
            return calculationMode.Trim().ToUpperInvariant();

        return (formulaType ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "JEWELRY_GOLD_CRAFT" => "GOLD_TLV_PLUS_LABOR",
            "FRESH_WEIGHT_PREP" => "FRESH_WEIGHT_PLUS_PREP",
            "WEIGHT_BASED" => "FRESH_WEIGHT_PLUS_PREP",
            "LENGTH_BASED" => "LENGTH_AREA_PLUS_FEE",
            "CUSTOM_WEIGHT_FEE" => "LENGTH_AREA_PLUS_FEE",
            _ => "FIXED_UNIT_PRICE"
        };
    }

    public sealed class CalculationInput
    {
        public string FormulaType { get; set; } = "JEWELRY_GOLD_CRAFT";
        public string? CalculationMode { get; set; } // GOLD_TLV_PLUS_LABOR | GOLD_GRAM_QTY_PRICE | FRESH_WEIGHT_PLUS_PREP | LENGTH_AREA_PLUS_FEE | FIXED_UNIT_PRICE
        public string ItemName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "CHI";
        public string? ScheduleUnitCode { get; set; } // Nếu đơn giá UnitPrice niêm yết theo đơn vị khác UnitCode (VD: giá theo CHI, cân theo LY)
        public string? BaseUnitCode { get; set; }
        public decimal ConversionFactor { get; set; } = 1m;
        public decimal Weight { get; set; } = 1m;       // Số lượng / Trọng lượng / Chiều dài (m)
        public decimal? TotalWeight { get; set; }       // TLT — Tổng trọng lượng (dùng cho GOLD_TLV_PLUS_LABOR)
        public decimal? StoneWeight { get; set; }       // TLH — Trọng lượng hột/đá (dùng cho GOLD_TLV_PLUS_LABOR)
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
        public string CalculationMode { get; set; } = string.Empty;
        public string UnitCode { get; set; } = string.Empty;
        public string BaseUnitCode { get; set; } = string.Empty;
        public decimal ConversionFactor { get; set; } = 1m;
        public decimal BaseQuantity { get; set; }
        public decimal? TotalWeight { get; set; }
        public decimal? StoneWeight { get; set; }
        public decimal? GoldWeight { get; set; }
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
        public string? ScheduleUnitCode { get; set; }
        public decimal Weight { get; set; } = 1m;
        public decimal? TotalWeight { get; set; }
        public decimal? StoneWeight { get; set; }
        public decimal BuyPrice { get; set; }
        public decimal? GoldPurityPercent { get; set; }
        public string? GoldAgeLabel { get; set; }
        public bool ApplyPurityFactor { get; set; }
        public decimal DeductionAmount { get; set; }
    }

    public sealed class BuybackResult
    {
        public string UnitCode { get; set; } = string.Empty;
        public decimal? TotalWeight { get; set; }
        public decimal? StoneWeight { get; set; }
        public decimal? GoldWeight { get; set; }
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

        var mode = NormalizeCalculationMode(input.CalculationMode, input.FormulaType);
        decimal effectiveWeight = input.Weight;
        decimal? tlt = input.TotalWeight;
        decimal? tlh = input.StoneWeight;
        decimal? tlv = null;

        if (tlt.HasValue)
        {
            if (tlt.Value <= 0)
                throw new ArgumentOutOfRangeException(nameof(input.TotalWeight), "Tổng trọng lượng (TLT) phải lớn hơn 0.");
            var stone = tlh ?? 0m;
            if (stone < 0)
                throw new ArgumentOutOfRangeException(nameof(input.StoneWeight), "Trọng lượng hột/đá (TLH) không được âm.");
            if (stone > tlt.Value)
                throw new ArgumentOutOfRangeException(nameof(input.StoneWeight), "Trọng lượng hột/đá (TLH) không được lớn hơn Tổng trọng lượng (TLT).");

            tlv = Math.Round(tlt.Value - stone, 6, MidpointRounding.AwayFromZero);
            tlh = stone;
            if (tlv.Value <= 0)
                throw new ArgumentOutOfRangeException(nameof(input.TotalWeight), "Trọng lượng vàng thực tế (TLV = TLT - TLH) phải lớn hơn 0.");

            effectiveWeight = tlv.Value;
        }
        else
        {
            if (input.Weight <= 0)
                throw new ArgumentOutOfRangeException(nameof(input.Weight), "Trọng lượng / số lượng phải lớn hơn 0.");
        }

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
        var normalizedTaxRate = NormalizeTaxRateToDecimal(input.TaxRate);

        var purityFactor = input.ApplyPurityFactor && input.GoldPurityPercent.HasValue
            ? input.GoldPurityPercent.Value / 100m
            : 1m;
        var effectiveUnitPrice = Math.Round(input.UnitPrice * purityFactor, 2, MidpointRounding.AwayFromZero);

        // Nếu đơn giá niêm yết theo ScheduleUnitCode khác UnitCode (VD: giá theo CHI, cân theo LY/GRAM) -> quy đổi trọng lượng về đơn vị bảng giá
        var pricingWeight = !string.IsNullOrWhiteSpace(input.ScheduleUnitCode)
            ? ConvertGoldWeight(effectiveWeight, input.UnitCode, input.ScheduleUnitCode)
            : effectiveWeight;

        decimal baseMaterial, wastage, totalFees, subTotal, effectiveDiscount, taxable, taxAmount, grandTotal, baseQty;
        try
        {
            baseMaterial = Math.Round(pricingWeight * effectiveUnitPrice, 0, MidpointRounding.AwayFromZero);
            wastage = Math.Round(baseMaterial * (input.WastagePercent / 100m), 0, MidpointRounding.AwayFromZero);
            totalFees = Math.Round(input.LaborFee + input.StoneFee + input.CraftFee + input.PrepFee, 0, MidpointRounding.AwayFromZero);
            subTotal = baseMaterial + wastage + totalFees;

            effectiveDiscount = Math.Min(Math.Round(input.DiscountAmount, 0, MidpointRounding.AwayFromZero), subTotal);
            taxable = Math.Max(0m, subTotal - effectiveDiscount);
            taxAmount = Math.Round(taxable * normalizedTaxRate, 0, MidpointRounding.AwayFromZero);
            grandTotal = taxable + taxAmount;
            baseQty = Math.Round(effectiveWeight * input.ConversionFactor, 6, MidpointRounding.AwayFromZero);
        }
        catch (OverflowException)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "Giá trị đầu vào vượt quá giới hạn tính toán tiền tệ.");
        }
        var baseUnit = string.IsNullOrWhiteSpace(input.BaseUnitCode) ? input.UnitCode : input.BaseUnitCode.Trim().ToUpperInvariant();

        var purityPart = input.GoldPurityPercent.HasValue
            ? (input.ApplyPurityFactor
                ? $" [Tuổi {input.GoldAgeLabel ?? $"{input.GoldPurityPercent.Value:0.##}%"} × {input.GoldPurityPercent.Value:0.##}%]"
                : $" [Tuổi {input.GoldAgeLabel ?? $"{input.GoldPurityPercent.Value:0.##}%"}]")
            : string.Empty;

        var weightLabel = tlt.HasValue
            ? $"TLV {tlv:0.####} (TLT {tlt:0.####} - TLH {tlh:0.####}) {input.UnitCode}"
            : $"{effectiveWeight:0.###} {input.UnitCode}";

        var parts = new List<string>
        {
            $"{weightLabel}{purityPart} × {effectiveUnitPrice:N0}đ = {baseMaterial:N0}đ"
        };
        if (input.ConversionFactor != 1m)
            parts.Add($"Quy đổi = {baseQty:0.###} {baseUnit}");
        if (wastage > 0) parts.Add($"Hao hụt ({input.WastagePercent:0.##}%) +{wastage:N0}đ");
        if (input.LaborFee > 0) parts.Add($"Công +{input.LaborFee:N0}đ");
        if (input.StoneFee > 0) parts.Add($"Hột/Đá +{input.StoneFee:N0}đ");
        if (input.CraftFee > 0) parts.Add($"Chế tác +{input.CraftFee:N0}đ");
        if (input.PrepFee > 0) parts.Add($"Sơ chế/Cắt nhỏ +{input.PrepFee:N0}đ");
        if (effectiveDiscount > 0) parts.Add($"Giảm -{effectiveDiscount:N0}đ");
        if (taxAmount > 0) parts.Add($"VAT ({normalizedTaxRate * 100:0.#}%) +{taxAmount:N0}đ");

        return new CalculationResult
        {
            FormulaType = input.FormulaType,
            CalculationMode = mode,
            UnitCode = input.UnitCode,
            BaseUnitCode = baseUnit,
            ConversionFactor = input.ConversionFactor,
            BaseQuantity = baseQty,
            TotalWeight = tlt,
            StoneWeight = tlh,
            GoldWeight = tlv,
            Weight = effectiveWeight,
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
            TaxRate = normalizedTaxRate,
            TaxAmount = taxAmount,
            GrandTotal = grandTotal,
            BreakdownText = $"{string.Join(" | ", parts)} => {grandTotal:N0}đ"
        };
    }

    /// <summary>
    /// Tính giá trị thu mua lại vàng/hàng theo BuyPrice tại thời điểm giao dịch (hỗ trợ TLV = TLT − TLH và quy đổi đơn vị vàng).
    /// </summary>
    public static BuybackResult CalculateBuyback(BuybackInput input)
    {
        if (input == null)
            throw new ArgumentNullException(nameof(input));

        decimal effectiveWeight = input.Weight;
        decimal? tlt = input.TotalWeight;
        decimal? tlh = input.StoneWeight;
        decimal? tlv = null;

        if (tlt.HasValue)
        {
            if (tlt.Value <= 0)
                throw new ArgumentOutOfRangeException(nameof(input.TotalWeight), "Tổng trọng lượng thu mua (TLT) phải lớn hơn 0.");
            var stone = tlh ?? 0m;
            if (stone < 0 || stone > tlt.Value)
                throw new ArgumentOutOfRangeException(nameof(input.StoneWeight), "Trọng lượng hột/đá thu mua (TLH) phải nằm trong [0, TLT].");
            tlv = Math.Round(tlt.Value - stone, 6, MidpointRounding.AwayFromZero);
            tlh = stone;
            if (tlv.Value <= 0)
                throw new ArgumentOutOfRangeException(nameof(input.TotalWeight), "Trọng lượng vàng thu mua (TLV) phải lớn hơn 0.");
            effectiveWeight = tlv.Value;
        }
        else if (input.Weight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(input.Weight), "Trọng lượng thu mua phải lớn hơn 0.");
        }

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
        var pricingWeight = !string.IsNullOrWhiteSpace(input.ScheduleUnitCode)
            ? ConvertGoldWeight(effectiveWeight, input.UnitCode, input.ScheduleUnitCode)
            : effectiveWeight;

        decimal gross, deduction, net;
        try
        {
            gross = Math.Round(pricingWeight * effectiveBuyPrice, 0, MidpointRounding.AwayFromZero);
            deduction = Math.Min(Math.Round(input.DeductionAmount, 0, MidpointRounding.AwayFromZero), gross);
            net = Math.Max(0m, gross - deduction);
        }
        catch (OverflowException)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "Giá trị đầu vào thu mua vượt quá giới hạn tính toán tiền tệ.");
        }

        var purityPart = input.GoldPurityPercent.HasValue
            ? $" [Tuổi {input.GoldAgeLabel ?? $"{input.GoldPurityPercent.Value:0.##}%"}]"
            : string.Empty;

        var parts = new List<string>
        {
            $"Thu mua {effectiveWeight:0.###} {input.UnitCode}{purityPart} × BuyPrice {effectiveBuyPrice:N0}đ = {gross:N0}đ"
        };
        if (deduction > 0) parts.Add($"Khấu trừ -{deduction:N0}đ");

        return new BuybackResult
        {
            UnitCode = input.UnitCode,
            TotalWeight = tlt,
            StoneWeight = tlh,
            GoldWeight = tlv,
            Weight = effectiveWeight,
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
        decimal net;
        try
        {
            net = sale.GrandTotal - buyback.NetBuybackAmount;
        }
        catch (OverflowException)
        {
            throw new ArgumentOutOfRangeException(nameof(saleItem), "Chênh lệch thu đổi vượt quá giới hạn tính toán.");
        }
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
