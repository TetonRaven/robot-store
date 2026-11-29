using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using RobotStore.Api.Models;
using RobotStore.Api.Data;

namespace RobotStore.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class ProductsController : ControllerBase
{
    private readonly RobotStoreContext _context;
    private readonly string _imageBaseUrl;

    public ProductsController(RobotStoreContext context, IConfiguration configuration)
    {
        _context = context;
        _imageBaseUrl = configuration["ProductImages:BaseUrl"]?.TrimEnd('/')
            ?? throw new InvalidOperationException("ProductImages:BaseUrl is not configured.");
    }

    [HttpGet]
    public async Task<IEnumerable<Product>> Get([FromQuery] bool? featured = null)
    {
        var query = _context.Products.AsNoTracking();

        if (featured.HasValue)
        {
            query = query.Where(p => p.IsFeatured == featured.Value);
        }

        var products = await query.ToArrayAsync();

        foreach (var product in products)
        {
            if (!string.IsNullOrWhiteSpace(product.ImageFileName))
            {
                product.ImageUrl = $"{_imageBaseUrl}/{Uri.EscapeDataString(product.ImageFileName)}";
            }
        }

        return products;
    }
}
