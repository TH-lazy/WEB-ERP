using System.Data;
using System.Net.Http.Json;
using System.Text.Json;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;
using OrderService.Models;
using OrderService.Repositories;

namespace OrderService.Services
{
    public class OrderAppService
    {
        private readonly OrderRepository _repo;
        private readonly IHttpClientFactory _httpFactory;

        public OrderAppService(OrderRepository repo, IHttpClientFactory httpFactory)
        {
            _repo = repo;
            _httpFactory = httpFactory;
        }

        private static Exception MapSqlException(SqlException ex) => ex.Number switch
        {
            50001 => new NotFoundException(ex.Message),
            50003 or 50009 => new BusinessException(ex.Message, ErrorCodes.Conflict, ex),
            >= 50000 and <= 50099 => new BusinessException(ex.Message, ErrorCodes.ValidationError, ex),
            _ => ex
        };

        public Task<IEnumerable<dynamic>> GetAllAsync(Guid? organizationId = null, int top = 100) => _repo.GetAllAsync(organizationId, top);

        public Task<PagedResult<dynamic>> GetPagedAsync(
            Guid? organizationId,
            string? search,
            string? orderStatus,
            string? channel,
            int page = 1,
            int pageSize = 20,
            DateTime? cursorCreatedAtUtc = null,
            Guid? cursorOrderId = null) =>
            _repo.GetPagedAsync(organizationId, search, orderStatus, channel, page, pageSize, cursorCreatedAtUtc, cursorOrderId);

        public async Task<object> GetByIdAsync(Guid orderId)
        {
            var detail = await _repo.GetDetailByIdAsync(orderId);
            if (detail == null)
                throw new NotFoundException($"Không tìm thấy đơn hàng {orderId}.");
            return detail;
        }

