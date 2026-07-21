using MedicineInventory.Domain.Entities;
using MedicineInventory.Domain.Interfaces;
using MedicineInventory.Infrastructure.Persistence;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace MedicineInventory.Infrastructure.Repositories
{
    public class SaleRepository : ISaleRepository
    {
        private readonly string filePath;

        public SaleRepository(IHostEnvironment env)
        {
            filePath = AppDataPathProvider.Resolve(env, DataFile.Sales);
        }
        public async Task AddAsync(Sales sale)
        {
            var sales = await GetAllAsync();

            sale.Id = sales.Any() ? sales.Max(x => x.Id) + 1 : 1;

            sales.Add(sale);

            var json = JsonSerializer.Serialize(
                sales,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            await File.WriteAllTextAsync(filePath, json);
        }

        public async Task<List<Sales>> GetAllAsync()
        {
            if (!File.Exists(filePath))
                return new List<Sales>();

            var json = await File.ReadAllTextAsync(filePath);

            return JsonSerializer.Deserialize<List<Sales>>(json)
                   ?? new List<Sales>();
        }
        public async Task<Sales?> GetAllByIdAsync(int id)
        {
            var json = await File.ReadAllTextAsync(filePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }
            return JsonSerializer.Deserialize<List<Sales>>(json)?.FirstOrDefault(m => m.Id == id);
        }
    }
}
