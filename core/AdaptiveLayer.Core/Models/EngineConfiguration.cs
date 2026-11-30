namespace AdaptiveLayer.Core.Models;

/// <summary>
/// Adaptif Karar Motoru için ayarlanabilir ağırlık ve eşik değerleri.
/// </summary>
public sealed class EngineConfiguration
{
    // Ağırlıklı puanlama katsayıları (Toplamı 1.0 olmalı)
    public double PayloadWeight { get; set; } = 0.35;
    public double LatencyWeight { get; set; } = 0.40;
    public double HealthWeight { get; set; } = 0.25;

    // EMA (Üstel Hareketli Ortalama) düzeltme katsayısı (0 < Alpha <= 1)
    public double EmaAlpha { get; set; } = 0.30;

    // Payload eşik değerleri (byte)
    public long SmallPayloadThresholdBytes { get; set; } = 1024;   // 1 KB altı: REST avantajlı
    public long LargePayloadThresholdBytes { get; set; } = 10240;  // 10 KB üstü: gRPC avantajlı

    // Sağlık eşiği (maksimum kabul edilebilir hata oranı)
    public double MaxErrorRate { get; set; } = 0.05; // %5

    // Hysteresis (Anti-Flapping) ayarları
    public double MinScoreDifferenceToSwitch { get; set; } = 10.0;
    public int CooldownSeconds { get; set; } = 10;
}