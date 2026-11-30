namespace HuyBeo.Order.DataAccess.Entities;

/// <summary>
/// Bảng tham chiếu MON_AN (Order Module đọc để hiển thị thực đơn qua IMemoryCache và kiểm tra giá/trạng thái món).
/// </summary>
public class MonAn
{
    public int MonAnId { get; set; }
    public int BranchId { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public string TenMon { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public decimal DonGia { get; set; }
    public string? HinhAnhUrl { get; set; }
    public bool ConHang { get; set; } = true;
    public bool IsDeleted { get; set; }

    // Navigation properties
    public ChiNhanh? ChiNhanh { get; set; }
    public ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
}
