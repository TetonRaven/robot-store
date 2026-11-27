using Microsoft.AspNetCore.Mvc;

using RobotStore.Api.Models;
using RobotStore.Api.Data;

namespace RobotStore.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class ProductsController : ControllerBase
{
    private readonly RobotStoreContext _context;
    
    public ProductsController(RobotStoreContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IEnumerable<Product> Get()
    {
        return _context.Products.ToArray();
    }
}
