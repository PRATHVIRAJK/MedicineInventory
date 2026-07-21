using MedicineInventory.MVC.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace MedicineInventory.MVC.Controllers
{
    public abstract class AjaxAwareController : Controller
    {
        protected IActionResult RenderView(object? model, string title)
        {
            if (Request.IsFetchRequest())
            {
                Response.Headers["X-Page-Title"] = title;
                return PartialView(model);
            }

            return View(model);
        }

        protected IActionResult RedirectToIndex()
        {
            if (Request.IsFetchRequest())
            {
                Response.Headers["X-Redirect-To"] = Url.Action("Index");
                return Ok();
            }

            return RedirectToAction("Index");
        }
    }
}
