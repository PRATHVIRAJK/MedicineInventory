using Microsoft.AspNetCore.Mvc;
using MedicineInventory.Application.DTOs;
using MedicineInventory.Application.Interfaces;

namespace MedicineInventory.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SalesController : ControllerBase
{
    private readonly ISaleService _saleService;

    public SalesController(ISaleService saleService)
    {
        _saleService = saleService;
    }


    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var sales = await _saleService.GetAllSalesAsync();
        return Ok(sales);
    }


    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var sale = await _saleService.GetSaleByIdAsync(id);

        if (sale == null)
            return NotFound();

        return Ok(sale);
    }


    [HttpPost]
    public async Task<IActionResult> Add([FromBody] SaleDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        await _saleService.RecordSaleAsync(dto);

        return Created("", dto);
    }
}
