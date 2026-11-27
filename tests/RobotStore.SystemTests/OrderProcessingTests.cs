namespace RobotStore.SystemTests;

public class OrderProcessingTests
{
    [Fact(Skip = "Not implemented")]
    public void OrderCompletes_WhenInventoryIsAvailable() { }

    [Fact(Skip = "Not implemented")]
    public void OrderIsRejected_WhenInventoryIsInsufficient() { }

    [Fact(Skip = "Not implemented")]
    public void ConcurrentOrders_DoNotOversellInventory() { }

    [Fact(Skip = "Not implemented")]
    public void OrderIsNotConfirmed_WhenInventoryServiceIsUnavailable() { }

    [Fact(Skip = "Not implemented")]
    public void ReservationIsNotDuplicated_WhenResponseIsLost() { }

    [Fact(Skip = "Not implemented")]
    public void InventoryIsReleased_WhenOrderPersistenceFails() { }

    [Fact(Skip = "Not implemented")]
    public void InventoryIsRecovered_WhenOrderingServiceCrashes() { }

    [Fact(Skip = "Not implemented")]
    public void OrderIsNotDuplicated_WhenSubmissionIsRetried() { }

    [Fact(Skip = "Not implemented")]
    public void OrderIsNotConfirmed_WhenReservationHasExpired() { }
}
