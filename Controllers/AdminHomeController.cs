using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Domain.Commons;
using OmniApp.Domain.DashboardModels;
using OmniApp.Domain.Domain;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Models;

namespace OmniApp.UI.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    //[ProductAccess]
    public class AdminHomeController(INavigationDataProvider navigationDataProvider, IWorkContext workContext) : Controller
    {
        public async Task<IActionResult> Index()
            {
            var currentUser = workContext.CurrentUser;
            if (currentUser == null)
                return RedirectToAction("signin");

            string userRole = currentUser.RoleId switch
            {
                (int)EnumRole.Admin => "Admin",
                (int)EnumRole.Reseller => "Reseller",
                _ => "User"
            };

            const string section = "Admin";
            List<string> productNames = new ();

            if (userRole == "Admin")
            {
                productNames = Enum.GetValues<EnumProducts>().Select(p => p.ToString()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            }
            else
            {
                try
                {
                    productNames = currentUser.UserInProducts.Where(up=> up.IsProductHide == null || up.IsProductHide == false).Select(id => Enum.GetName(typeof(EnumProducts), id.ProductId)).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                }
                catch (Exception ex)
                {

                }
                //var productIds = await userInProductsService.GetAccessProductIdsByUserId(currentUser.UserId);
            }

            // Load all navbar items once per product
            var navItems = new List<Navbar>();
            foreach (var productName in productNames)
            {
                navItems.AddRange(await navigationDataProvider.GetProductSectionNavbarAsync(userRole, section, productName));
            }

            // Remove duplicates by ID
            var distinctNavItems = navItems.GroupBy(n => n.Id).Select(g => g.First()).ToList();

            // Filter for non-admins by allowed products
            if (userRole != "Admin")
            {
                var allowedProducts = productNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
                distinctNavItems = distinctNavItems
                    .Where(nav =>
                        string.IsNullOrWhiteSpace(nav.Product) ||
                        nav.Product.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                   .Any(p => allowedProducts.Contains(p)))
                    .ToList();
            }

            // section wise sort
            var groupedItems = distinctNavItems
                .GroupBy(nav => nav.SectionGroup)
                .OrderBy(g => g.Key)
                .Select(g => new NavbarGroupModel
                {
                    SectionGroup = g.Key,
                    Items = g.ToList()
                })
                .ToList();

            return View(new NavbarDashboardModel
            {
                Section = section,
                GroupedNavbarItems = groupedItems
            });
        }

    }
}
