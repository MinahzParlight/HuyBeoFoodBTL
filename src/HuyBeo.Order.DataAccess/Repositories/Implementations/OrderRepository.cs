using HuyBeo.Order.DataAccess.Context;
using HuyBeo.Order.DataAccess.Entities;
using HuyBeo.Order.DataAccess.Entities.Enums;
using HuyBeo.Order.DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HuyBeo.Order.DataAccess.Repositories.Implementations;

public class OrderRepository : GenericRepository<DonHang>, IOrderRepository
{
    public OrderRepository(HuyBeoDbContext context) : base(context)
    {
    }

    public async Task<DonHang?> GetOrderWithDetailsAsync(
        long orderId,
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DonHangs
            .Include(d => d.PhienOrder)
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.MonAn)
            .FirstOrDefaultAsync(d => d.OrderId == orderId && d.BranchId == branchId, cancellationToken);
    }

    public async Task<IEnumerable<DonHang>> GetActiveOrdersByBranchAsync(
        int branchId,
        TrangThaiDon? status = null,
        int? soThuTu = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.DonHangs
            .AsNoTracking()
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.MonAn)
            .Where(d => d.BranchId == branchId);

        if (status.HasValue)
        {
            query = query.Where(d => d.TrangThaiDon == status.Value);
        }

        if (soThuTu.HasValue)
        {
            query = query.Where(d => d.SoThuTu == soThuTu.Value);
        }

        // Sắp xếp FIFO theo ThoiGianTao tăng dần cho POS
        return await query
            .OrderBy(d => d.ThoiGianTao)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GenerateNextQueueNumberAsync(
        int branchId,
        DateTime businessDate,
        CancellationToken cancellationToken = default)
    {
        var startOfDay = businessDate.Date;
        var endOfDay = startOfDay.AddDays(1);

        // Dùng IgnoreQueryFilters để không tái sử dụng SoThuTu của đơn đã xóa mềm trong ngày
        var maxQueueNumber = await _context.DonHangs
            .IgnoreQueryFilters()
            .Where(d => d.BranchId == branchId
                        && d.ThoiGianTao >= startOfDay
                        && d.ThoiGianTao < endOfDay)
            .MaxAsync(d => (int?)d.SoThuTu, cancellationToken);

        return (maxQueueNumber ?? 0) + 1;
    }

    public async Task<PhienOrder?> GetValidSessionByTokenAsync(
        string maToken,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        return await _context.PhienOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.MaToken == maToken
                     && p.TrangThai == TrangThaiPhien.DangHoatDong
                     && p.ThoiGianHetHan > nowUtc,
                cancellationToken);
    }

    public void SetOriginalRowVersion(DonHang entity, byte[] rowVersion)
    {
        _context.Entry(entity).Property(e => e.RowVersion).OriginalValue = rowVersion;
    }
}
