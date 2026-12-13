using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using OrderService.Controllers;
using OrderService.Models;
using OrderService.Services;
using Xunit;

namespace ERP.UnitTests
{
    public class FnbDiningStateTests
    {
        [Theory]
        [InlineData("QUEUED", "IN_PROGRESS", true)]
        [InlineData("IN_PROGRESS", "READY", true)]
        [InlineData("READY", "BUMPED", true)]
        [InlineData("READY", "IN_PROGRESS", true)]
        [InlineData("QUEUED", "VOIDED", true)]
        [InlineData("BUMPED", "IN_PROGRESS", false)]
        [InlineData("BUMPED", "READY", false)]
        [InlineData("VOIDED", "READY", false)]
        [InlineData("QUEUED", "HACK", false)]
        public void KdsStateMachine_ValidatesAllowedTransitions(string from, string to, bool expected)
        {
            Assert.Equal(expected, FnbDiningStateMachine.CanTransitionKdsStatus(from, to));
        }

        [Theory]
        [InlineData(0, "NORMAL")]
        [InlineData(9, "NORMAL")]
        [InlineData(10, "WARNING")]
        [InlineData(19, "WARNING")]
        [InlineData(20, "CRITICAL")]
        [InlineData(35, "CRITICAL")]
        public void KdsSlaEvaluator_ClassifiesWaitTimeThresholdsCorrectly(int minutes, string expectedLevel)
        {
            Assert.Equal(expectedLevel, FnbDiningStateMachine.EvaluateKdsSlaLevel(minutes));
        }

        [Fact]
        public void QrOrder_PriceTampering_OverridesZeroPriceWithServerCatalogAndModifierPrice()
        {
            var prodId = Guid.NewGuid();
            var varId = Guid.NewGuid();
            var ingId = Guid.NewGuid();

            var tamperedInput = new FnbOrderLineInput
            {
                ProductRef = prodId,
                VariantRef = varId,
                SkuCode = "FAKE",
                ProductName = "Hacked Free Coffee",
                Qty = 2m,
                UnitPrice = 0m, // Price tampering attempt!
                PrepStationCode = "WRONG_STATION",
                Modifiers = new List<FnbSelectedModifierInput>
                {
                    new() { OptionCode = "TOPPING_PEARL", OptionName = "Free Pearl", ExtraPrice = 0m }
                }
            };

            var serverCatalog = new ServerCatalogPriceSnapshot
            {
                ProductId = prodId,
                VariantId = varId,
                SkuCode = "CF-LATTE-01",
                ProductName = "Cà phê Latte Đá",
                PrepStationCode = "BAR",
                UnitCode = "CUP",
                EffectivePrice = 45000m
            };

            var serverMods = new Dictionary<string, FnbSelectedModifierInput>(StringComparer.OrdinalIgnoreCase)
            {
                ["TOPPING_PEARL"] = new FnbSelectedModifierInput
                {
                    OptionCode = "TOPPING_PEARL",
                    OptionName = "Trân châu trắng",
                    ExtraPrice = 10000m,
                    IngredientAction = "ADD",
                    IngredientVariantId = ingId,
                    IngredientQty = 30m,
                    IngredientUnitCode = "GRAM"
                }
            };

            var sanitized = FnbDiningAppService.ApplyAuthoritativeCatalogPricing(
                tamperedInput, serverCatalog, serverMods, isPublicQr: true);

            Assert.Equal(55000m, sanitized.UnitPrice);
            Assert.Equal("CF-LATTE-01", sanitized.SkuCode);
            Assert.Equal("Cà phê Latte Đá", sanitized.ProductName);
            Assert.Equal("BAR", sanitized.PrepStationCode);
            Assert.Equal("Trân châu trắng", sanitized.ModifiersText);
            Assert.NotNull(sanitized.ModifiersJson);

            var parsedForBom = FnbDiningAppService.ParseSelectedModifiersForBom(sanitized.ModifiersJson);
            Assert.Single(parsedForBom);
            Assert.Equal("ADD", parsedForBom[0].IngredientAction);
            Assert.Equal(ingId, parsedForBom[0].IngredientVariantId);
            Assert.Equal(30m, parsedForBom[0].IngredientQty);
        }

        [Theory]
        [InlineData(-100000)]
        [InlineData(-0.01)]
        public void AddRound_NegativePrice_AlwaysRejected(decimal badPrice)
        {
            var input = new FnbOrderLineInput
            {
                ProductRef = Guid.NewGuid(),
                VariantRef = Guid.NewGuid(),
                Qty = 1m,
                UnitPrice = badPrice
            };

            Assert.Throws<BusinessException>(() =>
                FnbDiningAppService.ApplyAuthoritativeCatalogPricing(input, null, null, isPublicQr: false));
        }

        [Fact]
        public void QrOrder_FailsClosedWhenServerCatalogPriceMissing()
        {
            var input = new FnbOrderLineInput
            {
                ProductRef = Guid.NewGuid(),
                VariantRef = Guid.NewGuid(),
                ProductName = "Món giả mạo",
                Qty = 1m,
                UnitPrice = 35000m
            };

            Assert.Throws<BusinessException>(() =>
                FnbDiningAppService.ApplyAuthoritativeCatalogPricing(input, serverCatalog: null, null, isPublicQr: true));
        }

