using MedicineInventory.MVC.Models;
using MedicineInventory.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedicineInventory.MVC.Controllers
{
    public class MedicinesController : AjaxAwareController
    {
        private readonly ApiService _api;

        public MedicinesController(ApiService api)
        {
            _api = api;
        }

        public async Task<IActionResult> Index(string? searchTerm)
        {
            var medicines = string.IsNullOrWhiteSpace(searchTerm)
                ? await _api.GetMedicinesAsync()
                : await _api.SearchMedicinesAsync(searchTerm);

            ViewBag.SearchTerm = searchTerm;
            return RenderView(medicines, "Medicines");
        }

        public IActionResult Create()
        {
            return RenderView(null, "Add Medicine");
        }

        [HttpPost]
        public async Task<IActionResult> Create(MedicineViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return RenderView(model, "Add Medicine");
            }

            var success = await _api.AddMedicineAsync(model);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, "Failed to add medicine.");
                return RenderView(model, "Add Medicine");
            }

            TempData["Success"] = "Medicine added successfully.";
            return RedirectToIndex();
        }

        public async Task<IActionResult> Edit(int id)
        {
            var medicine = await _api.GetMedicineByIdAsync(id);
            if (medicine == null)
            {
                return NotFound();
            }

            return RenderView(medicine, "Edit Medicine");
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, MedicineViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return RenderView(model, "Edit Medicine");
            }

            var success = await _api.UpdateMedicineAsync(id, model);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, "Failed to update medicine.");
                return RenderView(model, "Edit Medicine");
            }

            TempData["Success"] = "Medicine updated successfully.";
            return RedirectToIndex();
        }

        public async Task<IActionResult> Delete(int id)
        {
            var medicine = await _api.GetMedicineByIdAsync(id);
            if (medicine == null)
            {
                return NotFound();
            }

            return RenderView(medicine, "Delete Medicine");
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var success = await _api.DeleteMedicineAsync(id);
            if (!success)
            {
                TempData["Error"] = "Failed to delete medicine.";
            }
            else
            {
                TempData["Success"] = "Medicine deleted successfully.";
            }

            return RedirectToIndex();
        }
    }
}