        public async Task<(object Data, string Message)> CreateAsync(CreateOrderRequest request)
        {
            if (request.Lines == null || request.Lines.Count == 0)
                throw new BusinessException("Đơn hàng phải có ít nhất 1 dòng sản phẩm.");

            if (request.IdempotencyKey == Guid.Empty)
                request.IdempotencyKey = Guid.NewGuid();

            var existing = await _repo.GetByIdempotencyKeyAsync(request.IdempotencyKey);
            if (existing != null)
            {
                return (new
                {
                    orderId = (Guid)existing.OrderId,
                    orderNo = (string)existing.OrderNo,
                    grandTotal = (decimal)existing.GrandTotal,
                    status = (string)existing.OrderStatus,
                    idempotentReplay = true
                }, "Yêu cầu trùng IdempotencyKey — trả về đơn hàng đã tạo trước đó.");
            }

            // Sắp xếp theo (WarehouseRef, VariantRef) tăng dần chống Deadlock khi giữ kho
            var sortedRaw = request.Lines
                .OrderBy(l => string.IsNullOrWhiteSpace(l.WarehouseRef) ? request.WarehouseRef : l.WarehouseRef, StringComparer.OrdinalIgnoreCase)
                .ThenBy(l => l.VariantRef)
                .ToList();

            foreach (var l in sortedRaw)
            {
                if (l.ProductRef == Guid.Empty || l.VariantRef == Guid.Empty)
                    throw new BusinessException("Mỗi dòng đơn hàng bắt buộc truyền đúng định danh ProductRef và VariantRef hợp lệ.");
                if (l.Qty <= 0) throw new BusinessException("Số lượng sản phẩm phải lớn hơn 0.", ErrorCodes.InvalidQuantity);
                if (l.ConversionFactorSnapshot <= 0) throw new BusinessException("Hệ số quy đổi đơn vị phải lớn hơn 0.");
                if (l.UnitPrice < 0 || l.LineDiscount < 0) throw new BusinessException("Đơn giá và chiết khấu dòng không được âm.");
                if (l.UnitCostSnapshot.HasValue && l.UnitCostSnapshot.Value < 0) throw new BusinessException("Giá vốn chốt tại thời điểm giao dịch không được âm.");
                if (!string.IsNullOrWhiteSpace(l.PricingParametersJson))
                {
                    try { using var _ = JsonDocument.Parse(l.PricingParametersJson); }
                    catch { throw new BusinessException("PricingParametersJson không đúng định dạng JSON."); }
                }
            }

            var transactionType = OrderDomainRules.ResolveTransactionType(request.TransactionType, sortedRaw);
            var computedLines = OrderDomainRules.ComputeLinesWithProration(sortedRaw, request.WarehouseRef, request.OrderDiscountAmount);
            var orderId = Guid.NewGuid();
            var orderNoPrefix = transactionType == "BUYBACK" ? "BB" : (transactionType == "TRADE_IN" ? "TI" : "SO");
            var orderNo = $"{orderNoPrefix}-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
            var expiresAtUtc = DateTime.UtcNow.AddMinutes(Math.Max(5, request.ReservationMinutes));
            var inventoryClient = _httpFactory.CreateClient("InventoryApi");
            var reservedSuccess = new List<(ComputedOrderLine Line, Guid MsgId, decimal ReserveQty)>();
            var preparedLines = new List<(ComputedOrderLine Line, Guid? MsgId, decimal? UnitCostSnapshot, decimal BaseQtySnapshot)>();

            try
            {
                foreach (var line in computedLines)
                {
                    var convFactor = line.Raw.ConversionFactorSnapshot > 0 ? line.Raw.ConversionFactorSnapshot : 1m;
                    var baseQty = line.Raw.BaseQtySnapshot.HasValue && line.Raw.BaseQtySnapshot.Value > 0
                        ? line.Raw.BaseQtySnapshot.Value
                        : Math.Round(line.Raw.Qty * convFactor, 6, MidpointRounding.AwayFromZero);

                    if (line.IsBuyback)
                    {
                        // Thu mua / Thu đổi theo BuyPrice: giá thu mua chính là giá vốn đầu vào của dòng hàng
                        var buybackUnitCost = line.Raw.UnitCostSnapshot ?? line.Raw.UnitPrice;
                        preparedLines.Add((line, null, buybackUnitCost, baseQty));
                        continue;
                    }

                    var reserveQty = Math.Round(baseQty, 3, MidpointRounding.AwayFromZero);
                    if (reserveQty <= 0) reserveQty = line.Raw.Qty;

                    var msgId = Guid.NewGuid();
                    var res = await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/reserve", new
                    {
                        messageId = msgId,
                        refNo = orderNo,
                        warehouseRef = line.WarehouseRef,
                        refLine = line.LineNumber,
                        variantRef = line.Raw.VariantRef,
                        skuCode = line.Raw.SkuCode,
                        qty = reserveQty
                    });

                    if (!res.IsSuccessStatusCode)
                    {
                        var body = await res.Content.ReadAsStringAsync();
                        throw new BusinessException($"Không thể giữ chỗ SKU {line.Raw.SkuCode} tại kho {line.WarehouseRef}: {body}", ErrorCodes.NotEnoughStock);
                    }

                    reservedSuccess.Add((line, msgId, reserveQty));

                    // Chốt giá vốn tại thời điểm giao dịch (AvgCost từ InventoryService × hệ số quy đổi đơn vị)
                    decimal? capturedUnitCost = line.Raw.UnitCostSnapshot;
                    if (!capturedUnitCost.HasValue)
                    {
                        try
                        {
                            var wh = Uri.EscapeDataString(line.WarehouseRef);
                            var costDoc = await inventoryClient.GetFromJsonAsync<JsonElement>($"/api/InventoryBalance/avg-cost?warehouseRef={wh}&variantRef={line.Raw.VariantRef}");
                            if (costDoc.TryGetProperty("data", out var dataEl) && dataEl.TryGetProperty("avgCost", out var avgEl) && avgEl.TryGetDecimal(out var avgCost) && avgCost >= 0)
                            {
                                capturedUnitCost = Math.Round(avgCost * convFactor, 4, MidpointRounding.AwayFromZero);
                            }
                        }
                        catch { /* Fallback best-effort nếu kho chưa có giá vốn */ }
                    }

                    preparedLines.Add((line, msgId, capturedUnitCost, baseQty));
                }

                var saleLines = computedLines.Where(l => !l.IsBuyback).ToList();
                var buybackLines = computedLines.Where(l => l.IsBuyback).ToList();

                var subTotal = saleLines.Sum(l => l.Raw.Qty * l.Raw.UnitPrice);
                var lineDiscountTotal = saleLines.Sum(l => l.Raw.LineDiscount);
                var orderDiscountTotal = saleLines.Sum(l => l.AllocatedOrderDiscount);
                var taxTotal = saleLines.Sum(l => l.TaxAmount);
                var grandTotal = saleLines.Sum(l => l.NetLineTotal) + Math.Max(0m, request.ShippingFee);
                var buybackTotal = buybackLines.Sum(l => l.NetLineTotal);
                var netSettlementAmount = grandTotal - buybackTotal;

                await _repo.CreateAsync(
                    orderId, orderNo, request, transactionType,
                    subTotal, lineDiscountTotal, orderDiscountTotal, taxTotal, grandTotal,
                    buybackTotal, netSettlementAmount,
                    expiresAtUtc, preparedLines);

                // Với các dòng thu mua (BUYBACK / TRADE_IN), nhập tồn kho ngay với giá vốn = BuyPrice
                foreach (var (line, _, unitCostSnapshot, baseQtySnapshot) in preparedLines.Where(x => x.Line.IsBuyback))
                {
                    try
                    {
                        await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/buyback-receive", new
                        {
                            refNo = orderNo,
                            organizationId = request.OrganizationId,
                            warehouseRef = line.WarehouseRef,
                            productRef = line.Raw.ProductRef,
                            variantRef = line.Raw.VariantRef,
                            skuCode = line.Raw.SkuCode,
                            productName = line.Raw.ProductNameSnapshot,
                            unitCode = line.Raw.BaseUnitCodeSnapshot ?? line.Raw.UnitCodeSnapshot,
                            qty = Math.Round(baseQtySnapshot, 3, MidpointRounding.AwayFromZero),
                            unitCost = unitCostSnapshot ?? line.Raw.UnitPrice,
                            reason = $"Thu mua/Thu đổi từ chứng từ {orderNo}"
                        });
                    }
                    catch { /* Best-effort inbound sync */ }
                }

