using Confluent.Kafka;
using MedicineInventory.Domain.Entities;
using MedicineInventory.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;
using System.Text.Json;

namespace MedicineInventory.Infrastructure.Kafka;

public class KafkaProducer : IKafkaProducer, IDisposable
{
    private readonly IProducer<Null, string> _producer;
    private readonly ResiliencePipeline _resiliencePipeline;
    private const string Topic = "sales-created";

    public KafkaProducer(IConfiguration configuration)
    {
        var config = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"],
            MessageTimeoutMs = 8000
        };

        _producer = new ProducerBuilder<Null, string>(config).Build();

        _resiliencePipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                BackoffType = DelayBackoffType.Exponential,
                Delay = TimeSpan.FromSeconds(1),
                ShouldHandle = new PredicateBuilder().Handle<KafkaException>().Handle<TimeoutRejectedException>()
            })
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5,
                SamplingDuration = TimeSpan.FromSeconds(30),
                MinimumThroughput = 5,
                BreakDuration = TimeSpan.FromSeconds(30),
                ShouldHandle = new PredicateBuilder().Handle<KafkaException>().Handle<TimeoutRejectedException>()
            })
            .AddTimeout(TimeSpan.FromSeconds(10))
            .Build();
    }

    public async Task PublishSaleCreatedAsync(SaleCreatedEvent saleEvent)
    {
        var message = JsonSerializer.Serialize(saleEvent);

        await _resiliencePipeline.ExecuteAsync(async cancellationToken =>
        {
            await _producer.ProduceAsync(
                Topic,
                new Message<Null, string> { Value = message },
                cancellationToken);
        });
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}