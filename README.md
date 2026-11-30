# HuyBeo.OrderModule

Module **Quản lý Gọi món & Đơn hàng (Order Module)** thuộc hệ thống quản lý quán ăn **Huy Béo Food**.

- **SUC-01:** Khách hàng quét mã QR, xem thực đơn, gọi món & theo dõi trạng thái đơn theo thời gian thực.
- **SUC-02:** Nhân viên thu ngân tiếp nhận, chỉnh sửa & xác nhận/hủy đơn hàng trên POS.

## Kiến trúc tổng quan

Solution áp dụng **Layered Architecture** trên **.NET 9 (ASP.NET Core MVC / Web API + SignalR + EF Core)**:

```text
HuyBeo.OrderModule/
├── Architecture/                 # Tài liệu kiến trúc Backend & Frontend
└── src/
    ├── HuyBeo.Order.Web/         # Presentation (Razor Views, ES6 JS, CSS) + Application (Controllers, Middlewares, SignalR Hub)
    ├── HuyBeo.Order.Business/    # Business Logic Layer (DTOs, Interfaces, Services, Exceptions, IMemoryCache)
    └── HuyBeo.Order.DataAccess/  # Data Access Layer (DbContext, Entities, Repositories, UnitOfWork)
```

Chi tiết xem tại [BackEndArchitecture.md](Architecture/BackEndArchitecture.md) và [FrontEndArchitectture.md](Architecture/FrontEndArchitectture.md).

## Yêu cầu môi trường

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- SQL Server 2019+ (hoặc SQL Server LocalDB)

## Hướng dẫn cài đặt sau khi Clone

### 1. Cấu hình thông tin nhạy cảm bằng .NET User Secrets

`appsettings.json` **không** lưu chuỗi kết nối thật để tránh lộ thông tin lên GitHub. Hãy cấu hình chuỗi kết nối SQL Server cục bộ bằng `dotnet user-secrets` (tham khảo mẫu tại `src/HuyBeo.Order.Web/appsettings.Example.json`):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=HuyBeoRestaurantDB;Trusted_Connection=True;TrustServerCertificate=True;Min Pool Size=5;Max Pool Size=100;" --project src/HuyBeo.Order.Web/HuyBeo.Order.Web.csproj
```

Kiểm tra các secret đã lưu:

```bash
dotnet user-secrets list --project src/HuyBeo.Order.Web/HuyBeo.Order.Web.csproj
```

> Lưu ý: Ở môi trường `Development`, ASP.NET Core tự động nạp User Secrets và ghi đè lên `appsettings.json`. Ở môi trường Production/Staging, hãy truyền cấu hình qua biến môi trường (`ConnectionStrings__DefaultConnection`).

### 2. Build & Chạy ứng dụng

```bash
dotnet restore HuyBeo.OrderModule.sln
dotnet build HuyBeo.OrderModule.sln
dotnet run --project src/HuyBeo.Order.Web/HuyBeo.Order.Web.csproj
```
