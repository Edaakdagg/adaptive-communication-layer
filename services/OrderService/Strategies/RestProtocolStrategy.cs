using AdaptiveLayer.Core;
using AdaptiveLayer.Core.Models;

namespace OrderService.Strategies;

/// <summary>
/// HTTP/1.1 + JSON üzerinden REST iletişimi gerçekleştiren strateji.
/// </summary>
public sealed class RestProtocolStrategy : IProtocolStrategy
{
    private readonly IHttpClientFactory _httpClientFactory;

    public ProtocolType Protocol => ProtocolType.Rest;

    public RestProtocolStrategy(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<TResponse> ExecuteAsync<TRequest, TResponse>(
        TRequest request,
        CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient("InventoryClient");
        var response = await client.PostAsJsonAsync("/api/v1/stock/check", request, cancellationToken);
                if ((int)response.StatusCode >= 500)
            response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken);
        return result ?? throw new InvalidOperationException("REST yanıtı deserialize edilemedi.");
    }
}