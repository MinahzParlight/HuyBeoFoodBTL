/**
 * posBoard.js — Entry point màn hình POS Thu ngân (SUC-02).
 * Quản lý hàng đợi đơn hàng FIFO, lọc trạng thái, tìm theo SoThuTu (debounce 200ms + phím tắt '/'),
 * kết nối SignalR (/hubs/order -> JoinPosGroup) nhận NewOrder tức thì và xử lý 409 Conflict.
 */

import { apiClient, setApiErrorHandlers } from '../core/apiClient.js';
import { createOrderSignalRClient } from '../core/signalrClient.js';
import { OrderEditor } from '../components/pos/orderEditor.js';

const currencyFormatter = new Intl.NumberFormat('vi-VN');
const formatVnd = (amount) => `${currencyFormatter.format(amount)}đ`;

const STATUS_LABELS = Object.freeze({
    0: 'Chờ xác nhận',
    1: 'Đã xác nhận',
    2: 'Đang chế biến',
    3: 'Sẵn sàng',
    4: 'Hoàn thành',
    5: 'Đã hủy'
});

function createMaterialIcon(name) {
    const span = document.createElement('span');
    span.className = 'material-symbols-outlined';
    span.setAttribute('aria-hidden', 'true');
    span.textContent = name;
    return span;
}

const els = {
    root: document.getElementById('posRoot'),
    connBadge: document.getElementById('posConnBadge'),
    connText: document.getElementById('posConnText'),
    searchInput: document.getElementById('searchQueueInput'),
    filterTabs: document.getElementById('statusFilterTabs'),
    countAll: document.getElementById('countAll'),
    countPending: document.getElementById('countPending'),
    countConfirmed: document.getElementById('countConfirmed'),
    refreshBtn: document.getElementById('refreshOrdersBtn'),
    queueList: document.getElementById('orderQueueList'),
    detailTitle: document.getElementById('detailPanelTitle'),
    detailOrderIdPill: document.getElementById('detailOrderIdPill'),
    detailCreatedAt: document.getElementById('detailCreatedAt'),
    detailCreatedAtText: document.getElementById('detailCreatedAtText'),
    detailStatusTag: document.getElementById('detailStatusTag'),
    detailContent: document.getElementById('orderDetailContent'),
    toast: document.getElementById('posToast'),
    cancelDialog: document.getElementById('cancelDialog'),
    cancelReasonInput: document.getElementById('cancelReasonInput'),
    cancelCloseBtn: document.getElementById('cancelDialogCloseBtn'),
    confirmCancelBtn: document.getElementById('confirmCancelOrderBtn'),
    conflictDialog: document.getElementById('conflictDialog'),
    conflictMessage: document.getElementById('conflictDialogMessage'),
    reloadAfterConflictBtn: document.getElementById('reloadAfterConflictBtn')
};

const branchId = Number(els.root?.dataset.branchId || 1);
/** @type {Array<object>} */
let allOrders = [];
let activeStatusFilter = '';
let searchQueueNumber = '';
let selectedOrderId = null;
let flashOrderId = null;
let toastTimer = null;
let searchDebounceTimer = null;

function showToast(message, variant = 'info') {
    els.toast.textContent = message;
    els.toast.className = `hb-pos-toast${variant === 'success' ? ' is-success' : variant === 'error' ? ' is-error' : ''}`;
    els.toast.hidden = false;

    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => {
        els.toast.hidden = true;
    }, 3500);
}

function playNewOrderBeep() {
    try {
        const AudioCtx = window.AudioContext || window.webkitAudioContext;
        if (!AudioCtx) return;
        const ctx = new AudioCtx();
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = 'sine';
        osc.frequency.value = 880;
        gain.gain.value = 0.08;
        osc.connect(gain);
        gain.connect(ctx.destination);
        osc.start();
        osc.stop(ctx.currentTime + 0.14);
    } catch {
        // Trình duyệt có thể chặn autoplay audio trước khi user tương tác
    }
}

function setupDialogLightDismissFallback() {
    if ('closedBy' in HTMLDialogElement.prototype) return;

    const isOutside = (e, dialog) => {
        const rect = dialog.getBoundingClientRect();
        return e.clientX < rect.left || e.clientX > rect.right || e.clientY < rect.top || e.clientY > rect.bottom;
    };

    for (const dialog of document.querySelectorAll('dialog[closedby="any"]')) {
        let pressedOutside = false;
        dialog.addEventListener('pointerdown', (e) => { pressedOutside = isOutside(e, dialog); });
        dialog.addEventListener('pointerup', (e) => {
            if (pressedOutside && isOutside(e, dialog)) dialog.close();
        });
    }
}

function updateConnectionBadge(state) {
    if (state === 'connected') {
        els.connText.textContent = 'SignalR: Trực tuyến';
        els.connBadge.className = 'hb-pos-badge is-online';
    } else if (state === 'reconnecting') {
        els.connText.textContent = 'Mất kết nối — Đang thử lại...';
        els.connBadge.className = 'hb-pos-badge is-reconnecting';
    } else {
        els.connText.textContent = 'SignalR: Ngoại tuyến';
        els.connBadge.className = 'hb-pos-badge';
    }
}

