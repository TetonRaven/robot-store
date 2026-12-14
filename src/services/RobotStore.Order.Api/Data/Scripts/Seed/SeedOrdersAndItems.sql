-- Run this combined script instead of the individual order scripts for atomic seeding.
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
-- RobotStore development seed: Orders
-- Run against the RobotStore.Order.Api database only. Assumes dbo schema.
-- Existing matching IDs are skipped; conflicting seed IDs abort the script.
-- Dates are relative to first execution; reruns preserve existing CreatedAt.
-- Customer IDs refer to the companion Customers seed script.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;
    
    SELECT TOP (0) CAST(t.[Id] AS int) AS [Id], t.[CustomerId], t.[Status], t.[CreatedAt]
    INTO #SeedOrders
    FROM dbo.[Orders] AS t CROSS JOIN (SELECT 1 AS n) AS x;

    INSERT INTO #SeedOrders ([Id], [CustomerId], [Status], [CreatedAt])
    VALUES
        (1, 1, N'Delivered', DATEADD(day, -90, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (2, 2, N'Delivered', DATEADD(day, -75, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (3, 3, N'Cancelled', DATEADD(day, -65, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (4, 1, N'Delivered', DATEADD(day, -50, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (5, 4, N'Delivered', DATEADD(day, -40, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (6, 5, N'Delivered', DATEADD(day, -32, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (7, 2, N'Delivered', DATEADD(day, -25, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (8, 6, N'Shipped', DATEADD(day, -12, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (9, 7, N'Shipped', DATEADD(day, -8, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (10, 1, N'Processing', DATEADD(day, -4, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (11, 3, N'Processing', DATEADD(day, -3, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (12, 8, N'Pending', DATEADD(day, -1, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (13, 4, N'Pending', DATEADD(day, -0, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (14, 5, N'Cancelled', DATEADD(day, -2, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'))),
        (15, 9, N'Pending', DATEADD(day, -0, TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00')));

    IF EXISTS (
        SELECT 1 FROM dbo.[Orders] AS t
        JOIN #SeedOrders AS s ON s.Id = t.Id
        WHERE (t.[CustomerId] <> s.[CustomerId] OR (t.[CustomerId] IS NULL AND s.[CustomerId] IS NOT NULL) OR (t.[CustomerId] IS NOT NULL AND s.[CustomerId] IS NULL)) OR (t.[Status] <> s.[Status] OR (t.[Status] IS NULL AND s.[Status] IS NOT NULL) OR (t.[Status] IS NOT NULL AND s.[Status] IS NULL))
    )
        THROW 50001, 'Conflicting existing Orders seed ID.', 1;

    SET IDENTITY_INSERT dbo.[Orders] ON;
    INSERT INTO dbo.[Orders] ([Id], [CustomerId], [Status], [CreatedAt])
    SELECT s.[Id], s.[CustomerId], s.[Status], s.[CreatedAt]
    FROM #SeedOrders AS s
    WHERE NOT EXISTS (SELECT 1 FROM dbo.[Orders] AS t WHERE t.Id = s.Id);
    SET IDENTITY_INSERT dbo.[Orders] OFF;
    DROP TABLE #SeedOrders;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    SET IDENTITY_INSERT dbo.[Orders] OFF;
    THROW;
END CATCH;

-- RobotStore development seed: OrderItems
-- Run against the RobotStore.Order.Api database only. Assumes dbo schema.
-- Existing matching IDs are skipped; conflicting seed IDs abort the script.
-- Product IDs and prices match the companion Products seed script.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;
    IF (SELECT COUNT(*) FROM dbo.Orders WHERE Id BETWEEN 1 AND 15) <> 15
        THROW 50002, 'Run 01-Orders.sql first.', 1;
    SELECT TOP (0) CAST(t.[Id] AS int) AS [Id], t.[OrderId], t.[ProductId], t.[Quantity], t.[UnitPrice]
    INTO #SeedOrderItems
    FROM dbo.[OrderItems] AS t CROSS JOIN (SELECT 1 AS n) AS x;

    INSERT INTO #SeedOrderItems ([Id], [OrderId], [ProductId], [Quantity], [UnitPrice])
    VALUES
        (1, 1, 1, 2, 149.99),
        (2, 1, 9, 1, 199.00),
        (3, 2, 3, 1, 2499.00),
        (4, 3, 4, 1, 599.00),
        (5, 4, 8, 3, 89.99),
        (6, 5, 5, 1, 899.00),
        (7, 5, 1, 1, 149.99),
        (8, 6, 6, 1, 749.00),
        (9, 7, 10, 2, 4999.00),
        (10, 8, 7, 1, 1299.00),
        (11, 8, 4, 1, 599.00),
        (12, 9, 11, 1, 549.00),
        (13, 10, 12, 1, 1599.00),
        (14, 11, 9, 4, 199.00),
        (15, 11, 8, 2, 89.99),
        (16, 12, 2, 1, 349.99),
        (17, 13, 5, 1, 899.00),
        (18, 13, 8, 1, 89.99),
        (19, 14, 10, 1, 4999.00),
        (20, 15, 1, 1, 149.99),
        (21, 15, 2, 1, 349.99),
        (22, 15, 9, 1, 199.00);

    IF EXISTS (
        SELECT 1 FROM dbo.[OrderItems] AS t
        JOIN #SeedOrderItems AS s ON s.Id = t.Id
        WHERE (t.[OrderId] <> s.[OrderId] OR (t.[OrderId] IS NULL AND s.[OrderId] IS NOT NULL) OR (t.[OrderId] IS NOT NULL AND s.[OrderId] IS NULL)) OR (t.[ProductId] <> s.[ProductId] OR (t.[ProductId] IS NULL AND s.[ProductId] IS NOT NULL) OR (t.[ProductId] IS NOT NULL AND s.[ProductId] IS NULL)) OR (t.[Quantity] <> s.[Quantity] OR (t.[Quantity] IS NULL AND s.[Quantity] IS NOT NULL) OR (t.[Quantity] IS NOT NULL AND s.[Quantity] IS NULL)) OR (t.[UnitPrice] <> s.[UnitPrice] OR (t.[UnitPrice] IS NULL AND s.[UnitPrice] IS NOT NULL) OR (t.[UnitPrice] IS NOT NULL AND s.[UnitPrice] IS NULL))
    )
        THROW 50001, 'Conflicting existing OrderItems seed ID.', 1;

    SET IDENTITY_INSERT dbo.[OrderItems] ON;
    INSERT INTO dbo.[OrderItems] ([Id], [OrderId], [ProductId], [Quantity], [UnitPrice])
    SELECT s.[Id], s.[OrderId], s.[ProductId], s.[Quantity], s.[UnitPrice]
    FROM #SeedOrderItems AS s
    WHERE NOT EXISTS (SELECT 1 FROM dbo.[OrderItems] AS t WHERE t.Id = s.Id);
    SET IDENTITY_INSERT dbo.[OrderItems] OFF;
    DROP TABLE #SeedOrderItems;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    SET IDENTITY_INSERT dbo.[OrderItems] OFF;
    THROW;
END CATCH;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
