namespace ProductService.Services
{
    public sealed class BomRecipeLineSpec
    {
        public Guid IngredientVariantId { get; set; }
        public string IngredientSku { get; set; } = string.Empty;
        public string IngredientName { get; set; } = string.Empty;
        public decimal QtyPerYield { get; set; }
        public string UnitCode { get; set; } = "GRAM";
        public decimal BaseConversionFactor { get; set; } = 1m;
        public decimal WastagePct { get; set; }
        public bool IsPackaging { get; set; }
        public string ConsumeChannelScope { get; set; } = "ALL"; // ALL | DINE_IN | TAKEAWAY_DELIVERY
        public decimal UnitCostEstimate { get; set; }
    }

    public sealed class BomModifierOptionSpec
    {
        public string OptionCode { get; set; } = string.Empty;
        public string OptionName { get; set; } = string.Empty;
        public string IngredientAction { get; set; } = "NONE"; // NONE | ADD | MULTIPLY_RECIPE | REPLACE_INGREDIENT
        public Guid? TargetIngredientVariantId { get; set; }
        public Guid? IngredientVariantId { get; set; }
        public string? IngredientSku { get; set; }
        public string? IngredientName { get; set; }
        public decimal IngredientQty { get; set; }
        public string IngredientUnitCode { get; set; } = "GRAM";
    }

    public sealed class BomExplodedIngredient
    {
        public Guid IngredientVariantId { get; set; }
        public string IngredientSku { get; set; } = string.Empty;
        public string IngredientName { get; set; } = string.Empty;
        public string BaseUnitCode { get; set; } = "GRAM";
        public decimal TotalBaseQty { get; set; }
        public decimal EstimatedCost { get; set; }
    }

    public sealed record YieldSimulationResult(
        decimal InputStockQty,
        decimal NetConsumptionPerCup,
        int MaxCupsProducible,
        decimal LeftoverQty,
        decimal CostPerCup);

    /// <summary>
    /// Pure F&B BOM Exploder & Yield Simulator (V14.0):
    /// - Phân rã công thức pha chế theo số ly bán, kênh bán (DINE_IN vs TAKEAWAY_DELIVERY), hao hụt định mức,
    ///   và Modifiers (MULTIPLY_RECIPE / REPLACE_INGREDIENT / ADD).
    /// - Gộp nhóm và sắp xếp IngredientVariantId ASC để Backflush trên InventoryService không bao giờ deadlock.
    /// </summary>
    public static class BomExploderEngine
    {
        public static IReadOnlyList<BomExplodedIngredient> ExplodeMenuItem(
            decimal soldQty,
            decimal yieldQty,
            decimal recipeExpectedWastePct,
            string channel,
            IEnumerable<BomRecipeLineSpec> recipeLines,
            IEnumerable<BomModifierOptionSpec>? selectedModifiers = null)
        {
            if (soldQty <= 0 || yieldQty <= 0)
                return Array.Empty<BomExplodedIngredient>();

            var normChannel = (channel ?? "DINE_IN").Trim().ToUpperInvariant();
            var isTakeaway = normChannel is "TAKEAWAY" or "DELIVERY" or "TAKEAWAY_DELIVERY";
            var mods = selectedModifiers?.ToList() ?? new List<BomModifierOptionSpec>();

            // 1. Tính hệ số nhân kích cỡ (VD: Size L -> 1.35x cho thành phần không phải bao bì)
            decimal sizeMultiplier = 1m;
            foreach (var m in mods.Where(x => string.Equals(x.IngredientAction, "MULTIPLY_RECIPE", StringComparison.OrdinalIgnoreCase) && x.IngredientQty > 0))
            {
                sizeMultiplier *= m.IngredientQty;
            }

            // 2. Bản đồ thay thế nguyên liệu (VD: Sữa tươi -> Sữa yến mạch)
            var replacements = mods
                .Where(x => string.Equals(x.IngredientAction, "REPLACE_INGREDIENT", StringComparison.OrdinalIgnoreCase)
                            && x.TargetIngredientVariantId.HasValue
                            && x.IngredientVariantId.HasValue)
                .ToDictionary(x => x.TargetIngredientVariantId!.Value, x => x);

            var aggregated = new Dictionary<Guid, BomExplodedIngredient>();
            var recipeFactor = (soldQty / yieldQty) * (1m + Math.Max(0m, recipeExpectedWastePct) / 100m);

            foreach (var line in recipeLines)
            {
                // Lọc phạm vi kênh (ly nhựa/ống hút chỉ trừ khi mang đi/giao hàng)
                var scope = (line.ConsumeChannelScope ?? "ALL").Trim().ToUpperInvariant();
                if (scope == "TAKEAWAY_DELIVERY" && !isTakeaway) continue;
                if (scope == "DINE_IN" && isTakeaway) continue;

                var effectiveMult = line.IsPackaging ? 1m : sizeMultiplier;
                var lineWasteFactor = 1m + Math.Max(0m, line.WastagePct) / 100m;
                var baseFactor = line.BaseConversionFactor <= 0 ? 1m : line.BaseConversionFactor;
                var requiredBaseQty = Math.Round(line.QtyPerYield * baseFactor * recipeFactor * effectiveMult * lineWasteFactor, 4, MidpointRounding.AwayFromZero);

                var targetId = line.IngredientVariantId;
                var targetSku = line.IngredientSku;
                var targetName = line.IngredientName;
                var targetUnit = line.UnitCode;

                if (replacements.TryGetValue(line.IngredientVariantId, out var rep))
                {
                    targetId = rep.IngredientVariantId!.Value;
                    targetSku = rep.IngredientSku ?? targetSku;
                    targetName = rep.IngredientName ?? rep.OptionName;
                    if (rep.IngredientQty > 0)
                        requiredBaseQty = Math.Round(rep.IngredientQty * soldQty * lineWasteFactor, 4, MidpointRounding.AwayFromZero);
                }

                AddOrMerge(aggregated, targetId, targetSku, targetName, targetUnit, requiredBaseQty, line.UnitCostEstimate);
            }

            // 3. Cộng thêm Topping / Modifier dạng ADD (VD: +30g trân châu/ly)
            foreach (var addMod in mods.Where(x => string.Equals(x.IngredientAction, "ADD", StringComparison.OrdinalIgnoreCase) && x.IngredientVariantId.HasValue && x.IngredientQty > 0))
            {
                var qty = Math.Round(addMod.IngredientQty * soldQty, 4, MidpointRounding.AwayFromZero);
                AddOrMerge(
                    aggregated,
                    addMod.IngredientVariantId!.Value,
                    addMod.IngredientSku ?? addMod.OptionCode,
                    addMod.IngredientName ?? addMod.OptionName,
                    addMod.IngredientUnitCode,
                    qty,
                    0m);
            }

            // Sắp xếp theo IngredientVariantId ASC (deterministic locking chống deadlock)
            return aggregated.Values.OrderBy(x => x.IngredientVariantId).ToList();
        }

