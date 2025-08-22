using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using NonFactors.Mvc.Lookup;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class SenderIdReportController(ISenderIdService senderIdService,IWorkContext workContext,IUsersService usersService,IDbService dbService) : BaseController
    {
        public IActionResult Index()
        {
            var list = senderIdService.GetMonthYearOfArchive();
            var archiveTblList = new SelectList(list, "Name", "FormatedName");
            ViewBag.ArchiveTableName = archiveTblList;
            int RoleId = workContext.CurrentUser.RoleId;
            ViewBag.Role = RoleId;
            return View();
        }

        /// <summary>
        /// Author :  Dhiraj 
        /// Get SenderId data using mention param
        /// </summary>
        /// <param name="FromDate">FromDate</param>
        /// <param name="ToDate">ToDate</param>
        /// <param name="ddlMonthYear">ddlMonthYear </param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public async Task<string> GetSenderidWiseData(string FromDate = "", string ToDate = "", string ddlMonthYear = "")
        {
            int userid = workContext.CurrentUser.UserId;
            var list = await senderIdService.GetById(userid,FromDate, ToDate, ddlMonthYear);
            var jsonSelectListItem = JsonConvert.SerializeObject(list);
            return jsonSelectListItem;
        }
        /// <summary>
        /// Author :  Dhiraj 
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="">filter </param>
        /// <returns>Grid list of records</returns>
        public virtual async Task<IActionResult> SenderIdList(int page = 1, int? rows = null, string FromDate = "", string ToDate = "", string ddlMonthYear = "", string UserName = "")
        
        {
            int RoleId = workContext.CurrentUser.RoleId;
            int userid = 0;
            if (RoleId != 3)
            {
                if (!string.IsNullOrEmpty(UserName)) 
                {
                   var user =  usersService.GetUserIdByName(UserName).Result;
                    userid = user.UserId;
                }
            }
            else
            {
                 userid = workContext.CurrentUser.UserId;
            }
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(FromDate) && !string.IsNullOrEmpty(ToDate))
                searchKeyValue.Add("DateBetween", FromDate + "|" + ToDate);
            else
            {
                DateTime fDate = DateTime.Today;
                DateTime TDate = DateTime.Now;
                searchKeyValue.Add("DateBetween", fDate + "|" + TDate);
            }
            //else { ErrorNotification("Please select fromDate And Todate"); return PartialView("_IndexGrid"); }
            if (!string.IsNullOrEmpty(ddlMonthYear))
                searchKeyValue.Add("ddlMonthYear", ddlMonthYear);
            else { 
                ErrorNotification("Please Select Table"); 
                return PartialView("_IndexGrid"); 
            }


            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userid });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await senderIdService.GetSenderIdReportListForGrid(request);
            ViewBag.TotalRows = result.Total;
            ViewBag.FromDate = FromDate;
            ViewBag.ToDate = ToDate;
            ViewBag.ddlMonthYear = ddlMonthYear;
            ViewBag.UserName = UserName;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Dhiraj 
        /// Autocomplete Username
        /// </summary>    
        [HttpGet]
        public JsonResult People(LookupFilter filter) //AutComplete
        {
            UserLookup lookup = new UserLookup(dbService, workContext);
            lookup.Filter = filter;

            return Json(lookup.GetData());
        }



    }
}