function updateFilterCounts() {
    els.countAll.textContent = String(allOrders.length);
    els.countPending.textContent = String(allOrders.filter((o) => o.trangThaiDon === 0).length);
    els.countConfirmed.textContent = String(allOrders.filter((o) => o.trangThaiDon === 1).length);
}

function renderOrderQueue() {
    updateFilterCounts();

    const filtered = allOrders.filter((o) => {
        if (activeStatusFilter !== '' && String(o.trangThaiDon) !== activeStatusFilter) {
            return false;
        }
        if (searchQueueNumber && !String(o.soThuTu).includes(searchQueueNumber)) {
            return false;
        }
        return true;
    });

    if (filtered.length === 0) {
        const empty = document.createElement('div');
        empty.className = 'hb-empty-state';
        const msg = document.createElement('span');
        msg.textContent = 'Không có đơn hàng nào trong mục này.';
        empty.append(createMaterialIcon('inbox'), msg);
        els.queueList.replaceChildren(empty);
        return;
    }

    const cards = filtered.map((order) => {
        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = `hb-order-card${order.orderId === selectedOrderId ? ' is-selected' : ''}${order.orderId === flashOrderId ? ' is-new-flash' : ''}`;
        btn.dataset.orderId = String(order.orderId);

        const top = document.createElement('div');
        top.className = 'hb-order-card-top';

        const left = document.createElement('div');
        left.className = 'hb-order-card-left';

        const stt = document.createElement('span');
        stt.className = 'hb-order-stt tabular-nums';
        stt.textContent = `#${order.soThuTu}`;

        const tag = document.createElement('span');
        tag.className = `hb-status-tag hb-status-${order.trangThaiDon}`;
        tag.textContent = STATUS_LABELS[order.trangThaiDon] || 'Khác';

        left.append(stt, tag);

        const price = document.createElement('span');
        price.className = 'hb-order-price tabular-nums';
        price.textContent = formatVnd(order.tongTienTamTinh);

        top.append(left, price);

        const meta = document.createElement('div');
        meta.className = 'hb-order-meta';

        const diningMeta = document.createElement('span');
        diningMeta.className = 'hb-meta-item';
        const diningText = document.createElement('span');
        diningText.textContent = `${order.loaiDon === 2 ? 'Mang về' : 'Tại chỗ'} • ${order.tongSoMon ?? 0} món`;
        diningMeta.append(createMaterialIcon('restaurant'), diningText);

        const timeMeta = document.createElement('span');
        timeMeta.className = 'hb-meta-item hb-mono tabular-nums';
        const timeText = document.createElement('span');
        timeText.textContent = new Date(order.thoiGianTao).toLocaleTimeString('vi-VN', { hour12: false });
        timeMeta.append(createMaterialIcon('schedule'), timeText);

        meta.append(diningMeta, timeMeta);

        btn.append(top, meta);
        return btn;
    });

    els.queueList.replaceChildren(...cards);
}

const editor = new OrderEditor({
    container: els.detailContent,
    titleEl: els.detailTitle,
    orderIdPillEl: els.detailOrderIdPill,
    createdAtWrapEl: els.detailCreatedAt,
    createdAtTextEl: els.detailCreatedAtText,
    statusTagEl: els.detailStatusTag,
    cancelDialog: els.cancelDialog,
    cancelReasonInput: els.cancelReasonInput,
    cancelCloseBtn: els.cancelCloseBtn,
    confirmCancelBtn: els.confirmCancelBtn,
    onToast: showToast,
    onOrderMutated: (mutatedOrder) => {
        upsertOrderSummary({
            orderId: mutatedOrder.orderId,
            soThuTu: mutatedOrder.soThuTu,
            loaiDon: mutatedOrder.loaiDon,
            trangThaiDon: mutatedOrder.trangThaiDon,
            tongTienTamTinh: mutatedOrder.tongTienTamTinh,
            tongSoMon: (mutatedOrder.items || []).reduce((s, i) => s + i.soLuong, 0),
            thoiGianTao: mutatedOrder.thoiGianTao,
            rowVersion: mutatedOrder.rowVersion
        });
        renderOrderQueue();
    }
});

function upsertOrderSummary(summary, isNewArrival = false) {
    const idx = allOrders.findIndex((o) => o.orderId === summary.orderId);
    if (idx >= 0) {
        allOrders = allOrders.with(idx, { ...allOrders[idx], ...summary });
    } else {
        allOrders = [...allOrders, summary].toSorted(
            (a, b) => new Date(a.thoiGianTao).getTime() - new Date(b.thoiGianTao).getTime()
        );
    }

    if (isNewArrival) {
        flashOrderId = summary.orderId;
        setTimeout(() => {
            if (flashOrderId === summary.orderId) flashOrderId = null;
        }, 2000);
    }
}

async function loadOrders() {
    const orders = await apiClient.get('/api/pos/orders');
    allOrders = Array.isArray(orders) ? orders : [];
    renderOrderQueue();
}

