using MedicineInventory.Application.DTOs;
using MedicineInventory.Application.Interfaces;
using MedicineInventory.Application.Services;
using MedicineInventory.Domain.Entities;
using MedicineInventory.Domain.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace MedicineInventory.Tests.Services
{
    public class SaleServiceTests
    {
        private static SaleService CreateService(
            Mock<ISaleRepository> repository,
            Mock<IKafkaProducer> kafkaProducer,
            Mock<IMedicineService> medicineService,
            IMemoryCache? cache = null)
        {
            return new SaleService(
                repository.Object,
                kafkaProducer.Object,
                medicineService.Object,
                TestMapper.Create(),
                cache ?? new MemoryCache(new MemoryCacheOptions()));
        }

        [Fact]
        public async Task RecordSaleAsync_PublishesMappedEvent()
        {
            var repository = new Mock<ISaleRepository>();
            var kafkaProducer = new Mock<IKafkaProducer>();
            var medicineService = new Mock<IMedicineService>();

            SaleCreatedEvent? published = null;
            kafkaProducer.Setup(k => k.PublishSaleCreatedAsync(It.IsAny<SaleCreatedEvent>()))
                .Callback<SaleCreatedEvent>(e => published = e)
                .Returns(Task.CompletedTask);

            var service = CreateService(repository, kafkaProducer, medicineService);
            var saleDate = new DateTime(2026, 1, 1);

            await service.RecordSaleAsync(new SaleDto
            {
                MedicineId = 7,
                QuantitySold = 3,
                UnitPrice = 12.5m,
                SaleDate = saleDate,
            });

            kafkaProducer.Verify(k => k.PublishSaleCreatedAsync(It.IsAny<SaleCreatedEvent>()), Times.Once);
            Assert.Equal(7, published?.MedicineId);
            Assert.Equal(3, published?.QuantitySold);
            Assert.Equal(12.5m, published?.UnitPrice);
            Assert.Equal(saleDate, published?.SaleDate);
        }

        [Fact]
        public async Task RecordSaleAsync_DefaultsSaleDateToUtcNow_WhenNotProvided()
        {
            var repository = new Mock<ISaleRepository>();
            var kafkaProducer = new Mock<IKafkaProducer>();
            var medicineService = new Mock<IMedicineService>();

            SaleCreatedEvent? published = null;
            kafkaProducer.Setup(k => k.PublishSaleCreatedAsync(It.IsAny<SaleCreatedEvent>()))
                .Callback<SaleCreatedEvent>(e => published = e)
                .Returns(Task.CompletedTask);

            var service = CreateService(repository, kafkaProducer, medicineService);
            var before = DateTime.UtcNow;

            await service.RecordSaleAsync(new SaleDto { MedicineId = 1, QuantitySold = 1, UnitPrice = 1m });

            var after = DateTime.UtcNow;
            Assert.InRange(published!.SaleDate, before.AddSeconds(-1), after.AddSeconds(1));
        }

        [Fact]
        public async Task GetAllSalesAsync_PopulatesMedicineNameFromMedicineService()
        {
            var repository = new Mock<ISaleRepository>();
            repository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Sales>
            {
                new() { Id = 1, MedicineId = 10, QuantitySold = 2, UnitPrice = 5m, TotalAmount = 10m }
            });

            var kafkaProducer = new Mock<IKafkaProducer>();
            var medicineService = new Mock<IMedicineService>();
            medicineService.Setup(m => m.GetAllAsync()).ReturnsAsync(new List<MedicineDto>
            {
                new() { Id = 10, FullName = "Amoxicillin" }
            });

            var service = CreateService(repository, kafkaProducer, medicineService);

            var result = (await service.GetAllSalesAsync()).ToList();

            Assert.Single(result);
            Assert.Equal("Amoxicillin", result[0].MedicineName);
        }

        [Fact]
        public async Task GetAllSalesAsync_LeavesMedicineNameEmpty_WhenMedicineNotFound()
        {
            var repository = new Mock<ISaleRepository>();
            repository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Sales>
            {
                new() { Id = 1, MedicineId = 999 }
            });

            var kafkaProducer = new Mock<IKafkaProducer>();
            var medicineService = new Mock<IMedicineService>();
            medicineService.Setup(m => m.GetAllAsync()).ReturnsAsync(new List<MedicineDto>());

            var service = CreateService(repository, kafkaProducer, medicineService);

            var result = (await service.GetAllSalesAsync()).ToList();

            Assert.Equal(string.Empty, result[0].MedicineName);
        }

        [Fact]
        public async Task GetSaleByIdAsync_ReturnsNull_WhenSaleMissing()
        {
            var repository = new Mock<ISaleRepository>();
            repository.Setup(r => r.GetAllByIdAsync(5)).ReturnsAsync((Sales?)null);

            var kafkaProducer = new Mock<IKafkaProducer>();
            var medicineService = new Mock<IMedicineService>();

            var service = CreateService(repository, kafkaProducer, medicineService);

            var result = await service.GetSaleByIdAsync(5);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetSaleByIdAsync_PopulatesMedicineName_WhenFound()
        {
            var repository = new Mock<ISaleRepository>();
            repository.Setup(r => r.GetAllByIdAsync(1)).ReturnsAsync(new Sales { Id = 1, MedicineId = 10 });

            var kafkaProducer = new Mock<IKafkaProducer>();
            var medicineService = new Mock<IMedicineService>();
            medicineService.Setup(m => m.GetByIdAsync(10)).ReturnsAsync(new MedicineDto { Id = 10, FullName = "Paracetamol" });

            var service = CreateService(repository, kafkaProducer, medicineService);

            var result = await service.GetSaleByIdAsync(1);

            Assert.Equal("Paracetamol", result?.MedicineName);
        }
    }
}
