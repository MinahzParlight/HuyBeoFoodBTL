using HuyBeo.Order.DataAccess.Context;
using HuyBeo.Order.DataAccess.Entities;
using HuyBeo.Order.DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HuyBeo.Order.DataAccess.Repositories.Implementations;

public class MenuItemRepository : GenericRepository<MonAn>, IMenuItemRepository
{
    public MenuItemRepository(HuyBeoDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<MonAn>> GetMenuByBranchAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return await _context.MonAns
            .AsNoTracking()
            .Where(m => m.BranchId == branchId)
            .OrderBy(m => m.TenDanhMuc)
            .ThenBy(m => m.TenMon)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<MonAn>> GetByIdsAsync(
        int branchId,
        IEnumerable<int> monAnIds,
        CancellationToken cancellationToken = default)
    {
        var idList = monAnIds.Distinct().ToList();
        if (idList.Count == 0)
        {
            return Enumerable.Empty<MonAn>();
        }

        return await _context.MonAns
            .AsNoTracking()
            .Where(m => m.BranchId == branchId && idList.Contains(m.MonAnId))
            .ToListAsync(cancellationToken);
    }
}
