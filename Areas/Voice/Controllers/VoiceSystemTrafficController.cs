using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Domain.OutboundModel.StatisticsModels;
using OmniApp.Domain.OutboundModel.OgCallModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    /// <summary>
    /// System Traffic Report is used to display System Traffic.
    /// </summary>
    ///  [Authorize]
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class VoiceSystemTrafficController(IVoiceCdrService voiceCdrService, IWorkContext workContext, IUsersService usersService) : BaseController
    {
        public async Task<IActionResult> Index()
        {
            try
            {
                var users = await usersService.GetUsersUserNamesByProductAsync(workContext.CurrentUser.UserId,workContext.CurrentUser.RoleId, (int)EnumProducts.Voice);
                var parentUserNames = await usersService.GetVoiceParentUsersUserNamesAsync(workContext.CurrentUser.UserId, workContext.CurrentUser.RoleId);
                ViewBag.UserNames = users.Select(u => new SelectListItem { Value = u.UserName, Text = u.UserName }).ToList();
                ViewBag.ParentUserNames = parentUserNames;
                return View();
            }
            catch (Exception ex)
            {
                // Handle exceptions
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
        /// <summary>
        /// Author :  Priyanka
        /// This Method Get List Using Default grid list method from IVRCDR Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="parentUserName"></param>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return CDRReport </returns>
        public virtual async Task<IActionResult> GetSystemTrafficList(string startDate = "", string endDate = "", int page = 1, int? rows = null, string userName = "", string parentUserName = "")
        {
            try
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                var userid = workContext.CurrentUser.UserId;

                if (userid > 0)
                {
                    searchKeyValue.Add("currentUserId", userid.ToString());
                    if (!string.IsNullOrEmpty(parentUserName))
                    {
                        searchKeyValue.Add("ParentUserName", parentUserName);
                    }
                    else
                    {
                        searchKeyValue.Add("ParentUserName", null); // Pass null if parentUserName is empty
                    }

                    if (!string.IsNullOrEmpty(userName))
                    {
                        searchKeyValue.Add("UserName", userName);
                    }
                    else
                    {
                        searchKeyValue.Add("UserName", null); // Pass null if userName is empty
                    }

                    if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                        searchKeyValue.Add("DateBetween", startDate + "|" + endDate);

                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();

                    DataSourceRequest request = new DataSourceRequest
                    {
                        Page = page,
                        Rows = (rows ?? 10),
                        SearchKeyValue = searchKeyValue,
                        WhereFilter = whereFilter
                    };

                    try
                    {
                        DataSourceResult result = await voiceCdrService.GetListForSystemTrafficGrid(request);
                        ViewBag.TotalRows = result.Total;
                        if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                        {
                            return PartialView("_IndexGrid", result.Data);
                        }
                        return PartialView("_IndexGrid", result.Data);
                    }
                    catch (Exception ex)
                    {
                        // Handle exception if needed
                        ErrorNotification(ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return Redirect("Index");
            }
            return Redirect("Index");
        }

        /// <summary>
        /// Author :  Priyanka
        /// Get Voice Statistics Details by Userid from VoiceSentbox Table
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <returns></returns>

        [HttpPost]
        public async Task<IActionResult> DisplayData(SystemTrafficModel model, int userId, DateTime startDate, DateTime endDate)
        {
            if (model != null)
            {
                if (userId >= 0)
                {
                    DateTime fromDate = Convert.ToDateTime(startDate).Date;
                    DateTime toDate = Convert.ToDateTime(endDate).Date.AddDays(1).AddTicks(-1);
                    List<DeliveryStatus> statusCount = await voiceCdrService.GetvoiceStaticData(userId, fromDate, toDate);
                    return PartialView("_VoiceStatisticsData", statusCount);
                }
                ErrorNotification("User not found");
                return View();
            }
            ErrorNotification("Data not found");
            return View();
        }
    }
}
