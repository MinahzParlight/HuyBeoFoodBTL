/**
 * orderEditor.js — Component cột phải của POS (SUC-02):
 * Hiển thị chi tiết đơn theo bố cục bảng Tên món / SL / Thành tiền,
 * cho phép thu ngân sửa món/số lượng/ghi chú (lưu nháp localStorage),
 * gửi PUT /api/pos/orders/{id}, POST confirm và POST cancel kèm RowVersion (NFR-01, NFR-02).
 */

import { apiClient } from '../../core/apiClient.js';
import { storageManager } from '../../core/storageManager.js';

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

function createMaterialIcon(name) {
    const span = document.createElement('span');
    span.className = 'material-symbols-outlined';
    span.setAttribute('aria-hidden', 'true');
    span.textContent = name;
    return span;
}

export class OrderEditor {
    /**
     * @param {{
     *   container: HTMLElement,
     *   titleEl: HTMLElement,
     *   orderIdPillEl: HTMLElement,
     *   createdAtWrapEl: HTMLElement,
     *   createdAtTextEl: HTMLElement,
     *   statusTagEl: HTMLElement,
     *   cancelDialog: HTMLDialogElement,
     *   cancelReasonInput: HTMLInputElement,
     *   cancelCloseBtn: HTMLButtonElement,
     *   confirmCancelBtn: HTMLButtonElement,
     *   onOrderMutated: (order: object, action: 'updated' | 'confirmed' | 'canceled') => void,
     *   onToast: (message: string, variant?: 'info' | 'success' | 'error') => void
     * }} options
     */
    constructor(options) {
        this._els = options;
        /** @type {object | null} */
        this._order = null;
        /** @type {Array<object>} */
        this._menuItems = [];
        this._isDirty = false;
        this._draftState = null;

        this._bindCancelDialog();
    }

    setBranchMenu(categories) {
        this._menuItems = (categories || []).flatMap((cat) =>
            (cat.items || []).filter((item) => item.conHang)
        );
    }

    getCurrentOrderId() {
        return this._order?.orderId ?? null;
    }

    clear() {
        this._order = null;
        this._draftState = null;
        this._isDirty = false;
        this._els.titleEl.textContent = 'Chi tiết đơn hàng';
        this._els.orderIdPillEl.hidden = true;
        this._els.createdAtWrapEl.hidden = true;
        this._els.statusTagEl.hidden = true;

        const empty = document.createElement('div');
        empty.className = 'hb-empty-state';
        const text = document.createElement('span');
        text.textContent = 'Chọn một đơn hàng ở cột bên trái để xem chi tiết, chỉnh sửa hoặc xác nhận.';
        empty.append(createMaterialIcon('receipt'), text);
        this._els.container.replaceChildren(empty);
    }

    /**
     * Nạp đơn hàng vào trình chỉnh sửa (ưu tiên khôi phục bản nháp localStorage nếu cùng RowVersion).
     */
    loadOrder(order) {
        this._order = order;
        this._isDirty = false;

        const savedDraft = storageManager.getPosDraft(order.orderId);
        if (savedDraft && savedDraft.rowVersion === order.rowVersion && order.trangThaiDon === 0) {
            this._draftState = {
                loaiDon: savedDraft.loaiDon ?? order.loaiDon,
                ghiChuChung: savedDraft.ghiChuChung ?? (order.ghiChuChung || ''),
                items: Array.isArray(savedDraft.items) ? savedDraft.items : this._cloneItems(order.items)
            };
            this._isDirty = true;
        } else {
            this._draftState = {
                loaiDon: order.loaiDon,
                ghiChuChung: order.ghiChuChung || '',
                items: this._cloneItems(order.items)
            };
        }

        this.render();
    }

    _cloneItems(items) {
        return (items || []).map((i) => ({
            monAnId: i.monAnId,
            tenMon: i.tenMon,
            donGiaTaiThoiDiem: i.donGiaTaiThoiDiem,
            soLuong: i.soLuong,
            ghiChuMon: i.ghiChuMon || ''
        }));
    }

    _persistDraft() {
        if (!this._order || !this._draftState) return;
        this._isDirty = true;
        storageManager.savePosDraft(this._order.orderId, {
            orderId: this._order.orderId,
            rowVersion: this._order.rowVersion,
            ...this._draftState
        });
    }

    _computeTotal() {
        if (!this._draftState) return 0;
        return this._draftState.items.reduce(
            (sum, item) => sum + item.donGiaTaiThoiDiem * item.soLuong,
            0
        );
    }

    _computeItemCount() {
        if (!this._draftState) return 0;
        return this._draftState.items.reduce((sum, item) => sum + item.soLuong, 0);
    }

