using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Client.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class CreditHistoryController(ICreditHistoryService creditHistoryService, IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public virtual async Task<IActionResult> CreditHistoryList(int page = 1, int? rows = null, string CreditType = "", string FromDate = "", string ToDate = "")
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            var userid = workContext.CurrentUser.UserId;

            if (userid > 0)
            {
                if (!string.IsNullOrEmpty(FromDate) && !string.IsNullOrEmpty(ToDate))
                    searchKeyValue.Add("DateBetween", FromDate + "|" + ToDate);

                if (!string.IsNullOrEmpty(CreditType))
                    searchKeyValue.Add("CreditType", CreditType);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
        {
            new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userid }
        };

                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    SearchKeyValue = searchKeyValue,
                    WhereFilter = whereFilter
                };

                DataSourceResult result = await creditHistoryService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;

                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }

                return PartialView("_IndexGrid", result.Data);
            }

            return View();
        }


    }
}
