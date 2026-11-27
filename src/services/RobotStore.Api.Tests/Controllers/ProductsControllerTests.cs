using RobotStore.Api.Controllers;

namespace RobotStore.Api.Tests.Controllers;

public class ProductsControllerTests
{
    //private readonly ProductsController _controller = new ProductsController();
    private readonly ProductsController _controller;

    [Fact(Skip = "Not implemented")]
    public void Get_ReturnsProducts()
    {
        var result = _controller.Get();
        Assert.NotNull(result);
        Assert.Equal(5, result.Count());
    }
}
