using System.Collections.Concurrent;
using System.Data;
using System.Net.Http.Json;
using System.Text.Json;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Pricing;
using ERP.BuildingBlocks.Security;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using OrderService.Models;
using OrderService.Repositories;

namespace OrderService.Services
{
    public sealed record TenantPricingPolicy(
        string BelowCostPolicy,
        decimal LowMarginThresholdPct,
        string CostingMethod);

    public sealed record ReturnAccountingLineInput(
        decimal LineTotal,
        decimal LineTax,
        decimal OrderQty,
        decimal ReturnQty,
        decimal? UnitCostSnapshot,
        string RestockType);

    public sealed record ReturnAccountingSummary(
        decimal NetReturnRevenue,
        decimal ReturnTaxAmount,
        decimal ReturnedCogsAmount,
        string RestockTypeSummary);

    public class OrderAppService
    {
        private static readonly ConcurrentDictionary<string, (DateTime ExpiresUtc, TenantPricingPolicy Policy)> PricingPolicyCache = new();
        private readonly OrderRepository _repo;
        private readonly IHttpClientFactory _httpFactory;
        private readonly ILogger<OrderAppService>? _logger;
        private readonly AntiAbuseGuardEngine? _antiAbuse;
        private readonly OrderV17Repository? _v17Repo;

        public OrderAppService(
            OrderRepository repo,
            IHttpClientFactory httpFactory,
            ILogger<OrderAppService>? logger = null,
            AntiAbuseGuardEngine? antiAbuse = null,
            OrderV17Repository? v17Repo = null)
        {
            _repo = repo;
            _httpFactory = httpFactory;
            _logger = logger;
            _antiAbuse = antiAbuse;
            _v17Repo = v17Repo;
        }

        public static void EnsureCreditLimitAllowed(
            decimal creditLimit,
            decimal currentOpenDebt,
            decimal newOrderTotal,
            bool isCreditFrozen,
            bool hasManagerOverride = false)
        {
            if (hasManagerOverride) return;
            if (isCreditFrozen)
                throw new BusinessException("ERR_CREDIT_FROZEN: Khách hàng đang bị tạm khóa tín dụng do quá hạn thanh toán.");
            if (creditLimit > 0m && currentOpenDebt + newOrderTotal > creditLimit)
                throw new BusinessException($"ERR_CREDIT_LIMIT_EXCEEDED: Công nợ dự kiến ({currentOpenDebt + newOrderTotal:N0}) vượt hạn mức tín dụng ({creditLimit:N0}).");
        }

        /// <summary>
        /// V17.0 P0 Security (DEF-V17-004): Luôn xác thực & ghi đè đơn giá từ ProductService server-side theo cơ chế FAIL-CLOSED
        /// cho đơn Web/Khách hàng:
        /// - Cấm tuyệt đối LineType = BUYBACK trên kênh WEB/Customer.
        /// - Tuyệt đối không tin ConversionFactorSnapshot từ client (dùng hệ số chuẩn từ ValidateAndNormalizeOrderLineUnitsAsync hoặc ép = 1m).
        /// - Nếu ProductService không phản hồi, lỗi HTTP hoặc không có giá > 0 -> ném lỗi (Fail-Closed), không bao giờ giữ giá client gửi!
        /// </summary>
        public async Task RepriceCustomerWebLinesFromServerAsync(
            Guid organizationId,
            string? branchCode,
            List<CreateOrderLineRequest> lines,
            IReadOnlyDictionary<Guid, decimal>? verifiedUnitFactors = null)
        {
            foreach (var line in lines)
            {
                if (string.Equals(line.LineType, "BUYBACK", StringComparison.OrdinalIgnoreCase))
                    throw new BusinessException("Kênh đặt hàng trực tuyến (WEB/Storefront) không hỗ trợ dòng thu mua (BUYBACK).", ErrorCodes.ValidationError);
            }

            HttpClient productClient;
            try
            {
                productClient = _httpFactory.CreateClient("ProductInternalApi");
            }
            catch (Exception ex)
            {
                throw new ServiceUnavailableException("Dịch vụ định giá sản phẩm (ProductService) hiện không khả dụng để xác thực đơn hàng trực tuyến.", ex);
            }

            if (productClient.BaseAddress == null)
                throw new ServiceUnavailableException("Chưa cấu hình kết nối ProductInternalApi để xác thực giá bán phía máy chủ.");

            AttachTenantHeaders(productClient, organizationId, branchCode);
            foreach (var line in lines)
            {
                HttpResponseMessage priceRes;
                try
                {
                    priceRes = await productClient.PostAsJsonAsync("/api/pricing/resolve-price", new
                    {
                        variantId = line.VariantRef,
                        branchCode,
                        channel = "WEB"
                    });
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    _logger?.LogError(ex, "DEF-V17-004 Fail-Closed: Không kết nối được ProductService khi định giá Variant {VariantRef}.", line.VariantRef);
                    throw new ServiceUnavailableException("Không thể kết nối dịch vụ định giá sản phẩm. Vui lòng thử lại sau.", ex);
                }

                using (priceRes)
                {
                    if ((int)priceRes.StatusCode >= 500)
                        throw new ServiceUnavailableException($"Dịch vụ định giá sản phẩm đang tạm gián đoạn (HTTP {(int)priceRes.StatusCode}).");

                    if (!priceRes.IsSuccessStatusCode)
                        throw new BusinessException($"Không thể xác thực giá bán hợp lệ cho sản phẩm '{line.SkuCode}' (Variant {line.VariantRef}).", ErrorCodes.ValidationError);

                    JsonElement doc;
                    try
                    {
                        doc = await priceRes.Content.ReadFromJsonAsync<JsonElement>();
                    }
                    catch (Exception ex)
                    {
                        throw new ServiceUnavailableException("Phản hồi định giá từ ProductService không hợp lệ.", ex);
                    }

                    if (!doc.TryGetProperty("data", out var dataEl) || dataEl.ValueKind != JsonValueKind.Object)
                        throw new BusinessException($"Không tìm thấy dữ liệu giá bán phía máy chủ cho SKU '{line.SkuCode}'.", ErrorCodes.ValidationError);

                    decimal? serverPrice = null;
                    if (TryReadDecimal(dataEl, "sellingPrice", "SellingPrice", out var sp) && sp > 0m)
                        serverPrice = sp;
                    else if (TryReadDecimal(dataEl, "effectivePrice", "EffectivePrice", out var ep) && ep > 0m)
                        serverPrice = ep;
                    else if (TryReadDecimal(dataEl, "basePrice", "BasePrice", out var bp) && bp > 0m)
                        serverPrice = bp;

                    if (!serverPrice.HasValue || serverPrice.Value <= 0m)
                        throw new BusinessException($"Sản phẩm '{line.SkuCode}' chưa có giá bán trực tuyến hợp lệ.", ErrorCodes.ValidationError);

                    // DEF-V17-004: Tuyệt đối KHÔNG tin ConversionFactorSnapshot do client gửi lên (chống gửi 0.0001 kéo giá về ~0đ)
                    var authoritativeFactor = (verifiedUnitFactors != null && verifiedUnitFactors.TryGetValue(line.VariantRef, out var vf) && vf > 0m)
                        ? vf
                        : 1m;
                    line.ConversionFactorSnapshot = authoritativeFactor;
                    line.BaseQtySnapshot = Math.Round(line.Qty * authoritativeFactor, 6, MidpointRounding.AwayFromZero);

                    var authoritativePrice = Math.Round(serverPrice.Value * authoritativeFactor, 2, MidpointRounding.AwayFromZero);
                    line.OriginalUnitPrice = authoritativePrice;
                    line.UnitPrice = authoritativePrice;
                    line.LineDiscount = 0m; // Khách không tự bơm chiết khấu dòng
                }
            }
        }

        /// <summary>
        /// DEF-V7-002: Chuẩn hóa chính sách Margin Guard chỉ từ cấu hình Server (SettingsService).
        /// Tuyệt đối bỏ qua mọi giá trị BelowCostPolicy do client gửi lên payload.
        /// </summary>
        public static string ResolveEffectiveMarginPolicy(string? serverSettingPolicy)
        {
            var normalized = (serverSettingPolicy ?? string.Empty).Trim().ToUpperInvariant();
            return normalized switch
            {
                "BLOCK" => "BLOCK",
                "REQUIRE_MANAGER_APPROVAL" => "REQUIRE_MANAGER_APPROVAL",
                "ALLOW_WITH_WARNING" => "ALLOW_WITH_WARNING",
                _ => "ALLOW_WITH_WARNING"
            };
        }

        /// <summary>
        /// DEF-V7-005: Tính tổng doanh thu giảm trừ, VAT và COGS đảo (chỉ cho các dòng SELLABLE)
        /// đảm bảo phiếu trả hàng hỗn hợp (SELLABLE + DAMAGED) không bị triệt tiêu bút toán Nợ 156 / Có 632.
        /// </summary>
        public static ReturnAccountingSummary ComputeReturnAccountingSummary(IEnumerable<ReturnAccountingLineInput> lines)
        {
            decimal netRev = 0m;
            decimal taxAmt = 0m;
            decimal cogsAmt = 0m;
            bool hasSellable = false;
            string? firstNonSellable = null;

            foreach (var ln in lines)
            {
                var rt = string.IsNullOrWhiteSpace(ln.RestockType) ? "SELLABLE" : ln.RestockType.Trim().ToUpperInvariant();
                if (rt == "SELLABLE") hasSellable = true;
                else firstNonSellable ??= rt;

                if (ln.OrderQty > 0m && ln.ReturnQty > 0m)
                {
                    netRev += Math.Round(((ln.LineTotal - ln.LineTax) / ln.OrderQty) * ln.ReturnQty, 2, MidpointRounding.AwayFromZero);
                    taxAmt += Math.Round((ln.LineTax / ln.OrderQty) * ln.ReturnQty, 2, MidpointRounding.AwayFromZero);
                }

                if (rt == "SELLABLE" && ln.UnitCostSnapshot.HasValue && ln.UnitCostSnapshot.Value > 0m && ln.ReturnQty > 0m)
                {
                    cogsAmt += Math.Round(ln.UnitCostSnapshot.Value * ln.ReturnQty, 2, MidpointRounding.AwayFromZero);
                }
            }

            var restockSummary = hasSellable && firstNonSellable != null
                ? "MIXED"
                : (hasSellable ? "SELLABLE" : (firstNonSellable ?? "SELLABLE"));

            return new ReturnAccountingSummary(netRev, taxAmt, cogsAmt, restockSummary);
        }

