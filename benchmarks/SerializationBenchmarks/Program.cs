using System.Text.Json;
using BenchmarkDotNet.Running;
using Google.Protobuf;
using SerializationBenchmarks;
using Shared.Contracts.Grpc;

Console.WriteLine("======================================================================");
Console.WriteLine("   ADAPTIVE COMMUNICATION LAYER - SERİLEŞTİRME & BOYUT BENCHMARK'I");
Console.WriteLine("======================================================================\n");

// 1. Önce Ağ Boyutu (Payload Byte Size) Analizini Ekrana Basalım
int[] testCounts = { 1, 100, 1000 };

Console.WriteLine("--- AĞDA TAŞINAN VERİ BOYUTU (PAYLOAD SIZE) KARŞILAŞTIRMASI ---");
Console.WriteLine(string.Format("{0,-12} | {1,-15} | {2,-15} | {3,-15}", "Öğe Sayısı", "JSON (Byte)", "Protobuf (Byte)", "Tasarruf Oranı"));
Console.WriteLine(new string('-', 68));

foreach (var count in testCounts)
{
    var pocoList = new List<StockItemPoco>(count);
    var protoBatch = new StockBatchResponse();

    for (int i = 0; i < count; i++)
    {
        pocoList.Add(new StockItemPoco(1000 + i, i % 2 == 0, (i * 7) % 150, "Stok durumu doğrulandı (Benchmark verisi)."));
        protoBatch.Items.Add(new StockGrpcResponse
        {
            ProductId = 1000 + i,
            IsAvailable = i % 2 == 0,
            RemainingStock = (i * 7) % 150,
            Message = "Stok durumu doğrulandı (Benchmark verisi)."
        });
    }

    var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(new StockBatchPoco(pocoList));
    var protoBytes = protoBatch.ToByteArray();

    double savings = (1.0 - ((double)protoBytes.Length / jsonBytes.Length)) * 100.0;

    Console.WriteLine(string.Format("{0,-12} | {1,-15:N0} | {2,-15:N0} | %{3,-13:F2}", count, jsonBytes.Length, protoBytes.Length, savings));
}

Console.WriteLine(new string('-', 68));
Console.WriteLine("\nCPU ve Bellek Benchmark'ı Başlatılıyor... (Lütfen bekleyiniz)\n");

// 2. BenchmarkDotNet Ölçümünü Başlat
BenchmarkRunner.Run<SerializationBenchmark>();