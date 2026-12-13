using Microsoft.AspNetCore.Mvc;

using RobotStore.Api.Data;
using RobotStore.Api.Models;

namespace RobotStore.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerRepository _repository;

    public CustomersController(ICustomerRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Customer>>> GetAll()
    {
        return Ok(await _repository.GetAllAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Customer>> Get(int id)
    {
        var customer = await _repository.GetByIdAsync(id);

        return customer is null ? NotFound() : Ok(customer);
    }
}
