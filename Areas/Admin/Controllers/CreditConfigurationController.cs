using MailChimp.Net.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.EmailTemplateModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using RazorLight;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class CreditConfigurationController(IWorkContext workContext, ICreditHistoryService creditHistoryService, IUserWalletBalanceService userWalletBalanceService, IUsersService usersService, IEmailNotificationSendingService emailNotificationSendingService, INLogService nLogService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index(int userId)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            ViewBag.UserId = userId;
            //var user = await usersService.GetByIdAsync(userId);
            ViewBag.CurrencySymbol = CurrencyHelper.GetCurrencySymbol(userFromSession.CurrencySymbol);
            ViewBag.RoleId = userFromSession.RoleId;
            return View();
        }

        /// <summary>
        /// Author :  Nisha
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="UserName">UserName</param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> UserCreditList(int page = 1, int? rows = null, string UserName = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(UserName))
                    searchKeyValue.Add("UserName", UserName);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), WhereFilter = whereFilter };
                DataSourceResult result = await creditHistoryService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                return PartialView("_IndexGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("Index");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetUserWalletBalance(int userId)
        {
            var userWalletBalance = await userWalletBalanceService.GetByUserIdAsync(userId);

            decimal totalWallet = userWalletBalance.Sum(item => item.WalletBalance);
            decimal totalOversell = userWalletBalance.Sum(item => item.OversellBalance);
            //if (userFromSession.RoleId == 3)
            //{
            //    return Json(new
            //    {
            //        WalletBalance = totalWallet.ToString("F4"),
            //        OversellBalance = "0.0000"
            //    });
            //}
            return Json(new
            {
                WalletBalance = totalWallet.ToString("F4"),
                OversellBalance = totalOversell.ToString("F4")
            });
        }
        /// <summary>
        /// Author :  Nisha
        /// It will transfer the credit in user account
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TransferCredit(CreditHistory model)
        {
            //Get current login user
            var currentUser = workContext.CurrentUser;
            string msg = "";
            //Get user from session
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);

            model.UserId = userFromSession.UserId;
            model.TransferDate = DateTime.Now;
            model.CreditedByUserId = currentUser.UserId;
            bool isCreditAdded = false;

            if (model.Credits == 0)
            {
                msg = "User Credits found zero(0).";
                return Json(new { error = true, message = msg });
            }
            if (model.UserId == 0 && model.CreditedByUserId == 0)
            {
                msg = "User not found.";
                return Json(new { error = true, message = msg });
            }
            if (currentUser.RoleId == (int)EnumUserRoles.Reseller)
            {
                var lastTrnsactionDoneOn = await creditHistoryService.GetLastTransactionHistory(model.UserId, model.CreditType);
                if (lastTrnsactionDoneOn != null)
                {
                    if (lastTrnsactionDoneOn.TransferDate >= DateTime.Now.AddSeconds(-30))
                    {
                        msg = "You can not transfer balance to same user with in 30 seconds.";
                        return Json(new { error = true, message = msg });
                    }
                }
                if (currentUser.UserId == userFromSession.UserId)
                {
                    msg = "You can not transfer balance to your own account.";
                    return Json(new { error = true, message = msg });
                }
                decimal currentLoginUserAvailableCredit = 0;
                
               currentLoginUserAvailableCredit = await userWalletBalanceService.GetAvailableOverSellingCredits(currentUser.UserId);
                //currentLoginUserAvailableCredit = await userWalletBalanceService.GetAvailableCredits(currentUser.UserId);
                if (currentLoginUserAvailableCredit > model.Credits)
                {
                    if (model.Credits <= 0)
                    {
                        decimal userAccountCredit = 0;
                        userAccountCredit = await userWalletBalanceService.GetAvailableCredits(model.UserId);
                        if (-model.Credits <= userAccountCredit)
                        {
                            //if (string.IsNullOrEmpty(model.Remarks))
                            //{
                            //    model.Remarks = "RollBack";
                            //}
                            decimal availableCredits = 0;
                            availableCredits = await userWalletBalanceService.AddCreditToUserAccount(model.UserId, model.CreditedByUserId, model.Credits, model.CreditType, model.Remarks);
                            await userWalletBalanceService.AddCreditToUserAccount(model.CreditedByUserId, model.UserId, -model.Credits, (int)EnumWalletBalanceType.Virtual, model.Remarks);
                            msg = "Transactional balance successfully added to user account.";
                            await SendCreditActionEmail(model);
                            return Json(new { success = true, message = msg });
                        }
                        else
                        {
                            msg = "You can not rollback credit more then " + userAccountCredit;
                            return Json(new { error = true, message = msg });
                        }
                    }
                    else
                    {
                        //if (string.IsNullOrEmpty(model.Remarks))
                        //{
                        //    model.Remarks = "RollBack";
                        //}
                        await userWalletBalanceService.AddCreditToUserAccount(model.UserId, model.CreditedByUserId, model.Credits, model.CreditType, model.Remarks);
                        await userWalletBalanceService.AddCreditToUserAccount(model.CreditedByUserId, model.UserId, -model.Credits, (int)EnumWalletBalanceType.Virtual, model.Remarks);
                        string userName = await usersService.GetUserNameByUserId(model.UserId);
                        model.IpAddress = HttpContext.Connection.RemoteIpAddress.ToString();
                        msg = model.Credits + " credits added successfully to user " + userName;
                        // Convert model to JSON 
                        var jsondata = System.Text.Json.JsonSerializer.Serialize(model);
                        // Log the JSON data 
                        nLogService.Info(jsondata, typeof(CreditConfigurationController));
                        await SendCreditActionEmail(model);
                        return Json(new { success = true, message = msg });
                    }
                }
                else
                {
                    msg = "You don't have an sufficient balance to transfer.";
                    return Json(new { error = true, message = msg });
                }
            }
            else if (currentUser.RoleId == (int)EnumUserRoles.Admin)
            {
                //if (string.IsNullOrEmpty(model.Remarks))
                //{
                //    model.Remarks = "Free";
                //}
                await userWalletBalanceService.AddCreditToUserAccount(model.UserId, model.CreditedByUserId, model.Credits, model.CreditType, model.Remarks);
                string userName = await usersService.GetUserNameByUserId(model.UserId);
                msg = model.Credits + "credits added successfully to user " + userName;

                await SendCreditActionEmail(model);

                return Json(new { success = true, message = msg });
            }
            else
            {
                msg = "You are not authorized to transfer balance.";
                return Json(new { error = true, message = msg });
            }
        }
        /// <summary>
        /// Author : Roshni
        /// Sends a credit update notification email to the user based on the credit history action.
        /// </summary>
        /// <param name="model">The credit history model containing details of the credit or debit action.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This method performs the following actions:
        /// <list type="number">
        /// <item><description>Retrieves the user by <c>model.UserId</c>.</description></item>
        /// <item><description>Retrieves the reseller (credited by) using <c>model.CreditedByUserId</c>.</description></item>
        /// <item><description>Gets the current available credit balance of the user.</description></item>
        /// <item><description>Prepares the <c>CreditTransferEmailModel</c> with required email data.</description></item>
        /// <item><description>Renders the email body using a Razor template.</description></item>
        /// <item><description>Sends the email via the <c>emailSender</c> service.</description></item>
        /// </list>
        /// </remarks>
        private async Task SendCreditActionEmail(CreditHistory model)
        {
            var data = await userWalletBalanceService.GetByUserIdAsync(model.UserId);
            var balance = data.FirstOrDefault()?.WalletBalance ?? 0;
            string creditAction = model.Credits > 0 ? "Credited" : "Debited";
            string creditType = ((EnumWalletBalanceType)model.CreditType).ToString();
            var overSellBalance = data.FirstOrDefault()?.OversellBalance ?? 0;

            _ = Task.Run(async () =>
             {
                 await emailNotificationSendingService.SendCreditTransferActionEmailAsync(model.UserId, creditAction,creditType ,model.Credits, balance,overSellBalance, model.Remarks);
             });
        }
        #region CommenttedCode
        //public async Task<IActionResult> TransferCredit(CreditHistory model)
        //{
        //    //Get current login user
        //    var currentUser = workContext.CurrentUser;
        //    string msg = "";
        //    //Get user from session
        //    var userFromSessionJson = HttpContext.Session.GetString("SetUser");
        //    Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);

        //    model.UserId = userFromSession.UserId;
        //    model.TransferDate = DateTime.Now;
        //    model.CreditedByUserId = currentUser.UserId;
        //    bool isCreditAdded = false;

        //    if (model.Credits == 0)
        //    {
        //        msg = "User Credits found zero(0).";
        //        return Json(new { error = true, message = msg });
        //    }
        //    if (model.UserId == 0 && model.CreditedByUserId == 0)
        //    {
        //        msg = "User not found.";
        //        return Json(new { error = true, message = msg });
        //    }
        //    if (currentUser.RoleId == (int)EnumUserRoles.Reseller)
        //    {
        //        var lastTrnsactionDoneOn = await creditHistoryService.GetLastTransactionHistory(model.UserId, model.CreditType);
        //        if (lastTrnsactionDoneOn != null)
        //        {
        //            if (lastTrnsactionDoneOn.TransferDate >= DateTime.Now.AddMinutes(-5))
        //            {
        //                msg = "You can not transfer balance to same user with in 5 minutes.";
        //                return Json(new { error = true, message = msg });
        //            }
        //            //if (lastTrnsactionDoneOn.FromUserId == currentUser.UserId)
        //            //{
        //            //    msg = "You already transfer balance to '" + await usersService.GetUserNameByUserId(model.ToUserId) + "' for the '" + (EnumCreditType)model.CreditType + "' .";
        //            //    return Json(new { error = true, message = msg });
        //            //}
        //        }
        //        if (currentUser.UserId == userFromSession.UserId)
        //        {
        //            msg = "You can not transfer balance to your own account.";
        //            return Json(new { error = true, message = msg });
        //        }
        //        decimal currentLoginUserAvailableCredit = 0;
        //        currentLoginUserAvailableCredit = await userWalletBalanceService.GetAvailableCredits(currentUser.UserId);
        //        if (currentLoginUserAvailableCredit > model.Credits)
        //        {
        //            if (model.Credits <= 0)
        //            {
        //                decimal userAccountCredit = 0;
        //                userAccountCredit = await userWalletBalanceService.GetAvailableCredits(model.UserId);
        //                if (-model.Credits <= userAccountCredit)
        //                {
        //                    if (string.IsNullOrEmpty(model.Remarks))
        //                    {
        //                        model.Remarks = "RollBack";
        //                    }
        //                    decimal availableCredits = 0;
        //                    availableCredits = await userWalletBalanceService.AddCreditToUserAccount(model.UserId, model.CreditedByUserId, model.Credits, model.CreditType, model.Remarks);
        //                    await userWalletBalanceService.AddCreditToUserAccount(model.CreditedByUserId, model.UserId, -model.Credits, model.CreditType, model.Remarks);
        //                    msg = "Transactional balance successfully added to user account.";
        //                    return Json(new { success = true, message = msg });
        //                }
        //                else
        //                {
        //                    msg = "You can not rollback credit more then " + userAccountCredit;
        //                    return Json(new { error = true, message = msg });
        //                }
        //            }
        //            else
        //            {
        //                if (string.IsNullOrEmpty(model.Remarks))
        //                {
        //                    model.Remarks = "RollBack";
        //                }
        //                await userWalletBalanceService.AddCreditToUserAccount(model.UserId, model.CreditedByUserId, model.Credits, model.CreditType, model.Remarks);
        //                await userWalletBalanceService.AddCreditToUserAccount(model.CreditedByUserId, model.UserId, -model.Credits, model.CreditType, model.Remarks);
        //                string userName = await usersService.GetUserNameByUserId(model.UserId);
        //                model.IpAddress = HttpContext.Connection.RemoteIpAddress.ToString();
        //                msg = model.Credits + " credits added successfully to user " + userName;
        //                // Convert model to JSON 
        //                var jsondata = System.Text.Json.JsonSerializer.Serialize(model);
        //                // Log the JSON data 
        //                await nLogService.Info(jsondata, typeof(CreditConfigurationController));
        //                return Json(new { success = true, message = msg });
        //            }
        //        }
        //        else
        //        {
        //            msg = "You don't have an sufficient balance to transfer.";
        //            return Json(new { error = true, message = msg });
        //        }
        //    }
        //    else if (currentUser.RoleId == (int)EnumUserRoles.Admin)
        //    {
        //        if (string.IsNullOrEmpty(model.Remarks))
        //        {
        //            model.Remarks = "Free";
        //        }
        //        await userWalletBalanceService.AddCreditToUserAccount(model.UserId, model.CreditedByUserId, model.Credits, model.CreditType, model.Remarks);
        //        string userName = await usersService.GetUserNameByUserId(model.UserId);
        //        msg = model.Credits + "credits added successfully to user " + userName;
        //        return Json(new { success = true, message = msg });
        //    }
        //    else
        //    {
        //        msg = "You are not authorized to transfer balance.";
        //        return Json(new { error = true, message = msg });
        //    }
        //}
        #endregion
    }
}