    render() {
        if (!this._order || !this._draftState) {
            this.clear();
            return;
        }

        const order = this._order;
        const canEdit = order.trangThaiDon === 0;

        // Header: Đơn #SoThuTu + Mã #OrderId + Tạo lúc + Status pill
        this._els.titleEl.textContent = `Đơn #${order.soThuTu}`;
        this._els.orderIdPillEl.textContent = `Mã #${order.orderId}`;
        this._els.orderIdPillEl.hidden = false;

        this._els.createdAtTextEl.textContent = `Tạo lúc: ${new Date(order.thoiGianTao).toLocaleTimeString('vi-VN', { hour12: false })}`;
        this._els.createdAtWrapEl.hidden = false;

        this._els.statusTagEl.textContent = STATUS_LABELS[order.trangThaiDon] || 'Không xác định';
        this._els.statusTagEl.className = `hb-status-tag hb-status-${order.trangThaiDon}`;
        this._els.statusTagEl.hidden = false;

        const body = document.createElement('div');
        body.className = 'hb-detail-body';

        // Row 1: Hình thức phục vụ & Số lượng món
        const controlsRow = document.createElement('div');
        controlsRow.className = 'hb-detail-controls-row';

        const diningGroup = document.createElement('div');
        diningGroup.className = 'hb-field-group';
        const diningLabel = document.createElement('label');
        diningLabel.className = 'hb-field-label';
        diningLabel.htmlFor = 'order-type-select';
        diningLabel.textContent = 'Hình thức phục vụ';

        const diningSelect = document.createElement('select');
        diningSelect.id = 'order-type-select';
        diningSelect.className = 'hb-select';
        diningSelect.disabled = !canEdit;
        diningSelect.append(
            new Option('Tại chỗ (Dine-in)', '1', false, this._draftState.loaiDon === 1),
            new Option('Mang về (Take-away)', '2', false, this._draftState.loaiDon === 2)
        );
        diningSelect.addEventListener('change', (e) => {
            this._draftState.loaiDon = Number(e.target.value);
            this._persistDraft();
        });
        diningGroup.append(diningLabel, diningSelect);

        const countChip = document.createElement('div');
        countChip.className = 'hb-count-chip tabular-nums';
        const countText = document.createElement('span');
        countText.textContent = `${this._computeItemCount()} món trong đơn`;
        countChip.append(createMaterialIcon('dining'), countText);

        controlsRow.append(diningGroup, countChip);
        body.appendChild(controlsRow);

        // Row 2: Bảng danh sách món (Tên món | SL | Thành tiền)
        const tableWrap = document.createElement('div');
        tableWrap.className = 'hb-items-table';

        const thead = document.createElement('div');
        thead.className = 'hb-items-thead';
        const thName = document.createElement('span');
        thName.textContent = 'Tên món';
        const thQty = document.createElement('span');
        thQty.className = 'hb-text-center';
        thQty.textContent = 'SL';
        const thTotal = document.createElement('span');
        thTotal.className = 'hb-text-right';
        thTotal.textContent = 'Thành tiền';
        thead.append(thName, thQty, thTotal);

        const tbody = document.createElement('ul');
        tbody.className = 'hb-items-tbody';

        this._draftState.items.forEach((item, idx) => {
            const li = document.createElement('li');
            li.className = 'hb-items-row';

            const nameCol = document.createElement('div');
            const nameEl = document.createElement('div');
            nameEl.className = 'hb-item-name';
            nameEl.textContent = item.tenMon;
            nameCol.appendChild(nameEl);

            if (canEdit) {
                const noteInput = document.createElement('input');
                noteInput.type = 'text';
                noteInput.className = 'hb-input';
                noteInput.style.marginTop = '6px';
                noteInput.style.padding = '5px 10px';
                noteInput.style.fontSize = '13px';
                noteInput.maxLength = 300;
                noteInput.placeholder = 'Ghi chú món...';
                noteInput.value = item.ghiChuMon || '';
                noteInput.addEventListener('input', (e) => {
                    this._draftState.items[idx].ghiChuMon = e.target.value;
                    this._persistDraft();
                });
                nameCol.appendChild(noteInput);
            } else if (item.ghiChuMon) {
                const noteText = document.createElement('div');
                noteText.className = 'hb-item-note-text';
                noteText.textContent = `Ghi chú: ${item.ghiChuMon}`;
                nameCol.appendChild(noteText);
            }

            const qtyCol = document.createElement('div');
            qtyCol.className = 'hb-text-center';

            if (canEdit) {
                const qtyCtrl = document.createElement('div');
                qtyCtrl.className = 'hb-qty-controls';

                const decBtn = document.createElement('button');
                decBtn.type = 'button';
                decBtn.className = 'hb-btn hb-btn-sm';
                decBtn.textContent = '−';
                decBtn.addEventListener('click', () => this._changeItemQty(idx, -1));

                const qtySpan = document.createElement('span');
                qtySpan.className = 'hb-mono tabular-nums';
                qtySpan.style.minWidth = '24px';
                qtySpan.textContent = `x${item.soLuong}`;

                const incBtn = document.createElement('button');
                incBtn.type = 'button';
                incBtn.className = 'hb-btn hb-btn-sm';
                incBtn.textContent = '+';
                incBtn.addEventListener('click', () => this._changeItemQty(idx, 1));

                qtyCtrl.append(decBtn, qtySpan, incBtn);
                qtyCol.appendChild(qtyCtrl);
            } else {
                const badge = document.createElement('span');
                badge.className = 'hb-qty-badge tabular-nums';
                badge.textContent = `x${item.soLuong}`;
                qtyCol.appendChild(badge);
            }

            const priceCol = document.createElement('div');
            priceCol.className = 'hb-text-right hb-item-name tabular-nums';
            priceCol.textContent = formatVnd(item.donGiaTaiThoiDiem * item.soLuong);

            li.append(nameCol, qtyCol, priceCol);
            tbody.appendChild(li);
        });

        tableWrap.append(thead, tbody);
        body.appendChild(tableWrap);

        // Thanh thêm món mới khi đơn còn ở trạng thái Chờ xác nhận
        if (canEdit && this._menuItems.length > 0) {
            const addBar = document.createElement('div');
            addBar.className = 'hb-add-dish-bar';

            const select = document.createElement('select');
            select.className = 'hb-select';
            select.style.flex = '1';
            select.setAttribute('aria-label', 'Chọn món thêm vào đơn');
            for (const m of this._menuItems) {
                select.appendChild(new Option(`${m.tenMon} (${formatVnd(m.donGia)})`, String(m.monAnId)));
            }

            const addBtn = document.createElement('button');
            addBtn.type = 'button';
            addBtn.className = 'hb-btn';
            addBtn.style.whiteSpace = 'nowrap';
            const addText = document.createElement('span');
            addText.textContent = 'Thêm món';
            addBtn.append(createMaterialIcon('add'), addText);
            addBtn.addEventListener('click', () => {
                const monAnId = Number(select.value);
                const dish = this._menuItems.find((m) => m.monAnId === monAnId);
                if (!dish) return;
                this._draftState.items.push({
                    monAnId: dish.monAnId,
                    tenMon: dish.tenMon,
                    donGiaTaiThoiDiem: dish.donGia,
                    soLuong: 1,
                    ghiChuMon: ''
                });
                this._persistDraft();
                this.render();
            });

            addBar.append(select, addBtn);
            body.appendChild(addBar);
        }

        // Row 3: Ghi chú chung của đơn (textarea)
        const noteWrap = document.createElement('div');
        noteWrap.className = 'hb-field-group';
        const noteLabel = document.createElement('label');
        noteLabel.className = 'hb-field-label-strong';
        noteLabel.htmlFor = 'order-note';
        noteLabel.textContent = 'Ghi chú chung của đơn';

        const noteTextarea = document.createElement('textarea');
        noteTextarea.id = 'order-note';
        noteTextarea.rows = 2;
        noteTextarea.className = 'hb-textarea';
        noteTextarea.maxLength = 500;
        noteTextarea.disabled = !canEdit;
        noteTextarea.placeholder = 'Nhập ghi chú cho bếp hoặc thu ngân...';
        noteTextarea.value = this._draftState.ghiChuChung;
        noteTextarea.addEventListener('input', (e) => {
            this._draftState.ghiChuChung = e.target.value;
            this._persistDraft();
        });

        noteWrap.append(noteLabel, noteTextarea);
        body.appendChild(noteWrap);

        // Footer: Tổng tạm tính & các nút hành động
        const footer = document.createElement('footer');
        footer.className = 'hb-detail-actions';

        const totalWrap = document.createElement('div');
        totalWrap.className = 'hb-total-wrap';
        const totalLabel = document.createElement('span');
        totalLabel.className = 'hb-total-label';
        totalLabel.textContent = 'Tổng tạm tính:';
        const totalVal = document.createElement('span');
        totalVal.className = 'hb-total-value tabular-nums';
        totalVal.textContent = formatVnd(this._computeTotal());
        totalWrap.append(totalLabel, totalVal);

        const actions = document.createElement('div');
        actions.className = 'hb-detail-action-group';

        if (canEdit) {
            const cancelBtn = document.createElement('button');
            cancelBtn.type = 'button';
            cancelBtn.className = 'hb-btn hb-btn-danger';
            const cancelText = document.createElement('span');
            cancelText.textContent = 'Hủy đơn';
            cancelBtn.append(createMaterialIcon('cancel'), cancelText);
            cancelBtn.addEventListener('click', () => {
                this._els.cancelReasonInput.value = '';
                this._els.cancelDialog.showModal();
            });

            const saveBtn = document.createElement('button');
            saveBtn.type = 'button';
            saveBtn.className = 'hb-btn';
            const saveText = document.createElement('span');
            saveText.textContent = 'Lưu thay đổi';
            saveBtn.append(createMaterialIcon('save'), saveText);
            saveBtn.addEventListener('click', () => this._handleSaveEdit(saveBtn));

            const confirmBtn = document.createElement('button');
            confirmBtn.type = 'button';
            confirmBtn.className = 'hb-btn hb-btn-primary';
            const confirmText = document.createElement('span');
            confirmText.textContent = 'Xác nhận đơn';
            confirmBtn.append(createMaterialIcon('check_circle'), confirmText);
            confirmBtn.addEventListener('click', () => this._handleConfirm(confirmBtn));

            actions.append(cancelBtn, saveBtn, confirmBtn);
        }

        footer.append(totalWrap, actions);
        this._els.container.replaceChildren(body, footer);
    }

