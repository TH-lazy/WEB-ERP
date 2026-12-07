using System.Text.Json;
using System.Text.Json.Serialization;

namespace ERP.BuildingBlocks.Common
{
    /// <summary>
    /// H6 (BUG-LIVE-006): Chuẩn hóa mọi DateTime từ SQL Server DATETIME2(0) UTC (Kind = Unspecified)
    /// khi serialize JSON luôn mang hậu tố 'Z' (ISO-8601 UTC) để Frontend hiển thị chuẩn giờ Việt Nam (UTC+7).
    /// </summary>
    public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String || !reader.TryGetDateTime(out var raw))
                throw new JsonException("Giá trị thời gian ISO-8601 không hợp lệ.");

            return raw.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(raw, DateTimeKind.Utc)
                : raw.ToUniversalTime();
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            var utc = value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
            };
            writer.WriteStringValue(utc.ToString("yyyy-MM-ddTHH:mm:ssZ"));
        }
    }

    public sealed class NullableUtcDateTimeJsonConverter : JsonConverter<DateTime?>
    {
        public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return null;
            if (reader.TokenType != JsonTokenType.String)
                throw new JsonException("Giá trị thời gian ISO-8601 không hợp lệ.");

            var str = reader.GetString();
            if (string.IsNullOrWhiteSpace(str))
                return null;
            if (!reader.TryGetDateTime(out var raw))
                throw new JsonException("Giá trị thời gian ISO-8601 không hợp lệ.");

            return raw.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(raw, DateTimeKind.Utc)
                : raw.ToUniversalTime();
        }

        public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
        {
            if (!value.HasValue)
            {
                writer.WriteNullValue();
                return;
            }
            var dt = value.Value;
            var utc = dt.Kind switch
            {
                DateTimeKind.Utc => dt,
                DateTimeKind.Local => dt.ToUniversalTime(),
                _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc)
            };
            writer.WriteStringValue(utc.ToString("yyyy-MM-ddTHH:mm:ssZ"));
        }
    }
}
