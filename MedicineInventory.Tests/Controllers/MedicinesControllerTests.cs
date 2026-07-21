using MedicineInventory.API.Controllers;
using MedicineInventory.Application.DTOs;
using MedicineInventory.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace MedicineInventory.Tests.Controllers
{
    public class MedicinesControllerTests
    {
        private static MedicinesController CreateController(Mock<IMedicineService> service) => new(service.Object);

        [Fact]
        public async Task GetAll_ReturnsOkWithEmptyList_WhenServiceReturnsNull()
        {
            var service = new Mock<IMedicineService>();
            service.Setup(s => s.GetAllAsync()).ReturnsAsync((List<MedicineDto>)null!);

            var controller = CreateController(service);

            var result = Assert.IsType<OkObjectResult>(await controller.GetAll());

            Assert.Empty(Assert.IsType<List<MedicineDto>>(result.Value));
        }

        [Fact]
        public async Task GetAll_ReturnsOkWithMedicines()
        {
            var service = new Mock<IMedicineService>();
            service.Setup(s => s.GetAllAsync()).ReturnsAsync(new List<MedicineDto> { new() { Id = 1, FullName = "Paracetamol" } });

            var controller = CreateController(service);

            var result = Assert.IsType<OkObjectResult>(await controller.GetAll());
            var medicines = Assert.IsType<List<MedicineDto>>(result.Value);

            Assert.Single(medicines);
        }

        [Fact]
        public async Task GetById_ReturnsNotFound_WhenMissing()
        {
            var service = new Mock<IMedicineService>();
            service.Setup(s => s.GetByIdAsync(1)).ReturnsAsync((MedicineDto?)null);

            var controller = CreateController(service);

            Assert.IsType<NotFoundResult>(await controller.GetById(1));
        }

        [Fact]
        public async Task GetById_ReturnsOk_WhenFound()
        {
            var service = new Mock<IMedicineService>();
            service.Setup(s => s.GetByIdAsync(1)).ReturnsAsync(new MedicineDto { Id = 1 });

            var controller = CreateController(service);

            var result = Assert.IsType<OkObjectResult>(await controller.GetById(1));
            Assert.Equal(1, Assert.IsType<MedicineDto>(result.Value).Id);
        }

        [Fact]
        public async Task Search_ReturnsBadRequest_WhenNameIsMissing()
        {
            var service = new Mock<IMedicineService>();
            var controller = CreateController(service);

            Assert.IsType<BadRequestObjectResult>(await controller.Search(""));
        }

        [Fact]
        public async Task Search_FiltersByNameCaseInsensitively()
        {
            var service = new Mock<IMedicineService>();
            service.Setup(s => s.GetAllAsync()).ReturnsAsync(new List<MedicineDto>
            {
                new() { Id = 1, FullName = "Paracetamol 500mg" },
                new() { Id = 2, FullName = "Amoxicillin 250mg" },
            });

            var controller = CreateController(service);

            var result = Assert.IsType<OkObjectResult>(await controller.Search("amox"));
            var medicines = Assert.IsType<List<MedicineDto>>(result.Value);

            Assert.Single(medicines);
            Assert.Equal("Amoxicillin 250mg", medicines[0].FullName);
        }

        [Fact]
        public async Task Add_ReturnsBadRequest_WhenModelStateInvalid()
        {
            var service = new Mock<IMedicineService>();
            var controller = CreateController(service);
            controller.ModelState.AddModelError("FullName", "Full name is required.");

            var result = await controller.Add(new MedicineDto());

            Assert.IsType<BadRequestObjectResult>(result);
            service.Verify(s => s.AddAsync(It.IsAny<MedicineDto>()), Times.Never);
        }

        [Fact]
        public async Task Add_ReturnsCreated_WhenValid()
        {
            var service = new Mock<IMedicineService>();
            var controller = CreateController(service);
            var dto = new MedicineDto { FullName = "Ibuprofen" };

            var result = await controller.Add(dto);

            Assert.IsType<CreatedResult>(result);
            service.Verify(s => s.AddAsync(dto), Times.Once);
        }

        [Fact]
        public async Task Update_ReturnsBadRequest_WhenModelStateInvalid()
        {
            var service = new Mock<IMedicineService>();
            var controller = CreateController(service);
            controller.ModelState.AddModelError("Price", "Price must be at least 0.01.");

            var result = await controller.Update(1, new MedicineDto());

            Assert.IsType<BadRequestObjectResult>(result);
            service.Verify(s => s.UpdateAsync(It.IsAny<MedicineDto>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task Update_ReturnsNoContent_WhenValid()
        {
            var service = new Mock<IMedicineService>();
            var controller = CreateController(service);
            var dto = new MedicineDto { FullName = "Ibuprofen" };

            var result = await controller.Update(1, dto);

            Assert.IsType<NoContentResult>(result);
            service.Verify(s => s.UpdateAsync(dto, 1), Times.Once);
        }

        [Fact]
        public async Task Delete_ReturnsNoContent()
        {
            var service = new Mock<IMedicineService>();
            var controller = CreateController(service);

            var result = await controller.Delete(1);

            Assert.IsType<NoContentResult>(result);
            service.Verify(s => s.DeleteAsync(1), Times.Once);
        }
    }
}