        private async Task<Dictionary<Guid, decimal>> ValidateAndNormalizeOrderLineUnitsAsync(
            Guid organizationId, string? branchCode, List<CreateOrderLineRequest> lines, bool strictWebMode = false)
        {
            var verifiedFactors = new Dictionary<Guid, decimal>();
            if (organizationId == Guid.Empty || lines.Count == 0) return verifiedFactors;
            HttpClient prodClient;
            try
            {
                prodClient = _httpFactory.CreateClient("ProductInternalApi");
                if (prodClient.BaseAddress == null) return verifiedFactors;
            }
            catch { return verifiedFactors; }

            var cache = new Dictionary<Guid, (string BaseUnitCode, Dictionary<string, decimal> FactorMap)>();
            foreach (var l in lines)
            {
                if (!cache.TryGetValue(l.ProductRef, out var unitInfo))
                {
                    try
                    {
                        var url = $"/api/products/{l.ProductRef}/allowed-units?organizationId={organizationId}"
                            + (string.IsNullOrWhiteSpace(branchCode) ? "" : $"&branchCode={Uri.EscapeDataString(branchCode)}");
                        using var res = await prodClient.GetAsync(url);
                        if (!res.IsSuccessStatusCode)
                        {
                            if (strictWebMode && Math.Abs(l.ConversionFactorSnapshot - 1m) > 0.0001m)
                                throw new BusinessException($"Không thể xác thực hệ số quy đổi đơn vị cho sản phẩm '{l.SkuCode}'.");
                            continue;
                        }
                        using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync());
                        if (!doc.RootElement.TryGetProperty("data", out var data)) continue;
                        var baseCode = data.TryGetProperty("baseUnitCode", out var bu) ? (bu.GetString() ?? "PCS").Trim().ToUpperInvariant() : "PCS";
                        var factors = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                        if (data.TryGetProperty("allowedUnits", out var au) && au.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var u in au.EnumerateArray())
                            {
                                var code = u.TryGetProperty("unitCode", out var uc) ? uc.GetString()?.Trim().ToUpperInvariant() : null;
                                var factor = u.TryGetProperty("factorToBase", out var ft) && ft.TryGetDecimal(out var fv) ? fv : 1m;
                                if (!string.IsNullOrWhiteSpace(code) && factor > 0m) factors[code] = factor;
                            }
                        }
                        if (factors.Count == 0) factors[baseCode] = 1m;
                        unitInfo = (baseCode, factors);
                        cache[l.ProductRef] = unitInfo;
                    }
                    catch (BusinessException) { throw; }
                    catch
                    {
                        if (strictWebMode && Math.Abs(l.ConversionFactorSnapshot - 1m) > 0.0001m)
                            throw new BusinessException($"Không thể xác thực hệ số quy đổi đơn vị cho sản phẩm '{l.SkuCode}'.");
                        continue;
                    }
                }

                var reqUnit = string.IsNullOrWhiteSpace(l.UnitCodeSnapshot) ? unitInfo.BaseUnitCode : l.UnitCodeSnapshot.Trim().ToUpperInvariant();
                if (!unitInfo.FactorMap.TryGetValue(reqUnit, out var trueFactor))
                {
                    throw new BusinessException(
                        $"Đơn vị tính '{reqUnit}' không hợp lệ cho sản phẩm '{l.SkuCode}'. Các ĐVT được phép: {string.Join(", ", unitInfo.FactorMap.Keys)}.");
                }

