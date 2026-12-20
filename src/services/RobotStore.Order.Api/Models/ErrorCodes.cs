namespace RobotStore.Order.Api.Models;

/// <summary>
/// Stable, machine-readable codes returned in the <c>errorCode</c> extension of problem details.
/// Callers branch on these values rather than on titles or detail text, so a released value must not change.
/// </summary>
public static class ErrorCodes
{
    /// <summary>400. The order cannot be placed as requested. The problem details' detail explains why.</summary>
    public const string InvalidOrder = "InvalidOrder";

    /// <summary>502. A service the Order API depends on (customer, product or inventory) failed or was unreachable.</summary>
    public const string DownstreamServiceFailure = "DownstreamServiceFailure";
}
