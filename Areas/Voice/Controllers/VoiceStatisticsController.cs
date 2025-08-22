using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using NonFactors.Mvc.Lookup;
using OmniApp.Domain.OutboundModel.StatisticsModels;
using OmniApp.Domain.OutboundModel.OgCallModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Data.Services;
using OmniApp.UI.Models;
using OmniApp.Common.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Domain.UserModels;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class VoiceStatisticsController(IVoiceCdrService voiceCdrService, IUsersService usersService, IDbService dbService, IWorkContext workContext) : BaseController
    {
        ///<summary>
        /// Author :  Priyanka
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            var user = workContext.CurrentUser;
            var usersList = await usersService.GetUsersList(user.UserId, user.RoleId);
            ViewBag.UsersList = new SelectList(usersList, "UserName", "UserName");
            return View();
        }
        /// <summary>
        /// Author :  Priyanka 
        /// This Method Search data By Using UserId between Fromdate and Todatefrom VoiceSentbox Table and show it in Report.
        /// <param name="model"></param>
        /// <param name="FromDate"></param>
        /// <param name="ToDate"></param>
        /// <param name="Username"></param>
        /// <returns>Return Statistics report.</returns>
        [HttpPost]
        public async Task<IActionResult> Search(VoiceStatisticReportModel model, string FromDate, string ToDate, string Username)
        {
            if (!string.IsNullOrWhiteSpace(FromDate) && !string.IsNullOrWhiteSpace(ToDate))
            {
                DateTime fromDate = Convert.ToDateTime(FromDate).Date;
                DateTime toDate = Convert.ToDateTime(ToDate).Date.AddDays(1).AddTicks(-1);
                int? userId = null;
                string where = string.Empty;

                if (!string.IsNullOrWhiteSpace(Username))
                {
                    var userData = await usersService.GetUserByUserNameAsync(Username);
                    if (userData != null)
                    {
                        userId = userData.UserId;
                    }
                    else
                    {
                        return Json(new { success = false, errorMsg = "Error: User Not Found!" });
                    }
                }
                else
                {
                    var user = workContext.CurrentUser;

                    if ((EnumUserRoles)user.RoleId == EnumUserRoles.Admin)
                    {
                        where = "UserId != 0"; // Admin can see all data
                    }
                    else if ((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller)
                    {
                        IEnumerable<int> userIds = await usersService.GetUserIdsByParentId(user.UserId);
                        string userIdsString = string.Join(", ", userIds); // Convert to comma-separated string
                        where = $"UserId IN ({userIdsString})";
                    }
                }

                // Pass userId as null if Username is null, otherwise pass the found userId
                List<DeliveryStatus> statusCount = await voiceCdrService.GetvoiceStaticData(fromDate, toDate, where, userId);
                model.Dispositions = statusCount;

                // Calculate the total count
                int totalCount = statusCount.Select(r => r.StatusCount).Sum();
                ViewBag.TotalCount = totalCount;

                return PartialView("_StatisticsCountView", model);
            }
            else
            {
                return Json(new { success = false, errorMsg = "Error: Please fill in all fields." });
            }
        }

    }
}
