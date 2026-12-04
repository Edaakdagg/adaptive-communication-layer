using AdaptiveLayer.Core;
using AdaptiveLayer.Core.Metrics;
using AdaptiveLayer.Core.Models;
using AdaptiveLayer.DecisionEngine.Guards;
using AdaptiveLayer.DecisionEngine.Scoring;

namespace AdaptiveLayer.DecisionEngine;

/// <summary>
/// Çok kriterli ağırlıklı puanlama, EMA gecikme takibi ve hysteresis koruması kullanan
/// Adaptif Karar Motoru implementasyonu.
/// </summary>
public sealed class AdaptiveDecisionEngine : IDecisionEngine
{
    private readonly IMetricCollector _metricCollector;
    private readonly EngineConfiguration _config;
    private readonly PayloadScorer _payloadScorer;
    private readonly LatencyScorer _latencyScorer;
    private readonly HealthScorer _healthScorer;
    private readonly HysteresisGuard _hysteresisGuard;

    public AdaptiveDecisionEngine(
        IMetricCollector metricCollector,
        EngineConfiguration? config = null)
    {
        _metricCollector = metricCollector;
        _config = config ?? new EngineConfiguration();

        _payloadScorer = new PayloadScorer(_config);
        _latencyScorer = new LatencyScorer();
        _healthScorer = new HealthScorer(_config);
        _hysteresisGuard = new HysteresisGuard(_config);
    }

    public DecisionResult Evaluate(DecisionContext context)
    {
        // 1. Anlık metrikleri topla
        var restEma = _metricCollector.GetLatencyEma(ProtocolType.Rest);
        var grpcEma = _metricCollector.GetLatencyEma(ProtocolType.Grpc);

        var restErrorRate = _metricCollector.GetErrorRate(ProtocolType.Rest);
        var grpcErrorRate = _metricCollector.GetErrorRate(ProtocolType.Grpc);

        // 2. Her iki protokol için 3 kriter üzerinden puan hesapla
        var restEval = EvaluateProtocol(ProtocolType.Rest, context.PayloadSizeBytes, restEma, grpcEma, restErrorRate);
        var grpcEval = EvaluateProtocol(ProtocolType.Grpc, context.PayloadSizeBytes, restEma, grpcEma, grpcErrorRate);

        // 3. Aday protokolü ve skor farkını belirle
        var candidate = grpcEval.TotalScore > restEval.TotalScore
            ? ProtocolType.Grpc
            : ProtocolType.Rest;

        var scoreDiff = Math.Abs(grpcEval.TotalScore - restEval.TotalScore);

        // 4. Mevcut protokol sağlıksız mı kontrolü (acil fallback durumu)
        var currentHealthyCheck = candidate == ProtocolType.Grpc
            ? restEval.HealthScore <= 0
            : grpcEval.HealthScore <= 0;

        // 5. Hysteresis (Anti-Flapping) filtresinden geçir
        var (finalProtocol, hysteresisInfo) = _hysteresisGuard.Apply(
            candidate,
            scoreDiff,
            currentHealthyCheck);

        var selectedEval = finalProtocol == ProtocolType.Grpc ? grpcEval : restEval;
        var reason = BuildReason(finalProtocol, candidate, context.PayloadSizeBytes, restEval, grpcEval, hysteresisInfo);

        return new DecisionResult
        {
            SelectedProtocol = finalProtocol,
            ConfidenceScore = Math.Round(selectedEval.TotalScore, 2),
            Reason = reason,
            RestEvaluation = restEval,
            GrpcEvaluation = grpcEval,
            RestLatencyEmaMs = Math.Round(restEma, 2),
            GrpcLatencyEmaMs = Math.Round(grpcEma, 2),
            Hysteresis = hysteresisInfo,
            Timestamp = DateTimeOffset.UtcNow
        };
    }

    private ProtocolEvaluation EvaluateProtocol(
        ProtocolType protocol,
        long payloadBytes,
        double restEma,
        double grpcEma,
        double errorRate)
    {
        var payloadScore = _payloadScorer.CalculateScore(protocol, payloadBytes);
        var latencyScore = _latencyScorer.CalculateScore(protocol, restEma, grpcEma);
        var healthScore = _healthScorer.CalculateScore(errorRate);

        var totalScore =
            (_config.PayloadWeight * payloadScore) +
            (_config.LatencyWeight * latencyScore) +
            (_config.HealthWeight * healthScore);

        return new ProtocolEvaluation
        {
            PayloadScore = Math.Round(payloadScore, 2),
            LatencyScore = Math.Round(latencyScore, 2),
            HealthScore = Math.Round(healthScore, 2),
            TotalScore = Math.Round(totalScore, 2)
        };
    }

    private static string BuildReason(
        ProtocolType finalProtocol,
        ProtocolType candidate,
        long payloadBytes,
        ProtocolEvaluation restEval,
        ProtocolEvaluation grpcEval,
        HysteresisInfo hysteresis)
    {
        if (finalProtocol != candidate)
        {
            return $"Aday protokol {candidate} yüksek skor aldı ancak anti-flapping (hysteresis) nedeniyle {finalProtocol} korundu " +
                   $"(Fark: {hysteresis.ScoreDifference:F1}, Kalan Cooldown: {hysteresis.CooldownRemainingSeconds:F1}s).";
        }

        if (hysteresis.Switched)
        {
            return $"{hysteresis.PreviousProtocol} -> {finalProtocol} protokol geçişi yapıldı " +
                   $"(Skor: REST {restEval.TotalScore:F1} vs gRPC {grpcEval.TotalScore:F1}, Payload: {payloadBytes} B).";
        }

        return $"{finalProtocol} protokolü seçildi " +
               $"(Skor: REST {restEval.TotalScore:F1} vs gRPC {grpcEval.TotalScore:F1}, Payload: {payloadBytes} B).";
    }
}