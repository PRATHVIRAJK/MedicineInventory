using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MedicineInventory.Domain.Entities;
using MedicineInventory.Domain.Interfaces;

namespace MedicineInventory.Infrastructure.Kafka;

public class SalesConsumer : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SalesConsumer> _logger;
    private readonly IServiceProvider _scopeFactory;
    private readonly IMemoryCache _cache;

    public SalesConsumer(
        IConfiguration configuration,
        ILogger<SalesConsumer> logger,
        IServiceProvider scopeFactory,
        IMemoryCache cache)
    {
        _configuration = configuration;
        _logger = logger;
        _scopeFactory = scopeFactory;
        _cache = cache;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _configuration["Kafka:BootstrapServers"],
            GroupId = "sales-group",
            AutoOffsetReset = AutoOffsetReset.Earliest
        };

        using var consumer = new ConsumerBuilder<Ignore, string>(config).Build();

        consumer.Subscribe("sales-created");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = consumer.Consume(stoppingToken);

                var saleEvent = JsonSerializer.Deserialize<SaleCreatedEvent>(
                    result.Message.Value);

                if (saleEvent != null)
                {
                    using var scope = _scopeFactory.CreateScope();
                    var saleRepo = scope.ServiceProvider.GetRequiredService<ISaleRepository>();
                    await SaveSaleAsync(saleRepo, saleEvent);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process a sales-created message in {Consumer}", nameof(SalesConsumer));
            }
        }

        consumer.Close();
    }

    private async Task SaveSaleAsync(ISaleRepository saleRepo, SaleCreatedEvent saleEvent)
    {
        var sale = new Sales
        {
            MedicineId = saleEvent.MedicineId,
            QuantitySold = saleEvent.QuantitySold,
            UnitPrice = saleEvent.UnitPrice,
            TotalAmount = saleEvent.QuantitySold * saleEvent.UnitPrice,
            SaleDate = saleEvent.SaleDate
        };

        await saleRepo.AddAsync(sale);

        _cache.Remove("all_sales");
    }
}