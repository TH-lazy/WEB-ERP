using ProductService.Services;
using Xunit;

namespace ERP.UnitTests
{
    public class FnbBomExploderTests
    {
        [Fact]
        public void SimulateYield_OneKgCoffeeWith5PercentWastage_Produces47CupsAndExactUnitCost()
        {
            // Bài toán mẫu: Nhập 1 KG (1000g) cà phê giá 250,000đ -> 20g/ly + 5% hao hụt = 21g/ly
            // 1000 / 21 = 47 ly (dư 13g), giá vốn = 21 * 250đ = 5,250đ/ly
            var sim = BomExploderEngine.SimulateYield(
                purchaseQty: 1m,
                uomConversionFactor: 1000m,
                purchaseUnitCost: 250_000m,
                qtyPerCup: 20m,
                wastagePct: 5m);

            Assert.Equal(1000m, sim.InputStockQty);
            Assert.Equal(21m, sim.NetConsumptionPerCup);
            Assert.Equal(47, sim.MaxCupsProducible);
            Assert.Equal(13m, sim.LeftoverQty);
            Assert.Equal(5250m, sim.CostPerCup);
        }

        [Fact]
        public void ExplodeMenuItem_TakeawayWithSizeL_ReplaceMilk_AddBoba_ComputesExactAggregatedIngredients()
        {
            var coffeeId = Guid.Parse("10000000-0000-0000-0000-000000000001");
            var freshMilkId = Guid.Parse("10000000-0000-0000-0000-000000000002");
            var oatMilkId = Guid.Parse("10000000-0000-0000-0000-000000000003");
            var cupId = Guid.Parse("10000000-0000-0000-0000-000000000004");
            var bobaId = Guid.Parse("10000000-0000-0000-0000-000000000005");

            var recipeLines = new[]
            {
                new BomRecipeLineSpec { IngredientVariantId = coffeeId, IngredientSku = "CF-HAT", QtyPerYield = 20m, UnitCode = "GRAM", WastagePct = 5m, ConsumeChannelScope = "ALL", UnitCostEstimate = 250m },
                new BomRecipeLineSpec { IngredientVariantId = freshMilkId, IngredientSku = "MILK-FRESH", QtyPerYield = 150m, UnitCode = "ML", WastagePct = 0m, ConsumeChannelScope = "ALL", UnitCostEstimate = 40m },
                new BomRecipeLineSpec { IngredientVariantId = cupId, IngredientSku = "CUP-PLASTIC", QtyPerYield = 1m, UnitCode = "PCS", IsPackaging = true, ConsumeChannelScope = "TAKEAWAY_DELIVERY", UnitCostEstimate = 1200m }
            };

            var modifiers = new[]
            {
                new BomModifierOptionSpec { OptionCode = "SIZE_L", IngredientAction = "MULTIPLY_RECIPE", IngredientQty = 1.5m },
                new BomModifierOptionSpec { OptionCode = "OAT_MILK", IngredientAction = "REPLACE_INGREDIENT", TargetIngredientVariantId = freshMilkId, IngredientVariantId = oatMilkId, IngredientSku = "MILK-OAT", IngredientQty = 150m, IngredientUnitCode = "ML" },
                new BomModifierOptionSpec { OptionCode = "BOBA", IngredientAction = "ADD", IngredientVariantId = bobaId, IngredientSku = "TOPPING-BOBA", IngredientQty = 30m, IngredientUnitCode = "GRAM" }
            };

            var result = BomExploderEngine.ExplodeMenuItem(10m, 1m, 0m, "TAKEAWAY", recipeLines, modifiers);

            // Coffee: 20g * 10 * 1.5 (Size L) * 1.05 (5% waste) = 315g
            Assert.Equal(315m, result.Single(x => x.IngredientVariantId == coffeeId).TotalBaseQty);
            // Fresh milk replaced -> must NOT appear
            Assert.DoesNotContain(result, x => x.IngredientVariantId == freshMilkId);
            // Oat milk: 150ml * 10 = 1500ml
            Assert.Equal(1500m, result.Single(x => x.IngredientVariantId == oatMilkId).TotalBaseQty);
            // Plastic cup (IsPackaging = true) -> NOT multiplied by Size L -> exactly 10 pcs
            Assert.Equal(10m, result.Single(x => x.IngredientVariantId == cupId).TotalBaseQty);
            // Boba topping: 30g * 10 = 300g
            Assert.Equal(300m, result.Single(x => x.IngredientVariantId == bobaId).TotalBaseQty);
            // Deterministic ascending order by IngredientVariantId (anti-deadlock)
            Assert.Equal(result.OrderBy(x => x.IngredientVariantId).Select(x => x.IngredientVariantId), result.Select(x => x.IngredientVariantId));
        }

        [Fact]
        public void ExplodeMenuItem_DineInChannel_SkipsTakeawayPackaging()
        {
            var coffeeId = Guid.NewGuid();
            var plasticCupId = Guid.NewGuid();

            var recipeLines = new[]
            {
                new BomRecipeLineSpec { IngredientVariantId = coffeeId, QtyPerYield = 20m, UnitCode = "GRAM", ConsumeChannelScope = "ALL" },
                new BomRecipeLineSpec { IngredientVariantId = plasticCupId, QtyPerYield = 1m, UnitCode = "PCS", IsPackaging = true, ConsumeChannelScope = "TAKEAWAY_DELIVERY" }
            };

            var result = BomExploderEngine.ExplodeMenuItem(5m, 1m, 0m, "DINE_IN", recipeLines);

            Assert.Single(result);
            Assert.Equal(coffeeId, result[0].IngredientVariantId);
            Assert.Equal(100m, result[0].TotalBaseQty);
        }
    }
}
