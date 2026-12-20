using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

using RobotStore.Api.Domain.Product;
using RobotStore.Api.Data;
using RobotStore.Api.Security;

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

    // The public product catalog is the only anonymous endpoint.
    [HttpGet]
    [AllowAnonymous]
    [EnableRateLimiting(AnonymousRateLimiting.PolicyName)]
    public async Task<ActionResult<IEnumerable<Product>>> Get(
        [FromQuery] bool? featured = null,
        [FromQuery] int[]? ids = null)
    {
        var query = _context.Products.AsNoTracking();

        if (featured.HasValue)
        {
            query = query.Where(p => p.IsFeatured == featured.Value);
        }

        // Omitting ids (or passing none) returns all products; unknown ids are ignored.
        if (ids is { Length: > 0 })
        {
            query = query.Where(p => ids.Contains(p.Id));
        }

        var products = await query.ToArrayAsync();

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
