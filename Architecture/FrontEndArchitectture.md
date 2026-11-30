# KIẾN TRÚC VÀ THIẾT KẾ CHI TIẾT FRONTEND: MODULE QUẢN LÝ GỌI MÓN & ĐƠN HÀNG (ORDER MODULE)

**Dự án:** Hệ thống quản lý quán ăn Huy Béo  
**Phạm vi:** Giao diện Khách hàng (`SUC-01`) và Giao diện Quản lý Đơn hàng POS cho Thu ngân (`SUC-02`)  
**Phong cách kiến trúc FE:** Hybrid Server-Rendered Shell (ASP.NET Core Razor Views) kết hợp **Modular ES6 JavaScript** (phân tầng View – State – Service – Storage)  
**Công nghệ Frontend:** HTML5, CSS3 (Responsive / Mobile-First), Vanilla JavaScript (ES6 Modules), SignalR JavaScript Client (`@microsoft/signalr`), Web Storage API (`localStorage`, `sessionStorage`), Fetch API (`AbortController`).

---

## 1. Định hướng Kiến trúc Frontend & Lý do lựa chọn

Để đồng bộ với kiến trúc **ASP.NET Core MVC** phía Backend và đáp ứng ràng buộc thiết bị của khách hàng (điện thoại Android $8.0+$ / iOS $12+$, bao gồm cả máy cấu hình thấp RAM $\le 2\text{GB}$, truy cập trực tiếp qua trình duyệt không cần cài app), Frontend của Order Module được thiết kế theo mô hình **Hybrid Razor Shell + Modular Vanilla JS**:

* **Razor Views làm khung trang (App Shell):** Máy chủ trả về khung HTML gọn nhẹ, chuẩn SEO/UTF-8 tiếng Việt $100\%$, giảm thiểu kích thước gói JavaScript tải về cho điện thoại cấu hình thấp.
* **Modular ES6 JavaScript xử lý tương tác động:** Toàn bộ thao tác chọn món, quản lý giỏ hàng, gọi REST API (`/api/orders`, `/api/pos/orders`) và nhận sự kiện thời gian thực qua SignalR (`/hubs/order`) được tách thành các module độc lập, không cần tải lại trang (no full-page reload).
* **Ngoài phạm vi (Out of Scope):** Không bao gồm giao diện màn hình bếp (KDS), giao diện thanh toán/áp dụng voucher hay điều khiển máy in.

---

## 2. Kiến trúc Phân tầng Frontend (Frontend Layered Architecture)

Tầng Presentation (Frontend) của Order Module được tổ chức thành **4 lớp nội bộ** theo luồng dữ liệu một chiều (Unidirectional Data Flow):

```mermaid
flowchart TB
    subgraph UI["1. UI / View Layer (Razor + DOM Renderers)"]
        V1["CustomerMenuView<br/>(SUC-01)"]
        V2["OrderTrackingView<br/>(SUC-01)"]
        V3["PosOrderView<br/>(SUC-02)"]
    end

    subgraph STATE["2. State Management Layer (Reactive Store)"]
        S1["CartStore<br/>(Giỏ hàng, Loại đơn, Ghi chú)"]
        S2["OrderTrackingStore<br/>(Trạng thái đơn của khách)"]
        S3["PosOrderStore<br/>(Danh sách đơn, Bộ lọc, RowVersion)"]
    end

    subgraph SERVICE["3. Client Service & Real-time Layer"]
        SV1["HttpClient<br/>(Fetch API + Timeout 3s + Headers)"]
        SV2["OrderApiService<br/>(Gọi /api/orders & /api/pos/orders)"]
        SV3["OrderSignalRClient<br/>(WebSocket /hubs/order + Auto-Reconnect)"]
    end

    subgraph STORAGE["4. Client Persistence Layer"]
        ST1["localStorage<br/>(Bảo toàn giỏ hàng & bản nháp POS)"]
        ST2["sessionStorage<br/>(Lưu QrToken & Phiên hiện tại)"]
    end

    UI -->|User Actions| STATE
    STATE -->|Subscribe / Re-render| UI
    STATE <-->|Read / Write| STORAGE
    STATE -->|Async Calls| SV2
    SV2 --> SV1
    SV3 -->|Push Events| STATE
```

### Trách nhiệm từng lớp

