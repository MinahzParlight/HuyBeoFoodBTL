using HuyBeo.Order.DataAccess.Entities;
using HuyBeo.Order.DataAccess.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace HuyBeo.Order.DataAccess.Context;

public class HuyBeoDbContext : DbContext
{
    public HuyBeoDbContext(DbContextOptions<HuyBeoDbContext> options) : base(options)
    {
    }

    public DbSet<ChiNhanh> ChiNhanhs => Set<ChiNhanh>();
    public DbSet<MonAn> MonAns => Set<MonAn>();
    public DbSet<PhienOrder> PhienOrders => Set<PhienOrder>();
    public DbSet<DonHang> DonHangs => Set<DonHang>();
    public DbSet<ChiTietDonHang> ChiTietDonHangs => Set<ChiTietDonHang>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. CHI_NHANH (Bảng tham chiếu)
        modelBuilder.Entity<ChiNhanh>(entity =>
        {
            entity.ToTable("CHI_NHANH");
            entity.HasKey(e => e.BranchId);

            entity.Property(e => e.TenChiNhanh)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.DiaChi)
                .HasMaxLength(500);

            entity.Property(e => e.DangHoatDong)
                .HasDefaultValue(true);
        });

        // 2. MON_AN (Bảng tham chiếu)
        modelBuilder.Entity<MonAn>(entity =>
        {
            entity.ToTable("MON_AN");
            entity.HasKey(e => e.MonAnId);

            entity.Property(e => e.TenDanhMuc)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(e => e.TenMon)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.MoTa)
                .HasMaxLength(500);

            entity.Property(e => e.DonGia)
                .HasColumnType("decimal(18,2)");

            entity.Property(e => e.HinhAnhUrl)
                .HasMaxLength(500);

            entity.Property(e => e.ConHang)
                .HasDefaultValue(true);

            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false);

            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.ChiNhanh)
                .WithMany(c => c.MonAns)
                .HasForeignKey(e => e.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 3. PHIEN_ORDER (Phiên gọi món QR)
        modelBuilder.Entity<PhienOrder>(entity =>
        {
            entity.ToTable("PHIEN_ORDER");
            entity.HasKey(e => e.PhienId);

            entity.Property(e => e.MaToken)
                .IsRequired()
                .HasMaxLength(128);

            entity.Property(e => e.ThoiGianTao)
                .HasColumnType("datetime2");

            entity.Property(e => e.ThoiGianHetHan)
                .HasColumnType("datetime2");

            entity.Property(e => e.TrangThai)
                .HasColumnType("tinyint");

            // Index xác thực token tức thời (NFR-08, NFR-15)
            entity.HasIndex(e => e.MaToken)
                .IsUnique()
                .HasDatabaseName("IX_PhienOrder_MaToken");

            entity.HasOne(e => e.ChiNhanh)
                .WithMany(c => c.PhienOrders)
                .HasForeignKey(e => e.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 4. DON_HANG (Đơn hàng)
        modelBuilder.Entity<DonHang>(entity =>
        {
            entity.ToTable("DON_HANG");
            entity.HasKey(e => e.OrderId);

            entity.Property(e => e.OrderId)
                .ValueGeneratedOnAdd();

            entity.Property(e => e.LoaiDon)
                .HasColumnType("tinyint");

            entity.Property(e => e.TrangThaiDon)
                .HasColumnType("tinyint");

            entity.Property(e => e.TongTienTamTinh)
                .HasColumnType("decimal(18,2)");

            entity.Property(e => e.GhiChuChung)
                .HasMaxLength(500);

            entity.Property(e => e.ThoiGianTao)
                .HasColumnType("datetime2");

            entity.Property(e => e.ThoiGianCapNhat)
                .HasColumnType("datetime2");

            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false);

            // Optimistic Concurrency (NFR-01)
            entity.Property(e => e.RowVersion)
                .IsRowVersion();

            // Soft Delete Global Filter
            entity.HasQueryFilter(e => !e.IsDeleted);

            // Index tối ưu tra cứu POS & sắp xếp FIFO (NFR-15)
            entity.HasIndex(e => new { e.BranchId, e.ThoiGianTao, e.TrangThaiDon })
                .IsDescending(false, true, false)
                .HasDatabaseName("IX_DonHang_Branch_Date_Status");

            entity.HasOne(e => e.ChiNhanh)
                .WithMany(c => c.DonHangs)
                .HasForeignKey(e => e.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.PhienOrder)
                .WithMany(p => p.DonHangs)
                .HasForeignKey(e => e.PhienId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 5. CHI_TIET_DON_HANG (Chi tiết món trong đơn)
        modelBuilder.Entity<ChiTietDonHang>(entity =>
        {
            entity.ToTable("CHI_TIET_DON_HANG", t =>
                t.HasCheckConstraint("CK_ChiTietDonHang_SoLuong", "[SoLuong] > 0"));

            entity.HasKey(e => e.OrderDetailId);

            entity.Property(e => e.OrderDetailId)
                .ValueGeneratedOnAdd();

            entity.Property(e => e.DonGiaTaiThoiDiem)
                .HasColumnType("decimal(18,2)");

            entity.Property(e => e.GhiChuMon)
                .HasMaxLength(300);

            entity.Property(e => e.TrangThaiCheBien)
                .HasColumnType("tinyint");

            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false);

            // Optimistic Concurrency (NFR-01)
            entity.Property(e => e.RowVersion)
                .IsRowVersion();

            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.DonHang)
                .WithMany(d => d.ChiTietDonHangs)
                .HasForeignKey(e => e.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.MonAn)
                .WithMany(m => m.ChiTietDonHangs)
                .HasForeignKey(e => e.MonAnId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        SeedInitialData(modelBuilder);
    }

    private static void SeedInitialData(ModelBuilder modelBuilder)
    {
        // Seed 1 chi nhánh mặc định
        modelBuilder.Entity<ChiNhanh>().HasData(
            new ChiNhanh
            {
                BranchId = 1,
                TenChiNhanh = "Huy Béo Food - Chi nhánh 1",
                DiaChi = "123 Nguyễn Trãi, Thanh Xuân, Hà Nội",
                DangHoatDong = true
            }
        );

        // Seed 8 món ăn mẫu (nhiều danh mục, có món còn hàng & 1 món hết hàng để test UI)
        modelBuilder.Entity<MonAn>().HasData(
            new MonAn
            {
                MonAnId = 1,
                BranchId = 1,
                TenDanhMuc = "Món chính",
                TenMon = "Phở bò tái chín",
                MoTa = "Nước dùng ninh xương 12 giờ, thịt bò tươi mềm",
                DonGia = 50000m,
                HinhAnhUrl = "/images/menu/pho-bo.jpg",
                ConHang = true,
                IsDeleted = false
            },
            new MonAn
            {
                MonAnId = 2,
                BranchId = 1,
                TenDanhMuc = "Món chính",
                TenMon = "Bún chả Hà Nội",
                MoTa = "Chả nướng than hoa, nước chấm đu đủ xanh",
                DonGia = 45000m,
                HinhAnhUrl = "/images/menu/bun-cha.jpg",
                ConHang = true,
                IsDeleted = false
            },
            new MonAn
            {
                MonAnId = 3,
                BranchId = 1,
                TenDanhMuc = "Món chính",
                TenMon = "Cơm tấm sườn bì chả",
                MoTa = "Sườn nướng mật ong, bì thính, chả trứng hấp",
                DonGia = 55000m,
                HinhAnhUrl = "/images/menu/com-tam.jpg",
                ConHang = true,
                IsDeleted = false
            },
            new MonAn
            {
                MonAnId = 4,
                BranchId = 1,
                TenDanhMuc = "Món chính",
                TenMon = "Bún bò Huế đặc biệt",
                MoTa = "Giò heo, chả cua, nạm bò chuẩn vị Huế",
                DonGia = 55000m,
                HinhAnhUrl = "/images/menu/bun-bo-hue.jpg",
                ConHang = true,
                IsDeleted = false
            },
            new MonAn
            {
                MonAnId = 5,
                BranchId = 1,
                TenDanhMuc = "Món phụ",
                TenMon = "Nem rán giòn (3 chiếc)",
                MoTa = "Nhân thịt, mộc nhĩ, miến dong chiên vàng giòn",
                DonGia = 25000m,
                HinhAnhUrl = "/images/menu/nem-ran.jpg",
                ConHang = true,
                IsDeleted = false
            },
            new MonAn
            {
                MonAnId = 6,
                BranchId = 1,
                TenDanhMuc = "Món phụ",
                TenMon = "Quẩy nóng giòn",
                MoTa = "Ăn kèm phở hoặc bún",
                DonGia = 10000m,
                HinhAnhUrl = "/images/menu/quay-nong.jpg",
                ConHang = false, // Test trạng thái hết món trên UI
                IsDeleted = false
            },
            new MonAn
            {
                MonAnId = 7,
                BranchId = 1,
                TenDanhMuc = "Đồ uống",
                TenMon = "Trà đá",
                MoTa = "Trà mạn ướp hoa nhài mát lạnh",
                DonGia = 5000m,
                HinhAnhUrl = "/images/menu/tra-da.jpg",
                ConHang = true,
                IsDeleted = false
            },
            new MonAn
            {
                MonAnId = 8,
                BranchId = 1,
                TenDanhMuc = "Đồ uống",
                TenMon = "Trà chanh mật ong",
                MoTa = "Chanh tươi, mật ong nguyên chất",
                DonGia = 20000m,
                HinhAnhUrl = "/images/menu/tra-chanh.jpg",
                ConHang = true,
                IsDeleted = false
            }
        );

        // Seed 1 phiên QR hợp lệ để test ngay SUC-01
        modelBuilder.Entity<PhienOrder>().HasData(
            new PhienOrder
            {
                PhienId = new Guid("11111111-1111-1111-1111-111111111111"),
                BranchId = 1,
                MaToken = "QR-HUYBEO-CN1-TEST2026",
                ThoiGianTao = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                ThoiGianHetHan = new DateTime(2027, 12, 31, 23, 59, 59, DateTimeKind.Utc),
                TrangThai = TrangThaiPhien.DangHoatDong
            }
        );
    }
}
