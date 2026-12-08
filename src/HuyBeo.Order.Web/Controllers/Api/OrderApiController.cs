using HuyBeo.Order.Business.DTOs.Order;
using HuyBeo.Order.Business.Exceptions;
using HuyBeo.Order.Business.Interfaces;
using HuyBeo.Order.Web.Hubs;
using HuyBeo.Order.Web.Middlewares;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HuyBeo.Order.Web.Controllers.Api;

/// <summary>
/// REST API cho luồng Khách hàng (SUC-01): Xem thực đơn, gửi đơn và theo dõi trạng thái đơn.
/// Được bảo vệ bởi QrTokenValidationMiddleware (header X-QR-Token hoặc query ?token=).
/// </summary>
[ApiController]
[Route("api/orders")]
public class OrderApiController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IHubContext<OrderHub> _hubContext;

    public OrderApiController(IOrderService orderService, IHubContext<OrderHub> hubContext)
    {
        _orderService = orderService;
        _hubContext = hubContext;
    }

    /// <summary>
    /// GET /api/orders/menu — Lấy thực đơn chi nhánh (ưu tiên đọc từ IMemoryCache).
    /// </summary>
    [HttpGet("menu")]
    public async Task<IActionResult> GetMenu(CancellationToken cancellationToken)
    {
        var qrToken = GetValidatedQrToken();
        var menu = await _orderService.GetCustomerMenuAsync(qrToken, cancellationToken);
        return Ok(menu);
    }

    /// <summary>
    /// POST /api/orders — Khách hàng gửi đơn mới, sinh SoThuTu và phát sự kiện NewOrder tới POS sau khi commit thành công.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateOrder(
        [FromBody] CreateOrderDto request,
        CancellationToken cancellationToken)
    {
        var qrToken = GetValidatedQrToken();

        // 1. Lưu DonHang + ChiTietDonHang trong 1 Transaction qua UnitOfWork
        var createdOrder = await _orderService.CreateCustomerOrderAsync(qrToken, request, cancellationToken);

        // 2. Chỉ phát SignalR sau khi DB đã commit thành công (NFR-03, NFR-16)
        await _hubContext.Clients
            .Group(OrderHubGroups.Pos(createdOrder.BranchId))
            .SendAsync(
                OrderHubEvents.NewOrder,
                new
                {
                    orderId = createdOrder.OrderId,
                    soThuTu = createdOrder.SoThuTu,
                    loaiDon = createdOrder.LoaiDon,
                    trangThaiDon = createdOrder.TrangThaiDon,
                    tongTienTamTinh = createdOrder.TongTienTamTinh,
                    tongSoMon = createdOrder.Items.Sum(i => i.SoLuong),
                    thoiGianTao = createdOrder.ThoiGianTao,
                    rowVersion = createdOrder.RowVersion
                },
                cancellationToken);

        return CreatedAtAction(
            nameof(GetOrderTracking),
            new { id = createdOrder.OrderId },
            createdOrder);
    }

    /// <summary>
    /// GET /api/orders/{id}/tracking — Khách hàng xem trạng thái đơn thuộc đúng phiên QR của mình.
    /// </summary>
    [HttpGet("{id:long}/tracking")]
    public async Task<IActionResult> GetOrderTracking(long id, CancellationToken cancellationToken)
    {
        var qrToken = GetValidatedQrToken();
        var order = await _orderService.GetOrderTrackingAsync(qrToken, id, cancellationToken);
        return Ok(order);
    }

    private string GetValidatedQrToken()
    {
        if (HttpContext.Items.TryGetValue(QrTokenContextKeys.QrToken, out var tokenObj)
            && tokenObj is string token
            && !string.IsNullOrWhiteSpace(token))
        {
            return token;
        }

        throw new InvalidTokenException();
    }
}
