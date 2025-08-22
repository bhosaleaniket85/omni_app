using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.Commons;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;

namespace OmniApp.UI.Controllers
{
    public class ProductsHomeController(IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {

            return View();
        }
        [HttpGet]
        public async Task<IActionResult> GetAssignedProducts()
        {
            var user = workContext.CurrentUser;

            // Admin gets access to all products (with IsProductShow = true by default)
            if ((int)EnumUserRoles.Admin == user.RoleId)
            {
                var allProducts = Enum.GetValues(typeof(EnumProducts))
                    .Cast<EnumProducts>()
                    .Select(p => new
                    {
                        ProductName = p.ToString(),
                        IsProductHide = false,
                    })
                    .ToList();

                return Json(allProducts);
            }

            // Step 1: Get full user-product assignment list
            //var userProductData = await userInProductsService.GetByUserIdAsync(user.UserId);

            var assignedProducts = user.UserInProducts
                .Where(up => Enum.IsDefined(typeof(EnumProducts), up.ProductId))
                .Select(up => new
                {
                    ProductName = Enum.GetName(typeof(EnumProducts), up.ProductId),
                    IsProductHide = up.IsProductHide
                })
                .ToList();

            // Step 2: Add always allowed products (if not already in the list)
            var alwaysAllowed = new[] { EnumProducts.TemplateCategory, EnumProducts.APIs };

            foreach (var product in alwaysAllowed)
            {
                var name = product.ToString();

                if (!assignedProducts.Any(p => p.ProductName == name))
                {
                    assignedProducts.Add(new
                    {
                        ProductName = name,
                        IsProductHide = false,
                    });
                }
            }

            return Json(assignedProducts);
        }



        [HttpPost]
        public async Task<IActionResult> CheckAccess(string product)
        {
            var user = workContext.CurrentUser;


            // Validate product name
            if (!Enum.TryParse<EnumProducts>(product, true, out var requestedProductEnum))
            {
                return Json(new { success = false, message = "Invalid product selected." });
            }

            // Bypass for always-allowed products
            if (requestedProductEnum == EnumProducts.TemplateCategory || requestedProductEnum == EnumProducts.APIs)
            {
                return Json(new { success = true });
            }

            //Admin always allowed
            if ((int)EnumUserRoles.Admin == user.RoleId)
            {
                return Json(new { success = true });
            }

            // Get complete assigned product data
            //var userProductData = await userInProductsService.GetByUserIdAsync(user.UserId);

            // Safety: ensure there's valid product data
            if (user.UserInProducts == null || !user.UserInProducts.Any())
            {
                return Json(new { success = false, message = "No product access found. Please contact administrator." });
            }

            // Check if the requested product is assigned
            bool isAssigned = user.UserInProducts.Any(p => p.ProductId == (int)requestedProductEnum);

            if (!isAssigned)
            {
                return Json(new { success = false, message = "You are not authorized for this product. Please contact administrator." });
            }

            return Json(new { success = true });
        }


    }
}
