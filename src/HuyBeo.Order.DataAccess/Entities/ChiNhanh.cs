namespace HuyBeo.Order.DataAccess.Entities;

/// <summary>
/// Bảng tham chiếu CHI_NHANH (Read-only đối với Order Module, phục vụ multi-tenant theo BranchId).
/// </summary>
public class ChiNhanh
{
    public int BranchId { get; set; }
    public string TenChiNhanh { get; set; } = string.Empty;
    public string? DiaChi { get; set; }
    public bool DangHoatDong { get; set; } = true;

    // Navigation properties
    public ICollection<PhienOrder> PhienOrders { get; set; } = new List<PhienOrder>();
    public ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();
    public ICollection<MonAn> MonAns { get; set; } = new List<MonAn>();
}
