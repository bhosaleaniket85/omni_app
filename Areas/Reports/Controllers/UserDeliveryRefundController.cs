using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NonFactors.Mvc.Lookup;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.Services;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Reports.Controllers
{
    /// <summary>
    /// Author : Nisha
    /// Controller responsible for managing and displaying reports according to searched user.
    /// </summary>
    [Authorize(Roles = RoleNames.Admin)]
    [Area("Reports")]
    [Route("[area]/[controller]/[action]")]
    public class UserDeliveryRefundController(IDbService dbService,IWorkContext workContext) : BaseController
    {
        /// <summary>
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            var user = workContext.CurrentUser;
            if (user != null)
            {
                ViewBag.UserName = user.UserName;
            }
            return View();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This LookupFilter Method Gives User's Name suggestions List From one or two words typed for AutoComplete feature
        /// <param name="filter">filter</param>
        /// <returns>Return User Names list</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(dbService, workContext);
            lookup.Filter = filter;

            return Json(lookup.GetData());
        }
    }
}
