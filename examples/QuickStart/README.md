# QuickStart — Multi-Tenant Data Isolation

**Authentication answers “Who are you?” Tenant authorization answers “Which organization’s data may you access?”**

Two fictional companies share one API and one SQL Server database:

| Tenant | Name | Sample order |
|--------|------|--------------|
| A | Northwind Demo | `ORD-1001` ($125.50) |
| B | Contoso Demo | `ORD-1001` ($999.00) |

Overlapping order numbers are intentional. Identity of the caller is not enough — every query must enforce the tenant boundary.

---

## 1. The vulnerability (plain language)

If an endpoint requires a valid JWT but then queries `Orders` with **no tenant filter**, Tenant A can see Tenant B’s rows. Frontend hiding, “the user wouldn’t know the ID,” and “we’re authenticated” are not database security.

---

## 2. BEFORE (vulnerable)

```csharp
// IgnoreQueryFilters + no TenantId predicate = cross-tenant leak
var orders = await db.Orders
    .IgnoreQueryFilters()
    .AsNoTracking()
    .ToListAsync();
```

Full excerpt: [Before/VulnerableListOrders.cs](Before/VulnerableListOrders.cs)  
Implementation: [../../src/MultiTenant.Demo/VulnerableExamples/VulnerableOrderEndpoints.cs](../../src/MultiTenant.Demo/VulnerableExamples/VulnerableOrderEndpoints.cs)

Safety: opt-in (`VulnerableDemo:Enabled`), Development only, refuses Production startup, disabled by default in base config.

---

## 3. AFTER (secure)

```csharp
// 1) Authenticate JWT
// 2) Resolve requested tenant (header/claim is selection only)
// 3) Validate active membership in an active tenant
// 4) Set trusted ITenantContext
// 5) EF global filter: Orders.TenantId == CurrentTenantId
var orders = await db.Orders.AsNoTracking().ToListAsync();
```

Full excerpt: [After/SecureListOrders.cs](After/SecureListOrders.cs)  
Middleware: [../../src/MultiTenant.Api/Middleware/TenantContextMiddleware.cs](../../src/MultiTenant.Api/Middleware/TenantContextMiddleware.cs)  
Service: [../../src/MultiTenant.Infrastructure/Services/OrderService.cs](../../src/MultiTenant.Infrastructure/Services/OrderService.cs)  
DbContext filters: [../../src/MultiTenant.Infrastructure/Data/AppDbContext.cs](../../src/MultiTenant.Infrastructure/Data/AppDbContext.cs)

---

## 4. What changed and why

| BEFORE | AFTER |
|--------|--------|
| JWT only | JWT + membership validation |
| Unscoped query | Trusted tenant context + global query filter |
| Client could imply tenant via IDs | Server assigns `TenantId`; related rows validated |
| Update by primary key alone | Load in tenant scope; preserve `TenantId` |

Secure create: [After/SecureCreateOrder.cs](After/SecureCreateOrder.cs)  
Secure update: [After/SecureUpdateOrder.cs](After/SecureUpdateOrder.cs)

Membership revocation: a previously issued JWT does **not** prove current membership. Each request re-validates `TenantMemberships.IsActive` and `Tenants.IsActive`.

---

## 5. Security test proof

Tenant A cannot read Tenant B’s order:

[../../tests/MultiTenant.SecurityTests/CrossTenantReadSecurityTests.cs](../../tests/MultiTenant.SecurityTests/CrossTenantReadSecurityTests.cs)

---

## 6. Run / test commands

```powershell
# Prerequisites: .NET 11 SDK, Docker (for Testcontainers / compose)
dotnet restore
dotnet build
dotnet test tests/MultiTenant.UnitTests
dotnet test tests/MultiTenant.SecurityTests
dotnet test tests/MultiTenant.IntegrationTests

# Local API (SQL Server required — see root README)
dotnet run --project src/MultiTenant.Api
```

Docker Compose:

```powershell
docker compose up --build
```

---

## 7. Prerequisites and limitations

- .NET SDK **11.0.100** (see `global.json`)
- SQL Server 2022+ (Docker image or local instance)
- Docker required for Testcontainers integration/security tests
- QuickStart `.cs` files are **excerpts**, not a separate runnable project
- Optional RLS scripts under `sql/RowLevelSecurity/` are defense-in-depth and not required to run the API
- No fabricated SQL/perf numbers — enable EF command logging to capture real SQL

---

## 8. Main takeaway

> Authentication is not tenant isolation. Every data-access path must enforce the authorized tenant boundary.