                return (new
                {
                    orderId,
                    orderNo,
                    transactionType,
                    branchCode = request.BranchCode,
                    grandTotal,
                    buybackTotal,
                    netSettlementAmount,
                    orderDiscountAllocated = orderDiscountTotal,
                    taxAmount = taxTotal,
                    expiresAtUtc,
                    status = transactionType == "BUYBACK" ? "COMPLETED" : "RESERVED"
                }, transactionType == "BUYBACK"
                    ? "Chốt phiếu thu mua theo BuyPrice thành công."
                    : transactionType == "TRADE_IN"
                        ? "Chốt giao dịch thu đổi (bán mới & thu mua cũ) thành công."
                        : "Tạo đơn hàng V2 và giữ chỗ tồn kho thành công.");
            }
            catch (SqlException ex)
            {
                await ReleaseReservedLinesAsync(inventoryClient, orderNo, reservedSuccess);
                throw MapSqlException(ex);
            }
            catch
            {
                await ReleaseReservedLinesAsync(inventoryClient, orderNo, reservedSuccess);
                throw;
            }
        }

        public async Task<object> CancelAsync(Guid orderId, CancelOrderRequest request)
        {
            var order = await _repo.GetForCancelAsync(orderId);
            if (order == null)
                throw new NotFoundException($"Không tìm thấy đơn hàng {orderId}.");

            string currentStatus = order.OrderStatus;
            if (!OrderDomainRules.CanTransitionOrder(currentStatus, "CANCELLED"))
                throw new BusinessException($"Không thể hủy đơn hàng đang ở trạng thái '{currentStatus}'.", ErrorCodes.Conflict);

            List<dynamic> lines;
            try
            {
                lines = await _repo.CancelAsync(
                    orderId,
                    currentStatus,
                    (byte[])order.RowVersion,
                    request.Reason ?? "Hủy đơn hàng",
                    request.Actor ?? "system");
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }

            var inventoryClient = _httpFactory.CreateClient("InventoryApi");
            var releaseFailures = new List<string>();
            foreach (var line in lines)
            {
                decimal remainingToRelease = (decimal)line.Qty - (decimal)line.ShippedQty - (decimal)line.CancelledQty;
                if (remainingToRelease <= 0) continue;

                var releaseRes = await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/release", new
                {
                    messageId = Guid.NewGuid(),
                    refNo = (string)order.OrderNo,
                    warehouseRef = (string)line.WarehouseRef,
                    refLine = (int)line.LineNumber,
                    variantRef = (Guid)line.VariantRef,
                    qty = remainingToRelease
                });
                if (!releaseRes.IsSuccessStatusCode)
                {
                    releaseFailures.Add($"Line {(int)line.LineNumber} (HTTP {(int)releaseRes.StatusCode})");
                }
            }

            if (releaseFailures.Count > 0)
            {
                throw new BusinessException(
                    $"Đã hủy đơn {order.OrderNo} nhưng nhả tồn kho gặp lỗi ở: {string.Join(", ", releaseFailures)}. Hệ thống cần đối soát lại.",
                    ErrorCodes.Conflict);
            }

            return new { orderId, status = "CANCELLED", inventoryReleased = true };
        }

        public async Task<object> ShipAsync(Guid orderId, ShipOrderRequest request)
        {
            if (request.Lines == null || request.Lines.Count == 0)
                throw new BusinessException("Phiếu giao hàng phải có ít nhất 1 dòng sản phẩm.");

            var (order, orderLines) = await _repo.GetForShipAsync(orderId);
            if (order == null)
                throw new NotFoundException($"Không tìm thấy đơn hàng {orderId}.");

            string currentStatus = order.OrderStatus;
            if (!OrderDomainRules.CanTransitionOrder(currentStatus, "PARTIAL_SHIPPED") &&
                !OrderDomainRules.CanTransitionOrder(currentStatus, "SHIPPED"))
                throw new BusinessException($"Không thể xuất giao đơn hàng ở trạng thái '{currentStatus}'.", ErrorCodes.Conflict);

            var orderLinesMap = orderLines.ToDictionary(x => (Guid)x.OrderLineId, x => x);
            var plannedLines = new List<(ShipOrderLineRequest Req, dynamic OrdLine)>();

            foreach (var shipLine in request.Lines)
            {
                if (!orderLinesMap.TryGetValue(shipLine.OrderLineId, out var ordLine))
                    throw new NotFoundException($"Không tìm thấy dòng đơn hàng {shipLine.OrderLineId}.");

                decimal remaining = (decimal)ordLine.Qty - (decimal)ordLine.ShippedQty - (decimal)ordLine.CancelledQty;
                if (shipLine.ShipQty <= 0 || shipLine.ShipQty > remaining)
                    throw new BusinessException($"Số lượng giao ({shipLine.ShipQty}) vượt quá phần còn lại ({remaining}) của SKU {ordLine.SkuCode}.");

                plannedLines.Add((shipLine, ordLine));
            }

            var shipmentId = Guid.NewGuid();
            var shipmentNo = $"SHP-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
            var inventoryClient = _httpFactory.CreateClient("InventoryApi");

            var shipLinesTable = new DataTable();
            shipLinesTable.Columns.Add("ShipmentLineId", typeof(Guid));
            shipLinesTable.Columns.Add("OrderLineId", typeof(Guid));
            shipLinesTable.Columns.Add("VariantRef", typeof(Guid));
            shipLinesTable.Columns.Add("SkuCode", typeof(string));
            shipLinesTable.Columns.Add("ShippedQty", typeof(decimal));
            shipLinesTable.Columns.Add("IssueMessageId", typeof(Guid));

            var issuedSuccess = new List<(ShipOrderLineRequest ShipLine, dynamic OrdLine, Guid IssueMsgId)>();
            try
            {
                foreach (var (shipLine, ordLine) in plannedLines)
                {
                    var issueMsgId = Guid.NewGuid();
                    var res = await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/issue", new
                    {
                        messageId = issueMsgId,
                        refNo = (string)order.OrderNo,
                        warehouseRef = (string)ordLine.WarehouseRef,
                        refLine = (int)ordLine.LineNumber,
                        variantRef = (Guid)ordLine.VariantRef,
                        qty = shipLine.ShipQty
                    });

                    if (!res.IsSuccessStatusCode)
                        throw new BusinessException($"Xuất kho thất bại cho SKU {ordLine.SkuCode}.", ErrorCodes.NotEnoughStock);

                    issuedSuccess.Add((shipLine, ordLine, issueMsgId));
                    shipLinesTable.Rows.Add(
                        Guid.NewGuid(),
                        shipLine.OrderLineId,
                        (Guid)ordLine.VariantRef,
                        (string)ordLine.SkuCode,
                        shipLine.ShipQty,
                        issueMsgId);
                }

                var nextStatus = await _repo.CreateShipmentAsync(shipmentId, shipmentNo, orderId, currentStatus, request, shipLinesTable);

                // V5.1 Exact COGS: chụp AvgCost thực tế từ InventoryService vào ord.SalesOrderLines.UnitCostSnapshot
                foreach (var (shipLine, ordLine, _) in issuedSuccess)
                {
                    try
                    {
                        var wh = Uri.EscapeDataString((string)ordLine.WarehouseRef);
                        var varId = (Guid)ordLine.VariantRef;
                        var costDoc = await inventoryClient.GetFromJsonAsync<JsonElement>($"/api/InventoryBalance/avg-cost?warehouseRef={wh}&variantRef={varId}");
                        if (costDoc.TryGetProperty("data", out var dataEl) && dataEl.TryGetProperty("avgCost", out var avgEl) && avgEl.TryGetDecimal(out var avgCost) && avgCost > 0)
                        {
                            await _repo.SetLineUnitCostAsync(shipLine.OrderLineId, avgCost);
                        }
                    }
                    catch { /* Best-effort snapshot; báo cáo vẫn có fallback */ }
                }

                return new { shipmentId, shipmentNo, orderStatus = nextStatus };
            }
            catch (SqlException ex)
            {
                await CompensateIssuedLinesAsync(inventoryClient, (string)order.OrderNo, issuedSuccess);
                throw MapSqlException(ex);
            }
            catch
            {
                await CompensateIssuedLinesAsync(inventoryClient, (string)order.OrderNo, issuedSuccess);
                throw;
            }
        }

        public async Task<object> CreateReturnAsync(Guid orderId, CreateReturnRequest request)
        {
            if (request.Lines == null || request.Lines.Count == 0)
                throw new BusinessException("Phiếu trả hàng phải có ít nhất 1 dòng.");

            var returnId = Guid.NewGuid();
            var returnNo = $"RET-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";

            var returnLinesTable = new DataTable();
            returnLinesTable.Columns.Add("OrderLineId", typeof(Guid));
            returnLinesTable.Columns.Add("ReturnQty", typeof(decimal));
            returnLinesTable.Columns.Add("RestockType", typeof(string));
            returnLinesTable.Columns.Add("ItemCondition", typeof(string));

            foreach (var rLine in request.Lines)
            {
                returnLinesTable.Rows.Add(
                    rLine.OrderLineId,
                    rLine.ReturnQty,
                    string.IsNullOrWhiteSpace(rLine.RestockType) ? "SELLABLE" : rLine.RestockType.Trim().ToUpperInvariant(),
                    (object?)rLine.ItemCondition ?? DBNull.Value);
            }

            try
            {
                var (order, orderLines) = await _repo.GetForShipAsync(orderId);
                var totalRefund = await _repo.CreateReturnAsync(returnId, returnNo, orderId, request, returnLinesTable);

                // V4.2: Khép kín luồng Trả hàng -> Nhập hoàn tồn kho (SELLABLE hoặc DAMAGED) sang InventoryService
                int restockedCount = 0;
                if (order != null && orderLines.Count > 0)
                {
                    var lineMap = orderLines.ToDictionary(x => (Guid)x.OrderLineId, x => x);
                    var inventoryClient = _httpFactory.CreateClient("InventoryApi");
                    foreach (var rLine in request.Lines)
                    {
                        if (!lineMap.TryGetValue(rLine.OrderLineId, out var ordLine)) continue;
                        try
                        {
                            var restockRes = await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/restock", new
                            {
                                refNo = returnNo,
                                warehouseRef = (string)ordLine.WarehouseRef,
                                variantRef = (Guid)ordLine.VariantRef,
                                qty = rLine.ReturnQty,
                                restockType = string.IsNullOrWhiteSpace(rLine.RestockType) ? "SELLABLE" : rLine.RestockType.Trim().ToUpperInvariant(),
                                reason = $"Nhập hoàn kho từ phiếu trả hàng {returnNo}"
                            });
                            if (restockRes.IsSuccessStatusCode) restockedCount++;
                        }
                        catch { /* Best-effort sync, Outbox sẽ đối soát lại */ }
                    }
                }

                // V5.1: Enqueue sự kiện OrderReturned vào msg.OutboxMessages để CrmService tự động thu hồi điểm (Loyalty Clawback)
                try
                {
                    var evtId = Guid.NewGuid();
                    var orderDict = order as IDictionary<string, object>;
                    string orderNoVal = orderDict != null && orderDict.TryGetValue("OrderNo", out var oNo) && oNo != null
                        ? oNo.ToString() ?? orderId.ToString()
                        : orderId.ToString();
                    Guid orgIdVal = orderDict != null && orderDict.TryGetValue("OrganizationId", out var oOrg) && oOrg is Guid gOrg
                        ? gOrg
                        : Guid.Empty;
                    string? custRefVal = orderDict != null && orderDict.TryGetValue("CustomerRef", out var oCust)
                        ? oCust?.ToString()
                        : null;

                    var payload = JsonSerializer.Serialize(new
                    {
                        messageId = evtId,
                        returnNo,
                        orderNo = orderNoVal,
                        organizationId = orgIdVal,
                        organizationCode = "STORE",
                        ecosystemId = Guid.Parse("79000000-0000-0000-0000-000000000001"),
                        customerIdentityRef = custRefVal,
                        refundAmount = totalRefund
                    });
                    await _repo.EnqueueOutboxEventAsync(evtId, "SalesReturn", returnId, "OrderReturned", payload);
                }
                catch { /* Không làm fail phiếu trả hàng chính */ }

                return new { returnId, returnNo, refundAmount = totalRefund, inventoryRestockedLines = restockedCount };
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public Task<PagedResult<dynamic>> GetDeliveriesPagedAsync(Guid? organizationId, int page = 1, int pageSize = 20) =>
            _repo.GetDeliveriesPagedAsync(organizationId, page, pageSize);

        public Task<PagedResult<dynamic>> GetInvoicesPagedAsync(Guid? organizationId, int page = 1, int pageSize = 20) =>
            _repo.GetInvoicesPagedAsync(organizationId, page, pageSize);

        public async Task<dynamic> IssueInvoiceForOrderAsync(Guid orderId, string? buyerTaxCode = null)
        {
            try { return await _repo.IssueInvoiceForOrderAsync(orderId, buyerTaxCode); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public Task<object> GetSalesReportAsync(Guid? organizationId, int days = 30) =>
            _repo.GetSalesReportAsync(organizationId, days);

        public Task<object> GetDailyClosingReportAsync(Guid? organizationId, DateTime? reportDate = null) =>
            _repo.GetDailyClosingReportAsync(organizationId, reportDate);

        private static async Task CompensateIssuedLinesAsync(
            HttpClient inventoryClient,
            string orderNo,
            List<(ShipOrderLineRequest ShipLine, dynamic OrdLine, Guid IssueMsgId)> issuedSuccess)
        {
            foreach (var (shipLine, ordLine, _) in issuedSuccess)
            {
                try
                {
                    await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/restock", new
                    {
                        refNo = $"COMP-{orderNo}",
                        warehouseRef = (string)ordLine.WarehouseRef,
                        variantRef = (Guid)ordLine.VariantRef,
                        qty = shipLine.ShipQty,
                        restockType = "SELLABLE",
                        reason = $"Hoàn tác xuất kho do lỗi lưu Shipment của đơn {orderNo}"
                    });
                }
                catch { /* Best-effort compensating restock */ }
            }
        }

        private static async Task ReleaseReservedLinesAsync(
            HttpClient inventoryClient,
            string orderNo,
            List<(ComputedOrderLine Line, Guid MsgId, decimal ReserveQty)> reservedSuccess)
        {
            foreach (var (line, _, reserveQty) in reservedSuccess)
            {
                try
                {
                    await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/release", new
                    {
                        messageId = Guid.NewGuid(),
                        refNo = orderNo,
                        warehouseRef = line.WarehouseRef,
                        refLine = line.LineNumber,
                        variantRef = line.Raw.VariantRef,
                        qty = reserveQty
                    });
                }
                catch { /* Best-effort compensating release */ }
            }
        }
    }
}
