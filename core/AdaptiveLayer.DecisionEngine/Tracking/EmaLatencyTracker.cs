using AdaptiveLayer.Core.Models;

namespace AdaptiveLayer.DecisionEngine.Tracking;

/// <summary>
/// Protokol bazlı gecikme değerlerini Üstel Hareketli Ortalama (EMA) ile izler.
/// Anlık ağ sıçramalarını (spike) filtreleyerek kararlı bir gecikme trendi üretir.
/// </summary>
public sealed class EmaLatencyTracker
{
    private readonly double _alpha;
    private readonly Dictionary<ProtocolType, double> _emaValues = new();
    private readonly object _lock = new();

    public EmaLatencyTracker(double alpha = 0.30)
    {
        if (alpha <= 0 || alpha > 1)
            throw new ArgumentOutOfRangeException(nameof(alpha), "Alpha değeri 0 ile 1 arasında olmalıdır.");

        _alpha = alpha;
    }

    /// <summary>
    /// Yeni bir gecikme ölçümünü kaydeder ve güncellenmiş EMA değerini döndürür.
    /// </summary>
    public double Record(ProtocolType protocol, double latencyMs)
    {
        if (latencyMs < 0) latencyMs = 0;

        lock (_lock)
        {
            if (!_emaValues.TryGetValue(protocol, out var currentEma))
            {
                // İlk ölçüm doğrudan başlangıç EMA değeri olur
                _emaValues[protocol] = latencyMs;
                return latencyMs;
            }

            // EMA_yeni = alpha * yeni_değer + (1 - alpha) * EMA_eski
            var updatedEma = (_alpha * latencyMs) + ((1.0 - _alpha) * currentEma);
            _emaValues[protocol] = updatedEma;
            return updatedEma;
        }
    }

    /// <summary>
    /// İlgili protokolün güncel EMA gecikme değerini (ms) döndürür.
    /// Henüz ölçüm yoksa 0 döner.
    /// </summary>
    public double GetEma(ProtocolType protocol)
    {
        lock (_lock)
        {
            return _emaValues.TryGetValue(protocol, out var ema) ? ema : 0.0;
        }
    }

    /// <summary>
    /// İlgili protokol için en az bir ölçüm yapılıp yapılmadığını kontrol eder.
    /// </summary>
    public bool HasData(ProtocolType protocol)
    {
        lock (_lock)
        {
            return _emaValues.ContainsKey(protocol);
        }
    }
}