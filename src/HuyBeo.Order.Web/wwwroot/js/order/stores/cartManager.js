/**
 * cartManager.js — State Management cho giỏ hàng khách hàng (SUC-01),
 * tự động đồng bộ 100% xuống localStorage theo MaToken qua storageManager (NFR-02).
 */

import { storageManager } from '../core/storageManager.js';

export class CartManager {
    constructor() {
        this._maToken = null;
        this._state = {
            loaiDon: 1,
            ghiChuChung: '',
            items: []
        };
        /** @type {Set<(state: object) => void>} */
        this._listeners = new Set();
    }

    /**
     * Khởi tạo giỏ hàng từ localStorage theo MaToken hiện tại.
     * @param {string} maToken
     */
    init(maToken) {
        this._maToken = maToken;
        const saved = storageManager.getCart(maToken);
        this._state = {
            loaiDon: saved.loaiDon,
            ghiChuChung: saved.ghiChuChung,
            items: saved.items
        };
        this._notify();
    }

    getState() {
        return this._state;
    }

    subscribe(listener) {
        this._listeners.add(listener);
        listener(this._state);
        return () => this._listeners.delete(listener);
    }

    /**
     * Thêm món vào giỏ (gộp nếu cùng monAnId và cùng ghiChuMon).
     */
    addItem(menuItem, soLuong = 1, ghiChuMon = '') {
        if (!menuItem || !menuItem.conHang || soLuong <= 0) return;

        const normalizedNote = (ghiChuMon || '').trim();
        const existingIndex = this._state.items.findIndex(
            (i) => i.monAnId === menuItem.monAnId && (i.ghiChuMon || '') === normalizedNote
        );

        let nextItems;
        if (existingIndex >= 0) {
            const current = this._state.items[existingIndex];
            nextItems = this._state.items.with(existingIndex, {
                ...current,
                soLuong: Math.min(100, current.soLuong + soLuong)
            });
        } else {
            nextItems = [
                ...this._state.items,
                {
                    monAnId: menuItem.monAnId,
                    tenMon: menuItem.tenMon,
                    donGia: menuItem.donGia,
                    soLuong: Math.min(100, soLuong),
                    ghiChuMon: normalizedNote
                }
            ];
        }

        this._updateState({ items: nextItems });
    }

    /**
     * Tăng/giảm số lượng món tại vị trí index; xóa nếu <= 0.
     */
    updateItemQuantity(index, delta) {
        const item = this._state.items[index];
        if (!item) return;

        const nextQty = item.soLuong + delta;
        const nextItems = nextQty <= 0
            ? this._state.items.toSpliced(index, 1)
            : this._state.items.with(index, { ...item, soLuong: Math.min(100, nextQty) });

        this._updateState({ items: nextItems });
    }

    setLoaiDon(loaiDon) {
        this._updateState({ loaiDon: Number(loaiDon) === 2 ? 2 : 1 });
    }

    setGhiChuChung(ghiChuChung) {
        this._updateState({ ghiChuChung: (ghiChuChung || '').slice(0, 500) });
    }

    clear() {
        this._state = { loaiDon: 1, ghiChuChung: '', items: [] };
        if (this._maToken) {
            storageManager.clearCart(this._maToken);
        }
        this._notify();
    }

    getTotalCount() {
        return this._state.items.reduce((sum, item) => sum + item.soLuong, 0);
    }

    getTotalAmount() {
        return this._state.items.reduce((sum, item) => sum + item.donGia * item.soLuong, 0);
    }

    /**
     * Tạo payload khớp CreateOrderDto của Backend (POST /api/orders).
     */
    toCreateOrderPayload() {
        return {
            loaiDon: this._state.loaiDon,
            ghiChuChung: this._state.ghiChuChung.trim() || null,
            items: this._state.items.map((item) => ({
                monAnId: item.monAnId,
                soLuong: item.soLuong,
                ghiChuMon: item.ghiChuMon || null
            }))
        };
    }

    _updateState(patch) {
        this._state = { ...this._state, ...patch };
        if (this._maToken) {
            storageManager.saveCart(this._maToken, this._state);
        }
        this._notify();
    }

    _notify() {
        for (const listener of this._listeners) {
            listener(this._state);
        }
    }
}

export const cartManager = new CartManager();
