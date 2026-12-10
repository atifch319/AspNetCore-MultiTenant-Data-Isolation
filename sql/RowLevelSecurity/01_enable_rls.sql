-- OPTIONAL defense-in-depth: SQL Server Row-Level Security for Orders.
-- Primary demo runs without RLS. Do not treat SESSION_CONTEXT as trustworthy by itself;
-- restrict who can call sp_set_session_context and use least-privilege DB users.
-- Development / fictional data only.

IF OBJECT_ID(N'security.fn_tenantOrdersPredicate', N'IF') IS NOT NULL
    DROP FUNCTION security.fn_tenantOrdersPredicate;
GO

IF SCHEMA_ID(N'security') IS NULL
    EXEC(N'CREATE SCHEMA security');
GO

CREATE FUNCTION security.fn_tenantOrdersPredicate(@TenantId uniqueidentifier)
RETURNS TABLE
WITH SCHEMABINDING
AS
RETURN SELECT 1 AS fn_access_result
WHERE @TenantId = CONVERT(uniqueidentifier, SESSION_CONTEXT(N'TenantId'));
GO

IF EXISTS (SELECT 1 FROM sys.security_policies WHERE name = N'TenantOrdersPolicy')
    DROP SECURITY POLICY TenantOrdersPolicy;
GO

CREATE SECURITY POLICY TenantOrdersPolicy
ADD FILTER PREDICATE security.fn_tenantOrdersPredicate(TenantId) ON dbo.Orders,
ADD BLOCK PREDICATE security.fn_tenantOrdersPredicate(TenantId) ON dbo.Orders AFTER INSERT,
ADD BLOCK PREDICATE security.fn_tenantOrdersPredicate(TenantId) ON dbo.Orders AFTER UPDATE
WITH (STATE = ON);
GO

-- Example trusted session initialization (application connection open):
-- EXEC sp_set_session_context @key = N'TenantId', @value = '11111111-1111-1111-1111-111111111111', @read_only = 1;
--
-- Connection pooling note: SESSION_CONTEXT is connection-scoped. Reset/set for every
-- lease when reusing pooled connections across tenants.