| Lớp Frontend | Trách nhiệm cốt lõi | Tương ứng NFR |
| :--- | :--- | :--- |
| **1. UI / View Layer** | Hiển thị bố cục tiếng Việt rõ ràng; nhận sự kiện người dùng (chạm, chọn món, tìm theo `SoThuTu`, xác nhận đơn); chỉ render lại phần tử DOM thay đổi. | `NFR-11`, `NFR-12`, `NFR-13`, `NFR-14` |
| **2. State Management Layer** | Quản lý trạng thái tập trung phía client (giỏ hàng, danh sách đơn POS, `rowVersion`, trạng thái kết nối mạng); thông báo cho View cập nhật khi state đổi. | `NFR-01`, `NFR-02`, `NFR-03` |
| **3. Client Service & Real-time Layer** | Đóng gói mọi lời gọi REST API kèm timeout tối đa $3\text{s}$, đính kèm `X-QR-Token` hoặc Auth Cookie; quản lý kết nối WebSocket tới `OrderHub` và đồng bộ bù khi rớt mạng. | `NFR-02`, `NFR-08`, `NFR-15`, `NFR-16` |
| **4. Client Persistence Layer** | Lưu trữ cục bộ giỏ hàng của khách hàng và bản nháp chỉnh sửa của thu ngân để đảm bảo $100\%$ không mất dữ liệu khi mất kết nối mạng hoặc lỗi DB. | `NFR-02`, `NFR-08` |

---

## 3. Cấu trúc Thư mục Mã nguồn Frontend

Cấu trúc này khớp trực tiếp với thư mục `Presentation/` trong kiến trúc Backend:

```text
Presentation/
├── Views/Order/
│   ├── CustomerMenu.cshtml             # SUC-01: Shell giao diện gọi món QR (Mobile-First)
│   ├── OrderTracking.cshtml            # SUC-01: Shell theo dõi trạng thái theo Số thứ tự
│   └── PosOrderList.cshtml             # SUC-02: Shell quản lý đơn hàng cho Thu ngân (Desktop/POS)
└── wwwroot/
    ├── css/order/
    │   ├── base-tokens.css             # Biến màu, font tiếng Việt, spacing dùng chung
    │   ├── customer-mobile.css         # CSS tối ưu màn hình dọc 360px–430px (touch target >= 44px)
    │   └── pos-desktop.css             # CSS bố cục 2–3 cột cho màn hình POS (>= 1024px)
    └── js/order/
        ├── core/
        │   ├── http-client.js          # Fetch wrapper (AbortController 3s, xử lý 401/403/409)
        │   ├── storage-manager.js      # Wrapper cho localStorage & sessionStorage (có TTL)
        │   └── signalr-client.js       # Kết nối /hubs/order, auto-reconnect, resync
        ├── services/
        │   └── order-api.service.js    # Ánh xạ 7 endpoints của OrderController
        ├── stores/
        │   ├── cart.store.js           # State giỏ hàng khách (SUC-01)
        │   ├── tracking.store.js       # State theo dõi đơn khách (SUC-01)
        │   └── pos-order.store.js      # State danh sách & chỉnh sửa đơn POS (SUC-02)
        ├── components/
        │   ├── customer/
        │   │   ├── menu-list.view.js       # Render danh mục, món ăn (lazy load ảnh)
        │   │   ├── item-modal.view.js      # Chọn số lượng, topping, ghi chú món
        │   │   ├── cart-drawer.view.js     # Giỏ hàng, chọn Tại chỗ / Mang về, nút Gửi đơn
        │   │   └── tracking-stepper.view.js# Thanh tiến trình 4 bước trạng thái đơn
        │   └── pos/
        │       ├── order-queue.view.js     # Cột danh sách đơn sắp xếp FIFO + tìm theo SoThuTu
        │       ├── order-detail.view.js    # Cột chi tiết đơn, sửa món/số lượng, nút Xác nhận/Hủy
        │       └── conflict-modal.view.js  # Hộp thoại xử lý lỗi 409 Conflict (RowVersion)
        └── pages/
            ├── customer-menu.page.js   # Entry point khởi tạo SUC-01 (Gọi món)
            ├── order-tracking.page.js  # Entry point khởi tạo SUC-01 (Theo dõi)
            └── pos-orders.page.js      # Entry point khởi tạo SUC-02 (POS)
```

---

## 4. Thiết kế Chi tiết Giao diện & Luồng Tương tác

### 4.1. SUC-01: Giao diện Khách hàng (`CustomerMenu` & `OrderTracking`)

#### a. Tối ưu luồng gọi món trong tối đa 5 bước (`NFR-13`)

