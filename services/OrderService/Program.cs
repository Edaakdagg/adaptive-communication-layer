using System.Diagnostics;
using System.Text.Json;
using AdaptiveLayer.Core;
using AdaptiveLayer.Core.Metrics;
using AdaptiveLayer.Core.Models;
using AdaptiveLayer.DecisionEngine;
using Grpc.Net.Client;
using OrderService.Metrics;
using OrderService.Strategies;
using Prometheus;
using Shared.Contracts;
using Shared.Contracts.Grpc;

AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

var builder = WebApplication.CreateBuilder(args);

// HTTP/1.1 REST istemcisi (Connection Pooling)
builder.Services.AddHttpClient("InventoryClient", client =>
{
    client.BaseAddress = new Uri("http://localhost:5100");
});

// HTTP/2 gRPC kanalı (Singleton - Multiplexing için)
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress("http://localhost:5101"));

// Adaptif Karar Motoru ve Stratejiler
builder.Services.AddSingleton(new EngineConfiguration());
builder.Services.AddSingleton<IMetricCollector, PrometheusMetricCollector>();
builder.Services.AddSingleton<IDecisionEngine, AdaptiveDecisionEngine>();
builder.Services.AddSingleton<IProtocolStrategy, RestProtocolStrategy>();
builder.Services.AddSingleton<IProtocolStrategy, GrpcProtocolStrategy>();

var app = builder.Build();

// Prometheus middleware
app.UseHttpMetrics();

// ADAPTİF ENDPOINT: Motor en uygun protokolü kendisi seçer
app.MapPost("/api/v1/order/create-adaptive", async (
    StockCheckRequest orderRequest,
    long? simulatedPayloadBytes,
    IDecisionEngine decisionEngine,
    IMetricCollector metricCollector,
    IEnumerable<IProtocolStrategy> strategies,
    CancellationToken cancellationToken) =>
{
    // Gerçek JSON boyutu veya test/simülasyon için verilen boyut
    var actualPayloadBytes = JsonSerializer.SerializeToUtf8Bytes(orderRequest).LongLength;
    var effectivePayloadBytes = simulatedPayloadBytes ?? actualPayloadBytes;

    var context = new DecisionContext
    {
        PayloadSizeBytes = effectivePayloadBytes,
        OperationName = "StockCheck"
    };

    // 1. Karar Motoruna sor
    var decision = decisionEngine.Evaluate(context);

    // 2. Seçilen stratejiyi bul
    var strategy = strategies.First(s => s.Protocol == decision.SelectedProtocol);

    // 3. Çağrıyı çalıştır ve süresini ölç
    var stopwatch = Stopwatch.StartNew();
    try
    {
        var result = await strategy.ExecuteAsync<StockCheckRequest, StockCheckResponse>(
            orderRequest, cancellationToken);

        stopwatch.Stop();
        metricCollector.RecordSuccess(decision.SelectedProtocol, stopwatch.Elapsed.TotalMilliseconds, effectivePayloadBytes);

        return Results.Ok(new
        {
            SelectedProtocol = decision.SelectedProtocol.ToString(),
            Result = result,
            Decision = decision
        });
    }
    catch (Exception)
    {
        stopwatch.Stop();
        metricCollector.RecordError(decision.SelectedProtocol, stopwatch.Elapsed.TotalMilliseconds);
        throw;
    }
});

// Mevcut manuel REST endpoint'i (karşılaştırma testleri için korunuyor)
app.MapPost("/api/v1/order/create-rest", async (StockCheckRequest orderRequest, IHttpClientFactory httpClientFactory) =>
{
    var stopwatch = Stopwatch.StartNew();
    try
    {
        var client = httpClientFactory.CreateClient("InventoryClient");
        var response = await client.PostAsJsonAsync("/api/v1/stock/check", orderRequest);
        var stockResult = await response.Content.ReadFromJsonAsync<StockCheckResponse>();

        stopwatch.Stop();
        AdaptiveMetrics.RequestsTotal.WithLabels("rest").Inc();
        AdaptiveMetrics.RequestDuration.WithLabels("rest").Observe(stopwatch.Elapsed.TotalMilliseconds);
        AdaptiveMetrics.PayloadSize.WithLabels("rest").Observe(response.Content.Headers.ContentLength ?? 0);

        return Results.Ok(new { Protocol = "REST (HTTP/1.1 + JSON)", Result = stockResult });
    }
    catch (Exception)
    {
        stopwatch.Stop();
        AdaptiveMetrics.ErrorsTotal.WithLabels("rest").Inc();
        throw;
    }
});

// Mevcut manuel gRPC endpoint'i (karşılaştırma testleri için korunuyor)
app.MapPost("/api/v1/order/create-grpc", async (StockCheckRequest orderRequest, GrpcChannel channel) =>
{
    var stopwatch = Stopwatch.StartNew();
    try
    {
        var grpcClient = new StockGrpcService.StockGrpcServiceClient(channel);
        var grpcResponse = await grpcClient.CheckStockAsync(new StockGrpcRequest
        {
            ProductId = orderRequest.ProductId,
            Quantity = orderRequest.Quantity
        });

        stopwatch.Stop();
        AdaptiveMetrics.RequestsTotal.WithLabels("grpc").Inc();
        AdaptiveMetrics.RequestDuration.WithLabels("grpc").Observe(stopwatch.Elapsed.TotalMilliseconds);
        AdaptiveMetrics.PayloadSize.WithLabels("grpc").Observe(grpcResponse.CalculateSize());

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