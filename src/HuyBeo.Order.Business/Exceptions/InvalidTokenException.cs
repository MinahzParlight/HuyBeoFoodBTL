namespace HuyBeo.Order.Business.Exceptions;

/// <summary>
/// Ném ra khi PHIEN_ORDER.MaToken không tồn tại, đã đóng hoặc hết hạn (HTTP 401 - NFR-08).
/// </summary>
public class InvalidTokenException : OrderBusinessException
{
    public InvalidTokenException(string message = "Phiên gọi món không hợp lệ hoặc đã hết hạn. Vui lòng quét lại mã QR.")
        : base(message, statusCode: 401, errorCode: "INVALID_QR_TOKEN")
    {
    }
}
