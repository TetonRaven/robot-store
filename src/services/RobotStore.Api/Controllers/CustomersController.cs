using Microsoft.AspNetCore.Mvc;

using RobotStore.Api.Data;
using RobotStore.Api.Domain.Customer;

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

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Customer>> GetById(int id)
    {
        var customer = await _repository.GetByIdAsync(id);

        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Customer>>> Get()
    {
        return Ok(await _repository.GetAllAsync());
    }    
}
