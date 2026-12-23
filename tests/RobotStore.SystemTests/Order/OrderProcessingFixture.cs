using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using Testcontainers.MsSql;
using DotNet.Testcontainers.Images;

namespace RobotStore.SystemTests.Order;

public class OrderProcessingFixture : IAsyncLifetime
{
    
    private readonly MsSqlContainer _container;

    private string _robotStoreConnectionString = null!;
    private string _orderConnectionString = null!;

    private readonly INetwork _network;
    private IFutureDockerImage? _robotStoreApiImage;
    private IFutureDockerImage? _robotStoreOrderApiImage;
    private IContainer? _robotStoreApiContainer = null;
    private IContainer? _robotStoreOrderApiContainer = null;

    // TODO: Figure out how to handle /api
    public Uri RobotStoreApiBaseAddress => new(
        $"http://{_robotStoreApiContainer!.Hostname}:" +
        $"{_robotStoreApiContainer.GetMappedPublicPort(8080)}");
    public Uri OrderApiBaseAddress => new(
        $"http://{_robotStoreOrderApiContainer!.Hostname}:" +
        $"{_robotStoreOrderApiContainer.GetMappedPublicPort(8080)}");
    public string RobotStoreConnectionString => _robotStoreConnectionString;
    public string OrderConnectionString => _orderConnectionString;

    public OrderProcessingFixture()
    {
        _network = new NetworkBuilder()
            .Build();

        _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .WithEnvironment("MSSQL_PID", "Developer")
            .WithPassword("RobotStoreTest123!")
            .WithNetwork(_network)
            .WithNetworkAliases("sqlserver")
            .Build();
    }

    public async Task InitializeAsync()
    {
        await _network.CreateAsync();

        await _container.StartAsync();

        _robotStoreConnectionString =
            new SqlConnectionStringBuilder(_container.GetConnectionString())
            {
                InitialCatalog = "RobotStore"
            }
            .ConnectionString;

        _orderConnectionString =
            new SqlConnectionStringBuilder(_container.GetConnectionString())
            {
                InitialCatalog = "RobotStoreOrder"
            }
            .ConnectionString;

        await using var robotStoreContext = new RobotStore.Api.Data.RobotStoreContext(new DbContextOptionsBuilder<RobotStore.Api.Data.RobotStoreContext>()
            .UseSqlServer(_robotStoreConnectionString)
            .Options);

        await using var orderContext = new RobotStore.Order.Api.Data.OrderContext(new DbContextOptionsBuilder<RobotStore.Order.Api.Data.OrderContext>()
            .UseSqlServer(_orderConnectionString)
            .Options);

        await robotStoreContext.Database.MigrateAsync();
        await orderContext.Database.MigrateAsync();

        await StartRobotStoreApi();
        await StartRobotStoreOrderApi();
    }

    public async Task DisposeAsync()
    {
        if (_robotStoreOrderApiContainer is not null)
        {
            await _robotStoreOrderApiContainer.DisposeAsync();
        }

        if (_robotStoreApiContainer is not null)
        {
            await _robotStoreApiContainer.DisposeAsync();
        }

        if (_robotStoreOrderApiImage is not null)
        {
            await _robotStoreOrderApiImage.DisposeAsync();
        }

        if (_robotStoreApiImage is not null)
        {
            await _robotStoreApiImage.DisposeAsync();
        }

        await _container.DisposeAsync();
        await _network.DisposeAsync();
    }

    private async Task StartRobotStoreApi()
    {
        _robotStoreApiImage = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(CommonDirectoryPath.GetGitDirectory(), String.Empty)
            .WithDockerfile("src/services/RobotStore.Api/Dockerfile")
            .WithDeleteIfExists(true)
            .WithCleanUp(true)
            .Build();

        await _robotStoreApiImage.CreateAsync();

        var internalConnectionString = new SqlConnectionStringBuilder(_robotStoreConnectionString)
        {
            DataSource = "sqlserver,1433"
        }.ConnectionString;

        _robotStoreApiContainer = new ContainerBuilder(_robotStoreApiImage)
            .WithNetwork(_network)
            .WithNetworkAliases("robot-store-api")
            .WithPortBinding(8080, true)
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Local")
            .WithEnvironment("ASPNETCORE_HTTP_PORTS", "8080")
            .WithEnvironment(
                "ConnectionStrings__RobotStore",
                internalConnectionString)
            .WithEnvironment(
                "OrderApi__BaseUrl",
                "http://robot-store-order-api:8080/api")
            .WithWaitStrategy(
                Wait.ForUnixContainer()
                    .UntilHttpRequestIsSucceeded(r => r
                        .ForPort(8080)
                        .ForPath("/health")))
            .Build();

        await _robotStoreApiContainer.StartAsync();
    }

    private async Task StartRobotStoreOrderApi()
    {
        _robotStoreOrderApiImage = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(CommonDirectoryPath.GetGitDirectory(), String.Empty)
            .WithDockerfile("src/services/RobotStore.Order.Api/Dockerfile")
            .WithDeleteIfExists(true)
            .WithCleanUp(true)
            .Build();

        await _robotStoreOrderApiImage.CreateAsync();

        var internalConnectionString = new SqlConnectionStringBuilder(_orderConnectionString)
        {
            DataSource = "sqlserver,1433"
        }.ConnectionString;

        _robotStoreOrderApiContainer = new ContainerBuilder(_robotStoreOrderApiImage)
            .WithNetwork(_network)
            .WithNetworkAliases("robot-store-order-api")
            .WithPortBinding(8080, true)
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Local")
            .WithEnvironment("ASPNETCORE_HTTP_PORTS", "8080")
            .WithEnvironment(
                "ConnectionStrings__RobotStoreOrder",
                internalConnectionString)
            .WithEnvironment(
                "RobotStoreApi__BaseUrl",
                "http://robot-store-api:8080/api")
            .WithWaitStrategy(
                Wait.ForUnixContainer()
                    .UntilHttpRequestIsSucceeded(r => r
                        .ForPort(8080)
                        .ForPath("/health")))
            .Build();

        await _robotStoreOrderApiContainer.StartAsync();
    }
}