using System.Data;
using System.Net.Http.Json;
using System.Text.Json;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using Microsoft.Data.SqlClient;
using OrderService.Models;
using OrderService.Repositories;

namespace OrderService.Services
{
    /// <summary>
    /// Tầng Application Service cho V15.0 F&B Full-Service (FloorPlan, OpenTab, Split/Merge, KDS, QR Menu & BOM Backflush).
    /// Tuân thủ kiến trúc 4 lớp (Rules.md): Validate Input -> Server Price/Modifier Resolution -> Repository SP -> Inter-service Saga/Outbox.
    /// </summary>
    public class FnbDiningAppService
    {
        private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

        private readonly FnbDiningRepository _repo;
        private readonly OrderRepository _orderRepo;
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _config;
        private readonly IAppCacheService? _cache;
        private readonly ILogger<FnbDiningAppService>? _logger;

        public FnbDiningAppService(
            FnbDiningRepository repo,
            OrderRepository orderRepo,
            IHttpClientFactory httpFactory,
            IConfiguration config,
            IAppCacheService? cache = null,
            ILogger<FnbDiningAppService>? logger = null)
        {
            _repo = repo;
            _orderRepo = orderRepo;
            _httpFactory = httpFactory;
            _config = config;
            _cache = cache;
            _logger = logger;
        }

        private static AppException? TryMapSqlException(SqlException ex)
        {
            if (ex.Number == 50009) return new ConflictException(ex.Message, ex);
            return SqlErrorMapper.TryMap(ex.Number, ex.Message, ex);
        }

        // =========================================================================
        // PURE DOMAIN VALIDATORS & TRANSFORMERS (UNIT-TESTABLE WITHOUT INFRA)
        // =========================================================================

        /// <summary>
        /// Kiểm tra cổng phiên bàn cho QR Menu công khai (DEF-V15-004 & DEF-V15-007):
        /// - Luôn chặn bàn CLEANING, RESERVED, BILL_PRINTED (409 Conflict).
        /// - Mặc định yêu cầu bàn đã được nhân viên mở (OCCUPIED + có ActiveOrderId) chống spam bàn trống.
        /// </summary>
        public static void ValidateQrTableSessionGate(string? tableStatus, Guid? activeOrderId, bool allowAutoOpenTable)
        {
            var status = (tableStatus ?? string.Empty).Trim().ToUpperInvariant();
            if (status is "CLEANING" or "RESERVED")
            {
                throw new ConflictException($"Bàn hiện đang ở trạng thái {status}, không thể gọi món qua QR.");
            }
            if (status == "BILL_PRINTED")
            {
                throw new ConflictException("Bàn đã in hóa đơn tạm tính. Vui lòng báo nhân viên nếu muốn gọi thêm món.");
            }
            if (!allowAutoOpenTable && (status != "OCCUPIED" || !activeOrderId.HasValue || activeOrderId.Value == Guid.Empty))
            {
                throw new ConflictException("Bàn chưa được nhân viên mở phục vụ. Vui lòng báo nhân viên mở bàn trước khi tự gọi món qua QR.");
            }
        }

