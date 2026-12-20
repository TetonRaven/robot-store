using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using RobotStore.Api.Data;
using RobotStore.Api.Domain.Product;
using RobotStore.Api.Security;

namespace RobotStore.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductRepository _repository;
    private readonly string _imageBaseUrl;

    public ProductsController(IProductRepository repository, IConfiguration configuration)
    {
        _repository = repository;
        _imageBaseUrl = configuration["ProductImages:BaseUrl"]?.TrimEnd('/')
            ?? throw new InvalidOperationException("ProductImages:BaseUrl is not configured.");
    }

    // The public product catalog is the only anonymous endpoint.
    [HttpGet]
    [AllowAnonymous]
    [EnableRateLimiting(AnonymousRateLimiting.PolicyName)]
    public async Task<ActionResult<IEnumerable<Product>>> Get(
        [FromQuery] bool? featured = null,
        [FromQuery] int[]? ids = null)
    {
        var products = await _repository.GetAsync(featured, ids);

        foreach (var product in products)
        {
            if (!string.IsNullOrWhiteSpace(product.ImageFileName))
            {
                product.ImageUrl = $"{_imageBaseUrl}/{Uri.EscapeDataString(product.ImageFileName)}";
            }
        }

        return Ok(products);
    }
}
