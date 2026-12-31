using System.Diagnostics.Metrics;

namespace RobotStore.Order.Api.Metrics;

public class OrderMetrics
{
    private readonly Counter<long> _ordersPlaced;

    public OrderMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create("RobotStore.Orders");

        _ordersPlaced = meter.CreateCounter<long>(
            "robotstore.orders.placed");
    }

    public void OrderPlaced(bool inventoryReserved) =>
        _ordersPlaced.Add(1, new KeyValuePair<string, object?>("robotstore.inventory.reserved", inventoryReserved));
}