        /// <summary>
        /// Áp giá bán & metadata từ Catalog server-side, triệt tiêu hoàn toàn Price Tampering (DEF-V15-002).
        /// </summary>
        public static FnbOrderLineInput ApplyAuthoritativeCatalogPricing(
            FnbOrderLineInput input,
            ServerCatalogPriceSnapshot? serverCatalog,
            IReadOnlyDictionary<string, FnbSelectedModifierInput>? serverModifiersByCode,
            bool isPublicQr)
        {
            if (input.Qty <= 0m)
                throw new BusinessException("Số lượng món phải lớn hơn 0.");
            if (input.UnitPrice < 0m)
                throw new BusinessException("Đơn giá món không được âm.");
            if (input.ProductRef == Guid.Empty || input.VariantRef == Guid.Empty)
                throw new BusinessException("Thiếu mã sản phẩm hoặc biến thể (ProductRef / VariantRef).");

            if (isPublicQr && (serverCatalog == null || serverCatalog.EffectivePrice <= 0m))
            {
                throw new BusinessException(
                    $"Không thể xác thực giá bán niêm yết của món '{input.ProductName}' từ hệ thống Catalog. Vui lòng thử lại hoặc báo nhân viên.");
            }

            // Chuẩn hóa danh sách Modifier/Topping và cộng phụ thu từ server (không tin ExtraPrice client trên QR!)
            var parsedModifiers = ExtractModifiersFromInput(input);
            decimal modifierExtraPrice = 0m;
            var normalizedMods = new List<FnbSelectedModifierInput>();

            foreach (var m in parsedModifiers)
            {
                if (serverModifiersByCode != null
                    && !string.IsNullOrWhiteSpace(m.OptionCode)
                    && serverModifiersByCode.TryGetValue(m.OptionCode.Trim(), out var officialMod))
                {
                    normalizedMods.Add(new FnbSelectedModifierInput
                    {
                        OptionCode = officialMod.OptionCode,
                        OptionName = officialMod.OptionName,
                        ExtraPrice = Math.Max(0m, officialMod.ExtraPrice),
                        IngredientAction = officialMod.IngredientAction,
                        TargetIngredientVariantId = officialMod.TargetIngredientVariantId,
                        IngredientVariantId = officialMod.IngredientVariantId,
                        IngredientSku = officialMod.IngredientSku,
                        IngredientName = officialMod.IngredientName,
                        IngredientQty = officialMod.IngredientQty,
                        IngredientUnitCode = officialMod.IngredientUnitCode
                    });
                    modifierExtraPrice += Math.Max(0m, officialMod.ExtraPrice);
                }
                else if (!isPublicQr)
                {
                    var safeExtra = Math.Max(0m, m.ExtraPrice);
                    m.ExtraPrice = safeExtra;
                    normalizedMods.Add(m);
                    modifierExtraPrice += safeExtra;
                }
            }

            decimal basePrice;
            if (serverCatalog != null && serverCatalog.EffectivePrice > 0m)
            {
                basePrice = serverCatalog.EffectivePrice;
            }
            else
            {
                if (input.UnitPrice <= 0m)
                    throw new BusinessException($"Món '{input.ProductName}' chưa được cấu hình giá bán hợp lệ (> 0).");
                basePrice = input.UnitPrice;
            }

            var finalPrice = Math.Round(basePrice + modifierExtraPrice, 2, MidpointRounding.AwayFromZero);

            string? modifiersJson = normalizedMods.Count > 0
                ? JsonSerializer.Serialize(normalizedMods, JsonOpts)
                : (string.IsNullOrWhiteSpace(input.ModifiersJson) ? null : input.ModifiersJson);

            string? modifiersText = !string.IsNullOrWhiteSpace(input.ModifiersText)
                ? input.ModifiersText.Trim()
                : (normalizedMods.Count > 0
                    ? string.Join(", ", normalizedMods.Select(x => x.OptionName).Where(n => !string.IsNullOrWhiteSpace(n)))
                    : null);

            if (isPublicQr && normalizedMods.Count > 0)
            {
                modifiersText = string.Join(", ", normalizedMods.Select(x => x.OptionName).Where(n => !string.IsNullOrWhiteSpace(n)));
            }

            return new FnbOrderLineInput
            {
                ProductRef = serverCatalog != null && serverCatalog.ProductId != Guid.Empty ? serverCatalog.ProductId : input.ProductRef,
                VariantRef = input.VariantRef,
                SkuCode = isPublicQr && serverCatalog != null && !string.IsNullOrWhiteSpace(serverCatalog.SkuCode)
                    ? serverCatalog.SkuCode
                    : (string.IsNullOrWhiteSpace(input.SkuCode) ? (serverCatalog?.SkuCode ?? "MENU") : input.SkuCode.Trim()),
                ProductName = isPublicQr && serverCatalog != null && !string.IsNullOrWhiteSpace(serverCatalog.ProductName)
                    ? serverCatalog.ProductName
                    : (string.IsNullOrWhiteSpace(input.ProductName) ? (serverCatalog?.ProductName ?? "Món F&B") : input.ProductName.Trim()),
                UnitCode = !string.IsNullOrWhiteSpace(serverCatalog?.UnitCode)
                    ? serverCatalog.UnitCode
                    : (string.IsNullOrWhiteSpace(input.UnitCode) ? "CUP" : input.UnitCode.Trim().ToUpperInvariant()),
                Qty = input.Qty,
                UnitPrice = finalPrice,
                ModifiersJson = modifiersJson,
                ModifiersText = modifiersText,
                Modifiers = normalizedMods,
                LineNotes = string.IsNullOrWhiteSpace(input.LineNotes) ? null : input.LineNotes.Trim(),
                PrepStationCode = isPublicQr && serverCatalog != null && !string.IsNullOrWhiteSpace(serverCatalog.PrepStationCode)
                    ? serverCatalog.PrepStationCode.Trim().ToUpperInvariant()
                    : (string.IsNullOrWhiteSpace(input.PrepStationCode)
                        ? (serverCatalog?.PrepStationCode ?? "BAR")
                        : input.PrepStationCode.Trim().ToUpperInvariant())
            };
        }

        /// <summary>
        /// Phân tích ModifiersJson lưu trên dòng hàng sang định dạng selectedModifiers cho POST /api/recipes/explode (DEF-V15-005).
        /// </summary>
        public static List<FnbSelectedModifierInput> ParseSelectedModifiersForBom(string? modifiersJson)
        {
            if (string.IsNullOrWhiteSpace(modifiersJson))
                return new List<FnbSelectedModifierInput>();

            try
            {
                var parsed = JsonSerializer.Deserialize<List<FnbSelectedModifierInput>>(modifiersJson, JsonOpts);
                return parsed ?? new List<FnbSelectedModifierInput>();
            }
            catch
            {
                return new List<FnbSelectedModifierInput>();
            }
        }

        private static List<FnbSelectedModifierInput> ExtractModifiersFromInput(FnbOrderLineInput input)
        {
            if (input.Modifiers is { Count: > 0 })
                return input.Modifiers;
            return ParseSelectedModifiersForBom(input.ModifiersJson);
        }

