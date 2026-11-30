# KIẾN TRÚC VÀ THIẾT KẾ CHI TIẾT: MODULE QUẢN LÝ GỌI MÓN & ĐƠN HÀNG (ORDER MODULE)

**Dự án:** Hệ thống quản lý quán ăn Huy Béo

**Kiến trúc áp dụng:** Layered Architecture (4 tầng) kết hợp MVC, Service Layer, Repository Pattern, Unit of Work, SignalR, IMemoryCache và Middleware Pipeline.

**Nền tảng công nghệ:** ASP.NET Core MVC / Web API (C#), Entity Framework Core, SQL Server, SignalR, HTML/CSS/JavaScript (Razor Views).

## 1. Phạm vi nghiệp vụ

**Order Module** là phân hệ nghiệp vụ đầu vào của hệ thống, giới hạn chặt chẽ trong hai cụm Use Case cốt lõi phục vụ **Khách hàng** và **Nhân viên thu ngân**:

* **SUC-01 (Quét mã QR, xem thực đơn, gọi món & theo dõi trạng thái đơn):**
  * Khách hàng sử dụng điện thoại cá nhân quét mã QR tại quán (không cần đăng nhập, không lưu thông tin cá nhân, không quản lý bàn).
  * Xem danh sách thực đơn, thông tin món ăn; chọn món, số lượng, ghi chú/topping và hình thức dùng (tại chỗ hoặc mang về).
  * Gửi đơn hàng, nhận Số thứ tự dùng chung và theo dõi trạng thái đơn hàng theo thời gian thực (`FR-02`, `FR-03`, `FR-04`, `FR-08`, `FR-12`).
* **SUC-02 (Tiếp nhận, chỉnh sửa & xác nhận đơn hàng trên POS):**
  * Thu ngân tiếp nhận danh sách đơn hàng mới từ khách trên giao diện POS theo thời gian thực.
  * Tra cứu chi tiết đơn hàng theo Số thứ tự, chỉnh sửa món/số lượng/ghi chú (hoặc hủy đơn khi chưa chế biến).
  * Xác nhận đơn hàng để chuyển trạng thái đơn sang sẵn sàng cho khâu chế biến (`FR-05`, `FR-06`).



## 2. Kiến trúc cấu trúc tĩnh (Module View)

Order Module được phân rã xuyên suốt 5 tầng theo nguyên tắc phụ thuộc một chiều từ trên xuống và liên kết lỏng (Loose Coupling) thông qua Interface và Dependency Injection (DI).

### 2.1. Phân rã thành phần theo tầng

| Tầng (Layer) | Thành phần thuộc Order Module | Trách nhiệm chính |
| :--- | :--- | :--- |
| **Presentation Layer** | `Customer Menu View`, `Order Tracking View`, `POS Order View`, `SignalR Client` | Hiển thị thực đơn tiếng Việt ($\le 5$ bước gửi đơn); lưu tạm giỏ hàng trên bộ nhớ cục bộ (Local Storage) khi mất mạng; hiển thị danh sách đơn cho thu ngân và nhận cập nhật trạng thái đơn theo thời gian thực. |
| **Application Layer** | `Middleware Pipeline`, `OrderController`, `SignalR Hub` (`/hubs/order`) | Kiểm duyệt bảo mật vòng ngoài (xác thực `PHIEN_ORDER.MaToken`, Auth Bcrypt, RBAC cho POS, Audit Log); tiếp nhận và điều phối HTTP Request; quản lý kết nối WebSocket và phát sự kiện đơn hàng. |
| **Business Logic Layer** | `OrderService`, `IMemoryCache`, `DI Container` | Đóng gói quy tắc nghiệp vụ của SUC-01 và SUC-02 (kiểm tra món hợp lệ, tạo đơn, sinh Số thứ tự FIFO, chỉnh sửa/xác nhận/hủy đơn); đọc dữ liệu thực đơn từ `IMemoryCache`; giao tiếp tầng dưới qua Interface. |
| **Data Access Layer** | `Unit of Work`, `OrderRepository`, `EF Core DbContext` | Quản lý giao dịch tập trung (ACID Transaction); trừu tượng hóa truy vấn đơn hàng qua `IRepository<T>`; cấu hình Connection Pooling và Retry Policy (`EnableRetryOnFailure`). |
| **Database Layer** | `SQL Server` (`HuyBeoRestaurantDB`) | Lưu trữ dữ liệu đơn hàng, chi tiết đơn hàng và phiên QR; áp dụng khóa lạc quan (`RowVersion`), phân tách chi nhánh (`BranchId`) và xóa mềm (`IsDeleted`). |

### 2.2. Cấu trúc thư mục mã nguồn đề xuất (ASP.NET Core)

```text
HuyBeoRestaurant/
├── Presentation/ (Views & wwwroot)
│   ├── Views/Order/
│   │   ├── CustomerMenu.cshtml        # SUC-01: Giao diện xem thực đơn & gọi món QR
│   │   ├── OrderTracking.cshtml       # SUC-01: Giao diện theo dõi trạng thái theo Số thứ tự
│   │   └── PosOrderList.cshtml        # SUC-02: Giao diện tiếp nhận, sửa & xác nhận đơn trên POS
│   └── wwwroot/js/
│       ├── order-signalr-client.js    # Kết nối WebSocket /hubs/order
│       └── cart-localstorage.js       # Bảo toàn giỏ hàng cục bộ khi mất kết nối
├── Application/
│   ├── Middlewares/
│   │   ├── QrTokenValidationMiddleware.cs
│   │   ├── RbacAuthorizationMiddleware.cs
│   │   └── GlobalExceptionMiddleware.cs
│   ├── Controllers/
│   │   └── OrderController.cs         # MVC & REST API Endpoints cho SUC-01, SUC-02
│   └── Hubs/
│       └── OrderHub.cs                # SignalR Hub đồng bộ trạng thái đơn hàng
├── BusinessLogic/
│   ├── DTOs/Order/
│   │   ├── CreateOrderRequestDto.cs
│   │   ├── UpdateOrderRequestDto.cs
│   │   └── OrderResponseDto.cs
│   ├── Interfaces/
│   │   └── IOrderService.cs
│   └── Services/
│       └── OrderService.cs
└── DataAccess/
    ├── Entities/
    │   ├── PhienOrder.cs
    │   ├── DonHang.cs
    │   └── ChiTietDonHang.cs
    ├── Interfaces/
    │   ├── IRepository.cs
    │   ├── IOrderRepository.cs
    │   └── IUnitOfWork.cs
    ├── Repositories/
    │   ├── OrderRepository.cs
    │   └── UnitOfWork.cs
    └── HuyBeoDbContext.cs
```

## 3. Kiến trúc Thực thi và Tương tác (Component & Connector View)

### 3.1. Luồng 1 (SUC-01): Khách hàng quét QR, gọi món & theo dõi trạng thái

```mermaid
sequenceDiagram
    autonumber
    actor KH as Khách hàng
    participant UI as Customer QR View<br/>(LocalStorage)
    participant MW as Middleware Pipeline
    participant CTRL as OrderController
    participant SVC as OrderService
    participant UOW as UnitOfWork / OrderRepo
    participant DB as SQL Server
    participant HUB as SignalR Hub
    participant POS as POS View (Thu ngân)

    KH->>UI: Quét QR, xem thực đơn (từ IMemoryCache), chọn món & gửi đơn
    UI->>UI: Lưu tạm giỏ hàng vào LocalStorage
    UI->>MW: HTTP POST /api/orders (kèm MaToken)
    MW->>MW: Xác thực PHIEN_ORDER.MaToken & thời hạn
    alt Token không hợp lệ / hết hạn
        MW-->>UI: HTTP 401/403 (Yêu cầu quét lại mã QR)
    else Token hợp lệ
        MW->>CTRL: Chuyển tiếp Request
        CTRL->>SVC: CreateCustomerOrderAsync(CreateOrderRequestDto)
        SVC->>SVC: Kiểm tra trạng thái món (từ IMemoryCache) & dữ liệu đầu vào
        SVC->>UOW: BeginTransaction()
        UOW->>DB: INSERT DON_HANG + CHI_TIET_DON_HANG (Sinh SoThuTu)
        DB-->>UOW: Commit Transaction thành công
        UOW-->>SVC: Trả về DonHang đã lưu
        SVC->>HUB: Phát sự kiện "NewOrder" tới nhóm POS_{BranchId}
        HUB-->>POS: Hiển thị đơn mới tức thì qua WebSocket
        SVC-->>CTRL: OrderResponseDto (OrderId, SoThuTu)
        CTRL-->>UI: HTTP 201 Created
        UI->>UI: Xóa giỏ hàng tạm, hiển thị Số thứ tự & đăng ký theo dõi Order_{OrderId}
    end
```

### 3.2. Luồng 2 (SUC-02): Thu ngân tiếp nhận, chỉnh sửa & xác nhận đơn hàng trên POS

```mermaid
sequenceDiagram
    autonumber
    actor TN as Thu ngân
    participant POS as POS Order View
    participant MW as Middleware Pipeline
    participant CTRL as OrderController
    participant SVC as OrderService
    participant UOW as UnitOfWork / OrderRepo
    participant DB as SQL Server
    participant HUB as SignalR Hub
    participant KH as Customer Tracking View

    TN->>POS: Chọn đơn theo Số thứ tự, chỉnh sửa món (nếu có) & nhấn Xác nhận
    POS->>MW: HTTP POST /api/pos/orders/{id}/confirm (kèm RowVersion)
    MW->>MW: Kiểm tra Auth & phân quyền RBAC (Cashier)
    MW->>CTRL: Chuyển tiếp Request
    CTRL->>SVC: ConfirmOrderAsync(orderId, cashierId, rowVersion)
    SVC->>UOW: BeginTransaction()
    UOW->>DB: UPDATE DON_HANG SET TrangThaiDon = DaXacNhan WHERE RowVersion = @rv
    alt Xung đột đồng thời (RowVersion thay đổi)
        DB-->>UOW: DbUpdateConcurrencyException (Rollback)
        UOW-->>CTRL: HTTP 409 Conflict (Tải lại dữ liệu mới nhất)
    else Cập nhật thành công
        DB-->>UOW: Commit Transaction
        SVC->>HUB: Phát sự kiện "OrderConfirmed" tới Order_{OrderId} & nhóm KDS_{BranchId}
        HUB-->>KH: Cập nhật trạng thái "Đã xác nhận" theo thời gian thực
        SVC-->>CTRL: OrderResponseDto
        CTRL-->>POS: HTTP 200 OK
    end
```

## 4. Kiến trúc Triển khai (Allocation View)

Các thành phần của Order Module được triển khai theo mô hình Client–Server tập trung trên mạng nội bộ của quán:

| Nút vật lý | Thành phần triển khai của Order Module | Giao thức / Cổng kết nối |
| :--- | :--- | :--- |
| **Điện thoại Khách hàng** (Android $8.0+$, iOS $12+$) | Trình duyệt di động chạy `Customer Menu View`, `Order Tracking View`, Local Storage, SignalR Client | Wi-Fi khách (VLAN tách biệt) / 4G-5G $\rightarrow$ HTTP/HTTPS (80/443), WebSocket |
| **Máy POS Thu ngân** | Trình duyệt Chrome/Edge chạy `POS Order View`, SignalR Client | Ethernet có dây (Switch Gigabit) $\rightarrow$ HTTP/HTTPS (80/443), WebSocket |
| **Application Server** (Windows Server 2022 / Ubuntu 22.04 LTS; 4 Cores, 8GB RAM, 100GB SSD) | Kestrel (+ IIS/Nginx Reverse Proxy), `Middleware Pipeline`, `OrderController`, `OrderService`, `IMemoryCache`, `OrderHub`, `UnitOfWork`, `OrderRepository` | Lắng nghe HTTP 80 / HTTPS 443 (gồm WebSocket); gọi DB qua TCP 1433 |
| **Database Server** (SQL Server 2019+) | `HuyBeoRestaurantDB` (Full Recovery Model, Connection Pooling `Min=5, Max=100`) | TCP 1433 (TDS) |

## 5. Thiết kế chi tiết (Detailed Design)

### 5.1. Thiết kế Cơ sở dữ liệu (Database Schema)

Order Module thao tác trực tiếp trên 3 bảng lõi (`PHIEN_ORDER`, `DON_HANG`, `CHI_TIET_DON_HANG`) và đọc dữ liệu tham chiếu từ bảng `MON_AN`, `CHI_NHANH`. Các bảng đơn hàng áp dụng **Soft Delete** (`IsDeleted`), phân tách đa chi nhánh (`BranchId`) và khóa lạc quan (`RowVersion`).

#### a. Bảng `PHIEN_ORDER` (Phiên gọi món QR)

| Tên cột | Kiểu dữ liệu | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `PhienId` | `UNIQUEIDENTIFIER` | `PK` | Khóa chính phiên gọi món |
| `BranchId` | `INT` | `FK`, `NOT NULL` | Mã chi nhánh |
| `MaToken` | `NVARCHAR(128)` | `UNIQUE`, `NOT NULL` | Token ngẫu nhiên bảo mật chống sửa URL (`NFR-08`) |
| `ThoiGianTao` | `DATETIME2` | `NOT NULL` | Thời điểm khởi tạo phiên |
| `ThoiGianHetHan` | `DATETIME2` | `NOT NULL` | Thời điểm hết hạn token |
| `TrangThai` | `TINYINT` | `NOT NULL` | `1`: Đang hoạt động, `0`: Đã đóng / Hết hạn |

#### b. Bảng `DON_HANG` (Đơn hàng)

| Tên cột | Kiểu dữ liệu | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `OrderId` | `BIGINT` | `PK`, `IDENTITY` | Khóa chính đơn hàng |
| `BranchId` | `INT` | `FK`, `NOT NULL` | Mã chi nhánh hỗ trợ multi-tenant (`NFR-10`) |
| `PhienId` | `UNIQUEIDENTIFIER` | `FK`, `NULL` | Tham chiếu phiên QR (`NULL` nếu thu ngân tạo trực tiếp tại POS) |
| `SoThuTu` | `INT` | `NOT NULL` | Số thứ tự dùng chung (tại chỗ & mang về), reset theo ngày/chi nhánh |
| `LoaiDon` | `TINYINT` | `NOT NULL` | `1`: Tại chỗ (Dine-in), `2`: Mang về (Take-away) |
| `TrangThaiDon` | `TINYINT` | `NOT NULL` | `0`: Chờ xác nhận, `1`: Đã xác nhận, `2`: Đang chế biến, `3`: Sẵn sàng phục vụ, `4`: Hoàn thành, `5`: Đã hủy |
| `TongTienTamTinh` | `DECIMAL(18,2)` | `NOT NULL` | Tổng tiền tạm tính theo danh sách món đã chọn |
| `GhiChuChung` | `NVARCHAR(500)` | `NULL` | Ghi chú chung của đơn hàng |
| `NguoiXacNhanId` | `INT` | `FK`, `NULL` | Mã nhân viên thu ngân xác nhận đơn |
| `ThoiGianTao` | `DATETIME2` | `NOT NULL` | Thời điểm tạo đơn (cơ sở sắp xếp FIFO) |
| `ThoiGianCapNhat` | `DATETIME2` | `NOT NULL` | Thời điểm cập nhật gần nhất |
| `IsDeleted` | `BIT` | `NOT NULL`, `DEFAULT 0` | Cờ xóa mềm (Soft Delete) |
| `RowVersion` | `ROWVERSION` | `NOT NULL` | Cột kiểm soát đồng thời lạc quan (`NFR-01`) |

#### c. Bảng `CHI_TIET_DON_HANG` (Chi tiết món trong đơn)

| Tên cột | Kiểu dữ liệu | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `OrderDetailId` | `BIGINT` | `PK`, `IDENTITY` | Khóa chính chi tiết đơn |
| `OrderId` | `BIGINT` | `FK`, `NOT NULL` | Tham chiếu `DON_HANG` |
| `MonAnId` | `INT` | `FK`, `NOT NULL` | Tham chiếu `MON_AN` |
| `SoLuong` | `INT` | `NOT NULL`, `CHECK (> 0)` | Số lượng món |
| `DonGiaTaiThoiDiem` | `DECIMAL(18,2)` | `NOT NULL` | Giá bán lưu cố định tại thời điểm đặt món |
| `GhiChuMon` | `NVARCHAR(300)` | `NULL` | Yêu cầu đặc biệt, topping, ít cay... |
| `TrangThaiCheBien` | `TINYINT` | `NOT NULL` | `0`: Chờ bếp, `1`: Đã nhận đơn, `2`: Đang chế biến, `3`: Hoàn tất |
| `IsDeleted` | `BIT` | `NOT NULL`, `DEFAULT 0` | Cờ xóa mềm |
| `RowVersion` | `ROWVERSION` | `NOT NULL` | Kiểm soát xung đột khi cập nhật đồng thời |

> **Chỉ mục (Index) tối ưu hiệu năng (`NFR-15`):**
> * `IX_DonHang_Branch_Date_Status` trên `(BranchId, ThoiGianTao DESC, TrangThaiDon)` phục vụ tra cứu nhanh trên POS và sắp xếp FIFO.
> * `IX_PhienOrder_MaToken` trên `(MaToken)` phục vụ Middleware xác thực token tức thời.

### 5.2. Thiết kế Lớp và Giao diện (Class & Interface Design)

#### a. Data Access Layer (`IOrderRepository` & `IUnitOfWork`)

```csharp
public interface IOrderRepository : IRepository<DonHang>
{
    Task<DonHang?> GetOrderWithDetailsAsync(long orderId, int branchId);
    Task<IEnumerable<DonHang>> GetActiveOrdersByBranchAsync(int branchId, byte? status = null, int? soThuTu = null);
    Task<int> GenerateNextQueueNumberAsync(int branchId, DateTime businessDate);
    Task<PhienOrder?> GetValidSessionByTokenAsync(string maToken);
}

public interface IUnitOfWork : IDisposable
{
    IOrderRepository Orders { get; }
    IMenuItemRepository MenuItems { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}
```

#### b. Business Logic Layer (`IOrderService`)

```csharp
public interface IOrderService
{
    // SUC-01: Khách hàng
    Task<IEnumerable<MenuCategoryDto>> GetCustomerMenuAsync(string qrToken);
    Task<OrderResponseDto> CreateCustomerOrderAsync(string qrToken, CreateOrderRequestDto request);
    Task<OrderResponseDto> GetOrderTrackingAsync(string qrToken, long orderId);

    // SUC-02: Thu ngân (POS)
    Task<IEnumerable<OrderSummaryDto>> GetPosOrdersAsync(int branchId, byte? status, int? soThuTu);
    Task<OrderResponseDto> UpdateOrderByCashierAsync(long orderId, int cashierId, UpdateOrderRequestDto request);
    Task<OrderResponseDto> ConfirmOrderAsync(long orderId, int cashierId, byte[] rowVersion);
    Task CancelOrderAsync(long orderId, int cashierId, string reason, byte[] rowVersion);
}
```

#### c. SignalR Hub (`OrderHub`)

```csharp
public class OrderHub : Hub
{
    // Phân nhóm client theo Chi nhánh và Vai trò (POS) hoặc theo Mã đơn (Khách hàng)
    public Task JoinPosGroup(int branchId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"POS_{branchId}");

    public Task JoinOrderTracking(long orderId, string qrToken) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"Order_{orderId}");
}
```

### 5.3. Thiết kế API và Hợp đồng thời gian thực (API & SignalR Contract)

#### a. Danh sách HTTP/REST Endpoints (`OrderController`)

| Method | Endpoint | Thuộc SUC | Xác thực / Phân quyền | Chức năng | Mã phản hồi chính |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/orders/menu` | SUC-01 | `QrToken` (Middleware) | Lấy thực đơn chi nhánh (ưu tiên đọc từ `IMemoryCache`) | `200`, `401` |
| `POST` | `/api/orders` | SUC-01 | `QrToken` (Middleware) | Khách hàng gửi đơn mới, sinh `SoThuTu` | `201`, `400`, `401` |
| `GET` | `/api/orders/{id}/tracking` | SUC-01 | `QrToken` (khớp `PhienId`) | Khách hàng xem trạng thái đơn của chính phiên mình | `200`, `401`, `403`, `404` |
| `GET` | `/api/pos/orders` | SUC-02 | `Auth + RBAC (Cashier, Manager)` | Thu ngân tiếp nhận & tra cứu danh sách đơn theo trạng thái / `SoThuTu` | `200`, `401`, `403` |
| `PUT` | `/api/pos/orders/{id}` | SUC-02 | `Auth + RBAC (Cashier)` | Thu ngân chỉnh sửa món, số lượng, ghi chú (gửi kèm `RowVersion`) | `200`, `400`, `403`, `409 Conflict` |
| `POST` | `/api/pos/orders/{id}/confirm` | SUC-02 | `Auth + RBAC (Cashier)` | Thu ngân xác nhận đơn hàng để chuyển sang khâu chế biến | `200`, `400`, `409 Conflict` |
| `POST` | `/api/pos/orders/{id}/cancel` | SUC-02 | `Auth + RBAC (Cashier, Manager)` | Hủy đơn hàng khi đang ở trạng thái Chờ xác nhận (ghi Audit Log) | `200`, `400`, `409 Conflict` |

#### b. Hợp đồng Sự kiện SignalR (`/hubs/order`)

| Tên sự kiện (Server $\rightarrow$ Client) | Nhóm nhận (Target Group) | Payload chính | Thời điểm phát |
| :--- | :--- | :--- | :--- |
| `NewOrder` | `POS_{BranchId}` | `{ orderId, soThuTu, loaiDon, tongTienTamTinh, thoiGianTao }` | Ngay sau khi khách tạo đơn thành công (SUC-01) |
| `OrderUpdated` | `POS_{BranchId}`, `Order_{OrderId}` | `{ orderId, soThuTu, items[], tongTienTamTinh, rowVersion }` | Ngay sau khi thu ngân chỉnh sửa đơn hàng (SUC-02) |
| `OrderConfirmed` | `KDS_{BranchId}`, `Order_{OrderId}` | `{ orderId, soThuTu, items[], ghiChuChung, trangThaiDon }` | Ngay sau khi thu ngân xác nhận đơn hàng (SUC-02) |
| `OrderStatusUpdated` | `POS_{BranchId}`, `Order_{OrderId}` | `{ orderId, soThuTu, trangThaiDon, updatedItems[] }` | Nhận từ luồng cập nhật trạng thái để đồng bộ hiển thị cho Khách và POS |

### 5.4. Thiết kế Máy trạng thái đơn hàng (Order State Machine)

```mermaid
stateDiagram-v2
    [*] --> ChoXacNhan : Khách gửi đơn QR (SUC-01)
    ChoXacNhan --> ChoXacNhan : Thu ngân chỉnh sửa món/số lượng (SUC-02)
    ChoXacNhan --> DaHuy : Thu ngân hủy đơn (SUC-02)
    ChoXacNhan --> DaXacNhan : Thu ngân xác nhận đơn (SUC-02)
    DaXacNhan --> DangCheBien : Bếp tiếp nhận & chế biến (Kitchen Module)
    DangCheBien --> SanSangPhucVu : Bếp hoàn tất món (Kitchen Module)
    SanSangPhucVu --> HoanThanh : Hoàn tất phục vụ (Payment Module)
    HoanThanh --> [*]
    DaHuy --> [*]
```

*Lưu ý nghiệp vụ:* Order Module trực tiếp điều khiển các chuyển đổi ở giai đoạn `ChoXacNhan` $\rightarrow$ `DaXacNhan` / `DaHuy`, đồng thời lắng nghe và hiển thị theo thời gian thực các trạng thái tiếp theo (`DangCheBien`, `SanSangPhucVu`, `HoanThanh`) trên màn hình theo dõi của khách hàng và POS.

## 6. Đối chiếu Đáp ứng Yêu cầu Phi chức năng (NFR)

| Mã NFR | Yêu cầu mục tiêu | Cơ chế hiện thực trong Order Module |
| :--- | :--- | :--- |
| **NFR-01** | Toàn vẹn dữ liệu đơn hàng, $0\%$ ghi đè sai lệch ở tải $50$ giao dịch/giây. | `UnitOfWork` bọc toàn bộ thao tác ghi trong SQL Transaction + cột `RowVersion` (Optimistic Concurrency) trả về `409 Conflict` khi xảy ra cập nhật xung đột. |
| **NFR-02** | Bảo toàn $100\%$ dữ liệu giỏ hàng/phiếu order khi rớt mạng, báo lỗi $\le 3\text{s}$, $0\%$ bản ghi mồ côi. | `cart-localstorage.js` giữ giỏ hàng cục bộ ở Presentation Layer; `UnitOfWork` rollback khi DB lỗi; cấu hình HTTP client timeout $3\text{s}$. |
| **NFR-03, NFR-16** | Đồng bộ trạng thái đơn tới POS và Khách hàng $\le 2\text{--}3\text{s}$, chính xác $100\%$. | `OrderHub` (SignalR WebSocket) chỉ phát sự kiện sau khi `CommitTransactionAsync()` thành công; payload lấy từ bản ghi đã commit. |
| **NFR-06, NFR-07** | Xác thực Bcrypt, khóa tài khoản sau $5$ lần sai, phân quyền RBAC $100\%$ cho POS. | `RbacAuthorizationMiddleware` và `[Authorize(Roles = "Cashier,Manager")]` chặn yêu cầu trái quyền tại tầng Application (HTTP 403) và ghi Audit Log. |
| **NFR-08** | Token QR ngẫu nhiên có thời hạn, chặn $100\%$ giả mạo/sửa URL. | `QrTokenValidationMiddleware` đối chiếu `PHIEN_ORDER.MaToken` và `ThoiGianHetHan` phía server; kiểm tra khớp `PhienId` khi theo dõi đơn. |
| **NFR-09, NFR-10** | Mở rộng tính năng $\le 5$ ngày; thêm chi nhánh không sửa code/DB. | Kiến trúc 4 tầng + DI qua Interface (`IOrderService`, `IOrderRepository`); phân tách dữ liệu đơn hàng theo `BranchId`. |
| **NFR-11, NFR-12** | Tương thích Android/iOS ($\ge 95\%$) và trình duyệt hiện đại trên POS ($100\%$). | Giao diện Web Responsive (HTML5/CSS3/JS chuẩn) trên Razor Views, không cần cài ứng dụng riêng. |
| **NFR-13, NFR-14** | Khách gửi đơn $\le 5$ bước tiếng Việt; thao tác POS $\le 30\text{s}$. | `CustomerMenu.cshtml` tối giản quy trình (Quét QR $\rightarrow$ Chọn món $\rightarrow$ Ghi chú $\rightarrow$ Chọn loại đơn $\rightarrow$ Gửi); `PosOrderList.cshtml` tìm nhanh theo `SoThuTu`. |
| **NFR-15** | Thời gian phản hồi $\le 2\text{s}$ (tải thường), $\le 5\text{s}$ (cao điểm $30\text{--}50$ user). | `IMemoryCache` lưu thực đơn/danh mục; `async/await` toàn tuyến; EF Core Connection Pooling (`Min=5, Max=100`) và Index trên `DON_HANG`. |