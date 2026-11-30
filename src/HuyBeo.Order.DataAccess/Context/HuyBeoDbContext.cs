using Microsoft.EntityFrameworkCore;

namespace HuyBeo.Order.DataAccess.Context;

public class HuyBeoDbContext : DbContext
{
    public HuyBeoDbContext(DbContextOptions<HuyBeoDbContext> options) : base(options)
    {
    }

    // DbSet sẽ được bổ sung khi khởi tạo Entities (PhienOrder, DonHang, ChiTietDonHang, ...)
}