async function selectOrder(orderId) {
    selectedOrderId = orderId;
    renderOrderQueue();

    try {
        const detail = await apiClient.get(`/api/pos/orders/${orderId}`);
        editor.loadOrder(detail);
    } catch (err) {
        if (err.type !== 'AUTH_ERROR') {
            showToast(err.message || 'Không thể tải chi tiết đơn hàng.', 'error');
        }
    }
}

function bindEvents() {
    els.queueList.addEventListener('click', (e) => {
        const card = e.target.closest('.hb-order-card');
        if (!card) return;
        selectOrder(Number(card.dataset.orderId));
    });

    els.filterTabs.addEventListener('click', (e) => {
        const btn = e.target.closest('.hb-filter-btn');
        if (!btn) return;
        activeStatusFilter = btn.dataset.status ?? '';
        for (const tab of els.filterTabs.querySelectorAll('.hb-filter-btn')) {
            const isSelected = tab === btn;
            tab.classList.toggle('is-active', isSelected);
            tab.setAttribute('aria-selected', String(isSelected));
        }
        renderOrderQueue();
    });

    // Tìm nhanh theo SoThuTu (debounce 200ms - NFR-14)
    els.searchInput.addEventListener('input', (e) => {
        clearTimeout(searchDebounceTimer);
        searchDebounceTimer = setTimeout(() => {
            searchQueueNumber = e.target.value.replaceAll('#', '').trim();
            renderOrderQueue();
        }, 200);
    });

    // Phím tắt '/' để focus nhanh ô tìm kiếm Số thứ tự
    document.addEventListener('keydown', (e) => {
        if (e.key === '/' && document.activeElement?.tagName !== 'INPUT' && document.activeElement?.tagName !== 'TEXTAREA') {
            e.preventDefault();
            els.searchInput.focus();
        }
    });

    els.refreshBtn.addEventListener('click', async () => {
        await loadOrders();
        if (selectedOrderId) await selectOrder(selectedOrderId);
        showToast('Đã tải lại danh sách đơn hàng');
    });

    els.reloadAfterConflictBtn.addEventListener('click', async () => {
        els.conflictDialog.close();
        await loadOrders();
        if (selectedOrderId) {
            await selectOrder(selectedOrderId);
        }
    });
}

async function init() {
    setupDialogLightDismissFallback();
    bindEvents();

    setApiErrorHandlers({
        onUnauthorized: (err) => {
            if (err.status === 401) {
                window.location.href = '/pos/login';
            } else {
                showToast(err.message || 'Bạn không có quyền thực hiện thao tác này.', 'error');
            }
        },
        onConflict: (err) => {
            els.conflictMessage.textContent = err.message || 'Đơn hàng vừa bị thay đổi bởi thiết bị khác.';
            if (!els.conflictDialog.open) {
                els.conflictDialog.showModal();
            }
        }
    });

    try {
        const [, menu] = await Promise.all([
            loadOrders(),
            apiClient.get('/api/pos/orders/menu')
        ]);
        editor.setBranchMenu(menu);

        // Tự chọn đơn đầu tiên nếu có sẵn để màn hình POS hiển thị ngay chi tiết
        if (allOrders.length > 0 && !selectedOrderId) {
            await selectOrder(allOrders[0].orderId);
        }
    } catch (err) {
        if (err.type !== 'AUTH_ERROR') {
            showToast(err.message || 'Lỗi tải dữ liệu POS.', 'error');
        }
    }

    const signalr = createOrderSignalRClient({
        onConnectionStateChange: updateConnectionBadge,
        onResync: async () => {
            await loadOrders();
            if (selectedOrderId) {
                await selectOrder(selectedOrderId);
            }
            showToast('Đã đồng bộ lại danh sách đơn mới nhất', 'success');
        }
    });

    signalr.onNewOrder((payload) => {
        upsertOrderSummary(payload, true);
        renderOrderQueue();
        playNewOrderBeep();
        showToast(`Có đơn mới #${payload.soThuTu} (${formatVnd(payload.tongTienTamTinh)})`, 'success');
    });

    signalr.onOrderUpdated(async (payload) => {
        upsertOrderSummary({
            orderId: payload.orderId,
            soThuTu: payload.soThuTu,
            loaiDon: payload.loaiDon,
            tongTienTamTinh: payload.tongTienTamTinh,
            tongSoMon: (payload.items || []).reduce((s, i) => s + i.soLuong, 0),
            rowVersion: payload.rowVersion
        });
        renderOrderQueue();
        if (selectedOrderId === payload.orderId) {
            await selectOrder(payload.orderId);
        }
    });

    signalr.onOrderStatusUpdated(async (payload) => {
        upsertOrderSummary({
            orderId: payload.orderId,
            soThuTu: payload.soThuTu,
            trangThaiDon: payload.trangThaiDon,
            rowVersion: payload.rowVersion
        });
        renderOrderQueue();
        if (selectedOrderId === payload.orderId) {
            await selectOrder(payload.orderId);
        }
    });

    try {
        await signalr.start();
        await signalr.joinPosGroup(branchId);
    } catch {
        updateConnectionBadge('disconnected');
    }
}

init();
