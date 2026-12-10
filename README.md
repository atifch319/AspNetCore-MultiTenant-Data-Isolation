# Start Here — Understand the Security Problem in 2 Minutes

**Authentication is not tenant isolation.** Two fictional companies — **Northwind Demo** (Tenant A) and **Contoso Demo** (Tenant B) — share one ASP.NET Core API and one SQL Server database. If your code checks only “is this JWT valid?” Tenant A can read Tenant B’s orders (including a colliding `ORD-1001`).

| Jump to | Link |
|---------|------|
| QuickStart (BEFORE → AFTER) | [examples/QuickStart/README.md](examples/QuickStart/README.md) |
| BEFORE vulnerable list | [examples/QuickStart/Before/VulnerableListOrders.cs](examples/QuickStart/Before/VulnerableListOrders.cs) |
| AFTER secure list | [examples/QuickStart/After/SecureListOrders.cs](examples/QuickStart/After/SecureListOrders.cs) |
| Secure create | [examples/QuickStart/After/SecureCreateOrder.cs](examples/QuickStart/After/SecureCreateOrder.cs) |
| Secure update | [examples/QuickStart/After/SecureUpdateOrder.cs](examples/QuickStart/After/SecureUpdateOrder.cs) |
| Cross-tenant security test | [tests/MultiTenant.SecurityTests/CrossTenantReadSecurityTests.cs](tests/MultiTenant.SecurityTests/CrossTenantReadSecurityTests.cs) |
| Architecture | [docs/MultiTenantArchitecture.md](docs/MultiTenantArchitecture.md) |
| Security problem | [docs/SecurityProblem.md](docs/SecurityProblem.md) |

```mermaid
flowchart LR
  A[Tenant A User] --> B[Authenticated API]
  B --> C[Unrestricted Data Access]
  C --> D[(Shared Database)]
  D --> E[Tenant A + Tenant B records]
  E --> F[Outcome: tenant isolation missing]
```

```mermaid
flowchart LR
  A[Tenant A User] --> B[Authentication]
  B --> C[Tenant Membership Validation]
  C --> D[Tenant-Aware Authorization]
  D --> E[EF Core Tenant Restrictions]
  E --> F[(Shared Database)]
  F --> G[Authorized Tenant A Records]
  H[Tenant B Records] -.->|inaccessible to Tenant A| G
```

---

## Project overview

Runnable GitHub-ready demo on **.NET 11 / C# 15 / EF Core 11 / SQL Server** showing:

1. **BEFORE** — authenticated but tenant-unscoped endpoints (dev-only, opt-in)
2. **AFTER** — trusted tenant resolution, membership validation, global query filters, secure CRUD, composite FKs, policies, optional RLS scripts

**Principle:** Authentication answers “Who are you?” Tenant authorization answers “Which organization’s data may you access?” Every read, write, report, background job, and database path must preserve that boundary.

---

## Authentication vs tenant isolation

| Concern | Mechanism in this repo |
|---------|------------------------|
| Authentication | JWT Bearer (signature, issuer, audience, lifetime) |
| Tenant resolution | Header/claim = selection request only |
| Membership validation | DB check each request (`IsActive` tenant + membership) |
| Read isolation | EF global query filters + services |
| Write isolation | Server `TenantId`, ownership checks, interceptor |
| DB integrity | Composite FK `(TenantId, CustomerId)` |
| Admin access | Explicit `TenantAdministrator` / `PlatformAdministrator` policies |

---

## Comparison table

| Capability | BEFORE | AFTER |
|------------|--------|-------|
| Authentication | Yes | Yes |
| Tenant resolution | None / trusted client | Selection + server validation |
| Membership validation | No | Yes (fail closed) |
| Read isolation | No | Global filters + queries |
| Write isolation | No | DTO + ownership + interceptor |
| Global filters | Bypassed | Applied |
| Foreign-key integrity | Optional | Composite tenant FKs |
| Admin access | N/A | Explicit policies |
| Background jobs | Unscoped risk | Must set tenant context |
| Auditing | Minimal | Structured security logs |
| Database safeguards | None | Constraints + optional RLS |

---

## Trusted tenant resolution and revocation

See [docs/TenantResolution.md](docs/TenantResolution.md). A previously issued JWT does **not** prove current membership — each request re-validates against SQL Server.

---

