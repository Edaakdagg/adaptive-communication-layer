using AdaptiveLayer.Core.Models;

namespace AdaptiveLayer.DecisionEngine.Scoring;

/// <summary>
/// Protokolün hata oranına göre sağlık puanını (0-100) hesaplar.
/// </summary>
public sealed class HealthScorer
{
    private readonly EngineConfiguration _config;

    public HealthScorer(EngineConfiguration config)
    {
        _config = config;
    }

    public double CalculateScore(double errorRate)
    {
        if (errorRate <= 0)
            return 100.0;

        if (errorRate >= _config.MaxErrorRate)
            return 0.0;

        // Hata oranı 0 -> %5 arasına yaklaştıkça puan 100 -> 0'a lineer düşer
        var healthRatio = 1.0 - (errorRate / _config.MaxErrorRate);
        return Math.Clamp(healthRatio * 100.0, 0.0, 100.0);
    }
}