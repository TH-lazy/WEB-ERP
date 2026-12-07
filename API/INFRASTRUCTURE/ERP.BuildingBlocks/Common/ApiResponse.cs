namespace ERP.BuildingBlocks.Common
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? ErrorCode { get; set; }
        public T? Data { get; set; }

        public static ApiResponse<T> Ok(T data, string message = "Thành công.") => new()
        {
            Success = true,
            Message = message,
            Data = data
        };

        public static ApiResponse<T> Fail(string message, string errorCode = ErrorCodes.UnknownError) => new()
        {
            Success = false,
            Message = message,
            ErrorCode = errorCode
        };
    }

    public class PagedResult<T>
    {
        public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    }

    public static class ErrorCodes
    {
        public const string UnknownError = "ERR_UNKNOWN";
        public const string ValidationError = "ERR_VALIDATION";
        public const string NotFound = "ERR_NOT_FOUND";
        public const string Unauthorized = "ERR_UNAUTHORIZED";
        public const string Forbidden = "ERR_FORBIDDEN";
        public const string Conflict = "ERR_CONFLICT";
        public const string ServiceUnavailable = "ERR_SERVICE_UNAVAILABLE";
        public const string Timeout = "ERR_TIMEOUT";
        public const string PayloadTooLarge = "ERR_PAYLOAD_TOO_LARGE";
        public const string OverrideConfirmationRequired = "ERR_ORG_CODE_OVERRIDE_REQUIRED";
        public const string AmbiguousCode = "ERR_AMBIGUOUS_CODE";
        public const string NotEnoughStock = "INV_NOT_ENOUGH_STOCK";
        public const string InvalidQuantity = "INV_INVALID_QTY";
    }
}
