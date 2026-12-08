using HuyBeo.Order.Business.DTOs.Menu;
using HuyBeo.Order.Business.DTOs.Order;

namespace HuyBeo.Order.Business.Interfaces;

public interface IOrderService
{
    // SUC-01: Khách hàng
    Task<QrSessionDto> ValidateQrTokenAsync(string qrToken, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuCategoryDto>> GetCustomerMenuAsync(string qrToken, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> CreateCustomerOrderAsync(string qrToken, CreateOrderDto request, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> GetOrderTrackingAsync(string qrToken, long orderId, CancellationToken cancellationToken = default);

    // SUC-02: Thu ngân (POS)
    Task<IReadOnlyList<OrderSummaryDto>> GetPosOrdersAsync(
        int branchId,
        byte? status = null,
        int? soThuTu = null,
        CancellationToken cancellationToken = default);
    Task<OrderDetailDto> GetPosOrderDetailAsync(int branchId, long orderId, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> UpdateOrderByCashierAsync(
        int branchId,
        long orderId,
        int cashierId,
        UpdateOrderDto request,
        CancellationToken cancellationToken = default);
    Task<OrderDetailDto> ConfirmOrderAsync(
        int branchId,
        long orderId,
        int cashierId,
        byte[] rowVersion,
        CancellationToken cancellationToken = default);
    Task<OrderDetailDto> CancelOrderAsync(
        int branchId,
        long orderId,
        int cashierId,
        string reason,
        byte[] rowVersion,
        CancellationToken cancellationToken = default);
}
