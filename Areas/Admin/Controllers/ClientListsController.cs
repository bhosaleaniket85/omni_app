using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Domain.WalletModel;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class ClientListsController(IWorkContext workContext, IUsersService usersService, IUserWalletBalanceService smsWalletBalanceService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return View();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from USer Table and Bind in MVC Grid view
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="UserName">Filter by UserName</param>
        /// <param name="MobileNumber">filter by MobileNumber</param>
        /// <returns>Return User List</returns>
        [HttpGet]
        public virtual async Task<ActionResult> UserList(int page , int? rows = null, string UserName = "", string MobileNumber = "")
        {
            var user = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(UserName))
                searchKeyValue.Add("UserName", UserName);
            if (!string.IsNullOrEmpty(MobileNumber))
                searchKeyValue.Add("MobileNumber", MobileNumber);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            if (user.RoleId == (int)EnumUserRoles.Admin)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.GreaterThen, Column = "UserId", ColumnValue = user.UserId });
            }
            else
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "ParentId", ColumnValue = user.UserId });
            }
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await usersService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Nisha
        /// Get ClientWallet Detail By userId from UserWalletBalance Table
        /// </summary>
        /// <param name="userId"></param>
        /// <returns>Return ClientWallet Detail Model</returns>
        [HttpPost]
        public async Task<IActionResult> ClientWalletInfo(int userId)
        {
            try
            {
                if (userId > 0)
                {
                    var walletData = await smsWalletBalanceService.GetByUserIdAsync(userId);
                    var model = new WalletData
                    {
                        InboundCredit = walletData.Select(x => x.WalletBalance).FirstOrDefault(),
                        OutboundCredit = walletData.Select(x => x.WalletBalance).FirstOrDefault(),
                        MisscallCredit = walletData.Select(x => x.WalletBalance).FirstOrDefault(),
                        ClickToCallCredit = walletData.Select(x => x.WalletBalance).FirstOrDefault()
                    };
                    return PartialView("_ClientWalletsInfo", model);
                }
                else
                {
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return RedirectToAction("Index");
            }
        }
    }
}