    _changeItemQty(index, delta) {
        const item = this._draftState.items[index];
        if (!item) return;

        const nextQty = item.soLuong + delta;
        if (nextQty <= 0) {
            if (this._draftState.items.length <= 1) {
                this._els.onToast('Đơn hàng phải có ít nhất 1 món.', 'error');
                return;
            }
            this._draftState.items = this._draftState.items.toSpliced(index, 1);
        } else {
            this._draftState.items = this._draftState.items.with(index, {
                ...item,
                soLuong: Math.min(100, nextQty)
            });
        }

        this._persistDraft();
        this.render();
    }

    async _handleSaveEdit(btn) {
        if (!this._order || !this._draftState) return;
        btn.disabled = true;

        try {
            const payload = {
                loaiDon: this._draftState.loaiDon,
                ghiChuChung: this._draftState.ghiChuChung.trim() || null,
                rowVersion: this._order.rowVersion,
                items: this._draftState.items.map((i) => ({
                    monAnId: i.monAnId,
                    soLuong: i.soLuong,
                    ghiChuMon: i.ghiChuMon?.trim() || null
                }))
            };

            const updated = await apiClient.put(`/api/pos/orders/${this._order.orderId}`, payload);
            storageManager.clearPosDraft(this._order.orderId);
            this.loadOrder(updated);
            this._els.onOrderMutated(updated, 'updated');
            this._els.onToast(`Đã lưu thay đổi cho đơn #${updated.soThuTu}`, 'success');
        } catch (err) {
            if (err.type !== 'CONFLICT' && err.type !== 'AUTH_ERROR') {
                this._els.onToast(err.message || 'Không thể lưu thay đổi.', 'error');
            }
        } finally {
            btn.disabled = false;
        }
    }

