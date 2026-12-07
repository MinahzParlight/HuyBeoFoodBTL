using System.ComponentModel.DataAnnotations;

namespace HuyBeo.Order.Business.DTOs.Order;

public class OrderItemRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Mã món ăn không hợp lệ.")]
    public int MonAnId { get; set; }

    [Range(1, 100, ErrorMessage = "Số lượng món phải từ 1 đến 100.")]
    public int SoLuong { get; set; }

    [MaxLength(300, ErrorMessage = "Ghi chú món tối đa 300 ký tự.")]
    public string? GhiChuMon { get; set; }
}

public class CreateOrderDto
{
    /// <summary>
    /// 1: Tại chỗ (Dine-in), 2: Mang về (Take-away).
    /// </summary>
    [Range(1, 2, ErrorMessage = "Loại đơn không hợp lệ (1: Tại chỗ, 2: Mang về).")]
    public byte LoaiDon { get; set; } = 1;

    [MaxLength(500, ErrorMessage = "Ghi chú chung tối đa 500 ký tự.")]
    public string? GhiChuChung { get; set; }

    [Required(ErrorMessage = "Danh sách món ăn không được để trống.")]
    [MinLength(1, ErrorMessage = "Đơn hàng phải có ít nhất 1 món.")]
    public List<OrderItemRequestDto> Items { get; set; } = new();
}
