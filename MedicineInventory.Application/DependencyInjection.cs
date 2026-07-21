using MedicineInventory.Application.Interfaces;
using MedicineInventory.Application.Services;
using Microsoft.Extensions.DependencyInjection;


namespace MedicineInventory.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            services.AddAutoMapper(cfg => cfg.AddMaps(typeof(DependencyInjection).Assembly));

            services.AddScoped<IMedicineService, MedicineService>();
            services.AddScoped<ISaleService, SaleService>();

            return services;
        }
    }
}