1. **Bước 1 — Quét mã QR:** Trình duyệt mở URL `/order?token=<MaToken>`. Script trích xuất `token` lưu vào `sessionStorage`, xóa token khỏi thanh địa chỉ (`history.replaceState`) để hạn chế chia sẻ nhầm URL, sau đó gọi `GET /api/orders/menu`.
2. **Bước 2 — Xem thực đơn & chọn món:** Thanh danh mục dính đầu trang (sticky category tabs), danh sách món hiển thị tên, giá, ảnh (`loading="lazy"`), trạng thái còn/hết món.
3. **Bước 3 — Tùy chỉnh món (tùy chọn):** Chạm vào món để mở Bottom Sheet (`item-modal.view.js`) tăng/giảm số lượng và nhập ghi chú/topping.
4. **Bước 4 — Xem giỏ hàng & chọn hình thức dùng:** Mở ngăn kéo giỏ hàng (`cart-drawer.view.js`), chọn **Tại chỗ** (`LoaiDon = 1`) hoặc **Mang về** (`LoaiDon = 2`), thêm ghi chú chung nếu cần.
5. **Bước 5 — Gửi đơn & nhận Số thứ tự:** Nhấn **"Gửi đơn hàng"** $\rightarrow$ gọi `POST /api/orders`. Thành công $\rightarrow$ xóa giỏ hàng tạm trong `localStorage`, chuyển sang `OrderTracking` hiển thị nổi bật **Số thứ tự (`SoThuTu`)** và thanh trạng thái thời gian thực.

#### b. Giao diện Theo dõi Trạng thái (`OrderTracking`)

* Kết nối SignalR tới `/hubs/order` và gọi `JoinOrderTracking(orderId, qrToken)`.
* Hiển thị tiến trình trực quan theo 4 mốc trạng thái tiếng Việt:
  `Chờ xác nhận` $\rightarrow$ `Đã xác nhận` $\rightarrow$ `Đang chế biến` $\rightarrow$ `Sẵn sàng phục vụ` (và `Hoàn thành` / `Đã hủy`).
* Khi nhận sự kiện `OrderUpdated`, `OrderConfirmed`, `OrderStatusUpdated` từ SignalR, giao diện tự động cập nhật trạng thái và danh sách món (nếu thu ngân có chỉnh sửa) mà không cần tải lại trang.

---

### 4.2. SUC-02: Giao diện Thu ngân (`PosOrderList`)

#### a. Bố cục tối ưu tốc độ xử lý $\le 30\text{s}$ (`NFR-14`)

Giao diện POS sử dụng bố cục **2 cột (Master–Detail)** trên màn hình ngang ($\ge 1024\text{px}$):

* **Thanh công cụ trên cùng (Top Bar):**
  * Ô tìm kiếm tức thì theo **Số thứ tự (`SoThuTu`)** (có debounce $200\text{ms}$ và phím tắt).
  * Bộ lọc trạng thái 1 chạm (Tab badges): `Tất cả`, `Chờ xác nhận (N)`, `Đã xác nhận`, `Đang chế biến`, `Sẵn sàng`.
  * Đèn báo trạng thái kết nối SignalR (`Đang kết nối` / `Mất kết nối — Đang thử lại...`).
* **Cột trái (40% — Hàng đợi đơn hàng `order-queue.view.js`):**
  * Liệt kê các thẻ đơn hàng sắp xếp theo thứ tự **FIFO** (`ThoiGianTao ASC` cho các đơn `Chờ xác nhận`).
  * Mỗi thẻ hiển thị rõ: `#SoThuTu`, nhãn `Tại chỗ` / `Mang về`, thời gian chờ, tổng tiền tạm tính và trạng thái.
  * Khi có sự kiện `NewOrder` từ SignalR, thẻ đơn mới tự động xuất hiện kèm hiệu ứng làm nổi bật và âm thanh thông báo nhẹ.
* **Cột phải (60% — Chi tiết & Thao tác `order-detail.view.js`):**
  * Hiển thị chi tiết các món, số lượng, ghi chú món, ghi chú chung.
  * Cho phép thu ngân chỉnh sửa trực tiếp số lượng (`+`/`-`), thêm/xóa món, sửa ghi chú khi đơn ở trạng thái `Chờ xác nhận` $\rightarrow$ gọi `PUT /api/pos/orders/{id}` kèm `rowVersion`.
  * Hai nút hành động rõ ràng ở chân cột: **"Xác nhận đơn"** (`POST /api/pos/orders/{id}/confirm`) và **"Hủy đơn"** (`POST /api/pos/orders/{id}/cancel`, mở hộp thoại nhập lý do hủy).

---

## 5. Thiết kế Quản lý Trạng thái, Lưu trữ cục bộ & Xử lý Ngoại lệ

### 5.1. Cấu trúc State và Lưu trữ cục bộ (`localStorage` / `sessionStorage`)

