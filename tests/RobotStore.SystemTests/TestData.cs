using Microsoft.Data.SqlClient;
using Dapper;

namespace RobotStore.SystemTests;

public class TestData
{
    private readonly string _robotStoreConnectionString;
    private readonly string _orderConnectionString;

    public TestData(string robotStoreConnectionString, string orderConnectionString)
    {
        _robotStoreConnectionString = robotStoreConnectionString;
        _orderConnectionString = orderConnectionString;
    }

    // The Create methods return the generated Ids in the same order as the input.
    public Task<IReadOnlyList<int>> CreateCustomersAsync(IEnumerable<(string FirstName, string LastName, string Email)> customers)
    {
        return InsertAsync(
            _robotStoreConnectionString,
            """
            INSERT INTO Customers (FirstName, LastName, Email)
            OUTPUT INSERTED.Id
            VALUES (@FirstName, @LastName, @Email)
            """,
            customers.Select(c => new
            {
                c.FirstName,
                c.LastName,
                c.Email
            })
        );
    }

    // Dapper maps value tuples by column position, so the SELECT column order in the
    // Read methods must match the order of the tuple elements.
    public async Task<IReadOnlyList<(int Id, string FirstName, string LastName, string Email)>> GetCustomersAsync()
    {
        await using var connection = new SqlConnection(_robotStoreConnectionString);

        var customers = await connection.QueryAsync<(int Id, string FirstName, string LastName, string Email)>(
            "SELECT Id, FirstName, LastName, Email FROM Customers ORDER BY Id");

        return customers.AsList();
    }

    public async Task DeleteCustomersAsync()
    {
        await using var connection = new SqlConnection(_robotStoreConnectionString);

        await connection.ExecuteAsync("DELETE FROM Customers");
    }

    public Task<IReadOnlyList<int>> CreateProductsAsync(IEnumerable<(string Name, decimal Price, string? ImageFileName, bool IsFeatured)> products)
    {
        return InsertAsync(
            _robotStoreConnectionString,
            """
            INSERT INTO Products (Name, Price, ImageFileName, IsFeatured)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Price, @ImageFileName, @IsFeatured)
            """,
            products.Select(p => new
            {
                p.Name,
                p.Price,
                p.ImageFileName,
                p.IsFeatured
            })
        );
    }

    public async Task<IReadOnlyList<(int Id, string Name, decimal Price, string? ImageFileName, bool IsFeatured)>> GetProductsAsync()
    {
        await using var connection = new SqlConnection(_robotStoreConnectionString);

        var products = await connection.QueryAsync<(int Id, string Name, decimal Price, string? ImageFileName, bool IsFeatured)>(
            "SELECT Id, Name, Price, ImageFileName, IsFeatured FROM Products ORDER BY Id");

        return products.AsList();
    }

    public async Task DeleteProductsAsync()
    {
        await using var connection = new SqlConnection(_robotStoreConnectionString);

        await connection.ExecuteAsync("DELETE FROM Products");
    }

    public Task<IReadOnlyList<int>> CreateInventoryPoolsAsync(IEnumerable<(int ProductId, int AvailableQuantity)> inventoryPools)
    {
        return InsertAsync(
            _robotStoreConnectionString,
            """
            INSERT INTO InventoryPools (ProductId, AvailableQuantity)
            OUTPUT INSERTED.Id
            VALUES (@ProductId, @AvailableQuantity)
            """,
            inventoryPools.Select(p => new
            {
                p.ProductId,
                p.AvailableQuantity
            })
        );
    }

    public async Task<IReadOnlyList<(int Id, int ProductId, int AvailableQuantity)>> GetInventoryPoolsAsync()
    {
        await using var connection = new SqlConnection(_robotStoreConnectionString);

        var inventoryPools = await connection.QueryAsync<(int Id, int ProductId, int AvailableQuantity)>(
            "SELECT Id, ProductId, AvailableQuantity FROM InventoryPools ORDER BY Id");

        return inventoryPools.AsList();
    }

    public async Task DeleteInventoryPoolsAsync()
    {
        await using var connection = new SqlConnection(_robotStoreConnectionString);

        await connection.ExecuteAsync("DELETE FROM InventoryPools");
    }