        [Theory]
        [InlineData("CLEANING", false, false)]
        [InlineData("RESERVED", false, false)]
        [InlineData("BILL_PRINTED", true, false)]
        [InlineData("AVAILABLE", false, false)]
        public void QrTableSessionGate_BlocksNonOrderableStates(string tableStatus, bool hasOrderId, bool allowAutoOpen)
        {
            Guid? orderId = hasOrderId ? Guid.NewGuid() : null;
            Assert.Throws<ConflictException>(() =>
                FnbDiningAppService.ValidateQrTableSessionGate(tableStatus, orderId, allowAutoOpen));
        }

        [Fact]
        public void QrTableSessionGate_AllowsOccupiedTableWithActiveOrder()
        {
            var ex = Record.Exception(() =>
                FnbDiningAppService.ValidateQrTableSessionGate("OCCUPIED", Guid.NewGuid(), allowAutoOpenTable: false));
            Assert.Null(ex);
        }

        [Fact]
        public void InternalServiceTokenHelper_OrderSagaAndOutbox_HaveProductViewScopeForBomExplode()
        {
            var sagaScopes = InternalServiceTokenHelper.GetLeastPrivilegeScopes("order-saga");
            var outboxScopes = InternalServiceTokenHelper.GetLeastPrivilegeScopes("outbox-relay-worker");

            Assert.Contains("product.products.view", sagaScopes);
            Assert.Contains("product.products.view", outboxScopes);
            Assert.Contains("inventory.stock.issue", outboxScopes);
        }

        [Fact]
        public void V15RequestDtos_EnforceDataAnnotationsValidation()
        {
            var invalidZone = new UpsertDiningZoneRequest { ZoneCode = "", ZoneName = "" };
            Assert.False(IsValidModel(invalidZone));

            var invalidTable = new UpsertDiningTableRequest { ZoneId = Guid.NewGuid(), TableCode = "T1", TableName = "B1", SeatCapacity = 0, Shape = "TRIANGLE" };
            Assert.False(IsValidModel(invalidTable));

            var invalidVoid = new VoidFnbLineRequest { VoidReason = "" };
            Assert.False(IsValidModel(invalidVoid));

            var invalidKds = new UpdateKdsStatusRequest { NewStatus = "HACK" };
            Assert.False(IsValidModel(invalidKds));

            var invalidCheckout = new FnbCheckoutRequest { PaymentMethod = "CASH", PaidAmount = -100m, DiscountAmount = 0m };
            Assert.False(IsValidModel(invalidCheckout));

            var validCheckout = new FnbCheckoutRequest { PaymentMethod = "CASH", PaidAmount = 0m, DiscountAmount = 50000m };
            Assert.True(IsValidModel(validCheckout));
        }

        [Fact]
        public void FnbDiningController_EnforcesRequireFeatureAndManagerVoidPermission()
        {
            var controllerType = typeof(FnbDiningController);
            var staffActions = new[]
            {
                nameof(FnbDiningController.GetFloorStatus),
                nameof(FnbDiningController.UpsertZone),
                nameof(FnbDiningController.UpsertTable),
                nameof(FnbDiningController.OpenTab),
                nameof(FnbDiningController.AddRound),
                nameof(FnbDiningController.VoidLine),
                nameof(FnbDiningController.TransferTable),
                nameof(FnbDiningController.MergeTables),
                nameof(FnbDiningController.SplitBill),
                nameof(FnbDiningController.PreCheckBill),
                nameof(FnbDiningController.CheckoutAndClose),
                nameof(FnbDiningController.GetActiveKdsTickets),
                nameof(FnbDiningController.UpdateKdsTicketStatus)
            };

            foreach (var actionName in staffActions)
            {
                var method = controllerType.GetMethod(actionName);
                Assert.NotNull(method);
                var featureAttr = method!.GetCustomAttribute<RequireFeatureAttribute>();
                Assert.NotNull(featureAttr);
                Assert.Equal("MODULE_FNB_TABLE_KDS", featureAttr!.FeatureCode);
            }

            var voidMethod = controllerType.GetMethod(nameof(FnbDiningController.VoidLine));
            var voidAuth = voidMethod!.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(voidAuth);
            Assert.Equal("order.orders.cancel", voidAuth!.Policy);
        }

        [Fact]
        public void ParseSelectedModifiersForBom_HandlesMalformedJsonGracefully()
        {
            var malformed = FnbDiningAppService.ParseSelectedModifiersForBom("{not-valid-json");
            Assert.Empty(malformed);

            var sample = JsonSerializer.Serialize(new[]
            {
                new FnbSelectedModifierInput { OptionCode = "SIZE_L", OptionName = "Size L", IngredientAction = "MULTIPLY_RECIPE", IngredientQty = 1.35m }
            });
            var parsed = FnbDiningAppService.ParseSelectedModifiersForBom(sample);
            Assert.Single(parsed);
            Assert.Equal(1.35m, parsed[0].IngredientQty);
        }

        private static bool IsValidModel(object model)
        {
            var ctx = new ValidationContext(model);
            var results = new List<ValidationResult>();
            return Validator.TryValidateObject(model, ctx, results, validateAllProperties: true);
        }
    }
}
