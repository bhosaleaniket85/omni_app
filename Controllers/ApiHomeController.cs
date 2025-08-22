using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.Commons;

namespace OmniApp.UI.Controllers
{
    [Authorize]
    public class ApiHomeController(IWorkContext workContext) : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> RedirectToProduct(string product)
        {
            if (string.IsNullOrWhiteSpace(product))
                return RedirectToAction("AccessDenied", "AuthService");

            var allowedProductIds = await workContext.GetAllowedProductIdsAsync();

            // Convert string to enum safely
            if (!Enum.TryParse<EnumProducts>(product, out var selectedProductEnum))
                return RedirectToAction("AccessDenied", "AuthService");

            // Check if user has access to this product
            if (!allowedProductIds.Contains((int)selectedProductEnum))
                return RedirectToAction("AccessDenied", "AuthService");

            var redirectUrl = selectedProductEnum switch
            {
                EnumProducts.SMS => "https://documenter.getpostman.com/view/46965344/2sB34oBH61",
                EnumProducts.RCSMessage => "https://documenter.getpostman.com/view/46965344/2sB34oBHPm",
                EnumProducts.Voice => "https://documenter.getpostman.com/view/46965344/2sB34oBHU3",
                EnumProducts.ClickToCall => "https://documenter.getpostman.com/view/46965344/2sB34oBHU6",
                EnumProducts.IVR => Url.Action("Index", "CampaignsFlow", new { area = "Voice", section = "Api" }),
                EnumProducts.TextToSpeech => Url.Action("Index", "OriginateTtsCall", new { area = "Voice", section = "Api" }),

                _ => null
            };

            if (string.IsNullOrEmpty(redirectUrl))
            {
                return Json(new { success = false, message = "This product is under development. Please check back later." });
            }

            return Json(new { success = true, redirectUrl });

        }


    }
}
