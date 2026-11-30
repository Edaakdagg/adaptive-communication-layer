using AdaptiveLayer.Core.Models;

namespace AdaptiveLayer.Core;

/// <summary>
/// Strategy Pattern arayüzü: Her iletişim protokolü bu sözleşmeyi uygular.
/// </summary>
public interface IProtocolStrategy
{
    ProtocolType Protocol { get; }

    Task<TResponse> ExecuteAsync<TRequest, TResponse>(
        TRequest request,
        CancellationToken cancellationToken = default);
}