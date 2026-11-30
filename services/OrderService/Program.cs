using System.Diagnostics;
using Grpc.Net.Client;
using Prometheus;
using Shared.Contracts;
using Shared.Contracts.Grpc;
using OrderService.Metrics;

AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient("InventoryClient", client =>
{
    client.BaseAddress = new Uri("http://localhost:5100"); // REST portu
});

var app = builder.Build();

// Prometheus middleware — tüm HTTP isteklerini otomatik ölçümler
app.UseHttpMetrics();

// REST ile sipariş
app.MapPost("/api/v1/order/create-rest", async (StockCheckRequest orderRequest, IHttpClientFactory httpClientFactory) =>
{
    var stopwatch = Stopwatch.StartNew();

    try
    {
        var client = httpClientFactory.CreateClient("InventoryClient");
        var response = await client.PostAsJsonAsync("/api/v1/stock/check", orderRequest);
        var stockResult = await response.Content.ReadFromJsonAsync<StockCheckResponse>();

        stopwatch.Stop();

        // Metrikleri kaydet
        AdaptiveMetrics.RequestsTotal.WithLabels("rest").Inc();
        AdaptiveMetrics.RequestDuration.WithLabels("rest").Observe(stopwatch.Elapsed.TotalMilliseconds);

        // Yanıt boyutunu ölç
        var contentLength = response.Content.Headers.ContentLength ?? 0;
        AdaptiveMetrics.PayloadSize.WithLabels("rest").Observe(contentLength);

        return Results.Ok(new { Protocol = "REST (HTTP/1.1 + JSON)", Result = stockResult });
    }
    catch (Exception)
    {
        stopwatch.Stop();
        AdaptiveMetrics.ErrorsTotal.WithLabels("rest").Inc();
        throw;
    }
});

// gRPC ile sipariş
app.MapPost("/api/v1/order/create-grpc", async (StockCheckRequest orderRequest) =>
{
    var stopwatch = Stopwatch.StartNew();

    try
    {
        using var channel = GrpcChannel.ForAddress("http://localhost:5101");
        var grpcClient = new StockGrpcService.StockGrpcServiceClient(channel);

        var grpcResponse = await grpcClient.CheckStockAsync(new StockGrpcRequest
        {
            ProductId = orderRequest.ProductId,
            Quantity = orderRequest.Quantity
        });

        stopwatch.Stop();

        // Metrikleri kaydet
        AdaptiveMetrics.RequestsTotal.WithLabels("grpc").Inc();
        AdaptiveMetrics.RequestDuration.WithLabels("grpc").Observe(stopwatch.Elapsed.TotalMilliseconds);

        // Protobuf yanıt boyutunu hesapla
        var payloadSize = grpcResponse.CalculateSize();
        AdaptiveMetrics.PayloadSize.WithLabels("grpc").Observe(payloadSize);

        return Results.Ok(new
        {
            Protocol = "gRPC (HTTP/2 + Protobuf)",
            Result = new
            {
                grpcResponse.ProductId,
                grpcResponse.IsAvailable,
                grpcResponse.RemainingStock,
                grpcResponse.Message
            }
        });
    }
    catch (Exception)
    {
        stopwatch.Stop();
        AdaptiveMetrics.ErrorsTotal.WithLabels("grpc").Inc();
        throw;
    }
});

// Prometheus /metrics endpoint'i
app.MapMetrics();

app.Run("http://localhost:5200");