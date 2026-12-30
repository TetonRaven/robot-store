using System.Diagnostics.Metrics;

namespace RobotStore.Order.Api.Metrics;

public class OrderMetrics
{
    private readonly Counter<long> _ordersProcessing;

    public OrderMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create("RobotStore.Orders");

        _ordersProcessing = meter.CreateCounter<long>(
            "robotstore.orders.processing");
    }

    public void OrderProcessing() => _ordersProcessing.Add(1);
}