using HuyBeo.Order.DataAccess.Entities.Enums;

namespace HuyBeo.Order.DataAccess.Entities;

/// <summary>
/// Bảng CHI_TIET_DON_HANG: Chi tiết từng món trong đơn hàng.
/// </summary>
public class ChiTietDonHang
{
    public long OrderDetailId { get; set; }
    public long OrderId { get; set; }
    public int MonAnId { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGiaTaiThoiDiem { get; set; }
    public string? GhiChuMon { get; set; }
    public TrangThaiCheBien TrangThaiCheBien { get; set; } = TrangThaiCheBien.ChoBep;
    public bool IsDeleted { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // Navigation properties
    public DonHang DonHang { get; set; } = null!;
    public MonAn? MonAn { get; set; }
}
