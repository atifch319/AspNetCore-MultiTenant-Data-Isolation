# EF Core Global Query Filters

## How this project applies filters

`AppDbContext` defines:

```csharp
modelBuilder.Entity<Customer>().HasQueryFilter(c => HasTrustedTenant && c.TenantId == CurrentTenantId);
modelBuilder.Entity<Order>().HasQueryFilter(o => HasTrustedTenant && o.TenantId == CurrentTenantId);
```

`CurrentTenantId` and `HasTrustedTenant` are **instance properties** reading `ITenantContext`. EF Core parameterizes them per context instance instead of baking the first tenant id into a cached model constant.

## DbContext lifetime

- Primary registration is **scoped** (not pooled).
- Pooling without resetting tenant state each lease can cause **cross-tenant exposure** when a context previously used for Tenant A is reused for Tenant B with stale filter state.

## Filters are a safeguard, not a complete boundary

| Path | Filter behavior / risk |
|------|-------------------------|
| Normal LINQ queries | Filters apply |
| `IgnoreQueryFilters()` | Bypasses — use only with explicit privileged authorization |
| Composable `FromSql` on entity sets | Filters typically still compose (verify in your EF version) |
| Direct `Database.ExecuteSql*` | No entity filters |
| `ExecuteUpdate` / `ExecuteDelete` | Do **not** assume filters; add explicit `TenantId` predicates |
| Attach / disconnected update | May overwrite ownership if you trust client entities |
| Background jobs | Must set an explicit intended tenant context |
| Admin / platform tools | Need separate privileged policies and auditing |

## Named filters

EF Core continues to evolve filter APIs. This demo uses classic `HasQueryFilter`. If your EF version adds named filters, treat enabling/disabling them as a privileged operation with the same scrutiny as `IgnoreQueryFilters()`.

## Official docs

- [Global query filters](https://learn.microsoft.com/en-us/ef/core/querying/filters)
- [EF Core multi-tenancy](https://learn.microsoft.com/en-us/ef/core/miscellaneous/multitenancy)
