# 02 — IDOR: order items enumerable by sequential ID

## Summary

The order-confirmation page loads line items through the CMS collection
endpoint with **no authentication at all**, and orders use sequential integer
IDs. Every order — and with it the customer's name and phone number — can be
enumerated by walking a counter.

## Vulnerable code

`frontend/src/pages/OrderConfirm.tsx`:

```ts
fetch(`/api/entities/collection/order/${orderId}/items?offset=0&limit=100&sort[id]=-1`)
```

No session, no token, and `orderId` comes straight from the URL
(`/orderConfirm/41`, `/orderConfirm/42`, …).

## Exploit

```bash
for id in $(seq 1 200); do
  echo "== order $id"
  curl -s "http://localhost:8080/api/entities/collection/order/$id/items?offset=0&limit=100"
done
```

Each response lists the order's items; the parent order record carries the
customer's **name and phone number** submitted at checkout. No login ever
required.

## Impact

- Full order-history enumeration
- Bulk PII leak (names + phone numbers) — a regulatory problem in any real
  deployment
- Competitors learn your sales volume and bestsellers for free

## Fix — branch `fix/02-order-access-tokens`

Two changes working together:

1. **Unguessable order tokens**: `POST /api/orders` (see fix/01) issues a
   random 128-bit token per order; the confirmation URL becomes
   `/orderConfirm/42?t=9f3b…` instead of a bare sequential ID
2. **Server-side enforcement**: a middleware rejects collection-endpoint calls
   for orders unless a valid, order-bound token is presented — sequential-ID
   scans now return `401`

The sequential ID stays as an internal key; it just stops being the
*capability*.
