using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NonFactors.Mvc.Lookup;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class DateWiseStatisticsController(IDbService dbService,IWorkContext workContext,IUsersService usersService) : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Author: Aamin
        ///  It will load partial view based on tab id 
        /// </summary>
        /// <param name="tabName">refering tabid</param>
        /// <returns></returns> 
        public async Task<IActionResult> ChangeTabPannel(string tabName)
        {
            switch (tabName?.ToLower())
            {
                case "sms":
                    return PartialView("~/Areas/SMS/Views/DeliveryMIS/_DateWiseSMSStatistics.cshtml");

                case "rcs":
                    return PartialView("~/Areas/RCSMessage/Views/DeliveryStatistics/_RCSDateWiseStatistics.cshtml");
                case "voice":
                    int userId = workContext.CurrentUser.UserId;
                    int userRoleId = workContext.CurrentUser.RoleId;
                    EnumUserRoles userRole = (EnumUserRoles)userRoleId;
                    var allUsers = await usersService.GetAllAsync();
                    IEnumerable<Users> filteredUsers;
                    if (userRole == EnumUserRoles.Admin)
                    {
                        filteredUsers = allUsers;
                    }
                    else if (userRole == EnumUserRoles.Reseller)
                    {
                        filteredUsers = allUsers.Where(user => user.ParentId == userId);
                    }
                    else // only user
                    {
                        filteredUsers = Enumerable.Empty<Users>();
                    }
                    ViewBag.Usernames = filteredUsers.Select(user => new SelectListItem
                    {
                        Value = user.UserId.ToString(),
                        Text = user.UserName
                    }).ToList();
                    return PartialView("~/Areas/Voice/Views/DeliveryStatistics/_DateWiseVoiceStatistics.cshtml");
                case "ctc":
                    return PartialView("~/Areas/Voice/Views/CtcDeliveryStatistics/_DateWiseCTCStatistics.cshtml");
                case "tts":
                    return PartialView("~/Areas/Voice/Views/TTSDeliveryStatistics/_DateWiseTTSStatistics.cshtml");
                default:
                    return BadRequest("Invalid tab");
            }
        }

        #region Autocomplete Username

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
