using AutoMapper;
using MedicineInventory.Application.DTOs;
using MedicineInventory.Application.Interfaces;
using MedicineInventory.Domain.Entities;
using MedicineInventory.Domain.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace MedicineInventory.Application.Services
{
    public class SaleService : ISaleService
    {
        private readonly ISaleRepository _repository;
        private readonly IKafkaProducer _kafkaProducer;
        private readonly IMedicineService _medicineService;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _cache;
        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
        public SaleService(ISaleRepository repository, IKafkaProducer kafkaProducer, IMedicineService medicineService, IMapper mapper, IMemoryCache cache)
        {
            _repository = repository;
            _kafkaProducer = kafkaProducer;
            _medicineService = medicineService;
            _mapper = mapper;
            _cache = cache;
        }

        public async Task RecordSaleAsync(SaleDto saleDto)
        {
            var saleEvent = _mapper.Map<SaleCreatedEvent>(saleDto);
            saleEvent.SaleDate = saleDto.SaleDate == default ? DateTime.UtcNow : saleDto.SaleDate;

            await _kafkaProducer.PublishSaleCreatedAsync(saleEvent);
        }

        public async Task<IEnumerable<SaleDto>> GetAllSalesAsync()
        {
            var cached = await GetOrAddAsync("all_sales", async () =>
            {
                var sales = await _repository.GetAllAsync();
                var mappedSales = _mapper.Map<List<SaleDto>>(sales);

                var medicines = await _medicineService.GetAllAsync();
                var namesById = medicines.ToDictionary(m => m.Id, m => m.FullName);

                foreach (var sale in mappedSales)
                {
                    namesById.TryGetValue(sale.MedicineId, out var name);
                    sale.MedicineName = name ?? string.Empty;
                }

                return mappedSales;
            });

            return cached ?? new List<SaleDto>();
        }

        public Task<SaleDto?> GetSaleByIdAsync(int id) =>
            GetOrAddAsync($"sale_{id}", async () =>
            {
                var sale = await _repository.GetAllByIdAsync(id);
                if (sale == null)
                {
                    return null;
                }

                var mappedSale = _mapper.Map<SaleDto>(sale);
                var medicine = await _medicineService.GetByIdAsync(mappedSale.MedicineId);
                mappedSale.MedicineName = medicine?.FullName ?? string.Empty;
                return mappedSale;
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
    }
}
