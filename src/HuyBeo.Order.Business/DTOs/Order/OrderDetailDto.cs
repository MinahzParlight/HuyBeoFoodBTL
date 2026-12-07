namespace HuyBeo.Order.Business.DTOs.Order;

public class OrderItemDto
{
    public long OrderDetailId { get; set; }
    public int MonAnId { get; set; }
    public string TenMon { get; set; } = string.Empty;
    public int SoLuong { get; set; }
    public decimal DonGiaTaiThoiDiem { get; set; }
    public decimal ThanhTien => SoLuong * DonGiaTaiThoiDiem;
    public string? GhiChuMon { get; set; }
    public byte TrangThaiCheBien { get; set; }
}

public class OrderDetailDto
{
    public long OrderId { get; set; }
    public int BranchId { get; set; }
    public int SoThuTu { get; set; }
    public byte LoaiDon { get; set; }
    public byte TrangThaiDon { get; set; }
    public decimal TongTienTamTinh { get; set; }
    public string? GhiChuChung { get; set; }
    public int? NguoiXacNhanId { get; set; }
    public DateTime ThoiGianTao { get; set; }
    public DateTime ThoiGianCapNhat { get; set; }

    /// <summary>
    /// RowVersion trả về cho client để gửi kèm khi chỉnh sửa/xác nhận/hủy (NFR-01).
    /// </summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderSummaryDto
{
    public long OrderId { get; set; }
    public int SoThuTu { get; set; }
    public byte LoaiDon { get; set; }
    public byte TrangThaiDon { get; set; }
    public decimal TongTienTamTinh { get; set; }
    public int TongSoMon { get; set; }
    public DateTime ThoiGianTao { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
