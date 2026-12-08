/**
 * menuPage.js — Entry point cho giao diện Khách hàng gọi món QR (SUC-01).
 * Tối ưu quy trình <= 5 bước: Quét QR -> Chọn món -> Ghi chú (tùy chọn) -> Chọn loại đơn -> Gửi đơn.
 */

import { apiClient, setApiErrorHandlers } from '../core/apiClient.js';
import { storageManager } from '../core/storageManager.js';
import { cartManager } from '../stores/cartManager.js';

const currencyFormatter = new Intl.NumberFormat('vi-VN');
const formatVnd = (amount) => `${currencyFormatter.format(amount)}đ`;

const els = {
    toastBanner: document.getElementById('toastBanner'),
    toastMessage: document.getElementById('toastMessage'),
    qrLockedView: document.getElementById('qrLockedView'),
    qrLockedMessage: document.getElementById('qrLockedMessage'),
    categoryTabs: document.getElementById('categoryTabs'),
    menuContainer: document.getElementById('menuContainer'),
    cartBar: document.getElementById('cartBar'),
    openCartBtn: document.getElementById('openCartBtn'),
    cartBarCount: document.getElementById('cartBarCount'),
    cartBarTotal: document.getElementById('cartBarTotal'),

    itemDialog: document.getElementById('itemDialog'),
    itemDialogTitle: document.getElementById('itemDialogTitle'),
    itemDialogDesc: document.getElementById('itemDialogDesc'),
    itemDialogPrice: document.getElementById('itemDialogPrice'),
    itemQtyMinus: document.getElementById('itemQtyMinus'),
    itemQtyPlus: document.getElementById('itemQtyPlus'),
    itemQtyValue: document.getElementById('itemQtyValue'),
    itemNoteInput: document.getElementById('itemNoteInput'),
    closeItemDialogBtn: document.getElementById('closeItemDialogBtn'),
    confirmAddItemBtn: document.getElementById('confirmAddItemBtn'),

    cartDialog: document.getElementById('cartDialog'),
    closeCartDialogBtn: document.getElementById('closeCartDialogBtn'),
    cartItemsList: document.getElementById('cartItemsList'),
    orderNoteInput: document.getElementById('orderNoteInput'),
    cartDialogTotal: document.getElementById('cartDialogTotal'),
    submitOrderBtn: document.getElementById('submitOrderBtn')
};

/** @type {string | null} */
let activeQrToken = null;
/** @type {Map<number, object>} */
const menuItemsById = new Map();
/** @type {object | null} */
let selectedMenuItem = null;
let modalQty = 1;
let toastTimer = null;

function showToast(message, variant = 'info') {
    if (!els.toastBanner || !els.toastMessage) return;
    els.toastMessage.textContent = message;
    els.toastBanner.className = `hb-toast${variant === 'error' ? ' is-error' : variant === 'success' ? ' is-success' : ''}`;
    els.toastBanner.hidden = false;

    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => {
        els.toastBanner.hidden = true;
    }, 3500);
}

function showLockedScreen(message) {
    storageManager.clearQrToken();
    els.categoryTabs.hidden = true;
    els.menuContainer.hidden = true;
    els.cartBar.hidden = true;
    els.qrLockedMessage.textContent = message || 'Phiên gọi món không hợp lệ hoặc đã hết hạn. Vui lòng quét lại mã QR tại quán.';
    els.qrLockedView.hidden = false;
}

/**
 * Fallback light-dismiss cho trình duyệt chưa hỗ trợ thuộc tính native <dialog closedby="any"> (Safari).
 */
function setupDialogLightDismissFallback() {
    if ('closedBy' in HTMLDialogElement.prototype) return;

    const isOutside = (e, dialog) => {
        const rect = dialog.getBoundingClientRect();
        return e.clientX < rect.left || e.clientX > rect.right || e.clientY < rect.top || e.clientY > rect.bottom;
    };

    for (const dialog of document.querySelectorAll('dialog[closedby="any"]')) {
        let pressedOutside = false;
        dialog.addEventListener('pointerdown', (e) => {
            pressedOutside = isOutside(e, dialog);
        });
        dialog.addEventListener('pointerup', (e) => {
            if (pressedOutside && isOutside(e, dialog)) {
                dialog.close();
            }
        });
    }
}

