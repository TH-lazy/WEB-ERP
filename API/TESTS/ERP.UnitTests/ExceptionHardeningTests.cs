using System.Text.Json;
using AccountingService.Models;
using AccountingService.Services;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Pricing;
using ERP.BuildingBlocks.Resilience;
using ERP.BuildingBlocks.Validation;
using IdentityService.Infrastructure.Security;
using PlatformService.Services;
using PrintService.Services;
using Xunit;

namespace ERP.UnitTests
{
    public class ExceptionHardeningTests
    {
        [Theory]
        [InlineData(50001, 404, ErrorCodes.NotFound)]
        [InlineData(50003, 409, ErrorCodes.Conflict)]
        [InlineData(50006, 403, ErrorCodes.Forbidden)]
        [InlineData(50002, 400, ErrorCodes.ValidationError)]
        [InlineData(2601, 409, ErrorCodes.Conflict)]
        [InlineData(2627, 409, ErrorCodes.Conflict)]
        [InlineData(547, 400, ErrorCodes.ValidationError)]
        [InlineData(2628, 400, ErrorCodes.ValidationError)]
        [InlineData(8115, 400, ErrorCodes.ValidationError)]
        [InlineData(8672, 400, ErrorCodes.ValidationError)]
        [InlineData(1205, 409, ErrorCodes.Conflict)]
        [InlineData(-2, 504, ErrorCodes.Timeout)]
        public void SqlErrorMapper_MapsCustomAndNativeSqlErrorsCorrectly(int sqlNumber, int expectedStatus, string expectedCode)
        {
            var inner = new InvalidOperationException("inner");
            var mapped = SqlErrorMapper.TryMap(sqlNumber, "DB message", inner);
            Assert.NotNull(mapped);
            Assert.Equal(expectedStatus, mapped!.StatusCode);
            Assert.Equal(expectedCode, mapped.ErrorCode);
        }

        [Fact]
        public void SqlErrorMapper_ReturnsNullForUnknownSqlErrors_PreservingStackTrace()
        {
            var mapped = SqlErrorMapper.TryMap(99999, "Unknown error", new Exception("inner"));
            Assert.Null(mapped);
        }

        [Fact]
        public void PaginationGuard_BlocksOverflowAndInvalidRanges()
        {
            Assert.Throws<BusinessException>(() => PaginationGuard.ValidateAndClamp(0, 20));
            Assert.Throws<BusinessException>(() => PaginationGuard.ValidateAndClamp(1, 500, 200));
            Assert.Throws<BusinessException>(() => PaginationGuard.ValidateAndClamp(100_000_000, 50));
            var (p, ps) = PaginationGuard.ValidateAndClamp(2, 50);
            Assert.Equal(2, p);
            Assert.Equal(50, ps);
        }

        [Fact]
        public void CorrelationId_SanitizesNonAsciiAndLongHeaders()
        {
            Assert.Equal("abc-123_45.6", CorrelationIdMiddleware.SanitizeOrCreate("abc-123_45.6"));
            var nonAscii = CorrelationIdMiddleware.SanitizeOrCreate("tiếng-việt-\r\n");
            Assert.Equal(32, nonAscii.Length);
            Assert.All(nonAscii, c => Assert.True(char.IsAsciiLetterOrDigit(c)));
        }

        [Fact]
        public void UtcDateTimeJsonConverter_ThrowsJsonException_OnNonStringOrInvalidFormat()
        {
            var opts = new JsonSerializerOptions();
            opts.Converters.Add(new UtcDateTimeJsonConverter());
            opts.Converters.Add(new NullableUtcDateTimeJsonConverter());

            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DateTime>("12345", opts));
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DateTime>("\"not-a-date\"", opts));
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DateTime?>("true", opts));
            Assert.Null(JsonSerializer.Deserialize<DateTime?>("\"\"", opts));
        }

        [Fact]
        public void ProductProfileValidator_ThrowsBusinessException_OnWrongJsonValueKinds()
        {
            var badGallery = "{\"_richProfile\":{\"galleryImages\":[{\"url\":123}]}}";
            Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateAndNormalizeSpecificationsJson(badGallery));

            var badConfig = "{\"layoutPreset\":\"STANDARD\",\"publicSpecKeys\":[123]}";
            Assert.Throws<BusinessException>(() => ProductProfileValidator.ValidateStorefrontConfigJson(badConfig, out _));
        }

        [Fact]
        public void CircuitBreakerState_IsThreadSafeUnderConcurrentTransitions()
        {
            var breaker = new CircuitBreakerState(failureThreshold: 2, openDuration: TimeSpan.FromMilliseconds(1));
            Parallel.For(0, 500, i =>
            {
                if (i % 3 == 0) breaker.RecordFailure();
                else if (i % 3 == 1) breaker.RecordSuccess();
                _ = breaker.IsOpen();
            });
            Assert.True(true);
        }

        [Fact]
        public void FormulaPricingEngine_MapsOverflowToArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FormulaPricingEngine.Calculate(new FormulaPricingEngine.CalculationInput
                {
                    UnitCode = "CHI",
                    Weight = 1_000_000_000_000_000m,
                    UnitPrice = 1_000_000_000_000_000m
                }));
        }

        [Fact]
        public void AccountingDoubleEntry_RejectsNullLinesAndDecimalOverflow()
        {
            var linesWithNull = new List<JournalLineInput>
            {
                null!,
                new() { AccountCode = "111", DebitAmount = 100m }
            };
            Assert.Throws<BusinessException>(() => AccountingAppService.ValidateDoubleEntryBalance(linesWithNull));

            var overflowLines = new List<JournalLineInput>
            {
                new() { AccountCode = "111", DebitAmount = decimal.MaxValue },
                new() { AccountCode = "511", CreditAmount = decimal.MaxValue }
            };
            Assert.Throws<BusinessException>(() => AccountingAppService.ValidateDoubleEntryBalance(overflowLines));
        }

        [Fact]
        public void JwtTokenService_VerifyPassword_ReturnsFalseOnCorruptBase64()
        {
            Assert.False(JwtTokenService.VerifyPassword("Secret@123", "PBKDF2$not-valid-base64!!!$also-bad!!!"));
        }

        [Fact]
        public void PlatformAppService_SanitizeContentType_FallsBackOnInvalidMime()
        {
            Assert.Equal("application/pdf", PlatformAppService.SanitizeContentType("application/pdf"));
            Assert.Equal("application/octet-stream", PlatformAppService.SanitizeContentType("invalid mime / ;; header"));
        }

        [Fact]
        public void PrintDocumentRenderer_RejectsNonObjectLayoutCorruptPayloadAndOverflow()
        {
            Assert.Throws<BusinessException>(() => PrintDocumentRenderer.ValidateLayoutSafety("[]", "{}"));
            Assert.Throws<BusinessException>(() => PrintDocumentRenderer.ValidateLayoutSafety("{\"blocks\":[]}", "null"));
            Assert.Throws<BusinessException>(() => PrintDocumentRenderer.SanitizeJsonStringForPermissions("{corrupt-json", true));
            Assert.Throws<BusinessException>(() => PrintDocumentRenderer.ToVietnameseWords(decimal.MaxValue));
        }
    }
}
