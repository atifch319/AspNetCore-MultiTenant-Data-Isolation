# Production Tradeoffs — Isolation Architectures

No single model is universally correct.

| Dimension | A. Shared DB, shared tables | B. Shared DB, separate schemas | C. Database per tenant |
|-----------|----------------------------|--------------------------------|-------------------------|
| Isolation | App + filters + constraints (+ optional RLS) | Stronger schema separation | Strongest DB boundary |
| Complexity | Lowest ops complexity | Medium (schema provisioning) | Highest (fleet of DBs) |
| Infra cost | Lowest | Low–medium | Highest |
| Scalability | Noisy-neighbor risk on hot tenants | Better isolation of objects | Scale tenants independently |
| Backup/restore | Hard to restore one tenant | Still shared instance | Natural per-tenant restore |
| Migrations | One schema to migrate | Many schemas | Many databases |
| Regulatory | May be insufficient for some regimes | Better evidence of separation | Often preferred for strict isolation |
| Reporting | Easy cross-tenant (dangerous if mishandled) | Harder cross-tenant | Hardest cross-tenant |
| DR | Shared blast radius | Shared instance | Per-tenant recovery options |

## Shared tables (this demo)

Pros: simple, cheap, one migration pipeline.  
Cons: every code path must enforce `TenantId`; one bug can leak data; large tenants can dominate indexes (noisy neighbor).

## Database-per-tenant does not eliminate every risk

Connection-string mixups, incorrect tenant routing, shared caches, shared blob storage, and admin tooling can still cross boundaries. Isolation must be designed end-to-end.
