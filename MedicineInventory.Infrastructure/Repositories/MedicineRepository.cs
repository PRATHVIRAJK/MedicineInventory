using MedicineInventory.Application.Interfaces;
using MedicineInventory.Domain.Entities;
using MedicineInventory.Domain.Exceptions;
using MedicineInventory.Infrastructure.Persistence;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace MedicineInventory.Infrastructure.Repositories
{
    public class MedicineRepository : IMedicineRepository
    {
        private readonly string path;

        public MedicineRepository(IHostEnvironment env)
        {
            path = AppDataPathProvider.Resolve(env, DataFile.Medicines);
        }

        public async Task<List<Medicine>> GetAllAsync()
        {
            if(!File.Exists(path))
            {
                return new List<Medicine>();
            }

            var json = await File.ReadAllTextAsync(path);

          
            if (string.IsNullOrWhiteSpace(json))
            {
               
                try
                {
                    await File.WriteAllTextAsync(path, "[]");
                }
                catch
                {
                }

                return new List<Medicine>();
            }

            try
            {
                var medicines = JsonSerializer.Deserialize<List<Medicine>>(json) ?? new List<Medicine>();
                return medicines;
            }
            catch (JsonException)
            {         
                return new List<Medicine>();
            }
        }


        public async Task AddAsync(Medicine medicine)
        {
            var medicines =await GetAllAsync();
            medicine.Id = medicines.Any() ? medicines.Max(m => m.Id) + 1 : 1;
            medicines.Add(medicine);

            var json = JsonSerializer.Serialize(
            medicines,
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

            await File.WriteAllTextAsync(path, json);
        }

        public async Task DeleteAsync(int id)
        {
            var medicines = await GetAllAsync();
            var existing = medicines.FirstOrDefault(x => x.Id == id);

            if (existing == null)
            {
                throw new NotFoundException(nameof(Medicine), id);
            }

            medicines.Remove(existing);

            var json = JsonSerializer.Serialize(
                medicines,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            await File.WriteAllTextAsync(path, json);
        }

     
        public async Task<Medicine?> GetByIdAsync(int id)
        {
            var json = await File.ReadAllTextAsync(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }
            return JsonSerializer.Deserialize<List<Medicine>>(json)?.FirstOrDefault(m => m.Id == id);

        }

        public async Task UpdateAsync(Medicine medicine)
        {
            var medicines = await GetAllAsync();

            var index = medicines.FindIndex(x => x.Id == medicine.Id);

            if (index == -1)
            {
                throw new NotFoundException(nameof(Medicine), medicine.Id);
            }

            medicines[index] = medicine;

            var json = JsonSerializer.Serialize(
                medicines,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            await File.WriteAllTextAsync(path, json);
        }
    }
}