function renderCategoryTabs(categories) {
    const buttons = categories.map((cat, idx) => {
        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = `hb-tab-btn${idx === 0 ? ' is-active' : ''}`;
        btn.dataset.categoryIndex = String(idx);
        btn.textContent = cat.tenDanhMuc;
        return btn;
    });

    els.categoryTabs.replaceChildren(...buttons);
    els.categoryTabs.hidden = categories.length === 0;
}

function renderMenu(categories) {
    menuItemsById.clear();

    if (!categories || categories.length === 0) {
        const empty = document.createElement('div');
        empty.className = 'hb-state-box';
        const p = document.createElement('p');
        p.textContent = 'Thực đơn hiện đang được cập nhật.';
        empty.appendChild(p);
        els.menuContainer.replaceChildren(empty);
        return;
    }

    const sections = categories.map((cat, idx) => {
        const section = document.createElement('section');
        section.id = `cat-${idx}`;

        const heading = document.createElement('h2');
        heading.className = 'hb-category-title';
        heading.textContent = cat.tenDanhMuc;
        section.appendChild(heading);

        const list = document.createElement('div');
        list.className = 'hb-menu-list';

        for (const item of cat.items) {
            menuItemsById.set(item.monAnId, item);

            const card = document.createElement('article');
            card.className = `hb-menu-card${item.conHang ? '' : ' is-sold-out'}`;
            card.dataset.monAnId = String(item.monAnId);

            const img = document.createElement('img');
            img.className = 'hb-menu-thumb';
            img.width = 84;
            img.height = 84;
            img.loading = 'lazy';
            img.alt = item.tenMon;
            img.src = item.hinhAnhUrl || '/favicon.ico';
            img.onerror = () => { img.src = '/favicon.ico'; };

            const info = document.createElement('div');
            info.className = 'hb-menu-info';

            const nameEl = document.createElement('h3');
            nameEl.className = 'hb-menu-name';
            nameEl.textContent = item.tenMon;
            info.appendChild(nameEl);

            if (item.moTa) {
                const descEl = document.createElement('p');
                descEl.className = 'hb-menu-desc';
                descEl.textContent = item.moTa;
                info.appendChild(descEl);
            }

            const priceEl = document.createElement('div');
            priceEl.className = 'hb-menu-price';
            priceEl.textContent = formatVnd(item.donGia);
            info.appendChild(priceEl);

            if (!item.conHang) {
                const soldOut = document.createElement('span');
                soldOut.className = 'hb-badge-soldout';
                soldOut.textContent = 'Tạm hết món';
                info.appendChild(soldOut);
            }

            const addBtn = document.createElement('button');
            addBtn.type = 'button';
            addBtn.className = 'hb-add-btn';
            addBtn.dataset.action = 'quick-add';
            addBtn.dataset.monAnId = String(item.monAnId);
            addBtn.disabled = !item.conHang;
            addBtn.setAttribute('aria-label', `Thêm ${item.tenMon}`);
            addBtn.textContent = '+';

            card.append(img, info, addBtn);
            list.appendChild(card);
        }

        section.appendChild(list);
        return section;
    });

    els.menuContainer.replaceChildren(...sections);
}

function openItemModal(item) {
    if (!item || !item.conHang) return;
    selectedMenuItem = item;
    modalQty = 1;

    els.itemDialogTitle.textContent = item.tenMon;
    els.itemDialogDesc.textContent = item.moTa || '';
    els.itemDialogPrice.textContent = formatVnd(item.donGia);
    els.itemQtyValue.textContent = '1';
    els.itemNoteInput.value = '';

    els.itemDialog.showModal();
}

