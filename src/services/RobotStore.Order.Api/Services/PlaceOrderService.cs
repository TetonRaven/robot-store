using RobotStore.Order.Api.Domain;
using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Exceptions;
using RobotStore.Order.Api.Providers;

namespace RobotStore.Order.Api.Services;

public class PlaceOrderService
{
    private readonly IOrderRepository _repository;
    private readonly ICustomerProvider _customerProvider;
    private readonly IProductProvider _productProvider;

    public PlaceOrderService(IOrderRepository repository, ICustomerProvider customerProvider, IProductProvider productProvider)
    {
        _repository = repository;
        _customerProvider = customerProvider;
        _productProvider = productProvider;
    }    

    public async Task<Domain.Order> ExecuteAsync(int customerId, IEnumerable<ProductQuantity> items)
    {
        // Get customer and products
        var customer = await _customerProvider.GetCustomerAsync(customerId);
        if (customer is null)
        {
            throw new InvalidOperationException($"Customer {customerId} was not found.");
        }

        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        if (productIds.Count == 0)
        {
            throw new BusinessValidationException("An order must include at least one product.");
        }

        var products = (await _productProvider.GetProductsAsync(productIds)).ToList();
        if (products.Count == 0)
        {
            throw new BusinessValidationException("None of the requested products were found.");
        }

        // Check inventory
        
        // Create
        var order = new Domain.Order(customerId, new List<OrderItem>());

        // Persist
        //var created = await _repository.AddAsync(order);

        // Notify inventory    

        return order;
    }
}