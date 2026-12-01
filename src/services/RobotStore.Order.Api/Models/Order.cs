using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RobotStore.Order.Api.Models;

public class Order
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }

    [MinLength(1)]
    public List<OrderItem> Items { get; set; } = [];

    [NotMapped]
    public decimal Total => Items.Sum(i => i.Quantity * i.UnitPrice);
}
