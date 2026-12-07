using HuyBeo.Order.DataAccess.Entities;
using HuyBeo.Order.DataAccess.Entities.Enums;

namespace HuyBeo.Order.DataAccess.Repositories.Interfaces;

public interface IOrderRepository : IGenericRepository<DonHang>
{
    Task<DonHang?> GetOrderWithDetailsAsync(long orderId, int branchId, CancellationToken cancellationToken = default);
    Task<IEnumerable<DonHang>> GetActiveOrdersByBranchAsync(
        int branchId,
        TrangThaiDon? status = null,
        int? soThuTu = null,
        CancellationToken cancellationToken = default);
    Task<int> GenerateNextQueueNumberAsync(int branchId, DateTime businessDate, CancellationToken cancellationToken = default);
    Task<PhienOrder?> GetValidSessionByTokenAsync(string maToken, CancellationToken cancellationToken = default);
    void SetOriginalRowVersion(DonHang entity, byte[] rowVersion);
}
