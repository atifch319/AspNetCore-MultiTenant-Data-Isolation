-- Diagnostic helpers. Capture actual plans/SQL from the application logs
-- (EF Core command logging) rather than inventing query text.
-- Example: enable Microsoft.EntityFrameworkCore.Database.Command Information logging
-- and inspect the parameterized TenantId predicate on Orders queries.

-- SET STATISTICS IO ON;
-- SET STATISTICS TIME ON;
-- SELECT * FROM dbo.Orders WHERE TenantId = '11111111-1111-1111-1111-111111111111';
-- SET STATISTICS IO OFF;
-- SET STATISTICS TIME OFF;
