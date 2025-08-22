using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using NonFactors.Mvc.Lookup;
using OmniApp.Domain.MvcGridData;
using OmniApp.Data.Services;
using OmniApp.UI.Models;
using OmniApp.Domain.OutboundModel.OgCallModels;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using Org.BouncyCastle.Asn1.Cmp;
using OmniApp.Services.RepoServices;
using System.IO.Compression;
using Newtonsoft.Json;
using OmniApp.Core.Utilities;
using OmniApp.Services.ExportService;
using OmniApp.Domain.OutboundModel.CdrModel;
using System.Text;
using OmniApp.Domain.Commons;
using Org.BouncyCastle.Ocsp;
using System.Data;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class UserWiseReportController(IUserWiseVoiceReportService userWiseVoiceReportService, IVoiceCdrService voiceCdrService, IExportService<CdrReportModel> exportService, IResourceFilesService resourceFilesService, IUsersService usersService, IDbService dbService,IWorkContext workContext) : BaseController
    {
        ///<summary>
        /// Author :  Priyanka
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Author :  Priyanka 
        /// This Method Get List Using Default grid list method from VoiceSentbox Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="Number">no of searched Number records to display</param>
        /// <param name="CallerId">no of searched CallerId records to display</param>
        /// <param name="CallStatus">no of searched CallStatus records to display</param>
        /// <returns>Return UserWiseReportList List</returns>

        [HttpGet]
        public async Task<IActionResult> UserWiseReportList(int page = 1, int? rows = null, string? Number = null, string? CallerId = null, string? CallStatus = null)
        {
            var userid = TempData.Peek("userid");
            // var userid = HttpContext.Session.GetInt32("userid");
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(Number))
                searchKeyValue.Add("Number", Number);
            if (!string.IsNullOrEmpty(CallerId))
                searchKeyValue.Add("CallerId", CallerId);
            if (!string.IsNullOrEmpty(CallStatus))
                searchKeyValue.Add("CallStatus", CallStatus);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userid });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = rows ?? 10, SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await userWiseVoiceReportService.GetListForGrid(request);

            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Priyanka 
        /// This Method Search data By Using UserId between Fromdate and Todatefrom VoiceSentbox Table and show it in Report.
        /// <param name="UserName">UserName</param>
        /// <param name="FromDate">FromDate</param>
        /// <param name="ToDate">ToDate</param>
        /// <returns>Return Statistics report.</returns>
        [HttpPost]
        public ActionResult Search(string UserName, DateTime FromDate, DateTime ToDate)
        {
            var users = usersService.GetUserByUserNameAsync(UserName).Result;

            if (users != null)
            {
                DateTime fromDate = Convert.ToDateTime(FromDate).Date;
                DateTime toDate = Convert.ToDateTime(ToDate).Date.AddDays(1).AddTicks(-1);
                var userData = userWiseVoiceReportService.UserWiseData(users.UserId, fromDate, toDate);
                int roleid = workContext.CurrentUser.RoleId;

                TempData["userid"] = users.UserId;
                return PartialView("_IndexGrid", userData.ToList());
            }
            TempData["ErrorMsg"] = "Error User Not Found!.!!";
            return PartialView("_IndexGrid");

        }
        
        /// <summary>
        /// Author :  Priyanka 
        /// This LookupFilter Method Gives User's Name suggestions List From one or two words typed for AutoComlete feature
        /// <param name="filter">filter</param>
        /// <returns>Return User Names list</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(dbService, workContext);
            lookup.Filter = filter;

            return Json(lookup.GetData());
        }

        #region Export Report
        [HttpGet]
        public async Task<IActionResult> ExportReport(string UserName, DateTime fromDate, DateTime toDate)
        {
            try
            {
                List<CdrReportModel> cdrReportList = new List<CdrReportModel>();
                var users = usersService.GetUserByUserNameAsync(UserName).Result;
                int userId = workContext.CurrentUser.UserId;
                var ReportList = voiceCdrService.GetVoiceCDRReport(fromDate, toDate, users.UserId).ToList();
                if (ReportList.Count > 0)
                {
                    foreach (var item in ReportList)
                    {
                        CallData callData = JsonConvert.DeserializeObject<CallData>(item.CampaignData);
                        //CallData callData = JsonConvert.DeserializeObject<CallData>(item.VoiceData);
                        CdrReportModel cDR = new CdrReportModel();

                        cDR.CampaignName = item.CampaignName;
                        cDR.CallerId = item.CallerId;
                        cDR.Number = item.Number;
                        cDR.CallInitDate = item.CallInitDate;
                        cDR.CallAnsDate = item.CallAnsDate;
                        cDR.CallEndDate = item.CallEndDate;
                        cDR.CallType = item.CallType;
                        cDR.CallStatus = item.CallStatus;
                        cDR.CallDuration = item.CallDuration;
                        cDR.Cost = item.Cost;
                        cDR.InputValue = item.InputValue;
                        cDR.TotalSecond = (int)await resourceFilesService.GetTotalSecondsByFileIdAsync(callData.VoiceFileId);
                        cDR.PlanPulse = callData.PlanPulse;
                        cdrReportList.Add(cDR);
                    }

                    var zipStream = await CsvManager.ExportCDRReportAsync(UserName + "_Report", cdrReportList, true, UserName + "Report", 1000000);

                    //Set the position of the zipStream to 0 before returning
                                zipStream.Seek(0, SeekOrigin.Begin);

                    // Return the ZIP archive as a file download
                    string fileName = UserName == null
                        ? $"UserWise{userId}Report.zip"
                        : $"User{UserName}Report.zip";

                    return File(zipStream, "application/zip", fileName, true);
                   
                }
                else
                {
                    TempData["ErrorMsg"] = "Error No Not Found!.!!";
                    //ErrorNotification("No data found.", true);
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }
        #endregion
    }

}
