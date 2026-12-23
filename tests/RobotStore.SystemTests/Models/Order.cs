namespace RobotStore.SystemTests.Models;

public record Order(
    int Id,
    int CustomerId,
    string Status,
    DateTimeOffset CreatedAt,
    List<OrderItem> Items);

public record OrderItem(
    int ProductId,
    int Quantity,
    decimal UnitPrice);