    async _handleConfirm(btn) {
        if (!this._order) return;
        btn.disabled = true;

        try {
            if (this._isDirty) {
                await this._handleSaveEdit(btn);
            }

            const confirmed = await apiClient.post(
                `/api/pos/orders/${this._order.orderId}/confirm`,
                { rowVersion: this._order.rowVersion }
            );
            storageManager.clearPosDraft(this._order.orderId);
            this.loadOrder(confirmed);
            this._els.onOrderMutated(confirmed, 'confirmed');
            this._els.onToast(`Đã xác nhận đơn #${confirmed.soThuTu}`, 'success');
        } catch (err) {
            if (err.type !== 'CONFLICT' && err.type !== 'AUTH_ERROR') {
                this._els.onToast(err.message || 'Không thể xác nhận đơn.', 'error');
            }
        } finally {
            btn.disabled = false;
        }
    }

    _bindCancelDialog() {
        this._els.cancelCloseBtn.addEventListener('click', () => this._els.cancelDialog.close());
        this._els.confirmCancelBtn.addEventListener('click', async () => {
            if (!this._order) return;
            const reason = this._els.cancelReasonInput.value.trim();
            if (!reason) {
                this._els.onToast('Vui lòng nhập lý do hủy đơn.', 'error');
                return;
            }

            this._els.confirmCancelBtn.disabled = true;
            try {
                const canceled = await apiClient.post(
                    `/api/pos/orders/${this._order.orderId}/cancel`,
                    { reason, rowVersion: this._order.rowVersion }
                );
                storageManager.clearPosDraft(this._order.orderId);
                this._els.cancelDialog.close();
                this.loadOrder(canceled);
                this._els.onOrderMutated(canceled, 'canceled');
                this._els.onToast(`Đã hủy đơn #${canceled.soThuTu}`, 'success');
            } catch (err) {
                if (err.type !== 'CONFLICT' && err.type !== 'AUTH_ERROR') {
                    this._els.onToast(err.message || 'Không thể hủy đơn.', 'error');
                }
            } finally {
                this._els.confirmCancelBtn.disabled = false;
            }
        });
    }
}