## Global query filters and limitations

See [docs/GlobalQueryFilters.md](docs/GlobalQueryFilters.md). Filters are a default safeguard, not a complete boundary (`IgnoreQueryFilters`, `ExecuteUpdate`/`ExecuteDelete`, raw SQL, detached entities, jobs).

---

## Secure reads/writes and composite relationships

See [docs/SecureWriteOperations.md](docs/SecureWriteOperations.md). Cross-tenant get/update/delete → **404** (no existence leak). Unauthorized tenant selection → **403**.

---

## Authorization policies and optional RLS

- Policies: `TenantMember`, `TenantAdministrator`, `PlatformAdministrator`
- Optional RLS: [docs/RowLevelSecurity.md](docs/RowLevelSecurity.md) / [sql/RowLevelSecurity/](sql/RowLevelSecurity/)

---

## Local run

### Prerequisites

- .NET SDK **11.0.100** (`global.json`)
- SQL Server 2022+ **or** Docker
- Docker Desktop for Testcontainers / Compose

### Environment

Copy [.env.example](.env.example). Prefer user secrets / env vars for `Jwt__SigningKey`. The checked-in Development signing key is a **placeholder for local demo only**.

### Dotnet

```powershell
dotnet restore
dotnet build
dotnet run --project src/MultiTenant.Api
```

Health: `GET /health`

Dev token (Development only):

```powershell
curl -X POST http://localhost:5xxx/api/dev/token -H "Content-Type: application/json" -d "{\"userName\":\"TenantAUser\",\"tenantId\":\"11111111-1111-1111-1111-111111111111\"}"
```

Then call `/api/orders` with `Authorization: Bearer …` and `X-Tenant-Id: 11111111-1111-1111-1111-111111111111`.

Seeded users: `TenantAUser`, `TenantBUser`, `TenantAAdmin`, `MultiTenantUser`, `InactiveTenantUser`, `PlatformAdmin`.

### Docker Compose

```powershell
docker compose up --build
docker compose down
```

API: `http://localhost:8080` — SQL: `localhost,1433` (dev password in compose only).

### Local SQL Server without Docker

Create database `MultiTenantSecurityDemo`, set `ConnectionStrings__MultiTenantSecurityDemo`, run the API (`EnsureCreated` + seed on startup).

---

## Tests

```powershell
dotnet test tests/MultiTenant.UnitTests
dotnet test tests/MultiTenant.IntegrationTests   # requires Docker
dotnet test tests/MultiTenant.SecurityTests      # requires Docker
```

Unit tests may use EF InMemory for membership/DTO logic. Isolation proofs use **Testcontainers SQL Server**, not InMemory.

**Verified results:** see Final Report in the PR/session notes after `dotnet test` is executed in your environment. This README does not invent pass counts.

### Capturing SQL

Enable `Microsoft.EntityFrameworkCore.Database.Command` Information logging (Development). Do not invent SQL text. Index guidance: [sql/TenantIndexes/](sql/TenantIndexes/).

---

## Production tradeoffs

[docs/ProductionTradeoffs.md](docs/ProductionTradeoffs.md) — shared tables vs schemas vs database-per-tenant. Checklist: [docs/SecurityChecklist.md](docs/SecurityChecklist.md).

---

## Vulnerable demo safety

- Config: `VulnerableDemo:Enabled` (default **false**; Development appsettings may enable locally)
- Routes under `/api/vulnerable` only when enabled **and** not Production
- Startup **throws** if enabled in Production
- Fictional seed data only — never deploy publicly / never target real systems

---

## Official references

- [OWASP API Security](https://owasp.org/API-Security/)
- [OWASP API1:2023 BOLA](https://owasp.org/API-Security/editions/2023/en/0xa1-broken-object-level-authorization/)
- [OWASP Authorization Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authorization_Cheat_Sheet.html)
- [EF Core Global Query Filters](https://learn.microsoft.com/en-us/ef/core/querying/filters)
- [EF Core Multi-Tenancy](https://learn.microsoft.com/en-us/ef/core/miscellaneous/multitenancy)
- [ASP.NET Core Resource-Based Authorization](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resourcebased)
- [SQL Server Row-Level Security](https://learn.microsoft.com/en-us/sql/relational-databases/security/row-level-security)

---

## License

MIT — see [LICENSE](LICENSE).
