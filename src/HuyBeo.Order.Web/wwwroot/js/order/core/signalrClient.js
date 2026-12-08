/**
 * signalrClient.js — Kết nối SignalR tới /hubs/order với withAutomaticReconnect(),
 * tự động đăng ký lại nhóm (POS / Order) và gọi API đồng bộ bù khi kết nối lại (NFR-03, NFR-16).
 */

import { apiClient } from './apiClient.js';

const HUB_URL = '/hubs/order';
const RECONNECT_DELAYS_MS = [0, 1000, 2000, 5000, 10000];

export const ORDER_HUB_EVENTS = Object.freeze({
    NEW_ORDER: 'NewOrder',
    ORDER_UPDATED: 'OrderUpdated',
    ORDER_CONFIRMED: 'OrderConfirmed',
    ORDER_STATUS_UPDATED: 'OrderStatusUpdated'
});

export class OrderSignalRClient {
    /**
     * @param {{
     *   hubUrl?: string,
     *   onConnectionStateChange?: (state: 'connecting' | 'connected' | 'reconnecting' | 'disconnected', error?: Error) => void,
     *   onResync?: () => Promise<void>
     * }} [options]
     */
    constructor(options = {}) {
        if (typeof window.signalR === 'undefined') {
            throw new Error('Không tìm thấy thư viện SignalR. Hãy đảm bảo đã nhúng signalr.min.js.');
        }

        this._hubUrl = options.hubUrl || HUB_URL;
        this._onConnectionStateChange = options.onConnectionStateChange || null;
        this._onResync = options.onResync || null;

        /** @type {{ type: 'pos', branchId: number } | { type: 'order', orderId: number, qrToken: string } | null} */
        this._activeSubscription = null;

        this._connection = new window.signalR.HubConnectionBuilder()
            .withUrl(this._hubUrl)
            .withAutomaticReconnect(RECONNECT_DELAYS_MS)
            .configureLogging(window.signalR.LogLevel.Warning)
            .build();

        this._bindLifecycleEvents();
    }

    _bindLifecycleEvents() {
        this._connection.onreconnecting((err) => {
            this._notifyState('reconnecting', err);
        });

        this._connection.onreconnected(async () => {
            this._notifyState('connected');
            await this._rejoinActiveGroup();
            await this._resyncLatestState();
        });

        this._connection.onclose((err) => {
            this._notifyState('disconnected', err);
        });
    }

    _notifyState(state, error) {
        this._onConnectionStateChange?.(state, error);
    }

    async _rejoinActiveGroup() {
        if (!this._activeSubscription) return;

        if (this._activeSubscription.type === 'pos') {
            await this._connection.invoke('JoinPosGroup', this._activeSubscription.branchId);
        } else if (this._activeSubscription.type === 'order') {
            await this._connection.invoke(
                'JoinOrderGroup',
                this._activeSubscription.orderId,
                this._activeSubscription.qrToken
            );
        }
    }

    async _resyncLatestState() {
        // Nếu page có truyền callback onResync riêng (để cập nhật Store + DOM), ưu tiên gọi callback đó
        if (typeof this._onResync === 'function') {
            await this._onResync();
            return;
        }

        // Fallback mặc định: tự gọi REST API tải lại trạng thái mới nhất từ server
        if (!this._activeSubscription) return;

        if (this._activeSubscription.type === 'pos') {
            const orders = await apiClient.get('/api/pos/orders');
            this._emitLocalResync('pos', orders);
        } else if (this._activeSubscription.type === 'order') {
            const { orderId, qrToken } = this._activeSubscription;
            const order = await apiClient.get(`/api/orders/${orderId}/tracking`, { qrToken });
            this._emitLocalResync('order', order);
        }
    }

    _emitLocalResync(scope, data) {
        window.dispatchEvent(new CustomEvent('hb:signalr-resync', { detail: { scope, data } }));
    }

    /**
     * Khởi động kết nối WebSocket tới /hubs/order.
     */
    async start() {
        if (this._connection.state === window.signalR.HubConnectionState.Connected) {
            return;
        }

        this._notifyState('connecting');
        await this._connection.start();
        this._notifyState('connected');
    }

    /**
     * Ngắt kết nối chủ động.
     */
    async stop() {
        this._activeSubscription = null;
        if (this._connection.state !== window.signalR.HubConnectionState.Disconnected) {
            await this._connection.stop();
        }
    }

    /**
     * Thu ngân đăng ký nhóm POS_{branchId} (SUC-02).
     * @param {number} branchId
     */
    async joinPosGroup(branchId) {
        this._activeSubscription = { type: 'pos', branchId };
        await this._connection.invoke('JoinPosGroup', branchId);
    }

    /**
     * Khách hàng đăng ký nhóm theo dõi đúng đơn Order_{orderId} (SUC-01).
     * @param {number} orderId
     * @param {string} qrToken
     */
    async joinOrderGroup(orderId, qrToken) {
        this._activeSubscription = { type: 'order', orderId, qrToken };
        await this._connection.invoke('JoinOrderGroup', orderId, qrToken);
    }

    /**
     * Lắng nghe sự kiện từ OrderHub.
     * @param {string} eventName
     * @param {(...args: any[]) => void} handler
     */
    on(eventName, handler) {
        this._connection.on(eventName, handler);
        return () => this._connection.off(eventName, handler);
    }

    onNewOrder(handler) {
        return this.on(ORDER_HUB_EVENTS.NEW_ORDER, handler);
    }

    onOrderUpdated(handler) {
        return this.on(ORDER_HUB_EVENTS.ORDER_UPDATED, handler);
    }

    onOrderConfirmed(handler) {
        return this.on(ORDER_HUB_EVENTS.ORDER_CONFIRMED, handler);
    }

    onOrderStatusUpdated(handler) {
        return this.on(ORDER_HUB_EVENTS.ORDER_STATUS_UPDATED, handler);
    }
}

export function createOrderSignalRClient(options) {
    return new OrderSignalRClient(options);
}
