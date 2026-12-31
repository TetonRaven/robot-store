using RobotStore.Order.Api.Domain;
using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Exceptions;
using RobotStore.Order.Api.Metrics;
using RobotStore.Order.Api.Providers;

namespace RobotStore.Order.Api.Services;

public class PlaceOrderService : IPlaceOrderService
{
    private readonly IOrderRepository _repository;
    private readonly ICustomerProvider _customerProvider;
    private readonly IProductProvider _productProvider;
    private readonly IInventoryProvider _inventoryProvider;
    private readonly ILogger<PlaceOrderService> _logger;
    private readonly OrderMetrics _orderMetrics;

    public PlaceOrderService(
        IOrderRepository repository,
        ICustomerProvider customerProvider,
        IProductProvider productProvider,
        IInventoryProvider inventoryProvider,
        ILogger<PlaceOrderService> logger,
        OrderMetrics orderMetrics)
    {
        _repository = repository;
        _customerProvider = customerProvider;
        _productProvider = productProvider;
        _inventoryProvider = inventoryProvider;
        _logger = logger;
        _orderMetrics = orderMetrics;
    }    

    public async Task<Domain.Order> ExecuteAsync(int customerId, IEnumerable<ProductQuantity> products)
    {
        var customer = await _customerProvider.GetCustomerAsync(customerId);
        if (customer is null)
        {
            throw new BusinessValidationException($"Customer {customerId} was not found.");
        }

        var productIds = products.Select(p => p.ProductId).Distinct().ToList();
        if (productIds.Count == 0)
        {
            throw new BusinessValidationException("An order must include at least one product.");
        }

        var catalogProducts = (await _productProvider.GetProductsAsync(productIds)).ToList();
        var catalogProductsById = catalogProducts.ToDictionary(p => p.Id);
                
        var unknownProductIds = productIds.Where(id => !catalogProductsById.ContainsKey(id)).ToList();
        if (unknownProductIds.Count > 0)
        {
            throw new BusinessValidationException(
                $"One or more requested products were not found. Product ids: {string.Join(", ", unknownProductIds)}.");
        }
        
        var orderItems = products
            .GroupBy(i => i.ProductId)
            .Select(g => new OrderItem(g.Key, g.Sum(i => i.Quantity), catalogProductsById[g.Key].Price))
            .ToList();
        var newOrder = new Domain.Order(customerId, orderItems);

        var savedOrder = await _repository.AddAsync(newOrder);
        _logger.LogInformation("Order {OrderId} created for customer {CustomerId}.", savedOrder.Id, savedOrder.CustomerId);

        var inventoryReserved = await _inventoryProvider.ReserveAsync(
            savedOrder.Id,
            savedOrder.Items.Select(i => new ProductQuantity(i.ProductId, i.Quantity)));

        if (inventoryReserved)
        {
            savedOrder.MarkReceived();
            _logger.LogInformation("Order {OrderId} received; inventory reserved.", savedOrder.Id);
        }
        else
        {
            savedOrder.HoldForInventory();
            _logger.LogInformation("Order {OrderId} held for inventory; insufficient inventory to reserve.", savedOrder.Id);
        }

        await _repository.UpdateAsync(savedOrder);

        _orderMetrics.OrderPlaced(inventoryReserved);

        return savedOrder;
    }
}