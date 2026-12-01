using System.ComponentModel.DataAnnotations;

namespace RobotStore.Order.Api.Models;

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }

    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(0, 1_000_000)]
    public decimal UnitPrice { get; set; }
}
