namespace RobotStore.Order.Api.Domain;

public class Order
{
    private readonly List<OrderItem> _items = [];

    public int Id { get; init; }
    public int CustomerId { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Order() { }

    public Order(int customerId, IEnumerable<OrderItem> items)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(customerId);
        ArgumentNullException.ThrowIfNull(items);
        if (!items.Any())
        {
            throw new ArgumentException("An order must contain at least one item.", nameof(items));
        }

        CustomerId = customerId;
        _items = items.ToList();
        Status = OrderStatus.Pending;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}