using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Reports.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Reports")]
    [Route("[area]/[controller]/[action]")]
    public class SearchReportController(ISmsDeliveryService smsDeliveryService ,IDbService dbService, IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }


        /// <summary>
        /// Author: [Amey]
        /// Search Data using following Parameters
        /// </summary>
        /// <param name="page">The page number for pagination (default is 1).</param>
        /// <param name="rows">The number of rows per page (default is null).</param>
        /// <param name="ddlSearchValue">Search value eg : Number,MessageId etc.</param>
        /// <param name="searchvalue">Value of ddlSearchValue .</param>
        /// <param name="FromDate"> FromDate.</param>
        /// <param name="ToDate">ToDate.</param>
        /// <returns>Returns a partial view with the generated Report.</returns>
        public async Task<IActionResult> GetSearchReport(int page = 1, int? rows = null, string ddlSearchValue = "", string searchvalue = "", string FromDate = "", string ToDate = "")
        {
            var currentUser = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(ddlSearchValue) && ddlSearchValue != "0")
            {
                if (!string.IsNullOrEmpty(searchvalue) && searchvalue != "0")
                {
                    searchKeyValue.Add(ddlSearchValue, searchvalue);
                }
                else
                {
                    ErrorNotification("Please Enter Search value");
                    return RedirectToAction("Index");
                }
            }
            else
            {
                ErrorNotification("Please select Search Value type");
                return RedirectToAction("Index");
            }

            if (!string.IsNullOrEmpty(FromDate) && !string.IsNullOrEmpty(ToDate))
                searchKeyValue.Add("DateBetween", $"{FromDate}|{ToDate}");

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Admin)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });//admin
            }
            else if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Reseller)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "ParentId", ColumnValue = currentUser.UserId });//Reseller
            }
            else if((EnumUserRoles)currentUser.RoleId == EnumUserRoles.User)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "ParentId", ColumnValue = currentUser.UserId });//Reseller
            }
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await smsDeliveryService.GetSearchReportListForGrid(request);
            ViewBag.TotalRows = result.Total;
            ViewBag.DdlSearchValue = ddlSearchValue;
            ViewBag.SearchValue = searchKeyValue.Values;
            ViewBag.FromDate = FromDate;
            ViewBag.ToDate = ToDate;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }
    
    }
}