function renderCartUI(state) {
    const totalCount = cartManager.getTotalCount();
    const totalAmount = cartManager.getTotalAmount();

    els.cartBar.hidden = totalCount === 0;
    els.cartBarCount.textContent = `${totalCount} món`;
    els.cartBarTotal.textContent = formatVnd(totalAmount);
    els.cartDialogTotal.textContent = formatVnd(totalAmount);

    const radio = document.querySelector(`input[name="loaiDon"][value="${state.loaiDon}"]`);
    if (radio) radio.checked = true;
    if (els.orderNoteInput.value !== state.ghiChuChung) {
        els.orderNoteInput.value = state.ghiChuChung;
    }

    if (state.items.length === 0) {
        const empty = document.createElement('p');
        empty.className = 'hb-subtitle';
        empty.textContent = 'Giỏ hàng đang trống.';
        els.cartItemsList.replaceChildren(empty);
        els.submitOrderBtn.disabled = true;
        return;
    }

    els.submitOrderBtn.disabled = false;

    const rows = state.items.map((item, idx) => {
        const row = document.createElement('div');
        row.className = 'hb-cart-item';

        const left = document.createElement('div');
        const title = document.createElement('strong');
        title.textContent = item.tenMon;
        left.appendChild(title);

        if (item.ghiChuMon) {
            const note = document.createElement('div');
            note.className = 'hb-cart-item-note';
            note.textContent = `Ghi chú: ${item.ghiChuMon}`;
            left.appendChild(note);
        }

        const price = document.createElement('div');
        price.className = 'hb-menu-price';
        price.textContent = formatVnd(item.donGia * item.soLuong);
        left.appendChild(price);

        const controls = document.createElement('div');
        controls.className = 'hb-qty-controls';

        const minusBtn = document.createElement('button');
        minusBtn.type = 'button';
        minusBtn.className = 'hb-qty-btn';
        minusBtn.dataset.cartAction = 'dec';
        minusBtn.dataset.index = String(idx);
        minusBtn.setAttribute('aria-label', `Giảm ${item.tenMon}`);
        minusBtn.textContent = '−';

        const qtySpan = document.createElement('span');
        qtySpan.className = 'hb-qty-value';
        qtySpan.textContent = String(item.soLuong);

        const plusBtn = document.createElement('button');
        plusBtn.type = 'button';
        plusBtn.className = 'hb-qty-btn';
        plusBtn.dataset.cartAction = 'inc';
        plusBtn.dataset.index = String(idx);
        plusBtn.setAttribute('aria-label', `Tăng ${item.tenMon}`);
        plusBtn.textContent = '+';

        controls.append(minusBtn, qtySpan, plusBtn);
        row.append(left, controls);
        return row;
    });

    els.cartItemsList.replaceChildren(...rows);
}

async function handleSubmitOrder() {
    if (!activeQrToken || cartManager.getTotalCount() === 0) return;

    els.submitOrderBtn.disabled = true;
    els.submitOrderBtn.textContent = 'Đang gửi đơn...';

    try {
        const createdOrder = await apiClient.post(
            '/api/orders',
            cartManager.toCreateOrderPayload(),
            { qrToken: activeQrToken }
        );

        // Thành công (201 Created) -> xóa giỏ hàng tạm và chuyển sang trang theo dõi Số thứ tự
        cartManager.clear();
        els.cartDialog.close();
        window.location.href = `/Customer/Tracking/${createdOrder.orderId}`;
    } catch (err) {
        // Lỗi mạng/timeout -> giữ nguyên 100% giỏ hàng trong localStorage (NFR-02)
        showToast(err.message || 'Không thể gửi đơn hàng. Vui lòng thử lại.', 'error');
        els.submitOrderBtn.disabled = false;
        els.submitOrderBtn.textContent = 'Gửi đơn hàng';
    }
}

