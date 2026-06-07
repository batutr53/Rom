# Macro license system

This repository now contains a .NET 8 licensing stack:

- `MacroLicense.Api`: ASP.NET Core API with Identity/JWT, rate limiting, security middleware, license endpoints, and admin endpoints.
- `MacroLicense.Infrastructure`: EF Core PostgreSQL/SQL Server persistence, Identity, HMAC hashing, ECDSA verification, Redis nonce store, and migration files.
- `MacroLicense.Application`: service contracts, validation, result types, and security abstractions.
- `MacroLicense.Domain`: license, device, trial, session, key, challenge, and audit entities.
- `MacroLicense.Contracts`: DTOs and shared API enums consumed by desktop clients.
- `MacroApp.Licensing.Client`: Windows client library with DPAPI session storage, device fingerprinting, ECDSA device key pair, API client, workflow service, heartbeat, and license gate.
- `MacroApp.Desktop`: integration examples for macro worker cancellation and feature-level gate checks.

Required production secrets:

```powershell
$env:MACRO_LICENSE_PEPPER = "<high entropy server pepper>"
$env:MACRO_LICENSE_JWT_SIGNING_KEY = "<at least 32 chars>"
$env:MACRO_LICENSE_SESSION_SIGNING_KEY = @"
-----BEGIN EC PRIVATE KEY-----
...
-----END EC PRIVATE KEY-----
"@
```

Database and Redis:

```powershell
docker compose up -d
dotnet ef database update --project src/MacroLicense.Infrastructure/MacroLicense.Infrastructure.csproj --startup-project src/MacroLicense.Api/MacroLicense.Api.csproj --context AppDbContext
```

The server never stores plaintext paid keys. Plaintext keys are returned only once from `POST /api/admin/license-keys/generate`.
