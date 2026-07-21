using Confluent.Kafka;
using MedicineInventory.Application.Interfaces;
using MedicineInventory.Domain.Entities;
using MedicineInventory.Domain.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace MedicineInventory.Infrastructure.Kafka;

public class InventoryConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<InventoryConsumer> _logger;
    private readonly IMemoryCache _cache;

    public InventoryConsumer(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<InventoryConsumer> logger,
        IMemoryCache cache)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
        _cache = cache;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _configuration["Kafka:BootstrapServers"],
            GroupId = "inventory-group",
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
                    var medicineRepository = scope.ServiceProvider.GetRequiredService<IMedicineRepository>();
                    await UpdateInventoryAsync(medicineRepository, saleEvent);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process a sales-created message in {Consumer}", nameof(InventoryConsumer));
            }
        }

        consumer.Close();
    }

    private async Task UpdateInventoryAsync(IMedicineRepository medicineRepository, SaleCreatedEvent saleEvent)
    {
        var medicine = await medicineRepository.GetByIdAsync(
            saleEvent.MedicineId);

        if (medicine == null)
        {
            _logger.LogWarning("Medicine {MedicineId} not found while applying a sale event", saleEvent.MedicineId);
            return;
        }

        if (medicine.Quantity < saleEvent.QuantitySold)
        {
            _logger.LogWarning(
                "Insufficient stock for medicine {MedicineId}: have {Have}, need {Need}",
                saleEvent.MedicineId, medicine.Quantity, saleEvent.QuantitySold);
            return;
        }

        medicine.Quantity -= saleEvent.QuantitySold;

        await medicineRepository.UpdateAsync(medicine);

        _cache.Remove("all_medicines");
        _cache.Remove($"medicine_{medicine.Id}");
    }
}