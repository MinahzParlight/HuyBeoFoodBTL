using HuyBeo.Order.DataAccess.Repositories.Interfaces;

namespace HuyBeo.Order.DataAccess.UnitOfWork;

public interface IUnitOfWork : IDisposable, IAsyncDisposable
{
    IOrderRepository Orders { get; }
    IMenuItemRepository MenuItems { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Thực thi khối lệnh trong Transaction tương thích với EF Core EnableRetryOnFailure.
    /// </summary>
    Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken cancellationToken = default);

    /// <summary>
    /// Thực thi khối lệnh trả về kết quả trong Transaction tương thích với EF Core EnableRetryOnFailure.
    /// </summary>
    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> action, CancellationToken cancellationToken = default);
}
