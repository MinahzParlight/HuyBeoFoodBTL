using HuyBeo.Order.Business.Exceptions;
using HuyBeo.Order.Business.Interfaces;

namespace HuyBeo.Order.Web.Middlewares;

public static class QrTokenContextKeys
{
    public const string QrToken = "Hb_QrToken";
    public const string PhienId = "Hb_PhienId";
    public const string BranchId = "Hb_BranchId";
}

/// <summary>
/// Middleware kiểm tra PHIEN_ORDER.MaToken từ header (X-QR-Token) hoặc query (?token= / ?qrToken=)
/// cho các API route của Khách hàng (/api/orders) trước khi vào Controller (SUC-01, NFR-08).
/// </summary>
public class QrTokenValidationMiddleware
{
    public const string QrTokenHeaderName = "X-QR-Token";

    private readonly RequestDelegate _next;

    public QrTokenValidationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IOrderService orderService)
    {
        if (!RequiresQrToken(context.Request.Path))
        {
            await _next(context);
            return;
        }

        var token = ExtractToken(context.Request);
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidTokenException("Thiếu mã phiên QR. Vui lòng quét lại mã QR tại quán.");
        }

        var session = await orderService.ValidateQrTokenAsync(token, context.RequestAborted);

        // Lưu thông tin phiên đã xác thực vào HttpContext.Items để Controller sử dụng
        context.Items[QrTokenContextKeys.QrToken] = session.MaToken;
        context.Items[QrTokenContextKeys.PhienId] = session.PhienId;
        context.Items[QrTokenContextKeys.BranchId] = session.BranchId;

        await _next(context);
    }

    private static bool RequiresQrToken(PathString path)
    {
        // Chỉ áp dụng cho API của khách hàng (/api/orders, /api/orders/...), không chặn POS (/api/pos/orders)
        return path.StartsWithSegments("/api/orders", StringComparison.OrdinalIgnoreCase);
    }

    private static string? ExtractToken(HttpRequest request)
    {
        if (request.Headers.TryGetValue(QrTokenHeaderName, out var headerValues))
        {
            var headerToken = headerValues.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(headerToken))
            {
                return headerToken.Trim();
            }
        }

        if (request.Query.TryGetValue("token", out var queryToken) && !string.IsNullOrWhiteSpace(queryToken.FirstOrDefault()))
        {
            return queryToken.FirstOrDefault()!.Trim();
        }

        if (request.Query.TryGetValue("qrToken", out var altQueryToken) && !string.IsNullOrWhiteSpace(altQueryToken.FirstOrDefault()))
        {
            return altQueryToken.FirstOrDefault()!.Trim();
        }

        return null;
    }
}
