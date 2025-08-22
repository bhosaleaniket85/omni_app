using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.Commons;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Domain.DashboardModels;
using OmniApp.Domain.Domain;

namespace OmniApp.UI.Controllers
{
	public class NavbarController(INavigationDataProvider navigationDataProvider, IWorkContext workContext) : BaseController
	{
		public IActionResult Index()
		{
			return View();
		}
		/// <summary>
		/// Author : Roshni
		/// Generates the navbar for a specific product section based on the user's role.
		/// Returns either a full view or a partial view depending on whether it's for API documentation.
		/// </summary>
		/// <param name="product">The product identifier for which the navbar is generated.</param>
		/// <param name="section">The section within the product to generate the navbar for.</param>
		/// <param name="isApiDoc">Flag indicating whether the view is for an API documentation page.</param>
		/// <returns>
		/// An <see cref="IActionResult"/> containing either a full view (for API docs) or a partial view (standard navbar).
		/// </returns>
		public async Task<IActionResult> ProductSectionNavbar(string product, string section, bool isApiDoc=false)
		{
			string userRole = workContext.CurrentUser.RoleId switch
			{
				(int)EnumRole.Admin => "Admin",
				(int)EnumRole.Reseller => "Reseller",
				_ => "User"
			};

			var allNavItems = await navigationDataProvider.GetProductSectionNavbarAsync(userRole, section, product);

			var groupedItems = allNavItems
				.GroupBy(item => item.SectionGroup)
				.Select(group => new NavbarGroupModel
				{
					SectionGroup = group.Key,
					Items = group.ToList()
				}).ToList();

			var model = new NavbarDashboardModel
			{
				Section = section,
				Product = product,
				GroupedNavbarItems = groupedItems
			};
			if (isApiDoc)
			{
				return View("ProductSectionNavbarPage", model);
			}
			return PartialView("_ProductSectionNavbar", model);
		}

		//public async Task<IActionResult> ProductSectionNavbar(string product, string section)
		//{
		//    string userRole = workContext.CurrentUser.RoleId switch
		//    {
		//        (int)EnumRole.Admin => "Admin",
		//        (int)EnumRole.Reseller => "Reseller",
		//        _ => "User"
		//    };

		//    var allNavItems = await navigationDataProvider.GetProductSectionNavbarAsync(userRole, section, product);

		//    var navbarItems = allNavItems
		//        .Where(item => item.Status && item.Product.Equals(product, StringComparison.OrdinalIgnoreCase) && item.Section.Equals(section, StringComparison.OrdinalIgnoreCase))
		//        .ToList();

		//    navbarItems = navbarItems.OrderBy(item => item.Id == 0 ? 0 : 1).ToList();

		//    var model = new NavbarDashboardModel
		//    {
		//        Section = section,
		//        Product = product,
		//        NavbarItems = navbarItems
		//    };

		//    return View("ProductSectionNavbarPage", model);
		//}
	}
}
