using HuyBeo.Order.DataAccess.Entities.Enums;

namespace HuyBeo.Order.DataAccess.Entities;

/// <summary>
/// Bảng DON_HANG: Đơn hàng của khách (QR) hoặc thu ngân tạo tại POS.
/// Hỗ trợ multi-tenant (BranchId), Soft Delete (IsDeleted) và Optimistic Concurrency (RowVersion).
/// </summary>
public class DonHang
{
    public long OrderId { get; set; }
    public int BranchId { get; set; }
    public Guid? PhienId { get; set; }
    public int SoThuTu { get; set; }
    public LoaiDon LoaiDon { get; set; } = LoaiDon.TaiCho;
    public TrangThaiDon TrangThaiDon { get; set; } = TrangThaiDon.ChoXacNhan;
    public decimal TongTienTamTinh { get; set; }
    public string? GhiChuChung { get; set; }
    public int? NguoiXacNhanId { get; set; }
    public DateTime ThoiGianTao { get; set; }
    public DateTime ThoiGianCapNhat { get; set; }
    public bool IsDeleted { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // Navigation properties
    public ChiNhanh? ChiNhanh { get; set; }
    public PhienOrder? PhienOrder { get; set; }
    public ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
}
