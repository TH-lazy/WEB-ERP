using System.Data;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using OrderService.Data;

namespace OrderService.Controllers
{
    public class UpsertDiningZoneRequest
    {
        public Guid? ZoneId { get; set; }
        public string BranchCode { get; set; } = "HQ";
        public string ZoneCode { get; set; } = string.Empty;
        public string ZoneName { get; set; } = string.Empty;
        public int DisplayOrder { get; set; } = 10;
    }

    public class UpsertDiningTableRequest
    {
        public Guid? TableId { get; set; }
        public string BranchCode { get; set; } = "HQ";
        public Guid ZoneId { get; set; }
        public string TableCode { get; set; } = string.Empty;
        public string TableName { get; set; } = string.Empty;
        public int SeatCapacity { get; set; } = 4;
        public string Shape { get; set; } = "SQUARE";
    }

    public class OpenTabRequest
    {
        public string WarehouseRef { get; set; } = "HCM-MAIN";
        public int GuestCount { get; set; } = 2;
        public string Channel { get; set; } = "DINE_IN";
    }

    public class FnbOrderLineInput
    {
        public Guid ProductRef { get; set; }
        public Guid VariantRef { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "CUP";
        public decimal Qty { get; set; } = 1m;
        public decimal UnitPrice { get; set; }
        public string? ModifiersJson { get; set; }
        public string? ModifiersText { get; set; }
        public string? LineNotes { get; set; }
        public string PrepStationCode { get; set; } = "BAR";
    }

    public class AddRoundRequest
    {
        public string BranchCode { get; set; } = "HQ";
        public List<FnbOrderLineInput> Lines { get; set; } = new();
    }

    public class VoidFnbLineRequest
    {
        public string VoidReason { get; set; } = string.Empty;
    }

    public class TablePairRequest
    {
        public Guid SourceTableId { get; set; }
        public Guid TargetTableId { get; set; }
    }

    public class SplitBillRequest
    {
        public List<Guid> OrderLineIds { get; set; } = new();
    }

    public class FnbCheckoutRequest
    {
        public string WarehouseCode { get; set; } = "HCM-MAIN";
        public string PaymentMethod { get; set; } = "CASH";
        public decimal PaidAmount { get; set; }
        public decimal DiscountAmount { get; set; }
    }

    public class UpdateKdsStatusRequest
    {
        public string NewStatus { get; set; } = "IN_PROGRESS"; // IN_PROGRESS | READY | BUMPED | VOIDED
    }

    [ApiController]
    public class FnbDiningController : ControllerBase
    {
        private readonly OrderDbContext _db;
        private readonly TenantContext _tenant;
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _config;
        private readonly ILogger<FnbDiningController>? _logger;

        public FnbDiningController(
            OrderDbContext db,
            TenantContext tenant,
            IHttpClientFactory httpFactory,
            IConfiguration config,
            ILogger<FnbDiningController>? logger = null)
        {
            _db = db;
            _tenant = tenant;
            _httpFactory = httpFactory;
            _config = config;
            _logger = logger;
        }

        // === FLOOR PLAN & TABLE MANAGEMENT ===
        [HttpGet("api/fnb/floor-status")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetFloorStatus([FromQuery] string? branchCode = null)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_DiningTable_GetFloorStatus",
                new { OrganizationId = _tenant.OrganizationId.Value, BranchCode = branchCode },
                commandType: CommandType.StoredProcedure);
            var zones = (await multi.ReadAsync<dynamic>()).ToList();
            var tables = (await multi.ReadAsync<dynamic>()).ToList();
            return Ok(ApiResponse<object>.Ok(new { zones, tables }));
        }

        [HttpPost("api/fnb/zones")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> UpsertZone([FromBody] UpsertDiningZoneRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            var saved = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_DiningZone_Upsert",
                new { req.ZoneId, OrganizationId = _tenant.OrganizationId.Value, req.BranchCode, req.ZoneCode, req.ZoneName, req.DisplayOrder },
                commandType: CommandType.StoredProcedure);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu khu vực bàn."));
        }

