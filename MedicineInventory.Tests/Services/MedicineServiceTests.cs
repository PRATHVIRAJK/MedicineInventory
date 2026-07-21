using MedicineInventory.Application.DTOs;
using MedicineInventory.Application.Interfaces;
using MedicineInventory.Application.Services;
using MedicineInventory.Domain.Entities;
using MedicineInventory.Domain.Exceptions;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace MedicineInventory.Tests.Services
{
    public class MedicineServiceTests
    {
        private static MedicineService CreateService(Mock<IMedicineRepository> repository, IMemoryCache? cache = null)
        {
            return new MedicineService(repository.Object, TestMapper.Create(), cache ?? new MemoryCache(new MemoryCacheOptions()));
        }

        [Fact]
        public async Task GetAllAsync_MapsRepositoryResults()
        {
            var repository = new Mock<IMedicineRepository>();
            repository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Medicine>
            {
                new() { Id = 1, FullName = "Paracetamol", Brand = "Acme", Quantity = 5, Price = 10m }
            });

            var service = CreateService(repository);

            var result = await service.GetAllAsync();

            Assert.Single(result);
            Assert.Equal("Paracetamol", result[0].FullName);
        }

        [Fact]
        public async Task GetAllAsync_OnlyCallsRepositoryOnce_WhenCalledTwice()
        {
            var repository = new Mock<IMedicineRepository>();
            repository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Medicine>());

            var cache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(repository, cache);

            await service.GetAllAsync();
            await service.GetAllAsync();

            repository.Verify(r => r.GetAllAsync(), Times.Once);
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsNull_WhenMedicineMissing()
        {
            var repository = new Mock<IMedicineRepository>();
            repository.Setup(r => r.GetByIdAsync(42)).ReturnsAsync((Medicine?)null);

            var service = CreateService(repository);

            var result = await service.GetByIdAsync(42);

            Assert.Null(result);
        }

        [Fact]
        public async Task AddAsync_PersistsMappedMedicine()
        {
            var repository = new Mock<IMedicineRepository>();
            Medicine? saved = null;
            repository.Setup(r => r.AddAsync(It.IsAny<Medicine>()))
                .Callback<Medicine>(m => saved = m)
                .Returns(Task.CompletedTask);

            var service = CreateService(repository);
            var dto = new MedicineDto { FullName = "Ibuprofen", Brand = "Acme", Price = 5m, Quantity = 20 };

            await service.AddAsync(dto);

            repository.Verify(r => r.AddAsync(It.IsAny<Medicine>()), Times.Once);
            Assert.Equal("Ibuprofen", saved?.FullName);
        }

        [Fact]
        public async Task AddAsync_InvalidatesListCache()
        {
            var repository = new Mock<IMedicineRepository>();
            repository.SetupSequence(r => r.GetAllAsync())
                .ReturnsAsync(new List<Medicine>())
                .ReturnsAsync(new List<Medicine> { new() { Id = 1, FullName = "New" } });
            repository.Setup(r => r.AddAsync(It.IsAny<Medicine>())).Returns(Task.CompletedTask);

            var cache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(repository, cache);

            var before = await service.GetAllAsync();
            await service.AddAsync(new MedicineDto { FullName = "New" });
            var after = await service.GetAllAsync();

            Assert.Empty(before);
            Assert.Single(after);
        }

        [Fact]
        public async Task UpdateAsync_ThrowsNotFoundException_WhenMedicineMissing()
        {
            var repository = new Mock<IMedicineRepository>();
            repository.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Medicine?)null);

            var service = CreateService(repository);

            await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(new MedicineDto(), 99));
        }

        [Fact]
        public async Task UpdateAsync_UpdatesExistingMedicine()
        {
            var existing = new Medicine { Id = 1, FullName = "Old Name", Price = 1m };
            var repository = new Mock<IMedicineRepository>();
            repository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
            repository.Setup(r => r.UpdateAsync(It.IsAny<Medicine>())).Returns(Task.CompletedTask);

            var service = CreateService(repository);
            var dto = new MedicineDto { FullName = "New Name", Price = 15m };

            await service.UpdateAsync(dto, 1);

            repository.Verify(r => r.UpdateAsync(It.Is<Medicine>(m => m.FullName == "New Name" && m.Price == 15m)), Times.Once);
        }

        [Fact]
        public async Task DeleteAsync_Throws_WhenMedicineMissing()
        {
            var repository = new Mock<IMedicineRepository>();
            repository.Setup(r => r.GetByIdAsync(5)).ReturnsAsync((Medicine?)null);

            var service = CreateService(repository);

            await Assert.ThrowsAnyAsync<Exception>(() => service.DeleteAsync(5));
            repository.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task DeleteAsync_RemovesExistingMedicine()
        {
            var repository = new Mock<IMedicineRepository>();
            repository.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(new Medicine { Id = 5 });
            repository.Setup(r => r.DeleteAsync(5)).Returns(Task.CompletedTask);

            var service = CreateService(repository);

            await service.DeleteAsync(5);

            repository.Verify(r => r.DeleteAsync(5), Times.Once);
        }
    }
}
