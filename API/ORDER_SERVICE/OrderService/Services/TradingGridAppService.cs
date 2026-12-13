using System.Net.Http.Json;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using Microsoft.Data.SqlClient;
using OrderService.Models;
using OrderService.Repositories;

namespace OrderService.Services
{
    public class TradingGridAppService
    {
        private readonly TradingGridRepository _repo;
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _config;
        private readonly ILogger<TradingGridAppService>? _logger;

        public TradingGridAppService(
            TradingGridRepository repo,
            IHttpClientFactory httpFactory,
            IConfiguration config,
            ILogger<TradingGridAppService>? logger = null)
        {
            _repo = repo;
            _httpFactory = httpFactory;
            _config = config;
            _logger = logger;
        }

        /// <summary>
        /// Saga Quyết toán 2 chiều (Bán ra + Thu đổi + Đổi điểm + Công nợ AR + Xuất/Nhập kho).
        /// Không bao giờ giữ SQL transaction mở qua lời gọi HTTP liên service.
        /// </summary>
        public async Task<object> SettleTradingOrderAsync(Guid organizationId, TradingSettleRequest req, string actor)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu ngữ cảnh OrganizationId hợp lệ.");
            if (req.SaleLines.Count == 0 && req.BuybackLines.Count == 0)
                throw new BusinessException("Phiếu giao dịch phải có ít nhất 1 dòng Hàng mới (Bán ra) hoặc Hàng cũ (Thu đổi).");

            if (req.IdempotencyKey == Guid.Empty)
                req.IdempotencyKey = Guid.NewGuid();

            var calc = TradingGridDomainEngine.ComputeSettlement(req);

            if (calc.DebtCreatedAmount > 0 && (!req.CustomerId.HasValue || req.CustomerId.Value == Guid.Empty))
                throw new BusinessException("Cần chọn khách hàng cụ thể khi phát sinh Tiền nợ (Ghi công nợ AR).");

            if (req.LoyaltyPointsRedeemed > 0 && (!req.CustomerId.HasValue || req.CustomerId.Value == Guid.Empty))
                throw new BusinessException("Cần chọn khách hàng thành viên khi thực hiện Đổi điểm thưởng.");

            var orderId = Guid.NewGuid();
            var nowVn = DateTime.UtcNow.AddHours(7);
            var orderNo = $"GD-{nowVn:yyMMdd}-{Random.Shared.Next(100000, 999999)}";
            var sagaSteps = new Dictionary<string, string>();
            bool loyaltyRedeemed = false;

            // Step 1: Đổi điểm thưởng (Atomic + Idempotent trên CrmService)
            if (req.LoyaltyPointsRedeemed > 0 && req.CustomerId.HasValue)
            {
                await CallCrmInternalAsync(
                    "/api/customers/internal/loyalty/redeem",
                    organizationId,
                    new
                    {
                        customerId = req.CustomerId.Value,
                        pointsToRedeem = req.LoyaltyPointsRedeemed,
                        refOrderNo = orderNo,
                        idempotencyKey = req.IdempotencyKey,
                        vndPerPoint = req.LoyaltyPointToVndRate <= 0 ? 1000m : req.LoyaltyPointToVndRate
                    },
                    throwOnError: true);
                loyaltyRedeemed = true;
                sagaSteps["loyaltyRedeem"] = "OK";
            }

