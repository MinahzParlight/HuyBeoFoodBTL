using System.Net;
using System.Text.Json;
using HuyBeo.Order.Business.Exceptions;

namespace HuyBeo.Order.Web.Middlewares;

/// <summary>
/// Middleware bắt lỗi toàn cục và ánh xạ sang mã HTTP + JSON chuẩn (400, 401, 403, 404, 409, 500).
/// </summary>
public class ExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, errorCode, message) = exception switch
        {
            InvalidTokenException ex => (ex.StatusCode, ex.ErrorCode, ex.Message),
            ForbiddenAccessException ex => (ex.StatusCode, ex.ErrorCode, ex.Message),
            OrderNotFoundException ex => (ex.StatusCode, ex.ErrorCode, ex.Message),
            ConcurrencyConflictException ex => (ex.StatusCode, ex.ErrorCode, ex.Message),
            OrderBusinessException ex => (ex.StatusCode, ex.ErrorCode, ex.Message),
            ArgumentException ex => ((int)HttpStatusCode.BadRequest, "INVALID_ARGUMENT", ex.Message),
            FormatException => ((int)HttpStatusCode.BadRequest, "INVALID_FORMAT", "Định dạng dữ liệu không hợp lệ."),
            UnauthorizedAccessException => ((int)HttpStatusCode.Unauthorized, "UNAUTHORIZED", "Bạn chưa đăng nhập hoặc không có quyền truy cập."),
            KeyNotFoundException ex => ((int)HttpStatusCode.NotFound, "NOT_FOUND", ex.Message),
            _ => ((int)HttpStatusCode.InternalServerError, "INTERNAL_SERVER_ERROR", "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.")
        };

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogWarning(
                "Handled error {StatusCode} ({ErrorCode}) on {Method} {Path}: {Message}",
                statusCode,
                errorCode,
                context.Request.Method,
                context.Request.Path,
                message);
        }

        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        var payload = new
        {
            statusCode,
            errorCode,
            message,
            detail = _environment.IsDevelopment() && statusCode >= 500 ? exception.Message : null,
            traceId = context.TraceIdentifier
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
