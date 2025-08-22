using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Domain.Commons;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    /// <summary>
    /// Author : [Amey]
    /// Controller responsible for displaying system traffic based on date.
    /// </summary>
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Sms")]
    [Route("[area]/[controller]/[action]")]
    public class SmsSystemTrafficController(IWorkContext workContext, IDeliveryStatisticsService deliveryService, IUsersService usersService) : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Retrieves and returns a list of system traffic data for display in a grid.
        /// </summary>
        /// <param name="startDate">The start date for the data filter in string format.</param>
        /// <param name="page">The page number for pagination.</param>
        /// <param name="rows">The number of rows per page for pagination.</param>
        public async Task<IActionResult> SystemTrafficList(string startDate = "", int page = 1, int? rows = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(startDate))
                {
                    return PartialView("_IndexGrid", Enumerable.Empty<CampaignSummaryModel>());
                }

                DateTime fromDate = DateTime.Parse(startDate);
                DateTime toDate = fromDate.Date.AddDays(1).AddSeconds(-1);
                string fromDateSql = Helper.GetSqlDateTime(fromDate, DateConvertFormat.BeginingOfDay);
                string toDateSql = Helper.GetSqlDateTime(toDate, DateConvertFormat.EndOfDay);

                var user = workContext.CurrentUser;
                if (user != null)
                {
                    IDictionary<string, string> searchKeyValue = new Dictionary<string, string>
            {
                { "DateBetween", startDate + "|" + startDate }
            };

                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
            {
                new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId.ToString() }
            };

                    DataSourceRequest request = new DataSourceRequest
                    {
                        Page = page,
                        Rows = rows ?? 10,
                        WhereFilter = whereFilter,
                        SearchKeyValue = searchKeyValue
                    };

                    var result = user.RoleId == (int)EnumUserRoles.Admin
                        ? await deliveryService.GetListForGridSystemTraffic(request, user.UserId, fromDateSql, toDateSql)
                        : await deliveryService.GetListForGridSystemTrafficReseller(request, user.UserId, user.ParentId, fromDateSql, toDateSql);

                    ViewBag.TotalRows = result.Total;

                    return PartialView("_IndexGrid", result.Data);
                }

                return PartialView("_IndexGrid");
            }
            catch (Exception ex)
            {
                Console.WriteLine("An error occurred: " + ex.Message);
                return View("Error");
            }
        }

        /// <summary>
        /// Retrieves a list of sent SMS reports based on the specified parameters.
        /// </summary>
        /// <param name="page">The page number for pagination (default is 1).</param>
        /// <param name="rows">The number of rows per page (default is null, which implies a default of 10 rows per page).</param>
        /// <param name="SenderId">The sender ID for filtering the sent SMS reports.</param>
        /// <returns>A partial view containing the list of sent SMS reports.</returns>
        [HttpGet]
        public virtual async Task<IActionResult> SentSmsReportList(string SenderId, string Number, string DeliveryStatus, string DLTTemplateId, int page = 1, int? rows = null/*,string fromdate = "",string todate ="", string usern = ""*/)
        {
            // Fetch the value of the 'un' parameter from the query string
            string un = HttpContext.Request.Query["un"].ToString();
            // Fetch the user ID based on the username
            var userEntity = await usersService.GetUserByUserNameAsync(un);

            var fromdate = HttpContext.Request.Query["fromdate"].ToString();
            var todate = HttpContext.Request.Query["todate"].ToString();
            //var usern = HttpContext.Request.Query["usern"].ToString();

            // If values are not provided in the request, retrieve them from session storage
            if (string.IsNullOrEmpty(fromdate))
                fromdate = HttpContext.Session.GetString("fromdate");
            if (string.IsNullOrEmpty(todate))
                todate = HttpContext.Session.GetString("todate");
            //if (string.IsNullOrEmpty(usern))
            //    usern = HttpContext.Session.GetString("usern");

            // Store values in session storage
            HttpContext.Session.SetString("fromdate", fromdate);
            HttpContext.Session.SetString("todate", todate);

            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(SenderId))
                searchKeyValue.Add("SenderId", SenderId);
            if (!string.IsNullOrEmpty(DeliveryStatus))
                searchKeyValue.Add("DeliveryStatus", DeliveryStatus);
            if (!string.IsNullOrEmpty(Number))
                searchKeyValue.Add("Number", Number);
            if (!string.IsNullOrEmpty(DLTTemplateId))
                searchKeyValue.Add("DLTTemplateId", DLTTemplateId);
            if (!string.IsNullOrEmpty(fromdate) && !string.IsNullOrEmpty(todate))
                searchKeyValue.Add("DateBetween", fromdate + "|" + todate);
            if (userEntity != null)
            {
                var userId = userEntity.UserId;

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userEntity.UserId }
                };
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = (page),
                    Rows = (rows ?? 10),
                    SearchKeyValue = searchKeyValue,
                    WhereFilter = whereFilter
                };
                DataSourceResult result = await deliveryService.GetListForGrid_UserSentSmsReport(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_UserSentSmsGrid", result.Data);
                }
                return PartialView("_UserSentSmsGrid", result.Data);
            }
            else
            {
                //ErrorNotification($"Details Not Found", true);
                return View("_UserSentSmsIndex");
            }
        }
    }

}
