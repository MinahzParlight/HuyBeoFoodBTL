/**
 * trackingPage.js — Entry point cho màn hình Theo dõi trạng thái đơn hàng theo Số thứ tự (SUC-01).
 * Kết nối SignalR (/hubs/order -> JoinOrderGroup) và tự động đồng bộ bù khi reconnect.
 */

import { apiClient, setApiErrorHandlers } from '../core/apiClient.js';
import { storageManager } from '../core/storageManager.js';
import { createOrderSignalRClient } from '../core/signalrClient.js';

const currencyFormatter = new Intl.NumberFormat('vi-VN');
const formatVnd = (amount) => `${currencyFormatter.format(amount)}đ`;

const STATUS_LABELS = Object.freeze({
    0: 'Chờ xác nhận',
    1: 'Đã xác nhận',
    2: 'Đang chế biến',
    3: 'Sẵn sàng phục vụ',
    4: 'Hoàn thành',
    5: 'Đã hủy'
});

const PROGRESS_STEPS = [
    { status: 0, label: 'Chờ xác nhận' },
    { status: 1, label: 'Đã xác nhận' },
    { status: 2, label: 'Đang chế biến' },
    { status: 3, label: 'Sẵn sàng phục vụ' }
];

const els = {
    root: document.getElementById('trackingRoot'),
    connectionBadge: document.getElementById('connectionBadge'),
    toastBanner: document.getElementById('toastBanner'),
    toastMessage: document.getElementById('toastMessage'),
    errorBox: document.getElementById('trackingErrorBox'),
    errorMessage: document.getElementById('trackingErrorMessage'),
    content: document.getElementById('trackingContent'),
    queueNumber: document.getElementById('queueNumberDisplay'),
    diningTypeBadge: document.getElementById('diningTypeBadge'),
    orderStatusBadge: document.getElementById('orderStatusBadge'),
    stepper: document.getElementById('trackingStepper'),
    itemsList: document.getElementById('trackingItemsList'),
    orderNote: document.getElementById('trackingOrderNote'),
    totalPrice: document.getElementById('trackingTotalPrice')
};

/** @type {number} */
let activeOrderId = 0;
/** @type {string | null} */
let activeQrToken = null;
/** @type {object | null} */
let currentOrder = null;
let toastTimer = null;

function showToast(message, variant = 'info') {
    els.toastMessage.textContent = message;
    els.toastBanner.className = `hb-toast${variant === 'error' ? ' is-error' : variant === 'success' ? ' is-success' : ''}`;
    els.toastBanner.hidden = false;

    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => {
        els.toastBanner.hidden = true;
    }, 3500);
}

function showError(message) {
    els.content.hidden = true;
    els.errorMessage.textContent = message;
    els.errorBox.hidden = false;
}

function updateConnectionBadge(state) {
    if (state === 'connected') {
        els.connectionBadge.textContent = 'Trực tuyến';
        els.connectionBadge.className = 'hb-conn-badge is-online';
    } else if (state === 'reconnecting') {
        els.connectionBadge.textContent = 'Đang kết nối lại...';
        els.connectionBadge.className = 'hb-conn-badge is-reconnecting';
    } else {
        els.connectionBadge.textContent = 'Ngoại tuyến';
        els.connectionBadge.className = 'hb-conn-badge';
    }
}

function renderStepper(trangThaiDon) {
    if (trangThaiDon === 5) {
        const li = document.createElement('li');
        li.className = 'hb-step is-current';
        const dot = document.createElement('span');
        dot.className = 'hb-step-dot';
        dot.textContent = '✕';
        const text = document.createElement('span');
        text.textContent = 'Đơn hàng đã bị hủy';
        li.append(dot, text);
        els.stepper.replaceChildren(li);
        return;
    }

    const nodes = PROGRESS_STEPS.map((step, index) => {
        const li = document.createElement('li');
        const isDone = trangThaiDon > step.status || trangThaiDon === 4;
        const isCurrent = trangThaiDon === step.status;
        li.className = `hb-step${isDone ? ' is-done' : isCurrent ? ' is-current' : ''}`;

        const dot = document.createElement('span');
        dot.className = 'hb-step-dot';
        dot.textContent = isDone ? '✓' : String(index + 1);

        const label = document.createElement('span');
        label.textContent = step.label;

        li.append(dot, label);
        return li;
    });

    els.stepper.replaceChildren(...nodes);
}