| Khóa lưu trữ | Nơi lưu | Dữ liệu lưu trữ | Mục đích |
| :--- | :--- | :--- | :--- |
| `hb_qr_token` | `sessionStorage` | `{ maToken, branchId, fetchedAt }` | Gửi kèm header `X-QR-Token` cho mọi API của `SUC-01` (`NFR-08`). |
| `hb_cart_{branchId}` | `localStorage` | `{ loaiDon, ghiChuChung, items: [{ monAnId, tenMon, donGia, soLuong, ghiChuMon }], updatedAt }` | Bảo toàn $100\%$ giỏ hàng khi mất mạng/tải lại trang (`NFR-02`). Xóa ngay sau khi `POST /api/orders` trả về `201 Created`. |
| `hb_pos_draft_{orderId}` | `localStorage` | `{ orderId, rowVersion, editedItems[], ghiChuChung }` | Bảo toàn dữ liệu thu ngân đang chỉnh sửa trên POS nếu rớt mạng giữa chừng (`NFR-02`). |

### 5.2. Cơ chế Xử lý Lỗi Mạng & Xung đột Đồng thời

```mermaid
flowchart LR
    REQ["Client gửi Request<br/>(AbortController 3s)"] --> RES{"Phản hồi Server"}
    RES -->|200 / 201 OK| OK["Cập nhật Store<br/>Xóa bản nháp localStorage"]
    RES -->|Timeout > 3s / Network Error| NET["Giữ nguyên dữ liệu localStorage<br/>Hiện Toast lỗi kết nối + nút Thử lại"]
    RES -->|401 / 403 Unauthorized| AUTH["SUC-01: Yêu cầu quét lại QR<br/>SUC-02: Chuyển trang đăng nhập / Báo không có quyền"]
    RES -->|409 Conflict| CONF["Mở ConflictModal:<br/>Báo đơn đã bị thay đổi bởi người khác<br/>Tự gọi GET tải lại đơn & RowVersion mới"]
```

---

## 6. Thiết kế Lớp Giao tiếp API & SignalR Client

### 6.1. `http-client.js` (Chuẩn hóa Timeout $3\text{s}$ & Bảo mật)

```javascript
export async function apiRequest(url, { method = 'GET', body = null, qrToken = null, timeoutMs = 3000 } = {}) {
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), timeoutMs);

    const headers = { 'Content-Type': 'application/json' };
    if (qrToken) {
        headers['X-QR-Token'] = qrToken;
    }

    try {
        const response = await fetch(url, {
            method,
            headers,
            credentials: 'same-origin', // Gửi Auth Cookie cho POS (SUC-02)
            body: body ? JSON.stringify(body) : null,
            signal: controller.signal
        });

        if (response.status === 409) {
            throw { type: 'CONFLICT', status: 409, message: 'Đơn hàng vừa được cập nhật ở thiết bị khác. Vui lòng tải lại.' };
        }
        if (response.status === 401 || response.status === 403) {
            throw { type: 'AUTH_ERROR', status: response.status, message: 'Phiên không hợp lệ hoặc không có quyền truy cập.' };
        }
        if (!response.ok) {
            const errBody = await response.json().catch(() => ({}));
            throw { type: 'API_ERROR', status: response.status, message: errBody.message || 'Đã xảy ra lỗi xử lý.' };
        }

        return response.status === 204 ? null : await response.json();
    } catch (err) {
        if (err.name === 'AbortError') {
            throw { type: 'TIMEOUT', message: 'Kết nối máy chủ quá thời gian (3 giây). Dữ liệu của bạn vẫn được giữ nguyên.' };
        }
        throw err;
    } finally {
        clearTimeout(timer);
    }
}
```

### 6.2. `signalr-client.js` (Kết nối Real-time & Đồng bộ bù khi Reconnect)

* Khởi tạo kết nối tới `/hubs/order` bằng `signalR.HubConnectionBuilder()` với `.withAutomaticReconnect([0, 1000, 2000, 5000])`.
* **Đăng ký nhóm sau khi kết nối:**
  * Màn hình POS (`SUC-02`): gọi `connection.invoke('JoinPosGroup', branchId)`.
  * Màn hình Khách (`SUC-01`): gọi `connection.invoke('JoinOrderTracking', orderId, qrToken)`.
* **Xử lý sự kiện từ Server:**
  * `NewOrder` $\rightarrow$ `posOrderStore.prependOrInsertFifo(payload)`.
  * `OrderUpdated` $\rightarrow$ cập nhật chi tiết món và `rowVersion` mới nhất trên cả `posOrderStore` và `trackingStore`.
  * `OrderConfirmed` / `OrderStatusUpdated` $\rightarrow$ cập nhật trạng thái đơn tức thì trên giao diện POS và màn hình theo dõi của khách.
