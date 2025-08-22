using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    public class RCSScheduleReportController(IScheduleCampaignService scheduleCampaignService, IWorkContext workContext) : BaseController
    {
        [Authorize]
        [Area("RCSMessage")]
        [Route("[area]/[controller]/[action]")]
        [ProductAccess(EnumProducts.RCSMessage)]
        public IActionResult Index()
        {
            if (Request.Headers["X-Requested-With"] == "RCSDailyCampaignXMLHttpRequest")
            {
                // Return partial view for AJAX requests (without layout)
                ViewData["Layout"] = null;
                return View();
            }
            return View();
        }
        /// <summary>
        /// Author :  Kinjal 
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="">filter </param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> ScheduleReportList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            int scheduleSmsCampaignsId = Convert.ToInt32(TempData["ScheduleSmsCampaignsId"]);
            var user = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (user != null)
            {
                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };
                if (scheduleSmsCampaignsId != 0)
                {
                    DataSourceFilter dataSourceFilter = new DataSourceFilter
                    {
                        FilterType = FilterType.Equal,
                        Column = "ScheduleSmsCampaignsId",
                        ColumnValue = scheduleSmsCampaignsId

                    };
                    whereFilter.Add(dataSourceFilter);
                }
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = (rows ?? 10),
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue,
                };
                // Pass the UserId to GetListForGrid method
                DataSourceResult result = await scheduleCampaignService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                return PartialView("_IndexGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("_IndexGrid");
            }
        }
    }
}
