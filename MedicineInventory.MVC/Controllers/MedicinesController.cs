using MedicineInventory.MVC.Models;
using MedicineInventory.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedicineInventory.MVC.Controllers
{
    public class MedicinesController : Controller
    {
        private readonly ApiService _api;

        public MedicinesController(ApiService api)
        {
            _api = api;
        }

        public async Task<IActionResult> Index()
        {
            var medicines = await _api.GetMedicinesAsync();
            return View(medicines);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(MedicineViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var success = await _api.AddMedicineAsync(model);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, "Failed to add medicine.");
                return View(model);
            }

            TempData["Success"] = "Medicine added successfully.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var medicine = await _api.GetMedicineByIdAsync(id);
            if (medicine == null)
            {
                return NotFound();
            }

            return View(medicine);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, MedicineViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var success = await _api.UpdateMedicineAsync(id, model);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, "Failed to update medicine.");
                return View(model);
            }

            TempData["Success"] = "Medicine updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var medicine = await _api.GetMedicineByIdAsync(id);
            if (medicine == null)
            {
                return NotFound();
            }

            return View(medicine);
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

            return RedirectToAction(nameof(Index));
        }
    }
}
