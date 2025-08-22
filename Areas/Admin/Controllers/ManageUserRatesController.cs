using MailChimp.Net.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using NonFactors.Mvc.Lookup;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.RCSModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.LoggerService;
using OmniApp.Services.PriceServices;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Areas.Client.Controllers;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using Serilog;
using Wangkanai;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class ManageUserRatesController : BaseController
    {
        private readonly IWorkContext _workContext;
        private readonly IDbService _dbService;
        private readonly IUsersService _usersService;
        private readonly INLogService _nLogService;
        private readonly ICreditHistoryService _creditHistoryService;
        private readonly ICountryService _countryService;
        private readonly IMarginRuleService _marginRuleService;
        private readonly IUserWalletBalanceService _userWalletBalanceService;
        private readonly IPricingEngineService _pricingEngineService;
        private readonly Lazy<Task<List<Users>>> _usersLazy;
        private readonly Lazy<Task<IEnumerable<Countries>>> _countriesLazy;


        public ManageUserRatesController(IWorkContext workContext, IDbService dbService, IUsersService usersService, INLogService nLogService, ICreditHistoryService creditHistoryService,
      ICountryService countryService, IMarginRuleService marginRuleService, IUserWalletBalanceService userWalletBalanceService, IPricingEngineService pricingEngineService)
        {
            _workContext = workContext;
            _dbService = dbService;
            _usersService = usersService;
            _nLogService = nLogService;
            _creditHistoryService = creditHistoryService;
            _countryService = countryService;
            _marginRuleService = marginRuleService;
            _userWalletBalanceService = userWalletBalanceService;
            _pricingEngineService = pricingEngineService;
            _usersLazy = new Lazy<Task<List<Users>>>(() => _creditHistoryService.GetUserByUserIdOrParentId(_workContext.CurrentUser.UserId));
            _countriesLazy = new Lazy<Task<IEnumerable<Countries>>>(() => _countryService.GetAllAsync());
        }

        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            int currentUserId = _workContext.CurrentUser.UserId;
            //List<Users> users = await _creditHistoryService.GetUserByUserIdOrParentId(currentUserId);

            var users = await _usersLazy.Value;
            var countries = await _countriesLazy.Value;


            ViewBag.UserNames = users.Select(user => new SelectListItem
            {
                Value = user.UserId.ToString(),
                Text = user.UserName
            }).ToList();

            //IEnumerable<Countries> countries = await _countryService.GetAllAsync();


            ViewBag.Countries = countries.Select(country => new SelectListItem
            {
                Value = country.CountryISO,
                Text = $@"+{(country.CountryCode)}  {country.CountryName}  [{country.CountryISO}]"
            }).ToList();

            //Get userId from session

            string userIdFromSession = HttpContext.Session.GetString("RedirectUserId");
            if (userIdFromSession != null)
            {
                int userId = JsonConvert.DeserializeObject<int>(userIdFromSession);
                ViewBag.UserId = userId;
            }
            //Get userName from session
            string userName = HttpContext.Session.GetString("RedirectUserName");
            if (userName != null)
            {
                //var userFromSessionJson = HttpContext.Session.GetString("SetUser");
                //clear searched user session
                //HttpContext.Session.Remove("SetUser");
                ViewBag.UserName = userName;
            }
            //Is page redirected or not get from session
            bool isRedirectPage = bool.TryParse(HttpContext.Session.GetString("RedirectValue"), out var result) && result;
            if (isRedirectPage)
            {
                ViewBag.RedirectValue = isRedirectPage;
            }
            return View();
        }

        /// <summary>
        /// Author :  Nisha
        /// This method store the data in session and pass into the index method
        /// </summary>
        /// <param name="HiddenUserId"></param>
        /// <returns>Redirect to Index</returns>
        [HttpPost]
        public async Task<IActionResult> IndexData(int HiddenUserId)
        {
            bool isRedirectPage = false;
            if (HiddenUserId > 0)
            {
                HttpContext.Session.SetString("RedirectUserId", HiddenUserId.ToString());
                var user = await _usersService.GetByIdAsync(HiddenUserId);
                HttpContext.Session.SetString("RedirectUserName", user.UserName.ToString());
                isRedirectPage = true;
            }
            HttpContext.Session.SetString("RedirectValue", isRedirectPage.ToString());
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Author :  Nisha
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="CreditType"></param>
        /// <param name="UserName"></param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetUserRateList(string UserName = "")
        {
            string line = "1";
            try
            {
                //Get logIn user
                var currentUser = _workContext.CurrentUser;
                if (!string.IsNullOrWhiteSpace(UserName))
                {
                    line += "-2";
                    var user = await _usersService.GetUserByUserNameAsync(UserName);
                    if (user == null)
                        return PartialView("_AddOrEditUserRates", null);
                    line += "-3";

                    bool isAdmin = currentUser.RoleId == (int)EnumUserRoles.Admin;
                    bool isParent = currentUser.UserId == user.ParentId;
                    line += "-4";
                    if (!isAdmin && !isParent)
                        return PartialView("_AddOrEditUserRates", null);
                    line += "-5";
                    // Restrict to the specific user
                    var result = await _marginRuleService.GetAllUserRatesAsync(user.UserId);
                    line += "-6";
                    if (result != null && result.Channels != null && result.Channels.Count > 0)
                    {
                        line += "-7"; result.UserId = user.UserId;
                        return PartialView("_AddOrEditUserRates", result);
                    }
                    else
                    {
                        line += "-8";
                        result = await _marginRuleService.GetAllUserRatesAsync(_workContext.CurrentUser.UserId);
                        line += "-9";
                        if (result != null && result.Channels != null && result.Channels.Count > 0)
                        {
                            line += $"-10(Price_Channels: {result?.Channels?.Count ?? 0})";
                            result.UserId = user.UserId;
                            foreach (var item in result.Channels)
                            {
                                if (item.CountryRates != null && item.CountryRates.Count > 0)
                                {
                                    item.CountryRates.ForEach(r => { r.MarginRuleId = 0; r.CostPrice = r.SellingPrice; });
                                }
                            }
                        }
                        line += "-11";
                        return PartialView("_AddOrEditUserRates", result);
                    }
                }
                else
                {
                    line += "-12";
                    return StatusCode(404, "User not found!");
                }

            }
            catch (Exception ex)
            {
                line += "-13";
                LogException(ex, "UserRateList", "ManageUserRates");
                return StatusCode(500, "Server error occurred");
            }
            finally
            {
                Log.Error("ManageUserRates::GetUserRateList: Line : " + line);
            }
        }


        /// <summary>
        /// Author :  Nisha
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="CreditType"></param>
        /// <param name="UserName"></param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> UserRateList(int page = 1, int? rows = null, string CreditType = "", string UserName = "", bool IsRedirectPage = false)
        {

            try
            {
                //Get logIn user
                var currentUser = _workContext.CurrentUser;
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();

                if (!string.IsNullOrWhiteSpace(UserName))
                {
                    searchKeyValue.Add("UserName", UserName);

                    var user = await _usersService.GetUserByUserNameAsync(UserName);
                    if (user == null)
                        return PartialView("_RcsUserRatesIndexGrid", null);

                    bool isAdmin = currentUser.RoleId == (int)EnumUserRoles.Admin;
                    bool isParent = currentUser.UserId == user.ParentId;

                    if (!isAdmin && !isParent)
                        return PartialView("_RcsUserRatesIndexGrid", null);

                    // Restrict to the specific user
                    whereFilter.Add(new DataSourceFilter
                    {
                        FilterType = FilterType.Equal,
                        Column = "UserId",
                        ColumnValue = user.UserId
                    });
                }
                else
                {
                    if (currentUser.RoleId != (int)EnumUserRoles.Admin)
                    {
                        var currentUserIds = await _usersService.GetUserIdsByParentId(currentUser.UserId);
                        if (!currentUserIds.Any())
                            return PartialView("_RcsUserRatesIndexGrid", null);

                        whereFilter.Add(new DataSourceFilter
                        {
                            FilterType = FilterType.In,
                            Column = "UserId",
                            ColumnValue = string.Join(",", currentUserIds)
                        });
                    }
                }

                var request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    SearchKeyValue = searchKeyValue,
                    WhereFilter = whereFilter
                };

                var result = await _marginRuleService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;

                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_RcsUserRatesIndexGrid", result.Data);
                }

                return PartialView("_RcsUserRatesIndexGrid", result.Data);

            }
            catch (Exception ex)
            {
                LogException(ex, "UserRateList", "ManageUserRates");
                return StatusCode(500, "Server error occurred");
            }

            //return PartialView("_RcsUserRatesIndexGrid", result.Data);
            //if (IsRedirectPage)
            //{
            //    //Get user from session
            //    var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            //    Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);//4
            //    IEnumerable<int> userIds = await usersService.GetUserIdsByParentId(userFromSession.UserId);//4
            //    string userIdsString = string.Join(", ", userIds);
            //    if (UserName != "")
            //    {
            //        var user = await usersService.GetUserByUserNameAsync(UserName);//4
            //        string userIdString = user.UserId.ToString();
            //        if (userFromSession.ParentId == user.UserId)
            //        {
            //            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
            //        }
            //    }
            //    else
            //    {
            //        whereFilter.Add(new DataSourceFilter { FilterType = FilterType.In, Column = "UserId", ColumnValue = currentUserIdsString });//Show only admin and admin's users
            //    }
            //}
            //else
            //{
            //    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.In, Column = "UserId", ColumnValue = currentUserIdsString });//Show only admin and admin's users
            //}
        }

        /// <summary>
        /// Author :  Nisha
        /// Get the records By Id from the Table
        /// </summary>
        /// <param name="userRateId"></param>
        /// <returns>Return model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetUserRate(int userRateId)
        {
            var model = await _marginRuleService.GetByIdAsync(userRateId);

            var users = await _usersLazy.Value;
            var countries = await _countriesLazy.Value;

            //int currentUserId = _workContext.CurrentUser.UserId;
            //List<Users> users = await _creditHistoryService.GetUserByUserIdOrParentId(currentUserId);
            ViewBag.UserNames = users.Select(user => new SelectListItem
            {
                Value = user.UserId.ToString(),
                Text = user.UserName,
                Selected = user.UserId == model.UserId
            }).ToList();

            //IEnumerable<Countries> countries = await _countryService.GetAllAsync();
            ViewBag.Countries = countries.Select(country => new SelectListItem
            {
                Value = country.CountryISO,
                Text = $@"+{(country.CountryCode)}  {country.CountryName}  [{country.CountryISO}]",
                Selected = country.CountryISO == model.CountryCode
            }).ToList();

            ViewMarginRulesWithData viewMarginRules = new ViewMarginRulesWithData
            {
                BasePrice = 0,
                Channel = model.Channel,
                ChannelType = model.ChannelType,
                CountryCode = model.CountryCode,
                CountryISO = model.CountryCode,
                CountryName = "",
                Currency = model.Currency,
                LastModified = model.LastModified,
                MarginRuleId = model.MarginRuleId,
                MarginType = model.MarginType,
                MarginValue = model.MarginValue,
                SellingPrice = 0,
                UserId = model.UserId,
                UserName = ""
            };
            return PartialView("_AddOrEditRates", viewMarginRules);
        }

        /// <summary>
        /// Author :  Nisha
        /// It will add or edit the records from the Table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> SaveUserRates(PricingPlanViewModel model)
        {
            var currentUser = _workContext.CurrentUser;
            try
            {
                if (model == null)
                {
                    return Json(new { success = false, message = $"Invalid price list details." });
                }

                //foreach (var channel in model.Channels)
                //{
                //    decimal marginValue = channel.MarginValue;

                //    if (marginValue <= 0)
                //    {
                //        return Json(new { success = false, message = $"Invalid {channel.Channel} channel margin value." });
                //    }

                //    foreach (var rates in channel.CountryRates)
                //    {
                //        var marginRule = await _marginRuleService.GetByIdAsync(rates.MarginRuleId);
                //        if (marginRule == null)
                //        {
                //            continue; // Or handle missing rules
                //        }

                //        // Determine new value based on MarginType
                //        decimal newValue = channel.MarginType == EnumMarginType.FixedPrice
                //            ? rates.SellingPrice
                //            : marginValue;

                //        string newType = channel.MarginType.ToString();

                //        // Only update if something actually changed
                //        if (marginRule.MarginValue != newValue || marginRule.MarginType != newType)
                //        {
                //            marginRule.MarginValue = newValue;
                //            marginRule.MarginType = newType;
                //            marginRule.LastModified = DateTime.UtcNow;

                //            await _marginRuleService.UpdateAsync(marginRule);
                //        }
                //    }
                //}
                //await _pricingEngineService.ResetUserPriceData();
                //return Json(new { success = true, message = $"All price lists updated successfully." });

                foreach (var channel in model.Channels)
                {
                    decimal maringValue = channel.MarginValue;
                    switch (channel.MarginType)
                    {
                        case EnumMarginType.MarginOnPrice:
                        case EnumMarginType.PercentOnPrice:
                            if (maringValue >= 0)
                            {
                                foreach (var rates in channel.CountryRates)
                                {
                                    var marginRules = await _marginRuleService.GetByIdAsync(rates.MarginRuleId);
                                    if (marginRules != null)
                                    {
                                        if (marginRules.MarginValue != maringValue || marginRules.MarginType != channel.MarginType.ToString())
                                        {
                                            marginRules.MarginValue = maringValue;
                                            marginRules.LastModified = DateTime.Now;
                                            marginRules.MarginType = channel.MarginType.ToString();
                                            await _marginRuleService.UpdateAsync(marginRules);
                                        }
                                    }
                                    else
                                    {
                                        var decodedMarginRules = Uri.UnescapeDataString(rates.MarginRules);
                                        var parentRates = JsonHelper.FromJson<ViewMarginRulesWithData>(decodedMarginRules);
                                        marginRules = new MarginRules();
                                        marginRules.MarginValue = maringValue;
                                        marginRules.Currency = parentRates.Currency;
                                        marginRules.Channel = parentRates.Channel;
                                        marginRules.ChannelType = parentRates.ChannelType;
                                        marginRules.CountryCode = parentRates.CountryISO;
                                        marginRules.LastModified = DateTime.Now;
                                        marginRules.MarginType = channel.MarginType.ToString();
                                        marginRules.UserId = model.UserId;
                                        await _marginRuleService.AddAsync(marginRules);
                                    }
                                }
                            }
                            else
                            {
                                return Json(new { success = false, message = $"Invalid {channel.Channel.ToString()} chnnel margin value." });
                            }
                            break;
                        case EnumMarginType.FixedPrice:
                            foreach (var rates in channel.CountryRates)
                            {
                                var marginRules = await _marginRuleService.GetByIdAsync(rates.MarginRuleId);
                                if (marginRules != null)
                                {
                                    if (marginRules.MarginValue != rates.SellingPrice || marginRules.MarginType != channel.MarginType.ToString())
                                    {
                                        if (rates.SellingPrice <= (decimal)0.005)
                                        {
                                            return Json(new { success = false, message = $"Invalid {channel.Channel.ToString()} price can not be set {maringValue}." });
                                        }
                                        marginRules.MarginValue = rates.SellingPrice;
                                        marginRules.LastModified = DateTime.Now;
                                        marginRules.MarginType = channel.MarginType.ToString();
                                        await _marginRuleService.UpdateAsync(marginRules);
                                    }
                                }
                                else
                                {
                                    var decodedMarginRules = Uri.UnescapeDataString(rates.MarginRules);
                                    var parentRates = JsonHelper.FromJson<ViewMarginRulesWithData>(decodedMarginRules);
                                    marginRules = new MarginRules();
                                    marginRules.MarginValue = rates.SellingPrice;
                                    marginRules.Currency = parentRates.Currency;
                                    marginRules.Channel = parentRates.Channel;
                                    marginRules.ChannelType = parentRates.ChannelType;
                                    marginRules.CountryCode = parentRates.CountryISO;
                                    marginRules.LastModified = DateTime.Now;
                                    marginRules.MarginType = channel.MarginType.ToString();
                                    marginRules.UserId = model.UserId;
                                    await _marginRuleService.AddAsync(marginRules);
                                }
                            }
                            break;
                    }
                }
                await _pricingEngineService.ResetUserPriceData();
                return Json(new { success = true, message = $"All price list updated of user." });
            }
            catch (Exception ex)
            {
                ErrorNotification("Error found." + ex, true);
                return RedirectToAction(nameof(Index));
            }
        }


        /// <summary>
        /// Author :  Nisha
        /// It will add or edit the records from the Table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditUserRates(ViewMarginRulesWithData model)
        {
            var currentUser = _workContext.CurrentUser;
            try
            {
                model.LastModified = DateTime.Now;
                MarginRules marginRules = new MarginRules();

                if (model.MarginValue == 0)
                {
                    ErrorNotification("User rate should not be blank.", true);
                    return RedirectToAction(nameof(Index));
                }
                if (model.CountryCode != "")
                {
                    var countries = await _countriesLazy.Value;
                    var country = countries.FirstOrDefault(r => r.CountryISO == model.CountryCode);
                    model.Currency = country?.Currency ?? "INR";
                }
                else
                {
                    ErrorNotification("Currency should not be blank.", true);
                    return RedirectToAction(nameof(Index));
                }

                if (model.MarginRuleId == 0)
                {
                    marginRules.MarginRuleId = model.MarginRuleId;
                    marginRules.MarginValue = model.MarginValue;
                    marginRules.Currency = model.Currency;
                    marginRules.CountryCode = model.CountryCode;
                    marginRules.Channel = (int)GetChannel((EnumChannelType)model.ChannelType);
                    marginRules.ChannelType = model.ChannelType;
                    marginRules.CountryCode = model.CountryCode;
                    marginRules.LastModified = DateTime.Now;
                    marginRules.MarginType = model.MarginType;
                    marginRules.UserId = model.UserId;
                    await _marginRuleService.AddAsync(marginRules);
                    //await nLogService.Info("User rate added. Rate:" + model.MarginValue + " ,User:" + currentUser.UserName + " ,Date:" + DateTime.Now, typeof(GroupsController));
                    SuccessNotification("User rate Added successfully.", true);
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    marginRules = await _marginRuleService.GetByIdAsync(model.MarginRuleId);
                    marginRules.MarginRuleId = model.MarginRuleId;
                    marginRules.MarginValue = model.MarginValue;
                    marginRules.Currency = model.Currency;
                    marginRules.CountryCode = model.CountryCode;
                    marginRules.Channel = (int)GetChannel((EnumChannelType)model.ChannelType);
                    marginRules.ChannelType = model.ChannelType;
                    marginRules.CountryCode = model.CountryCode;
                    marginRules.LastModified = DateTime.Now;
                    marginRules.MarginType = model.MarginType;
                    //marginRules.UserId = model.UserId;
                    await _marginRuleService.UpdateAsync(marginRules);
                    // long userRateId = await _marginRuleService.UpdateAsync(model);
                    //await nLogService.Info("User rate updates. Rate:" + model.Rate + " ,User: " + currentUser.UserName + " ,Date: " + DateTime.Now, typeof(GroupsController));
                    //  await nLogService.Info("Updated user rate " + model.Rate + " by User " + currentUser.UserName + " on date " + DateTime.Now, typeof(GroupsController));
                    SuccessNotification("Record Updated SuccessFully.", true);
                    return RedirectToAction(nameof(Index));
                }

                //_userWalletBalanceService.UpdateAsync();
                //UserRates userRates = null;// await _marginRuleService.GetData(model.UserId, model.CreditType, currentUser.UserId);
                //if (userRates != null)
                //{
                //    ErrorNotification("You can't add rates for the same user or same credit type more than one.", true);
                //    return RedirectToAction(nameof(Index));
                //}
                //UserWalletBalance userWalletBalance = await userWalletBalanceService.GetByIdAsync(model.UserId);
                //if (userWalletBalance != null)
                //{
                //    model.AvailableBalance = userWalletBalance.WalletBalance;
                //}
                //if (model.Rate == 0)
                //{
                //    ErrorNotification("User rate should not be blank.", true);
                //    return RedirectToAction(nameof(Index));
                //}
                //if (model.CountryCode != "")
                //{
                //    Countries countries = await countryService.GetCountryByCode(model.CountryCode);
                //    model.Currency = countries.Currency;
                //}
                //else
                //{
                //    ErrorNotification("Currency should not be blank.", true);
                //    return RedirectToAction(nameof(Index));
                //}
                //if (model.MarginRuleId == 0)
                //{
                //    // await _marginRuleService.AddAsync(model);
                //    await nLogService.Info("User rate added. Rate:" + model.MarginValue + " ,User:" + currentUser.UserName + " ,Date:" + DateTime.Now, typeof(GroupsController));
                //    SuccessNotification("User rate Added successfully.", true);
                //    return RedirectToAction(nameof(Index));
                //}
                //else
                //{
                //    // long userRateId = await _marginRuleService.UpdateAsync(model);
                //    await nLogService.Info("User rate updates. Rate:" + model.Rate + " ,User: " + currentUser.UserName + " ,Date: " + DateTime.Now, typeof(GroupsController));
                //    await nLogService.Info("Updated user rate " + model.Rate + " by User " + currentUser.UserName + " on date " + DateTime.Now, typeof(GroupsController));
                //    SuccessNotification("Record Updated SuccessFully.", true);
                //    return RedirectToAction(nameof(Index));
                //}
                //return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ErrorNotification("Error found." + ex, true);
                return RedirectToAction(nameof(Index));
            }
        }


        public EnumChannel GetChannel(EnumChannelType channelType)
        {
            switch (channelType)
            {
                case EnumChannelType.SMS:
                    return EnumChannel.SMS;
                    break;
                case EnumChannelType.Inbound:
                    return EnumChannel.VOICE;
                    break;
                case EnumChannelType.Outbound:
                    return EnumChannel.VOICE;
                    break;
                case EnumChannelType.RCSText:
                    return EnumChannel.RCS;
                    break;
                case EnumChannelType.RCSRichText:
                    return EnumChannel.RCS;
                    break;
                case EnumChannelType.ClickToCall:
                    return EnumChannel.VOICE;
                    break;
                case EnumChannelType.TextToSpeech:
                    return EnumChannel.VOICE;
                    break;
            }
            return EnumChannel.SMS;
        }


        /// <summary>
        /// Author :  Nisha
        /// It will delete the records By Id from the Table
        /// </summary>
        /// <param name="userRateId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteUserRates(int userRateId)
        {
            var currentUser = _workContext.CurrentUser;
            string msg = "";
            try
            {
                if (userRateId == 0)
                {
                    msg = "User not found.";
                    return Json(new { error = true, message = msg });
                }
                else
                {
                    await _marginRuleService.DeleteAsync(userRateId);
                    _nLogService.Info("Deleted user rate id " + userRateId + " by User " + currentUser.UserName + " on date " + DateTime.Now, typeof(GroupsController));
                    msg = "Record Deleted SuccessFully.";
                    return Json(new { success = true, message = msg });
                }
            }
            catch (Exception ex)
            {
                msg = "Error found." + ex;
                return Json(new { error = true, message = msg });
            }
        }

        /// <summary>
        /// Author :  Nisha 
        /// This LookupFilter Method Gives User's Name suggestions List From one or two words typed for AutoComplete feature
        /// <param name="filter">filter</param>
        /// <returns>Return User Names list</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(_dbService, _workContext);
            lookup.Filter = filter;
            return Json(lookup.GetData());
        }
    }
}