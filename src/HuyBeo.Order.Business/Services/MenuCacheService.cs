using System.Collections.Concurrent;
using HuyBeo.Order.Business.DTOs.Menu;
using HuyBeo.Order.Business.Interfaces;
using HuyBeo.Order.DataAccess.Repositories.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace HuyBeo.Order.Business.Services;

public class MenuCacheService : IMenuCacheService
{
    private const int DefaultCacheMinutes = 10;
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> BranchLocks = new();

    private readonly IMemoryCache _cache;
    private readonly IMenuItemRepository _menuItemRepository;
    private readonly int _cacheMinutes;

    public MenuCacheService(
        IMemoryCache cache,
        IMenuItemRepository menuItemRepository,
        IConfiguration configuration)
    {
        _cache = cache;
        _menuItemRepository = menuItemRepository;

        _cacheMinutes = int.TryParse(configuration["CacheSettings:MenuCacheMinutes"], out var parsed) && parsed > 0
            ? parsed
            : DefaultCacheMinutes;
    }

    public async Task<IReadOnlyList<MenuCategoryDto>> GetMenuByBranchAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = GetCacheKey(branchId);

        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<MenuCategoryDto>? cachedMenu)
            && cachedMenu is not null)
        {
            return cachedMenu;
        }

        // Khóa theo từng chi nhánh để tránh cache stampede khi nhiều khách quét QR cùng lúc (NFR-15)
        var branchLock = BranchLocks.GetOrAdd(branchId, _ => new SemaphoreSlim(1, 1));
        await branchLock.WaitAsync(cancellationToken);

        try
        {
            if (_cache.TryGetValue(cacheKey, out cachedMenu) && cachedMenu is not null)
            {
                return cachedMenu;
            }

            var entities = await _menuItemRepository.GetMenuByBranchAsync(branchId, cancellationToken);

            var categories = entities
                .GroupBy(m => m.TenDanhMuc)
                .Select(group => new MenuCategoryDto
                {
                    TenDanhMuc = group.Key,
                    Items = group.Select(m => new MenuItemDto
                    {
                        MonAnId = m.MonAnId,
                        TenMon = m.TenMon,
                        MoTa = m.MoTa,
                        DonGia = m.DonGia,
                        HinhAnhUrl = m.HinhAnhUrl,
                        ConHang = m.ConHang
                    }).ToList()
                })
                .ToList()
                .AsReadOnly();

            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_cacheMinutes),
                Priority = CacheItemPriority.High
            };

            _cache.Set<IReadOnlyList<MenuCategoryDto>>(cacheKey, categories, cacheOptions);
            return categories;
        }
        finally
        {
            branchLock.Release();
        }
    }

    public async Task<IReadOnlyDictionary<int, MenuItemDto>> GetMenuItemsMapByBranchAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        var categories = await GetMenuByBranchAsync(branchId, cancellationToken);

        return categories
            .SelectMany(c => c.Items)
            .ToDictionary(item => item.MonAnId);
    }

    public void InvalidateBranchMenu(int branchId)
    {
        _cache.Remove(GetCacheKey(branchId));
    }

    private static string GetCacheKey(int branchId) => $"hb_menu_branch_{branchId}";
}
