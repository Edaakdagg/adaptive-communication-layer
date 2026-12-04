using AdaptiveLayer.Core.Metrics;
using AdaptiveLayer.Core.Models;
using AdaptiveLayer.DecisionEngine.Tracking;

namespace OrderService.Metrics;

/// <summary>
/// Hem Prometheus metriklerini günceller hem de Decision Engine için
/// EMA gecikme ve kayan pencere (sliding window) hata oranını sağlar.
/// </summary>
public sealed class PrometheusMetricCollector : IMetricCollector
{
    private const int WindowSize = 50;
    private readonly EmaLatencyTracker _emaTracker;
    private readonly Dictionary<ProtocolType, Queue<bool>> _recentOutcomes = new()
    {
        [ProtocolType.Rest] = new Queue<bool>(),
        [ProtocolType.Grpc] = new Queue<bool>()
    };
    private readonly object _lock = new();

    public PrometheusMetricCollector(EngineConfiguration config)
    {
        _emaTracker = new EmaLatencyTracker(config.EmaAlpha);
    }

    public void RecordSuccess(ProtocolType protocol, double durationMs, long payloadBytes)
    {
        var label = ToLabel(protocol);
        AdaptiveMetrics.RequestsTotal.WithLabels(label).Inc();
        AdaptiveMetrics.RequestDuration.WithLabels(label).Observe(durationMs);
        AdaptiveMetrics.PayloadSize.WithLabels(label).Observe(payloadBytes);

        _emaTracker.Record(protocol, durationMs);
        RecordOutcome(protocol, isSuccess: true);
    }

    public void RecordError(ProtocolType protocol, double durationMs)
    {
        var label = ToLabel(protocol);
        AdaptiveMetrics.ErrorsTotal.WithLabels(label).Inc();
        AdaptiveMetrics.RequestDuration.WithLabels(label).Observe(durationMs);

        _emaTracker.Record(protocol, durationMs);
        RecordOutcome(protocol, isSuccess: false);
    }

    public double GetLatencyEma(ProtocolType protocol) => _emaTracker.GetEma(protocol);

    public double GetErrorRate(ProtocolType protocol)
    {
        lock (_lock)
        {
            var queue = _recentOutcomes[protocol];
            if (queue.Count == 0)
                return 0.0;

            var errorCount = queue.Count(success => !success);
            return (double)errorCount / queue.Count;
        }
    }

    private void RecordOutcome(ProtocolType protocol, bool isSuccess)
    {
        lock (_lock)
        {
            var queue = _recentOutcomes[protocol];
            if (queue.Count >= WindowSize)
                queue.Dequeue();

            queue.Enqueue(isSuccess);
        }
    }

    private static string ToLabel(ProtocolType protocol) =>
        protocol == ProtocolType.Grpc ? "grpc" : "rest";
}