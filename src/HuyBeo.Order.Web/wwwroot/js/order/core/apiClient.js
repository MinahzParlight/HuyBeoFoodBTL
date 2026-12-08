/**
 * apiClient.js — HTTP Fetch wrapper chuẩn hóa timeout 3 giây (NFR-02),
 * gửi header X-QR-Token / Auth Cookie và xử lý tập trung lỗi 401, 403, 409.
 */

export const DEFAULT_TIMEOUT_MS = 3000;

export class ApiError extends Error {
    /**
     * @param {string} message
     * @param {{ type: string, status?: number, errorCode?: string, data?: unknown, cause?: unknown }} options
     */
    constructor(message, { type, status = 0, errorCode = null, data = null, cause } = {}) {
        super(message, cause !== undefined ? { cause } : undefined);
        this.name = 'ApiError';
        this.type = type;
        this.status = status;
        this.errorCode = errorCode;
        this.data = data;
    }
}

const globalHandlers = {
    /** @type {((error: ApiError) => void) | null} */
    onUnauthorized: null,
    /** @type {((error: ApiError) => void) | null} */
    onConflict: null
};

/**
 * Đăng ký callback xử lý tập trung cho mã lỗi 401/403 và 409 Conflict.
 * @param {{ onUnauthorized?: (error: ApiError) => void, onConflict?: (error: ApiError) => void }} handlers
 */
export function setApiErrorHandlers(handlers = {}) {
    if (typeof handlers.onUnauthorized === 'function') {
        globalHandlers.onUnauthorized = handlers.onUnauthorized;
    }
    if (typeof handlers.onConflict === 'function') {
        globalHandlers.onConflict = handlers.onConflict;
    }
}

/**
 * Tạo AbortSignal có deadline (ưu tiên AbortSignal.timeout/any chuẩn hiện đại,
 * fallback sang AbortController + setTimeout cho Android 8 / iOS 12–15).
 */
function createDeadlineSignal(timeoutMs, userSignal) {
    if (typeof AbortSignal !== 'undefined' && typeof AbortSignal.timeout === 'function') {
        const timeoutSignal = AbortSignal.timeout(timeoutMs);
        if (userSignal && typeof AbortSignal.any === 'function') {
            return { signal: AbortSignal.any([userSignal, timeoutSignal]), cleanup: () => {} };
        }
        if (!userSignal) {
            return { signal: timeoutSignal, cleanup: () => {} };
        }
    }

    const controller = new AbortController();
    const timerId = setTimeout(() => {
        controller.abort(new DOMException(`Request timed out after ${timeoutMs}ms`, 'TimeoutError'));
    }, timeoutMs);

    const onUserAbort = () => controller.abort(userSignal.reason);
    if (userSignal) {
        if (userSignal.aborted) {
            controller.abort(userSignal.reason);
        } else {
            userSignal.addEventListener('abort', onUserAbort, { once: true });
        }
    }

    return {
        signal: controller.signal,
        cleanup: () => {
            clearTimeout(timerId);
            if (userSignal) {
                userSignal.removeEventListener('abort', onUserAbort);
            }
        }
    };
}

/**
 * Thực thi HTTP request tới Backend API với timeout mặc định 3 giây.
 * @param {string} url
 * @param {{ method?: string, body?: unknown, qrToken?: string | null, timeoutMs?: number, signal?: AbortSignal | null }} [options]
 */
export async function apiRequest(
    url,
    { method = 'GET', body = null, qrToken = null, timeoutMs = DEFAULT_TIMEOUT_MS, signal: userSignal = null } = {}
) {
    const { signal, cleanup } = createDeadlineSignal(timeoutMs, userSignal);

    const headers = {
        Accept: 'application/json'
    };

    if (body !== null && body !== undefined) {
        headers['Content-Type'] = 'application/json';
    }

    if (qrToken) {
        headers['X-QR-Token'] = qrToken;
    }

    try {
        const response = await fetch(url, {
            method,
            headers,
            credentials: 'same-origin', // Tự động gửi Auth Cookie cho các API POS (SUC-02)
            body: body !== null && body !== undefined ? JSON.stringify(body) : null,
            signal
        });

        const payload = response.status === 204
            ? null
            : await response.json().catch(() => null);

        if (response.status === 409) {
            const conflictError = new ApiError(
                payload?.message || 'Đơn hàng vừa được cập nhật ở thiết bị khác. Vui lòng tải lại.',
                {
                    type: 'CONFLICT',
                    status: 409,
                    errorCode: payload?.errorCode || 'CONCURRENCY_CONFLICT',
                    data: payload
                }
            );
            globalHandlers.onConflict?.(conflictError);
            throw conflictError;
        }

        if (response.status === 401 || response.status === 403) {
            const authError = new ApiError(
                payload?.message || 'Phiên không hợp lệ hoặc bạn không có quyền truy cập.',
                {
                    type: 'AUTH_ERROR',
                    status: response.status,
                    errorCode: payload?.errorCode || (response.status === 401 ? 'UNAUTHORIZED' : 'FORBIDDEN'),
                    data: payload
                }
            );
            globalHandlers.onUnauthorized?.(authError);
            throw authError;
        }

        if (!response.ok) {
            throw new ApiError(
                payload?.message || 'Đã xảy ra lỗi khi xử lý yêu cầu.',
                {
                    type: 'API_ERROR',
                    status: response.status,
                    errorCode: payload?.errorCode || 'API_ERROR',
                    data: payload
                }
            );
        }

        return payload;
    } catch (err) {
        if (err instanceof ApiError) {
            throw err;
        }

        const isTimeout = err?.name === 'TimeoutError'
            || (err?.name === 'AbortError' && !userSignal?.aborted);

        if (isTimeout) {
            throw new ApiError(
                'Kết nối máy chủ quá thời gian (3 giây). Dữ liệu của bạn vẫn được giữ nguyên.',
                { type: 'TIMEOUT', errorCode: 'REQUEST_TIMEOUT', cause: err }
            );
        }

        if (err?.name === 'AbortError') {
            throw new ApiError('Yêu cầu đã bị hủy.', { type: 'ABORTED', errorCode: 'REQUEST_ABORTED', cause: err });
        }

        throw new ApiError(
            'Không thể kết nối tới máy chủ. Vui lòng kiểm tra lại mạng và thử lại.',
            { type: 'NETWORK_ERROR', errorCode: 'NETWORK_ERROR', cause: err }
        );
    } finally {
        cleanup();
    }
}

export const apiClient = {
    request: apiRequest,
    get: (url, options = {}) => apiRequest(url, { ...options, method: 'GET' }),
    post: (url, body, options = {}) => apiRequest(url, { ...options, method: 'POST', body }),
    put: (url, body, options = {}) => apiRequest(url, { ...options, method: 'PUT', body })
};