            dynamic? persisted;
            try
            {
                // Step 2: Lưu nguyên tử Order + Lines + Multi-Payments trong Shop_OrderDb
                persisted = await _repo.CreateAndSettleAsync(orderId, orderNo, organizationId, req, calc, actor);
                sagaSteps["orderPersistence"] = "OK";
            }
            catch (SqlException ex)
            {
                if (loyaltyRedeemed)
                    await TryRollbackLoyaltyAsync(organizationId, req.IdempotencyKey);
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
            catch
            {
                if (loyaltyRedeemed)
                    await TryRollbackLoyaltyAsync(organizationId, req.IdempotencyKey);
                throw;
            }

            // Step 3: Đồng bộ Kho (Xuất kho hàng bán có VariantRef & Nhập kho thu mua có VariantRef)
            int invIssued = 0;
            int invBuyback = 0;
            int lineIdx = 0;
            foreach (var line in calc.ComputedLines)
            {
                lineIdx++;
                if (!line.Source.VariantRef.HasValue || line.Source.VariantRef.Value == Guid.Empty)
                    continue;

                var wh = string.IsNullOrWhiteSpace(line.Source.WarehouseRef) ? req.WarehouseRef : line.Source.WarehouseRef;
                if (line.LineType == "SALE")
                {
                    var ok = await TryCallInventoryAsync(
                        "/api/InventoryBalance/issue",
                        organizationId,
                        new
                        {
                            messageId = Guid.NewGuid(),
                            refNo = orderNo,
                            warehouseRef = wh,
                            refLine = lineIdx,
                            variantRef = line.Source.VariantRef.Value,
                            qty = line.Source.Qty <= 0 ? 1m : line.Source.Qty,
                            consumeReservation = false
                        });
                    if (ok) invIssued++;
                }
                else if (line.LineType == "BUYBACK")
                {
                    var ok = await TryCallInventoryAsync(
                        "/api/InventoryBalance/buyback-receive",
                        organizationId,
                        new
                        {
                            refNo = orderNo,
                            organizationId,
                            warehouseRef = wh,
                            productRef = line.Source.ProductRef,
                            variantRef = line.Source.VariantRef.Value,
                            skuCode = line.Source.SkuCode ?? string.Empty,
                            productName = line.Source.ProductName ?? string.Empty,
                            unitCode = string.IsNullOrWhiteSpace(line.Source.UnitCode) ? "CHI" : line.Source.UnitCode.Trim().ToUpperInvariant(),
                            qty = line.Source.Qty <= 0 ? 1m : line.Source.Qty,
                            unitCost = line.LineTotal,
                            reason = "Thu doi Trading Grid"
                        });
                    if (ok) invBuyback++;
                }
            }
            sagaSteps["inventorySync"] = $"ISSUED:{invIssued},BUYBACK:{invBuyback}";

            // Step 4: Ghi Công nợ AR trên CrmService nếu phát sinh tiền nợ
            if (calc.DebtCreatedAmount > 0 && req.CustomerId.HasValue)
            {
                var debtOk = await CallCrmInternalAsync(
                    "/api/customers/internal/debts/from-order",
                    organizationId,
                    new
                    {
                        customerId = req.CustomerId.Value,
                        organizationId,
                        refOrderNo = orderNo,
                        debtAmount = calc.DebtCreatedAmount,
                        dueDays = 30,
                        idempotencyKey = req.IdempotencyKey
                    },
                    throwOnError: false);
                sagaSteps["crmArDebt"] = debtOk ? "OK" : "DEFERRED_RETRY";
            }

            return new
            {
                order = persisted,
                calculation = new
                {
                    calc.TransactionType,
                    calc.SaleSubTotal,
                    calc.BuybackTotal,
                    calc.RemainderBeforeAdjust,
                    calc.OrderPercentDiscount,
                    calc.EffectiveOrderDiscount,
                    calc.LoyaltyDiscountAmount,
                    calc.TotalTaxAmount,
                    calc.GrandTotal,
                    calc.NetSettlementAmount,
                    calc.TotalPaidAmount,
                    calc.DebtCreatedAmount
                },
                sagaSteps
            };
        }

        public Task<IReadOnlyList<dynamic>> GetRecentTradingOrdersAsync(Guid organizationId, int top = 50) =>
            _repo.GetRecentTradingOrdersAsync(organizationId, top);

        private async Task<bool> CallCrmInternalAsync(string path, Guid orgId, object payload, bool throwOnError)
        {
            try
            {
                var client = _httpFactory.CreateClient("CrmApi");
                using var httpReq = new HttpRequestMessage(HttpMethod.Post, path);
                httpReq.Headers.TryAddWithoutValidation("X-Organization-Id", orgId.ToString());
                httpReq.Headers.TryAddWithoutValidation(InternalServiceKeyGuard.HeaderName, InternalServiceKeyGuard.ResolveExpectedKey(_config));
                httpReq.Content = JsonContent.Create(payload);
                using var res = await client.SendAsync(httpReq);
                if (!res.IsSuccessStatusCode)
                {
                    var body = await res.Content.ReadAsStringAsync();
                    if (throwOnError)
                        throw new BusinessException($"Thao tác CRM thất bại ({(int)res.StatusCode}): {body}");
                    _logger?.LogWarning("CRM internal call {Path} trả về HTTP {Status}: {Body}", path, (int)res.StatusCode, body);
                    return false;
                }
                return true;
            }
            catch (BusinessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (throwOnError)
                    throw new BusinessException($"Không thể kết nối CrmService cho thao tác '{path}': {ex.Message}");
                _logger?.LogWarning(ex, "Lỗi kết nối CrmService tại {Path}", path);
                return false;
            }
        }

        private async Task TryRollbackLoyaltyAsync(Guid orgId, Guid idempotencyKey)
        {
            try
            {
                await CallCrmInternalAsync("/api/customers/internal/loyalty/rollback", orgId, new { idempotencyKey }, throwOnError: false);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Rollback điểm thưởng thất bại cho IdempotencyKey={Key}", idempotencyKey);
            }
        }

        private async Task<bool> TryCallInventoryAsync(string path, Guid orgId, object payload)
        {
            try
            {
                var client = _httpFactory.CreateClient("InventoryInternalApi");
                using var httpReq = new HttpRequestMessage(HttpMethod.Post, path);
                httpReq.Headers.TryAddWithoutValidation("X-Organization-Id", orgId.ToString());
                httpReq.Content = JsonContent.Create(payload);
                using var res = await client.SendAsync(httpReq);
                return res.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Đồng bộ tồn kho {Path} gặp lỗi (tiếp tục best-effort cho phiếu thủ công).", path);
                return false;
            }
        }
    }
}
