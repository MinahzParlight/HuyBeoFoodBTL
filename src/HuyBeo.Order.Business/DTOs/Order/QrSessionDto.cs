namespace HuyBeo.Order.Business.DTOs.Order;

public class QrSessionDto
{
    public Guid PhienId { get; set; }
    public int BranchId { get; set; }
    public string MaToken { get; set; } = string.Empty;
    public DateTime ThoiGianHetHan { get; set; }
}
