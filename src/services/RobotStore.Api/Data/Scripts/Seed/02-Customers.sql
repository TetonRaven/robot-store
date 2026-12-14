-- RobotStore development seed: Customers
-- Run against the RobotStore.Api database only. Assumes dbo schema.
-- Existing matching IDs are skipped; conflicting seed IDs abort the script.

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;
    
    SELECT TOP (0) CAST(t.[Id] AS int) AS [Id], t.[FirstName], t.[LastName], t.[Email]
    INTO #SeedCustomers
    FROM dbo.[Customers] AS t CROSS JOIN (SELECT 1 AS n) AS x;

    INSERT INTO #SeedCustomers ([Id], [FirstName], [LastName], [Email])
    VALUES
        (1, N'Alex', N'Morgan', N'alex.morgan@example.com'),
        (2, N'Jordan', N'Lee', N'jordan.lee@example.com'),
        (3, N'Taylor', N'Reed', N'taylor.reed@example.com'),
        (4, N'Casey', N'Patel', N'casey.patel@example.com'),
        (5, N'Sam', N'Rivera', N'sam.rivera@example.com'),
        (6, N'Jamie', N'Chen', N'jamie.chen@example.com'),
        (7, N'Morgan', N'Brooks', N'morgan.brooks@example.com'),
        (8, N'Riley', N'Kim', N'riley.kim@example.com'),
        (9, N'Drew', N'Ellis', N'drew.ellis@example.com'),
        (10, N'Avery', N'Shaw', N'avery.shaw@example.com');

    IF EXISTS (
        SELECT 1 FROM dbo.[Customers] AS t
        JOIN #SeedCustomers AS s ON s.Id = t.Id
        WHERE (t.[FirstName] <> s.[FirstName] OR (t.[FirstName] IS NULL AND s.[FirstName] IS NOT NULL) OR (t.[FirstName] IS NOT NULL AND s.[FirstName] IS NULL)) OR (t.[LastName] <> s.[LastName] OR (t.[LastName] IS NULL AND s.[LastName] IS NOT NULL) OR (t.[LastName] IS NOT NULL AND s.[LastName] IS NULL)) OR (t.[Email] <> s.[Email] OR (t.[Email] IS NULL AND s.[Email] IS NOT NULL) OR (t.[Email] IS NOT NULL AND s.[Email] IS NULL))
    )
        THROW 50001, 'Conflicting existing Customers seed ID.', 1;

    SET IDENTITY_INSERT dbo.[Customers] ON;
    INSERT INTO dbo.[Customers] ([Id], [FirstName], [LastName], [Email])
    SELECT s.[Id], s.[FirstName], s.[LastName], s.[Email]
    FROM #SeedCustomers AS s
    WHERE NOT EXISTS (SELECT 1 FROM dbo.[Customers] AS t WHERE t.Id = s.Id);
    SET IDENTITY_INSERT dbo.[Customers] OFF;
    DROP TABLE #SeedCustomers;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    SET IDENTITY_INSERT dbo.[Customers] OFF;
    THROW;
END CATCH;
