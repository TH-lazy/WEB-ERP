using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ERP.BuildingBlocks.Caching;

namespace ERP.BuildingBlocks.Security
{
    public sealed class AntiAbusePolicyOptions
    {
        public int MaxRegistrationsPerIpPerHour { get; set; } = 3;
        public int MaxPendingOrdersPerIpPerSku { get; set; } = 2;
        public int MaxPendingOrdersPerDevicePerSku { get; set; } = 2;
        public int MaxPendingOrdersPerPhonePerSku { get; set; } = 2;
        public int MaxPendingOrdersPerAddressPerSku { get; set; } = 3;
        public int MaxDistinctAccountsPerIpPerSkuWindow { get; set; } = 2;
        public decimal MaxQtyPerCustomerLowStock { get; set; } = 2m;
        public decimal LowStockThreshold { get; set; } = 20m;
        public int PenaltyCancelThresholdPerHour { get; set; } = 2;
        public int QuarantineRiskThreshold { get; set; } = 70;
    }

    public sealed record AntiAbuseDecision(
        bool Allowed,
        bool RequireQuarantine,
        bool RequirePayToLock,
        int RiskScore,
        string? ErrorCode,
        string? Reason,
        IReadOnlyList<string> RiskFlags);

    public sealed record OrderAbuseContext(
        Guid OrganizationId,
        string ClientIp,
        string? DeviceFingerprint,
        string? CustomerRef,
        string? CustomerPhone,
        string? ShippingAddress,
        string? Channel,
        string? PreferredPaymentMethod,
        IReadOnlyList<(Guid VariantRef, decimal Qty, decimal? AvailableStock)> Lines);

    /// <summary>
    /// Động cơ phòng thủ 6 lớp chống Sybil Account Flood, Inventory Hoarding (1 IP x 10 tài khoản spam đặt hết tồn kho),
    /// Queue Poisoning và Reservation Sniping (V17.0).
    /// </summary>
    public sealed class AntiAbuseGuardEngine
    {
        private readonly IAtomicCounterStore _counters;
        private readonly AntiAbusePolicyOptions _policy;

        public AntiAbuseGuardEngine(IAtomicCounterStore counters, AntiAbusePolicyOptions? policy = null)
        {
            _counters = counters;
            _policy = policy ?? new AntiAbusePolicyOptions();
        }

        public static string NormalizePhone(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return string.Empty;
            var digits = Regex.Replace(phone, @"[^\d]", string.Empty);
            if (digits.StartsWith("84") && digits.Length >= 10)
                digits = "0" + digits[2..];
            return digits;
        }

        public static string ComputeStableHash(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var normalized = Regex.Replace(value.Trim().ToLowerInvariant(), @"\s+", " ");
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
            return Convert.ToHexString(bytes)[..24];
        }

        /// <summary>
        /// Lớp 1: Chống 1 IP tạo hàng loạt tài khoản ảo (Sybil Registration).
        /// </summary>
        public async Task<AntiAbuseDecision> EvaluateRegistrationAsync(
            Guid organizationId,
            string? clientIp,
            string? phone,
            CancellationToken ct = default)
        {
            var flags = new List<string>();
            var ipHash = ComputeStableHash(string.IsNullOrWhiteSpace(clientIp) ? "unknown" : clientIp);
            var ipKey = $"abuse:reg:ip:{organizationId:N}:{ipHash}";
            var count = await _counters.IncrementAsync(ipKey, TimeSpan.FromHours(1), 1, ct);

            if (count > _policy.MaxRegistrationsPerIpPerHour)
            {
                flags.Add($"SYBIL_REG_IP_LIMIT:{count}/{_policy.MaxRegistrationsPerIpPerHour}");
                return new AntiAbuseDecision(
                    Allowed: false,
                    RequireQuarantine: false,
                    RequirePayToLock: false,
                    RiskScore: 95,
                    ErrorCode: "ERR_ABUSE_REGISTRATION_RATE_LIMIT",
                    Reason: "Phát hiện tạo quá nhiều tài khoản từ cùng một địa chỉ mạng trong thời gian ngắn. Vui lòng thử lại sau 1 giờ hoặc xác thực qua hotline.",
                    RiskFlags: flags);
            }

            if (count >= _policy.MaxRegistrationsPerIpPerHour)
                flags.Add("REG_NEAR_IP_THRESHOLD");

            return new AntiAbuseDecision(true, false, false, flags.Count * 20, null, null, flags);
        }

