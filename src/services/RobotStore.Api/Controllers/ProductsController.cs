using Microsoft.AspNetCore.Mvc;

using RobotStore.Api.Models;

namespace RobotStore.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class ProductsController : ControllerBase
{
    [HttpGet]
    public IEnumerable<Product> Get()
    {
        return Enumerable.Range(1, 5).Select(index => new Product
        {
            Id = index,
            Name = $"Product {index}",
            Price = Random.Shared.Next(1, 100)
        })
        .ToArray();
    }
}
