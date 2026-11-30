using HuyBeo.Order.DataAccess.Entities;

namespace HuyBeo.Order.DataAccess.Repositories.Interfaces;

public interface IMenuItemRepository : IGenericRepository<MonAn>
{
    Task<IEnumerable<MonAn>> GetMenuByBranchAsync(int branchId, CancellationToken cancellationToken = default);
    Task<IEnumerable<MonAn>> GetByIdsAsync(int branchId, IEnumerable<int> monAnIds, CancellationToken cancellationToken = default);
}
