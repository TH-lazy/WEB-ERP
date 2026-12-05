using System.Net;
using ERP.BuildingBlocks.Pricing;
using ERP.BuildingBlocks.Security;
using InventoryService.Workers;
using OrderService.Services;
using Xunit;

namespace ERP.UnitTests
{
    /// <summary>
    /// Kiểm thử đơn vị cho ERP-SPEC-001 (IMP-ARCH-001):
    /// - Cost Layer Engine (FIFO / FEFO / MWAC / SPECIFIC_ID)
    /// - Kịch bản vàng Nhập Lần A 10tr / Lần B 12tr -> Bán 3x11.5tr -> Bán tiếp 1x11.5tr (lỗ -500k)
    /// - Bất biến kế toán: Tồn đầu + Nhập = Xuất COGS + Tồn cuối
    /// - Công thức gợi ý giá bán (Markup & Target Margin)
    /// - Margin Guard Policy & bảo mật giá vốn (BR-05 & BR-06)
    /// </summary>
    public class CostingAndPricingV7Tests
    {
        private static List<CostLayerPricingEngine.CostLayerInput> BuildLotABLayers() => new()
        {
            new CostLayerPricingEngine.CostLayerInput
            {
                CostLayerId = Guid.Parse("10000000-0000-0000-0000-000000000001"),
                SourceDocumentNo = "GRN-01",
                RemainingQty = 2m,
                BaseUnitCost = 10_000_000m,
                LandedCostPerUnit = 0m,
                ReceivedAtUtc = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc)
            },
            new CostLayerPricingEngine.CostLayerInput
            {
                CostLayerId = Guid.Parse("10000000-0000-0000-0000-000000000002"),
                SourceDocumentNo = "GRN-02",
                RemainingQty = 2m,
                BaseUnitCost = 12_000_000m,
                LandedCostPerUnit = 0m,
                ReceivedAtUtc = new DateTime(2026, 12, 5, 8, 0, 0, DateTimeKind.Utc)
            }
        };

        [Fact]
        public void AC_C1_Fifo_LotA10M_LotB12M_Sell3Then1At11_5M_MatchesExactCogsAndShowsHonestLoss()
        {
            // Nhập Lần A: 2 x 10tr = 20tr; Lần B: 2 x 12tr = 24tr -> Tổng nhập = 44tr
            var layers = BuildLotABLayers();
            decimal totalIn = 44_000_000m;

            // Bán đợt 1: 3 cái x 11.5tr chưa VAT = 34.5tr
            var issue1 = CostLayerPricingEngine.AllocateCostLayers(layers, 3m, "FIFO");
            Assert.Equal("FIFO", issue1.CostingMethodUsed);
            Assert.Equal(32_000_000m, issue1.TotalCost);
            Assert.Equal(12_000_000m, issue1.RemainingValuation);
            Assert.Equal(1m, issue1.RemainingQty);
            Assert.Equal(2, issue1.Allocations.Count);
            Assert.Equal(20_000_000m, issue1.Allocations[0].TotalCost); // 2 x 10tr
            Assert.Equal(12_000_000m, issue1.Allocations[1].TotalCost); // 1 x 12tr

            var (gp1, margin1) = CostLayerPricingEngine.ComputeGrossMargin(34_500_000m, issue1.TotalCost);
            Assert.Equal(2_500_000m, gp1);
            Assert.Equal(7.25m, margin1);
            // Bất biến kế toán đợt 1: 44tr = 32tr + 12tr
            Assert.Equal(totalIn, issue1.TotalCost + issue1.RemainingValuation);

            // Bán đợt 2: 1 cái còn lại từ Layer-B (12tr) với giá 11.5tr -> LỖ -500.000 ₫ (KHÔNG kẹp về 0!)
            var remainingLayers = new[]
            {
                new CostLayerPricingEngine.CostLayerInput
                {
                    CostLayerId = layers[1].CostLayerId,
                    SourceDocumentNo = "GRN-02",
                    RemainingQty = 1m,
                    BaseUnitCost = 12_000_000m,
                    ReceivedAtUtc = layers[1].ReceivedAtUtc
                }
            };
            var issue2 = CostLayerPricingEngine.AllocateCostLayers(remainingLayers, 1m, "FIFO");
            Assert.Equal(12_000_000m, issue2.TotalCost);
            Assert.Equal(0m, issue2.RemainingValuation);

            var (gp2, margin2) = CostLayerPricingEngine.ComputeGrossMargin(11_500_000m, issue2.TotalCost);
            Assert.Equal(-500_000m, gp2);
            Assert.Equal(-4.35m, margin2);

            // Tổng cả 2 đơn: Doanh thu thuần 46tr - Tổng COGS 44tr = +2tr
            Assert.Equal(2_000_000m, gp1 + gp2);
            Assert.Equal(totalIn, issue1.TotalCost + issue2.TotalCost + issue2.RemainingValuation);
        }

