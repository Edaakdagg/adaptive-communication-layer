using Prometheus;

namespace OrderService.Metrics;

/// <summary>
/// Adaptif iletişim katmanı için Prometheus metrik tanımları.
/// Tüm metrikler "adaptive_" prefix'i ile başlar — bu sayede
/// Prometheus sorgularında kolayca filtrelenebilir.
/// </summary>
public static class AdaptiveMetrics
{
    // Label: "protocol" → "rest" veya "grpc"
    private static readonly string[] ProtocolLabel = { "protocol" };

    /// <summary>
    /// Toplam başarılı istek sayısı.
    /// Kullanım: adaptive_requests_total{protocol="rest"} 
    /// </summary>
    public static readonly Counter RequestsTotal = Prometheus.Metrics.CreateCounter(
        "adaptive_requests_total",
        "Protokol bazinda toplam istek sayisi",
        new CounterConfiguration { LabelNames = ProtocolLabel }
    );

    /// <summary>
    /// İstek süresinin dağılımı (milisaniye).
    /// Histogram bucket'ları: 1, 5, 10, 25, 50, 100, 250, 500, 1000 ms
    /// Decision Engine bu veriyi EMA hesaplamasında kullanacak.
    /// </summary>
    public static readonly Histogram RequestDuration = Prometheus.Metrics.CreateHistogram(
        "adaptive_request_duration_ms",
        "Istek suresi dagilimi (milisaniye)",
        new HistogramConfiguration
        {
            LabelNames = ProtocolLabel,
                        Buckets = new double[] { 64, 128, 256, 512, 1024, 4096, 16384, 65536 }
        }
    );

    /// <summary>
    /// Yanıt payload boyutunun dağılımı (byte).
    /// Protobuf vs JSON boyut farkını gerçek zamanlı izlemek için.
    /// </summary>
    public static readonly Histogram PayloadSize = Prometheus.Metrics.CreateHistogram(
        "adaptive_payload_size_bytes",
        "Yanit payload boyutu dagilimi (byte)",
        new HistogramConfiguration
        {
            LabelNames = ProtocolLabel,
            Buckets = new double[] { 64, 128, 256, 512, 1024, 4096, 16384, 65536 }
        }
    );

    /// <summary>
    /// Toplam hata sayısı.
    /// Circuit Breaker kararlarında kullanılacak.
    /// </summary>
    public static readonly Counter ErrorsTotal = Prometheus.Metrics.CreateCounter(
        "adaptive_request_errors_total",
        "Protokol bazinda toplam hata sayisi",
        new CounterConfiguration { LabelNames = ProtocolLabel }
    );
}