using System.ComponentModel.DataAnnotations;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    public DateTimeOffset? EventTimestampUtc { get; set; }
}

[ApiController]
[Route("api/shipments")]
public sealed class ShippingWebhooksController : ControllerBase
{
    private readonly IConfiguration _config;

    public ShippingWebhooksController(IConfiguration config)
    {
        _config = config;
    }

    [HttpPost("3pl/create-waybill")]
    [Authorize(Policy = "order.orders.update")]
    public IActionResult CreateWaybill([FromBody] Create3PlWaybillRequest req)
    {
        var result = Shipping3PlGateway.CreateSandboxWaybill(
            req.CarrierCode, req.OrderNo, req.FromProvince, req.ToProvince, req.WeightGrams, req.CodAmountVnd, req.DeclaredValueVnd);
        return Ok(ApiResponse<CarrierWaybillResult>.Ok(result, $"Đã tạo vận đơn {result.CarrierCode} ({result.TrackingCode})."));
    }

    [HttpPost("webhooks/{carrier}")]
    [AllowAnonymous]
    public IActionResult HandleCarrierWebhook(string carrier, [FromBody] CarrierWebhookPayload payload)
    {
        var secret = _config[$"Shipping:{carrier}:WebhookSecret"] ?? _config["Webhook:SharedSecret"];
        var enforceHmac = !bool.TryParse(_config["Webhook:EnforceHmac"], out var en) || en;
        if (enforceHmac && !string.IsNullOrWhiteSpace(secret))
        {
            var sig = Request.Headers["X-Webhook-Signature"].FirstOrDefault();
            var canonical = $"{carrier.ToUpperInvariant()}|{payload.TrackingCode}|{payload.Status}";
            if (!new MoMoConnector().VerifyIpnSignature(canonical, sig ?? string.Empty, secret))
                return Unauthorized(ApiResponse<object>.Fail("Chữ ký webhook 3PL không hợp lệ.", ErrorCodes.Unauthorized));
        }

        var normalizedStatus = Shipping3PlGateway.MapCarrierStatus(carrier, payload.Status);
        return Ok(ApiResponse<object>.Ok(new
        {
            carrier = carrier.ToUpperInvariant(),
            trackingCode = payload.TrackingCode,
            orderNo = payload.OrderNo,
            normalizedStatus,
            reconciledAtUtc = DateTime.UtcNow
        }, "Đã đồng bộ trạng thái vận đơn 3PL."));
    }
}
