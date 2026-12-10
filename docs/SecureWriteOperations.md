# Secure Write Operations

## Create

1. Bind a DTO — never bind EF entities from the wire.
2. Assign `TenantId` from trusted `ITenantContext` on the server.
3. Load the related customer **inside** tenant scope; reject cross-tenant relationships.
4. Composite FK `(TenantId, CustomerId)` → `(TenantId, Id)` enforces the rule in SQL Server.

## Update

1. Load the row through tenant-scoped queries (global filter).
2. Verify `order.TenantId == trustedTenantId`.
3. Apply only permitted DTO properties (`TotalAmount`, `OrderStatus`).
4. Preserve `TenantId` — never accept reassignment from the client.
5. Do not `Attach()` a detached client entity and call `SaveChanges`.

Global filters alone do not secure every update path (e.g., attaching an entity with another tenant’s key and marking it modified).

## Delete

1. Load within tenant scope.
2. Reject cross-tenant deletes (return 404 to avoid existence leaks).
3. Bulk deletes / `ExecuteDelete` must include an explicit `TenantId` predicate.

## SaveChanges interceptor

`TenantSaveChangesInterceptor` rejects added/modified/deleted `Customer`/`Order` rows that violate the trusted tenant. It is an **additional** safeguard — still protect `ExecuteUpdate`, `ExecuteDelete`, raw SQL, and privileged bypasses separately.

## Status code choice

This demo returns **404** for cross-tenant get/update/delete to avoid disclosing whether another tenant’s resource exists. Unauthorized tenant **selection** returns **403**. Document whichever policy you choose and apply it consistently.

## Resource-based authorization

See [ASP.NET Core resource-based authorization](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resourcebased).