        /// <summary>
        /// Lớp 2–5: Đánh giá đa chiều (IP + Device + Phone + Address + SKU + Low Stock + Abuse Cooldown) khi đặt đơn Web/Storefront.
        /// </summary>
        public async Task<AntiAbuseDecision> EvaluateOrderAsync(
            OrderAbuseContext ctx,
            CancellationToken ct = default)
        {
            // Chỉ áp đặt anti-abuse storefront cho kênh WEB / ONLINE (không cản thu ngân POS nội bộ)
            if (!string.Equals(ctx.Channel, "WEB", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(ctx.Channel, "ONLINE", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(ctx.Channel, "QR", StringComparison.OrdinalIgnoreCase))
            {
                return new AntiAbuseDecision(true, false, false, 0, null, null, Array.Empty<string>());
            }

            var riskScore = 0;
            var flags = new List<string>();
            var requirePayToLock = false;

            var ipHash = ComputeStableHash(string.IsNullOrWhiteSpace(ctx.ClientIp) ? "unknown" : ctx.ClientIp);
            var deviceHash = ComputeStableHash(ctx.DeviceFingerprint);
            var normPhone = NormalizePhone(ctx.CustomerPhone);
            var phoneHash = ComputeStableHash(normPhone);
            var addrHash = ComputeStableHash(ctx.ShippingAddress);
            var accountHash = ComputeStableHash(ctx.CustomerRef);

            // Kiểm tra Cooldown Penalty do hủy/quá hạn liên tục (chống Reservation Sniping)
            var penaltyIp = await _counters.GetAsync($"abuse:penalty:ip:{ctx.OrganizationId:N}:{ipHash}", ct);
            var penaltyUser = string.IsNullOrEmpty(accountHash)
                ? 0
                : await _counters.GetAsync($"abuse:penalty:usr:{ctx.OrganizationId:N}:{accountHash}", ct);

            if (penaltyIp >= _policy.PenaltyCancelThresholdPerHour || penaltyUser >= _policy.PenaltyCancelThresholdPerHour)
            {
                riskScore += 45;
                requirePayToLock = true;
                flags.Add("ABUSE_RESERVATION_SNIPING_COOLDOWN");
            }

            foreach (var line in ctx.Lines)
            {
                var skuKey = line.VariantRef.ToString("N");

                // 1) Velocity theo (IP + SKU) trong cửa sổ 30 phút — chặn 1 IP dùng 10 tài khoản gom 10 cái tồn kho
                var ipSkuCount = await _counters.IncrementAsync(
                    $"abuse:ord:ipsku:{ctx.OrganizationId:N}:{ipHash}:{skuKey}",
                    TimeSpan.FromMinutes(30), 1, ct);

                if (ipSkuCount > _policy.MaxPendingOrdersPerIpPerSku)
                {
                    riskScore += 50;
                    requirePayToLock = true;
                    flags.Add($"IP_SKU_FLOOD:{ipSkuCount}/{_policy.MaxPendingOrdersPerIpPerSku}");
                }

                // 2) Chặn cứng nếu 1 IP gửi quá 2x ngưỡng (Sybil spam rõ rệt: VD > 4 đơn cùng SKU trong 30p)
                if (ipSkuCount > _policy.MaxPendingOrdersPerIpPerSku * 2)
                {
                    return new AntiAbuseDecision(
                        Allowed: false,
                        RequireQuarantine: true,
                        RequirePayToLock: true,
                        RiskScore: 100,
                        ErrorCode: "ERR_ABUSE_ORDER_VELOCITY_EXCEEDED",
                        Reason: "Phát hiện đặt hàng bất thường nhiều lần liên tiếp cho cùng sản phẩm từ cùng mạng/thiết bị. Vui lòng hoàn tất đơn cũ hoặc liên hệ cửa hàng.",
                        RiskFlags: flags);
                }

                // 3) Velocity theo (DeviceFingerprint + SKU)
                if (!string.IsNullOrEmpty(deviceHash))
                {
                    var devSkuCount = await _counters.IncrementAsync(
                        $"abuse:ord:devsku:{ctx.OrganizationId:N}:{deviceHash}:{skuKey}",
                        TimeSpan.FromMinutes(30), 1, ct);
                    if (devSkuCount > _policy.MaxPendingOrdersPerDevicePerSku)
                    {
                        riskScore += 35;
                        requirePayToLock = true;
                        flags.Add($"DEVICE_SKU_FLOOD:{devSkuCount}");
                    }
                }

                // 4) Velocity theo (NormalizedPhone + SKU)
                if (!string.IsNullOrEmpty(phoneHash))
                {
                    var phoneSkuCount = await _counters.IncrementAsync(
                        $"abuse:ord:phsku:{ctx.OrganizationId:N}:{phoneHash}:{skuKey}",
                        TimeSpan.FromMinutes(30), 1, ct);
                    if (phoneSkuCount > _policy.MaxPendingOrdersPerPhonePerSku)
                    {
                        riskScore += 30;
                        flags.Add($"PHONE_SKU_FLOOD:{phoneSkuCount}");
                    }
                }

                // 5) Velocity theo (AddressHash + SKU)
                if (!string.IsNullOrEmpty(addrHash))
                {
                    var addrSkuCount = await _counters.IncrementAsync(
                        $"abuse:ord:addrsku:{ctx.OrganizationId:N}:{addrHash}:{skuKey}",
                        TimeSpan.FromMinutes(30), 1, ct);
                    if (addrSkuCount > _policy.MaxPendingOrdersPerAddressPerSku)
                    {
                        riskScore += 25;
                        flags.Add($"ADDRESS_SKU_FLOOD:{addrSkuCount}");
                    }
                }

                // 6) Giới hạn số lượng mỗi đơn cho SKU tồn thấp / Flash Sale
                if (line.AvailableStock.HasValue && line.AvailableStock.Value <= _policy.LowStockThreshold)
                {
                    requirePayToLock = true;
                    if (line.Qty > _policy.MaxQtyPerCustomerLowStock)
                    {
                        flags.Add($"LOW_STOCK_QTY_CAP:{line.Qty}>{_policy.MaxQtyPerCustomerLowStock}");
                        return new AntiAbuseDecision(
                            Allowed: false,
                            RequireQuarantine: false,
                            RequirePayToLock: true,
                            RiskScore: Math.Max(riskScore, 80),
                            ErrorCode: "ERR_LOW_STOCK_PURCHASE_LIMIT",
                            Reason: $"Sản phẩm đang có tồn kho giới hạn (chỉ tối đa {_policy.MaxQtyPerCustomerLowStock:0} sản phẩm mỗi đơn hàng để đảm bảo công bằng cho khách hàng).",
                            RiskFlags: flags);
                    }
                }
            }

            // Nếu là COD nhưng có rủi ro cao -> yêu cầu Quarantine để tách khỏi hàng đợi đơn khách thật
            if (string.Equals(ctx.PreferredPaymentMethod, "COD", StringComparison.OrdinalIgnoreCase) && riskScore >= 40)
            {
                riskScore += 15;
                flags.Add("COD_ELEVATED_RISK");
            }

            var cappedRisk = Math.Min(100, riskScore);
            var quarantine = cappedRisk >= _policy.QuarantineRiskThreshold;

            return new AntiAbuseDecision(
                Allowed: true,
                RequireQuarantine: quarantine,
                RequirePayToLock: requirePayToLock,
                RiskScore: cappedRisk,
                ErrorCode: null,
                Reason: quarantine ? "Đơn hàng có dấu hiệu đặt lặp bất thường, đã chuyển sang hàng đợi kiểm duyệt (Quarantine)." : null,
                RiskFlags: flags);
        }

        /// <summary>
        /// Ghi nhận vi phạm hủy/quá hạn để kích hoạt cơ chế Backoff Penalty chống Reservation Sniping.
        /// </summary>
        public async Task RecordAbusePenaltyAsync(Guid organizationId, string? clientIp, string? customerRef, CancellationToken ct = default)
        {
            var ipHash = !string.IsNullOrWhiteSpace(clientIp) ? ComputeStableHash(clientIp) : null;
            await RecordAbusePenaltyByIpHashAsync(organizationId, ipHash, customerRef, ct);
        }

        /// <summary>
        /// DEF-V17-010: Ghi nhận penalty trực tiếp từ ClientIpHash đã lưu trên ord.SalesOrders (dùng trong OrderExpirationWorker).
        /// </summary>
        public async Task RecordAbusePenaltyByIpHashAsync(Guid organizationId, string? clientIpHash, string? customerRef, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(clientIpHash))
            {
                await _counters.IncrementAsync($"abuse:penalty:ip:{organizationId:N}:{clientIpHash.Trim()}", TimeSpan.FromHours(1), 1, ct);
            }
            if (!string.IsNullOrWhiteSpace(customerRef))
            {
                var usrHash = ComputeStableHash(customerRef);
                await _counters.IncrementAsync($"abuse:penalty:usr:{organizationId:N}:{usrHash}", TimeSpan.FromHours(1), 1, ct);
            }
        }
    }
}
