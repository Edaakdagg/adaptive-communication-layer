using AdaptiveLayer.Core.Models;

namespace AdaptiveLayer.DecisionEngine.Scoring;

/// <summary>
/// Protokollerin güncel EMA gecikme değerlerini karşılaştırarak 0-100 arası puan verir.
/// </summary>
public sealed class LatencyScorer
{
    /// <summary>
    /// İki protokolün EMA gecikmelerine göre hedef protokolün göreceli hız puanını hesaplar.
    /// </summary>
    public double CalculateScore(ProtocolType targetProtocol, double restEmaMs, double grpcEmaMs)
    {
        // Henüz her iki protokol için de ölçüm yoksa başlangıç için nötr-pozitif puan ver
        if (restEmaMs <= 0 || grpcEmaMs <= 0)
            return 70.0;

        var totalEma = restEmaMs + grpcEmaMs;
        var targetEma = targetProtocol == ProtocolType.Rest ? restEmaMs : grpcEmaMs;

        // Gecikme payı ne kadar küçükse, hız puanı o kadar yüksek olur
        var score = (1.0 - (targetEma / totalEma)) * 100.0;
        return Math.Clamp(score, 0.0, 100.0);
    }
}