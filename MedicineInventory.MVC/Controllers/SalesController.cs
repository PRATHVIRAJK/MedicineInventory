using MedicineInventory.MVC.Models;
using MedicineInventory.MVC.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MedicineInventory.MVC.Controllers
{
    public class SalesController : Controller
    {
        private readonly ApiService _api;

        public SalesController(ApiService api)
        {
            _api = api;
        }

        public async Task<IActionResult> Index()
        {
            var sales = await _api.GetSalesAsync();
            return View(sales);
        }

        public async Task<IActionResult> Create()
        {
            await RepopulateMedicinesDropdown();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(SaleViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await RepopulateMedicinesDropdown();
                return View(model);
            }

            var (success, error) = await _api.RecordSaleAsync(model);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, error ?? "Failed to record sale.");
                await RepopulateMedicinesDropdown();
                return View(model);
            }

            TempData["Success"] = "Sale recorded successfully.";
            return RedirectToAction(nameof(Index));
        }

        private async Task RepopulateMedicinesDropdown()
        {
            var medicines = await _api.GetMedicinesAsync();
            ViewBag.Medicines = new SelectList(medicines, "Id", "FullName");
        }
    }
}