function renderOrder(order) {
    currentOrder = order;
    els.errorBox.hidden = true;
    els.content.hidden = false;

    els.queueNumber.textContent = `#${order.soThuTu}`;
    els.diningTypeBadge.textContent = order.loaiDon === 2 ? 'Mang về' : 'Tại chỗ';
    els.orderStatusBadge.textContent = STATUS_LABELS[order.trangThaiDon] || 'Đang xử lý';
    els.totalPrice.textContent = formatVnd(order.tongTienTamTinh);

    renderStepper(order.trangThaiDon);

    const rows = (order.items || []).map((item) => {
        const row = document.createElement('div');
        row.className = 'hb-cart-item';

        const left = document.createElement('div');
        const title = document.createElement('strong');
        title.textContent = `${item.soLuong}x ${item.tenMon}`;
        left.appendChild(title);

        if (item.ghiChuMon) {
            const note = document.createElement('div');
            note.className = 'hb-cart-item-note';
            note.textContent = `Ghi chú: ${item.ghiChuMon}`;
            left.appendChild(note);
        }

        const price = document.createElement('strong');
        price.textContent = formatVnd(item.donGiaTaiThoiDiem * item.soLuong);

        row.append(left, price);
        return row;
    });

    els.itemsList.replaceChildren(...rows);

    if (order.ghiChuChung) {
        els.orderNote.textContent = `Ghi chú đơn: ${order.ghiChuChung}`;
        els.orderNote.hidden = false;
    } else {
        els.orderNote.hidden = true;
    }
}

async function fetchLatestOrder() {
    const order = await apiClient.get(`/api/orders/${activeOrderId}/tracking`, { qrToken: activeQrToken });
    renderOrder(order);
    return order;
}

async function init() {
    setApiErrorHandlers({
        onUnauthorized: (err) => {
            storageManager.clearQrToken();
            showError(err.message || 'Phiên QR không hợp lệ hoặc đã hết hạn. Vui lòng quét lại mã QR.');
        }
    });

    const params = new URLSearchParams(window.location.search);
    activeOrderId = Number(els.root?.dataset.orderId || params.get('orderId') || 0);
    activeQrToken = storageManager.extractAndPersistQrTokenFromUrl();

    if (!activeOrderId || !activeQrToken) {
        showError('Thiếu thông tin đơn hàng hoặc phiên QR hợp lệ.');
        return;
    }

    try {
        await fetchLatestOrder();
    } catch (err) {
        if (err.type !== 'AUTH_ERROR') {
            showError(err.message || 'Không thể tải thông tin đơn hàng.');
        }
        return;
    }

    // Kết nối SignalR (/hubs/order) nhận cập nhật thời gian thực
    const signalr = createOrderSignalRClient({
        onConnectionStateChange: updateConnectionBadge,
        onResync: async () => {
            await fetchLatestOrder();
            showToast('Đã đồng bộ lại trạng thái đơn mới nhất', 'success');
        }
    });

    signalr.onOrderUpdated((payload) => {
        if (!currentOrder || payload.orderId !== activeOrderId) return;
        renderOrder({
            ...currentOrder,
            loaiDon: payload.loaiDon ?? currentOrder.loaiDon,
            ghiChuChung: payload.ghiChuChung ?? currentOrder.ghiChuChung,
            tongTienTamTinh: payload.tongTienTamTinh ?? currentOrder.tongTienTamTinh,
            items: payload.items ?? currentOrder.items
        });
        showToast('Thu ngân vừa cập nhật món trong đơn của bạn');
    });

    signalr.onOrderConfirmed((payload) => {
        if (!currentOrder || payload.orderId !== activeOrderId) return;
        renderOrder({
            ...currentOrder,
            trangThaiDon: payload.trangThaiDon ?? 1,
            items: payload.items ?? currentOrder.items
        });
        showToast('Đơn hàng của bạn đã được xác nhận!', 'success');
    });

    signalr.onOrderStatusUpdated((payload) => {
        if (!currentOrder || payload.orderId !== activeOrderId) return;
        renderOrder({
            ...currentOrder,
            trangThaiDon: payload.trangThaiDon,
            items: payload.updatedItems ?? currentOrder.items
        });
        showToast(`Trạng thái đơn: ${STATUS_LABELS[payload.trangThaiDon] || 'Đã cập nhật'}`);
    });

    try {
        await signalr.start();
        await signalr.joinOrderGroup(activeOrderId, activeQrToken);
    } catch {
        updateConnectionBadge('disconnected');
    }
}

init();
