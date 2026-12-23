namespace RobotStore.Api.Clients;

public class OrderApiClient
{
    private readonly HttpClient _httpClient;

    public OrderApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<HttpResponseMessage> CreateOrderAsync(HttpContent content, CancellationToken cancellationToken)
    {
        return _httpClient.PostAsync("orders", content, cancellationToken);
    }

    public Task<HttpResponseMessage> GetOrderAsync(int id, CancellationToken cancellationToken)
    {
        return _httpClient.GetAsync($"orders/{id}", cancellationToken);
    }
}
