namespace RobotStore.Api;

public static class LogEvents
{
    public static readonly EventId OrderCreationFailed = new(1001, nameof(OrderCreationFailed));
}