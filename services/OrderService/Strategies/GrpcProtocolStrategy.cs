using AdaptiveLayer.Core;
using AdaptiveLayer.Core.Models;
using Grpc.Net.Client;
using Shared.Contracts;
using Shared.Contracts.Grpc;

namespace OrderService.Strategies;

/// <summary>
/// HTTP/2 + Protobuf üzerinden gRPC iletişimi gerçekleştiren strateji.
/// Singleton GrpcChannel kullanarak HTTP/2 multiplexing avantajını korur.
/// </summary>
public sealed class GrpcProtocolStrategy : IProtocolStrategy
{
    private readonly StockGrpcService.StockGrpcServiceClient _client;

    public ProtocolType Protocol => ProtocolType.Grpc;

    public GrpcProtocolStrategy(GrpcChannel channel)
    {
        _client = new StockGrpcService.StockGrpcServiceClient(channel);
    }

    public async Task<TResponse> ExecuteAsync<TRequest, TResponse>(
        TRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is not StockCheckRequest stockReq)
            throw new NotSupportedException($"Desteklenmeyen istek tipi: {typeof(TRequest).Name}");

        var grpcResponse = await _client.CheckStockAsync(
            new StockGrpcRequest
            {
                ProductId = stockReq.ProductId,
                Quantity = stockReq.Quantity
            },
            cancellationToken: cancellationToken);

        var mapped = new StockCheckResponse(
            grpcResponse.ProductId,
            grpcResponse.IsAvailable,
            grpcResponse.RemainingStock,
            grpcResponse.Message);

        if (mapped is TResponse typedResponse)
            return typedResponse;

        throw new NotSupportedException($"Desteklenmeyen yanıt tipi: {typeof(TResponse).Name}");
    }
}