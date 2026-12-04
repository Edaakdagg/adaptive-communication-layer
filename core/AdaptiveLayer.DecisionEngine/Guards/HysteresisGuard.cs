using AdaptiveLayer.Core.Models;

namespace AdaptiveLayer.DecisionEngine.Guards;

/// <summary>
/// Skorların birbirine çok yakın olduğu durumlarda sürekli protokol değişimini (flapping) engeller.
/// </summary>
public sealed class HysteresisGuard
{
    private readonly EngineConfiguration _config;
    private readonly object _lock = new();

    private ProtocolType _currentProtocol = ProtocolType.Rest;
    private DateTimeOffset _lastSwitchTime = DateTimeOffset.MinValue;

    public HysteresisGuard(EngineConfiguration config)
    {
        _config = config;
    }

    /// <summary>
    /// Aday protokole geçilip geçilmeyeceğine karar verir ve HysteresisInfo döner.
    /// </summary>
    public (ProtocolType FinalProtocol, HysteresisInfo Info) Apply(
        ProtocolType candidateProtocol,
        double scoreDifference,
        bool isCurrentProtocolUnhealthy = false)
    {
        lock (_lock)
        {
            var previous = _currentProtocol;

            // Aday zaten aktif olan protokolse geçiş gerekmez
            if (candidateProtocol == _currentProtocol)
            {
                return (_currentProtocol, new HysteresisInfo
                {
                    PreviousProtocol = previous,
                    Switched = false,
                    ScoreDifference = Math.Round(scoreDifference, 2),
                    CooldownRemainingSeconds = GetRemainingCooldownSeconds()
                });
            }

            var remainingCooldown = GetRemainingCooldownSeconds();
            var hasEnoughScoreGap = scoreDifference >= _config.MinScoreDifferenceToSwitch;
            var cooldownExpired = remainingCooldown <= 0;

            // Geçiş koşulu: (Fark >= 10 ve Cooldown dolmuş) VEYA (Mevcut protokol sağlıksız)
            if ((hasEnoughScoreGap && cooldownExpired) || isCurrentProtocolUnhealthy)
            {
                _currentProtocol = candidateProtocol;
                _lastSwitchTime = DateTimeOffset.UtcNow;

                return (_currentProtocol, new HysteresisInfo
                {
                    PreviousProtocol = previous,
                    Switched = true,
                    ScoreDifference = Math.Round(scoreDifference, 2),
                    CooldownRemainingSeconds = _config.CooldownSeconds
                });
            }

            // Koşullar sağlanmadıysa mevcut protokolde kal (Anti-Flapping devrede)
            return (_currentProtocol, new HysteresisInfo
            {
                PreviousProtocol = previous,
                Switched = false,
                ScoreDifference = Math.Round(scoreDifference, 2),
                CooldownRemainingSeconds = Math.Round(remainingCooldown, 2)
            });
        }
    }

    private double GetRemainingCooldownSeconds()
    {
        if (_lastSwitchTime == DateTimeOffset.MinValue)
            return 0;

        var elapsed = (DateTimeOffset.UtcNow - _lastSwitchTime).TotalSeconds;
        var remaining = _config.CooldownSeconds - elapsed;
        return remaining > 0 ? remaining : 0;
    }
}