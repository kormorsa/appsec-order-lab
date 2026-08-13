# 03 — Default admin credentials, seeded and documented

## Summary

On first run the backend seeds two CMS accounts with a **hardcoded, publicly
visible password**:

- `sadmin@cms.com` / `Admin1!` (super admin)
- `admin@cms.com` / `Admin1!` (admin)

The original README even printed them for convenience.

## Vulnerable code

`backend/Program.cs`:

```csharp
await app.EnsureCmsUser("sadmin@cms.com", "Admin1!", [Roles.Sa]).Ok();
await app.EnsureCmsUser("admin@cms.com", "Admin1!", [Roles.Admin]).Ok();
```

## Exploit

Anyone who pulls this image and exposes it inherits the accounts. Credential
stuffing bots try exactly these pairs:

```bash
curl -X POST http://target/api/login \
  -H 'Content-Type: application/json' \
  -d '{"usernameOrEmail":"sadmin@cms.com","password":"Admin1!"}'
```

A valid session here means the full CMS admin surface: schemas, content,
users, uploaded files.

## Impact

- Complete CMS takeover (content, users, configuration)
- Pivot point into anything the CMS process can reach

## Fix — branch `fix/03-env-seeded-credentials`

- Seed credentials come from **environment variables / configuration**, never
  from source control:

  ```csharp
  var saPassword = builder.Configuration["SEED_SA_PASSWORD"]
      ?? throw new InvalidOperationException("SEED_SA_PASSWORD must be set on first run");
  ```

- The container refuses to boot with unset seed credentials — fail closed,
  not open
- README instructs generating a random password on first deploy; rotating it
  no longer requires a code change
