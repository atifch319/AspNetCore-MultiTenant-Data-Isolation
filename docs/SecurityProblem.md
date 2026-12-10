# Security Problem — Authentication Is Not Tenant Isolation

## The scenario

Northwind Demo (Tenant A) and Contoso Demo (Tenant B) share:

- One ASP.NET Core API
- One SQL Server database (`MultiTenantSecurityDemo`)
- Shared `Customers` and `Orders` tables with a `TenantId` column

Both tenants legitimately have order number `ORD-1001`. That overlap makes bugs obvious: if Tenant A sees Contoso’s $999 order, isolation failed.

## Why authentication is insufficient

| Control | What it answers | What it does **not** answer |
|---------|-----------------|-----------------------------|
| JWT authentication | Who is the caller? | Which tenant’s rows may they read/write? |
| Frontend route guards | What UI is shown? | What the API/database returns |
| “Hide the ID” | Obscurity | Authorization |

OWASP API1:2023 (BOLA) covers broken object-level authorization — looking up `/orders/{id}` with only “is authenticated” is a classic failure mode in multi-tenant APIs.

## BEFORE failure mode

Authenticated list/get/update paths that:

1. Call `IgnoreQueryFilters()`, or
2. Never add `WHERE TenantId = @trustedTenantId`, or
3. Update by primary key without ownership checks

…expose or mutate peer-tenant data.

## AFTER requirements

1. Validate JWT (signature, issuer, audience, lifetime)
2. Identify the user from validated claims
3. Treat header/query/body tenant IDs as **selection requests only**
4. Verify tenant active + membership active (DB check each request)
5. Establish trusted request-scoped `ITenantContext`
6. Enforce tenant scope on reads, writes, reports, bulk ops, and jobs

## References

- [OWASP API Security](https://owasp.org/API-Security/)
- [OWASP API1:2023 BOLA](https://owasp.org/API-Security/editions/2023/en/0xa1-broken-object-level-authorization/)
- [OWASP Authorization Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authorization_Cheat_Sheet.html)
