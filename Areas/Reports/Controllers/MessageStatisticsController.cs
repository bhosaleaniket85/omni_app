using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using NonFactors.Mvc.Lookup;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Text;
using static OmniApp.Services.Request.MessageStatisticsMediator;

namespace OmniApp.UI.Areas.Reports.Controllers
{
    /// <summary>
    /// Author : Nisha
    /// Controller responsible for managing and displaying reports related to message statistics.
    /// </summary>
    [Authorize(Roles = RoleNames.Admin)]
    [Area("Reports")]
    [Route("[area]/[controller]/[action]")]
    public class MessageStatisticsController(IMediator _mediator, IDbService dbService, IWorkContext workContext, IUsersService usersService, IRoutingService routingService, IDeliveryStatisticsService deliveryStatisticsService, INLogService nLogService) : BaseController
    {
        /// <summary>
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// It will get data according to userId, fromDate and toDate from smsSentBox table
        /// </summary>
        /// <param name="UserName"></param>
        /// <param name="FromDate"></param>
        /// <param name="ToDate"></param>
        /// <returns>Return list of data</returns>
        [HttpPost]
        public async Task<IActionResult> Statistics(string UserName = "", string FromDate = "", string ToDate = "")
        {
            int setUserId = 0;
            if (UserName != "")
            {
                var user = await usersService.GetUserByUserNameAsync(UserName);
                setUserId = user.UserId;
            }
            try
            {
                var getPendingOrSentMessageQuery = new GetPendingAndSentMessagesQuery { UserId = setUserId, FromDate = FromDate, ToDate = ToDate };
                var getPendingOrSentMessageCount = await _mediator.Send(getPendingOrSentMessageQuery);

                var getRouteOrUserQuery = new GetPendingOnRouteAndUserQuery { UserId = setUserId, FromDate = FromDate, ToDate = ToDate };
                var getRouteOrUserCount = await _mediator.Send(getRouteOrUserQuery);

                IEnumerable<int> userId = getRouteOrUserCount.PendingOnUser.Select(i => i.UserId);
                List<string> userName = await deliveryStatisticsService.GetUserNameByUserId(userId);
                IEnumerable<int> routeId = getRouteOrUserCount.PendingOnRoute.Select(i => i.RouteId);
                List<string> routeName = await routingService.GetRouteNameByRouteId(routeId);
                var result = new
                {
                    PendingMessages = getPendingOrSentMessageCount.PendingMessages,
                    SentMessages = getPendingOrSentMessageCount.SentMessages,
                    PendingOnRoute = getRouteOrUserCount.PendingOnRoute,
                    PendingOnUser = getRouteOrUserCount.PendingOnUser,
                    GetDeliverdStatus = getRouteOrUserCount.GetAllSentMessagesByStatus,
                    RouteName = routeName,
                    UserName = userName,
                };
                return Json(result);
            }
            catch (Exception ex)
            {
                ErrorNotification("User does not have admin rights.", true);
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// It will hold the values in the viewBag  
        /// </summary>
        /// <param name="deliveryStatus"></param>
        /// <param name="userId"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <returns>Return values of data</returns>
        [HttpGet]
        public async Task<IActionResult> UsersSentMessagesReport(string deliveryStatus, string userId, string fromDate, string toDate)
        {
            ViewBag.DeliveryStatus = deliveryStatus;
            var decodedUserId = Encoding.UTF8.GetString(Convert.FromBase64String(userId));//encode userId
            int UserId = Convert.ToInt32(decodedUserId);//string to int conversation
            ViewBag.UserId = UserId;
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;
            nLogService.Info("Parameters passed in the sent messages reports include deliveryStatus" + deliveryStatus + ", userId" + UserId + ", fromDate" + fromDate + ", and toDate" + toDate + ".", typeof(MessageStatisticsController));
            return View();
        }

        /// <summary>
        /// This Method Get List Using Default grid list method and Bind in MVC GridView
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="userId">filter by userId</param>
        /// <param name="SenderId">filter by SenderId</param>
        /// <param name="DeliveryStatus">filter by DeliveryStatus</param>
        /// <param name="fromDate">filter by fromDate</param>
        /// <param name="toDate">filter by toDate</param>
        /// <returns>Return Route List</returns>
        //[HttpGet]
        //public virtual async Task<IActionResult> GetUserMessageList(Int32? page, Int32? rows, int userId = 0, string SenderId = "", string DeliveryStatus = "", string fromDate = "", string toDate = "")
        //{
        //    var user = await usersService.GetByIdAsync(userId);
        //    if (user != null)
        //    {
        //        IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
        //        if (!string.IsNullOrEmpty(SenderId))
        //            searchKeyValue.Add("SenderId", SenderId);
        //        if (!string.IsNullOrEmpty(DeliveryStatus))
        //            searchKeyValue.Add("DeliveryStatus", DeliveryStatus);
        //        if (!string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
        //            searchKeyValue.Add("DateBetween", fromDate + "|" + toDate);
        //        List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
        //        if (user.RoleId != (int)EnumUserRoles.Admin)
        //        {
        //            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId });
        //        }
        //        else
        //        {
        //            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });
        //        }
        //        DataSourceRequest requests = new DataSourceRequest { Page = (page - 1 ?? 0), Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
        //        DataSourceResult result = await deliveryStatisticsService.GetDeliveryStatusListForGrid(requests);
        //        ViewBag.TotalRows = result.Total;
        //        if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        //        {
        //            return PartialView("_IndexGrid", result.Data);
        //        }
        //        return PartialView("_IndexGrid", result.Data);
        //    }
        //    else
        //    {
        //        ErrorNotification("User not found.", true);
        //        return PartialView("_IndexGrid");
        //    }
        //}

        [HttpGet]
        public virtual async Task<IActionResult> GetUserMessageList(int? page, int? rows, int? userId, string SenderId = "", string DeliveryStatus = "", string fromDate = "", string toDate = "")
        {
            // Retrieve userId from session if not present in request
            if (!userId.HasValue || userId <= 0)
            {
                return PartialView("_IndexGrid", new List<SmsSentBoxMISViewModel>()); // Return empty grid instead of error
            }

            var user = await usersService.GetByIdAsync(userId.Value);
            if (user == null)
            {
                return PartialView("_IndexGrid", new List<SmsSentBoxMISViewModel>()); // No error, just return empty result
            }

            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(SenderId))
                searchKeyValue.Add("SenderId", SenderId.Trim());
            if (!string.IsNullOrEmpty(DeliveryStatus))
                searchKeyValue.Add("DeliveryStatus", DeliveryStatus);
            if (!string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
                searchKeyValue.Add("DateBetween", fromDate + "|" + toDate);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            if (user.RoleId != (int)EnumUserRoles.Admin)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId.Value });
            }
            else
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });
            }

            int currentPage = page.HasValue && page.Value > 0 ? page.Value : 1;

            DataSourceRequest requests = new DataSourceRequest
            {
                Page = currentPage,
                Rows = rows ?? 10,
                SearchKeyValue = searchKeyValue,
                WhereFilter = whereFilter
            };

            DataSourceResult result = await deliveryStatisticsService.GetDeliveryStatusListForGrid(requests);
            ViewBag.TotalRows = result.Total;
            ViewBag.UserId = userId;
            ViewBag.DeliveryStatus = DeliveryStatus;
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;

            return PartialView("_IndexGrid", result.Data);
        }
        /// <summary>
        /// Author :  Nisha 
        /// This LookupFilter Method Gives User's Name suggestions List From one or two words typed for AutoComplete feature
        /// <param name="filter">filter</param>
        /// <returns>Return User Names list</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(dbService, workContext);
            lookup.Filter = filter;

            return Json(lookup.GetData());
        }

    }
}