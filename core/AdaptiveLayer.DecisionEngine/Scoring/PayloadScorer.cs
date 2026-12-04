using AdaptiveLayer.Core.Models;

namespace AdaptiveLayer.DecisionEngine.Scoring;

/// <summary>
/// İstek boyutuna (payload) göre protokollerin verimlilik puanını (0-100) hesaplar.
/// Küçük ve büyük eşikler arasında lineer interpolasyon ile yumuşak geçiş sağlar.
/// </summary>
public sealed class PayloadScorer
{
    private readonly EngineConfiguration _config;

    public PayloadScorer(EngineConfiguration config)
    {
        _config = config;
    }

    public double CalculateScore(ProtocolType protocol, long payloadSizeBytes)
    {
        var small = _config.SmallPayloadThresholdBytes;
        var large = _config.LargePayloadThresholdBytes;

        // Küçük yük bölgesi: REST bağlantı havuzu daha hızlı
        if (payloadSizeBytes <= small)
            return protocol == ProtocolType.Rest ? 85.0 : 45.0;

        // Büyük yük bölgesi: Protobuf bant genişliği ve GC avantajı baskın
        if (payloadSizeBytes >= large)
            return protocol == ProtocolType.Grpc ? 95.0 : 30.0;

        // Ara bölge (1 KB - 10 KB): Lineer interpolasyon (0.0 -> 1.0)
        var ratio = (double)(payloadSizeBytes - small) / (large - small);

        return protocol == ProtocolType.Rest
            ? 85.0 - (ratio * (85.0 - 30.0))   // 85 -> 30'a kademeli düşüş
            : 45.0 + (ratio * (95.0 - 45.0));  // 45 -> 95'e kademeli yükseliş
    }
}