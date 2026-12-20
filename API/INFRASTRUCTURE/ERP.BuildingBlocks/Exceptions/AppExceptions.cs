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

    public class ServiceUnavailableException : AppException
    {
        public ServiceUnavailableException(string message = "Dịch vụ phụ thuộc tạm thời không khả dụng.", Exception? inner = null)
            : base(message, ErrorCodes.ServiceUnavailable, 503, inner) { }
    }

    public class GatewayTimeoutException : AppException
    {
        public GatewayTimeoutException(string message = "Yêu cầu vượt quá thời gian xử lý cho phép.", Exception? inner = null)
            : base(message, ErrorCodes.Timeout, 504, inner) { }
    }

    /// <summary>
    /// Ánh xạ thống nhất mã lỗi SQL Server (custom THROW 50001..50099 và mã lỗi chuẩn 2601/2627/547/515/2628/8152/8115/517/8672/1205/-2)
    /// sang phân cấp AppException mà không làm rò rỉ schema nội bộ hay xóa stack trace gốc (trả về null nếu không ánh xạ để caller dùng `throw;`).
    /// </summary>
    public static class SqlErrorMapper
    {
        public static AppException? TryMap(int sqlNumber, string? sqlMessage, Exception inner, bool mapCustomRange = true)
        {
            var safeMsg = string.IsNullOrWhiteSpace(sqlMessage) ? "Dữ liệu không hợp lệ." : sqlMessage;

            if (mapCustomRange)
            {
                if (sqlNumber == 50001) return new NotFoundException(safeMsg);
                if (sqlNumber == 50003) return new ConflictException(safeMsg, inner);
                if (sqlNumber == 50006) return new ForbiddenException(safeMsg);
                if (sqlNumber == 50010) return new BusinessException(safeMsg, ErrorCodes.OverrideConfirmationRequired, inner);
                if (sqlNumber == 50012) return new ConflictException(safeMsg, inner);
                if (sqlNumber == 50013) return new ConflictException(safeMsg, inner);
                if (sqlNumber is >= 50000 and <= 50099) return new BusinessException(safeMsg, ErrorCodes.ValidationError, inner);
            }

            return sqlNumber switch
            {
                2601 or 2627 => new ConflictException("Dữ liệu đã tồn tại hoặc bị trùng khóa duy nhất. Vui lòng kiểm tra lại.", inner),
                547 => new BusinessException("Dữ liệu tham chiếu không tồn tại hoặc vi phạm ràng buộc toàn vẹn.", ErrorCodes.ValidationError, inner),
                515 => new BusinessException("Thiếu trường dữ liệu bắt buộc.", ErrorCodes.ValidationError, inner),
                2628 or 8152 => new BusinessException("Giá trị chuỗi vượt quá độ dài tối đa cho phép.", ErrorCodes.ValidationError, inner),
                8115 or 517 => new BusinessException("Giá trị số hoặc ngày tháng vượt quá giới hạn cho phép.", ErrorCodes.ValidationError, inner),
                8672 => new BusinessException("Danh sách dữ liệu gửi lên chứa phần tử bị trùng khóa.", ErrorCodes.ValidationError, inner),
                1205 => new ConflictException("Xung đột xử lý đồng thời dữ liệu (deadlock). Vui lòng thử lại.", inner),
                -2 => new GatewayTimeoutException("Truy vấn cơ sở dữ liệu quá thời gian chờ. Vui lòng thử lại.", inner),
                _ => null
            };
        }
    }

    public static class PaginationGuard
    {
        public static (int Page, int PageSize) ValidateAndClamp(int page, int pageSize, int maxPageSize = 200)
        {
            if (page < 1)
                throw new BusinessException("Tham số phân trang 'page' phải lớn hơn hoặc bằng 1.");
            if (pageSize < 1 || pageSize > maxPageSize)
                throw new BusinessException($"Tham số 'pageSize' phải nằm trong khoảng 1..{maxPageSize}.");
            if ((long)(page - 1) * pageSize > int.MaxValue)
                throw new BusinessException("Tham số phân trang vượt quá giới hạn tối đa.");
            return (page, pageSize);
        }
    }
}
