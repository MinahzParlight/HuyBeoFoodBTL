using HuyBeo.Order.DataAccess.Entities.Enums;

namespace HuyBeo.Order.DataAccess.Entities;

/// <summary>
/// Bảng PHIEN_ORDER: Phiên gọi món QR của khách hàng (SUC-01, NFR-08).
/// </summary>
public class PhienOrder
{
    public Guid PhienId { get; set; }
    public int BranchId { get; set; }
    public string MaToken { get; set; } = string.Empty;
    public DateTime ThoiGianTao { get; set; }
    public DateTime ThoiGianHetHan { get; set; }
    public TrangThaiPhien TrangThai { get; set; } = TrangThaiPhien.DangHoatDong;

    // Navigation properties
    public ChiNhanh? ChiNhanh { get; set; }
    public ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();
}
