# Trusted Tenant Resolution

## Abstractions responsibilities

| Abstraction | Responsibility |
|-------------|----------------|
| `ITenantResolver` | Read authenticated user + requested tenant selection |
| `ITenantMembershipValidator` | Confirm active membership in an active tenant (DB) |
| `ITenantContext` | Hold trusted tenant/user/role for the request scope |

## Request flow

1. Authenticate the user (JWT Bearer).
2. Validate signature, issuer, audience, expiration.
3. Identify user id from validated claims.
4. Resolve requested tenant (`X-Tenant-Id`, query, or token claim).
5. Verify tenant `IsActive`.
6. Verify membership `IsActive` for that user/tenant.
7. Call `ITenantContext.Set(...)`.
8. Apply policy/resource authorization that depends on the trusted context.

## Never trust alone

Do not treat these as authorization:

- `X-Tenant-Id` header
- `tenantId` query string
- Route values
- Request body `TenantId`
- Frontend local storage

They may **request** a tenant. The server must validate membership.

## Multiple memberships

`MultiTenantUser` belongs to Tenant A and Tenant B. Selection is allowed only among active authorized memberships. Selecting an unauthorized tenant returns **403**.

## Membership revocation

Disabling `TenantMembership.IsActive` or `Tenant.IsActive` takes effect on the **next** request because validation hits the database. A previously issued JWT does not prove current membership.

## Fail closed

Missing authentication, missing selection (when required), inactive tenant/membership, or invalid selection → deny. Never fall back to “show everything.”
