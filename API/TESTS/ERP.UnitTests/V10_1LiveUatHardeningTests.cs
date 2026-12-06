using System;
using System.Text.Json;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security;
using Xunit;

namespace ERP.UnitTests
{
    /// <summary>
    /// Unit tests cho ERP ELITE V10.1 (ERP-SPEC-005 — IMP-QA-001 + IMP-UX-004):
    /// - H3: InternalServiceKeyGuard fail-closed constant-time S2S key verification.
    /// - H6: UtcDateTimeJsonConverter & NullableUtcDateTimeJsonConverter chuẩn hóa ISO-8601 UTC 'Z'
    ///       chống lệch -7 giờ trên trình duyệt Việt Nam (UTC+7).
    /// </summary>
    public class V10_1LiveUatHardeningTests
    {
        [Theory]
        [InlineData(null, "secret-key-123", false)]
        [InlineData("", "secret-key-123", false)]
        [InlineData("   ", "secret-key-123", false)]
        [InlineData("wrong-key", "secret-key-123", false)]
        [InlineData("secret-key-12", "secret-key-123", false)]
        [InlineData("SECRET-KEY-123", "secret-key-123", false)]
        [InlineData("secret-key-123", "", false)]
        [InlineData("secret-key-123", "secret-key-123", true)]
        [InlineData("  secret-key-123  ", "secret-key-123", true)]
        public void V10_1_01_InternalServiceKeyGuard_EnforcesFailClosedConstantTimeCheck(
            string? provided,
            string expected,
            bool expectedValid)
        {
            Assert.Equal(expectedValid, InternalServiceKeyGuard.IsValid(provided, expected));
        }

        [Fact]
        public void V10_1_02_UtcDateTimeJsonConverter_AppendsZSuffixForSqlUnspecifiedDateTime()
        {
            var opts = new JsonSerializerOptions();
            opts.Converters.Add(new UtcDateTimeJsonConverter());
            opts.Converters.Add(new NullableUtcDateTimeJsonConverter());

            // Mô phỏng DateTime từ Dapper đọc SQL Server DATETIME2(0) lưu SYSUTCDATETIME() -> Kind = Unspecified
            var sqlUtc = new DateTime(2026, 12, 5, 15, 30, 33, DateTimeKind.Unspecified);
            var json = JsonSerializer.Serialize(new { createdAtUtc = sqlUtc }, opts);

            Assert.Contains("\"2026-12-05T15:30:33Z\"", json);

            // Xác minh khi chuyển sang giờ Việt Nam (UTC+7) đúng 22:30:33
            var parsed = DateTimeOffset.Parse("2026-12-05T15:30:33Z");
            var vnTime = parsed.ToOffset(TimeSpan.FromHours(7));
            Assert.Equal(22, vnTime.Hour);
            Assert.Equal(30, vnTime.Minute);
            Assert.Equal(33, vnTime.Second);
        }

        [Fact]
        public void V10_1_03_NullableUtcDateTimeJsonConverter_HandlesNullAndUtcValues()
        {
            var opts = new JsonSerializerOptions();
            opts.Converters.Add(new UtcDateTimeJsonConverter());
            opts.Converters.Add(new NullableUtcDateTimeJsonConverter());

            DateTime? nullVal = null;
            DateTime? dtVal = new DateTime(2026, 12, 5, 15, 35, 54, DateTimeKind.Unspecified);

            var jsonNull = JsonSerializer.Serialize(new { confirmedAtUtc = nullVal }, opts);
            var jsonVal = JsonSerializer.Serialize(new { confirmedAtUtc = dtVal }, opts);

            Assert.Contains("\"confirmedAtUtc\":null", jsonNull);
            Assert.Contains("\"2026-12-05T15:35:54Z\"", jsonVal);
        }

        [Fact]
        public void V10_1_04_InternalServiceKeyGuard_FailsClosedInProductionWithoutConfiguredKey()
        {
            var prodKey = InternalServiceKeyGuard.ResolveExpectedKey(config: null, environmentName: "Production");
            Assert.Equal(string.Empty, prodKey);
            Assert.False(InternalServiceKeyGuard.IsValid("ERP_ELITE_INTERNAL_S2S_DEV_KEY_CHANGE_IN_PROD", prodKey));

            var devKey = InternalServiceKeyGuard.ResolveExpectedKey(config: null, environmentName: "Development");
            Assert.False(string.IsNullOrWhiteSpace(devKey));
            Assert.True(InternalServiceKeyGuard.IsValid(devKey, devKey));
        }
    }
}
