using System.Diagnostics.Metrics;

namespace RobotStore.Order.Api.Metrics;

public class OrderMetrics
{
    private readonly Counter<long> _ordersRequested;

    public OrderMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create("RobotStore.Orders");

        _ordersRequested = meter.CreateCounter<long>(
            "robotstore.orders.requested");
    }

    public void OrderRequested() => _ordersRequested.Add(1);
}