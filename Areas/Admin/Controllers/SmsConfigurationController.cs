using ExcelDataReader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using NuGet.Protocol.Plugins;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.EmailTemplateModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.ExportService;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Areas.Client.Models;
using OmniApp.UI.Areas.SMS.Controllers;
using OmniApp.UI.Controllers;
using RazorLight;
using System.Data;
using System.Linq.Dynamic.Core;
using System.Text;
using System.Text.RegularExpressions;
using static OmniApp.Domain.Commons.EnumHelper;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class SmsConfigurationController(IWorkContext workContext, IUsersService usersService, IRoutingService routingService,
        IUserSettingService userSettingService, ISenderIdService senderIdService, IUsersTemplatesService usersTemplatesService,
        ISmppGatewayService smppGatewayService, ISmsDeliveryService smsDeliveryService, ISmppClientService smppClientService,
        INLogService nLogService, DataCryptography dataCryptography, IExportService<SentBoxModel> exportService, IHttpContextAccessor httpContextAccessor, IEmailNotificationSendingService emailSendingService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index(int userId)
        {
            /// Retrieve from Session
            //var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            //Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            Users user = await usersService.GetByIdAsync(userId);
            List<ViewUserRouting> defualtRouteList = await routingService.GetDefaultRoutesByUserId(userId);
            ViewBag.DefualtRouteList = new SelectList(defualtRouteList, "RouteId", "RouteName");

            List<ViewUserRouting> routingList = await routingService.GetUserRouting(userId);
            await BindRoutes(routingList, user);
            return View();
        }

        /// <summary>
        /// Author :  Nisha
        /// Get model By userName from SmsUserSetting Table
        /// </summary>
        /// <param name="userName"></param>
        /// <returns>Return Model</returns>
        [HttpPost]
        public async Task<IActionResult> GetUserRecordList(string userName)
        {
            var user = await usersService.GetUserByUserNameAsync(userName);
            SmsUserSettings smsUserSettingModel = await userSettingService.GetAllWithRef(user.UserId);
            UserSettings userSettingModel = await userSettingService.GetAllByUserId(user.UserId);
            UserProfileViewModel userProfileViewModel = new UserProfileViewModel
            {
                Usersettings = userSettingModel,
                SmsUsersettings = smsUserSettingModel,

            };
            return Json(userProfileViewModel);
        }

        /// <summary>
        /// Author :  Nisha
        /// Update record from SmsUserSetting Table or UserSettings table
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="inputValue"></param>
        /// <param name="targetName"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> SaveIpOrUrl(string userName, string inputValue, string targetName)
        {
            var user = await usersService.GetUserByUserNameAsync(userName);
            SmsUserSettings smsUserSettings = await userSettingService.GetAllWithRef(user.UserId);
            UserSettings userSettings = await userSettingService.GetAllByUserId(user.UserId);
            string message = "";
            if (targetName != null || targetName != "")
            {
                switch (targetName)
                {
                    case "WebPushUrl":
                        smsUserSettings.WebPushUrl = inputValue;
                        await userSettingService.UpdateSMSUserSetting(smsUserSettings);
                        message = "URL saved successfully.";
                        break;
                    case "IpAddress":
                        userSettings.IPAddress = inputValue;
                        await userSettingService.UpdateAsync(userSettings);
                        message = "IP Address saved successfully.";
                        break;
                    case "EmailAddress":
                        smsUserSettings.LowCreditEmailIds = inputValue;
                        await userSettingService.UpdateSMSUserSetting(smsUserSettings);
                        message = "Email Address saved successfully.";
                        break;
                    case "SmsCuttingLimit":
                        smsUserSettings.SmsCuttingLimit = Convert.ToInt32(inputValue);
                        await userSettingService.UpdateSMSUserSetting(smsUserSettings);
                        message = "Sms Cutting Limit saved successfully.";
                        break;
                    case "SmsCuttingPercentage":
                        smsUserSettings.SmsCuttingPercentage = Convert.ToInt32(inputValue);
                        await userSettingService.UpdateSMSUserSetting(smsUserSettings);
                        message = "Sms Cutting Percentage saved successfully.";
                        break;
                    default:
                        break;
                }
                UserProfileViewModel userProfileViewModel = new UserProfileViewModel()
                {
                    Users = user,
                    Usersettings = userSettings,
                    SmsUsersettings = smsUserSettings
                };
                return Json(new { success = true, userProfileViewModel, message });
            }
            else
            {
                ErrorNotification("User not found.", true);
                return Json(new { error = true, message = "User not found." });
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Update the UserSettings Detail in UserSetting Table
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="AccountStatus"></param>
        /// <param name="ActionTag"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> UpdateUserSettings(string userName, string AccountStatus, string ActionTag)//Work in process for notification
        {
            var user = await usersService.GetUserByUserNameAsync(userName);
            SmsUserSettings smsUserSettings = await userSettingService.GetAllWithRef(user.UserId);
            UserSettings userSettings = await userSettingService.GetAllByUserId(user.UserId);
            smsUserSettings.UserId = user.UserId;
            smsUserSettings.NextCreditNotificationDate = DateTime.Now;
            userSettings.UserId = user.UserId;
            try
            {
                if (user != null)
                {
                    bool statusTag = AccountStatus == "true" ? true : false;
                    switch (ActionTag)
                    {
                        case "IsOnlySmppUser":
                            smsUserSettings.IsOnlySmppUser = statusTag;
                            break;
                        case "SpamValidation":
                            smsUserSettings.SpamValidation = statusTag;
                            break;
                        case "ResellerEnabledForCutting":
                            smsUserSettings.ResellerEnabledForCutting = statusTag;
                            break;
                        //case "AllowResellerOverSelling":
                        //    //if (user.IsOverSellingUser != true)
                        //    //{
                        //    //    userSettings.UpdateResellerAndItsUserForOverSelling(user.UserId, statusTag);
                        //    //}
                        //    //else
                        //    //{
                        //    ErrorNotification("You can not disable overselling once its enabled!", true);
                        //    //}
                        //    break;
                        case "IPValidation":
                            userSettings.IpValidateForLogin = statusTag;
                            break;
                        case "EmailNotification":
                            smsUserSettings.EmailLowCreditNotification = statusTag;
                            if (statusTag == true)
                                smsUserSettings.LowCreditEmailIds = smsUserSettings.LowCreditEmailIds == null ? user.EmailId : smsUserSettings.LowCreditEmailIds;
                            break;
                        case "webPushDelivery":
                            smsUserSettings.WebPushDeliveryEnabled = statusTag;
                            if (statusTag == true && smsUserSettings.WebPushUrl == null)
                            {
                                ErrorNotification("WebPush Url can not be blank.", true);
                                return Json(new { error = true, message = "WebPush Url can not be blank." });
                            }
                            break;
                        case "OpenSenderIdUser":
                            smsUserSettings.OpenSenderIdUser = statusTag;
                            break;
                        case "OpenTemplateUser":
                            smsUserSettings.OpenTemplateUser = statusTag;
                            break;
                        case "ActiveAPI":
                            smsUserSettings.IsAPIUser = statusTag;
                            break;
                        case "SecureReporting":
                            smsUserSettings.SecureReportingEnabled = statusTag;
                            break;
                        default:
                            break;
                    }
                    await userSettingService.UpdateSMSUserSetting(smsUserSettings);
                    await userSettingService.UpdateAsync(userSettings);
                    UserProfileViewModel userProfileViewModel = new UserProfileViewModel
                    {
                        Users = user,
                        Usersettings = userSettings,
                        SmsUsersettings = smsUserSettings,
                    };
                    return Json(new { success = true, userProfileViewModel, message = "User status updated successfully." });
                }
                else
                {
                    ErrorNotification("User not found.", true);
                    return Json(new { error = true, message = "User not found." });
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("Error Found :" + ex.Message, true);
                return Json(new { error = true, message = "Error found." });
            }
        }

        #region //For traffic routing//Start
        /// <summary>
        /// Author :  Nisha
        /// This method Bind the Routes from ViewUserRouting
        /// </summary>
        /// <param name="userRouting"></param>
        /// <param name="user"></param>
        /// <returns>Return routing list</returns>
        private async Task BindRoutes(List<ViewUserRouting> userRouting, Users user)
        {
            //var userName = await GetSearchedUserName();
            //var user = await usersService.GetUserByUserNameAsync(userName);
            // if (user.RoleId == (int)EnumUserRoles.Admin)
            // {
            IEnumerable<Routing> routes = await routingService.GetAllAsync();
            List<int> userRouteIdList = userRouting.Select(r => r.RouteId).ToList();
            var routeToBind = (from c in routes
                               where c.IsActive == true && !(userRouteIdList.Contains(c.RouteId))
                               select new
                               {
                                   RouteId = c.RouteId,
                                   RouteName = c.RouteName,
                               }).OrderByDescending(r => r.RouteId).ToList();
            ViewBag.RoutingList = new SelectList(routeToBind, "RouteId", "RouteName");
            //}
        }

        /// <summary>
        /// This methoc returns the updated routing list
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<JsonResult> GetRoutingList(string UserName)
        {
            var user = await usersService.GetUserByUserNameAsync(UserName);
            var routingList = await routingService.GetUserRouting(user.UserId);
            await BindRoutes(routingList, user);

            var updatedRoutes = ViewBag.RoutingList as SelectList;

            return Json(updatedRoutes.Select(route => new { routeId = route.Value, routeName = route.Text }));
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from Route Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="RouteId">filter by RouteId</param>
        /// <param name="RouteName">filter by RouteName</param>
        /// <returns>Return Route List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> RouteList(int page = 1, int? rows = null, string RouteId = "", string RouteName = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(RouteId))
                    searchKeyValue.Add("RouteId", RouteId);
                if (!string.IsNullOrEmpty(RouteName))
                    searchKeyValue.Add("RouteName", RouteName);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "RouteId", ColumnValue = 0 });
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await routingService.GetViewListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_TrafficRoutingGrid", result.Data);
                }
                return PartialView("_TrafficRoutingGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("_TrafficRouting");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Add Route Detail in UserInRoute Table
        /// </summary>
        /// <param name="routeId"></param>
        /// <param name="userName"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddUserInRoute(int routeId, string userName)
        {
            try
            {
                if (routeId > 0)
                {
                    UserInRoute newRouteToUser = new UserInRoute
                    {
                        RouteId = routeId,
                        UserId = usersService.GetUserByUserNameAsync(userName).Result.UserId
                    };
                    await routingService.AddByUserIdAndRouteId(newRouteToUser);
                     nLogService.Info("Add UserInRoute with RouteId " + routeId + " and userName " + userName, typeof(SmsConfigurationController));
                    return Json(new { success = true, message = "Route Added Successfully." });
                }
                else
                {
                    //ErrorNotification("Route not found.", true);
                    return Json(new { success = true, message = "Route not found." });
                }
            }
            catch (Exception ex)
            {
                //ErrorNotification("Error#" + ex.Message);
                //return PartialView("_TrafficRouting");
                return Json(new { success = true, message = "Error found " + ex.Message });
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Delete Route Detail from UserInRoute Table
        /// </summary>
        /// <param name="userInRouteId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteRoute(int userInRouteId)
        {
            try
            {
                if (userInRouteId > 0)
                {
                    UserInRoute routing = await routingService.GetByUserInRouteId(userInRouteId);
                    await routingService.DeleteByUserIdAndRouteId(userInRouteId);
                     nLogService.Info("Delete UserInRoute with RouteId " + routing.RouteId + " and userId " + routing.UserId, typeof(SmsConfigurationController));
                    return Json(new { success = true, message = "Route Deleted Successfully." });
                }
                else
                {
                    return Json(new { success = true, message = "Route not found." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = true, message = "Error found " + ex.Message });
            }
        }
        #endregion //End traffic routing


        #region  //For SenderId
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> SenderIdIndex(string UserName = "")
        {
            var decodedUserName = Encoding.UTF8.GetString(Convert.FromBase64String(UserName));
            ViewBag.UserName = decodedUserName;
            return View();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from SenderIds Table and Bind in MVC GridView
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="UserName">filter by UserName</param>
        /// <param name="SenderId">filter by SenderId</param>
        /// <param name="EntityId">filter by EntityId</param>
        /// <returns>Return SenderId List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> SenderList(int page = 1, int? rows = null, string UserName = "", string SenderId = "", string EntityId = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            TempData["User"] = userFromSession;

            if (userFromSession != null && TempData["User"] != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(SenderId))
                    searchKeyValue.Add("SenderId", SenderId);
                if (!string.IsNullOrEmpty(EntityId))
                    searchKeyValue.Add("EntityId", EntityId);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "SenderUserId", ColumnValue = 0 });
                if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                }
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await senderIdService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_SenderIdGrid", result.Data);
                }
                return PartialView("_SenderIdGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("SenderIdIndex");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// Get SenderId Detail By senderUserId from SenderIds Table
        /// </summary>
        /// <param name="senderUserId"></param>
        /// <returns>Return SenderId Detail Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetSenderId(int senderUserId)
        {
            SenderIds model = await senderIdService.GetByIdAsync(senderUserId);
            return PartialView("_AddOrEditSenderId", model);
        }

        /// <summary>
        /// Author :  Nisha
        /// This method will check SenderId is exist in the table
        /// </summary>
        /// <param name="senderId"></param>
        /// <returns>Return bool value</returns>
        [HttpGet]
        public async Task<IActionResult> CheckSenderIdAvailability(string senderId)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (senderId == null)
            {
                return Json(false);
            }
            bool isTaken = await senderIdService.CheckSenderIdIsExist(senderId, userFromSession.UserId);
            return Json(isTaken);
        }

        /// <summary>
        /// Author :  Nisha / Aamin changed to json response for handling approve and reject conflict
        /// This method Add SenderId Detail in SenderIds Table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditSenderId(SenderIds model)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (!ISValidParentUser(userFromSession))
            {
                ErrorNotification("Unauthorized access!", true);
                return Json(new { success = false, message = "Unauthorized access!" });
            }
            if (model.SenderUserId > 0)
            {
                await senderIdService.UpdateAsync(model);
                SuccessNotification("SenderId Edited Successfully.", true);
                return Json(new
                {
                    success = true,
                    message = "SenderId Edited Successfully.",
                    type = "success"
                });
            }
            else if (model.SenderUserId == 0)
            {
                List<SenderIds> list = new List<SenderIds>();
                string[] senderIds = model.SenderId.Trim().Split(',');
                string senderIdtxt = "";
                foreach (var senderHeader in senderIds)
                {

                    senderIdtxt = senderHeader;
                    string dltTemplateIdtxt = model.EntityId;
                    if (senderHeader.Contains("-"))
                    {
                        senderIdtxt = senderHeader.Split('-')[0];
                        dltTemplateIdtxt = senderHeader.Split('-')[1];
                    }

                    var senderUser = new SenderIds();
                    senderUser.IsDefault = false;
                    senderUser.Purpose = "By " + userFromSession.UserName;
                    senderUser.SenderId = senderIdtxt.Trim();
                    senderUser.SenderIdType = model.SenderIdType;
                    senderUser.Status = (int)SenderIdTemplateStatusType.Approved;
                    senderUser.UserId = userFromSession.UserId;
                    senderUser.ModifyDate = DateTime.Now;
                    senderUser.EntityId = dltTemplateIdtxt.Trim();
                    list.Add(senderUser);
                }
                int duplicateIfAny = 0;
                List<SenderIds> duplicates = new List<SenderIds>();
                List<string> duplicateSenderIds = new List<string>();

                if (list != null && list.Count > 0)
                {
                    foreach (var sender in list)
                    {
                        var senderList = await senderIdService.GetSenderIdByUserIdAndSenderId(userFromSession.UserId, sender.SenderId);
                        if (senderList != null && senderList.Count > 0)
                        {
                            duplicates = (from d in list
                                          join dc in senderList on d.SenderId equals dc.SenderId
                                          select d).ToList();
                            if (duplicates != null && duplicates.Count > 0)
                            {
                                duplicateIfAny = duplicates.Count;
                                duplicateSenderIds.AddRange(duplicates.Select(d => d.SenderId));
                                list = list.Except(duplicates).ToList();
                            }
                        }
                    }
                }
                if (list != null && list.Count > 0)
                {
                    var affectedRows = list.Count();
                    await senderIdService.BulkUploadToSenderIdList(list);
                    string duplicateIdsString = string.Join(", ", duplicateSenderIds);
                    SuccessNotification($"SenderId Added Successfully. Total {affectedRows} SenderId Added And Found {duplicateIfAny} Duplicate(s): {duplicateIdsString}.");
                }
                else
                {
                    SuccessNotification("SenderId Added Successfully. Total Added SenderId : " + 0 + " And Duplicate : " + duplicateIfAny);
                }
            }
            else
            {
                ErrorNotification("SenderId not found.", true);
                return Json(new { success = false, message = "SenderId not found." });
            }
            return PartialView("_AddOrEditSenderId");
        }
        /// <summary>
        /// Author :  Nisha
        /// This Method will be used for To Load Data from Excel and render it into html table
        /// </summary>
        /// <param name="uploadfile"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> LoadExcelData(IFormFile uploadfile)
        {
            try
            {
                string message;
                if (!Utility.ValidateFileControls(uploadfile, out message))
                {
                    return BadRequest(message);
                }
                // Read Excel data
                DataSet dsDataSet;
                List<SelectListItem> listSheet = new List<SelectListItem>();
                using (Stream stream = uploadfile.OpenReadStream())
                {
                    System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
                    using (var reader = ExcelReaderFactory.CreateReader(stream))
                    {
                        dsDataSet = reader.AsDataSet(new ExcelDataSetConfiguration()
                        {
                            ConfigureDataTable = (data) => new ExcelDataTableConfiguration() { UseHeaderRow = true }
                        });
                    }
                }
                DataTable dataTable = dsDataSet.Tables[0];
                StringBuilder strCount = new StringBuilder();

                if (dataTable.Rows.Count > 0)
                {
                    // Add table inside a div with scrollbar
                    strCount.AppendFormat("<div class='row'><div class='table-wrapper-scroll-y my-custom-scrollbar col-md-12'><table class='table table-bordered table-striped'><thead><tr>");
                    // Add table headers
                    foreach (DataColumn col in dataTable.Columns)
                    {
                        if (col.ColumnName != "Purpose")
                        {
                            strCount.AppendFormat("<th>{0}</th>", col.ColumnName);
                        }
                    }
                    strCount.AppendFormat("</tr></thead><tbody>");

                    // Add table rows
                    foreach (DataRow row in dataTable.Rows)
                    {
                        strCount.AppendFormat("<tr>");
                        foreach (DataColumn col in dataTable.Columns)
                        {
                            if (col.ColumnName != "Purpose")
                            {
                                strCount.AppendFormat("<td>{0}</td>", row[col]);
                            }
                        }
                        strCount.AppendFormat("</tr>");
                    }

                    strCount.AppendFormat("</tbody></table></div></div>");
                }
                SuccessNotification("File loaded successfully!!", true);
                return Json(strCount.ToString());
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message, true);
                return Json("");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Upload SenderIds in SenderIds Table
        /// </summary>
        /// <param name="file"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> BulkSenderIdUpload(IFormFile file)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (file == null || file.Length == 0)
            {
                ErrorNotification("File not found.", true);
                return PartialView("SenderIdIndex");
            }
            try
            {
                System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
                using (var stream = new MemoryStream())
                {
                    await file.CopyToAsync(stream);
                    stream.Position = 0;
                    using (var reader = ExcelReaderFactory.CreateReader(stream))
                    {
                        var result = reader.AsDataSet();
                        var dataTable = result.Tables[0];
                        // Get the column names from the first row
                        var columns = new List<string>();
                        for (int col = 0; col < dataTable.Columns.Count; col++)
                        {
                            columns.Add(dataTable.Rows[0][col].ToString());
                        }
                        // Check if Purpose column exists
                        bool hasPurposeColumn = columns.Contains("Purpose");
                        // Check requierd column exists
                        if (!columns.Contains("EntityId") && !columns.Contains("EId"))
                        {
                            ErrorNotification("EntityId is not found in excel file. Please upload EntityId.", true);
                            return PartialView("SenderIdIndex");
                        }
                        if (!columns.Contains("SenderId") && !columns.Contains("SId"))
                        {
                            ErrorNotification("SenderId is not found in excel file. Please upload SenderId.", true);
                            return PartialView("SenderIdIndex");
                        }
                        if (!columns.Contains("SenderIdType") && !columns.Contains("SIdType"))
                        {
                            ErrorNotification("SenderIdType is not found in excel file. Please upload SenderIdType.", true);
                            return PartialView("SenderIdIndex");
                        }
                        for (int row = 1; row < dataTable.Rows.Count; row++)
                        {
                            var senderId = new SenderIds();
                            bool isValidType = false;

                            for (int col = 0; col < columns.Count; col++)
                            {
                                var property = typeof(SenderIds).GetProperty(columns[col]);
                                if (property != null)
                                {
                                    var value = Convert.ChangeType(dataTable.Rows[row][col].ToString(), property.PropertyType);
                                    property.SetValue(senderId, value);
                                    //check senderId is exist in the table
                                    if (columns[col].ToUpper() == "SENDERID" || columns[col].ToUpper() == "SID")
                                    {
                                        string senderIdString = value.ToString().ToUpper();
                                        if (await senderIdService.CheckSenderIdIsExist(senderIdString, userFromSession.UserId))
                                        {
                                            ErrorNotification("Uploaded SenderId " + senderIdString + "is already exist.", true);
                                            return PartialView("SenderIdIndex");
                                        }
                                    }
                                    // Check SenderIdType field
                                    if (columns[col].ToUpper() == "SENDERIDTYPE" || columns[col].ToUpper() == "SIDTYPE")
                                    {
                                        string senderIdTypeString = value.ToString().ToUpper();
                                        if (senderIdTypeString == "PROMO" || senderIdTypeString == "PROMOTIONAL" || senderIdTypeString == "1")
                                        {
                                            senderId.SenderIdType = (int)SmsSenderIdType.Promotional;
                                            isValidType = true;
                                        }
                                        else if (senderIdTypeString == "TRANS" || senderIdTypeString == "TRANSACTIONAL" || senderIdTypeString == "2")
                                        {
                                            senderId.SenderIdType = (int)SmsSenderIdType.Transactional;
                                            isValidType = true;
                                        }
                                        else
                                        {
                                            ErrorNotification($"Invalid SenderIdType value at row {row + 1}: {senderIdTypeString}", true);
                                            return PartialView("SenderIdIndex");
                                        }
                                    }
                                }
                                else
                                {
                                    ErrorNotification("In uploaded excel fieled are mismatch. Plaese enter valid content.", true);
                                    return PartialView("SenderIdIndex");
                                }
                            }
                            // Validate senderId object
                            if (!ValidateSenderIdControls(senderId, out string validationMessage))
                            {
                                ErrorNotification(validationMessage, true);
                                return PartialView("SenderIdIndex");
                            }
                            // if SenderIdType is not valid
                            if (!isValidType)
                            {
                                ErrorNotification("In uploaded excel SenderIdType is not correct. Plaese enter valid content.", true);
                                return PartialView("SenderIdIndex");
                            }
                            // Set Purpose if not present in the Excel file
                            if (!hasPurposeColumn)
                            {
                                senderId.Purpose = "By " + userFromSession.UserName;
                            }
                            senderId.UserId = userFromSession.UserId;
                            senderId.IsDefault = false;
                            senderId.ModifyDate = DateTime.Now;
                            senderId.Status = (int)SenderIdTemplateStatusType.Approved;
                            await senderIdService.AddAsync(senderId);
                             nLogService.Info($"Bulk uploaded {senderId.SenderId.Count()} SenderIds for User {userFromSession.UserName}.", typeof(SmsConfigurationController));
                        }
                        SuccessNotification("File uploaded and data saved successfully.", true);
                        return PartialView("SenderIdIndex");
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("File uploaded failed. " + ex.Message, true);
                return PartialView("SenderIdIndex");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Delete SenderId Detail from SenderIds Table
        /// </summary>
        /// <param name="senderUserId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteSenderId(int senderUserId)
        {
            try
            {
                if (senderUserId > 0)
                {
                    SenderIds senderIds = await senderIdService.GetByIdAsync(senderUserId);
                    nLogService.Info("Delete SenderId with senderId " + senderIds.SenderId + " and UserId " + senderIds.UserId, typeof(SmsConfigurationController));
                    await senderIdService.DeleteAsync(senderUserId);
                    TempData["SuccessMsg"] = "SenderId Deleted SuccessFully !!";
                    return PartialView("SenderIdIndex");
                }
                else
                {
                    TempData["ErrorMsg"] = "SenderId not found.";
                    return PartialView("SenderIdIndex");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "Error found." + ex;
                return PartialView("SenderIdIndex");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Approve SenderId By senderUserId in SenderIds Table
        /// </summary>
        /// <param name="senderUserId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> ApproveSenderId(int senderUserId)
        {
            if (senderUserId > 0)
            {
                if (await senderIdService.ApproveStatus(senderUserId) == true)
                {
                    SenderIds senderIds = await senderIdService.GetByIdAsync(senderUserId);
                    nLogService.Info("Approve SenderId with senderId " + senderIds.SenderId + " and UserId " + senderIds.UserId, typeof(SmsConfigurationController));
                    TempData["SuccessMsg"] = "SenderId Successfully Approved !!";
                    //SuccessNotification("SenderId Successfully Approved.", true);
                    _ = Task.Run(async () =>
                    {
                        await emailSendingService.SendTemplateApprovalStatusEmailAsync(senderIds.UserId, senderIds.SenderId, "SenderId", "Approved");
                     });
                    return Json(new { success = true, message = "SenderId Successfully Approved!!" });
                }
                else
                {
                    TempData["ErrorMsg"] = "SenderId is not in Pending status.";
                    //ErrorNotification("SenderId is not in Pending status.", true);
                    return Json(new { success = false, message = "SenderId is not in Pending status." });
                }
            }
            else
            {
                TempData["ErrorMsg"] = "SenderId not found.";
                //ErrorNotification("SenderId not found.", true);
                return Json(new { success = false, message = "SenderId not found." });
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Reject SenderId By senderUserId in SenderIds Table
        /// </summary>
        /// <param name="senderUserId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> RejectSenderId(int senderUserId)
        {
            if (senderUserId > 0)
            {
                if (await senderIdService.RejectStatus(senderUserId) == true)
                {
                    SenderIds senderIds = await senderIdService.GetByIdAsync(senderUserId);
                    nLogService.Info("Reject SenderId with senderId " + senderIds.SenderId + " and UserId " + senderIds.UserId, typeof(SmsConfigurationController));
                    TempData["SuccessMsg"] = "SenderId Successfully Rejected !!";
                    //SuccessNotification("SenderId Successfully Rejected.", true);
                    _ = Task.Run(async () =>
                    {
                        await emailSendingService.SendTemplateApprovalStatusEmailAsync(senderIds.UserId, senderIds.SenderId, "SenderId", "Rejected");
                    });
                    return Json(new { success = true, message = "SenderId Successfully Rejected!!" });
                    //  return PartialView("SenderIdIndex");
                }
                else
                {
                    TempData["ErrorMsg"] = "SenderId is not in Pending or Approved status.";
                    //ErrorNotification("SenderId is not in Pending or Approved status.", true);
                    return Json(new { success = false, message = "SenderId is not in Pending or Approved status." });
                }
            }
            else
            {
                TempData["ErrorMsg"] = "SenderId not found.";
                //ErrorNotification("SenderId not found.", true);
                return Json(new { success = false, message = "SenderId not found." });
            }
        }
        #endregion //End SenderId


        #region //For Template //Start
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> TemplateIndex(string UserName = "")
        {
            var decodedUserName = Encoding.UTF8.GetString(Convert.FromBase64String(UserName));
            ViewBag.UserName = decodedUserName;
            var user = await usersService.GetUserByUserNameAsync(decodedUserName);
            var senderList = await senderIdService.GetSenderIdsByUserId(user.UserId);
            ViewBag.SenderIdList = new SelectList(senderList, "SenderId", "SenderId");
            List<Gateways> GetActiveGatewaysOnly = await smppGatewayService.GetActiveGatewaysOnlyAsync();
            ViewBag.GatewayList = new SelectList(GetActiveGatewaysOnly, "GatewayId", "GatewayName");
            return View();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from UserTemplate Table and Bind in MVC GridView
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="UserName">filter by UserName</param>
        /// <param name="SenderId">filter by SenderId</param>
        /// <param name="DLTTemplateId">filter by DLTTemplateId</param>
        /// <returns>Return UserTemplate List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> TemplateList(int page = 1, int? rows = null, string UserName = "", string SenderId = "", string DLTTemplateId = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (userFromSession != null)
            {
                var user = await usersService.GetUserByUserNameAsync(UserName);
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(SenderId))
                    searchKeyValue.Add("SenderId", SenderId);
                if (!string.IsNullOrEmpty(DLTTemplateId))
                    searchKeyValue.Add("DLTTemplateId", DLTTemplateId);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserTemplateId", ColumnValue = 0 });
                if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                }
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await usersTemplatesService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_TemplateGrid", result.Data);
                }
                return PartialView("_TemplateGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("TemplateIndex");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// Get UserTemplate Detail By userTemplateId from UserTemplate Table
        /// </summary>
        /// <param name="userTemplateId"></param>
        /// <returns>Return UserTemplate Detail Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetTemplate(int userTemplateId)
        {
            UserTemplates model = await usersTemplatesService.GetByIdAsync(userTemplateId);
            var senderList = await senderIdService.GetSenderIdsByUserId(model.UserId);
            ViewBag.SenderIdList = new SelectList(senderList, "SenderId", "SenderId");
            List<Gateways> GetActiveGatewaysOnly = await smppGatewayService.GetActiveGatewaysOnlyAsync();
            ViewBag.GatewayList = new SelectList(GetActiveGatewaysOnly, "GatewayId", "GatewayName");

            List<string> senderIdList = model.SenderId.Split(',').ToList();
            if (senderIdList.Count > 0)
            {
                List<SenderIds> allSenderIds = new List<SenderIds>();
                foreach (var senderId in senderIdList)
                {
                    allSenderIds.Add(new SenderIds { SenderId = senderId }); // Create an instance of SenderIds and add it to the list
                }
                model.SenderIdList = allSenderIds;
            }
            return PartialView("_AddOrEditTemplate", model);
        }

        /// <summary>
        /// Author :  Nisha
        /// Get UserTemplate Detail By userTemplateId from UserTemplate Table
        /// </summary>
        /// <param name="userTemplateId"></param>
        /// <returns>Return UserTemplate Model</returns>
        [HttpPost]
        public virtual async Task<UserTemplates> SetTemplate(int userTemplateId)
        {
            UserTemplates model = await usersTemplatesService.GetByIdAsync(userTemplateId);
            var senderList = await senderIdService.GetSenderIdsByUserId(model.UserId);
            ViewBag.SenderIdList = new SelectList(senderList, "SenderId", "SenderId");
            List<Gateways> GetActiveGatewaysOnly = await smppGatewayService.GetActiveGatewaysOnlyAsync();
            ViewBag.GatewayList = new SelectList(GetActiveGatewaysOnly, "GatewayId", "GatewayName");
            return model;
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Add UserTemplate Detail in UserTemplate Table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditTemplates(UserTemplates model)
        {
            try
            {
                var userFromSessionJson = HttpContext.Session.GetString("SetUser");
                Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
                var selectedSenderIds = Request.Form["SenderId"].ToList();
                List<string> senderIdList = new List<string>();
                if (selectedSenderIds != null)
                {
                    int count = selectedSenderIds.Count;
                    for (int i = 0; i < count; i++)
                    {
                        senderIdList.Add(selectedSenderIds[i].ToString());
                    }
                }
                string senderId = string.Join(",", senderIdList.ToArray());
                model.UserId = userFromSession.UserId;
                model.SenderId = senderId;
                model.ModifyDate = DateTime.Now;
                if (userFromSession.RoleId == (int)EnumUserRoles.Admin)
                {
                    model.Status = (int)SenderIdTemplateStatusType.Approved;
                }
                if (model.UserTemplateId == 0)
                {
                    await usersTemplatesService.AddAsync(model);
                    SuccessNotification("Template Added Successfully.", true);
                    return Json(new { success = true, message = "Template Added Successfully." });
                }
                else
                {
                    await usersTemplatesService.UpdateAsync(model);
                    SuccessNotification("Template Edited Successfully.", true);
                    return Json(new { success = true, message = "Template Edited Successfully." });
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return PartialView("_AddOrEditTemplate");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Delete UserTemplate Detail from UserTemplate Table
        /// </summary>
        /// <param name="userTemplateId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteTemplate(int userTemplateId)
        {
            try
            {
                if (userTemplateId == 0)
                {
                    TempData["ErrorMsg"] = "UserTemplates not found.";
                    return PartialView("TemplateIndex");
                }
                else
                {
                    await usersTemplatesService.DeleteAsync(userTemplateId);
                    TempData["SuccessMsg"] = "UserTemplates Deleted SuccessFully !!";
                    return PartialView("TemplateIndex");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "Error found." + ex;
                return PartialView("TemplateIndex");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Delete UserTemplate Detail from UserTemplate Table
        /// </summary>
        /// <param name="userTemplateIds"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteSelectedTemplates(List<int> userTemplateIds)
        {
            try
            {
                if (userTemplateIds == null || userTemplateIds.Count == 0)
                {
                    TempData["ErrorMsg"] = "UserTemplates not found.";
                    return PartialView("TemplateIndex");
                }
                else
                {
                    await usersTemplatesService.DeleteMultipleTemplates(userTemplateIds);
                    TempData["SuccessMsg"] = "UserTemplates Deleted SuccessFully !!";
                    //return Json(new { success = true, notificationType = "success", message = "UserTemplates Deleted Successfully." });
                    return PartialView("TemplateIndex");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "Error found." + ex;
                return PartialView("TemplateIndex");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method allow to change the gateway in UserTemplate Table
        /// </summary>
        /// <param name="userTemplateIds"></param>
        /// <param name="defaultGatewayId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> ChangeGateway(List<int> userTemplateIds, int defaultGatewayId)
        {
            try
            {
                if (userTemplateIds.Count == 0)
                {
                    ErrorNotification("Template not found, Please select template.", true);
                    return PartialView("TemplateIndex");
                }
                else
                {
                    await usersTemplatesService.ChangeSelectedGateway(userTemplateIds, defaultGatewayId);
                    SuccessNotification("Gateway Change Successfully.", true);
                    return PartialView("TemplateIndex");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return PartialView("TemplateIndex");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Approve UserTemplate By userTemplateId in UserTemplate Table
        /// </summary>
        /// <param name="userTemplateId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> ApproveTemplate(int userTemplateId)
        {
            if (userTemplateId <= 0)
            {
                TempData["ErrorMsg"] = "No Template found. Please try again.";
                return PartialView("TemplateIndex");
            }

            var updatedTemplate = await usersTemplatesService.ApproveStatus(userTemplateId);
            if (updatedTemplate == null)
            {
                TempData["ErrorMsg"] = "Template is not in Pending status.";
                return PartialView("TemplateIndex");
            }
            _ = Task.Run(async () =>
            {
                await emailSendingService.SendTemplateApprovalStatusEmailAsync(updatedTemplate.UserId, updatedTemplate.TemplateName, "SMS Template", "Approved");
            });
            TempData["SuccessMsg"] = "Template Successfully Approved !!";
            return PartialView("TemplateIndex");
        }

        /// <summary>
        /// Author :  Aamin
        /// This method send mail to user about template approved or disapproved status
        /// </summary>
        /// <param name="template"></param>
        /// <param name="statusText"></param>
        /// <returns></returns>
        //private async Task SendTemplateStatusEmail(UserTemplates template, string statusText)
        //{
        //    var templateUser = await usersService.GetByIdAsync(template.UserId);
        //    await  emailSendingService.SendTemplateApprovalStatusEmailAsync(template.UserId, template.TemplateName, "SMS Template",statusText);
        //}

        /// <summary>
        /// Author :  Nisha
        /// This method Reject UserTemplate By userTemplateId in UserTemplate Table
        /// </summary>
        /// <param name="userTemplateId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> RejectTemplate(int userTemplateId)
        {
            if (userTemplateId <= 0)
            {
                TempData["ErrorMsg"] = "No Template found. Please try again.";
                return PartialView("TemplateIndex");
            }

            var updatedTemplate = await usersTemplatesService.RejectStatus(userTemplateId);
            if (updatedTemplate == null)
            {
                TempData["ErrorMsg"] = "Template cannot be rejected. It might already be rejected.";
                return PartialView("TemplateIndex");
            }

            _ = Task.Run(async () =>
            {
                await emailSendingService.SendTemplateApprovalStatusEmailAsync(updatedTemplate.UserId, updatedTemplate.TemplateName, "SMS Template", "Rejected");
            });
            TempData["SuccessMsg"] = "Template Successfully Rejected !!";
            return PartialView("TemplateIndex");
        }

        #endregion //End Template


        #region //For SMPP Client
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public IActionResult _SMPPClientAccount()
        {
            return View();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from SMPPClient Table and Bind in MVC GridView
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="SmppClientId">filter by SMPPClientId</param>
        /// <returns>Return SMPPClient List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> SMPPClientList(int page = 1, int? rows = null, string SmppClientId = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            //var user = workContext.CurrentUser;
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(SmppClientId))
                    searchKeyValue.Add("SmppClientId", SmppClientId);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "SmppClientId", ColumnValue = 0 });
                if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                }
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await smppClientService.GetViewListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_SMPPClientGrid", result.Data);
                }

                return View(result.Data); 
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("Index");
            }
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get all the records from SMPPClient Table
        /// </summary>
        /// <param name="smppClientId"></param>
        /// <returns>Return SMPPClient model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetSMPPClient(int smppClientId)
        {
            SmppClients model = await smppClientService.GetByIdAsync(smppClientId);
            string decriptedPassword = dataCryptography.Decrypt(model.Password);
            model.Password = decriptedPassword;
            //Set the value of HiddenPassword
            ViewData["HiddenPassword"] = model.Password;
            List<ViewUserRouting> defualtRouteList = await routingService.GetDefaultRoutesByUserId(model.UserId);
            ViewBag.DefualtRouteList = new SelectList(defualtRouteList, "RouteId", "RouteName");
            return PartialView("_AddOrEditSMPPClient", model);
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Add or Edit the records from SMPPClient Table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditSMPPClient(SmppClients model)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            model.UserId = userFromSession.UserId;
            string encryptedPassword = dataCryptography.Encrypt(model.Password);
            model.Password = encryptedPassword;
            try
            {
                if (userFromSession != null)
                {
                    if (ValidateSMPPAccountControls(model))
                    {
                        if (model.SmppClientId == 0)
                        {
                            if (!await smppClientService.CheckSmppClientExistBySystemId(model.SystemId, model.UserId))
                            {
                                long addedId = await smppClientService.AddAsync(model);
                                nLogService.Info("Add smppclient Id " + addedId + " by user " + userFromSession.UserName, typeof(SmsConfigurationController));
                                return Json(new { success = true, message = "SMPP Client Added Successfully." });
                            }
                            else
                            {
                                return Json(new { error = true, message = "System Id already configured, Please select different System Id." });
                            }
                        }
                        else
                        {
                            SmppClients smppClients = await smppClientService.GetByIdAsync(model.SmppClientId);
                            bool isValidToUpdate = true;
                            if (smppClients.SystemId != model.SystemId)
                            {
                                if (await smppClientService.CheckSmppClientExistBySystemId(model.SystemId, model.UserId))
                                {
                                    isValidToUpdate = false;
                                }
                            }
                            if (isValidToUpdate)
                            {
                                long updatedId = await smppClientService.UpdateAsync(model);
                                nLogService.Info("Update smppclient Id " + updatedId + " by user " + userFromSession.UserName, typeof(SmsConfigurationController));
                                return Json(new { success = true, message = "SMPP Client Edited SuccessFully." });
                            }
                            else
                            {
                                return Json(new { error = true, message = "System Id already configured, Please select different System Id." });
                            }
                        }
                    }
                }
                else
                {
                    return Json(new { error = true, message = "User not found.." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = true, message = ex.Message });
            }
            return Json(new { });
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Return password by pin and systemId from SMPPClient Table
        /// </summary>
        /// <param name="pin"></param>
        /// <param name="systemId"></param>
        /// <returns>Return password</returns>
        [HttpPost]
        public async Task<IActionResult> CheckSmppClientPassword(int pin, string systemId)
        {
            string password = "";
            DateTime dt = DateTime.Now;
            int todayPin = (dt.Year + dt.Day) * 100;//2024 + 14 * 100
            if (pin == todayPin)
            {
                var Password = await smppClientService.CheckSmppPasswordBySystemIdAndPin(systemId);
                string decriptedPassword = dataCryptography.Decrypt(Password);
                password = decriptedPassword;
            }
            else
            {
                password = "Invalid pin.";
            }
            return Json(password);
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Delete the records from SMPPClient Table
        /// </summary>
        /// <param name="smppClientId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteSMPPClient(int smppClientId)
        {
            string msg = "";
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            try
            {
                if (smppClientId == 0)
                {
                    msg = "SMPP Client not found.";
                    return Json(new { error = true, message = msg });
                }
                else
                {
                    long deletedId = await smppClientService.DeleteAsync(smppClientId);
                    var context = httpContextAccessor.HttpContext.Request;
                    if (context == null)
                    {
                        msg = "No context available";
                        return Json(new { returnUrl = "", message = msg });
                    }
                    var getIPAddress = $"{context.HttpContext.Connection.RemoteIpAddress}";
                    var browserInfo = $"User-Agent={context.Headers["User-Agent"].FirstOrDefault()};\n" +
                                      //$"Host={context.HttpContext.Connection.RemoteHost};\n" +
                                      $"Scheme={context.Scheme};\n" +
                                      $"Path={context.Path};\n" +
                                      $"Method={context.Method};\n";
                    nLogService.Info("Delete smppclient Id " + deletedId + " by user " + userFromSession.UserName + " IP Address: " + getIPAddress + "or Browser Data: " + browserInfo, typeof(SmsConfigurationController));
                    msg = "SMPP Client Deleted SuccessFully.";
                    return Json(new { success = true, message = msg });
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = true, message = ex.Message });
            }
        }
        #endregion


        #region //For Sent Message

        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// <param name="userName"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="smsCampaignId"></param>
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> SentSMSReport(string userName = "", string fromDate = "", string toDate = "", string smsCampaignId = "", int userId = 0)
        {
            try
            {
                if (userId > 0)
                {
                    ViewBag.UserId = userId;
                    List<ViewUserRouting> routeList = await routingService.GetUserRouting(userId);
                    ViewBag.RouteList = new SelectList(routeList, "RouteId", "RouteName");
                }
                if (!string.IsNullOrEmpty(userName))
                {
                    var decodedUserName = Encoding.UTF8.GetString(Convert.FromBase64String(userName));
                    nLogService.Info("Parameters passed in the message sent reports include username" + decodedUserName, typeof(SmsConfigurationController));
                    ViewBag.UserName = decodedUserName;
                    //Get user wise route
                    var user = await usersService.GetUserByUserNameAsync(decodedUserName);
                    ViewBag.UserId = user.UserId;
                    List<ViewUserRouting> routeList = await routingService.GetUserRouting(user.UserId);
                    ViewBag.RouteList = new SelectList(routeList, "RouteId", "RouteName");
                }
                if (!string.IsNullOrEmpty(fromDate))
                {
                    DateTime _fromDate = DateTime.Now;
                    DateTime.TryParse(fromDate, out _fromDate);
                    fromDate = EnumHelper.GetSqlDateTime(_fromDate, DatConvertFormat.BeginingOfDay);

                    ViewBag.FromDate = fromDate;
                    if (string.IsNullOrEmpty(toDate))
                    {
                        toDate = EnumHelper.GetSqlDateTime(_fromDate, DatConvertFormat.EndOfDay);
                        ViewBag.ToDate = toDate;//For todays date return
                    }
                }
                if (!string.IsNullOrEmpty(toDate))
                {
                    DateTime _toDate = DateTime.Now;
                    DateTime.TryParse(toDate, out _toDate);
                    toDate = EnumHelper.GetSqlDateTime(_toDate, DatConvertFormat.EndOfDay);
                    ViewBag.ToDate = toDate;
                }
                if (!string.IsNullOrEmpty(smsCampaignId))
                {
                    var decodedCampaignId = Encoding.UTF8.GetString(Convert.FromBase64String(smsCampaignId));
                    ViewBag.SmsCampaignId = decodedCampaignId;
                }
                return View();
            }
            catch (Exception ex)
            {
                ErrorNotification("Error occurred." + ex, true);
                return View();
            }
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from UserTemplate Table and Bind in MVC GridView
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <param name="SenderId"></param>
        /// <param name="Number"></param>
        /// <param name="DLTTemplateId"></param>
        /// <param name="DeliveryStatus"></param>
        /// <returns>Return UserTemplate List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> SentSMSList(int page = 1, int? rows = null, string userName = "", string startDate = "", string endDate = "", string SenderId = "", string Number = "", string DLTTemplateId = "", string DeliveryStatus = "", int smsCampaignId = 0, string ErrorCode = "")
        {
            dynamic user = null;
            if (userName != null && userName != "")
                user = await usersService.GetUserByUserNameAsync(userName);
            else
                user = workContext.CurrentUser;
            // Store user information in TempData
            TempData["User"] = JsonConvert.SerializeObject(user);
            try
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                if (!string.IsNullOrEmpty(SenderId))
                    searchKeyValue.Add("SenderId", SenderId);
                if (!string.IsNullOrEmpty(Number))
                    searchKeyValue.Add("Number", Number);
                if (!string.IsNullOrEmpty(DLTTemplateId))
                    searchKeyValue.Add("DLTTemplateId", DLTTemplateId);
                if (!string.IsNullOrEmpty(DeliveryStatus))
                    searchKeyValue.Add("DeliveryStatus", DeliveryStatus);
                if (!string.IsNullOrEmpty(ErrorCode))
                    searchKeyValue.Add("ErrorCode", ErrorCode);

                ViewBag.UserId = user.UserId;

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                if (user.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "SmsCampaignId", ColumnValue = smsCampaignId });
                }
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await smsDeliveryService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;

                var userId = result.Data.FirstOrDefault()?.UserId; // Get the first UserId from the result
                if (userId != null)
                {
                    var getUser = await usersService.GetByIdAsync(userId);
                    var userRoleId = getUser?.RoleId;
                    ViewBag.UserRoleId = userRoleId;
                }
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_SentSMSGrid", result.Data);
                }
                return PartialView("_SentSMSGrid", result.Data);
            }
            catch (Exception ex)
            {
                ErrorNotification("Error Found" + ex, true);
                return PartialView("SentSMSReport");
            }
        }

        /// <summary>
        /// Author : Nisha
        /// Create a table for Display delivery status wise error code or status counts 
        /// </summary>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <returns>Returns </returns>
        public async Task<IActionResult> GetMessageSentTablesData(string fromDate, string toDate)
        {
            DateTime _fromDate = DateTime.Now;
            DateTime.TryParse(fromDate, out _fromDate);
            //fromDate = new DateTime(_fromDate.Year, _fromDate.Month, _fromDate.Day, 0, 0, 0).ToString("yyyy-MM-dd HH:mm:ss");
            fromDate = EnumHelper.GetSqlDateTime(_fromDate, DatConvertFormat.BeginingOfDay);

            DateTime _toDate = DateTime.Now;
            DateTime.TryParse(toDate, out _toDate);
            //toDate = new DateTime(_toDate.Year, _toDate.Month, _toDate.Day, 23, 59, 59).ToString("yyyy-MM-dd HH:mm:ss");
            toDate = EnumHelper.GetSqlDateTime(_toDate, DatConvertFormat.EndOfDay);

            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users user = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (user != null)
            {
                if (user.RoleId == (int)EnumUserRoles.Admin)
                {
                    StringBuilder strCount = new StringBuilder();
                    List<ErrorCodeWiseStatus> errorCodeWiseStatus = new List<ErrorCodeWiseStatus>();
                    List<DeliveryStatusModel> deliveryStatusModel = new List<DeliveryStatusModel>();
                    deliveryStatusModel = await smsDeliveryService.GetDeliveryStatusWithCount(fromDate, toDate, user.UserId);
                    if (deliveryStatusModel.Count > 0)
                    {
                        strCount.AppendFormat("<div class='row'><div class='table-wrapper-scroll-y my-custom-scrollbar col-md-6'><table class='table table-bordered table-striped'><tr><th>Delivery Status</th><th>Count</th></tr>");
                        foreach (var item in deliveryStatusModel)
                        {
                            strCount.AppendFormat("<tr><td> " + item.DeliveryStatus + " </td><td> " + item.StatusCount + " </td ></tr>");
                        }
                        strCount.AppendFormat("</table></div>");
                    }

                    errorCodeWiseStatus = await smsDeliveryService.GetGroupByDeliveryStatusErrorCode(fromDate, toDate, user.UserId);
                    if (errorCodeWiseStatus.Count > 0)
                    {
                        strCount.AppendFormat("<div class='table-wrapper-scroll-y my-custom-scrollbar col-md-6'><table class='table table-bordered table-striped'><tr><th>Delivery Status</th><th>Count</th><th>Error Code</th></tr>");
                        foreach (var item in errorCodeWiseStatus)
                        {
                            strCount.AppendFormat("<tr><td> " + item.DeliveryStatus + " </td><td> " + item.StatusCount + " </td ><td> " + item.ErrorCode + " </td ></tr>");
                        }
                        strCount.AppendFormat("</table></div></div>");
                    }
                    return Json(strCount.ToString());
                }
            }
            else
            {
                ErrorNotification("User not found.", true);
            }
            return Json("");
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method get all the record from SmsSentBox
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="uniqueId"></param>
        /// <returns>Return model</returns>
        [HttpGet]
        public async Task<IActionResult> GetSentSMSList(int userId, long uniqueId)
        {
            var getModel = await smsDeliveryService.GetByUserIdAndUniqueId(userId, uniqueId);
            return Json(getModel);
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method update record from ViewSentBox
        /// </summary>
        /// <param name="model"></param>
        /// <returns>Return model</returns>
        [HttpPost]
        public async Task<IActionResult> UpdateRouteOrStatus(SmsSentBox model)
        {
            var user = await usersService.GetByIdAsync(model.UserId);
            if (model.UniqueId != null)
            {
                var actionType = Convert.ToInt32(Request.Form["ddlActionType"]);
                //var modelList = await smsDeliveryService.GetByUserIdAndUniqueId(model.UserId, model.UniqueId);
                if (actionType == 1)
                {
                    if (model.RouteId > 0)
                    {
                        //int fromMonth = model.ReceivedDate.Month;
                        //EnumGetArchiveMonth enumfromTableName = (EnumGetArchiveMonth)fromMonth;
                        //string tableName = enumfromTableName.ToString();
                        //smsDeliveryService.UpdateRoute(model.RouteId, model.UserId, model.UniqueId, tableName);

                        smsDeliveryService.UpdateRoute(model.RouteId, model.UserId, model.UniqueId);
                        nLogService.Info("Update the Route with RouteId " + model.RouteId + "and updated by UserId " + model.UserId, typeof(SmsConfigurationController));
                        //await smsDeliveryService.UpdateAsync(modelList);
                        //SuccessNotification("Message RePush Successfully.", true);
                        return Json(new {success=true,message= "Message RePush Successfully." });
                    }
                    else
                    {
                        //ErrorNotification("Route not found for the change.", true);
                        return Json(new { success = false, message = "Route not found for the change." });
                    }
                }
                else if (actionType == 2)
                {
                    if (model.DeliveryStatus != null)
                    {
                        smsDeliveryService.UpdateStatus(model.UserId, model.UniqueId, model.DeliveryStatus);
                        nLogService.Info("Update the Status with DeliveryStatus " + model.DeliveryStatus + "and updated by UserId " + model.UserId, typeof(SmsConfigurationController));
                        //await smsDeliveryService.UpdateAsync(modelList);
                        //SuccessNotification("Status Update SuccessFully..", true);
                        return Json(new { success = true, message = "Status Update SuccessFully.." });
                    }
                    else
                    {
                        return Json(new { success = false, message = "Status not found for the change." });
                        //ErrorNotification("Status not found for the change.", true);
                    }
                }
                else
                {
                        return Json(new { success = false, message = "Please select data for the change." });
                    //ErrorNotification("Please select data for the change.", true);
                }
            }
            else
            {
                //ErrorNotification("UniqueId not found.", true);
                return Json(new { success = false, message = "UniqueId not found." });
            }
            //return RedirectToAction(nameof(SentSMSReport));
            //return PartialView("SentSMSReport", model);
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method downloads the Report into a file format
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportReport(int userId, string fromDate, string toDate) //Work in process
        {
            var userName = "";
            if (userId > 0)
            {
                userName = await usersService.GetUserNameByUserId(userId);
            }
            List<SmsSentBox> smsSentBoxList = smsDeliveryService.GetDataByUserId(userId, fromDate, toDate).Result.ToList();
            if (smsSentBoxList != null && smsSentBoxList.Any() && smsSentBoxList.Count > 0)
            {
                var list = smsSentBoxList.Select(c =>
                                        new SentBoxModel
                                        {
                                            ReceivedDate = c.ReceivedDate,
                                            SenderId = c.SenderId,
                                            Number = c.Number,
                                            Message = c.Message,
                                            SmsType = Enum.GetName(typeof(EnumChannelType), c.SmsType),
                                            DeliveryStatus = c.DeliveryStatus,
                                            DeliveryDate = c.DeliveryDate,
                                            Interface = Enum.GetName(typeof(EnumInterfaceType), c.Interface),
                                            SmsCost = c.SmsCost,
                                            ErrorCode = c.ErrorCode,
                                            GatewayName = smppGatewayService.GetGatewayName(c.GatewayId),
                                            //GatewayName = c.GatewayId != "" ? smppGatewayService.GetGatewayName(c.GatewayId) : "None", 
                                            Reason = c.Reason,
                                            DLTTemplateID = c.DLTTemplateID
                                        }).ToList();

                var fileBytes = exportService.ExportToCsv(list);
                SuccessNotification("File export successfully.", true);
                return File(fileBytes,
                           "application/csv", $"SentMessages_Report.CSV");
            }
            else
            {
                ErrorNotification("No data found.", true);
                var encodedUserName = Convert.ToBase64String(Encoding.UTF8.GetBytes(userName));
                return RedirectToAction("SentSMSReport", new { userName = encodedUserName });
            }
        }
        #endregion


        #region //For Low Credit
        /// <summary>
        /// Author :  Nisha 
        /// This Method Fetch records by userName form the users and smsusersetting tables
        /// </summary>
        /// <param name="userName"></param>
        /// <returns>Return user records</returns>
        public async Task<IActionResult> GetDataForLowCredit(string userName)
        {
            var user = await usersService.GetUserByUserNameAsync(userName);
            var getSmsUserSetting = await userSettingService.GetAllWithRef(user.UserId);
            if (getSmsUserSetting == null)
            {
                ErrorNotification("There are no data for user " + userName + " yet.", true);
            }
            else
            {
                UserProfileViewModel userProfileViewModel = new UserProfileViewModel
                {
                    Users = user,
                    SmsUsersettings = getSmsUserSetting
                };
                return Json(userProfileViewModel);
            }
            return View();
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Add LowCredit Detail in UserProfileViewModel
        /// </summary>
        /// <param name="userProfileViewModel"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddLowCredit(UserProfileViewModel userProfileViewModel)
        {
            string msg = "";
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);

            //var getUser = await usersService.GetByIdAsync(userProfileViewModel.Users.UserId);
            var getSmsUserSetting = await userSettingService.GetAllWithRef(userProfileViewModel.Users.UserId);

            userProfileViewModel.Users = userFromSession;
            userProfileViewModel.SmsUsersettings.SmsUserSettingId = getSmsUserSetting.SmsUserSettingId;
            userProfileViewModel.SmsUsersettings.NextCreditNotificationDate = DateTime.Today.Date;

            if (userFromSession != null)
            {
                if (userProfileViewModel.SmsUsersettings.LowCreditNotification == true)
                {
                    //if (userProfileViewModel.Usersettings.LowCreditUnit == 0)
                    //{
                    //    ErrorNotification("Please Enter low credit unit.", true);
                    //}
                    getSmsUserSetting.LowCreditNotification = userProfileViewModel.SmsUsersettings.LowCreditNotification;
                    getSmsUserSetting.LowCreditUnit = userProfileViewModel.SmsUsersettings.LowCreditUnit;

                    await userSettingService.UpdateSMSUserSetting(getSmsUserSetting);
                    await usersService.UpdateAsync(userProfileViewModel.Users);
                    nLogService.Info("Updated low credit unit : " + getSmsUserSetting.LowCreditUnit + " by user " + userFromSession.UserName, typeof(SmsConfigurationController));
                    msg = "Low credit unit Changed Successfully.";
                    return Json(new { success = true, userProfileViewModel, message = msg });
                }

                if (userProfileViewModel.SmsUsersettings.EmailLowCreditNotification == true)
                {
                    if (userProfileViewModel.SmsUsersettings.LowCreditEmailIds == null)
                    {
                        msg = "Please Enter Email Id.";
                        return Json(new { error = true, userProfileViewModel, message = msg });
                    }
                    List<string> emailList = Utility.GetListFromString(userProfileViewModel.SmsUsersettings.LowCreditEmailIds);
                    if (!(emailList.Count > 3))
                    {
                        getSmsUserSetting.EmailLowCreditNotification = userProfileViewModel.SmsUsersettings.EmailLowCreditNotification;
                        getSmsUserSetting.LowCreditEmailIds = userProfileViewModel.SmsUsersettings.LowCreditEmailIds;

                        await userSettingService.UpdateSMSUserSetting(getSmsUserSetting);
                        await usersService.UpdateAsync(userProfileViewModel.Users);
                        nLogService.Info("Updated low credit email : " + getSmsUserSetting.LowCreditEmailIds + " by user " + userFromSession.UserName, typeof(SmsConfigurationController));
                        msg = "Email Changed Successfully.";
                        return Json(new { success = true, userProfileViewModel, message = msg });

                    }
                    else
                    {
                        msg = "Email Address not allow more then 3";
                        return Json(new { error = true, userProfileViewModel, message = msg });
                    }
                }

                if (userProfileViewModel.SmsUsersettings.SmsLowCreditNotification == true)
                {
                    if (userProfileViewModel.SmsUsersettings.LowCreditSmsNumbers == null)
                    {
                        msg = "Please Enter Mobile number.";
                        return Json(new { error = true, userProfileViewModel, message = msg });
                    }
                    List<string> numberList = Utility.GetListFromString(userProfileViewModel.SmsUsersettings.LowCreditSmsNumbers);
                    if (!(numberList.Count > 3))
                    {
                        getSmsUserSetting.SmsLowCreditNotification = userProfileViewModel.SmsUsersettings.SmsLowCreditNotification;
                        getSmsUserSetting.LowCreditSmsNumbers = userProfileViewModel.SmsUsersettings.LowCreditSmsNumbers;
                        await userSettingService.UpdateSMSUserSetting(getSmsUserSetting);
                        await usersService.UpdateAsync(userProfileViewModel.Users);
                        nLogService.Info("Updated low credit SmsNumbers : " + getSmsUserSetting.LowCreditSmsNumbers + " by user " + userFromSession.UserName, typeof(SmsConfigurationController));
                        msg = "Mobile number Changed Successfully.";
                        return Json(new { success = true, userProfileViewModel, message = msg });
                    }
                    else
                    {
                        msg = "Mobile number not allow more then 3";
                        return Json(new { error = true, userProfileViewModel, message = msg });
                    }
                }
                else
                {
                    msg = "Please give appropriate data.";
                    return Json(new { error = true, userProfileViewModel, message = msg });

                }
                //return PartialView("_LowCredit", userProfileViewModel);
            }
            else
            {
                msg = "User not found.";
                return Json(new { error = true, userProfileViewModel, message = msg });
            }
        }
        #endregion


        #region  //validate form controls  
        /// <summary>
        /// Author :  Nisha 
        /// This Method validate SMPPClient table records
        /// </summary>
        /// <param name="model"></param>
        /// <returns>Return bool value</returns>
        public bool ValidateSMPPAccountControls(SmppClients model)
        {
            if (string.IsNullOrEmpty(model.SystemId))
            {
                WarningNotification("System Id can not be blank.", true);
                return false;
            }
            if (string.IsNullOrEmpty(model.Password))
            {
                WarningNotification("Password can not be blank.", true);
                return false;
            }
            if (!Regex.IsMatch(model.Password, @"[a-zA-Z0-9]+"))
            {
                WarningNotification("Password cannot contain special characters.", true);
                return false;
            }

            //DateTime dt = DateTime.Now;
            //int todayPin = (dt.Year + dt.Day) * 100;
            //if (Pin.Trim() != todayPin.ToString())
            //{
            //    WarningNotification("Invalid pin.", true);
            //    return false;
            //}
            return true;
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method validate senderId table records
        /// </summary>
        /// <param name="model"></param>
        /// <param name="message"></param>
        /// <returns>Return bool value</returns>
        public bool ValidateSenderIdControls(SenderIds model, out string message)
        {
            message = "";
            bool isValidate = true;

            // Validate SenderId
            if (string.IsNullOrEmpty(model.SenderId))
            {
                message = "SenderId can not be blank.";
                return false;
            }
            else if (model.SenderId.Length < 4 || model.SenderId.Length > 6)
            {
                message = "SenderId must be 4 to 6 characters long.";
                return false;
            }
            // Validate EntityId
            if (string.IsNullOrEmpty(model.EntityId))
            {
                message = "EntityId can not be blank.";
                return false;
            }
            else if (!IsNumeric(model.EntityId))
            {
                message = "EntityId must contain only numeric characters.";
                return false;
            }
            else if (model.EntityId.Length < 8 || model.EntityId.Length > 50)
            {
                message = "EntityId Must be upto 8 characters long.";
                return false;
            }
            // Validate Purpose
            if (model.SenderIdType == (int)SmsSenderIdType.Promotional && model.SenderIdType == (int)SmsSenderIdType.Transactional)
            {
                message = "SenderId Type can not be blank.";
                return false;
            }
            return isValidate;
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Check the parent from userId
        /// </summary>
        /// <param name="user"></param>
        /// <returns>Return bool value</returns>
        public bool ISValidParentUser(Users user)
        {
            bool isvalid = false;
            if (workContext.CurrentUser.RoleId == (int)EnumUserRoles.Admin)
            {
                isvalid = true;
            }
            else if (workContext.CurrentUser.RoleId == (int)EnumUserRoles.Reseller)
            {
                if (user != null)
                {
                    if (user.ParentId == workContext.CurrentUser.UserId)
                    {
                        isvalid = true;
                    }
                }
            }
            return isvalid;
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method confirm the numeric number
        /// </summary>
        /// <param name="str"></param>
        /// <returns>Return bool value</returns>
        private bool IsNumeric(string str)
        {
            foreach (char c in str)
            {
                if (!char.IsDigit(c) && c != '.' && c != '-')
                {
                    return false;
                }
            }
            return true;
        }
        #endregion  //End validate form controls  
    }
}