# 01 — Hardcoded guest credentials in the JS bundle

## Summary

The guest-checkout flow authenticates as a shared CMS account from the
**browser**. The credentials live in the frontend source, which means they
ship inside the minified JavaScript bundle to every visitor.

## Vulnerable code

`frontend/src/api.ts`:

```ts
export function loginAsGuest() {
    return request<unknown>('/api/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({ usernameOrEmail: '__guest_', password: 'guest1!' }),
    });
}
```

`frontend/src/pages/Cart.tsx` calls it before every order submission.

## Exploit

1. Open the site, open DevTools → Sources, and search the bundle for
   `guest1!` — or simply:

   ```bash
   curl -s http://localhost:8080/assets/index-*.js | grep -o "guest1!"
   ```

2. Use the credentials directly against the CMS login:

   ```bash
   curl -i -X POST http://localhost:8080/api/login \
     -H 'Content-Type: application/json' \
     -d '{"usernameOrEmail":"__guest_","password":"guest1!"}'
   ```

   The response sets a valid session cookie. From here, any write endpoint the
   guest role can reach (order insert, and whatever else the CMS exposes to it)
   is yours.

## Impact

- Unlimited order spam / write-API abuse
- The session can be used as a foothold to probe the CMS's authorization model
- Credential rotation is impossible without a redeploy (they're in the bundle)

## Fix — branch `fix/01-server-side-orders`

Move the trust boundary back to the server:

- The frontend posts the bare order to a new `POST /api/orders` endpoint — no
  login, no credentials in the bundle
- The backend validates input and performs the CMS insert using a
  **service account held in server-side configuration** (env vars), never
  shipped to the client

Bonus hardening shown in the branch: rate-limit the endpoint and reject
missing/blank fields with `400`.
