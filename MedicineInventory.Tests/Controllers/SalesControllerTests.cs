using MedicineInventory.API.Controllers;
using MedicineInventory.Application.DTOs;
using MedicineInventory.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace MedicineInventory.Tests.Controllers
{
    public class SalesControllerTests
    {
        private static SalesController CreateController(Mock<ISaleService> service) => new(service.Object);

        [Fact]
        public async Task GetAll_ReturnsOkWithSales()
        {
            var service = new Mock<ISaleService>();
            service.Setup(s => s.GetAllSalesAsync()).ReturnsAsync(new List<SaleDto> { new() { MedicineId = 1 } });

            var controller = CreateController(service);

            var result = Assert.IsType<OkObjectResult>(await controller.GetAll());
            var sales = Assert.IsAssignableFrom<IEnumerable<SaleDto>>(result.Value);

            Assert.Single(sales);
        }

        [Fact]
        public async Task GetById_ReturnsNotFound_WhenMissing()
        {
            var service = new Mock<ISaleService>();
            service.Setup(s => s.GetSaleByIdAsync(1)).ReturnsAsync((SaleDto?)null);

            var controller = CreateController(service);

            Assert.IsType<NotFoundResult>(await controller.GetById(1));
        }

        [Fact]
        public async Task GetById_ReturnsOk_WhenFound()
        {
            var service = new Mock<ISaleService>();
            service.Setup(s => s.GetSaleByIdAsync(1)).ReturnsAsync(new SaleDto { MedicineId = 1 });

            var controller = CreateController(service);

            var result = Assert.IsType<OkObjectResult>(await controller.GetById(1));
            Assert.Equal(1, Assert.IsType<SaleDto>(result.Value).MedicineId);
        }

        [Fact]
        public async Task Add_ReturnsBadRequest_WhenModelStateInvalid()
        {
            var service = new Mock<ISaleService>();
            var controller = CreateController(service);
            controller.ModelState.AddModelError("MedicineId", "Please select a medicine.");

            var result = await controller.Add(new SaleDto());

            Assert.IsType<BadRequestObjectResult>(result);
            service.Verify(s => s.RecordSaleAsync(It.IsAny<SaleDto>()), Times.Never);
        }

        [Fact]
        public async Task Add_ReturnsCreated_WhenValid()
        {
            var service = new Mock<ISaleService>();
            var controller = CreateController(service);
            var dto = new SaleDto { MedicineId = 1, QuantitySold = 2, UnitPrice = 5m };

            var result = await controller.Add(dto);

            Assert.IsType<CreatedResult>(result);
            service.Verify(s => s.RecordSaleAsync(dto), Times.Once);
        }
    }
}