* **Cơ chế chống mất sự kiện khi đứt mạng tạm thời (`onreconnected`):**
  * Ngay khi SignalR kết nối lại thành công, client tự động gọi lại `JoinPosGroup` / `JoinOrderTracking` và gọi REST API (`GET /api/pos/orders` hoặc `GET /api/orders/{id}/tracking`) để đồng bộ bù $100\%$ trạng thái mới nhất từ SQL Server.

---

## 7. Tối ưu Hiệu năng, Tương thích & Bảo mật phía Frontend

* **Tối ưu cho điện thoại cấu hình thấp (RAM $\le 2\text{GB}$):**
  * Không sử dụng thư viện UI nặng; dùng ES6 Modules thuần giúp dung lượng JS tải lần đầu nhỏ ($\approx 30\text{--}50\text{ KB}$ nén gzip).
  * Áp dụng `loading="lazy"` và kích thước ảnh chuẩn hóa (`width`/`height` cố định) để tránh giật bố cục (CLS) khi cuộn thực đơn.
  * Sử dụng Event Delegation trên danh sách món và danh sách đơn POS để giảm số lượng event listener trong bộ nhớ.
* **Bảo mật phía Client:**
  * Mọi dữ liệu người dùng nhập (`GhiChuMon`, `GhiChuChung`) được render bằng `textContent` (không dùng `innerHTML` trực tiếp) để chống XSS.
  * Không tin tưởng dữ liệu giá tiền trong `localStorage`: giá hiển thị trên giỏ hàng chỉ mang tính tạm tính; giá chính thức luôn do `OrderService` tính lại từ CSDL khi gửi đơn.
  * Với `SUC-01`, khi gặp lỗi `401`/`403` do token hết hạn hoặc bị sửa URL, lập tức xóa `sessionStorage` và hiển thị màn hình khóa yêu cầu khách quét lại mã QR mới.

---

## 8. Bảng Đối chiếu Đáp ứng Yêu cầu Phi chức năng (NFR) phía Frontend

| Mã NFR | Yêu cầu mục tiêu | Cơ chế hiện thực phía Frontend |
| :--- | :--- | :--- |
| **NFR-01** | $0\%$ ghi đè dữ liệu sai lệch khi xử lý đồng thời. | `PosOrderStore` lưu và gửi kèm `rowVersion` trong mọi lệnh `PUT`/`POST`; bắt lỗi `409 Conflict` để hiển thị `ConflictModal` và tải lại dữ liệu mới nhất. |
| **NFR-02** | Bảo toàn $100\%$ dữ liệu đang nhập khi mất mạng, báo lỗi $\le 3\text{s}$. | `storage-manager.js` lưu tự động giỏ hàng/bản nháp vào `localStorage`; `http-client.js` thiết lập `AbortController` timeout $3000\text{ms}$ và hiển thị thông báo lỗi kèm nút thử lại. |
| **NFR-03, NFR-16** | Đồng bộ trạng thái đơn $\le 2\text{--}3\text{s}$, chính xác $100\%$. | `signalr-client.js` duy trì WebSocket tới `/hubs/order`, cập nhật DOM ngay khi nhận event và tự gọi REST API đồng bộ bù trong `onreconnected`. |
| **NFR-07, NFR-08** | Kiểm soát quyền POS & chống giả mạo token QR. | POS gửi Auth Cookie qua `credentials: 'same-origin'` và xử lý `403`; Customer gửi `X-QR-Token` từ `sessionStorage`, xóa token khỏi URL và khóa giao diện khi `401/403`. |
| **NFR-11, NFR-12** | Tương thích Android $8.0+$, iOS $12+$ ($\ge 95\%$) và trình duyệt POS ($100\%$). | Dùng HTML5/CSS3/ES6 chuẩn không phụ thuộc API đặc thù thiết bị; CSS Mobile-First cho khách hàng và Desktop Grid cho Chrome/Edge trên POS. |
| **NFR-13, NFR-14** | Khách gửi đơn $\le 5$ bước tiếng Việt; thao tác POS $\le 30\text{s}$. | Thiết kế luồng 5 bước gọn nhẹ cho `CustomerMenu`; bố cục Master–Detail 2 cột kèm tìm nhanh theo `SoThuTu` và lọc 1 chạm cho `PosOrderList`. |
| **NFR-15** | Phản hồi giao diện nhanh $\le 2\text{s}$ (tải thường). | Razor Shell nhẹ, lazy load ảnh thực đơn, cập nhật DOM cục bộ và debounce ô tìm kiếm POS. |