using MedicineInventory.Application.Interfaces;
using MedicineInventory.Domain.Interfaces;
using MedicineInventory.Infrastructure.Kafka;
using MedicineInventory.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace MedicineInventory.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services)
    {
        services.AddScoped<IMedicineRepository, MedicineRepository>();
        services.AddScoped<ISaleRepository, SaleRepository>();

        services.AddSingleton<IKafkaProducer, KafkaProducer>();
        services.AddHostedService<InventoryConsumer>();
        services.AddHostedService<SalesConsumer>();

        return services;
    }
}