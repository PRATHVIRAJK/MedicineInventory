using AutoMapper;
using MedicineInventory.Application.DTOs;
using MedicineInventory.Application.Interfaces;
using MedicineInventory.Domain.Entities;
using MedicineInventory.Domain.Exceptions;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace MedicineInventory.Application.Services
{
  
    public class MedicineService: IMedicineService
    {
        private readonly IMedicineRepository _repository;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _cache;
        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
        public MedicineService(IMedicineRepository repository, IMapper mapper, IMemoryCache cache)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        }

        public async Task<List<MedicineDto>> GetAllAsync()
        {
            var cached = await GetOrAddAsync("all_medicines", async () =>
            {
                var result = await _repository.GetAllAsync();
                return _mapper.Map<List<MedicineDto>>(result) ?? new List<MedicineDto>();
            });

            return cached ?? new List<MedicineDto>();
        }

        public Task<MedicineDto?> GetByIdAsync(int id) =>
            GetOrAddAsync($"medicine_{id}", async () =>
            {
                var result = await _repository.GetByIdAsync(id);
                return result == null ? null : _mapper.Map<MedicineDto>(result);
            });

        private async Task<T?> GetOrAddAsync<T>(string key, Func<Task<T?>> factory) where T : class
        {
            if (_cache.TryGetValue(key, out T? cached) && cached != null)
            {
                return cached;
            }

            await _lock.WaitAsync();
            try
            {
                if (_cache.TryGetValue(key, out cached) && cached != null)
                {
                    return cached;
                }

                var value = await factory();
                if (value != null)
                {
                    _cache.Set(key, value, TimeSpan.FromMinutes(5));
                }

                return value;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task AddAsync(MedicineDto dto)
        {
            var medicine = _mapper.Map<Medicine>(dto);
            await _repository.AddAsync(medicine);
            _cache.Remove("all_medicines");
        }

        public async Task UpdateAsync(MedicineDto medicine, int id)
        {
            var entity = await _repository.GetByIdAsync(id);

            if (entity == null)
            {
                throw new NotFoundException(nameof(Medicine), id);
            }

            _mapper.Map(medicine, entity);
            await _repository.UpdateAsync(entity);
            _cache.Remove("all_medicines");
            _cache.Remove($"medicine_{id}");
        }

        public async Task DeleteAsync(int id)
        {
            var medicine = await _repository.GetByIdAsync(id);

            if (medicine == null)
                throw new Exception("Medicine not found");

            await _repository.DeleteAsync(id);
            _cache.Remove("all_medicines");
            _cache.Remove($"medicine_{id}");
        }
      
    }
}
