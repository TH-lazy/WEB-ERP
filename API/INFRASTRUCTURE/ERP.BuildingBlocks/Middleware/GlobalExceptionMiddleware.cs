using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace ERP.BuildingBlocks.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context)
        {
            var existing = context.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var itemCid)
                ? itemCid?.ToString()
                : (context.Request.Headers.TryGetValue(CorrelationIdMiddleware.HeaderName, out var reqCid) ? reqCid.ToString() : null);
            var correlationId = CorrelationIdMiddleware.SanitizeOrCreate(existing);
            context.Items[CorrelationIdMiddleware.HeaderName] = correlationId;
            context.TraceIdentifier = correlationId;
            if (!context.Response.HasStarted)
                context.Response.Headers[CorrelationIdMiddleware.HeaderName] = correlationId;

            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                _logger.LogDebug("Request aborted by client (CorrelationId={CorrelationId}, Path={Path})", correlationId, context.Request.Path);
                if (!context.Response.HasStarted)
                    context.Response.StatusCode = 499;
            }
            catch (BadHttpRequestException ex)
            {
                if (context.Response.HasStarted)
                {
                    _logger.LogWarning(ex, "BadHttpRequestException after response started (CorrelationId={CorrelationId})", correlationId);
                    return;
                }
                var status = ex.StatusCode is >= 400 and < 500 ? ex.StatusCode : StatusCodes.Status400BadRequest;
                var code = status == StatusCodes.Status413PayloadTooLarge ? ErrorCodes.PayloadTooLarge : ErrorCodes.ValidationError;
                var msg = status == StatusCodes.Status413PayloadTooLarge
                    ? "Kích thước dữ liệu gửi lên vượt quá giới hạn cho phép."
                    : "Yêu cầu HTTP không hợp lệ.";
                context.Response.Clear();
                context.Response.Headers[CorrelationIdMiddleware.HeaderName] = correlationId;
                context.Response.StatusCode = status;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(msg, code), context.RequestAborted);
            }
            catch (AppException ex)
            {
                if (context.Response.HasStarted)
                {
                    _logger.LogWarning(ex, "AppException after response started (CorrelationId={CorrelationId})", correlationId);
                    return;
                }
                context.Response.Clear();
                context.Response.Headers[CorrelationIdMiddleware.HeaderName] = correlationId;
                context.Response.StatusCode = ex.StatusCode;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(ex.Message, ex.ErrorCode), context.RequestAborted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception (CorrelationId={CorrelationId})", correlationId);
                if (context.Response.HasStarted)
                {
                    return;
                }
                context.Response.Clear();
                context.Response.Headers[CorrelationIdMiddleware.HeaderName] = correlationId;
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("Đã xảy ra lỗi hệ thống.", ErrorCodes.UnknownError), context.RequestAborted);
            }
        }
    }
}
