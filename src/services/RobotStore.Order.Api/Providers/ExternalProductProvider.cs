using RobotStore.Order.Api.Models;

namespace RobotStore.Order.Api.Providers;

public class ExternalProductProvider : IProductProvider
{
    private readonly HttpClient _httpClient;

    public ExternalProductProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IEnumerable<Product>> GetProductsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
    {
        var distinctIds = ids.Distinct().ToArray();

        var query = string.Join('&', distinctIds.Select(id => $"ids={id}"));

        using var response = await _httpClient.GetAsync($"products?{query}", cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<Product>>(cancellationToken) ?? [];
    }
}
