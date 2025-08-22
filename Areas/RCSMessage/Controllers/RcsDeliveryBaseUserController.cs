using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NonFactors.Mvc.Lookup;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.RCSModels;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{

    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    public class RcsDeliveryBaseUserController(IWorkContext workContext, IDbService dbService, IUsersService usersService, INLogService nLogService, IRCSDeliveryStatisticsService rcsDeliveryStatisticsService) : BaseController
    {

        public IActionResult Index()
        {
            if (Request.Headers["X-Requested-With"] == "DeliveryUserReportXMLHttpRequest")
            {
                // Return partial view for AJAX requests (without layout)
                ViewData["Layout"] = null;
                return View();
            }
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetUserNames()
        {
            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName))
            {
                Console.WriteLine("User.Identity?.Name is NULL or empty");
                return Unauthorized("User is not logged in.");
            }

            var userNames = await usersService.GetUserNamesUnderAsync(userName);

            // Return the list of strings (usernames)
            return Json(userNames);
        }


        #region Autosuggestion Username
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(dbService, workContext);
            lookup.Filter = filter;
            return Json(lookup.GetData());
        }

        #endregion
        public virtual async Task<IActionResult> GridList(string UserName = "", string FromDate = "", string ToDate = "", int page = 1, int? rows = null)
        {
            try
            {
                Users user = null;
                int userId = 0;

                if (!string.IsNullOrWhiteSpace(UserName))
                {
                    user = await usersService.GetUserByUserNameAsync(UserName);
                    userId = user?.UserId ?? 0;
                }

                // Convert FromDate and ToDate to SQL-compatible strings (yyyy-MM-dd HH:mm:ss)
                string fromDateSql = string.IsNullOrWhiteSpace(FromDate)
                    ? DateTime.UtcNow.AddDays(-7).ToString("yyyy-MM-dd 00:00:00")
                    : DateTime.Parse(FromDate).ToString("yyyy-MM-dd 00:00:00");

                string toDateSql = string.IsNullOrWhiteSpace(ToDate)
                    ? DateTime.UtcNow.ToString("yyyy-MM-dd 23:59:59")
                    : DateTime.Parse(ToDate).ToString("yyyy-MM-dd 23:59:59");

                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrWhiteSpace(FromDate) && !string.IsNullOrWhiteSpace(ToDate))
                {
                    searchKeyValue.Add("DateBetween", $"{fromDateSql}|{toDateSql}");
                }

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                if (user != null)
                {
                    whereFilter.Add(new DataSourceFilter
                    {
                        FilterType = FilterType.Equal,
                        Column = "UserId",
                        ColumnValue = user.UserId
                    });
                }

                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue
                };

                DataSourceResult result = await rcsDeliveryStatisticsService.GetDeliveryBasedUserListForGrid(request, userId, fromDateSql, toDateSql);

                ViewBag.TotalRows = result.Total;

                return PartialView("_IndexGrid", result.Data);
            }
            catch (Exception ex)
            {
                LogException(ex, "GridList", "DeliveryStatistics");
                return View("Error");
            }
        }
        [HttpGet]
        public async Task<IActionResult> ExportUserSummaryCsv(string UserName = "", string FromDate = "", string ToDate = "")
        {
            Users user = null;
            int userId = 0;
            if (!string.IsNullOrWhiteSpace(UserName))
            {
                user = await usersService.GetUserByUserNameAsync(UserName);
                userId = user?.UserId ?? 0;
            }

            string fromDateSql = string.IsNullOrWhiteSpace(FromDate)
                   ? DateTime.UtcNow.AddDays(-7).ToString("yyyy-MM-dd 00:00:00")
                   : DateTime.Parse(FromDate).ToString("yyyy-MM-dd 00:00:00");

            string toDateSql = string.IsNullOrWhiteSpace(ToDate)
                ? DateTime.UtcNow.ToString("yyyy-MM-dd 23:59:59")
                : DateTime.Parse(ToDate).ToString("yyyy-MM-dd 23:59:59");

            var result = await rcsDeliveryStatisticsService.GetDeliveryBasedUserdownload(null, userId, fromDateSql, toDateSql);
            var data = result.Data is IEnumerable<RcsDeliveryBaseUserModel> list
    ? list.ToList()
    : new List<RcsDeliveryBaseUserModel>();


            var csvBuilder = new StringBuilder();
            csvBuilder.AppendLine("UserDetail,Pending,Sent,Delivered,Read,Failed,SMS_Sent,SMS_Delivered,SMS_Expired,SMS_Rejected,SMS_Undelivered,NON_RCS_NO,TotalSubmit");

            foreach (var row in data)
            {
                int total = row.Pending + row.Submitted + row.Delivered + row.ReadMsg + row.Failed +
                            row.SMS_SENT + row.SMS_Delivered + row.NON_RCS_NO + row.SMS_Expired +
                            row.SMS_Rejected + row.SMS_Undelivered;

                csvBuilder.AppendLine($"\"{row.UserDetail?.Replace("-", " > ")}\"," +
                                      $"{row.Pending},{row.Submitted},{row.Delivered},{row.ReadMsg},{row.Failed}," +
                                      $"{row.SMS_SENT},{row.SMS_Delivered},{row.SMS_Expired},{row.SMS_Rejected}," +
                                      $"{row.SMS_Undelivered},{row.NON_RCS_NO},{total}");
            }

            var bytes = Encoding.UTF8.GetBytes(csvBuilder.ToString());
            return File(bytes, "text/csv", $"User_Summary_Report_{DateTime.Now:yyyyMMdd}.csv");
        }


    }
}
