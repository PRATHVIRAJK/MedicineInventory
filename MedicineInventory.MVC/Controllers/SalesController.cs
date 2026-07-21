using MedicineInventory.MVC.Models;
using MedicineInventory.MVC.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MedicineInventory.MVC.Controllers
{
    public class SalesController : AjaxAwareController
    {
        private readonly ApiService _api;

        public SalesController(ApiService api)
        {
            _api = api;
        }

        public async Task<IActionResult> Index()
        {
            var sales = await _api.GetSalesAsync();
            return RenderView(sales, "Sales");
        }

        public async Task<IActionResult> Create()
        {
            await RepopulateMedicinesDropdown();
            return RenderView(null, "Record Sale");
        }

        [HttpPost]
        public async Task<IActionResult> Create(SaleViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await RepopulateMedicinesDropdown();
                return RenderView(model, "Record Sale");
            }

            var (success, error) = await _api.RecordSaleAsync(model);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, error ?? "Failed to record sale.");
                await RepopulateMedicinesDropdown();
                return RenderView(model, "Record Sale");
            }

            TempData["Success"] = "Sale recorded successfully.";
            return RedirectToIndex();
        }

        private async Task RepopulateMedicinesDropdown()
        {
            var medicines = await _api.GetMedicinesAsync();
            ViewBag.Medicines = new SelectList(medicines, "Id", "FullName");
        }
    }
}
