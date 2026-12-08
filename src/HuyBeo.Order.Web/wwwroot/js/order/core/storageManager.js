/**
 * storageManager.js — Quản lý lưu trữ cục bộ (localStorage / sessionStorage)
 * để bảo toàn 100% giỏ hàng theo MaToken và bản nháp POS khi rớt mạng (NFR-02, NFR-08).
 */

const QR_TOKEN_SESSION_KEY = 'hb_qr_token';
const CART_KEY_PREFIX = 'hb_cart_';
const POS_DRAFT_KEY_PREFIX = 'hb_pos_draft_';
const DEFAULT_CART_TTL_MS = 12 * 60 * 60 * 1000; // 12 giờ

function createEmptyCart() {
    return {
        loaiDon: 1, // 1: Tại chỗ, 2: Mang về
        ghiChuChung: '',
        items: [],
        updatedAt: null
    };
}

function getCartKey(maToken) {
    return `${CART_KEY_PREFIX}${maToken}`;
}

function getPosDraftKey(orderId) {
    return `${POS_DRAFT_KEY_PREFIX}${orderId}`;
}

// ==================== QR TOKEN (sessionStorage) ====================

/**
 * Trích xuất ?token= từ URL bằng URLSearchParams, lưu vào sessionStorage
 * và xóa token khỏi thanh địa chỉ (history.replaceState) để tránh chia sẻ nhầm URL.
 * @returns {string | null}
 */
export function extractAndPersistQrTokenFromUrl() {
    const params = new URLSearchParams(window.location.search);
    const urlToken = params.get('token')?.trim() || params.get('qrToken')?.trim();

    if (urlToken) {
        saveQrToken(urlToken);
        params.delete('token');
        params.delete('qrToken');

        const remainingQuery = params.toString();
        const cleanUrl = `${window.location.pathname}${remainingQuery ? `?${remainingQuery}` : ''}${window.location.hash}`;
        window.history.replaceState({}, document.title, cleanUrl);
        return urlToken;
    }

    return getQrToken();
}

/**
 * Lưu MaToken vào sessionStorage.
 * @param {string} maToken
 */
export function saveQrToken(maToken) {
    if (!maToken) return;
    try {
        sessionStorage.setItem(QR_TOKEN_SESSION_KEY, maToken.trim());
    } catch {
        // Bỏ qua nếu trình duyệt chặn storage ở chế độ ẩn danh
    }
}

/**
 * Đọc MaToken hiện tại từ sessionStorage.
 * @returns {string | null}
 */
export function getQrToken() {
    try {
        return sessionStorage.getItem(QR_TOKEN_SESSION_KEY);
    } catch {
        return null;
    }
}

/**
 * Xóa MaToken khi hết hạn hoặc gặp lỗi 401/403 (NFR-08).
 */
export function clearQrToken() {
    try {
        sessionStorage.removeItem(QR_TOKEN_SESSION_KEY);
    } catch {
        // No-op
    }
}

// ==================== GIỎ HÀNG THEO MaToken (localStorage) ====================

/**
 * Lưu giỏ hàng theo MaToken vào localStorage.
 * @param {string} maToken
 * @param {{ loaiDon?: number, ghiChuChung?: string, items?: Array<object> }} cart
 */
export function saveCart(maToken, cart) {
    if (!maToken) return;

    const payload = {
        loaiDon: cart?.loaiDon === 2 ? 2 : 1,
        ghiChuChung: typeof cart?.ghiChuChung === 'string' ? cart.ghiChuChung : '',
        items: Array.isArray(cart?.items) ? cart.items : [],
        updatedAt: Date.now()
    };

    try {
        localStorage.setItem(getCartKey(maToken), JSON.stringify(payload));
    } catch {
        // Không ném lỗi nếu vượt hạn mức storage
    }
}

/**
 * Đọc giỏ hàng đã lưu theo MaToken từ localStorage (tự xóa nếu quá TTL).
 * @param {string} maToken
 * @param {number} [ttlMs]
 */
export function getCart(maToken, ttlMs = DEFAULT_CART_TTL_MS) {
    if (!maToken) {
        return createEmptyCart();
    }

    try {
        const raw = localStorage.getItem(getCartKey(maToken));
        if (!raw) {
            return createEmptyCart();
        }

        const parsed = JSON.parse(raw);
        if (!parsed || typeof parsed !== 'object') {
            return createEmptyCart();
        }

        if (parsed.updatedAt && Date.now() - parsed.updatedAt > ttlMs) {
            clearCart(maToken);
            return createEmptyCart();
        }

        return {
            loaiDon: parsed.loaiDon === 2 ? 2 : 1,
            ghiChuChung: typeof parsed.ghiChuChung === 'string' ? parsed.ghiChuChung : '',
            items: Array.isArray(parsed.items) ? parsed.items : [],
            updatedAt: parsed.updatedAt ?? null
        };
    } catch {
        clearCart(maToken);
        return createEmptyCart();
    }
}

/**
 * Xóa giỏ hàng tạm theo MaToken (gọi ngay sau khi POST /api/orders trả về 201 Created).
 * @param {string} maToken
 */
export function clearCart(maToken) {
    if (!maToken) return;
    try {
        localStorage.removeItem(getCartKey(maToken));
    } catch {
        // No-op
    }
}

// ==================== BẢN NHÁP CHỈNH SỬA POS (localStorage) ====================

export function savePosDraft(orderId, draft) {
    if (!orderId) return;
    try {
        localStorage.setItem(
            getPosDraftKey(orderId),
            JSON.stringify({ ...draft, updatedAt: Date.now() })
        );
    } catch {
        // No-op
    }
}

export function getPosDraft(orderId) {
    if (!orderId) return null;
    try {
        const raw = localStorage.getItem(getPosDraftKey(orderId));
        return raw ? JSON.parse(raw) : null;
    } catch {
        clearPosDraft(orderId);
        return null;
    }
}

export function clearPosDraft(orderId) {
    if (!orderId) return;
    try {
        localStorage.removeItem(getPosDraftKey(orderId));
    } catch {
        // No-op
    }
}

export const storageManager = {
    extractAndPersistQrTokenFromUrl,
    saveQrToken,
    getQrToken,
    clearQrToken,
    saveCart,
    getCart,
    clearCart,
    savePosDraft,
    getPosDraft,
    clearPosDraft
};
