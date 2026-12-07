namespace HuyBeo.Order.Business.Exceptions;

/// <summary>
/// Ném ra khi không tìm thấy đơn hàng hoặc tài nguyên (HTTP 404 Not Found).
/// </summary>
public class OrderNotFoundException : OrderBusinessException
{
    public OrderNotFoundException(long orderId)
        : base($"Không tìm thấy đơn hàng #{orderId}.", statusCode: 404, errorCode: "ORDER_NOT_FOUND")
    {
    }

    public OrderNotFoundException(string message)
        : base(message, statusCode: 404, errorCode: "NOT_FOUND")
    {
    }
}

/// <summary>
/// Ném ra khi người dùng không có quyền truy cập đơn hàng/chức năng (HTTP 403 Forbidden).
/// </summary>
public class ForbiddenAccessException : OrderBusinessException
{
    public ForbiddenAccessException(string message = "Bạn không có quyền truy cập tài nguyên này.")
        : base(message, statusCode: 403, errorCode: "FORBIDDEN")
    {
    }
}
