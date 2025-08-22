using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Authorize]
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class RcsSystemTrafficController(IWorkContext workContext, IRCSDeliveryStatisticsService deliveryService, IUsersService usersService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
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
                LogException(ex, "SystemTrafficList", "DeliveryStatistics");
                return View("Error");
            }
        }
        [HttpGet]
        public virtual async Task<IActionResult> SentRcsReportList(string AgentName, string Number, string DeliveryStatus, string DLTTemplateId, int page = 1, int? rows = null/*,string fromdate = "",string todate ="", string usern = ""*/)
        {
            try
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
                if (!string.IsNullOrEmpty(AgentName))
                    searchKeyValue.Add("AgentName", AgentName);
                if (!string.IsNullOrEmpty(DeliveryStatus))
                    searchKeyValue.Add("DeliveryStatus", DeliveryStatus);
                if (!string.IsNullOrEmpty(Number))
                    searchKeyValue.Add("Number", Number);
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
                    DataSourceResult result = await deliveryService.GetListForGrid_UserSentRcsReport(request);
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
            catch (Exception ex)
            {
                LogException(ex, "SentRcsReportList", "DeliveryStatistics");
                throw;
            }
        }
    }
}