        [Fact]
        public void AC_C2_Mwac_LotA10M_LotB12M_Sell3_Returns33MCogsAndMaintainsInvariant()
        {
            var layers = BuildLotABLayers();
            var issue = CostLayerPricingEngine.AllocateCostLayers(layers, 3m, "MWAC");

            Assert.Equal("MWAC", issue.CostingMethodUsed);
            Assert.Equal(33_000_000m, issue.TotalCost);
            Assert.Equal(11_000_000m, issue.EffectiveUnitCost);
            Assert.Equal(11_000_000m, issue.RemainingValuation);
            Assert.Equal(44_000_000m, issue.TotalCost + issue.RemainingValuation);

            var (gp, marginPct) = CostLayerPricingEngine.ComputeGrossMargin(34_500_000m, issue.TotalCost);
            Assert.Equal(1_500_000m, gp);
            Assert.Equal(4.35m, marginPct);
        }

        [Fact]
        public void AC_C2_SpecificId_SerialFromLotB_ReturnsExact12MCogs()
        {
            var layers = new[]
            {
                new CostLayerPricingEngine.CostLayerInput
                {
                    SourceDocumentNo = "GRN-01",
                    RemainingQty = 1m,
                    BaseUnitCost = 10_000_000m,
                    SerialNo = "IMEI-LOT-A-001",
                    ReceivedAtUtc = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc)
                },
                new CostLayerPricingEngine.CostLayerInput
                {
                    SourceDocumentNo = "GRN-02",
                    RemainingQty = 1m,
                    BaseUnitCost = 12_000_000m,
                    SerialNo = "IMEI-LOT-B-002",
                    ReceivedAtUtc = new DateTime(2026, 12, 5, 8, 0, 0, DateTimeKind.Utc)
                }
            };

