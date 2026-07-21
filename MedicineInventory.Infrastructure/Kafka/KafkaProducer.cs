using Confluent.Kafka;
using MedicineInventory.Domain.Entities;
using MedicineInventory.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace MedicineInventory.Infrastructure.Kafka;

public class KafkaProducer : IKafkaProducer, IDisposable
{
    private readonly IProducer<Null, string> _producer;
    private const string Topic = "sales-created";

    public KafkaProducer(IConfiguration configuration)
    {
        var config = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"]
        };

        _producer = new ProducerBuilder<Null, string>(config).Build();
    }

    public async Task PublishSaleCreatedAsync(SaleCreatedEvent saleEvent)
    {
        var message = JsonSerializer.Serialize(saleEvent);

        await _producer.ProduceAsync(
            Topic,
            new Message<Null, string>
            {
                Value = message
            });

        _producer.Flush(TimeSpan.FromSeconds(5));
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}