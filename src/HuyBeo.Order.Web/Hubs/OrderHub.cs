using HuyBeo.Order.Business.Exceptions;
using HuyBeo.Order.Business.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HuyBeo.Order.Web.Hubs;

public static class OrderHubGroups
{
    public static string Pos(int branchId) => $"POS_{branchId}";
    public static string Order(long orderId) => $"Order_{orderId}";
    public static string Kds(int branchId) => $"KDS_{branchId}";
}

public static class OrderHubEvents
{
    public const string NewOrder = "NewOrder";
    public const string OrderUpdated = "OrderUpdated";
    public const string OrderConfirmed = "OrderConfirmed";
    public const string OrderStatusUpdated = "OrderStatusUpdated";
}

/// <summary>
/// SignalR Hub (/hubs/order) đồng bộ trạng thái đơn hàng theo thời gian thực cho POS và Khách hàng (NFR-03, NFR-16).
/// </summary>
public class OrderHub : Hub
{
    private readonly IOrderService _orderService;
    private readonly ILogger<OrderHub> _logger;

    public OrderHub(IOrderService orderService, ILogger<OrderHub> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    /// <summary>
    /// Thu ngân tham gia nhóm POS theo chi nhánh để nhận sự kiện đơn mới & cập nhật đơn (SUC-02).
    /// </summary>
    [Authorize(Roles = "Cashier,Manager")]
    public async Task JoinPosGroup(int branchId)
    {
        if (branchId <= 0)
        {
            throw new HubException("Mã chi nhánh không hợp lệ.");
        }

        var groupName = OrderHubGroups.Pos(branchId);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation("Connection {ConnectionId} joined group {GroupName}", Context.ConnectionId, groupName);
    }

    /// <summary>
    /// Thu ngân rời nhóm POS chi nhánh.
    /// </summary>
    [Authorize(Roles = "Cashier,Manager")]
    public Task LeavePosGroup(int branchId)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, OrderHubGroups.Pos(branchId));
    }

    /// <summary>
    /// Khách hàng tham gia nhóm theo dõi đúng đơn hàng thuộc phiên QR của mình (SUC-01, NFR-08).
    /// </summary>
    public Task JoinOrderGroup(long orderId, string qrToken)
    {
        return JoinOrderGroupInternalAsync(orderId, qrToken);
    }

    /// <summary>
    /// Alias tương thích với hợp đồng Frontend (signalr-client.js: JoinOrderTracking).
    /// </summary>
    public Task JoinOrderTracking(long orderId, string qrToken)
    {
        return JoinOrderGroupInternalAsync(orderId, qrToken);
    }

    /// <summary>
    /// Khách hàng rời nhóm theo dõi đơn hàng.
    /// </summary>
    public Task LeaveOrderGroup(long orderId)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, OrderHubGroups.Order(orderId));
    }

    private async Task JoinOrderGroupInternalAsync(long orderId, string qrToken)
    {
        if (orderId <= 0 || string.IsNullOrWhiteSpace(qrToken))
        {
            throw new HubException("Thiếu mã đơn hàng hoặc mã phiên QR hợp lệ.");
        }

        try
        {
            // Xác thực MaToken còn hạn và đơn hàng thuộc đúng PhienId của khách (NFR-08)
            await _orderService.GetOrderTrackingAsync(qrToken, orderId, Context.ConnectionAborted);
        }
        catch (OrderBusinessException ex)
        {
            throw new HubException(ex.Message);
        }

        var groupName = OrderHubGroups.Order(orderId);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation("Connection {ConnectionId} joined group {GroupName}", Context.ConnectionId, groupName);
    }
}
