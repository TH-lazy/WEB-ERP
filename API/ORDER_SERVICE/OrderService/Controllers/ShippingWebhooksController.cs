using System.ComponentModel.DataAnnotations;
using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Data;
using OrderService.Integrations;

namespace OrderService.Controllers;

public sealed class Create3PlWaybillRequest
{
    [Required] public string CarrierCode { get; set; } = "GHN";
    [Required] public string OrderNo { get; set; } = string.Empty;
    public string FromProvince { get; set; } = "TP.HCM";
    [Required] public string ToProvince { get; set; } = string.Empty;
    [Range(100, 100000)] public int WeightGrams { get; set; } = 500;
    public decimal CodAmountVnd { get; set; }
    public decimal DeclaredValueVnd { get; set; }
}

public sealed class CarrierWebhookPayload
{
    [Required] public string TrackingCode { get; set; } = string.Empty;
    public string? OrderNo { get; set; }
    [Required] public string Status { get; set; } = string.Empty;
    public decimal? CodAmountVnd { get; set; }
    public DateTimeOffset? EventTimestampUtc { get; set; }
}

public sealed class ShipmentWebhookRepository
{
    private readonly OrderDbContext _db;
    public ShipmentWebhookRepository(OrderDbContext db) => _db = db;

    public async Task<dynamic?> UpdateFromWebhookAsync(string carrierCode, string trackingNo, string mappedStatus, decimal? codAmount, string rawStatus)
    {
        using var conn = _db.CreateSystemConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "ord.usp_Shipment_UpdateFromWebhook",
            new
            {
                CarrierCode = carrierCode,
                TrackingNo = trackingNo,
                MappedStatus = mappedStatus,
                CodAmount = codAmount,
                RawStatus = rawStatus
            },
            commandType: CommandType.StoredProcedure);
    }
}

[ApiController]
[Route("api/shipments")]
public sealed class ShippingWebhooksController : ControllerBase
{
    private readonly IConfiguration _config;
    private readonly ShipmentWebhookRepository _repo;

    public ShippingWebhooksController(IConfiguration config, ShipmentWebhookRepository repo)
    {
        _config = config;
        _repo = repo;
    }

    [HttpPost("3pl/create-waybill")]
    [Authorize(Policy = "order.orders.update")]
    [ERP.BuildingBlocks.Tenancy.RequireFeature("MODULE_STOREFRONT_ECOM")]
    public IActionResult CreateWaybill([FromBody] Create3PlWaybillRequest req)
    {
        var result = Shipping3PlGateway.CreateSandboxWaybill(
            req.CarrierCode, req.OrderNo, req.FromProvince, req.ToProvince, req.WeightGrams, req.CodAmountVnd, req.DeclaredValueVnd);
        return Ok(ApiResponse<CarrierWaybillResult>.Ok(result, $"Đã tạo vận đơn {result.CarrierCode} ({result.TrackingCode})."));
    }

    [HttpPost("webhooks/{carrier}")]
    [AllowAnonymous]
    public async Task<IActionResult> HandleCarrierWebhook(string carrier, [FromBody] CarrierWebhookPayload payload)
    {
        // DEF-V20-004: Fail-Closed HMAC — tuyệt đối không bỏ qua xác thực chữ ký khi thiếu secret!
        var secret = _config[$"Shipping:{carrier}:WebhookSecret"]
            ?? _config["Webhook:SharedSecret"]
            ?? Environment.GetEnvironmentVariable("ERP_SHIPPING_WEBHOOK_SECRET");
        var enforceHmac = !bool.TryParse(_config["Webhook:EnforceHmac"], out var en) || en;

        if (enforceHmac)
        {
            if (string.IsNullOrWhiteSpace(secret))
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    ApiResponse<object>.Fail("Webhook secret cho hãng vận chuyển chưa được cấu hình (Fail-Closed).", ErrorCodes.ServiceUnavailable));

            var sig = Request.Headers["X-Webhook-Signature"].FirstOrDefault();
            var canonical = $"{carrier.ToUpperInvariant()}|{payload.TrackingCode}|{payload.Status}";
            if (string.IsNullOrWhiteSpace(sig) || !new MoMoConnector().VerifyIpnSignature(canonical, sig, secret))
                return Unauthorized(ApiResponse<object>.Fail("Chữ ký webhook 3PL không hợp lệ.", ErrorCodes.Unauthorized));
        }

        var normalizedStatus = Shipping3PlGateway.MapCarrierStatus(carrier, payload.Status);
        var persisted = await _repo.UpdateFromWebhookAsync(
            carrier.ToUpperInvariant(),
            payload.TrackingCode.Trim(),
            normalizedStatus,
            payload.CodAmountVnd,
            payload.Status);

        return Ok(ApiResponse<object>.Ok(new
        {
            carrier = carrier.ToUpperInvariant(),
            trackingCode = payload.TrackingCode,
            orderNo = payload.OrderNo,
            normalizedStatus,
            persisted,
            reconciledAtUtc = DateTime.UtcNow
        }, "Đã xác thực chữ ký và đồng bộ trạng thái vận đơn 3PL vào CSDL."));
    }
}
