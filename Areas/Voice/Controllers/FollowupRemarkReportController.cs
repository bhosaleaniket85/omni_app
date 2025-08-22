using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using System.IO.Compression;
using System.Text;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class FollowupRemarkReportController(IFollowupRemarkReportService followupRemarkReportService, IUsersService usersService, IWorkContext workContext) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            var user = workContext.CurrentUser;
            var agentUserList = await usersService.GetAgentList(user.UserId, user.RoleId);
            ViewBag.AgentList = new SelectList(agentUserList, "UserId", "UserName");
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from CTCRemarksInfo Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="agentNumber"></param>
        /// <param name="callerNumber"></param>
        /// <param name="remarks"></param>
        /// <param name="userId"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return CTCRemark report </returns>
        [HttpPost]
        public virtual async Task<IActionResult> GetFollowUpRemarkReport(int page = 1, int? rows = null, string agentNumber = "", string callerNumber = "", string remarks = "", string userId = "", string fromDate = "", string toDate = "")
        {
            try
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                int UserId;
                if (!int.TryParse(userId, out UserId))
                {
                    ErrorNotification("Invalid userId. UserId must be a valid integer.", true);
                }
                var userName = await usersService.GetUserNameByUserIdAsync(UserId);
                if (userName != null)
                {
                    if (!string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
                        searchKeyValue.Add("DateBetween", fromDate + "|" + toDate);
                    if (!string.IsNullOrEmpty(agentNumber))
                        searchKeyValue.Add("AgentNumber", agentNumber);
                    if (!string.IsNullOrEmpty(callerNumber))
                        searchKeyValue.Add("CallerNumber", callerNumber);
                    if (!string.IsNullOrEmpty(remarks))
                        searchKeyValue.Add("Remarks", remarks);

                    searchKeyValue.Add("UserId", userId);

                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "RemarksInfoId", ColumnValue = 0 });
                    DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                    DataSourceResult result = await followupRemarkReportService.GetListForGrid(request);
                    ViewBag.TotalRows = result.Total;
                    if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return PartialView("_IndexGrid", result.Data);
                    }
                    return PartialView("_IndexGrid", result.Data);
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
        /// Author :  Mayuri
        /// This Method downloads the CDR Report into a Zip file format
        /// </summary>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="userId"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportRemarkReport(DateTime fromDate, DateTime toDate, int userId)
        {
            try
            {
                var userName = await usersService.GetUserNameByUserIdAsync(userId);

                List<RemarksInfo> ReportList = new List<RemarksInfo>();
                List<RemarksInfo> cdrReportList = new List<RemarksInfo>();

                ReportList = (List<RemarksInfo>)followupRemarkReportService.GetFollowUpRemarksReport(fromDate, toDate, userId);
                if (ReportList.Count > 0)
                {
                    // Create a CSV content
                    var csvContent = new StringBuilder();
                    csvContent.AppendLine("AgentNumber,CallerNumber,Remarks,RemarksDate,RemarksReminder");

                    foreach (var item in ReportList)
                    {
                        csvContent.AppendLine($"{item.AgentNumber},{item.CallerNumber},{item.Remarks},{item.RemarksDate},{item.RemarksReminder}");
                    }

                    // Create a memory stream for the CSV content
                    byte[] csvBytes = Encoding.UTF8.GetBytes(csvContent.ToString());
                    MemoryStream csvStream = new MemoryStream(csvBytes);

                    // Create a ZIP archive and add the CSV file to it
                    var zipStream = new MemoryStream();
                    using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
                    {
                        var entry = archive.CreateEntry($"{userName}_FollowupRemarks.csv");
                        using (var entryStream = entry.Open())
                        {
                            csvStream.Seek(0, SeekOrigin.Begin);
                            await csvStream.CopyToAsync(entryStream);
                        }
                    }
                    // Set the position of the zipStream to 0 before returning
                    zipStream.Seek(0, SeekOrigin.Begin);

                    // Return the ZIP archive as a file download
                    string fileName = "FollowupRemarkReport.zip";
                    //string fileName = "{userName}_FollowupRemarkReport.zip";           
                    return File(zipStream, "application/zip", fileName, true);
                }
                else
                {
                    ErrorNotification("No data found.", true);
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred while exporting the  file.", true);
                return RedirectToAction(nameof(Index));
            }

        }
    }
}
