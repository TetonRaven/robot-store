namespace RobotStore.Api.Domain.Inventory;

public class ProductQuantity
{
    public int ProductId { get; private set; }
    public int Quantity { get; private set; }

    public ProductQuantity(int productId, int quantity)
    {
        ProductId = productId;
        Quantity = quantity;
    }
}