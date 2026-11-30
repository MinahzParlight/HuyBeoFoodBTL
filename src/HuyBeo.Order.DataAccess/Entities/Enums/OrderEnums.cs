namespace HuyBeo.Order.DataAccess.Entities.Enums;

/// <summary>
/// Trạng thái phiên gọi món QR (PHIEN_ORDER.TrangThai).
/// </summary>
public enum TrangThaiPhien : byte
{
    DaDongHoacHetHan = 0,
    DangHoatDong = 1
}

/// <summary>
/// Hình thức dùng bữa (DON_HANG.LoaiDon).
/// </summary>
public enum LoaiDon : byte
{
    TaiCho = 1,
    MangVe = 2
}

/// <summary>
/// Trạng thái vòng đời đơn hàng (DON_HANG.TrangThaiDon).
/// </summary>
public enum TrangThaiDon : byte
{
    ChoXacNhan = 0,
    DaXacNhan = 1,
    DangCheBien = 2,
    SanSangPhucVu = 3,
    HoanThanh = 4,
    DaHuy = 5
}

/// <summary>
/// Trạng thái chế biến của từng món trong đơn (CHI_TIET_DON_HANG.TrangThaiCheBien).
/// </summary>
public enum TrangThaiCheBien : byte
{
    ChoBep = 0,
    DaNhanDon = 1,
    DangCheBien = 2,
    HoanTat = 3
}
