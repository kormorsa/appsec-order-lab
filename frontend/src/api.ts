import type { OrderItem, Product } from './types';

/** Thin fetch wrapper: relative URLs only — Vite proxies /api and /files in dev,
 *  and the backend serves everything same-origin in production. */
async function request<T>(input: string, init?: RequestInit): Promise<T> {
    const res = await fetch(input, init);
    if (!res.ok) {
        throw new Error(`Request failed: ${res.status} ${res.statusText}`);
    }
    return res.json() as Promise<T>;
}

export const getProducts = () => request<Product[]>('/api/queries/products');

/** The CMS exposes products as a list query; pick the one we need client-side. */
export const getProductById = async (id: number): Promise<Product | null> =>
    (await getProducts()).find(p => p.id === id) ?? null;

export interface NewOrderItem {
    product: { id: number };
    count: number;
}

/**
 * fix/02 — order creation returns an unguessable per-order access token.
 * The sequential id alone no longer authorizes anything.
 */
export function createOrder(name: string, phone: string, items: NewOrderItem[]) {
    return request<{ id: number; token: string }>('/api/orders', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ name, phone, items }),
    });
}

/** fix/02 — order items are only readable with the order's access token. */
export async function getOrderItems(orderId: string, token: string): Promise<OrderItem[]> {
    const data = await request<{ items: OrderItem[] }>(
        `/api/entities/collection/order/${orderId}/items?offset=0&limit=100&sort[id]=-1&t=${encodeURIComponent(token)}`
    );
    return data.items;
}

/** "180" / "360.00" -> "NT$ 180" / "NT$ 360"; keeps decimals only when real. */
export const formatPrice = (price: string | number): string => {
    const n = typeof price === 'number' ? price : Number(price);
    return Number.isFinite(n) && Number.isInteger(n) ? `NT$ ${n}` : `NT$ ${price}`;
};
