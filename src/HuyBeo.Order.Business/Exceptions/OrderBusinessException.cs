namespace HuyBeo.Order.Business.Exceptions;

/// <summary>
/// Ngoại lệ nghiệp vụ gốc của Order Module (mặc định ánh xạ HTTP 400 Bad Request).
/// </summary>
public class OrderBusinessException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }

    public OrderBusinessException(
        string message,
        int statusCode = 400,
        string errorCode = "BUSINESS_ERROR") : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }
}
