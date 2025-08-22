using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using NonFactors.Mvc.Lookup;
using OmniApp.Common;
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
using System.Linq.Dynamic.Core;
using Wangkanai.Extensions;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace OmniApp.UI.Areas.Reports.Controllers
{
    /// <summary>
    /// Author : Nisha
    /// Controller responsible for managing and displaying reports according to searched parameters from the live and archive tables.
    /// </summary>
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Reports")]
    [Route("[area]/[controller]/[action]")]
    public class DeliveryBaseUserRefundController(IWorkContext workContext, IDbService dbService, IUsersService usersService, IDeliveryStatisticsService deliveryStatisticsService, IUserWalletBalanceService smsWalletBalanceService, INLogService nLogService) : BaseController
    {
        /// <summary>
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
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

        /// <summary>
        /// This Method Get List Using Default grid list method and Bind in MVC Gridview
        /// </summary>
        /// <param name="UserName">filter by UserName</param>
        /// <param name="FromDate">filter by FromDate</param>
        /// <param name="ToDate">filter by ToDate</param>
        /// <param name="TableName">filter by TableName</param>
        /// <param name="SmsType">filter by SmsType</param>
        /// <returns>Return Grid List</returns>
        public virtual async Task<IActionResult> GridList(string UserName = "", string FromDate = "", string ToDate = "", string TableName = "", string SmsType = "", bool isUserWiseRefund = false)
        {
            Users user = null;
            if (UserName != null)
            {
                user = await usersService.GetUserByUserNameAsync(UserName);
            }
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(FromDate) && !string.IsNullOrEmpty(ToDate))
                searchKeyValue.Add("DateBetween", FromDate + "|" + ToDate);
            if (!string.IsNullOrEmpty(SmsType))
                searchKeyValue.Add("SmsType", SmsType);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            if (user != null)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
            }
            DataSourceRequest request = new DataSourceRequest { SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await deliveryStatisticsService.GetDeliveryBasedUserListForGrid(request, TableName, isUserWiseRefund);
            //For showinf tabename
            //var deliveryBaseRefundViewModels = result.Data.Cast<DeliveryBaseRefundViewModel>().ToList();
            //if (deliveryBaseRefundViewModels.Any())
            //{
            //    ViewBag.TableName = deliveryBaseRefundViewModels.First().TableName;
            //}
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// This Method used for update the user credits based on parameters
        /// </summary>
        /// <param name="userIds">Filter by userIds</param>
        /// <param name="smsType">Filter by smsType</param>
        /// <param name="deliveryStatuses">Filter by deliveryStatuses</param>
        /// <param name="statusCounts">Filter by statusCounts</param>
        /// <returns> </returns>
        [HttpPost]
        public async Task<IActionResult> UpdateUserCredit(int userIds, int smsType, List<string> deliveryStatuses, List<int> statusCounts)
        {
            var user = workContext.CurrentUser;
            //EnumCreditType smsTypes = (EnumCreditType)smsType;
            int totalCrediToRollback = 0;
            if (statusCounts.Count > 0)
            {
                totalCrediToRollback = statusCounts.Sum();
            }
            decimal availableCredits = await smsWalletBalanceService.AddCreditToUserAccount(userIds, user.UserId, totalCrediToRollback, smsType, "");
            nLogService.Info("Update user credit with UserId " + userIds + " and Credits " + availableCredits + " or updated by UserId " + user.UserId, typeof(DeliveryBaseUserRefundController));

            TempData["SuccessMsg"] = "Credit has been added to user account.";
            return Json(new { success = true });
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
