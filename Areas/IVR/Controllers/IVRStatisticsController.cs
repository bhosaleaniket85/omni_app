using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.UserModels;
using OmniApp.Domain.OutboundModel.StatisticsModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.IVR.Controllers
{
    [Authorize]
    [Area("IVR")]
    [Route("[area]/[controller]/[action]")]
    public class IVRStatisticsController(IIVRCDRReportService iVRCDRReportService, IUsersService usersService, IDbService dbService, IWorkContext workContext) : BaseController
    {
        ///<summary>
        /// Author :  Mayuri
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
        /// Author :  Mayuri 
        /// This Method Search data By Using UserId between Fromdate, Todate and username from IVRCDR Table and show it in Report.
        /// <param name="model">Model</param>
        /// <param name="fromDate">Model</param>
        /// <param name="toDate">Model</param>
        /// <param name="username">Model</param>
        /// <returns>Return Statistics report</returns>   
        [HttpPost]
        public async Task<IActionResult> Search(IVRStatisticReportModel model, string fromDate, string toDate, string username)
        {
            try
            {
                var user = workContext.CurrentUser;

                if (!string.IsNullOrWhiteSpace(fromDate) && !string.IsNullOrWhiteSpace(toDate))
                {
                    DateTime startDate = Convert.ToDateTime(fromDate).Date;
                    DateTime endDate = Convert.ToDateTime(toDate).Date.AddDays(1).AddTicks(-1);

                    int? userId = null;
                    string where = string.Empty;

                    if (!string.IsNullOrWhiteSpace(model.UserName))
                    {
                        var userData = await usersService.GetUserByUserNameAsync(model.UserName);
                        if (userData != null)
                        {
                            userId = userData.UserId;
                        }
                        else
                        {
                            return Json(new { success = false, message = "Error: User Not Found!" });
                        }
                    }
                    else
                    {
                        if ((EnumUserRoles)user.RoleId == EnumUserRoles.Admin)
                        {
                            where = "c.UserId != 0";
                        }
                        else if ((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller || (EnumUserRoles)user.RoleId == EnumUserRoles.User)
                        {
                            IEnumerable<int> userIds = await usersService.GetUserIdsByParentId(user.UserId);
                            string userIdsString = string.Join(", ", userIds);
                            where = $"c.UserId IN ({userIdsString})";
                        }
                    }

                    var campaignList = await iVRCDRReportService.GetAllCampaignsData(startDate, endDate, where, userId);

                    if (campaignList == null || !campaignList.Any())
                    {
                        return Json(new { success = false, message = "No data found." });
                    }

                    List<SelectListItem> campaignSelectList;

                    if ((EnumUserRoles)user.RoleId == EnumUserRoles.Admin || (EnumUserRoles)user.RoleId == EnumUserRoles.Reseller)
                    {
                        campaignSelectList = campaignList.Select(campaign => new SelectListItem
                        {
                            Value = campaign.ChannelNumber.ToString(),
                            Text = $"{campaign.CampaignName} ({campaign.UserName})"
                        }).ToList();
                    }
                    else
                    {
                        campaignSelectList = campaignList.Select(campaign => new SelectListItem
                        {
                            Value = campaign.ChannelNumber.ToString(),
                            Text = campaign.CampaignName
                        }).ToList();
                    }

                    ViewBag.CampaignList = campaignSelectList;
                    return PartialView("_CampaignList", campaignSelectList);
                }

                return Json(new { success = false, message = "No data found." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        /// <summary>
        /// Author :  Mayuri 
        /// This Method Get List Using Default grid list method from IVRCDR Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="model"></param>
        /// <returns>Return IVRCDRStatisticsReport List</returns>
        public async Task<IActionResult> GetStatisticsData(IVRStatisticReportModel model)
        {
            try
            {
                if (model != null)
                {
                    DateTime fromDate = Convert.ToDateTime(model.FromDate).Date;
                    DateTime toDate = Convert.ToDateTime(model.ToDate).Date.AddDays(1).AddTicks(-1);
                    string ivrChannel = model.IVRChannel;
                    int? userId = null;
                    string where = string.Empty;

                    // If a specific Username is selected
                    if (!string.IsNullOrWhiteSpace(model.UserName))
                    {
                        var userData = await usersService.GetUserByUserNameAsync(model.UserName);
                        if (userData != null)
                        {
                            userId = userData.UserId;
                        }
                        else
                        {
                            return Json(new { success = false, message = "Error: User Not Found!" });
                        }
                    }
                    else
                    {
                        // Handle "Select All" (Username is null or empty)
                        var user = workContext.CurrentUser;

                        if ((EnumUserRoles)user.RoleId == EnumUserRoles.Admin)
                        {
                            where = "UserId != 0"; // Admin can see all data
                        }
                        else if (((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller) || ((EnumUserRoles)user.RoleId == EnumUserRoles.User))
                        {
                            IEnumerable<int> userIds = await usersService.GetUserIdsByParentId(user.UserId);
                            string userIdsString = string.Join(", ", userIds); // Convert to comma-separated string
                            where = $"UserId IN ({userIdsString})";
                        }
                    }

                    // Fetch the statistics data using the filtered conditions
                    var statusCount =  iVRCDRReportService.GetIVRStaticData(ivrChannel, fromDate, toDate, where, userId);
                    model.Dispositions = statusCount.ToList();

                    // Calculate the total count
                    int totalCount = statusCount.Select(r => r.StatusCount).Sum();
                    ViewBag.TotalCount = totalCount;

                    return PartialView("_IVRStatisticsCountView", model);
                }
                else
                {
                    ErrorNotification("#Error: Data Not Found!", true);
                    return PartialView("_IVRStatisticsCountView", model);
                }
            }
            catch (Exception ex)
            {
                ErrorNotification($"#Error: {ex.Message}", true);
                return PartialView("_IVRStatisticsCountView", model);
            }
        }

    }
}
