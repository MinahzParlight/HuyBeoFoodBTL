using HuyBeo.Order.Business.DTOs.Menu;
using HuyBeo.Order.Business.DTOs.Order;
using HuyBeo.Order.Business.Exceptions;
using HuyBeo.Order.Business.Interfaces;
using HuyBeo.Order.DataAccess.Entities;
using HuyBeo.Order.DataAccess.Entities.Enums;
using HuyBeo.Order.DataAccess.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace HuyBeo.Order.Business.Services;

public class OrderService : IOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMenuCacheService _menuCacheService;

    public OrderService(IUnitOfWork unitOfWork, IMenuCacheService menuCacheService)
    {
        _unitOfWork = unitOfWork;
        _menuCacheService = menuCacheService;
    }

    // ==================== SUC-01: KHÁCH HÀNG ====================

    public async Task<QrSessionDto> ValidateQrTokenAsync(
        string qrToken,
        CancellationToken cancellationToken = default)
    {
        var session = await ValidateQrSessionAsync(qrToken, cancellationToken);
        return new QrSessionDto
        {
            PhienId = session.PhienId,
            BranchId = session.BranchId,
            MaToken = session.MaToken,
            ThoiGianHetHan = session.ThoiGianHetHan
        };
    }

    public async Task<IReadOnlyList<MenuCategoryDto>> GetCustomerMenuAsync(
        string qrToken,
        CancellationToken cancellationToken = default)
    {
        var session = await ValidateQrSessionAsync(qrToken, cancellationToken);
        return await _menuCacheService.GetMenuByBranchAsync(session.BranchId, cancellationToken);
    }

    public async Task<OrderDetailDto> CreateCustomerOrderAsync(
        string qrToken,
        CreateOrderDto request,
        CancellationToken cancellationToken = default)
    {
        var session = await ValidateQrSessionAsync(qrToken, cancellationToken);

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new OrderBusinessException("Đơn hàng phải có ít nhất 1 món ăn.");
        }

        // Kiểm tra món hợp lệ & lấy đơn giá chính thức từ IMemoryCache (không tin giá từ client)
        var menuMap = await _menuCacheService.GetMenuItemsMapByBranchAsync(session.BranchId, cancellationToken);
        var (chiTietList, tongTienTamTinh) = BuildValidatedOrderItems(request.Items, menuMap);

        var createdOrder = await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var nowUtc = DateTime.UtcNow;
            var soThuTu = await _unitOfWork.Orders.GenerateNextQueueNumberAsync(
                session.BranchId,
                nowUtc,
                cancellationToken);

            var donHang = new DonHang
            {
                BranchId = session.BranchId,
                PhienId = session.PhienId,
                SoThuTu = soThuTu,
                LoaiDon = (LoaiDon)request.LoaiDon,
                TrangThaiDon = TrangThaiDon.ChoXacNhan,
                TongTienTamTinh = tongTienTamTinh,
                GhiChuChung = NormalizeNote(request.GhiChuChung),
                ThoiGianTao = nowUtc,
                ThoiGianCapNhat = nowUtc,
                IsDeleted = false,
                ChiTietDonHangs = chiTietList
            };

            await _unitOfWork.Orders.AddAsync(donHang, cancellationToken);
            return donHang;
        }, cancellationToken);

        return MapToOrderDetailDto(createdOrder, menuMap);
    }

    public async Task<OrderDetailDto> GetOrderTrackingAsync(
        string qrToken,
        long orderId,
        CancellationToken cancellationToken = default)
    {
        var session = await ValidateQrSessionAsync(qrToken, cancellationToken);

        var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(orderId, session.BranchId, cancellationToken);
        if (order is null)
        {
            throw new OrderNotFoundException(orderId);
        }

        // Bảo mật NFR-08: Khách chỉ được xem đơn thuộc đúng PhienId của mình
        if (order.PhienId != session.PhienId)
        {
            throw new ForbiddenAccessException("Bạn không có quyền theo dõi đơn hàng này.");
        }

        return MapToOrderDetailDto(order);
    }

    // ==================== SUC-02: THU NGÂN (POS) ====================

    public async Task<IReadOnlyList<OrderSummaryDto>> GetPosOrdersAsync(
        int branchId,
        byte? status = null,
        int? soThuTu = null,
        CancellationToken cancellationToken = default)
    {
        TrangThaiDon? parsedStatus = null;
        if (status.HasValue)
        {
            if (!Enum.IsDefined(typeof(TrangThaiDon), status.Value))
            {
                throw new OrderBusinessException("Trạng thái đơn hàng không hợp lệ.");
            }

            parsedStatus = (TrangThaiDon)status.Value;
        }

        var orders = await _unitOfWork.Orders.GetActiveOrdersByBranchAsync(
            branchId,
            parsedStatus,
            soThuTu,
            cancellationToken);

        return orders.Select(d => new OrderSummaryDto
        {
            OrderId = d.OrderId,
            SoThuTu = d.SoThuTu,
            LoaiDon = (byte)d.LoaiDon,
            TrangThaiDon = (byte)d.TrangThaiDon,
            TongTienTamTinh = d.TongTienTamTinh,
            TongSoMon = d.ChiTietDonHangs.Where(ct => !ct.IsDeleted).Sum(ct => ct.SoLuong),
            ThoiGianTao = d.ThoiGianTao,
            RowVersion = d.RowVersion
        }).ToList().AsReadOnly();
    }

    public async Task<OrderDetailDto> GetPosOrderDetailAsync(
        int branchId,
        long orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(orderId, branchId, cancellationToken);
        if (order is null)
        {
            throw new OrderNotFoundException(orderId);
        }

        return MapToOrderDetailDto(order);
    }

    public async Task<OrderDetailDto> UpdateOrderByCashierAsync(
        int branchId,
        long orderId,
        int cashierId,
        UpdateOrderDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateRowVersion(request.RowVersion);

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new OrderBusinessException("Đơn hàng phải có ít nhất 1 món ăn.");
        }

        var menuMap = await _menuCacheService.GetMenuItemsMapByBranchAsync(branchId, cancellationToken);
        var (newItems, newTotal) = BuildValidatedOrderItems(request.Items, menuMap);

        try
        {
            var updatedOrder = await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(orderId, branchId, cancellationToken);
                if (order is null)
                {
                    throw new OrderNotFoundException(orderId);
                }

                if (order.TrangThaiDon != TrangThaiDon.ChoXacNhan)
                {
                    throw new OrderBusinessException("Chỉ có thể chỉnh sửa đơn hàng đang ở trạng thái Chờ xác nhận.");
                }

                // Gắn RowVersion gốc từ client để EF Core kiểm soát xung đột đồng thời (NFR-01)
                _unitOfWork.Orders.SetOriginalRowVersion(order, request.RowVersion);

                order.LoaiDon = (LoaiDon)request.LoaiDon;
                order.GhiChuChung = NormalizeNote(request.GhiChuChung);
                order.TongTienTamTinh = newTotal;
                order.ThoiGianCapNhat = DateTime.UtcNow;

                // Soft delete danh sách món cũ và thêm danh sách món mới
                foreach (var oldItem in order.ChiTietDonHangs)
                {
                    oldItem.IsDeleted = true;
                }

                foreach (var item in newItems)
                {
                    item.OrderId = order.OrderId;
                    order.ChiTietDonHangs.Add(item);
                }

                return order;
            }, cancellationToken);

            return MapToOrderDetailDto(updatedOrder, menuMap);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException();
        }
    }

    public async Task<OrderDetailDto> ConfirmOrderAsync(
        int branchId,
        long orderId,
        int cashierId,
        byte[] rowVersion,
        CancellationToken cancellationToken = default)
    {
        ValidateRowVersion(rowVersion);

        try
        {
            var confirmedOrder = await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(orderId, branchId, cancellationToken);
                if (order is null)
                {
                    throw new OrderNotFoundException(orderId);
                }

                if (order.TrangThaiDon != TrangThaiDon.ChoXacNhan)
                {
                    throw new OrderBusinessException("Chỉ có thể xác nhận đơn hàng đang ở trạng thái Chờ xác nhận.");
                }

                _unitOfWork.Orders.SetOriginalRowVersion(order, rowVersion);

                order.TrangThaiDon = TrangThaiDon.DaXacNhan;
                order.NguoiXacNhanId = cashierId;
                order.ThoiGianCapNhat = DateTime.UtcNow;

                return order;
            }, cancellationToken);

            return MapToOrderDetailDto(confirmedOrder);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException();
        }
    }

    public async Task<OrderDetailDto> CancelOrderAsync(
        int branchId,
        long orderId,
        int cashierId,
        string reason,
        byte[] rowVersion,
        CancellationToken cancellationToken = default)
    {
        ValidateRowVersion(rowVersion);

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new OrderBusinessException("Vui lòng nhập lý do hủy đơn hàng.");
        }

        try
        {
            var canceledOrder = await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(orderId, branchId, cancellationToken);
                if (order is null)
                {
                    throw new OrderNotFoundException(orderId);
                }

                if (order.TrangThaiDon != TrangThaiDon.ChoXacNhan)
                {
                    throw new OrderBusinessException("Chỉ có thể hủy đơn hàng khi chưa được xác nhận/chế biến.");
                }

                _unitOfWork.Orders.SetOriginalRowVersion(order, rowVersion);

                order.TrangThaiDon = TrangThaiDon.DaHuy;
                order.NguoiXacNhanId = cashierId;
                order.ThoiGianCapNhat = DateTime.UtcNow;

                var cancelNote = $"[Hủy bởi NV #{cashierId}]: {reason.Trim()}";
                order.GhiChuChung = string.IsNullOrWhiteSpace(order.GhiChuChung)
                    ? cancelNote
                    : $"{order.GhiChuChung} | {cancelNote}";

                if (order.GhiChuChung.Length > 500)
                {
                    order.GhiChuChung = order.GhiChuChung[..500];
                }

                return order;
            }, cancellationToken);

            return MapToOrderDetailDto(canceledOrder);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException();
        }
    }

    // ==================== PRIVATE HELPERS ====================

    private async Task<PhienOrder> ValidateQrSessionAsync(string qrToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(qrToken))
        {
            throw new InvalidTokenException();
        }

        var session = await _unitOfWork.Orders.GetValidSessionByTokenAsync(qrToken.Trim(), cancellationToken);
        if (session is null)
        {
            throw new InvalidTokenException();
        }

        return session;
    }

    private static void ValidateRowVersion(byte[]? rowVersion)
    {
        if (rowVersion is null || rowVersion.Length == 0)
        {
            throw new OrderBusinessException("Thiếu RowVersion để kiểm soát đồng thời.");
        }
    }

    private static (List<ChiTietDonHang> Items, decimal TotalAmount) BuildValidatedOrderItems(
        IEnumerable<OrderItemRequestDto> requestedItems,
        IReadOnlyDictionary<int, MenuItemDto> menuMap)
    {
        var chiTietList = new List<ChiTietDonHang>();
        decimal totalAmount = 0m;

        foreach (var reqItem in requestedItems)
        {
            if (reqItem.SoLuong <= 0)
            {
                throw new OrderBusinessException("Số lượng món ăn phải lớn hơn 0.");
            }

            if (!menuMap.TryGetValue(reqItem.MonAnId, out var menuItem))
            {
                throw new OrderBusinessException($"Món ăn (ID: {reqItem.MonAnId}) không tồn tại trong thực đơn chi nhánh.");
            }

            if (!menuItem.ConHang)
            {
                throw new OrderBusinessException($"Món '{menuItem.TenMon}' hiện đã hết hàng.");
            }

            chiTietList.Add(new ChiTietDonHang
            {
                MonAnId = menuItem.MonAnId,
                SoLuong = reqItem.SoLuong,
                DonGiaTaiThoiDiem = menuItem.DonGia,
                GhiChuMon = NormalizeNote(reqItem.GhiChuMon),
                TrangThaiCheBien = TrangThaiCheBien.ChoBep,
                IsDeleted = false
            });

            totalAmount += menuItem.DonGia * reqItem.SoLuong;
        }

        return (chiTietList, totalAmount);
    }

    private static string? NormalizeNote(string? note)
    {
        return string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    private static OrderDetailDto MapToOrderDetailDto(
        DonHang order,
        IReadOnlyDictionary<int, MenuItemDto>? menuMap = null)
    {
        return new OrderDetailDto
        {
            OrderId = order.OrderId,
            BranchId = order.BranchId,
            SoThuTu = order.SoThuTu,
            LoaiDon = (byte)order.LoaiDon,
            TrangThaiDon = (byte)order.TrangThaiDon,
            TongTienTamTinh = order.TongTienTamTinh,
            GhiChuChung = order.GhiChuChung,
            NguoiXacNhanId = order.NguoiXacNhanId,
            ThoiGianTao = order.ThoiGianTao,
            ThoiGianCapNhat = order.ThoiGianCapNhat,
            RowVersion = order.RowVersion,
            Items = order.ChiTietDonHangs
                .Where(ct => !ct.IsDeleted)
                .Select(ct => new OrderItemDto
                {
                    OrderDetailId = ct.OrderDetailId,
                    MonAnId = ct.MonAnId,
                    TenMon = ct.MonAn?.TenMon
                             ?? (menuMap is not null && menuMap.TryGetValue(ct.MonAnId, out var m) ? m.TenMon : string.Empty),
                    SoLuong = ct.SoLuong,
                    DonGiaTaiThoiDiem = ct.DonGiaTaiThoiDiem,
                    GhiChuMon = ct.GhiChuMon,
                    TrangThaiCheBien = (byte)ct.TrangThaiCheBien
                })
                .ToList()
        };
    }
}
