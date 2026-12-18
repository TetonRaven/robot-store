-- RobotStore development seed: Inventory
-- DESTRUCTIVE: Clears all inventory pools and reservations.
-- Run against the RobotStore.Api development database only.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @AvailableQuantity int = 100;

BEGIN TRY
    BEGIN TRANSACTION;

    DELETE FROM dbo.[InventoryReservations];
    DELETE FROM dbo.[InventoryPools];

    INSERT INTO dbo.[InventoryPools] (
        [ProductId],
        [AvailableQuantity]
    )
    SELECT
        [Id],
        @AvailableQuantity
    FROM dbo.[Products];

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;