-- RobotStore development seed: Products
-- Run against the RobotStore.Api database only. Assumes dbo schema.
-- Existing matching IDs are skipped; conflicting seed IDs abort the script.
-- ImageFileName is NULL because no image inventory was supplied.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;
    
    SELECT TOP (0) CAST(t.[Id] AS int) AS [Id], t.[Name], t.[Price], t.[ImageFileName], t.[IsFeatured]
    INTO #SeedProducts
    FROM dbo.[Products] AS t CROSS JOIN (SELECT 1 AS n) AS x;

    INSERT INTO #SeedProducts ([Id], [Name], [Price], [ImageFileName], [IsFeatured])
    VALUES
        (1, N'Scout Mini', 149.99, 'scout-mini.jpg', 1),
        (2, N'Rover Explorer', 349.99, 'rover-explorer.jpg', 1),
        (3, N'Atlas Industrial Arm', 2499.00, 'atlas-industrial-arm.jpg', 0),
        (4, N'Nimbus Drone', 599.00, 'nimbus-drone.jpg', 1),
        (5, N'Milo Home Assistant', 899.00, 'milo-home-assistant.jpg', 1),
        (6, N'Terra Garden Robot', 749.00, 'terra-garden-robot.jpg', 0),
        (7, N'Sentinel Security Rover', 1299.00, 'sentinel-security-rover.jpg', 0),
        (8, N'Pixel Desktop Companion', 89.99, 'pixel-desktop-companion.jpg', 0),
        (9, N'Vector Educational Kit', 199.00, 'vector-educational-kit.jpg', 0),
        (10, N'Titan Warehouse Robot', 4999.00, 'titan-warehouse-robot.jpg', 0),
        (11, N'Aqua Pool Cleaner', 549.00, 'aqua-pool-cleaner.jpg', 0),
        (12, N'Orbit Telepresence Robot', 1599.00, 'orbit-telepresence-robot.jpg', 0);

    IF EXISTS (
        SELECT 1 FROM dbo.[Products] AS t
        JOIN #SeedProducts AS s ON s.Id = t.Id
        WHERE (t.[Name] <> s.[Name] OR (t.[Name] IS NULL AND s.[Name] IS NOT NULL) OR (t.[Name] IS NOT NULL AND s.[Name] IS NULL)) OR (t.[Price] <> s.[Price] OR (t.[Price] IS NULL AND s.[Price] IS NOT NULL) OR (t.[Price] IS NOT NULL AND s.[Price] IS NULL)) OR (t.[ImageFileName] <> s.[ImageFileName] OR (t.[ImageFileName] IS NULL AND s.[ImageFileName] IS NOT NULL) OR (t.[ImageFileName] IS NOT NULL AND s.[ImageFileName] IS NULL)) OR (t.[IsFeatured] <> s.[IsFeatured] OR (t.[IsFeatured] IS NULL AND s.[IsFeatured] IS NOT NULL) OR (t.[IsFeatured] IS NOT NULL AND s.[IsFeatured] IS NULL))
    )
        THROW 50001, 'Conflicting existing Products seed ID.', 1;

    SET IDENTITY_INSERT dbo.[Products] ON;
    INSERT INTO dbo.[Products] ([Id], [Name], [Price], [ImageFileName], [IsFeatured])
    SELECT s.[Id], s.[Name], s.[Price], s.[ImageFileName], s.[IsFeatured]
    FROM #SeedProducts AS s
    WHERE NOT EXISTS (SELECT 1 FROM dbo.[Products] AS t WHERE t.Id = s.Id);
    SET IDENTITY_INSERT dbo.[Products] OFF;
    DROP TABLE #SeedProducts;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    SET IDENTITY_INSERT dbo.[Products] OFF;
    THROW;
END CATCH;
