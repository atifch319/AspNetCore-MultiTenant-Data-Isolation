-- Tenant-aware indexes aligned to query patterns (lists, search, reports).
-- EF Core migrations / EnsureCreated already create these via fluent configuration.
-- Keep this script as documentation / manual apply for existing databases.

-- Orders: unique order numbers per tenant; overlapping numbers across tenants are allowed.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_TenantId_OrderNumber' AND object_id = OBJECT_ID(N'dbo.Orders'))
    CREATE UNIQUE INDEX IX_Orders_TenantId_OrderNumber ON dbo.Orders(TenantId, OrderNumber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_TenantId_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.Orders'))
    CREATE INDEX IX_Orders_TenantId_CreatedAtUtc ON dbo.Orders(TenantId, CreatedAtUtc);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_TenantId_CustomerId' AND object_id = OBJECT_ID(N'dbo.Orders'))
    CREATE INDEX IX_Orders_TenantId_CustomerId ON dbo.Orders(TenantId, CustomerId);
GO

-- Selectivity notes:
-- Leading TenantId is highly selective for small/medium tenants and essential for shared-table isolation queries.
-- Large noisy-neighbor tenants can dominate index leaf pages; monitor fragmentation and consider partitioning later.