    public Task<IReadOnlyList<int>> CreateInventoryReservationsAsync(IEnumerable<(int OrderId, int ProductId, int Quantity)> inventoryReservations)
    {
        return InsertAsync(
            _robotStoreConnectionString,
            """
            INSERT INTO InventoryReservations (OrderId, ProductId, Quantity)
            OUTPUT INSERTED.Id
            VALUES (@OrderId, @ProductId, @Quantity)
            """,
            inventoryReservations.Select(r => new
            {
                r.OrderId,
                r.ProductId,
                r.Quantity
            })
        );
    }

    public async Task<IReadOnlyList<(int Id, int OrderId, int ProductId, int Quantity)>> GetInventoryReservationsAsync()
    {
        await using var connection = new SqlConnection(_robotStoreConnectionString);

        var inventoryReservations = await connection.QueryAsync<(int Id, int OrderId, int ProductId, int Quantity)>(
            "SELECT Id, OrderId, ProductId, Quantity FROM InventoryReservations ORDER BY Id");

        return inventoryReservations.AsList();
    }

    public async Task DeleteInventoryReservationsAsync()
    {
        await using var connection = new SqlConnection(_robotStoreConnectionString);

        await connection.ExecuteAsync("DELETE FROM InventoryReservations");
    }

    // Status is the string name of the OrderStatus enum value (for example "Pending"), as stored in the Orders table.
    // Returns the order Ids only; the generated order item Ids are available from ReadOrdersAsync.
    public async Task<IReadOnlyList<int>> CreateOrdersAsync(
        IEnumerable<(int CustomerId, string Status, DateTimeOffset CreatedAt, IEnumerable<(int ProductId, int Quantity, decimal UnitPrice)> Items)> orders)
    {
        await using var connection = new SqlConnection(_orderConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var orderIds = new List<int>();

        foreach (var order in orders)
        {
            var orderId = await connection.ExecuteScalarAsync<int>(
                """
                INSERT INTO Orders (CustomerId, Status, CreatedAt)
                OUTPUT INSERTED.Id
                VALUES (@CustomerId, @Status, @CreatedAt)
                """,
                new
                {
                    order.CustomerId,
                    order.Status,
                    order.CreatedAt
                },
                transaction
            );

            await connection.ExecuteAsync(
                """
                INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice)
                VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice)
                """,
                order.Items.Select(i => new
                {
                    OrderId = orderId,
                    i.ProductId,
                    i.Quantity,
                    i.UnitPrice
                }),
                transaction
            );

            orderIds.Add(orderId);
        }

        await transaction.CommitAsync();

        return orderIds;
    }

    public async Task<IReadOnlyList<(int Id, int CustomerId, string Status, DateTimeOffset CreatedAt, 
        IReadOnlyList<(int Id, int ProductId, int Quantity, decimal UnitPrice)> Items)>> GetOrdersAsync()
    {
        await using var connection = new SqlConnection(_orderConnectionString);

        using var results = await connection.QueryMultipleAsync(
            """
            SELECT Id, CustomerId, Status, CreatedAt FROM Orders ORDER BY Id;
            SELECT Id, OrderId, ProductId, Quantity, UnitPrice FROM OrderItems ORDER BY Id;
            """);

        var orders = await results.ReadAsync<(int Id, int CustomerId, string Status, DateTimeOffset CreatedAt)>();
        var itemsByOrderId = (await results.ReadAsync<(int Id, int OrderId, int ProductId, int Quantity, decimal UnitPrice)>())
            .ToLookup(i => i.OrderId, i => (i.Id, i.ProductId, i.Quantity, i.UnitPrice));

        return orders
            .Select(o => (
                o.Id,
                o.CustomerId,
                o.Status,
                o.CreatedAt,
                Items: (IReadOnlyList<(int Id, int ProductId, int Quantity, decimal UnitPrice)>)itemsByOrderId[o.Id].ToList()))
            .ToList();
    }

    // Order items are removed by the cascade delete on the Orders foreign key.
    public async Task DeleteOrdersAsync()
    {
        await using var connection = new SqlConnection(_orderConnectionString);

        await connection.ExecuteAsync("DELETE FROM Orders");
    }

    // The sql must be an INSERT that returns the new row's Id with OUTPUT INSERTED.Id.
    private static async Task<IReadOnlyList<int>> InsertAsync<T>(string connectionString, string sql, IEnumerable<T> rows)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var ids = new List<int>();

        foreach (var row in rows)
        {
            ids.Add(await connection.ExecuteScalarAsync<int>(sql, row, transaction));
        }

        await transaction.CommitAsync();

        return ids;
    }
}
