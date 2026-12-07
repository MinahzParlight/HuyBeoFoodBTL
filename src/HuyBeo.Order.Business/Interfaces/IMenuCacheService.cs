using HuyBeo.Order.Business.DTOs.Menu;

namespace HuyBeo.Order.Business.Interfaces;

public interface IMenuCacheService
{
    /// <summary>
    /// Lấy danh sách thực đơn theo danh mục của chi nhánh (ưu tiên đọc từ IMemoryCache).
    /// </summary>
    Task<IReadOnlyList<MenuCategoryDto>> GetMenuByBranchAsync(int branchId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy từ điển món ăn theo MonAnId của chi nhánh (phục vụ kiểm tra trạng thái còn/hết món & giá chính thức).
    /// </summary>
    Task<IReadOnlyDictionary<int, MenuItemDto>> GetMenuItemsMapByBranchAsync(int branchId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Xóa cache thực đơn của chi nhánh khi có cập nhật món ăn.
    /// </summary>
    void InvalidateBranchMenu(int branchId);
}