            var issue = CostLayerPricingEngine.AllocateCostLayers(layers, 1m, "FIFO", serialNo: "IMEI-LOT-B-002");
            Assert.Equal("SPECIFIC_ID", issue.CostingMethodUsed);
            Assert.Equal(12_000_000m, issue.TotalCost);
            Assert.Equal(10_000_000m, issue.RemainingValuation);
        }

        [Fact]
        public void Fefo_PicksEarliestExpiryDateBeforeOlderReceiptWithLaterExpiry()
        {
            var layers = new[]
            {
                new CostLayerPricingEngine.CostLayerInput
                {
                    SourceDocumentNo = "GRN-EARLY-LATE-EXP",
                    RemainingQty = 5m,
                    BaseUnitCost = 100_000m,
                    ReceivedAtUtc = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
                    ExpiryDate = new DateTime(2027, 12, 31)
                },
                new CostLayerPricingEngine.CostLayerInput
                {
                    SourceDocumentNo = "GRN-LATE-SOON-EXP",
                    RemainingQty = 3m,
                    BaseUnitCost = 120_000m,
                    ReceivedAtUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                    ExpiryDate = new DateTime(2027, 1, 15)
                }
            };

            var issue = CostLayerPricingEngine.AllocateCostLayers(layers, 4m, "FEFO");
            Assert.Equal("FEFO", issue.CostingMethodUsed);
            Assert.Equal("GRN-LATE-SOON-EXP", issue.Allocations[0].SourceDocumentNo);
            Assert.Equal(3m, issue.Allocations[0].AllocatedQty);
            Assert.Equal(460_000m, issue.TotalCost); // 3*120k + 1*100k
        }

        [Fact]
        public void SuggestedPrice_CalculatesMarkupAndTargetMarginAccurately()
        {
            // Target Margin 15% trên giá vốn 12tr -> 12,000,000 / 0.85 = 14,117,647
            var targetPrice = CostLayerPricingEngine.CalculateSuggestedPrice(12_000_000m, "TARGET_MARGIN", 15m);
            Assert.Equal(14_117_647m, targetPrice);

            // Markup 20% trên giá vốn 10tr -> 12,000,000
            var markupPrice = CostLayerPricingEngine.CalculateSuggestedPrice(10_000_000m, "MARKUP_ON_LATEST", 20m);
            Assert.Equal(12_000_000m, markupPrice);
        }

        [Fact]
        public void MarginGuard_EnforcesBlock_RequireApproval_AndHidesCostForCashier()
        {
            // Policy BLOCK: bán 11.5tr < giá vốn 12tr -> bị chặn và ẩn giá vốn thô nếu revealCostInMessage = false
            var blocked = CostLayerPricingEngine.EvaluateMarginGuard(
                unitPrice: 11_500_000m, qty: 1m, lineDiscount: 0m, allocatedOrderDiscount: 0m,
                estimatedUnitCost: 12_000_000m, minSellingPrice: null,
                policy: "BLOCK", hasOverridePermission: false, belowCostReason: null, revealCostInMessage: false);
            Assert.False(blocked.Allowed);
            Assert.Equal("ERR_BELOW_COST_BLOCKED", blocked.ErrorCode);
            Assert.DoesNotContain("12,000,000", blocked.Message);

            // Policy REQUIRE_MANAGER_APPROVAL: thiếu quyền -> chặn
            var needApprove = CostLayerPricingEngine.EvaluateMarginGuard(
                unitPrice: 11_500_000m, qty: 1m, lineDiscount: 0m, allocatedOrderDiscount: 0m,
                estimatedUnitCost: 12_000_000m, minSellingPrice: null,
                policy: "REQUIRE_MANAGER_APPROVAL", hasOverridePermission: false, belowCostReason: "Xả hàng");
            Assert.False(needApprove.Allowed);
            Assert.True(needApprove.RequiresApproval);
            Assert.Equal("ERR_BELOW_COST_APPROVAL_REQUIRED", needApprove.ErrorCode);

            // Policy REQUIRE_MANAGER_APPROVAL: có quyền + lý do -> cho phép kèm cảnh báo BELOW_COST
            var approved = CostLayerPricingEngine.EvaluateMarginGuard(
                unitPrice: 11_500_000m, qty: 1m, lineDiscount: 0m, allocatedOrderDiscount: 0m,
                estimatedUnitCost: 12_000_000m, minSellingPrice: null,
                policy: "REQUIRE_MANAGER_APPROVAL", hasOverridePermission: true, belowCostReason: "Xả kho cuối quý");
            Assert.True(approved.Allowed);
            Assert.Equal("BELOW_COST", approved.WarningLevel);
            Assert.Equal(-500_000m, approved.GrossProfitPerUnit);
        }

        [Fact]
        public void DEF_V7_004_PartialShippedOrderPayment_NeverDoublePostsCogs()
        {
            // Đơn đã giao một phần (PARTIAL_SHIPPED) đã có sự kiện OrderShipped riêng -> thanh toán sau đó KHÔNG tự động xuất POS -> IncludeCogs PHẢI là false!
            var partialShippedPolicy = PaymentAppService.ComputeOrderPaidCogsPolicy(autoIssuedPos: false, autoIssuedCogs: 32_000_000m);
            Assert.False(partialShippedPolicy.IncludeCogs);
            Assert.Equal(0m, partialShippedPolicy.CogsAmount);

            // Chỉ khi phiên thanh toán POS này vừa Auto-Issue (emitAccountingShippedEvent = false) mới gộp đúng phần autoIssuedCogs vào OrderPaid
            var posAutoIssuedPolicy = PaymentAppService.ComputeOrderPaidCogsPolicy(autoIssuedPos: true, autoIssuedCogs: 32_000_000m);
            Assert.True(posAutoIssuedPolicy.IncludeCogs);
            Assert.Equal(32_000_000m, posAutoIssuedPolicy.CogsAmount);
        }

        [Fact]
        public void DEF_V7_005_MixedReturn_SellableAndDamaged_PreservesSellableCogsReversal()
        {
            // Phiếu trả hàng hỗn hợp: Dòng 1 SELLABLE (giá vốn 10tr x 1 = 10tr), Dòng 2 DAMAGED (giá vốn 12tr x 1 -> không đảo 156/632)
            var summary = OrderAppService.ComputeReturnAccountingSummary(new[]
            {
                new ReturnAccountingLineInput(LineTotal: 13_200_000m, LineTax: 1_200_000m, OrderQty: 1m, ReturnQty: 1m, UnitCostSnapshot: 10_000_000m, RestockType: "SELLABLE"),
                new ReturnAccountingLineInput(LineTotal: 15_400_000m, LineTax: 1_400_000m, OrderQty: 1m, ReturnQty: 1m, UnitCostSnapshot: 12_000_000m, RestockType: "DAMAGED")
            });

            Assert.Equal("MIXED", summary.RestockTypeSummary);
            Assert.Equal(26_000_000m, summary.NetReturnRevenue);
            Assert.Equal(2_600_000m, summary.ReturnTaxAmount);
            // Quan trọng: ReturnedCogsAmount chỉ tính dòng SELLABLE = 10tr, tuyệt đối không bị triệt tiêu về 0 do có dòng DAMAGED!
            Assert.Equal(10_000_000m, summary.ReturnedCogsAmount);
        }

        [Fact]
        public async Task DEF_V7_004_InventoryOutboxRelay_DoesNotMarkProcessed_WhenAccountingOrProductFails()
        {
            var payload = System.Text.Json.JsonSerializer.Serialize(new
            {
                messageId = Guid.NewGuid(),
                organizationId = Guid.NewGuid(),
                grnNo = "GRN-TEST-001",
                poNo = "PO-TEST-001",
                warehouseRef = "HCM-MAIN",
                totalInventoryValue = 20_000_000m,
                costUpdates = new[]
                {
                    new { variantRef = Guid.NewGuid(), avgCost = 10_000_000m, latestReceiptCost = 10_000_000m, nextFifoCost = 10_000_000m }
                }
            });

            // Case 1: AccountingService trả 503 -> Relay phải trả Success = false (không đánh dấu Processed giả!)
            var factoryAccFail = new StubHttpClientFactory(new Dictionary<string, HttpStatusCode>
            {
                ["AccountingApi"] = HttpStatusCode.ServiceUnavailable,
                ["ProductApi"] = HttpStatusCode.OK
            });
            var resAccFail = await InventoryOutboxRelayWorker.RelayGrnReceivedAsync(factoryAccFail, payload, Guid.NewGuid(), null, CancellationToken.None);
            Assert.False(resAccFail.Success);
            Assert.Contains("503", resAccFail.ErrorMessage);

            // Case 2: Accounting OK nhưng ProductService trả 500 -> Relay vẫn phải trả Success = false để retry đồng bộ CostSnapshot!
            var factoryProdFail = new StubHttpClientFactory(new Dictionary<string, HttpStatusCode>
            {
                ["AccountingApi"] = HttpStatusCode.OK,
                ["ProductApi"] = HttpStatusCode.InternalServerError
            });
            var resProdFail = await InventoryOutboxRelayWorker.RelayGrnReceivedAsync(factoryProdFail, payload, Guid.NewGuid(), null, CancellationToken.None);
            Assert.False(resProdFail.Success);
            Assert.Contains("500", resProdFail.ErrorMessage);

            // Case 3: Cả 2 trả HTTP 200 -> Relay mới trả Success = true
            var factoryAllOk = new StubHttpClientFactory(new Dictionary<string, HttpStatusCode>
            {
                ["AccountingApi"] = HttpStatusCode.OK,
                ["ProductApi"] = HttpStatusCode.OK
            });
            var resAllOk = await InventoryOutboxRelayWorker.RelayGrnReceivedAsync(factoryAllOk, payload, Guid.NewGuid(), null, CancellationToken.None);
            Assert.True(resAllOk.Success);
            Assert.Null(resAllOk.ErrorMessage);
        }

        [Fact]
        public void DEF_V7_002_And_003_ServerMarginPolicyNormalization_And_OrderSagaScopes()
        {
            // Server policy chuẩn hóa chặt, không chấp nhận giá trị lạ từ client
            Assert.Equal("BLOCK", OrderAppService.ResolveEffectiveMarginPolicy("block"));
            Assert.Equal("REQUIRE_MANAGER_APPROVAL", OrderAppService.ResolveEffectiveMarginPolicy("REQUIRE_MANAGER_APPROVAL"));
            Assert.Equal("ALLOW_WITH_WARNING", OrderAppService.ResolveEffectiveMarginPolicy("INVALID_BYPASS"));

            // OrderSaga System Token phải có đủ quyền gọi InventoryService/ProductService/SettingsService mà không bị 403 khi user là SALE_STAFF
            var scopes = InternalServiceTokenHelper.GetLeastPrivilegeScopes("order-saga");
            Assert.Contains("internal.system", scopes);
            Assert.Contains("inventory.stock.issue", scopes);
            Assert.Contains("inventory.stock.view", scopes);
            Assert.Contains("inventory.stock.receipt", scopes);
            Assert.Contains("pricing.cost.view", scopes);
            Assert.Contains("settings.system.view", scopes);

            // OBS-V7-003: Trích xuất SerialNo từ PricingParametersJson cho POS Auto-Issue SPECIFIC_ID
            Assert.Equal("IMEI-IP16-0001", PaymentAppService.ExtractSerialNoFromPricingParameters("{\"pricingMode\":\"FIXED\",\"serialNo\":\"IMEI-IP16-0001\"}"));
            Assert.Null(PaymentAppService.ExtractSerialNoFromPricingParameters("{\"pricingMode\":\"FIXED\",\"serialNo\":null}"));
            Assert.Null(PaymentAppService.ExtractSerialNoFromPricingParameters(null));
        }

        private sealed class StubHttpClientFactory : IHttpClientFactory
        {
            private readonly Dictionary<string, HttpStatusCode> _statusByName;

            public StubHttpClientFactory(Dictionary<string, HttpStatusCode> statusByName) => _statusByName = statusByName;

            public HttpClient CreateClient(string name)
            {
                var status = _statusByName.TryGetValue(name, out var s) ? s : HttpStatusCode.OK;
                return new HttpClient(new StubMessageHandler(status))
                {
                    BaseAddress = new Uri("http://127.0.0.1:5999")
                };
            }
        }

        private sealed class StubMessageHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            public StubMessageHandler(HttpStatusCode status) => _status = status;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                => Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent("{\"success\":true}") });
        }
    }
}
