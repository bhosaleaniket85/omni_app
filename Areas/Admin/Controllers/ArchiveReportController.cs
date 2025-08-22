using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    /// <summary>
    /// Author :  Zeni
    /// </summary>
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class ArchiveReportController(IArchiveService archiveService, IUsersService usersService) : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var list = archiveService.GetMonthYearOfArchive();
            var jsonSelectListItem = JsonConvert.SerializeObject(list);
            TempData["ArchiveTableName"] = jsonSelectListItem;
            return View();
        }
        /// <summary>
        ///  Author :  Zeni
        /// It will check given dates is in same month or not
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// </summary>
        public static bool AreDatesInSameMonth(DateTime fromDate, DateTime toDate)
        {
            return fromDate.Year == toDate.Year && fromDate.Month == toDate.Month;
        }
        /// <summary>
        ///  Author :  Zeni
        /// It will return Archive Statistics Data in json format
        /// <param name="form"></param>
        /// </summary>
        [HttpPost]
        public async Task<string> StatisticsReport(IFormCollection form)
        {
            TempData.Keep();
            string username = GetValueFromForm(form, "UserName");
            string ddlMonthYear = GetValueFromForm(form, "ddlMonthYear");
            string fromDate = GetValueFromForm(form, "FromDate");
            string toDate = GetValueFromForm(form, "ToDate");
            List<DeliveryStatusInfo> list = new List<DeliveryStatusInfo>();
            DateTime _fromDate = DateTime.Now;
            DateTime _toDate = DateTime.Now;
            DateTime.TryParse(fromDate.Trim(), out _fromDate);
            DateTime.TryParse(toDate.Trim(), out _toDate);
            bool isSameMonthOfDate = AreDatesInSameMonth(_fromDate, _toDate);
            if (isSameMonthOfDate)
            {
                fromDate = new DateTime(_fromDate.Year, _fromDate.Month, _fromDate.Day, 00, 00, 00).ToString("yyyy-MM-dd HH:mm:ss");
                toDate = new DateTime(_toDate.Year, _toDate.Month, _toDate.Day, 23, 59, 59).ToString("yyyy-MM-dd HH:mm:ss");
                string tableName = GetArchiveTableName("messageout", _toDate);
                if (ddlMonthYear == tableName)
                {
                    var user = usersService.GetUserByUserNameAsync(username);
                    if (user.Result is not null)
                    {
                        list = archiveService.GetArchiveStaticData(tableName, user.Result.UserId).ToList();
                        string jsonData = JsonConvert.SerializeObject(list);
                        ViewBag.dvDisplay = "Active";
                        return jsonData;
                    }
                    else
                    {
                        ViewBag.dvDisplay = "none";
                        //  ErrorNotification("User Not Found.", true);
                        return "Error# User Not Found";
                    }
                }
                else
                {
                 //   ErrorNotification("Please select archive month according to date.", true);
                    return "Error# Please select archive month according to date.";
                }
            }
            else
            {
               // ErrorNotification("The dates are not in the same month. Please Select Correct Dates.", true);
                return "Error# The dates are not in the same month. Please Select Correct Dates.";
            }
            //  return View();
        }

        /// <summary>
        ///  Author :  Zeni
        /// It will return Archive Table Name
        /// <param name="tableName"></param>
        /// <param name="date"></param>
        /// </summary>
        public static string GetArchiveTableName(string tableName, DateTime date)
        {
            string tableAliasName = tableName + "_archive_" + date.Month.ToString("00") + "_" + date.ToString("yyyy");
            return tableAliasName;
        }
    }
}
