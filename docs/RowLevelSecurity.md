# Optional SQL Server Row-Level Security (RLS)

## Status in this repo

RLS scripts under [`sql/RowLevelSecurity/`](../sql/RowLevelSecurity/) are **optional defense in depth**. The primary API demo runs without enabling RLS.

## What RLS adds

- Filter predicates hide rows that fail the predicate on `SELECT`.
- Block predicates can reject unauthorized `INSERT`/`UPDATE`/`DELETE`.
- Tenant key is commonly taken from `SESSION_CONTEXT`.

## Trust and pooling

- `SESSION_CONTEXT` is only as trustworthy as **who can set it** and whether the app sets it correctly for every connection use.
- With connection pooling, context can linger. Set (and prefer read-only) session tenant state at the start of each unit of work; clear/reset when returning connections if required by your design.
- Use least-privilege database principals so app users cannot freely call `sp_set_session_context` for arbitrary tenants.

## Limitations

RLS does not replace application authorization, membership validation, or secure write DTOs. Misconfigured predicates, elevated DB roles, and admin connections can still bypass it.

## Official docs

- [SQL Server Row-Level Security](https://learn.microsoft.com/en-us/sql/relational-databases/security/row-level-security)