function bindEvents() {
    // Event delegation trên thanh danh mục
    els.categoryTabs.addEventListener('click', (e) => {
        const btn = e.target.closest('.hb-tab-btn');
        if (!btn) return;
        for (const tab of els.categoryTabs.querySelectorAll('.hb-tab-btn')) {
            tab.classList.toggle('is-active', tab === btn);
        }
        const targetSection = document.getElementById(`cat-${btn.dataset.categoryIndex}`);
        targetSection?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    });

    // Event delegation trên danh sách món ăn
    els.menuContainer.addEventListener('click', (e) => {
        const quickAddBtn = e.target.closest('[data-action="quick-add"]');
        if (quickAddBtn) {
            const item = menuItemsById.get(Number(quickAddBtn.dataset.monAnId));
            if (item && item.conHang) {
                cartManager.addItem(item, 1, '');
                showToast(`Đã thêm "${item.tenMon}" vào giỏ`, 'success');
            }
            return;
        }

        const card = e.target.closest('.hb-menu-card');
        if (card) {
            const item = menuItemsById.get(Number(card.dataset.monAnId));
            openItemModal(item);
        }
    });

    // Bottom sheet tùy chỉnh món
    els.closeItemDialogBtn.addEventListener('click', () => els.itemDialog.close());
    els.itemQtyMinus.addEventListener('click', () => {
        modalQty = Math.max(1, modalQty - 1);
        els.itemQtyValue.textContent = String(modalQty);
    });
    els.itemQtyPlus.addEventListener('click', () => {
        modalQty = Math.min(100, modalQty + 1);
        els.itemQtyValue.textContent = String(modalQty);
    });
    els.confirmAddItemBtn.addEventListener('click', () => {
        if (!selectedMenuItem) return;
        cartManager.addItem(selectedMenuItem, modalQty, els.itemNoteInput.value);
        els.itemDialog.close();
        showToast(`Đã thêm ${modalQty} "${selectedMenuItem.tenMon}"`, 'success');
    });

    // Ngăn kéo giỏ hàng
    els.openCartBtn.addEventListener('click', () => els.cartDialog.showModal());
    els.closeCartDialogBtn.addEventListener('click', () => els.cartDialog.close());

    els.cartItemsList.addEventListener('click', (e) => {
        const btn = e.target.closest('[data-cart-action]');
        if (!btn) return;
        const idx = Number(btn.dataset.index);
        cartManager.updateItemQuantity(idx, btn.dataset.cartAction === 'inc' ? 1 : -1);
    });

    document.querySelectorAll('input[name="loaiDon"]').forEach((radio) => {
        radio.addEventListener('change', (e) => cartManager.setLoaiDon(e.target.value));
    });

    els.orderNoteInput.addEventListener('input', (e) => {
        cartManager.setGhiChuChung(e.target.value);
    });

    els.submitOrderBtn.addEventListener('click', handleSubmitOrder);
}

async function init() {
    setupDialogLightDismissFallback();
    bindEvents();

    setApiErrorHandlers({
        onUnauthorized: (err) => showLockedScreen(err.message)
    });

    // Bước 1: Lấy token từ URL (?token=) hoặc sessionStorage
    activeQrToken = storageManager.extractAndPersistQrTokenFromUrl();
    if (!activeQrToken) {
        showLockedScreen('Không tìm thấy mã phiên QR. Vui lòng quét mã QR tại quán.');
        return;
    }

    cartManager.init(activeQrToken);
    cartManager.subscribe(renderCartUI);

    try {
        const categories = await apiClient.get('/api/orders/menu', { qrToken: activeQrToken });
        renderCategoryTabs(categories);
        renderMenu(categories);
    } catch (err) {
        if (err.type !== 'AUTH_ERROR') {
            showToast(err.message || 'Không thể tải thực đơn.', 'error');
            const retryBox = document.createElement('div');
            retryBox.className = 'hb-state-box';
            const msg = document.createElement('p');
            msg.textContent = err.message || 'Lỗi kết nối khi tải thực đơn.';
            const retryBtn = document.createElement('button');
            retryBtn.type = 'button';
            retryBtn.className = 'hb-btn-primary';
            retryBtn.textContent = 'Thử lại';
            retryBtn.addEventListener('click', () => window.location.reload());
            retryBox.append(msg, retryBtn);
            els.menuContainer.replaceChildren(retryBox);
        }
    }
}

init();