                l.UnitCodeSnapshot = reqUnit;
                l.BaseUnitCodeSnapshot = unitInfo.BaseUnitCode;
                l.ConversionFactorSnapshot = trueFactor;
                l.BaseQtySnapshot = Math.Round(l.Qty * trueFactor, 6, MidpointRounding.AwayFromZero);
                verifiedFactors[l.VariantRef] = trueFactor;
            }
            return verifiedFactors;
        }

        private async Task<decimal?> TryResolveAvailableStockAsync(HttpClient invInternalClient, string warehouseRef, Guid variantRef)
        {
            if (invInternalClient.BaseAddress == null || string.IsNullOrWhiteSpace(warehouseRef) || variantRef == Guid.Empty)
                return null;
            try
            {
                var wh = Uri.EscapeDataString(warehouseRef.Trim());
                using var res = await invInternalClient.GetAsync($"/api/InventoryBalance/warehouse/{wh}/variant/{variantRef}");
                if (!res.IsSuccessStatusCode) return null;
                var doc = await res.Content.ReadFromJsonAsync<JsonElement>();
                if (doc.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Object)
                {
                    if (TryReadDecimal(dataEl, "qtyAvailable", "QtyAvailable", out var avail))
                        return avail;
                    if (TryReadDecimal(dataEl, "qtyOnHand", "QtyOnHand", out var onHand))
                    {
                        TryReadDecimal(dataEl, "qtyReserved", "QtyReserved", out var reserved);
                        return Math.Max(0m, onHand - reserved);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Không tra cứu được tồn kho khả dụng cho Anti-Abuse Layer 6 (Variant={VariantRef}).", variantRef);
            }
            return null;
        }

        private HttpClient CreateInternalInventoryClient(Guid? organizationId = null, string? branchCode = null)
        {
            var client = _httpFactory.CreateClient("InventoryInternalApi");
            if (client.BaseAddress == null)
                client = _httpFactory.CreateClient("InventoryApi");
            AttachTenantHeaders(client, organizationId, branchCode);
            return client;
        }

        private static void AttachTenantHeaders(HttpClient client, Guid? organizationId, string? branchCode)
        {
            if (organizationId.HasValue && organizationId.Value != Guid.Empty)
            {
                client.DefaultRequestHeaders.Remove("X-Organization-Id");
                client.DefaultRequestHeaders.TryAddWithoutValidation("X-Organization-Id", organizationId.Value.ToString());
            }
            if (!string.IsNullOrWhiteSpace(branchCode))
            {
                client.DefaultRequestHeaders.Remove("X-Branch-Code");
                client.DefaultRequestHeaders.TryAddWithoutValidation("X-Branch-Code", branchCode.Trim());
            }
        }

        private async Task<TenantPricingPolicy> ResolveTenantPricingPolicyAsync(Guid organizationId, string? branchCode)
        {
            var cacheKey = $"{organizationId:N}:{(branchCode ?? "ORG").Trim().ToUpperInvariant()}";
            if (PricingPolicyCache.TryGetValue(cacheKey, out var cached) && cached.ExpiresUtc > DateTime.UtcNow)
                return cached.Policy;

            string policy = "ALLOW_WITH_WARNING";
            decimal lowMarginPct = 10m;
            string costingMethod = "FIFO";
            bool fetchedSuccessfully = false;

            try
            {
                var settingsClient = _httpFactory.CreateClient("SettingsInternalApi");
                if (settingsClient.BaseAddress != null)
                {
                    AttachTenantHeaders(settingsClient, organizationId, branchCode);
                    var qs = string.IsNullOrWhiteSpace(branchCode) ? "" : $"?branchCode={Uri.EscapeDataString(branchCode)}";
                    using var res = await settingsClient.GetAsync($"/api/settings/effective{qs}");
                    if (res.IsSuccessStatusCode)
                    {
                        var doc = await res.Content.ReadFromJsonAsync<JsonElement>();
                        if (doc.TryGetProperty("data", out var arr) && arr.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in arr.EnumerateArray())
                            {
                                var key = item.TryGetProperty("settingKey", out var kEl) ? kEl.GetString()
                                    : (item.TryGetProperty("SettingKey", out var kEl2) ? kEl2.GetString() : null);
                                var val = item.TryGetProperty("value", out var vEl) ? vEl.GetString()
                                    : (item.TryGetProperty("Value", out var vEl2) ? vEl2.GetString()
                                    : (item.TryGetProperty("effectiveValue", out var vEl3) ? vEl3.GetString() : null));

                                if (string.Equals(key, "Pricing.BelowCostPolicy", StringComparison.OrdinalIgnoreCase))
                                    policy = ResolveEffectiveMarginPolicy(val);
                                else if (string.Equals(key, "Pricing.LowMarginThresholdPct", StringComparison.OrdinalIgnoreCase)
                                    && decimal.TryParse(val, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedPct))
                                    lowMarginPct = parsedPct;
                                else if (string.Equals(key, "Inventory.CostingMethod", StringComparison.OrdinalIgnoreCase)
                                    && !string.IsNullOrWhiteSpace(val))
                                    costingMethod = val.Trim().ToUpperInvariant();
                            }
                            fetchedSuccessfully = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Không đọc được cấu hình Pricing từ SettingsService cho Org {OrgId}; không cache fallback (OBS-V7-001).", organizationId);
            }

            var resolved = new TenantPricingPolicy(policy, lowMarginPct, costingMethod);
            // OBS-V7-001: Chỉ cache 30s khi SettingsService trả thành công (tránh cửa sổ fail-open 30s khi SettingsService timeout/chập chờn)
            if (fetchedSuccessfully)
            {
                PricingPolicyCache[cacheKey] = (DateTime.UtcNow.AddSeconds(30), resolved);
            }
            return resolved;
        }

        private async Task<(decimal? EstimatedUnitCost, decimal? ServerMinSellingPrice)> ResolveServerSideLineCostAndFloorAsync(
            HttpClient invInternalClient,
            Guid organizationId,
            string? branchCode,
            string channel,
            string warehouseRef,
            Guid variantRef,
            string costingMethod,
            decimal convFactor)
        {
            decimal? estimatedBaseCost = null;
            decimal? serverMinSellingPrice = null;

            // 1. Lấy MinSellingPrice (và tham khảo cost snapshot) trực tiếp từ ProductService server-side (chống client giả mạo!)
            try
            {
                var productClient = _httpFactory.CreateClient("ProductInternalApi");
                if (productClient.BaseAddress != null)
                {
                    AttachTenantHeaders(productClient, organizationId, branchCode);
                    using var priceRes = await productClient.PostAsJsonAsync("/api/pricing/resolve-price", new
                    {
                        variantId = variantRef,
                        branchCode,
                        channel = string.IsNullOrWhiteSpace(channel) ? "POS" : channel
                    });
                    if (priceRes.IsSuccessStatusCode)
                    {
                        var doc = await priceRes.Content.ReadFromJsonAsync<JsonElement>();
                        if (doc.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Object)
                        {
                            if (TryReadDecimal(dataEl, "minSellingPrice", "MinSellingPrice", out var minP) && minP > 0m)
                                serverMinSellingPrice = minP;

                            if (string.Equals(costingMethod, "FIFO", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(costingMethod, "FEFO", StringComparison.OrdinalIgnoreCase))
                            {
                                if (TryReadDecimal(dataEl, "nextFifoCost", "NextFifoCost", out var nf) && nf > 0m)
                                    estimatedBaseCost = nf;
                            }
                            if (!estimatedBaseCost.HasValue && TryReadDecimal(dataEl, "avgCost", "AvgCost", out var ac) && ac > 0m)
                                estimatedBaseCost = ac;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "ProductService resolve-price không khả dụng cho Variant {VariantRef}.", variantRef);
            }

            // 2. Lấy giá vốn chính xác từ InventoryService (dùng System Token -> không bị 403 với SALE_STAFF/CUSTOMER!)
            // Ưu tiên NextFifoCost khi tổ chức cấu hình FIFO/FEFO (DEF-V7-002), fallback AvgCost.
            try
            {
                var wh = Uri.EscapeDataString(warehouseRef);
                using var sumRes = await invInternalClient.GetAsync($"/api/InventoryBalance/cost-summary?warehouseRef={wh}&variantRef={variantRef}");
                if (sumRes.IsSuccessStatusCode)
                {
                    var sumDoc = await sumRes.Content.ReadFromJsonAsync<JsonElement>();
                    if (sumDoc.TryGetProperty("data", out var arr) && arr.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var row in arr.EnumerateArray())
                        {
                            bool useFifo = string.Equals(costingMethod, "FIFO", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(costingMethod, "FEFO", StringComparison.OrdinalIgnoreCase);
                            if (useFifo && TryReadDecimal(row, "nextFifoUnitCost", "NextFifoUnitCost", out var nextFifo) && nextFifo > 0m)
                            {
                                estimatedBaseCost = nextFifo;
                                break;
                            }
                            if (TryReadDecimal(row, "avgCost", "AvgCost", out var avgC) && avgC >= 0m)
                            {
                                estimatedBaseCost = avgC;
                                break;
                            }
                        }
                    }
                }

                if (!estimatedBaseCost.HasValue)
                {
                    var costDoc = await invInternalClient.GetFromJsonAsync<JsonElement>($"/api/InventoryBalance/avg-cost?warehouseRef={wh}&variantRef={variantRef}");
                    if (costDoc.TryGetProperty("data", out var dataEl) && TryReadDecimal(dataEl, "avgCost", "AvgCost", out var avgCost) && avgCost >= 0m)
                    {
                        estimatedBaseCost = avgCost;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Không lấy được giá vốn hiện hành từ InventoryService cho Variant {VariantRef}.", variantRef);
            }

            decimal? perSaleUnitCost = estimatedBaseCost.HasValue
                ? Math.Round(estimatedBaseCost.Value * convFactor, 4, MidpointRounding.AwayFromZero)
                : null;

            return (perSaleUnitCost, serverMinSellingPrice);
        }

        private static bool TryReadDecimal(JsonElement obj, string camelName, string pascalName, out decimal value)
        {
            value = 0m;
            if (obj.TryGetProperty(camelName, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out value))
                return true;
            if (obj.TryGetProperty(pascalName, out var el2) && el2.ValueKind == JsonValueKind.Number && el2.TryGetDecimal(out value))
                return true;
            return false;
        }

        private static AppException? TryMapSqlException(SqlException ex)
        {
            if (ex.Number == 50009) return new ConflictException(ex.Message, ex);
            return SqlErrorMapper.TryMap(ex.Number, ex.Message, ex);
        }

        private static Exception MapSqlException(SqlException ex) =>
            TryMapSqlException(ex) ?? (Exception)ex;

        public static async Task ExecuteBulkReserveAsync(
            HttpClient inventoryClient,
            Guid sagaId,
            string orderNo,
            IEnumerable<BulkReserveLinePayload> lines,
            CancellationToken ct = default)
        {
            var orderedLines = lines
                .OrderBy(l => l.WarehouseRef, StringComparer.OrdinalIgnoreCase)
                .ThenBy(l => l.VariantRef)
                .ThenBy(l => l.RefLine)
                .Select(l => new
                {
                    messageId = l.MessageId == Guid.Empty ? Guid.NewGuid() : l.MessageId,
                    warehouseRef = l.WarehouseRef,
                    refLine = l.RefLine,
                    variantRef = l.VariantRef,
                    skuCode = l.SkuCode,
                    qty = l.Qty
                })
                .ToList();

            if (orderedLines.Count == 0) return;

            using var res = await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/reserve-bulk", new
            {
                sagaId,
                refNo = orderNo,
                lines = orderedLines
            }, ct);

            if (!res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadAsStringAsync(ct);
                throw new BusinessException($"Không thể giữ chỗ hàng loạt cho đơn {orderNo}: {body}", ErrorCodes.NotEnoughStock);
            }
        }

        public static IssueOrderLinePayload BuildIssueRequestPayload(
            Guid issueMsgId,
            string orderNo,
            string warehouseRef,
            int refLine,
            Guid variantRef,
            decimal issueBaseQty,
            string? costingMethodOverride,
            ShipOrderLineRequest shipLine)
        {
            return new IssueOrderLinePayload(
                MessageId: issueMsgId,
                RefNo: orderNo,
                WarehouseRef: warehouseRef,
                RefLine: refLine,
                VariantRef: variantRef,
                Qty: issueBaseQty,
                CostingMethodOverride: costingMethodOverride,
                SerialNo: string.IsNullOrWhiteSpace(shipLine.SerialNo) ? null : shipLine.SerialNo.Trim(),
                LotNumber: string.IsNullOrWhiteSpace(shipLine.LotNumber) ? null : shipLine.LotNumber.Trim(),
                ConsumeReservation: true);
        }

        public Task<IEnumerable<dynamic>> GetAllAsync(Guid? organizationId = null, int top = 100) => _repo.GetAllAsync(organizationId, top);

        public Task<OrderPagedResult> GetPagedAsync(
            Guid? organizationId,
            string? search,
            string? orderStatus,
            string? channel,
            int page = 1,
            int pageSize = 20,
            DateTime? cursorCreatedAtUtc = null,
            Guid? cursorOrderId = null) =>
            _repo.GetPagedAsync(organizationId, search, orderStatus, channel, page, pageSize, cursorCreatedAtUtc, cursorOrderId);

        public Task<PagedResult<dynamic>> GetMyOrdersPagedAsync(
            Guid organizationId,
            string customerRef,
            int page = 1,
            int pageSize = 20) =>
            _repo.GetByCustomerPagedAsync(organizationId, customerRef, page, pageSize);

        public async Task<object> GetMyOrderByIdAsync(Guid orderId, Guid organizationId, string customerRef)
        {
            var detail = await _repo.GetDetailByIdAsync(orderId);
            if (detail == null || !IsOrderOwnedByCustomer(detail, organizationId, customerRef))
                throw new NotFoundException($"Không tìm thấy đơn hàng {orderId}.");
            return detail;
        }

        public async Task<object> CancelMyOrderAsync(Guid orderId, Guid organizationId, string customerRef, string? reason)
        {
            var detail = await _repo.GetDetailByIdAsync(orderId);
            if (detail == null || !IsOrderOwnedByCustomer(detail, organizationId, customerRef))
                throw new NotFoundException($"Không tìm thấy đơn hàng {orderId}.");

            var prop = detail.GetType().GetProperty("order");
            var header = prop?.GetValue(detail) as IDictionary<string, object>;
            var status = header != null && header.TryGetValue("OrderStatus", out var stVal) ? stVal?.ToString() : null;
            if (!OrderDomainRules.CanCustomerCancelOrder(status))
            {
                throw new BusinessException(
                    "Đơn hàng đã được cửa hàng xác nhận hoặc đang xử lý. Vui lòng liên hệ hotline cửa hàng để được hỗ trợ hủy/thay đổi.",
                    ErrorCodes.Conflict);
            }

            return await CancelAsync(orderId, new CancelOrderRequest
            {
                Reason = string.IsNullOrWhiteSpace(reason) ? "Khách hàng tự hủy yêu cầu đặt hàng trước khi xác nhận" : reason.Trim(),
                Actor = customerRef
            });
        }

        public static bool IsOrderOwnedByCustomer(object? detail, Guid organizationId, string customerRef)
        {
            if (detail == null || organizationId == Guid.Empty || string.IsNullOrWhiteSpace(customerRef))
                return false;

            var prop = detail.GetType().GetProperty("order");
            var header = prop?.GetValue(detail) as IDictionary<string, object>;
            if (header == null) return false;

            Guid orderOrgId = Guid.Empty;
            if (header.TryGetValue("OrganizationId", out var orgVal) && orgVal is Guid gOrg)
                orderOrgId = gOrg;
            if (orderOrgId != organizationId)
                return false;

            string? orderCust = null;
            if (header.TryGetValue("CustomerRef", out var custVal))
                orderCust = custVal?.ToString();

            return !string.IsNullOrWhiteSpace(orderCust)
                && string.Equals(orderCust.Trim(), customerRef.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public async Task<object> GetByIdAsync(Guid orderId)
        {
            var detail = await _repo.GetDetailByIdAsync(orderId);
            if (detail == null)
                throw new NotFoundException($"Không tìm thấy đơn hàng {orderId}.");
            return detail;
        }

        public async Task<(object Data, string Message)> CreateAsync(
            CreateOrderRequest request,
            bool hasBelowCostOverride = false,
            bool canViewCost = false,
            bool isCustomerRequest = false,
            string? clientIp = null,
            string? deviceFingerprint = null)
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
            var isWebDeferred = OrderDomainRules.IsDeferredReserveChannel(request.Channel, transactionType);
            var isWebOrCustomer = isWebDeferred || isCustomerRequest;

            var verifiedUnitFactors = await ValidateAndNormalizeOrderLineUnitsAsync(
                request.OrganizationId, request.BranchCode, sortedRaw, strictWebMode: isWebOrCustomer);

            // V17.0 P0 Security (DEF-V17-004): Ghi đè giá bán từ ProductService (Fail-Closed) + tính Voucher từ ord.Promotions cho kênh WEB / Customer!
            PromotionEvaluationResult? appliedPromotion = null;
            if (isWebOrCustomer)
            {
                await RepriceCustomerWebLinesFromServerAsync(request.OrganizationId, request.BranchCode, sortedRaw, verifiedUnitFactors);
                if (_v17Repo != null && !string.IsNullOrWhiteSpace(request.PromotionCode))
                {
                    var prelimSub = sortedRaw.Where(l => !string.Equals(l.LineType, "BUYBACK", StringComparison.OrdinalIgnoreCase))
                        .Sum(l => l.Qty * l.UnitPrice);
                    var eval = await _v17Repo.EvaluatePromotionAsync(
                        request.OrganizationId, request.PromotionCode, prelimSub, request.ShippingFee, request.Channel, request.CustomerRef);
                    if (eval.IsValid)
                    {
                        appliedPromotion = eval;
                        request.OrderDiscountAmount = eval.DiscountAmount;
                        if (eval.ShippingDiscount > 0m)
                            request.ShippingFee = Math.Max(0m, request.ShippingFee - eval.ShippingDiscount);
                    }
                    else
                    {
                        request.OrderDiscountAmount = 0m;
                    }
                }
                else
                {
                    // DEF-V17-004: Cả khách đăng nhập lẫn khách vãng lai/anonymous kênh WEB không có PromotionCode hợp lệ -> ép OrderDiscountAmount = 0!
                    request.OrderDiscountAmount = 0m;
                }
            }

            // V17.0 Anti-Abuse 6 Lớp (DEF-V17-010): Nạp tồn kho khả dụng thật cho Layer 6 + thực thi RequirePayToLock!
            AntiAbuseDecision? abuseDecision = null;
            if (_antiAbuse != null && isWebOrCustomer)
            {
                var stockLookupClient = CreateInternalInventoryClient(request.OrganizationId, request.BranchCode);
                var abuseLines = new List<(Guid VariantRef, decimal Qty, decimal? AvailableStock)>(sortedRaw.Count);
                foreach (var l in sortedRaw)
                {
                    var wh = string.IsNullOrWhiteSpace(l.WarehouseRef) ? request.WarehouseRef : l.WarehouseRef;
                    var avail = await TryResolveAvailableStockAsync(stockLookupClient, wh, l.VariantRef);
                    abuseLines.Add((l.VariantRef, l.Qty, avail));
                }

                abuseDecision = await _antiAbuse.EvaluateOrderAsync(new OrderAbuseContext(
                    request.OrganizationId,
                    clientIp ?? "unknown",
                    deviceFingerprint,
                    request.CustomerRef,
                    request.CustomerPhone,
                    request.ShippingAddress,
                    request.Channel,
                    request.PreferredPaymentMethod,
                    abuseLines));

                if (!abuseDecision.Allowed)
                {
                    throw new BusinessException(
                        abuseDecision.Reason ?? "Phát hiện tần suất đặt hàng bất thường.",
                        abuseDecision.ErrorCode ?? "ERR_ABUSE_ORDER_VELOCITY_EXCEEDED");
                }

                if (abuseDecision.RequirePayToLock
                    && string.Equals(request.PreferredPaymentMethod, "COD", StringComparison.OrdinalIgnoreCase))
                {
                    throw new BusinessException(
                        "Đơn hàng thuộc sản phẩm tồn kho giới hạn hoặc có cảnh báo tần suất đặt/hủy — vui lòng chọn thanh toán trước (VietQR/Chuyển khoản/Thẻ) thay vì COD để giữ hàng.",
                        "ERR_PAY_TO_LOCK_REQUIRED");
                }
            }

            var computedLines = OrderDomainRules.ComputeLinesWithProration(sortedRaw, request.WarehouseRef, request.OrderDiscountAmount);
            var orderId = Guid.NewGuid();
            var orderNoPrefix = transactionType == "BUYBACK" ? "BB" : (transactionType == "TRADE_IN" ? "TI" : "SO");
            var orderNo = $"{orderNoPrefix}-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
            // V17.0: Gắn TTL 24 giờ cho cả đơn Web PENDING_CONFIRMATION để OrderExpirationWorker tự dọn chống Queue Poisoning!
            DateTime? expiresAtUtc = isWebDeferred
                ? DateTime.UtcNow.AddHours(24)
                : DateTime.UtcNow.AddMinutes(Math.Max(5, request.ReservationMinutes));
            var initialStatus = isWebDeferred
                ? "PENDING_CONFIRMATION"
                : (transactionType == "BUYBACK" ? "COMPLETED" : "RESERVED");
            var inventoryClient = _httpFactory.CreateClient("InventoryApi");
            var invInternalClient = CreateInternalInventoryClient(request.OrganizationId, request.BranchCode);
            var tenantPricingPolicy = isWebDeferred
                ? new TenantPricingPolicy("ALLOW_WITH_WARNING", 10m, "FIFO")
                : await ResolveTenantPricingPolicyAsync(request.OrganizationId, request.BranchCode);
            var reservedSuccess = new List<(ComputedOrderLine Line, Guid MsgId, decimal ReserveQty)>();
            var preparedLines = new List<(ComputedOrderLine Line, Guid? MsgId, decimal? UnitCostSnapshot, decimal BaseQtySnapshot)>();

            // DEF-V20-007: Kiểm soát hạn mức tín dụng B2B (Credit Limit Enforcement) trước khi giữ chỗ kho
            var isCreditOrder = string.Equals(request.PreferredPaymentMethod, "CREDIT", StringComparison.OrdinalIgnoreCase)
                || string.Equals(request.PreferredPaymentMethod, "DEBT", StringComparison.OrdinalIgnoreCase)
                || string.Equals(request.PreferredPaymentMethod, "B2B_CREDIT", StringComparison.OrdinalIgnoreCase);
            if (isCreditOrder)
            {
                if (!Guid.TryParse(request.CustomerRef, out var b2bCustomerId) || b2bCustomerId == Guid.Empty)
                    throw new BusinessException("Đơn công nợ phải có mã khách hàng hợp lệ để kiểm tra hạn mức.");
                var projectedOrderTotal = computedLines.Where(l => !l.IsBuyback).Sum(l => l.NetLineTotal) + Math.Max(0m, request.ShippingFee);
                await EnforceB2bCreditLimitAsync(request.OrganizationId, b2bCustomerId, projectedOrderTotal);
            }

            var saga = ERP.BuildingBlocks.Messaging.OrderSagaStateMachine.Start(request.OrganizationId, "CREATE_ORDER", orderNo);
            await TryPersistSagaAsync(() => _repo.SagaStartAsync(saga.SagaId, request.OrganizationId, "CREATE_ORDER", orderNo));
            saga.Advance("RESERVE_INVENTORY");
            await TryPersistSagaAsync(() => _repo.SagaAdvanceAsync(saga.SagaId, "RESERVE_INVENTORY"));
            try
            {
                // GAP-P02: Chẩn bị trước toàn bộ dòng bán cần giữ chỗ và gọi 1 lần duy nhất /api/InventoryBalance/reserve-bulk (sắp xếp xác định chống Deadlock)
                var pendingBulkReserves = new List<(ComputedOrderLine Line, Guid MsgId, decimal ReserveQty, decimal BaseQty, decimal ConvFactor)>();
                foreach (var line in computedLines)
                {
                    var convFactor = line.Raw.ConversionFactorSnapshot > 0 ? line.Raw.ConversionFactorSnapshot : 1m;
                    var baseQty = line.Raw.BaseQtySnapshot.HasValue && line.Raw.BaseQtySnapshot.Value > 0
                        ? line.Raw.BaseQtySnapshot.Value
                        : Math.Round(line.Raw.Qty * convFactor, 6, MidpointRounding.AwayFromZero);

                    if (isWebDeferred)
                    {
                        preparedLines.Add((line, null, null, baseQty));
                        continue;
                    }

                    if (line.IsBuyback)
                    {
                        var buybackUnitCost = line.Raw.UnitCostSnapshot ?? line.Raw.UnitPrice;
                        preparedLines.Add((line, null, buybackUnitCost, baseQty));
                        continue;
                    }

                    var reserveQty = Math.Round(baseQty, 3, MidpointRounding.AwayFromZero);
                    if (reserveQty <= 0) reserveQty = line.Raw.Qty;
                    var msgId = Guid.NewGuid();
                    pendingBulkReserves.Add((line, msgId, reserveQty, baseQty, convFactor));
                }

                if (pendingBulkReserves.Count > 0)
                {
                    var bulkPayloads = pendingBulkReserves.Select(x => new BulkReserveLinePayload(
                        x.MsgId, x.Line.WarehouseRef, x.Line.LineNumber, x.Line.Raw.VariantRef, x.Line.Raw.SkuCode, x.ReserveQty)).ToList();
                    await ExecuteBulkReserveAsync(inventoryClient, saga.SagaId, orderNo, bulkPayloads);

                    foreach (var item in pendingBulkReserves)
                    {
                        reservedSuccess.Add((item.Line, item.MsgId, item.ReserveQty));

                        var (serverUnitCost, serverMinSellingPrice) = await ResolveServerSideLineCostAndFloorAsync(
                            invInternalClient,
                            request.OrganizationId,
                            request.BranchCode,
                            request.Channel,
                            item.Line.WarehouseRef,
                            item.Line.Raw.VariantRef,
                            tenantPricingPolicy.CostingMethod,
                            item.ConvFactor);

                        decimal? capturedUnitCost = serverUnitCost ?? item.Line.Raw.UnitCostSnapshot;

                        var guard = CostLayerPricingEngine.EvaluateMarginGuard(
                            unitPrice: item.Line.Raw.UnitPrice,
                            qty: item.Line.Raw.Qty,
                            lineDiscount: item.Line.Raw.LineDiscount,
                            allocatedOrderDiscount: item.Line.AllocatedOrderDiscount,
                            estimatedUnitCost: capturedUnitCost,
                            minSellingPrice: serverMinSellingPrice,
                            policy: tenantPricingPolicy.BelowCostPolicy,
                            hasOverridePermission: hasBelowCostOverride,
                            belowCostReason: request.BelowCostReason,
                            revealCostInMessage: canViewCost);

                        if (!guard.Allowed)
                        {
                            throw new BusinessException(guard.Message ?? "Giá bán vi phạm chính sách biên lợi nhuận.", guard.ErrorCode ?? ErrorCodes.ValidationError);
                        }

                        preparedLines.Add((item.Line, item.MsgId, capturedUnitCost, item.BaseQty));
                    }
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
                    expiresAtUtc, preparedLines, initialStatus);

                if (reservedSuccess.Count > 0)
                {
                    saga.Advance("COMMIT_RESERVATION_LEASE");
                    await TryPersistSagaAsync(() => _repo.SagaAdvanceAsync(saga.SagaId, "COMMIT_RESERVATION_LEASE"));
                    try
                    {
                        await invInternalClient.PostAsJsonAsync("/api/InventoryBalance/reservations/commit", new
                        {
                            organizationId = request.OrganizationId,
                            sagaId = saga.SagaId,
                            orderId
                        });
                    }
                    catch (Exception commitEx)
                    {
                        _logger?.LogWarning(commitEx, "Không thể commit reservation lease cho SagaId={SagaId} OrderId={OrderId}", saga.SagaId, orderId);
                    }
                }
                saga.Complete();
                await TryPersistSagaAsync(() => _repo.SagaCompleteAsync(saga.SagaId, "COMPLETED"));

                // DEF-V17-010: Ghi nhận nguyên tử lượt dùng khuyến mãi vào ord.PromotionUsages & tăng UsedCount (có UPDLOCK chống race condition)
                if (_v17Repo != null && appliedPromotion is { IsValid: true, PromotionId: not null })
                {
                    await _v17Repo.RecordPromotionUsageAsync(
                        appliedPromotion.PromotionId.Value,
                        request.OrganizationId,
                        orderId,
                        request.CustomerRef,
                        appliedPromotion.DiscountAmount + appliedPromotion.ShippingDiscount);
                }

                // V17.0: Lưu RiskScore / Quarantine metadata nếu có (chống Queue Poisoning)
                if (_v17Repo != null && (abuseDecision != null || isWebDeferred))
                {
                    try
                    {
                        var riskScore = abuseDecision?.RiskScore ?? 0;
                        var quarantineStatus = abuseDecision?.RequireQuarantine == true ? "SUSPECT" : "NORMAL";
                        var flagsJson = abuseDecision != null && abuseDecision.RiskFlags.Count > 0
                            ? JsonSerializer.Serialize(abuseDecision.RiskFlags)
                            : null;
                        await _v17Repo.ApplyRiskMetadataAsync(
                            orderId,
                            riskScore,
                            flagsJson,
                            AntiAbuseGuardEngine.ComputeStableHash(clientIp),
                            AntiAbuseGuardEngine.ComputeStableHash(deviceFingerprint),
                            quarantineStatus,
                            expiresAtUtc);
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogWarning(ex, "Không thể lưu Anti-Abuse RiskMetadata cho đơn {OrderNo}", orderNo);
                    }
                }

                // Với các dòng thu mua (BUYBACK / TRADE_IN), nhập tồn kho ngay với giá vốn = BuyPrice
                if (!isWebDeferred)
                {
                    foreach (var (line, _, unitCostSnapshot, baseQtySnapshot) in preparedLines.Where(x => x.Line.IsBuyback))
                    {
                        var buybackPayload = new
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
                        };
                        try
                        {
                            using var bbRes = await invInternalClient.PostAsJsonAsync("/api/InventoryBalance/buyback-receive", buybackPayload);
                            if (!bbRes.IsSuccessStatusCode)
                            {
                                _logger?.LogError("Buyback-receive thất bại HTTP {Status} cho đơn {OrderNo} SKU {Sku}. Đẩy Outbox đối soát.", (int)bbRes.StatusCode, orderNo, line.Raw.SkuCode);
                                await TryEnqueueCompensationOutboxAsync("SalesOrder", orderId, "BuybackReceiveFailed", buybackPayload);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogError(ex, "Buyback-receive ném ngoại lệ cho đơn {OrderNo} SKU {Sku}. Đẩy Outbox đối soát.", orderNo, line.Raw.SkuCode);
                            await TryEnqueueCompensationOutboxAsync("SalesOrder", orderId, "BuybackReceiveFailed", buybackPayload);
                        }
                    }
                }

                return (new
                {
                    orderId,
                    orderNo,
                    transactionType,
                    channel = request.Channel,
                    branchCode = request.BranchCode,
                    preferredPaymentMethod = request.PreferredPaymentMethod,
                    grandTotal,
                    buybackTotal,
                    netSettlementAmount,
                    orderDiscountAllocated = orderDiscountTotal,
                    taxAmount = taxTotal,
                    expiresAtUtc,
                    status = initialStatus
                }, isWebDeferred
                    ? "Đã tiếp nhận yêu cầu đặt hàng thành công. Cửa hàng sẽ liên hệ xác nhận trước khi xử lý."
                    : transactionType == "BUYBACK"
                        ? "Chốt phiếu thu mua theo BuyPrice thành công."
                        : transactionType == "TRADE_IN"
                            ? "Chốt giao dịch thu đổi (bán mới & thu mua cũ) thành công."
                            : "Tạo đơn hàng V2 và giữ chỗ tồn kho thành công.");
            }
            catch (SqlException ex)
            {
                await TryPersistSagaAsync(() => _repo.SagaMarkCompensatingAsync(saga.SagaId, ex.Message));
                await ReleaseReservedLinesAsync(inventoryClient, orderNo, reservedSuccess);
                await TryPersistSagaAsync(() => _repo.SagaCompleteAsync(saga.SagaId, "ABORTED", ex.Message));
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                await TryPersistSagaAsync(() => _repo.SagaMarkCompensatingAsync(saga.SagaId, ex.Message));
                await ReleaseReservedLinesAsync(inventoryClient, orderNo, reservedSuccess);
                await TryPersistSagaAsync(() => _repo.SagaCompleteAsync(saga.SagaId, "ABORTED", ex.Message));
                _logger?.LogError(ex, "Lỗi kết nối InventoryService khi tạo đơn {OrderNo}", orderNo);
                throw new ServiceUnavailableException("Dịch vụ Tồn kho tạm thời không phản hồi khi giữ chỗ đơn hàng. Vui lòng thử lại.", ex);
            }
            catch (Exception ex)
            {
                await TryPersistSagaAsync(() => _repo.SagaMarkCompensatingAsync(saga.SagaId, ex.Message));
                await ReleaseReservedLinesAsync(inventoryClient, orderNo, reservedSuccess);
                await TryPersistSagaAsync(() => _repo.SagaCompleteAsync(saga.SagaId, "ABORTED", ex.Message));
                throw;
            }
        }

        private async Task TryPersistSagaAsync(Func<Task> action)
        {
            try { await action(); }
            catch (Exception ex) { _logger?.LogDebug(ex, "Saga state persistence skipped."); }
        }

        private async Task EnforceB2bCreditLimitAsync(Guid organizationId, Guid customerId, decimal newOrderTotal)
        {
            try
            {
            var crmClient = _httpFactory.CreateClient("CrmInternalApi");
            using var req = new HttpRequestMessage(HttpMethod.Get, $"/api/customers/internal/{customerId}/credit-check?orderTotal={newOrderTotal.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            req.Headers.TryAddWithoutValidation("X-Organization-Id", organizationId.ToString());
            using var res = await crmClient.SendAsync(req);
            if (!res.IsSuccessStatusCode)
                throw new ServiceUnavailableException("Không xác minh được hạn mức từ CRM; đơn công nợ chưa được phép giữ kho.");

            var json = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new ServiceUnavailableException("Phản hồi kiểm tra hạn mức CRM không hợp lệ.");
            var root = doc.RootElement.TryGetProperty("data", out var dataEl) ? dataEl : doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !(root.TryGetProperty("CreditLimit", out var cl) || root.TryGetProperty("creditLimit", out cl))
                || cl.ValueKind != JsonValueKind.Number || !cl.TryGetDecimal(out var creditLimit)
                || !(root.TryGetProperty("OpenDebt", out var od) || root.TryGetProperty("openDebt", out od))
                || od.ValueKind != JsonValueKind.Number || !od.TryGetDecimal(out var openDebt)
                || !(root.TryGetProperty("IsCreditFrozen", out var fr) || root.TryGetProperty("isCreditFrozen", out fr))
                || fr.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                throw new ServiceUnavailableException("CRM chưa trả đủ dữ liệu để kiểm tra hạn mức công nợ.");
            bool isFrozen = fr.GetBoolean();
            EnsureCreditLimitAllowed(creditLimit, openDebt, newOrderTotal, isFrozen);
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or HttpRequestException or TaskCanceledException)
            {
                throw new ServiceUnavailableException("Không thể xác minh hạn mức CRM; vui lòng thử lại khi dịch vụ khả dụng.", ex);
            }
        }

        public async Task<object> ConfirmAsync(Guid orderId, ConfirmOrderRequest request, string confirmedBy)
        {
            var (order, orderLines) = await _repo.GetForShipAsync(orderId);
            if (order == null)
                throw new NotFoundException($"Không tìm thấy đơn hàng {orderId}.");

            string currentStatus = order.OrderStatus;
            if (!string.Equals(currentStatus, "PENDING_CONFIRMATION", StringComparison.OrdinalIgnoreCase))
                throw new ConflictException($"Chỉ có thể xác nhận đơn hàng đang ở trạng thái PENDING_CONFIRMATION (hiện tại: '{currentStatus}').");

            var orderDict = order as IDictionary<string, object>;
            Guid orgId = orderDict != null && orderDict.TryGetValue("OrganizationId", out var oOrg) && oOrg is Guid gOrg ? gOrg : Guid.Empty;
            string? branchCode = orderDict != null && orderDict.TryGetValue("BranchCode", out var oBr) ? oBr?.ToString() : null;
            string orderNo = (string)order.OrderNo;
            string effectiveWh = !string.IsNullOrWhiteSpace(request.WarehouseRef)
                ? request.WarehouseRef.Trim()
                : (string)order.WarehouseRef;

            var invInternalClient = CreateInternalInventoryClient(orgId, branchCode);
            var tenantPricingPolicy = await ResolveTenantPricingPolicyAsync(orgId, branchCode);

            var sortedLines = orderLines
                .OrderBy(l => effectiveWh, StringComparer.OrdinalIgnoreCase)
                .ThenBy(l => (Guid)l.VariantRef)
                .ToList();

            var reserveTable = new DataTable();
            reserveTable.Columns.Add("OrderLineId", typeof(Guid));
            reserveTable.Columns.Add("WarehouseRef", typeof(string));
            reserveTable.Columns.Add("ReserveMessageId", typeof(Guid));
            reserveTable.Columns.Add("UnitCostSnapshot", typeof(decimal));

            var reservedConfirm = new List<(string WarehouseRef, int LineNumber, Guid VariantRef, decimal Qty)>();
            try
            {
                foreach (var ln in sortedLines)
                {
                    var lnDict = ln as IDictionary<string, object>;
                    var lineType = lnDict != null && lnDict.TryGetValue("LineType", out var ltVal) ? ltVal?.ToString() : "SALE";
                    if (string.Equals(lineType, "BUYBACK", StringComparison.OrdinalIgnoreCase))
                        continue;

                    decimal convFactor = lnDict != null && lnDict.TryGetValue("ConversionFactorSnapshot", out var cfVal) && cfVal != null && cfVal != DBNull.Value
                        ? Convert.ToDecimal(cfVal) : 1m;
                    if (convFactor <= 0m) convFactor = 1m;
                    decimal qty = Convert.ToDecimal(ln.Qty);
                    decimal reserveQty = Math.Round(qty * convFactor, 3, MidpointRounding.AwayFromZero);
                    if (reserveQty <= 0m) reserveQty = qty;

                    var msgId = Guid.NewGuid();
                    var res = await invInternalClient.PostAsJsonAsync("/api/InventoryBalance/reserve", new
                    {
                        messageId = msgId,
                        refNo = orderNo,
                        warehouseRef = effectiveWh,
                        refLine = (int)ln.LineNumber,
                        variantRef = (Guid)ln.VariantRef,
                        skuCode = (string)ln.SkuCode,
                        qty = reserveQty
                    });

                    if (!res.IsSuccessStatusCode)
                    {
                        var body = await res.Content.ReadAsStringAsync();
                        throw new BusinessException($"Không thể giữ chỗ SKU {ln.SkuCode} tại kho {effectiveWh}: {body}", ErrorCodes.NotEnoughStock);
                    }

                    reservedConfirm.Add((effectiveWh, (int)ln.LineNumber, (Guid)ln.VariantRef, reserveQty));

                    decimal? serverUnitCost = null;
                    try
                    {
                        var (estCost, _) = await ResolveServerSideLineCostAndFloorAsync(
                            invInternalClient, orgId, branchCode, "WEB", effectiveWh, (Guid)ln.VariantRef, tenantPricingPolicy.CostingMethod, convFactor);
                        serverUnitCost = estCost;
                    }
                    catch { /* Best-effort cost snapshot */ }

                    reserveTable.Rows.Add(
                        (Guid)ln.OrderLineId,
                        effectiveWh,
                        msgId,
                        serverUnitCost.HasValue ? serverUnitCost.Value : DBNull.Value);
                }

                var updated = await _repo.ConfirmAsync(orderId, request, string.IsNullOrWhiteSpace(confirmedBy) ? "admin" : confirmedBy, reserveTable);
                return updated;
            }
            catch (SqlException ex)
            {
                await ReleaseConfirmedLinesAsync(invInternalClient, orderNo, reservedConfirm);
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                await ReleaseConfirmedLinesAsync(invInternalClient, orderNo, reservedConfirm);
                _logger?.LogError(ex, "Lỗi kết nối InventoryService khi xác nhận đơn {OrderNo}", orderNo);
                throw new ServiceUnavailableException("Dịch vụ Tồn kho tạm thời không phản hồi khi xác nhận đơn hàng. Vui lòng thử lại.", ex);
            }
            catch
            {
                await ReleaseConfirmedLinesAsync(invInternalClient, orderNo, reservedConfirm);
                throw;
            }
        }

        public async Task<object> CompleteAsync(Guid orderId, CompleteOrderRequest request, string actor)
        {
            try
            {
                return await _repo.CompleteAsync(
                    orderId,
                    string.IsNullOrWhiteSpace(actor) ? (request.Actor ?? "admin") : actor,
                    request.Note);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        private async Task ReleaseConfirmedLinesAsync(
            HttpClient inventoryClient,
            string orderNo,
            List<(string WarehouseRef, int LineNumber, Guid VariantRef, decimal Qty)> reservedLines)
        {
            foreach (var item in reservedLines)
            {
                var payload = new
                {
                    messageId = Guid.NewGuid(),
                    refNo = orderNo,
                    warehouseRef = item.WarehouseRef,
                    refLine = item.LineNumber,
                    variantRef = item.VariantRef,
                    qty = item.Qty
                };
                try
                {
                    using var res = await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/release", payload);
                    if (!res.IsSuccessStatusCode)
                    {
                        _logger?.LogError("Hoàn tác release thất bại HTTP {Status} cho đơn {OrderNo} line {Line}", (int)res.StatusCode, orderNo, item.LineNumber);
                        await TryEnqueueCompensationOutboxAsync("SalesOrder", Guid.Empty, "SagaReleaseFailed", payload);
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Hoàn tác release ném ngoại lệ cho đơn {OrderNo} line {Line}", orderNo, item.LineNumber);
                    await TryEnqueueCompensationOutboxAsync("SalesOrder", Guid.Empty, "SagaReleaseFailed", payload);
                }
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

            // ERP-SPEC-004: Đơn PENDING_CONFIRMATION chưa giữ tồn kho nên KHÔNG gọi Saga Release
            if (!OrderDomainRules.RequiresInventoryReleaseOnCancel(currentStatus))
            {
                return new { orderId, status = "CANCELLED", inventoryReleased = false };
            }

            var inventoryClient = _httpFactory.CreateClient("InventoryApi");
            var releaseFailures = new List<string>();
            foreach (var line in lines)
            {
                decimal remainingToRelease = (decimal)line.Qty - (decimal)line.ShippedQty - (decimal)line.CancelledQty;
                if (remainingToRelease <= 0) continue;

                var lineDict = line as IDictionary<string, object>;
                decimal convFactor = lineDict != null
                    && lineDict.TryGetValue("ConversionFactorSnapshot", out var cfObj)
                    && cfObj != null
                    && decimal.TryParse(cfObj.ToString(), out var cfVal)
                    && cfVal > 0m
                    ? cfVal
                    : 1m;
                decimal releaseBaseQty = Math.Round(remainingToRelease * convFactor, 3, MidpointRounding.AwayFromZero);
                if (releaseBaseQty <= 0m) releaseBaseQty = remainingToRelease;

                var releasePayload = new
                {
                    messageId = Guid.NewGuid(),
                    refNo = (string)order.OrderNo,
                    warehouseRef = (string)line.WarehouseRef,
                    refLine = (int)line.LineNumber,
                    variantRef = (Guid)line.VariantRef,
                    qty = releaseBaseQty
                };

                try
                {
                    using var releaseRes = await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/release", releasePayload);
                    if (!releaseRes.IsSuccessStatusCode)
                    {
                        releaseFailures.Add($"Line {(int)line.LineNumber} (HTTP {(int)releaseRes.StatusCode})");
                        _logger?.LogError("Nhả tồn kho khi hủy đơn {OrderNo} dòng {Line} trả HTTP {Status}", (string)order.OrderNo, (int)line.LineNumber, (int)releaseRes.StatusCode);
                        await TryEnqueueCompensationOutboxAsync("SalesOrder", orderId, "InventoryReleaseRetry", releasePayload);
                    }
                }
                catch (Exception ex)
                {
                    releaseFailures.Add($"Line {(int)line.LineNumber} ({ex.GetType().Name})");
                    _logger?.LogError(ex, "Nhả tồn kho khi hủy đơn {OrderNo} dòng {Line} gặp ngoại lệ", (string)order.OrderNo, (int)line.LineNumber);
                    await TryEnqueueCompensationOutboxAsync("SalesOrder", orderId, "InventoryReleaseRetry", releasePayload);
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

        public Task<object> ShipAsync(Guid orderId, ShipOrderRequest request) =>
            ShipAsync(orderId, request, emitAccountingShippedEvent: true);

        public async Task<object> ShipAsync(Guid orderId, ShipOrderRequest request, bool emitAccountingShippedEvent)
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
            var orderHeaderDict = order as IDictionary<string, object>;
            Guid? shipOrgId = orderHeaderDict != null && orderHeaderDict.TryGetValue("OrganizationId", out var shOrg) && shOrg is Guid gShOrg ? gShOrg : null;
            var inventoryClient = CreateInternalInventoryClient(shipOrgId);

            var shipLinesTable = new DataTable();
            shipLinesTable.Columns.Add("ShipmentLineId", typeof(Guid));
            shipLinesTable.Columns.Add("OrderLineId", typeof(Guid));
            shipLinesTable.Columns.Add("VariantRef", typeof(Guid));
            shipLinesTable.Columns.Add("SkuCode", typeof(string));
            shipLinesTable.Columns.Add("ShippedQty", typeof(decimal));
            shipLinesTable.Columns.Add("IssueMessageId", typeof(Guid));

            var issuedSuccess = new List<(ShipOrderLineRequest ShipLine, dynamic OrdLine, Guid IssueMsgId, Guid ShipmentLineId, decimal BaseQtyIssued, decimal TotalCost, decimal UnitCostPerSaleUnit, string CostMethod, string? AllocationsJson)>();
            try
            {
                foreach (var (shipLine, ordLine) in plannedLines)
                {
                    var ordDict = ordLine as IDictionary<string, object>;
                    decimal convFactor = ordDict != null && ordDict.TryGetValue("ConversionFactorSnapshot", out var cfVal) && cfVal != null && cfVal != DBNull.Value
                        ? Convert.ToDecimal(cfVal) : 1m;
                    if (convFactor <= 0m) convFactor = 1m;
                    var issueBaseQty = Math.Round(shipLine.ShipQty * convFactor, 3, MidpointRounding.AwayFromZero);
                    if (issueBaseQty <= 0m) issueBaseQty = shipLine.ShipQty;

                    var issueMsgId = Guid.NewGuid();
                    var issuePayload = BuildIssueRequestPayload(
                        issueMsgId,
                        (string)order.OrderNo,
                        (string)ordLine.WarehouseRef,
                        (int)ordLine.LineNumber,
                        (Guid)ordLine.VariantRef,
                        issueBaseQty,
                        request.CostingMethodOverride,
                        shipLine);
                    var res = await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/issue", new
                    {
                        messageId = issuePayload.MessageId,
                        refNo = issuePayload.RefNo,
                        warehouseRef = issuePayload.WarehouseRef,
                        refLine = issuePayload.RefLine,
                        variantRef = issuePayload.VariantRef,
                        qty = issuePayload.Qty,
                        costingMethodOverride = issuePayload.CostingMethodOverride,
                        serialNo = issuePayload.SerialNo,
                        lotNumber = issuePayload.LotNumber,
                        consumeReservation = issuePayload.ConsumeReservation
                    });

                    if (!res.IsSuccessStatusCode)
                        throw new BusinessException($"Xuất kho thất bại cho SKU {ordLine.SkuCode}.", ErrorCodes.NotEnoughStock);

                    decimal exactTotalCost = 0m;
                    string costMethod = "FIFO";
                    string? allocJson = null;
                    try
                    {
                        var issueDoc = await res.Content.ReadFromJsonAsync<JsonElement>();
                        if (issueDoc.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Object)
                        {
                            if (dataEl.TryGetProperty("totalCost", out var tcEl) && tcEl.TryGetDecimal(out var tc))
                                exactTotalCost = tc;
                            if (dataEl.TryGetProperty("costingMethodUsed", out var cmEl) && cmEl.ValueKind == JsonValueKind.String)
                                costMethod = cmEl.GetString() ?? "FIFO";
                            if (dataEl.TryGetProperty("allocations", out var alEl) && alEl.ValueKind == JsonValueKind.Array)
                                allocJson = alEl.GetRawText();
                        }
                    }
                    catch { /* Fallback best-effort if older InventoryService responds without payload */ }

                    var unitCostPerSaleUnit = shipLine.ShipQty > 0
                        ? Math.Round(exactTotalCost / shipLine.ShipQty, 4, MidpointRounding.AwayFromZero)
                        : 0m;

                    var shipmentLineId = Guid.NewGuid();
                    issuedSuccess.Add((shipLine, ordLine, issueMsgId, shipmentLineId, issueBaseQty, exactTotalCost, unitCostPerSaleUnit, costMethod, allocJson));
                    shipLinesTable.Rows.Add(
                        shipmentLineId,
                        shipLine.OrderLineId,
                        (Guid)ordLine.VariantRef,
                        (string)ordLine.SkuCode,
                        shipLine.ShipQty,
                        issueMsgId);
                }

                var nextStatus = await _repo.CreateShipmentAsync(shipmentId, shipmentNo, orderId, currentStatus, request, shipLinesTable);

                decimal shipmentTotalCogs = 0m;
                foreach (var item in issuedSuccess)
                {
                    shipmentTotalCogs += item.TotalCost;
                    try
                    {
                        await _repo.SetShipmentLineCostAsync(
                            item.ShipmentLineId,
                            item.ShipLine.OrderLineId,
                            item.UnitCostPerSaleUnit,
                            item.TotalCost,
                            item.CostMethod,
                            item.AllocationsJson);
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "Không thể cập nhật UnitCostSnapshot cho ShipmentLine {ShipmentLineId} (Order {OrderNo})", item.ShipmentLineId, (string)order.OrderNo);
                    }
                }

                // V7.0 + DEF-V17-006 (VAS 14): Phát sự kiện OrderShipped kèm thông tin doanh thu đơn hàng để AccountingService
                // vừa ghi Nợ 632 / Có 156 vừa kết chuyển tiền ứng trước Nợ 1311 / Có 511 + Có 3331 khi giao hàng!
                if (emitAccountingShippedEvent && (shipmentTotalCogs > 0m || string.Equals(nextStatus, "SHIPPED", StringComparison.OrdinalIgnoreCase)))
                {
                    try
                    {
                        var orderDict = order as IDictionary<string, object>;
                        Guid orgIdVal = orderDict != null && orderDict.TryGetValue("OrganizationId", out var oOrg) && oOrg is Guid gOrg
                            ? gOrg : Guid.Empty;
                        decimal orderGrandTotal = orderDict != null && orderDict.TryGetValue("GrandTotal", out var oGt) && oGt != null
                            ? Convert.ToDecimal(oGt) : 0m;
                        decimal orderTaxAmount = orderDict != null && orderDict.TryGetValue("TaxAmount", out var oTax) && oTax != null
                            ? Convert.ToDecimal(oTax) : 0m;
                        decimal orderPaidAmount = orderDict != null && orderDict.TryGetValue("PaidAmount", out var oPaid) && oPaid != null
                            ? Convert.ToDecimal(oPaid) : 0m;
                        var evtId = Guid.NewGuid();
                        var payload = JsonSerializer.Serialize(new
                        {
                            messageId = evtId,
                            organizationId = orgIdVal,
                            orderNo = (string)order.OrderNo,
                            shipmentNo,
                            cogsAmount = shipmentTotalCogs,
                            orderGrandTotal,
                            orderTaxAmount,
                            orderPaidAmount,
                            isFinalShipment = string.Equals(nextStatus, "SHIPPED", StringComparison.OrdinalIgnoreCase)
                        });
                        await _repo.EnqueueOutboxEventAsync(evtId, "Shipment", shipmentId, "OrderShipped", payload);
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "Không thể enqueue Outbox OrderShipped cho Shipment {ShipmentNo} (Order {OrderNo})", shipmentNo, (string)order.OrderNo);
                    }
                }

                return new { shipmentId, shipmentNo, orderStatus = nextStatus, totalCogs = shipmentTotalCogs };
            }
            catch (SqlException ex)
            {
                await CompensateIssuedLinesAsync(inventoryClient, (string)order.OrderNo, issuedSuccess);
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                await CompensateIssuedLinesAsync(inventoryClient, (string)order.OrderNo, issuedSuccess);
                _logger?.LogError(ex, "Lỗi kết nối InventoryService khi xuất kho đơn {OrderNo}", (string)order.OrderNo);
                throw new ServiceUnavailableException("Dịch vụ Tồn kho tạm thời không phản hồi khi xuất kho. Vui lòng thử lại.", ex);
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

                // V7.0 + DEF-V7-003 + DEF-V7-005: Nhập hoàn tồn kho bằng Internal System Token & tính đủ NetReturn/VAT/ReturnedCogs cho phiếu trả hỗn hợp
                int restockedCount = 0;
                var accountingInputs = new List<ReturnAccountingLineInput>();

                if (order != null && orderLines.Count > 0)
                {
                    var lineMap = orderLines.ToDictionary(x => (Guid)x.OrderLineId, x => x);
                    var ordHeaderDict = order as IDictionary<string, object>;
                    Guid? retOrgId = ordHeaderDict != null && ordHeaderDict.TryGetValue("OrganizationId", out var rOrg) && rOrg is Guid gRetOrg ? gRetOrg : null;
                    var invInternalClient = CreateInternalInventoryClient(retOrgId);

                    foreach (var rLine in request.Lines)
                    {
                        if (!lineMap.TryGetValue(rLine.OrderLineId, out var ordLine)) continue;
                        var ordDict = ordLine as IDictionary<string, object>;
                        var restockType = string.IsNullOrWhiteSpace(rLine.RestockType) ? "SELLABLE" : rLine.RestockType.Trim().ToUpperInvariant();

                        decimal ordQty = Convert.ToDecimal(ordLine.Qty);
                        decimal lineTotal = ordDict != null && ordDict.TryGetValue("LineTotal", out var ltVal) && ltVal != null ? Convert.ToDecimal(ltVal) : 0m;
                        decimal lineTax = ordDict != null && ordDict.TryGetValue("TaxAmount", out var txVal) && txVal != null ? Convert.ToDecimal(txVal) : 0m;
                        decimal convFactor = ordDict != null && ordDict.TryGetValue("ConversionFactorSnapshot", out var cfVal) && cfVal != null && cfVal != DBNull.Value
                            ? Convert.ToDecimal(cfVal) : 1m;
                        if (convFactor <= 0m) convFactor = 1m;
                        decimal? origUnitCostPerSaleUnit = ordDict != null && ordDict.TryGetValue("UnitCostSnapshot", out var ucVal) && ucVal != null && ucVal != DBNull.Value
                            ? Convert.ToDecimal(ucVal) : (decimal?)null;

                        accountingInputs.Add(new ReturnAccountingLineInput(
                            lineTotal, lineTax, ordQty, rLine.ReturnQty, origUnitCostPerSaleUnit, restockType));

                        var baseRestockQty = Math.Round(rLine.ReturnQty * convFactor, 3, MidpointRounding.AwayFromZero);
                        var baseOrigUnitCost = origUnitCostPerSaleUnit.HasValue
                            ? Math.Round(origUnitCostPerSaleUnit.Value / convFactor, 4, MidpointRounding.AwayFromZero)
                            : (decimal?)null;

                        try
                        {
                            var restockRes = await invInternalClient.PostAsJsonAsync("/api/InventoryBalance/restock", new
                            {
                                refNo = returnNo,
                                warehouseRef = (string)ordLine.WarehouseRef,
                                variantRef = (Guid)ordLine.VariantRef,
                                qty = baseRestockQty > 0m ? baseRestockQty : rLine.ReturnQty,
                                restockType,
                                originalUnitCost = baseOrigUnitCost,
                                reason = $"Nhập hoàn kho từ phiếu trả hàng {returnNo}"
                            });
                            if (restockRes.IsSuccessStatusCode) restockedCount++;
                            else _logger?.LogError("Restock trả hàng {ReturnNo} thất bại HTTP {Status}", returnNo, (int)restockRes.StatusCode);
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogError(ex, "Lỗi gọi InventoryService restock cho phiếu trả hàng {ReturnNo}", returnNo);
                        }
                    }
                }

                var accSummary = ComputeReturnAccountingSummary(accountingInputs);
                decimal netReturnRevenue = accSummary.NetReturnRevenue;
                decimal returnTaxAmount = accSummary.ReturnTaxAmount;
                decimal returnedCogsAmount = accSummary.ReturnedCogsAmount;
                string dominantRestockType = accSummary.RestockTypeSummary;

                // V7.0: Enqueue OrderReturned đầy đủ NetReturnRevenue + ReturnTaxAmount + ReturnedCogsAmount (đảo Nợ 156 / Có 632)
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

                    Guid? ecoIdVal = orderDict != null && orderDict.TryGetValue("EcosystemId", out var oEco) && oEco is Guid gEco && gEco != Guid.Empty
                        ? gEco
                        : null;

                    var payload = JsonSerializer.Serialize(new
                    {
                        messageId = evtId,
                        returnNo,
                        orderNo = orderNoVal,
                        organizationId = orgIdVal,
                        organizationCode = "STORE",
                        ecosystemId = ecoIdVal ?? Guid.Parse("79000000-0000-0000-0000-000000000001"),
                        customerIdentityRef = custRefVal,
                        refundAmount = totalRefund,
                        netReturnRevenue = netReturnRevenue > 0 ? netReturnRevenue : totalRefund - returnTaxAmount,
                        returnTaxAmount,
                        returnedCogsAmount,
                        restockType = dominantRestockType,
                        refundMethod = "BANK_TRANSFER"
                    });
                    await _repo.EnqueueOutboxEventAsync(evtId, "SalesReturn", returnId, "OrderReturned", payload);
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Không thể enqueue Outbox OrderReturned cho phiếu trả hàng {ReturnNo}", returnNo);
                }

                return new { returnId, returnNo, refundAmount = totalRefund, netReturnRevenue, returnTaxAmount, returnedCogsAmount, inventoryRestockedLines = restockedCount };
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

        public Task<object> GetDashboardOverviewAsync(
            Guid? organizationId,
            DateTime? fromUtc,
            DateTime? toUtc,
            string? warehouseRef,
            string? channel) =>
            _repo.GetDashboardSalesOverviewAsync(organizationId, fromUtc, toUtc, warehouseRef, channel);

        public Task<object> GetDailyClosingReportAsync(Guid? organizationId, DateTime? reportDate = null) =>
            _repo.GetDailyClosingReportAsync(organizationId, reportDate);

        private async Task TryEnqueueCompensationOutboxAsync(string aggregateType, Guid aggregateId, string eventName, object payloadObj)
        {
            try
            {
                var evtId = Guid.NewGuid();
                await _repo.EnqueueOutboxEventAsync(evtId, aggregateType, aggregateId, eventName, JsonSerializer.Serialize(payloadObj));
            }
            catch (Exception ex)
            {
                _logger?.LogCritical(ex, "Không thể ghi sự kiện bù trừ {EventName} vào Outbox cho {AggregateType}/{AggregateId}", eventName, aggregateType, aggregateId);
            }
        }

        private async Task CompensateIssuedLinesAsync(
            HttpClient inventoryClient,
            string orderNo,
            List<(ShipOrderLineRequest ShipLine, dynamic OrdLine, Guid IssueMsgId, Guid ShipmentLineId, decimal BaseQtyIssued, decimal TotalCost, decimal UnitCostPerSaleUnit, string CostMethod, string? AllocationsJson)> issuedSuccess)
        {
            foreach (var item in issuedSuccess)
            {
                var baseUnitCost = item.BaseQtyIssued > 0m
                    ? Math.Round(item.TotalCost / item.BaseQtyIssued, 4, MidpointRounding.AwayFromZero)
                    : (decimal?)null;
                var restockPayload = new
                {
                    refNo = $"COMP-{orderNo}",
                    warehouseRef = (string)item.OrdLine.WarehouseRef,
                    variantRef = (Guid)item.OrdLine.VariantRef,
                    qty = item.BaseQtyIssued > 0m ? item.BaseQtyIssued : item.ShipLine.ShipQty,
                    restockType = "SELLABLE",
                    originalUnitCost = baseUnitCost,
                    reason = $"Hoàn tác xuất kho do lỗi lưu Shipment của đơn {orderNo}"
                };
                try
                {
                    using var res = await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/restock", restockPayload);
                    if (!res.IsSuccessStatusCode)
                    {
                        _logger?.LogError("Hoàn tác xuất kho (restock) thất bại HTTP {Status} cho đơn {OrderNo}", (int)res.StatusCode, orderNo);
                        await TryEnqueueCompensationOutboxAsync("SalesOrder", Guid.Empty, "SagaRestockFailed", restockPayload);
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Hoàn tác xuất kho (restock) ném ngoại lệ cho đơn {OrderNo}", orderNo);
                    await TryEnqueueCompensationOutboxAsync("SalesOrder", Guid.Empty, "SagaRestockFailed", restockPayload);
                }
            }
        }

        private async Task ReleaseReservedLinesAsync(
            HttpClient inventoryClient,
            string orderNo,
            List<(ComputedOrderLine Line, Guid MsgId, decimal ReserveQty)> reservedSuccess)
        {
            foreach (var (line, _, reserveQty) in reservedSuccess)
            {
                var releasePayload = new
                {
                    messageId = Guid.NewGuid(),
                    refNo = orderNo,
                    warehouseRef = line.WarehouseRef,
                    refLine = line.LineNumber,
                    variantRef = line.Raw.VariantRef,
                    qty = reserveQty
                };
                try
                {
                    using var res = await inventoryClient.PostAsJsonAsync("/api/InventoryBalance/release", releasePayload);
                    if (!res.IsSuccessStatusCode)
                    {
                        _logger?.LogError("Hoàn tác giữ chỗ thất bại HTTP {Status} cho đơn {OrderNo} line {Line}", (int)res.StatusCode, orderNo, line.LineNumber);
                        await TryEnqueueCompensationOutboxAsync("SalesOrder", Guid.Empty, "SagaReleaseFailed", releasePayload);
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Hoàn tác giữ chỗ ném ngoại lệ cho đơn {OrderNo} line {Line}", orderNo, line.LineNumber);
                    await TryEnqueueCompensationOutboxAsync("SalesOrder", Guid.Empty, "SagaReleaseFailed", releasePayload);
                }
            }
        }
    }
}
