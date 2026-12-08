/**
 * orderEditor.js — Component cột phải của POS (SUC-02):
 * Hiển thị chi tiết đơn, cho phép thu ngân sửa món/số lượng/ghi chú (lưu nháp localStorage),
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

export class OrderEditor {
    /**
     * @param {{
     *   container: HTMLElement,
     *   titleEl: HTMLElement,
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
        this._els.statusTagEl.hidden = true;

        const empty = document.createElement('div');
        empty.className = 'hb-detail-empty';
        empty.textContent = 'Chọn một đơn hàng ở cột bên trái để xem chi tiết, chỉnh sửa hoặc xác nhận.';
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

    render() {
        if (!this._order || !this._draftState) {
            this.clear();
            return;
        }

        const order = this._order;
        const canEdit = order.trangThaiDon === 0;

        this._els.titleEl.textContent = `Đơn #${order.soThuTu} (Mã #${order.orderId})`;
        this._els.statusTagEl.textContent = STATUS_LABELS[order.trangThaiDon] || 'Không xác định';
        this._els.statusTagEl.className = `hb-status-tag hb-status-${order.trangThaiDon}`;
        this._els.statusTagEl.hidden = false;

        const body = document.createElement('div');
        body.className = 'hb-detail-body';

        // Meta row: Loại đơn & Thời gian
        const metaRow = document.createElement('div');
        metaRow.style.display = 'flex';
        metaRow.style.justifyContent = 'space-between';
        metaRow.style.alignItems = 'center';
        metaRow.style.gap = '12px';

        const diningSelect = document.createElement('select');
        diningSelect.className = 'hb-input';
        diningSelect.style.width = '180px';
        diningSelect.disabled = !canEdit;
        diningSelect.setAttribute('aria-label', 'Hình thức dùng bữa');

        const opt1 = new Option('Tại chỗ (Dine-in)', '1', false, this._draftState.loaiDon === 1);
        const opt2 = new Option('Mang về (Take-away)', '2', false, this._draftState.loaiDon === 2);
        diningSelect.append(opt1, opt2);
        diningSelect.addEventListener('change', (e) => {
            this._draftState.loaiDon = Number(e.target.value);
            this._persistDraft();
        });

        const timeLabel = document.createElement('span');
        timeLabel.style.fontSize = '0.875rem';
        timeLabel.style.color = 'var(--color-muted)';
        timeLabel.textContent = `Tạo lúc: ${new Date(order.thoiGianTao).toLocaleTimeString('vi-VN')}`;

        metaRow.append(diningSelect, timeLabel);
        body.appendChild(metaRow);

        // Danh sách món
        const itemsBox = document.createElement('div');
        itemsBox.className = 'hb-detail-items';

        this._draftState.items.forEach((item, idx) => {
            const row = document.createElement('div');
            row.className = 'hb-detail-item-row';

            const info = document.createElement('div');
            const name = document.createElement('strong');
            name.textContent = item.tenMon;
            info.appendChild(name);

            if (canEdit) {
                const noteInput = document.createElement('input');
                noteInput.type = 'text';
                noteInput.className = 'hb-input';
                noteInput.style.marginTop = '6px';
                noteInput.style.minHeight = '34px';
                noteInput.maxLength = 300;
                noteInput.placeholder = 'Ghi chú món...';
                noteInput.value = item.ghiChuMon || '';
                noteInput.addEventListener('input', (e) => {
                    this._draftState.items[idx].ghiChuMon = e.target.value;
                    this._persistDraft();
                });
                info.appendChild(noteInput);
            } else if (item.ghiChuMon) {
                const note = document.createElement('div');
                note.style.fontSize = '0.8125rem';
                note.style.color = 'var(--color-muted)';
                note.textContent = `Ghi chú: ${item.ghiChuMon}`;
                info.appendChild(note);
            }

            const qtyBox = document.createElement('div');
            qtyBox.className = 'hb-qty-controls';

            if (canEdit) {
                const decBtn = document.createElement('button');
                decBtn.type = 'button';
                decBtn.className = 'hb-btn hb-btn-sm';
                decBtn.textContent = '−';
                decBtn.addEventListener('click', () => this._changeItemQty(idx, -1));

                const qtySpan = document.createElement('strong');
                qtySpan.style.minWidth = '24px';
                qtySpan.style.textAlign = 'center';
                qtySpan.textContent = String(item.soLuong);

                const incBtn = document.createElement('button');
                incBtn.type = 'button';
                incBtn.className = 'hb-btn hb-btn-sm';
                incBtn.textContent = '+';
                incBtn.addEventListener('click', () => this._changeItemQty(idx, 1));

                qtyBox.append(decBtn, qtySpan, incBtn);
            } else {
                const qtyText = document.createElement('strong');
                qtyText.textContent = `x${item.soLuong}`;
                qtyBox.appendChild(qtyText);
            }

            const subtotal = document.createElement('strong');
            subtotal.textContent = formatVnd(item.donGiaTaiThoiDiem * item.soLuong);

            row.append(info, qtyBox, subtotal);
            itemsBox.appendChild(row);
        });

        body.appendChild(itemsBox);

        // Thanh thêm món mới (khi đang ở trạng thái Chờ xác nhận)
        if (canEdit && this._menuItems.length > 0) {
            const addBar = document.createElement('div');
            addBar.className = 'hb-add-dish-bar';

            const select = document.createElement('select');
            select.className = 'hb-input';
            select.setAttribute('aria-label', 'Chọn món thêm vào đơn');
            for (const m of this._menuItems) {
                select.appendChild(new Option(`${m.tenMon} (${formatVnd(m.donGia)})`, String(m.monAnId)));
            }

            const addBtn = document.createElement('button');
            addBtn.type = 'button';
            addBtn.className = 'hb-btn';
            addBtn.style.whiteSpace = 'nowrap';
            addBtn.textContent = '+ Thêm món';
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

        // Ghi chú chung
        const noteWrap = document.createElement('div');
        const noteLabel = document.createElement('label');
        noteLabel.style.display = 'block';
        noteLabel.style.fontWeight = '600';
        noteLabel.style.marginBottom = '4px';
        noteLabel.textContent = 'Ghi chú chung của đơn';

        const noteInput = document.createElement('input');
        noteInput.type = 'text';
        noteInput.className = 'hb-input';
        noteInput.maxLength = 500;
        noteInput.disabled = !canEdit;
        noteInput.value = this._draftState.ghiChuChung;
        noteInput.addEventListener('input', (e) => {
            this._draftState.ghiChuChung = e.target.value;
            this._persistDraft();
        });

        noteWrap.append(noteLabel, noteInput);
        body.appendChild(noteWrap);

        // Footer tổng tiền & nút thao tác
        const footer = document.createElement('div');
        footer.className = 'hb-detail-actions';

        const totalEl = document.createElement('div');
        const totalLabel = document.createElement('span');
        totalLabel.textContent = 'Tổng tạm tính: ';
        const totalVal = document.createElement('strong');
        totalVal.style.fontSize = '1.125rem';
        totalVal.style.color = 'var(--color-primary)';
        totalVal.textContent = formatVnd(this._computeTotal());
        totalEl.append(totalLabel, totalVal);

        const actions = document.createElement('div');
        actions.className = 'hb-detail-action-group';

        if (canEdit) {
            const saveBtn = document.createElement('button');
            saveBtn.type = 'button';
            saveBtn.className = 'hb-btn hb-btn-primary';
            saveBtn.textContent = 'Lưu thay đổi';
            saveBtn.addEventListener('click', () => this._handleSaveEdit(saveBtn));

            const confirmBtn = document.createElement('button');
            confirmBtn.type = 'button';
            confirmBtn.className = 'hb-btn hb-btn-success';
            confirmBtn.textContent = 'Xác nhận đơn';
            confirmBtn.addEventListener('click', () => this._handleConfirm(confirmBtn));

            const cancelBtn = document.createElement('button');
            cancelBtn.type = 'button';
            cancelBtn.className = 'hb-btn hb-btn-danger';
            cancelBtn.textContent = 'Hủy đơn';
            cancelBtn.addEventListener('click', () => {
                this._els.cancelReasonInput.value = '';
                this._els.cancelDialog.showModal();
            });

            actions.append(saveBtn, confirmBtn, cancelBtn);
        }

        footer.append(totalEl, actions);

        this._els.container.className = '';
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
            // Nếu thu ngân có chỉnh sửa chưa lưu, tự lưu trước khi xác nhận để tránh mất dữ liệu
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
