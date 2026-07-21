using Microsoft.AspNetCore.Mvc;
using MedicineInventory.Application.DTOs;
using MedicineInventory.Application.Services;
using MedicineInventory.Application.Interfaces;

namespace MedicineInventory.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MedicinesController : ControllerBase
{
    private readonly IMedicineService _medicineService;

    public MedicinesController(IMedicineService medicineService)
    {
        _medicineService = medicineService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var medicines = await _medicineService.GetAllAsync();
        if (medicines == null)
            return Ok(new List<MedicineDto>());

        return Ok(medicines);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var medicine = await _medicineService.GetByIdAsync(id);

        if (medicine == null)
            return NotFound();

        return Ok(medicine);
    }


    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest("name is required");

        var medicines = await _medicineService.GetAllAsync();
        if (medicines == null)
            return Ok(new List<MedicineDto>());

        medicines = medicines
            .Where(m => !string.IsNullOrEmpty(m.FullName) && m.FullName.Contains(name, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return Ok(medicines);
    }

    [HttpPost]
    public async Task<IActionResult> Add([FromBody] MedicineDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        await _medicineService.AddAsync(dto);

     
        return Created("", dto);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] MedicineDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        await _medicineService.UpdateAsync(dto, id);

       
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _medicineService.DeleteAsync(id);

        return NoContent();
    }
}