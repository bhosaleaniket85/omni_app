using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize(Roles = "Admin")]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class CuttingRefundReportsController(IWorkContext workContext, IDbService dbService, IVoiceCuttingRefundService voiceCuttingRefundService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// This method will be used for Credit Refund History
        /// </summary>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <returns></returns>


        [HttpGet]
        public async Task<IActionResult> CuttingRefundList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            var user = workContext.CurrentUser;
            var fromUser = HttpContext.Request.Query["FromUser"].ToString();
             var toUser = HttpContext.Request.Query["ToUser"].ToString();
             var dateTime = HttpContext.Request.Query["DateTime"].ToString();

            // Store the campaignName value sent to the searchkeyvalue
            HttpContext.Session.SetString("fromUser", fromUser);
            HttpContext.Session.SetString("toUser", toUser);
            HttpContext.Session.SetString("dateTime", dateTime);
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (user != null)
            {
                TempData["FromUser"] = fromUser;
                TempData["ToUser"] = toUser;
                TempData["DateTime"] = dateTime;

                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                if (!string.IsNullOrEmpty(fromUser))
                {
                    searchKeyValue.Add("FromUser", fromUser);
                }
                if (!string.IsNullOrEmpty(toUser))
                {
                    searchKeyValue.Add("ToUser", toUser);
                }
                if (!string.IsNullOrEmpty(dateTime))
                {
                    searchKeyValue.Add("DateTime", dateTime);
                }
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = (rows ?? 10),
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue,
                };
                DataSourceResult result = await voiceCuttingRefundService.GetListForGrid(request);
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
