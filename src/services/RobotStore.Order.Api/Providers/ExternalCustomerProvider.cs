using System.Net;

using RobotStore.Order.Api.Models;

namespace RobotStore.Order.Api.Providers;
public class ExternalCustomerProvider : ICustomerProvider
{
    private readonly HttpClient _httpClient;

    public ExternalCustomerProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<Customer?> GetCustomerAsync(int id, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync($"customers/{id}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<Customer>(cancellationToken);
    }
}
