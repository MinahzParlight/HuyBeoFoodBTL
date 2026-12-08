using System.Security.Claims;
using HuyBeo.Order.Business.DTOs.Order;
using HuyBeo.Order.Business.Interfaces;
using HuyBeo.Order.Web.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HuyBeo.Order.Web.Controllers.Api;

/// <summary>
/// REST API cho luồng Thu ngân POS (SUC-02): Tiếp nhận, tra cứu, chỉnh sửa, xác nhận và hủy đơn.
/// Được bảo vệ bởi Cookie Auth + RBAC (NFR-06, NFR-07).
/// </summary>
[ApiController]
[Route("api/pos/orders")]
[Authorize(Roles = "Cashier,Manager")]
public class PosApiController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IMenuCacheService _menuCacheService;
    private readonly IHubContext<OrderHub> _hubContext;
    private readonly ILogger<PosApiController> _logger;

    public PosApiController(
        IOrderService orderService,
        IMenuCacheService menuCacheService,
        IHubContext<OrderHub> hubContext,
        ILogger<PosApiController> logger)
    {
        _orderService = orderService;
        _menuCacheService = menuCacheService;
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// GET /api/pos/orders/menu — Lấy thực đơn chi nhánh từ IMemoryCache để thu ngân thêm món khi sửa đơn.
    /// </summary>
    [HttpGet("menu")]
    public async Task<IActionResult> GetBranchMenu(CancellationToken cancellationToken)
    {
        var branchId = GetCurrentBranchId();
        var menu = await _menuCacheService.GetMenuByBranchAsync(branchId, cancellationToken);
        return Ok(menu);
    }

    /// <summary>
    /// GET /api/pos/orders — Lấy danh sách đơn hàng theo trạng thái và Số thứ tự (FIFO).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetOrders(
        [FromQuery] byte? status,
        [FromQuery] int? soThuTu,
        CancellationToken cancellationToken)
    {
        var branchId = GetCurrentBranchId();
        var orders = await _orderService.GetPosOrdersAsync(branchId, status, soThuTu, cancellationToken);
        return Ok(orders);
    }

    /// <summary>
    /// GET /api/pos/orders/{id} — Lấy chi tiết đơn hàng (kèm RowVersion) cho cột chi tiết POS.
    /// </summary>
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetOrderDetail(long id, CancellationToken cancellationToken)
    {
        var branchId = GetCurrentBranchId();
        var order = await _orderService.GetPosOrderDetailAsync(branchId, id, cancellationToken);
        return Ok(order);
    }

    /// <summary>
    /// PUT /api/pos/orders/{id} — Thu ngân chỉnh sửa món, số lượng, ghi chú (kèm RowVersion).
    /// </summary>
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Cashier")]
    public async Task<IActionResult> UpdateOrder(
        long id,
        [FromBody] UpdateOrderDto request,
        CancellationToken cancellationToken)
    {
        var branchId = GetCurrentBranchId();
        var cashierId = GetCurrentCashierId();

        // 1. Cập nhật đơn trong Transaction kèm kiểm tra RowVersion
        var updatedOrder = await _orderService.UpdateOrderByCashierAsync(
            branchId,
            id,
            cashierId,
            request,
            cancellationToken);

        // 2. Chỉ đẩy SignalR sau khi commit thành công
        await _hubContext.Clients
            .Groups(OrderHubGroups.Pos(branchId), OrderHubGroups.Order(updatedOrder.OrderId))
            .SendAsync(
                OrderHubEvents.OrderUpdated,
                new
                {
                    orderId = updatedOrder.OrderId,
                    soThuTu = updatedOrder.SoThuTu,
                    loaiDon = updatedOrder.LoaiDon,
                    ghiChuChung = updatedOrder.GhiChuChung,
                    items = updatedOrder.Items,
                    tongTienTamTinh = updatedOrder.TongTienTamTinh,
                    rowVersion = updatedOrder.RowVersion
                },
                cancellationToken);

        return Ok(updatedOrder);
    }

    /// <summary>
    /// POST /api/pos/orders/{id}/confirm — Thu ngân xác nhận đơn để chuyển sang khâu chế biến.
    /// </summary>
    [HttpPost("{id:long}/confirm")]
    [Authorize(Roles = "Cashier")]
    public async Task<IActionResult> ConfirmOrder(
        long id,
        [FromBody] ConfirmOrderDto request,
        CancellationToken cancellationToken)
    {
        var branchId = GetCurrentBranchId();
        var cashierId = GetCurrentCashierId();

        // 1. Commit chuyển trạng thái DaXacNhan
        var confirmedOrder = await _orderService.ConfirmOrderAsync(
            branchId,
            id,
            cashierId,
            request.RowVersion,
            cancellationToken);

        // 2. Chỉ đẩy SignalR sau khi commit thành công
        await _hubContext.Clients
            .Groups(OrderHubGroups.Kds(branchId), OrderHubGroups.Order(confirmedOrder.OrderId))
            .SendAsync(
                OrderHubEvents.OrderConfirmed,
                new
                {
                    orderId = confirmedOrder.OrderId,
                    soThuTu = confirmedOrder.SoThuTu,
                    items = confirmedOrder.Items,
                    ghiChuChung = confirmedOrder.GhiChuChung,
                    trangThaiDon = confirmedOrder.TrangThaiDon,
                    rowVersion = confirmedOrder.RowVersion
                },
                cancellationToken);

        await _hubContext.Clients
            .Groups(OrderHubGroups.Pos(branchId), OrderHubGroups.Order(confirmedOrder.OrderId))
            .SendAsync(
                OrderHubEvents.OrderStatusUpdated,
                new
                {
                    orderId = confirmedOrder.OrderId,
                    soThuTu = confirmedOrder.SoThuTu,
                    trangThaiDon = confirmedOrder.TrangThaiDon,
                    updatedItems = confirmedOrder.Items,
                    rowVersion = confirmedOrder.RowVersion
                },
                cancellationToken);

        return Ok(confirmedOrder);
    }

    /// <summary>
    /// POST /api/pos/orders/{id}/cancel — Hủy đơn hàng khi đang ở trạng thái Chờ xác nhận (ghi Audit Log).
    /// </summary>
    [HttpPost("{id:long}/cancel")]
    [Authorize(Roles = "Cashier,Manager")]
    public async Task<IActionResult> CancelOrder(
        long id,
        [FromBody] CancelOrderDto request,
        CancellationToken cancellationToken)
    {
        var branchId = GetCurrentBranchId();
        var cashierId = GetCurrentCashierId();

        // 1. Commit chuyển trạng thái DaHuy
        var canceledOrder = await _orderService.CancelOrderAsync(
            branchId,
            id,
            cashierId,
            request.Reason,
            request.RowVersion,
            cancellationToken);

        // Ghi Audit Log cho hành động hủy đơn
        _logger.LogWarning(
            "AUDIT: Order #{OrderId} (SoThuTu={SoThuTu}, Branch={BranchId}) canceled by Staff #{CashierId}. Reason: {Reason}",
            canceledOrder.OrderId,
            canceledOrder.SoThuTu,
            branchId,
            cashierId,
            request.Reason);

        // 2. Chỉ đẩy SignalR sau khi commit thành công
        await _hubContext.Clients
            .Groups(OrderHubGroups.Pos(branchId), OrderHubGroups.Order(canceledOrder.OrderId))
            .SendAsync(
                OrderHubEvents.OrderStatusUpdated,
                new
                {
                    orderId = canceledOrder.OrderId,
                    soThuTu = canceledOrder.SoThuTu,
                    trangThaiDon = canceledOrder.TrangThaiDon,
                    updatedItems = canceledOrder.Items,
                    rowVersion = canceledOrder.RowVersion
                },
                cancellationToken);

        return Ok(canceledOrder);
    }

    private int GetCurrentBranchId()
    {
        var branchClaim = User.FindFirstValue("BranchId");
        return int.TryParse(branchClaim, out var branchId) && branchId > 0 ? branchId : 1;
    }

    private int GetCurrentCashierId()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idClaim, out var cashierId) && cashierId > 0 ? cashierId : 1;
    }
}
