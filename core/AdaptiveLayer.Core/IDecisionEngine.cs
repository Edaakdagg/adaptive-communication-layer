using AdaptiveLayer.Core.Models;

namespace AdaptiveLayer.Core;

/// <summary>
/// Adaptif protokol seçim motorunun ana arayüzü.
/// </summary>
public interface IDecisionEngine
{
    DecisionResult Evaluate(DecisionContext context);
}