        // =========================================================================
        // FLOOR PLAN & TABLE OPERATIONS
        // =========================================================================

        public async Task<object> GetFloorStatusAsync(Guid organizationId, string? branchCode)
        {
            try
            {
                var (zones, tables, openSplitBills) = await _repo.GetFloorStatusAsync(organizationId, branchCode);
                return new { zones, tables, openSplitBills };
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> UpsertZoneAsync(Guid organizationId, UpsertDiningZoneRequest req)
        {
            try
            {
                return await _repo.UpsertZoneAsync(organizationId, req);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> UpsertTableAsync(Guid organizationId, UpsertDiningTableRequest req)
        {
            try
            {
                return await _repo.UpsertTableAsync(organizationId, req);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> OpenTabAsync(Guid organizationId, Guid tableId, OpenTabRequest req, string actor)
        {
            var effectiveWh = await ResolveEffectiveWarehouseCodeAsync(organizationId, req.WarehouseRef);
            try
            {
                return await _repo.OpenTabAsync(organizationId, tableId, effectiveWh, req.GuestCount, req.Channel, actor);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> AddRoundAsync(Guid organizationId, Guid orderId, AddRoundRequest req, string actor, bool isPublicQr = false, bool useSystemConn = false)
        {
            if (req.Lines == null || req.Lines.Count == 0)
                throw new BusinessException("Đợt gọi món phải có ít nhất 1 món.");

            var branchCode = string.IsNullOrWhiteSpace(req.BranchCode) ? "HQ" : req.BranchCode.Trim();
            var sanitizedLines = await ResolveAndSanitizeLinesAsync(organizationId, branchCode, req.Lines, isPublicQr);
            var tvp = BuildFnbOrderLineTvp(sanitizedLines);

            try
            {
                return await _repo.AddRoundAsync(organizationId, orderId, branchCode, actor, req.IdempotencyKey, tvp, useSystemConn);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> VoidLineAsync(Guid organizationId, Guid orderId, Guid lineId, VoidFnbLineRequest req, string actor)
        {
            if (string.IsNullOrWhiteSpace(req.VoidReason))
                throw new BusinessException("Bắt buộc nhập lý do khi hủy món.");

            try
            {
                return await _repo.VoidLineAsync(organizationId, orderId, lineId, req.VoidReason.Trim(), actor);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> TransferTableAsync(Guid organizationId, TablePairRequest req)
        {
            if (req.SourceTableId == Guid.Empty || req.TargetTableId == Guid.Empty)
                throw new BusinessException("Thiếu mã bàn nguồn hoặc bàn đích.");

            try
            {
                return await _repo.TransferTableAsync(organizationId, req.SourceTableId, req.TargetTableId);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> MergeTablesAsync(Guid organizationId, TablePairRequest req)
        {
            if (req.SourceTableId == Guid.Empty || req.TargetTableId == Guid.Empty)
                throw new BusinessException("Thiếu mã bàn nguồn hoặc bàn đích.");

            try
            {
                return await _repo.MergeTablesAsync(organizationId, req.SourceTableId, req.TargetTableId);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> SplitBillAsync(Guid organizationId, Guid orderId, SplitBillRequest req, string actor)
        {
            if (req.OrderLineIds == null || req.OrderLineIds.Count == 0)
                throw new BusinessException("Vui lòng chọn ít nhất 1 món để tách bill.");

            var tvp = new DataTable();
            tvp.Columns.Add("OrderLineId", typeof(Guid));
            foreach (var id in req.OrderLineIds.Distinct())
                tvp.Rows.Add(id);

            try
            {
                return await _repo.SplitBillAsync(organizationId, orderId, actor, tvp);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> PreCheckBillAsync(Guid organizationId, Guid orderId)
        {
            try
            {
                return await _repo.PreCheckBillAsync(organizationId, orderId);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<object> CheckoutAndCloseAsync(Guid organizationId, Guid orderId, FnbCheckoutRequest req, string actor)
        {
            dynamic? summary;
            List<dynamic> linesForBackflush;

            try
            {
                (summary, linesForBackflush) = await _repo.CheckoutAndCloseAsync(organizationId, orderId, req, actor);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }

            var summaryDict = summary as IDictionary<string, object>;
            var isReplay = summaryDict != null
                && summaryDict.TryGetValue("IdempotentReplay", out var repVal)
                && repVal != null && Convert.ToBoolean(repVal);
            var orderNo = summaryDict != null && summaryDict.TryGetValue("OrderNo", out var onVal) && onVal != null
                ? onVal.ToString() ?? orderId.ToString("N")[..12].ToUpperInvariant()
                : orderId.ToString("N")[..12].ToUpperInvariant();
            var orderWarehouse = summaryDict != null && summaryDict.TryGetValue("WarehouseRef", out var whVal) && whVal != null
                ? whVal.ToString()
                : null;
            var channel = summaryDict != null && summaryDict.TryGetValue("Channel", out var chVal) && chVal != null
                ? chVal.ToString() ?? "DINE_IN"
                : "DINE_IN";
            var grandTotal = summaryDict != null && summaryDict.TryGetValue("GrandTotal", out var gtVal) && gtVal != null
                ? Convert.ToDecimal(gtVal)
                : 0m;
            var changeAmount = summaryDict != null && summaryDict.TryGetValue("ChangeAmount", out var caVal) && caVal != null
                ? Convert.ToDecimal(caVal)
                : 0m;

            if (isReplay)
            {
                return new
                {
                    orderId,
                    orderNo,
                    status = "COMPLETED",
                    grandTotal,
                    changeAmount,
                    idempotentReplay = true,
                    backflushStatus = "ALREADY_PROCESSED"
                };
            }

            var effectiveWarehouse = await ResolveEffectiveWarehouseCodeAsync(
                organizationId,
                !string.IsNullOrWhiteSpace(req.WarehouseCode) ? req.WarehouseCode : orderWarehouse);

            string backflushStatus = "SKIPPED_NO_LINES";
            if (linesForBackflush.Count > 0)
            {
                var bomItems = linesForBackflush.Select(l =>
                {
                    var d = (IDictionary<string, object>)l;
                    return new DeferredBomLineItem
                    {
                        VariantRef = (Guid)d["VariantRef"],
                        Qty = Convert.ToDecimal(d["Qty"]),
                        ModifiersJson = d.TryGetValue("ModifiersJson", out var mj) && mj != null && mj != DBNull.Value
                            ? mj.ToString()
                            : null
                    };
                }).ToList();

                backflushStatus = await ExecuteOrQueueBomBackflushAsync(
                    organizationId,
                    orderId,
                    orderNo,
                    effectiveWarehouse,
                    channel,
                    bomItems,
                    allowOutboxEnqueue: true,
                    useSystemConn: false);
            }

            return new
            {
                orderId,
                orderNo,
                warehouseCode = effectiveWarehouse,
                status = "COMPLETED",
                grandTotal,
                changeAmount,
                idempotentReplay = false,
                backflushStatus
            };
        }

        // =========================================================================
        // KDS OPERATIONS (ENFORCING FnbDiningStateMachine — DEF-V15-006)
        // =========================================================================

        public async Task<object> GetActiveKdsTicketsAsync(Guid organizationId, string? station)
        {
            try
            {
                var (tickets, items) = await _repo.GetActiveKdsTicketsAsync(organizationId, station);
                return new { tickets, items };
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> UpdateKdsTicketStatusAsync(Guid organizationId, Guid ticketId, UpdateKdsStatusRequest req)
        {
            var nextStatus = (req.NewStatus ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(nextStatus))
                throw new BusinessException("Thiếu trạng thái phiếu bếp KDS mới.");

            try
            {
                var existing = await _repo.GetKdsTicketByIdAsync(organizationId, ticketId) as IDictionary<string, object>;
                if (existing == null)
                    throw new NotFoundException("Không tìm thấy phiếu bếp (KDS Ticket).");

                var currentStatus = existing.TryGetValue("TicketStatus", out var stVal) && stVal != null
                    ? stVal.ToString() ?? string.Empty
                    : string.Empty;

                if (!FnbDiningStateMachine.CanTransitionKdsStatus(currentStatus, nextStatus))
                {
                    throw new ConflictException($"Không thể chuyển trạng thái phiếu KDS từ '{currentStatus}' sang '{nextStatus}'.");
                }

                return await _repo.UpdateKdsTicketStatusAsync(organizationId, ticketId, nextStatus);
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        // =========================================================================
        // PUBLIC QR MENU OPERATIONS (ANTI-TAMPERING + SESSION GATE)
        // =========================================================================

        public async Task<dynamic?> ResolveQrTableAsync(string qrToken)
        {
            if (string.IsNullOrWhiteSpace(qrToken) || qrToken.Length > 64)
                throw new NotFoundException("Mã QR bàn không hợp lệ.");

            return await _repo.ResolveQrTableAsync(qrToken.Trim());
        }

        public async Task<dynamic?> SubmitQrTableOrderAsync(string qrToken, AddRoundRequest req)
        {
            if (req.Lines == null || req.Lines.Count == 0)
                throw new BusinessException("Vui lòng chọn ít nhất 1 món để gọi.");

            var table = await ResolveQrTableAsync(qrToken) as IDictionary<string, object>;
            if (table == null)
                throw new NotFoundException("Mã QR bàn không tồn tại hoặc bàn đã ngừng phục vụ.");

            var orgId = (Guid)table["OrganizationId"];
            var tableId = (Guid)table["TableId"];
            var branchCode = table["BranchCode"]?.ToString() ?? "HQ";
            var tableStatus = table["TableStatus"]?.ToString();
            Guid? activeOrderId = table.TryGetValue("ActiveOrderId", out var ao) && ao is Guid g && g != Guid.Empty ? g : null;

            var allowAutoOpen = _config.GetValue("Fnb:AllowQrAutoOpenTable", false);
            ValidateQrTableSessionGate(tableStatus, activeOrderId, allowAutoOpen);

            Guid orderId;
            if (activeOrderId.HasValue)
            {
                orderId = activeOrderId.Value;
            }
            else
            {
                var wh = await ResolveEffectiveWarehouseCodeAsync(orgId, null);
                var tab = await _repo.OpenTabAsync(orgId, tableId, wh, guestCount: 2, channel: "QR_TABLE", actor: "qr_guest", useSystemConnection: true)
                    as IDictionary<string, object>;
                if (tab == null || !tab.TryGetValue("OrderId", out var oidObj) || oidObj is not Guid oid)
                    throw new BusinessException("Không thể khởi tạo phiên gọi món tại bàn.");
                orderId = oid;
            }

            req.BranchCode = branchCode;
            return await AddRoundAsync(orgId, orderId, req, actor: "qr_guest", isPublicQr: true, useSystemConn: true);
        }

        // =========================================================================
        // BOM BACKFLUSH EXECUTION & OUTBOX RETRY (DEF-V15-008)
        // =========================================================================

        public async Task<(bool Succeeded, string StatusMessage)> RetryDeferredBomBackflushAsync(string payloadJson, CancellationToken ct = default)
        {
            var payload = JsonSerializer.Deserialize<DeferredBomBackflushPayload>(payloadJson, JsonOpts);
            if (payload == null || payload.OrganizationId == Guid.Empty || payload.OrderId == Guid.Empty)
                return (true, "INVALID_PAYLOAD_DROPPED");

            var wh = await ResolveEffectiveWarehouseCodeAsync(payload.OrganizationId, payload.WarehouseCode, ct);
            var status = await ExecuteOrQueueBomBackflushAsync(
                payload.OrganizationId,
                payload.OrderId,
                payload.OrderNo,
                wh,
                payload.Channel,
                payload.Lines,
                allowOutboxEnqueue: false,
                useSystemConn: true,
                ct: ct);

            var ok = status.StartsWith("BACKFLUSH_OK", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(status, "NO_RECIPE_MATCHED", StringComparison.OrdinalIgnoreCase);
            return (ok, status);
        }

        private async Task<string> ExecuteOrQueueBomBackflushAsync(
            Guid orgId,
            Guid orderId,
            string orderNo,
            string warehouseCode,
            string channel,
            IReadOnlyList<DeferredBomLineItem> lines,
            bool allowOutboxEnqueue,
            bool useSystemConn,
            CancellationToken ct = default)
        {
            try
            {
                var prodClient = _httpFactory.CreateClient("ProductInternalApi");
                var explodePayload = lines.Select(l => new
                {
                    productVariantId = l.VariantRef,
                    qty = l.Qty,
                    channel = string.IsNullOrWhiteSpace(channel) ? "DINE_IN" : channel,
                    selectedModifiers = ParseSelectedModifiersForBom(l.ModifiersJson)
                }).ToList();

                using var expReq = new HttpRequestMessage(HttpMethod.Post, "/api/recipes/explode");
                expReq.Headers.TryAddWithoutValidation("X-Organization-Id", orgId.ToString());
                expReq.Content = JsonContent.Create(explodePayload);
                using var expRes = await prodClient.SendAsync(expReq, ct);

                if (!expRes.IsSuccessStatusCode)
                {
                    var err = $"EXPLODE_HTTP_{(int)expRes.StatusCode}";
                    _logger?.LogWarning("BOM Explode thất bại cho OrderId={OrderId} ({Status}).", orderId, err);
                    if (allowOutboxEnqueue)
                    {
                        await EnqueueDeferredBomBackflushAsync(orgId, orderId, orderNo, warehouseCode, channel, lines);
                        return $"BACKFLUSH_QUEUED_OUTBOX({err})";
                    }
                    return err;
                }

                using var doc = await JsonDocument.ParseAsync(await expRes.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                if (!doc.RootElement.TryGetProperty("data", out var dataArr) || dataArr.ValueKind != JsonValueKind.Array || dataArr.GetArrayLength() == 0)
                {
                    await _repo.MarkLinesBackflushedAsync(orgId, orderId, useSystemConn);
                    return "NO_RECIPE_MATCHED";
                }

                var bfLines = new List<object>();
                foreach (var el in dataArr.EnumerateArray())
                {
                    bfLines.Add(new
                    {
                        ingredientVariantRef = el.GetProperty("ingredientVariantId").GetGuid(),
                        ingredientSku = el.TryGetProperty("ingredientSku", out var s) ? s.GetString() : "",
                        ingredientName = el.TryGetProperty("ingredientName", out var n) ? n.GetString() : "",
                        baseUnitCode = el.TryGetProperty("baseUnitCode", out var u) ? u.GetString() ?? "GRAM" : "GRAM",
                        totalBaseQty = el.GetProperty("totalBaseQty").GetDecimal(),
                        allowNegative = true
                    });
                }

                var invClient = _httpFactory.CreateClient("InventoryInternalApi");
                using var bfReq = new HttpRequestMessage(HttpMethod.Post, "/api/fnb-inventory/backflush");
                bfReq.Headers.TryAddWithoutValidation("X-Organization-Id", orgId.ToString());
                bfReq.Headers.TryAddWithoutValidation(InternalServiceKeyGuard.HeaderName, InternalServiceKeyGuard.ResolveExpectedKey(_config));
                bfReq.Content = JsonContent.Create(new
                {
                    warehouseCode,
                    refOrderNo = string.IsNullOrWhiteSpace(orderNo) ? orderId.ToString("N")[..12].ToUpperInvariant() : orderNo,
                    idempotencyKey = orderId,
                    lines = bfLines
                });

                using var bfRes = await invClient.SendAsync(bfReq, ct);
                if (bfRes.IsSuccessStatusCode)
                {
                    await _repo.MarkLinesBackflushedAsync(orgId, orderId, useSystemConn);
                    return $"BACKFLUSH_OK({bfLines.Count})";
                }

                var bfErr = $"BACKFLUSH_HTTP_{(int)bfRes.StatusCode}";
                _logger?.LogWarning("Inventory Backflush thất bại cho OrderId={OrderId} kho={Warehouse} ({Status}).", orderId, warehouseCode, bfErr);
                if (allowOutboxEnqueue)
                {
                    await EnqueueDeferredBomBackflushAsync(orgId, orderId, orderNo, warehouseCode, channel, lines);
                    return $"BACKFLUSH_QUEUED_OUTBOX({bfErr})";
                }
                return bfErr;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Backflush BOM tự động cho OrderId={OrderId} gặp lỗi, đẩy sang Outbox retry.", orderId);
                if (allowOutboxEnqueue)
                {
                    await EnqueueDeferredBomBackflushAsync(orgId, orderId, orderNo, warehouseCode, channel, lines);
                    return "BACKFLUSH_QUEUED_OUTBOX";
                }
                return "BACKFLUSH_FAILED";
            }
        }

        private async Task EnqueueDeferredBomBackflushAsync(
            Guid orgId,
            Guid orderId,
            string orderNo,
            string warehouseCode,
            string channel,
            IReadOnlyList<DeferredBomLineItem> lines)
        {
            try
            {
                var msgId = Guid.NewGuid();
                var payload = JsonSerializer.Serialize(new DeferredBomBackflushPayload
                {
                    MessageId = msgId,
                    OrganizationId = orgId,
                    OrderId = orderId,
                    OrderNo = orderNo,
                    WarehouseCode = warehouseCode,
                    Channel = channel,
                    Lines = lines.ToList()
                }, JsonOpts);

                await _orderRepo.EnqueueOutboxEventAsync(msgId, "SalesOrder", orderId, "FnbBomBackflushRequested", payload);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Không thể ghi Outbox FnbBomBackflushRequested cho OrderId={OrderId}.", orderId);
            }
        }

        // =========================================================================
        // SERVER-SIDE CATALOG PRICE, MODIFIER & WAREHOUSE RESOLUTION HELPERS
        // =========================================================================

        private async Task<List<FnbOrderLineInput>> ResolveAndSanitizeLinesAsync(
            Guid orgId,
            string branchCode,
            IReadOnlyList<FnbOrderLineInput> inputLines,
            bool isPublicQr)
        {
            var serverModifiers = await LoadOrganizationModifiersAsync(orgId);
            var catalogCache = new Dictionary<Guid, ServerCatalogPriceSnapshot?>();
            var result = new List<FnbOrderLineInput>(inputLines.Count);

            foreach (var line in inputLines)
            {
                if (!catalogCache.TryGetValue(line.VariantRef, out var snapshot))
                {
                    snapshot = await ResolveCatalogPriceSnapshotAsync(orgId, branchCode, line.ProductRef, line.VariantRef);
                    catalogCache[line.VariantRef] = snapshot;
                }

                result.Add(ApplyAuthoritativeCatalogPricing(line, snapshot, serverModifiers, isPublicQr));
            }

            return result;
        }

        private async Task<ServerCatalogPriceSnapshot?> ResolveCatalogPriceSnapshotAsync(
            Guid orgId,
            string branchCode,
            Guid productId,
            Guid variantId)
        {
            if (variantId == Guid.Empty) return null;

            var cacheKey = $"fnb:catprice:{orgId:N}:{branchCode}:{variantId:N}";
            if (_cache != null)
            {
                var cached = await _cache.GetAsync<ServerCatalogPriceSnapshot>(cacheKey);
                if (cached != null) return cached;
            }

            try
            {
                var prodClient = _httpFactory.CreateClient("ProductInternalApi");
                var snap = new ServerCatalogPriceSnapshot
                {
                    ProductId = productId,
                    VariantId = variantId
                };

                // 1. Resolve effective selling price via Pricing API
                using (var priceReq = new HttpRequestMessage(HttpMethod.Post, "/api/pricing/resolve-price"))
                {
                    priceReq.Headers.TryAddWithoutValidation("X-Organization-Id", orgId.ToString());
                    if (!string.IsNullOrWhiteSpace(branchCode))
                        priceReq.Headers.TryAddWithoutValidation("X-Branch-Code", branchCode);
                    priceReq.Content = JsonContent.Create(new { variantId, branchCode, channel = "POS" });
                    using var priceRes = await prodClient.SendAsync(priceReq);
                    if (priceRes.IsSuccessStatusCode)
                    {
                        using var doc = await JsonDocument.ParseAsync(await priceRes.Content.ReadAsStreamAsync());
                        if (doc.RootElement.TryGetProperty("data", out var d) && d.ValueKind == JsonValueKind.Object)
                        {
                            if (TryReadDecimal(d, "effectivePrice", "EffectivePrice", out var ep) && ep > 0m)
                                snap.EffectivePrice = ep;
                        }
                    }
                }

                // 2. Fetch Product detail to verify tenant ownership, SkuCode, ProductName, PrepStationCode & fallback variant price
                if (productId != Guid.Empty)
                {
                    using var detailReq = new HttpRequestMessage(HttpMethod.Get, $"/api/products/{productId}?organizationId={orgId}");
                    detailReq.Headers.TryAddWithoutValidation("X-Organization-Id", orgId.ToString());
                    using var detailRes = await prodClient.SendAsync(detailReq);
                    if (detailRes.IsSuccessStatusCode)
                    {
                        using var doc = await JsonDocument.ParseAsync(await detailRes.Content.ReadAsStreamAsync());
                        if (doc.RootElement.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Object)
                        {
                            if (dataEl.TryGetProperty("product", out var prodEl) && prodEl.ValueKind == JsonValueKind.Object)
                            {
                                snap.ProductName = TryReadString(prodEl, "productName", "ProductName") ?? snap.ProductName;
                                snap.SkuCode = TryReadString(prodEl, "sku", "SKU") ?? TryReadString(prodEl, "productCode", "ProductCode") ?? snap.SkuCode;
                                snap.PrepStationCode = TryReadString(prodEl, "prepStationCode", "PrepStationCode") ?? snap.PrepStationCode;
                                snap.UnitCode = TryReadString(prodEl, "baseUnitCode", "BaseUnitCode") ?? snap.UnitCode;
                            }

                            if (dataEl.TryGetProperty("variants", out var varArr) && varArr.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var v in varArr.EnumerateArray())
                                {
                                    var vidStr = TryReadString(v, "productVariantId", "ProductVariantId") ?? TryReadString(v, "variantId", "VariantId");
                                    if (Guid.TryParse(vidStr, out var vid) && vid == variantId)
                                    {
                                        snap.SkuCode = TryReadString(v, "sku", "SKU") ?? snap.SkuCode;
                                        if (snap.EffectivePrice <= 0m && TryReadDecimal(v, "currentPrice", "CurrentPrice", out var cp) && cp > 0m)
                                            snap.EffectivePrice = cp;
                                        if (snap.EffectivePrice <= 0m && TryReadDecimal(v, "sellingPrice", "SellingPrice", out var sp) && sp > 0m)
                                            snap.EffectivePrice = sp;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                    else if ((int)detailRes.StatusCode == 404)
                    {
                        return null; // Product does not exist or belongs to another tenant
                    }
                }

                if (snap.EffectivePrice > 0m && _cache != null)
                    await _cache.SetAsync(cacheKey, snap, TimeSpan.FromSeconds(30));

                return snap.EffectivePrice > 0m ? snap : null;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Không thể tra cứu giá Catalog server-side cho Org={OrgId}, Variant={VariantId}.", orgId, variantId);
                return null;
            }
        }

        private async Task<Dictionary<string, FnbSelectedModifierInput>> LoadOrganizationModifiersAsync(Guid orgId)
        {
            var cacheKey = $"fnb:modifiers:{orgId:N}";
            if (_cache != null)
            {
                var cached = await _cache.GetAsync<Dictionary<string, FnbSelectedModifierInput>>(cacheKey);
                if (cached != null) return cached;
            }

            var map = new Dictionary<string, FnbSelectedModifierInput>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var prodClient = _httpFactory.CreateClient("ProductInternalApi");
                using var req = new HttpRequestMessage(HttpMethod.Get, "/api/modifiers/groups");
                req.Headers.TryAddWithoutValidation("X-Organization-Id", orgId.ToString());
                using var res = await prodClient.SendAsync(req);
                if (!res.IsSuccessStatusCode) return map;

                using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync());
                if (doc.RootElement.TryGetProperty("data", out var data)
                    && data.TryGetProperty("options", out var options)
                    && options.ValueKind == JsonValueKind.Array)
                {
                    foreach (var opt in options.EnumerateArray())
                    {
                        var code = TryReadString(opt, "optionCode", "OptionCode");
                        if (string.IsNullOrWhiteSpace(code)) continue;
                        TryReadDecimal(opt, "extraPrice", "ExtraPrice", out var extraPrice);
                        TryReadDecimal(opt, "ingredientQty", "IngredientQty", out var ingQty);

                        map[code.Trim()] = new FnbSelectedModifierInput
                        {
                            OptionCode = code.Trim(),
                            OptionName = TryReadString(opt, "optionName", "OptionName") ?? code.Trim(),
                            ExtraPrice = Math.Max(0m, extraPrice),
                            IngredientAction = TryReadString(opt, "ingredientAction", "IngredientAction") ?? "NONE",
                            TargetIngredientVariantId = TryReadGuid(opt, "targetIngredientVariantId", "TargetIngredientVariantId"),
                            IngredientVariantId = TryReadGuid(opt, "ingredientVariantId", "IngredientVariantId"),
                            IngredientQty = ingQty,
                            IngredientUnitCode = TryReadString(opt, "ingredientUnitCode", "IngredientUnitCode") ?? "GRAM"
                        };
                    }
                }

                if (map.Count > 0 && _cache != null)
                    await _cache.SetAsync(cacheKey, map, TimeSpan.FromSeconds(30));
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Không thể tải danh mục Modifiers từ ProductService cho Org={OrgId}.", orgId);
            }
            return map;
        }

        public async Task<string> ResolveEffectiveWarehouseCodeAsync(Guid orgId, string? requestedWarehouseCode, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(requestedWarehouseCode))
                return requestedWarehouseCode.Trim().ToUpperInvariant();

            var cacheKey = $"fnb:defaultwh:{orgId:N}";
            if (_cache != null)
            {
                var cached = await _cache.GetAsync<string>(cacheKey);
                if (!string.IsNullOrWhiteSpace(cached)) return cached;
            }

            try
            {
                var invClient = _httpFactory.CreateClient("InventoryInternalApi");
                using var req = new HttpRequestMessage(HttpMethod.Get, "/api/InventoryBalance/warehouses");
                req.Headers.TryAddWithoutValidation("X-Organization-Id", orgId.ToString());
                using var res = await invClient.SendAsync(req, ct);
                if (res.IsSuccessStatusCode)
                {
                    using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                    if (doc.RootElement.TryGetProperty("data", out var arr) && arr.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var w in arr.EnumerateArray())
                        {
                            var code = TryReadString(w, "warehouseCode", "WarehouseCode");
                            if (!string.IsNullOrWhiteSpace(code))
                            {
                                var norm = code.Trim().ToUpperInvariant();
                                if (_cache != null)
                                    await _cache.SetAsync(cacheKey, norm, TimeSpan.FromSeconds(60));
                                return norm;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Không thể tải danh sách kho mặc định cho Org={OrgId}.", orgId);
            }

            return "WH-FNB";
        }

        private static DataTable BuildFnbOrderLineTvp(IReadOnlyList<FnbOrderLineInput> lines)
        {
            var tvp = new DataTable();
            tvp.Columns.Add("ProductRef", typeof(Guid));
            tvp.Columns.Add("VariantRef", typeof(Guid));
            tvp.Columns.Add("SkuCode", typeof(string));
            tvp.Columns.Add("ProductName", typeof(string));
            tvp.Columns.Add("UnitCode", typeof(string));
            tvp.Columns.Add("Qty", typeof(decimal));
            tvp.Columns.Add("UnitPrice", typeof(decimal));
            tvp.Columns.Add("ModifiersJson", typeof(string));
            tvp.Columns.Add("ModifiersText", typeof(string));
            tvp.Columns.Add("LineNotes", typeof(string));
            tvp.Columns.Add("PrepStationCode", typeof(string));

            foreach (var l in lines)
            {
                tvp.Rows.Add(
                    l.ProductRef,
                    l.VariantRef,
                    l.SkuCode,
                    l.ProductName,
                    string.IsNullOrWhiteSpace(l.UnitCode) ? "CUP" : l.UnitCode,
                    l.Qty,
                    l.UnitPrice,
                    (object?)l.ModifiersJson ?? DBNull.Value,
                    (object?)l.ModifiersText ?? DBNull.Value,
                    (object?)l.LineNotes ?? DBNull.Value,
                    string.IsNullOrWhiteSpace(l.PrepStationCode) ? "BAR" : l.PrepStationCode.Trim().ToUpperInvariant());
            }

            return tvp;
        }

        private static string? TryReadString(JsonElement el, string camel, string pascal)
        {
            if (el.TryGetProperty(camel, out var v1) && v1.ValueKind == JsonValueKind.String) return v1.GetString();
            if (el.TryGetProperty(pascal, out var v2) && v2.ValueKind == JsonValueKind.String) return v2.GetString();
            return null;
        }

        private static bool TryReadDecimal(JsonElement el, string camel, string pascal, out decimal value)
        {
            value = 0m;
            if (el.TryGetProperty(camel, out var v1) && v1.ValueKind == JsonValueKind.Number && v1.TryGetDecimal(out value)) return true;
            if (el.TryGetProperty(pascal, out var v2) && v2.ValueKind == JsonValueKind.Number && v2.TryGetDecimal(out value)) return true;
            return false;
        }

        private static Guid? TryReadGuid(JsonElement el, string camel, string pascal)
        {
            var s = TryReadString(el, camel, pascal);
            return Guid.TryParse(s, out var g) && g != Guid.Empty ? g : null;
        }
    }
}
