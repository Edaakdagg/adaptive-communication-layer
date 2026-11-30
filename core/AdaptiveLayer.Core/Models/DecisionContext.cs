namespace AdaptiveLayer.Core.Models;

/// <summary>
/// Karar motoruna her istek öncesinde iletilen bağlam bilgisi.
/// </summary>
public sealed class DecisionContext
{
    /// <summary>
    /// Gönderilecek isteğin tahmini veya ölçülmüş payload boyutu (byte).
    /// </summary>
    public long PayloadSizeBytes { get; init; }

    /// <summary>
    /// İsteğin hedeflediği operasyon adı (ör. "StockCheck").
    /// </summary>
    public string OperationName { get; init; } = "Default";
}