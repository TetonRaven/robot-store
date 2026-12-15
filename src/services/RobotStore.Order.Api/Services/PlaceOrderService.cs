using RobotStore.Order.Api.Domain;
using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Exceptions;
using RobotStore.Order.Api.Providers;

namespace RobotStore.Order.Api.Services;

public class PlaceOrderService : IPlaceOrderService
{
    private readonly IOrderRepository _repository;
    private readonly ICustomerProvider _customerProvider;
    private readonly IProductProvider _productProvider;
    private readonly ILogger<PlaceOrderService> _logger;

    public PlaceOrderService(
        IOrderRepository repository,
        ICustomerProvider customerProvider,
        IProductProvider productProvider,
        ILogger<PlaceOrderService> logger)
    {
        _repository = repository;
        _customerProvider = customerProvider;
        _productProvider = productProvider;
        _logger = logger;
    }    

    public async Task<Domain.Order> ExecuteAsync(int customerId, IEnumerable<ProductQuantity> items)
    {
        var customer = await _customerProvider.GetCustomerAsync(customerId);
        if (customer is null)
        {
            throw new BusinessValidationException($"Customer {customerId} was not found.");
        }

        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        if (productIds.Count == 0)
        {
            throw new BusinessValidationException("An order must include at least one product.");
        }

        var products = (await _productProvider.GetProductsAsync(productIds)).ToList();
        var productsById = products.ToDictionary(p => p.Id);
                
        var missingIds = productIds.Where(id => !productsById.ContainsKey(id)).ToList();
        if (missingIds.Count > 0)
        {
            throw new BusinessValidationException(
                $"One or more requested products were not found. Product ids: {string.Join(", ", missingIds)}.");
        }

        // Check inventory
        
        var orderItems = items
            .GroupBy(i => i.ProductId)
            .Select(g => new OrderItem(g.Key, g.Sum(i => i.Quantity), productsById[g.Key].Price))
            .ToList();

        var order = new Domain.Order(customerId, orderItems);

        var created = await _repository.AddAsync(order);
        _logger.LogInformation("Order {OrderId} created for customer {CustomerId}", created.Id, customerId);

        // Notify inventory    

        return created;
    }
}