        /// <summary>
        /// Mô phỏng bài toán thực tế F&B: Nhập X (VD: 1 KG = 1000g cà phê giá 250,000đ) -> pha được bao nhiêu ly?
        /// </summary>
        public static YieldSimulationResult SimulateYield(
            decimal purchaseQty,
            decimal uomConversionFactor,
            decimal purchaseUnitCost,
            decimal qtyPerCup,
            decimal wastagePct)
        {
            if (purchaseQty <= 0 || uomConversionFactor <= 0 || qtyPerCup <= 0)
                return new YieldSimulationResult(0, 0, 0, 0, 0);

            var totalStock = Math.Round(purchaseQty * uomConversionFactor, 4);
            var baseUnitCost = purchaseUnitCost / uomConversionFactor;
            var consumptionPerCup = Math.Round(qtyPerCup * (1m + Math.Max(0m, wastagePct) / 100m), 4);
            var maxCups = (int)Math.Floor(totalStock / consumptionPerCup);
            var leftover = Math.Round(totalStock - (maxCups * consumptionPerCup), 4);
            var costPerCup = Math.Round(consumptionPerCup * baseUnitCost, 2);

            return new YieldSimulationResult(totalStock, consumptionPerCup, maxCups, leftover, costPerCup);
        }

        private static void AddOrMerge(
            Dictionary<Guid, BomExplodedIngredient> map,
            Guid variantId,
            string sku,
            string name,
            string unit,
            decimal qty,
            decimal unitCostEst)
        {
            if (qty <= 0) return;
            if (map.TryGetValue(variantId, out var existing))
            {
                existing.TotalBaseQty = Math.Round(existing.TotalBaseQty + qty, 4);
                existing.EstimatedCost = Math.Round(existing.EstimatedCost + (qty * unitCostEst), 2);
            }
            else
            {
                map[variantId] = new BomExplodedIngredient
                {
                    IngredientVariantId = variantId,
                    IngredientSku = sku,
                    IngredientName = name,
                    BaseUnitCode = unit,
                    TotalBaseQty = qty,
                    EstimatedCost = Math.Round(qty * unitCostEst, 2)
                };
            }
        }
    }
}
