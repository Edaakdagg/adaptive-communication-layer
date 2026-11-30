using AdaptiveLayer.Core.Models;

namespace AdaptiveLayer.Core.Metrics;

/// <summary>
/// Karar motorunun ihtiyaç duyduğu anlık protokol metriklerini sağlar ve kaydeder.
/// </summary>
public interface IMetricCollector
{
    void RecordSuccess(ProtocolType protocol, double durationMs, long payloadBytes);
    void RecordError(ProtocolType protocol, double durationMs);

    double GetLatencyEma(ProtocolType protocol);
    double GetErrorRate(ProtocolType protocol);
}