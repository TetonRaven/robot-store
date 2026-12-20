namespace RobotStore.Api.Models;

/// <summary>
/// Stable, machine-readable codes returned in the <c>errorCode</c> extension of problem details.
/// Callers branch on these values rather than on titles or detail text, so a released value must not change.
/// </summary>
public static class ErrorCodes
{
    /// <summary>
    /// 409. The requested quantity of a product exceeds available inventory.
    /// The problem details also carry <c>productId</c> and <c>requestedQuantity</c>.
    /// </summary>
    public const string InsufficientInventory = "InsufficientInventory";

    /// <summary>409. Inventory has already been reserved for the order.</summary>
    public const string InventoryReservationAlreadyExists = "InventoryReservationAlreadyExists";

    /// <summary>400. The reservation request is invalid, for example no products or an invalid order id.</summary>
    public const string InvalidInventoryReservation = "InvalidInventoryReservation";
}