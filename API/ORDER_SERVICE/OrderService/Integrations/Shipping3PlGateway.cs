using ERP.BuildingBlocks.Integrations;

namespace OrderService.Integrations;

public sealed record CarrierWaybillResult(
    string CarrierCode,
    string TrackingCode,
    string OrderNo,
    decimal EstimatedFeeVnd,
    int EstimatedDeliveryHours,
    string Status,
    bool IsSandboxMode);

/// <summary>
/// V18.0 (GAP-P07): 3PL Shipping Gateway cho GHN, GHTK và ViettelPost (tạo vận đơn & chuẩn hóa webhook trạng thái).
/// </summary>
public static class Shipping3PlGateway
{
    public static string MapCarrierStatus(string carrierCode, string rawStatus)
    {
        var st = (rawStatus ?? string.Empty).Trim().ToLowerInvariant();
        return st switch
        {
            "ready_to_pick" or "created" or "new" => "PENDING_PICKUP",
            "picking" or "picked" or "picked_up" => "PICKED_UP",
            "storing" or "transporting" or "sorting" or "delivering" or "in_transit" => "IN_TRANSIT",
            "delivered" or "completed" or "success" => "DELIVERED",
            "delivery_fail" or "failed" => "DELIVERY_FAILED",
            "returning" or "returned" or "return" => "RETURNED",
            "cancel" or "cancelled" => "CANCELLED",
            _ => "IN_TRANSIT"
        };
    }

    public static CarrierWaybillResult CreateSandboxWaybill(
        string carrierCode,
        string orderNo,
        string fromProvince,
        string toProvince,
        int weightGrams,
        decimal codAmountVnd,
        decimal declaredValueVnd = 0m)
    {
        var carrier = (carrierCode ?? "GHN").Trim().ToUpperInvariant();
        var quote = VietnamShippingRateCalculator.EstimateRate(new ShippingRateRequest(
            carrier, fromProvince, toProvince, weightGrams, codAmountVnd, declaredValueVnd));
        var trackingCode = $"{carrier}-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        return new CarrierWaybillResult(
            carrier,
            trackingCode,
            orderNo,
            quote.TotalFeeVnd,
            quote.EstimatedDeliveryHours,
            "PENDING_PICKUP",
            IsSandboxMode: true);
    }
}
