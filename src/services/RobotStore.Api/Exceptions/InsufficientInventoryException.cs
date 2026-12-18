namespace RobotStore.Api.Exceptions;

public class InsufficientInventoryException : BusinessValidationException
{
    public int ProductId { get; }
    public int RequestedQuantity { get; }

    public InsufficientInventoryException(int productId, int requestedQuantity)
        : base($"Insufficient inventory to reserve {requestedQuantity} of product {productId}.")
    {
        ProductId = productId;
        RequestedQuantity = requestedQuantity;
    }
}
