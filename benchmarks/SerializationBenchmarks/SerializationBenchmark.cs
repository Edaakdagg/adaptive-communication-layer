using System.Text.Json;
using BenchmarkDotNet.Attributes;
using Google.Protobuf;
using Shared.Contracts.Grpc;

namespace SerializationBenchmarks;

public record StockItemPoco(int ProductId, bool IsAvailable, int RemainingStock, string Message);
public record StockBatchPoco(List<StockItemPoco> Items);

[MemoryDiagnoser]
public class SerializationBenchmark
{
    // BenchmarkDotNet bu 3 boyutu otomatik olarak sırayla test edecek:
    [Params(1, 100, 1000)]
    public int ItemCount { get; set; }

    private StockBatchPoco _jsonBatch = null!;
    private StockBatchResponse _protoBatch = null!;

    private byte[] _jsonSerializedBytes = null!;
    private byte[] _protoSerializedBytes = null!;

    [GlobalSetup]
    public void Setup()
    {
        var pocoList = new List<StockItemPoco>();
        _protoBatch = new StockBatchResponse();

        for (int i = 0; i < ItemCount; i++)
        {
            int pId = 1000 + i;
            bool available = (i % 2 == 0);
            int stock = (i * 7) % 150;
            string msg = "Stok durumu doğrulandı (Benchmark verisi).";

            pocoList.Add(new StockItemPoco(pId, available, stock, msg));

            _protoBatch.Items.Add(new StockGrpcResponse
            {
                ProductId = pId,
                IsAvailable = available,
                RemainingStock = stock,
                Message = msg
            });
        }

        _jsonBatch = new StockBatchPoco(pocoList);

        // Deserileştirme testleri için önceden serileştirilmiş byte dizileri
        _jsonSerializedBytes = JsonSerializer.SerializeToUtf8Bytes(_jsonBatch);
        _protoSerializedBytes = _protoBatch.ToByteArray();
    }

    // ==========================================
    // 1. SERİLEŞTİRME (Encode) TESTLERİ
    // ==========================================

    [Benchmark(Baseline = true)]
    public byte[] Json_Serialize()
    {
        return JsonSerializer.SerializeToUtf8Bytes(_jsonBatch);
    }

    [Benchmark]
    public byte[] Protobuf_Serialize()
    {
        return _protoBatch.ToByteArray();
    }

    // ==========================================
    // 2. DESERİLEŞTİRME (Decode) TESTLERİ
    // ==========================================

    [Benchmark]
    public StockBatchPoco? Json_Deserialize()
    {
        return JsonSerializer.Deserialize<StockBatchPoco>(_jsonSerializedBytes);
    }

    [Benchmark]
    public StockBatchResponse Protobuf_Deserialize()
    {
        return StockBatchResponse.Parser.ParseFrom(_protoSerializedBytes);
    }
}