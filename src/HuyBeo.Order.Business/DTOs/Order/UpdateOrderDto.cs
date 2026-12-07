using System.ComponentModel.DataAnnotations;

namespace HuyBeo.Order.Business.DTOs.Order;

public class UpdateOrderDto
{
    /// <summary>
    /// 1: Tại chỗ (Dine-in), 2: Mang về (Take-away).
    /// </summary>
    [Range(1, 2, ErrorMessage = "Loại đơn không hợp lệ (1: Tại chỗ, 2: Mang về).")]
    public byte LoaiDon { get; set; } = 1;

    [MaxLength(500, ErrorMessage = "Ghi chú chung tối đa 500 ký tự.")]
    public string? GhiChuChung { get; set; }

    /// <summary>
    /// Token kiểm soát đồng thời lạc quan (Optimistic Concurrency - NFR-01).
    /// </summary>
    [Required(ErrorMessage = "Thiếu RowVersion để kiểm soát đồng thời.")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    [Required(ErrorMessage = "Danh sách món ăn không được để trống.")]
    [MinLength(1, ErrorMessage = "Đơn hàng phải có ít nhất 1 món.")]
    public List<OrderItemRequestDto> Items { get; set; } = new();
}

public class ConfirmOrderDto
{
    [Required(ErrorMessage = "Thiếu RowVersion để kiểm soát đồng thời.")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public class CancelOrderDto
{
    [Required(ErrorMessage = "Vui lòng nhập lý do hủy đơn.")]
    [MaxLength(300, ErrorMessage = "Lý do hủy tối đa 300 ký tự.")]
    public string Reason { get; set; } = string.Empty;

    [Required(ErrorMessage = "Thiếu RowVersion để kiểm soát đồng thời.")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
