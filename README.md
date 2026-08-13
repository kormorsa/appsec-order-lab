# 🥗🔓 appsec-order-lab

A **deliberately vulnerable** food-ordering web app — [FreshBite](https://github.com/kormorsa/quickmeal-stack)
with the safeties off. Every vulnerability below is real, reachable, and ships
with an exploitation guide and a fix branch.

> ⚠️ **INTENTIONALLY VULNERABLE — for local security practice only. Never deploy this publicly.**

## 🎯 The lab

| # | Vulnerability | Where | Impact | Fix branch |
| - | ------------- | ----- | ------ | ---------- |
| 01 | Hardcoded guest credentials in the JS bundle | `frontend/src/api.ts` | Anyone can authenticate as the shared guest account and abuse write APIs | [`fix/01-server-side-orders`](../../tree/fix/01-server-side-orders) |
| 02 | IDOR — order items enumerable by sequential ID | `GET /api/entities/collection/order/{id}/items` | Full order history + customer name/phone harvesting | [`fix/02-order-access-tokens`](../../tree/fix/02-order-access-tokens) |
| 03 | Default admin credentials seeded & documented | `backend/Program.cs` | Full CMS takeover on any default deployment | [`fix/03-env-seeded-credentials`](../../tree/fix/03-env-seeded-credentials) |

Each vulnerability has a dedicated page in [`docs/vulns/`](docs/vulns) with the
vulnerable code, step-by-step exploitation, impact analysis and the fix
rationale.

## 🚀 Run it (local only)

```bash
docker build -t appsec-order-lab .
docker run --rm -p 8080:8080 appsec-order-lab
# storefront → http://localhost:8080
```

## 🔬 Workflow

1. **Exploit** — follow the guide in `docs/vulns/0X-*.md` against your local instance
2. **Verify** — confirm the impact with your own eyes (cookies, other users' orders, admin panel)
3. **Fix** — check out the matching `fix/*` branch, read the diff, re-try the exploit and watch it fail

## 🧱 Stack

React 19 + TypeScript + Vite storefront · ASP.NET Core 9 + FormCMS headless CMS · SQLite · Docker.

Born from a self-audit writeup:
*[I pentested my own food-ordering app](http://43.165.178.138/post/freshbite-security-review)*.
