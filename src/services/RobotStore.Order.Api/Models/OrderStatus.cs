using System.Text.Json.Serialization;

namespace RobotStore.Order.Api.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderStatus
{
    Pending,
    Received,
    HoldForInventory,
    Processing,
    Shipped,
    Delivered,
    Cancelled
}
