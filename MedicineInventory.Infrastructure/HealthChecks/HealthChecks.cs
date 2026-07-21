using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MedicineInventory.Infrastructure.HealthChecks;

public class KafkaHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;

    public KafkaHealthCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var config = new AdminClientConfig
            {
                BootstrapServers = _configuration["Kafka:BootstrapServers"]
            };

            using var adminClient = new AdminClientBuilder(config).Build();

            var metadata = adminClient.GetMetadata(TimeSpan.FromSeconds(5));

            if (metadata.Brokers.Count > 0)
            {
                return HealthCheckResult.Healthy(
                    $"Kafka is running. Brokers: {metadata.Brokers.Count}");
            }

            return HealthCheckResult.Unhealthy("No Kafka brokers found.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Kafka is unavailable.",
                ex);
        }
    }
}