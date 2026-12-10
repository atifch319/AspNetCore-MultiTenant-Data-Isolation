# Multi-Tenant Architecture

## Solution layout

```
src/
  MultiTenant.Api/             Endpoints, middleware, JWT, policies
  MultiTenant.Domain/          Entities, enums, tenancy interfaces
  MultiTenant.Application/     DTOs, services contracts, tenant context
  MultiTenant.Infrastructure/  EF Core, validators, interceptors, seed
  MultiTenant.Demo/            Opt-in vulnerable BEFORE endpoints
tests/
  MultiTenant.UnitTests/
  MultiTenant.IntegrationTests/   SQL Server via Testcontainers
  MultiTenant.SecurityTests/
examples/QuickStart/           BEFORE/AFTER excerpts for GitHub visitors
```

## Runtime flow (secure)

```
Client → JWT auth → TenantResolver (selection)
      → MembershipValidator (DB)
      → ITenantContext.Set
      → Authorization policies
      → Services + EF filters + interceptor
      → SQL Server (composite FKs / indexes)
```

## Authorization policies

| Policy | Meaning |
|--------|---------|
| `TenantMember` | Trusted tenant context established |
| `TenantAdministrator` | Member with `TenantRole.Administrator` (tenant-scoped only) |
| `PlatformAdministrator` | Explicit privileged flag — audited, no silent bypass |

## Data model highlights

- Non-nullable `TenantId` on `Customer` and `Order`
- Unique `(TenantId, OrderNumber)` — same order number allowed across tenants
- Composite FK from `Order (TenantId, CustomerId)` to `Customer (TenantId, Id)`
