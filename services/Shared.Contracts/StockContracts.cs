namespace Shared.Contracts;

// İstemcinin tekli göndereceği istek modeli
public record StockCheckRequest(int ProductId, int Quantity);

// Hedef servisin döneceği tekli yanıt modeli
public record StockCheckResponse(int ProductId, bool IsAvailable, int RemainingStock, string Message);

// YENİ: Toplu (Batch) ürün yanıt modeli (REST / JSON için)
public record StockBatchResponse(List<StockCheckResponse> Items);