        [HttpPost("api/fnb/tables")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> UpsertTable([FromBody] UpsertDiningTableRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            var saved = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_DiningTable_Upsert",
                new { req.TableId, OrganizationId = _tenant.OrganizationId.Value, req.BranchCode, req.ZoneId, req.TableCode, req.TableName, req.SeatCapacity, req.Shape },
                commandType: CommandType.StoredProcedure);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu bàn phục vụ và sinh mã QR bàn."));
        }

        // === OPEN TAB, ROUNDS, VOID, TRANSFER, MERGE, SPLIT BILL, PRE-CHECK, CHECKOUT ===
        [HttpPost("api/fnb/tables/{tableId:guid}/open-tab")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> OpenTab(Guid tableId, [FromBody] OpenTabRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            try
            {
                using var conn = _db.CreateConnection();
                var tab = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "ord.usp_DiningTable_OpenTab",
                    new
                    {
                        OrganizationId = _tenant.OrganizationId.Value,
                        TableId = tableId,
                        req.WarehouseRef,
                        req.GuestCount,
                        req.Channel,
                        Actor = User.Identity?.Name ?? "waiter"
                    },
                    commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(tab ?? new { }, "Đã mở bàn thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("api/fnb/orders/{orderId:guid}/rounds")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> AddRound(Guid orderId, [FromBody] AddRoundRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            var res = await AddRoundInternalAsync(_tenant.OrganizationId.Value, orderId, req, User.Identity?.Name ?? "waiter", useSystemConn: false);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã thêm đợt món và đẩy phiếu báo xuống Bếp/Bar (KDS)."));
        }

        [HttpPost("api/fnb/orders/{orderId:guid}/lines/{lineId:guid}/void")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> VoidLine(Guid orderId, Guid lineId, [FromBody] VoidFnbLineRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            try
            {
                using var conn = _db.CreateConnection();
                var res = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "ord.usp_OpenTab_VoidLine",
                    new { OrganizationId = _tenant.OrganizationId.Value, OrderId = orderId, OrderLineId = lineId, req.VoidReason, Actor = User.Identity?.Name ?? "manager" },
                    commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã hủy món theo lý do duyệt."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("api/fnb/tables/transfer")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> TransferTable([FromBody] TablePairRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            try
            {
                using var conn = _db.CreateConnection();
                var res = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "ord.usp_DiningTable_Transfer",
                    new { OrganizationId = _tenant.OrganizationId.Value, FromTableId = req.SourceTableId, ToTableId = req.TargetTableId },
                    commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã chuyển bàn thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("api/fnb/tables/merge")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> MergeTables([FromBody] TablePairRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            try
            {
                using var conn = _db.CreateConnection();
                var res = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "ord.usp_DiningTable_Merge",
                    new { OrganizationId = _tenant.OrganizationId.Value, req.SourceTableId, req.TargetTableId },
                    commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã gộp bàn thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("api/fnb/orders/{orderId:guid}/split-bill")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> SplitBill(Guid orderId, [FromBody] SplitBillRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            var tvp = new DataTable();
            tvp.Columns.Add("OrderLineId", typeof(Guid));
            foreach (var id in req.OrderLineIds) tvp.Rows.Add(id);

            try
            {
                using var conn = _db.CreateConnection();
                var p = new DynamicParameters();
                p.Add("@OrganizationId", _tenant.OrganizationId.Value);
                p.Add("@SourceOrderId", orderId);
                p.Add("@Actor", User.Identity?.Name ?? "cashier");
                p.Add("@SplitLines", tvp.AsTableValuedParameter("ord.tt_SplitLineId"));
                var res = await conn.QueryFirstOrDefaultAsync<dynamic>("ord.usp_OpenTab_SplitBill", p, commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã tách bill phụ thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("api/fnb/orders/{orderId:guid}/pre-check")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> PreCheckBill(Guid orderId)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            var res = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_OpenTab_PreCheck",
                new { OrganizationId = _tenant.OrganizationId.Value, OrderId = orderId },
                commandType: CommandType.StoredProcedure);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã ghi nhận in Tạm tính."));
        }

        [HttpPost("api/fnb/orders/{orderId:guid}/checkout")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> CheckoutAndClose(Guid orderId, [FromBody] FnbCheckoutRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            var orgId = _tenant.OrganizationId.Value;
            IReadOnlyList<dynamic> linesForBackflush;

            try
            {
                using var conn = _db.CreateConnection();
                linesForBackflush = (await conn.QueryAsync<dynamic>(
                    "ord.usp_OpenTab_CheckoutAndClose",
                    new
                    {
                        OrganizationId = orgId,
                        OrderId = orderId,
                        req.PaymentMethod,
                        req.PaidAmount,
                        req.DiscountAmount,
                        Actor = User.Identity?.Name ?? "cashier"
                    },
                    commandType: CommandType.StoredProcedure)).ToList();
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }

            // Best-effort Automatic BOM Backflush (Phase 3 <-> Phase 4 integration, idempotent by OrderId)
            string backflushStatus = "SKIPPED_NO_BOM";
            if (linesForBackflush.Count > 0)
            {
                backflushStatus = await TryTriggerBomBackflushAsync(orgId, orderId, req.WarehouseCode, linesForBackflush);
            }

            return Ok(ApiResponse<object>.Ok(new { orderId, status = "COMPLETED", backflushStatus }, "Đã thanh toán, giải phóng bàn và trừ kho NVL theo định mức."));
        }

        // === KDS (KITCHEN DISPLAY SYSTEM) ===
        [HttpGet("api/kds/tickets")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetActiveKdsTickets([FromQuery] string? station = null)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Kds_GetActiveTickets",
                new { OrganizationId = _tenant.OrganizationId.Value, PrepStationCode = string.IsNullOrWhiteSpace(station) ? null : station },
                commandType: CommandType.StoredProcedure);
            var tickets = (await multi.ReadAsync<dynamic>()).ToList();
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            return Ok(ApiResponse<object>.Ok(new { tickets, items }));
        }

        [HttpPatch("api/kds/tickets/{ticketId:guid}/status")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> UpdateKdsTicketStatus(Guid ticketId, [FromBody] UpdateKdsStatusRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            try
            {
                using var conn = _db.CreateConnection();
                var updated = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "ord.usp_Kds_UpdateTicketStatus",
                    new { OrganizationId = _tenant.OrganizationId.Value, TicketId = ticketId, NewStatus = req.NewStatus.Trim().ToUpperInvariant() },
                    commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(updated ?? new { }, "Đã cập nhật trạng thái phiếu bếp KDS."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        // === PUBLIC QR MENU AT TABLE (Anonymous Guest Self-Order locked by QrToken) ===
        [HttpGet("api/public/qr-menu/{qrToken}")]
        [AllowAnonymous]
        public async Task<IActionResult> ResolveQrTable(string qrToken)
        {
            using var conn = _db.CreateSystemConnection();
            var table = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_QrTable_ResolveByToken",
                new { QrToken = qrToken },
                commandType: CommandType.StoredProcedure);
            if (table == null)
                return NotFound(ApiResponse<object>.Fail("Mã QR bàn không hợp lệ hoặc bàn đã ngừng phục vụ.", ErrorCodes.NotFound));

            return Ok(ApiResponse<object>.Ok(table));
        }

        [HttpPost("api/public/qr-menu/{qrToken}/orders")]
        [AllowAnonymous]
        public async Task<IActionResult> SubmitQrTableOrder(string qrToken, [FromBody] AddRoundRequest req)
        {
            if (req.Lines == null || req.Lines.Count == 0)
                throw new BusinessException("Vui lòng chọn ít nhất 1 món để gọi.");

            using var conn = _db.CreateSystemConnection();
            var table = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_QrTable_ResolveByToken",
                new { QrToken = qrToken },
                commandType: CommandType.StoredProcedure) as IDictionary<string, object>;
            if (table == null)
                return NotFound(ApiResponse<object>.Fail("Mã QR bàn không tồn tại.", ErrorCodes.NotFound));

            var orgId = (Guid)table["OrganizationId"];
            var tableId = (Guid)table["TableId"];
            var branchCode = table["BranchCode"]?.ToString() ?? "HQ";

            // Ensure table has an active OPEN_TAB
            var tab = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_DiningTable_OpenTab",
                new { OrganizationId = orgId, TableId = tableId, WarehouseRef = "HCM-MAIN", GuestCount = 2, Channel = "QR_TABLE", Actor = "qr_guest" },
                commandType: CommandType.StoredProcedure) as IDictionary<string, object>;

            var orderId = (Guid)tab!["OrderId"];
            req.BranchCode = branchCode;
            var res = await AddRoundInternalAsync(orgId, orderId, req, "qr_guest", useSystemConn: true);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã gửi món xuống Bếp/Bar thành công! Chúc quý khách ngon miệng."));
        }

        private async Task<dynamic?> AddRoundInternalAsync(Guid orgId, Guid orderId, AddRoundRequest req, string actor, bool useSystemConn)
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

            foreach (var l in req.Lines)
            {
                tvp.Rows.Add(
                    l.ProductRef, l.VariantRef, l.SkuCode, l.ProductName,
                    string.IsNullOrWhiteSpace(l.UnitCode) ? "CUP" : l.UnitCode,
                    l.Qty <= 0 ? 1m : l.Qty, l.UnitPrice,
                    (object?)l.ModifiersJson ?? DBNull.Value,
                    (object?)l.ModifiersText ?? DBNull.Value,
                    (object?)l.LineNotes ?? DBNull.Value,
                    string.IsNullOrWhiteSpace(l.PrepStationCode) ? "BAR" : l.PrepStationCode.Trim().ToUpperInvariant());
            }

            try
            {
                using var conn = useSystemConn ? _db.CreateSystemConnection() : _db.CreateConnection();
                var p = new DynamicParameters();
                p.Add("@OrganizationId", orgId);
                p.Add("@OrderId", orderId);
                p.Add("@BranchCode", string.IsNullOrWhiteSpace(req.BranchCode) ? "HQ" : req.BranchCode);
                p.Add("@Actor", actor);
                p.Add("@Lines", tvp.AsTableValuedParameter("ord.tt_FnbOrderLine"));
                return await conn.QueryFirstOrDefaultAsync<dynamic>("ord.usp_OpenTab_AddRound", p, commandType: CommandType.StoredProcedure);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        private async Task<string> TryTriggerBomBackflushAsync(Guid orgId, Guid orderId, string warehouseCode, IReadOnlyList<dynamic> lines)
        {
            try
            {
                var prodClient = _httpFactory.CreateClient("ProductInternalApi");
                var explodePayload = lines.Select(l =>
                {
                    var d = (IDictionary<string, object>)l;
                    return new
                    {
                        productVariantId = (Guid)d["VariantRef"],
                        qty = Convert.ToDecimal(d["Qty"]),
                        channel = "DINE_IN",
                        selectedModifiers = Array.Empty<object>()
                    };
                }).ToList();

                using var expReq = new HttpRequestMessage(HttpMethod.Post, "/api/recipes/explode");
                expReq.Headers.TryAddWithoutValidation("X-Organization-Id", orgId.ToString());
                expReq.Content = JsonContent.Create(explodePayload);
                using var expRes = await prodClient.SendAsync(expReq);
                if (!expRes.IsSuccessStatusCode) return "EXPLODE_SKIPPED";

                using var doc = await JsonDocument.ParseAsync(await expRes.Content.ReadAsStreamAsync());
                if (!doc.RootElement.TryGetProperty("data", out var dataArr) || dataArr.ValueKind != JsonValueKind.Array || dataArr.GetArrayLength() == 0)
                    return "NO_RECIPE_MATCHED";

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
                    warehouseCode = string.IsNullOrWhiteSpace(warehouseCode) ? "HCM-MAIN" : warehouseCode,
                    refOrderNo = orderId.ToString("N")[..12].ToUpperInvariant(),
                    idempotencyKey = orderId,
                    lines = bfLines
                });
                using var bfRes = await invClient.SendAsync(bfReq);
                return bfRes.IsSuccessStatusCode ? $"BACKFLUSH_OK({bfLines.Count})" : $"BACKFLUSH_HTTP_{(int)bfRes.StatusCode}";
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Backflush BOM tự động sau checkout bàn OrderId={OrderId} gặp lỗi.", orderId);
                return "BACKFLUSH_DEFERRED";
            }
        }
    }
}
