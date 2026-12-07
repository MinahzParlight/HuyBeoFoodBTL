namespace HuyBeo.Order.Business.Exceptions;

/// <summary>
/// Ném ra khi xảy ra xung đột cập nhật đồng thời RowVersion (HTTP 409 Conflict - NFR-01).
/// </summary>
public class ConcurrencyConflictException : OrderBusinessException
{
    public ConcurrencyConflictException(
        string message = "Đơn hàng vừa được cập nhật ở thiết bị khác. Vui lòng tải lại dữ liệu mới nhất.")
        : base(message, statusCode: 409, errorCode: "CONCURRENCY_CONFLICT")
    {
    }
}
