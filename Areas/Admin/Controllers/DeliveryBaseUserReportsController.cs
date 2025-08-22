using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NonFactors.Mvc.Lookup;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.Services;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class DeliveryBaseUserReportsController(IWorkContext workContext,IDbService dbService) : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        #region Autosuggestion Username

        /// <summary>
        /// Author : Aamin
        /// Retrieves JSON data representing people based on the provided filter or Autocomplete name suggestions.
        /// </summary>
        /// <param name="filter">Filter criteria for retrieving people data.</param>
        /// <returns>JSON data representing people.</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(dbService, workContext);
            lookup.Filter = filter;
            return Json(lookup.GetData());
        }

        #endregion
    }
}
