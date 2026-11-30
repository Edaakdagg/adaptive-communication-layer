namespace AdaptiveLayer.Core.Models;

/// <summary>
/// Tek bir protokolün 3 kriter üzerinden aldığı puan dökümü.
/// </summary>
public sealed class ProtocolEvaluation
{
    public double PayloadScore { get; init; }
    public double LatencyScore { get; init; }
    public double HealthScore { get; init; }
    public double TotalScore { get; init; }
}

/// <summary>
/// Anti-flapping (Hysteresis) mekanizmasının karar üzerindeki etkisi.
/// </summary>
public sealed class HysteresisInfo
{
    public ProtocolType PreviousProtocol { get; init; }
    public bool Switched { get; init; }
    public double ScoreDifference { get; init; }
    public double CooldownRemainingSeconds { get; init; }
}

/// <summary>
/// Karar motorunun ürettiği açıklanabilir sonuç nesnesi.
/// </summary>
public sealed class DecisionResult
{
    public ProtocolType SelectedProtocol { get; init; }
    public double ConfidenceScore { get; init; }
    public string Reason { get; init; } = string.Empty;

    public ProtocolEvaluation RestEvaluation { get; init; } = new();
    public ProtocolEvaluation GrpcEvaluation { get; init; } = new();

    public double RestLatencyEmaMs { get; init; }
    public double GrpcLatencyEmaMs { get; init; }

    public HysteresisInfo Hysteresis { get; init; } = new();
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}