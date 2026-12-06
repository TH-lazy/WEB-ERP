using ERP.BuildingBlocks.Common;

namespace ERP.BuildingBlocks.Exceptions
{
    public class AppException : Exception
    {
        public string ErrorCode { get; }
        public int StatusCode { get; }

        public AppException(string message, string errorCode, int statusCode, Exception? inner = null)
            : base(message, inner)
        {
            ErrorCode = errorCode;
            StatusCode = statusCode;
        }
    }

    public class BusinessException : AppException
    {
        public BusinessException(string message, string errorCode = ErrorCodes.ValidationError, Exception? inner = null)
            : base(message, errorCode, 400, inner) { }
    }

    public class NotFoundException : AppException
    {
        public NotFoundException(string message, string errorCode = ErrorCodes.NotFound)
            : base(message, errorCode, 404) { }
    }

    public class UnauthorizedException : AppException
    {
        public UnauthorizedException(string message = "Chưa xác thực hoặc phiên đăng nhập đã hết hạn.")
            : base(message, ErrorCodes.Unauthorized, 401) { }
    }

    public class ForbiddenException : AppException
    {
        public ForbiddenException(string message = "Bạn không có quyền thao tác trong phạm vi này.")
            : base(message, ErrorCodes.Forbidden, 403) { }
    }

    public class ConflictException : AppException
    {
        public ConflictException(string message, Exception? inner = null)
            : base(message, ErrorCodes.Conflict, 409, inner) { }
    }
}
