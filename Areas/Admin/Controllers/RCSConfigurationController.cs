using System.Text;
using System.Web.WebPages;
using MailChimp.Net.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.EmailTemplateModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.RCSModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using RazorLight;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class RCSConfigurationController(IWorkContext workContext, IUsersService usersService, IRoutingService routingService, INLogService nLogService, IRCSAgentService rCSAgentService, IRCSTemplateService rcsTemplateService, IRCSSentboxapiReportService rCSSentboxapiReportService, IRCSDeliveryReportService rCSDeliveryReportService,IEmailNotificationSendingService emailNotificationSendingService) : BaseController
    {
        #region Method
        public async Task<IActionResult> Index(int userId)
        {
            Users user = await usersService.GetByIdAsync(userId);
            List<ViewUserRouting> defualtRouteList = await routingService.GetDefaultRoutesByUserId(userId);
            ViewBag.DefualtRouteList = new SelectList(defualtRouteList, "RouteId", "RouteName");

            List<ViewUserRouting> routingList = await routingService.GetUserRouting(userId);
            await BindRoutes(routingList, user);
            return View();
        }
        #endregion

        #region Agent
        [HttpGet]
        public IActionResult _AgentList()
        {
            return View();
        }
        [HttpGet]
        public virtual async Task<IActionResult> RCSAgentList(int page = 1, int? rows = null, string RCSAgentId = "")
        {

            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            //var user = workContext.CurrentUser;
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(RCSAgentId))
                    searchKeyValue.Add("RCSAgentId", RCSAgentId);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "RCSAgentId", ColumnValue = 0 });
                //if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                //{
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                //}
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await rCSAgentService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_AgentGrid", result.Data);
                }

                return PartialView("_AgentGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("Index");
            }
        }

        [HttpGet]
        public virtual async Task<IActionResult> GetRCsAgent(int rcsAgentId)
        {
            var dbModel = await rCSAgentService.GetByIdAsync(rcsAgentId);

            // Manually map to ViewModel
            var model = new RCSAgentModel
            {
                AgentName = dbModel.AgentName,
                AgentDisplayName = dbModel.AgentDisplayName,
                UserId = dbModel.UserId,
                RCSProviderId = dbModel.RCSProviderId,
                AgentKey = dbModel.AgentKey,
                AgentID = dbModel.AgentID,
                AgentDescription = dbModel.AgentDescription,
                AgentImage = dbModel.AgentImage,
                AgentLogo = dbModel.AgentLogo, // Now contains the correct path
                BrandColor = dbModel.BrandColor,
                AgentUseCase = dbModel.AgentUseCase,
                BillingCategory = dbModel.BillingCategory,
                PhoneNumber = dbModel.PhoneNumber,
                EmailAddress = dbModel.EmailAddress,
                Website = dbModel.Website,
                Message = dbModel.Message,
                PrivacyPolicyURL = dbModel.PrivacyPolicyURL,
                RcsCuttingLimit = dbModel.RcsCuttingLimit,
                RcsCuttingPercentage = dbModel.RcsCuttingPercentage,
                RcsCuttingOnAPI = dbModel.RcsCuttingOnAPI,
                UserWebhookType = dbModel.UserWebhookType,
                RCSWebhookURL = dbModel.RCSWebhookURL,
                TCURL = dbModel.TCURL,
                AggregatorName = dbModel.AggregatorName,
                POCName = dbModel.POCName,
                POCMailId = dbModel.POCMailId,
                Status = dbModel.Status,
                LastModifyDate = DateTime.Now,
            };

            return PartialView("_AddEditRCSAgent", model);
        }
        private async Task<(bool IsValid, string Message)> ValidateAgentModelAsync(RCSAgentModel model, int userId)
        {
            if (string.IsNullOrWhiteSpace(model.AgentName))
                return (false, "Agent name is required.");

            if (model.RCSAgentId == 0)
            {
                // New agent – check for duplicate name
                var existingAgent = await rCSAgentService.GetByAgentNameAndUserIdAsync(model.AgentName.Trim(), userId);
                if (existingAgent != null)
                    return (false, "An agent with the same name already exists. Please choose a different name.");
            }

            return (true, "Validation Passed");
        }


        [HttpPost]
        public async Task<IActionResult> AddOrEditRCSAgent(RCSAgentModel model)
        {
            try
            {
                // Get user from session
                var userFromSessionJson = HttpContext.Session.GetString("SetUser");
                Users user = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
                int userId = user.UserId;

                // 🔽 Call your method here
                var existingModel = await rCSAgentService.GetByUserIdAsync(userId);

                int rCSAgentId = model.RCSAgentId;

                if (rCSAgentId == 0)
                {
                    var existingAgent = await rCSAgentService.GetByAgentNameAndUserIdAsync(model.AgentName.Trim(), userId);

                    if (existingAgent != null)
                    {
                        return Json(new { success = false, message = "Agent Name already exists. Please choose a different name." });
                    }

                    if (workContext.CurrentUser.UserRole == EnumUserRoles.Admin)
                    {
                        var existingAgentId = await rCSAgentService.GetByAgentIdAndUserIdAsync(model.AgentID.Trim(), userId);
                        if (existingAgentId != null)
                        {
                            return Json(new { success = false, message = "AgentID already exists. Please choose a different AgentID." });
                        }
                    }
                    //var existingAgentId = await rCSAgentService.GetByAgentIdAndUserIdAsync(model.AgentID.Trim(), userId);
                    //if (existingAgentId != null)
                    //{
                    //    return Json(new { success = false, message = "AgentID already exists. Please choose a different AgentID." });
                    //}

                    RCSAgents objAgent = new RCSAgents
                    {
                        AgentName = model.AgentName,
                        AgentDisplayName = model.AgentDisplayName,
                        UserId = userId,
                        AgentKey = model.AgentKey,
                        AgentID = model.AgentID,
                        RCSProviderId = model.RCSProviderId,
                        AgentDescription = model.AgentDescription,
                        AgentImage = model.AgentImage,
                        AgentLogo = model.AgentLogo,
                        BrandColor = model.BrandColor,
                        AgentUseCase = model.AgentUseCase,
                        BillingCategory = model.BillingCategory,
                        PhoneNumber = model.PhoneNumber,
                        EmailAddress = model.EmailAddress,
                        Website = model.Website,
                        Message = model.Message,
                        PrivacyPolicyURL = model.PrivacyPolicyURL,
                        RcsCuttingLimit = model.RcsCuttingLimit,
                        RcsCuttingPercentage = model.RcsCuttingPercentage,
                        RcsCuttingOnAPI = model.RcsCuttingOnAPI,
                        UserWebhookType = model.UserWebhookType,
                        RCSWebhookURL = model.RCSWebhookURL,
                        TCURL = model.TCURL,
                        AggregatorName = model.AggregatorName,
                        POCName = model.POCName,
                        POCMailId = model.POCMailId,
                        Status = (int)EnumAgentStatus.Pending,
                        LastModifyDate = DateTime.Now,
                    };

                    await rCSAgentService.AddAsync(objAgent);
                    _ = Task.Run(async () =>
                    {
                        await emailNotificationSendingService.SendTemplateCreatedNotificationEmailAsync(objAgent.UserId, objAgent.AgentName, "RCS Agent");
                    });
                    nLogService.Info($"Agent updated by {user.UserName}.", typeof(RCSConfigurationController));
                    return Json(new { success = true, message = "Agent added successfully." });
                }
                else
                {
                    var objAgent = await rCSAgentService.GetByIdAsync(rCSAgentId);
                    if (objAgent != null)
                    {
                        objAgent.AgentName = model.AgentName;
                        objAgent.AgentDisplayName = model.AgentDisplayName;
                        objAgent.AgentKey = model.AgentKey;
                        objAgent.AgentID = model.AgentID;
                        objAgent.RCSProviderId = model.RCSProviderId;
                        objAgent.AgentDescription = model.AgentDescription;
                        objAgent.AgentImage = model.AgentImage;
                        objAgent.AgentLogo = model.AgentLogo;
                        objAgent.BrandColor = model.BrandColor;
                        objAgent.AgentUseCase = model.AgentUseCase;
                        objAgent.BillingCategory = model.BillingCategory;
                        objAgent.PhoneNumber = model.PhoneNumber;
                        objAgent.Status = model.Status;
                        objAgent.UserId = model.UserId;
                        objAgent.EmailAddress = model.EmailAddress;
                        objAgent.Website = model.Website;
                        objAgent.Message = model.Message;
                        objAgent.PrivacyPolicyURL = model.PrivacyPolicyURL;
                        objAgent.RcsCuttingLimit = model.RcsCuttingLimit;
                        objAgent.RcsCuttingPercentage = model.RcsCuttingPercentage;
                        objAgent.RcsCuttingOnAPI = model.RcsCuttingOnAPI;
                        objAgent.UserWebhookType = model.UserWebhookType;
                        objAgent.RCSWebhookURL = model.RCSWebhookURL;
                        objAgent.TCURL = model.TCURL;
                        objAgent.AggregatorName = model.AggregatorName;
                        objAgent.POCName = model.POCName;
                        objAgent.POCMailId = model.POCMailId;
                        objAgent.LastModifyDate = DateTime.Now;

                        //await rCSAgentService.UpdateAsync(objAgent);
                        //await nLogService.Info($"User settings updated by {user.UserName}.", typeof(VoiceConfigurationController));
                        //return Json(new { success = true, message = "User settings updated successfully." });
                    }
                    await rCSAgentService.UpdateAsync(objAgent);
                    _ = Task.Run(async () =>
                    {
                        if (workContext.CurrentUser.RoleId == (int)EnumUserRoles.Admin)
                        {
                            string agentStatus = ((EnumAgentStatus)objAgent.Status).ToString();
                            await emailNotificationSendingService.SendTemplateApprovalStatusEmailAsync(objAgent.UserId, objAgent.AgentName, "RCS Agent", agentStatus);
                        }
                        else
                        {
                            await emailNotificationSendingService.SendTemplateCreatedNotificationEmailAsync(objAgent.UserId, objAgent.AgentName, "RCS Agent");
                        }
                    });
                    nLogService.Info($"Agent created by {user.UserName}.", typeof(RCSConfigurationController));
                    return Json(new { success = true, message = "Agent updated successfully." });
                }
            }
            catch (Exception ex)
            {
                //ErrorNotification(ex.Message);
                //return RedirectToAction("Index");
                return Json(new { success = true, message = ex.Message});
            }
        }
        public async Task<IActionResult> DeleteSelected(string rcsTemplateId)
        {
            if (string.IsNullOrWhiteSpace(rcsTemplateId))
            {
                return Json(new { success = false, message = "Please select at least one Number to delete." });
            }

            try
            {
                // Parse comma-separated string to int[]
                int[] rcsTemplateIdArray = rcsTemplateId
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(n => int.TryParse(n, out int id) ? id : -1)
                    .Where(id => id != -1)
                    .ToArray();

                if (rcsTemplateIdArray.Length == 0)
                {
                    return Json(new { success = false, message = "Invalid number format." });
                }

                var results = await rcsTemplateService.DeleteMultipleAsync(rcsTemplateIdArray);

                if (results.All(result => result != 0))
                {
                    return Json(new { success = true, message = "Templates Deleted Successfully " });
                }
                else
                {
                    return Json(new { success = false, message = "Error occurred while deleting Templates !" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Unexpected error: {ex.Message}" });
            }
        }


        public async Task<IActionResult> UpdateAutoConvertStatus(int rcsAgentId, int autoConvertstatus)
        {
            try
            {
                // Convert int to bool
                bool newStatus = autoConvertstatus == 1;

                var agent = await rCSAgentService.GetByIdAsync(rcsAgentId);
                if (agent == null)
                {
                    return Json(new { success = false, message = "Agent not found." });
                }

                agent.AutoConvertSentToDelivered = newStatus;

                // Save/update the record
                await rCSAgentService.UpdateAsync(agent); 

                return Json(new { success = true, message="Agent Auto Convert Status Updated." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        #endregion

        #region Template
        [HttpGet]
        public IActionResult _TemplateList()
        {
            return View();
        }
        [HttpGet]
        public virtual async Task<IActionResult> RCSTemplateList(string TemplateName = "", string TemplateText = "", string TemplateStatus = "", string TemplateType = "", string ModifyDate = "", int page = 1, int? rows = null)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            //var user = workContext.CurrentUser;
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(TemplateName))
                    searchKeyValue.Add("TemplateName", TemplateName);
                if (!string.IsNullOrEmpty(TemplateStatus))
                    searchKeyValue.Add("TemplateStatus", TemplateStatus);
                if (!string.IsNullOrEmpty(TemplateType))
                    searchKeyValue.Add("TemplateType", TemplateType);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                //whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "RCSTeamplateId", ColumnValue = 0 });
                //if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                //{
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                //}
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await rcsTemplateService.GetListForGrid(request);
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
                return PartialView("Index");
            }
        }
		
		[HttpPost]
        public async Task<IActionResult> ApproveTemplate(int rcsTemplateId)
        {
            if (rcsTemplateId <= 0)
                return Json(new { success = false, message = "RCSTemplateId not found." });

            if (await rcsTemplateService.ApproveStatus(rcsTemplateId) == true)
            {
                var rcsTemplate = await rcsTemplateService.GetByIdAsync(rcsTemplateId);
                 nLogService.Info($"Approved RCSTemplateId {rcsTemplate.RCSTemplateId} for UserId {rcsTemplate.UserId}", typeof(RCSConfigurationController));

                _ = Task.Run(async () =>
                {
                    await emailNotificationSendingService.SendTemplateApprovalStatusEmailAsync(rcsTemplate.UserId, rcsTemplate.TemplateName, "RCS Template", "Approved");
                });
                return Json(new { success = true, message = "RCSTemplateId Successfully Approved !!" });
            }

            return Json(new { success = false, message = "RCSTemplateId is not in Pending status." });
        }

        //[HttpPost]
        //public async Task<IActionResult> RejectTemplate(int rcsTemplateId)
        //{
        //    if (rcsTemplateId <= 0)
        //        return Json(new { success = false, message = "RCSTemplateId not found." });

        //    if (await rcsTemplateService.RejectStatus(rcsTemplateId) == true)
        //    {
        //        var rcsTemplate = await rcsTemplateService.GetByIdAsync(rcsTemplateId);
        //         nLogService.Info($"Rejected RCSTemplateId {rcsTemplate.RCSTemplateId} for UserId {rcsTemplate.UserId}", typeof(RCSConfigurationController));

        //        _ = Task.Run(async () =>
        //        {
        //            await emailNotificationSendingService.SendTemplateApprovalStatusEmailAsync(rcsTemplate.UserId, rcsTemplate.TemplateName, "RCS Template", "Rejected");
        //        });
        //        return Json(new { success = true, message = "RCSTemplateId Successfully Rejected !!" });
        //    }

        //    return Json(new { success = false, message = "RCSTemplateId is not in Pending or Approved status." });
        //}
        [HttpPost]
        public async Task<IActionResult> RejectTemplate(int rcsTemplateId, string remarks)
        {
            if (rcsTemplateId <= 0)
                return Json(new { success = false, message = "RCSTemplateId not found." });

            if (await rcsTemplateService.RejectStatus(rcsTemplateId))
            {
                // Load existing remarks
                var remarksDict = LoadRemarks();

                // Update / add new remark
                remarksDict[rcsTemplateId] = remarks;

                // Save back to file
                SaveRemarks(remarksDict);

                var rcsTemplate = await rcsTemplateService.GetByIdAsync(rcsTemplateId);

                nLogService.Info(
                    $"Rejected RCSTemplateId {rcsTemplate.RCSTemplateId} for UserId {rcsTemplate.UserId} with Remarks: {remarks}",
                    typeof(RCSConfigurationController)
                );

                await SendRCSTemplateStatusEmail(rcsTemplate, "Rejected");

                return Json(new { success = true, message = "RCSTemplateId Successfully Rejected !!", remarks = remarks });
            }

            return Json(new { success = false, message = "RCSTemplateId is not in Pending or Approved status." });
        }

        // File path (relative or absolute)
        private static readonly string RemarksFile = Path.Combine(AppContext.BaseDirectory, "RCSTemplateRemarks.json");

        // Load remarks from file
        private static Dictionary<int, string> LoadRemarks()
        {
            if (!System.IO.File.Exists(RemarksFile))
                return new Dictionary<int, string>();

            var json = System.IO.File.ReadAllText(RemarksFile);
            return JsonConvert.DeserializeObject<Dictionary<int, string>>(json) ?? new Dictionary<int, string>();
        }

        // Save remarks to file
        private static void SaveRemarks(Dictionary<int, string> remarks)
        {
            var json = JsonConvert.SerializeObject(remarks, Formatting.Indented);
            System.IO.File.WriteAllText(RemarksFile, json);
        }
         private async Task SendRCSTemplateStatusEmail(RCSTemplates template, string statusText)
        {
            _ = Task.Run(async () =>
            {
                await emailNotificationSendingService.SendTemplateApprovalStatusEmailAsync(template.UserId, template.TemplateName, "RCS Template", statusText);
            });
        }
        #endregion

        #region API Report
        [HttpGet]
        public IActionResult _APIReport()
        {
            return View();
        }
        [HttpGet]

        public virtual async Task<IActionResult> APIReportList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            try {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            var messageType = HttpContext.Request.Query["MessageType"].ToString();
            var templateName = HttpContext.Request.Query["TemplateName"].ToString();
            var agentName = HttpContext.Request.Query["AgentName"].ToString();
            var maskId = HttpContext.Request.Query["MaskId"].ToString();

            // Store the campaignName value sent to the searchkeyvalue
            HttpContext.Session.SetString("MessageType", messageType);
            HttpContext.Session.SetString("TemplateName", templateName);
            HttpContext.Session.SetString("AgentName", agentName);
            HttpContext.Session.SetString("MaskId", maskId);
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (userFromSession != null)
            {
                TempData["MessageType"] = messageType;
                TempData["TemplateName"] = templateName;
                TempData["AgentName"] = agentName;
                TempData["MaskId"] = maskId;
                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    searchKeyValue.Add("DateBetween", startDate + "|" + endDate);

                if (!string.IsNullOrEmpty(messageType))
                {
                    searchKeyValue.Add("MessageType", messageType);
                }
                if (!string.IsNullOrEmpty(templateName))
                {
                    searchKeyValue.Add("TemplateName", templateName);
                }
                if (!string.IsNullOrEmpty(agentName))
                {
                    searchKeyValue.Add("AgentName", agentName);
                }
                if (!string.IsNullOrEmpty(maskId))
                {
                    searchKeyValue.Add("MaskId", maskId);
                }

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                //whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "RCSTeamplateId", ColumnValue = 0 });
                //if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                //{
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                //}
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await rCSSentboxapiReportService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_APIReportGrid", result.Data);
                }

                return PartialView("_APIReportGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("Index");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred.", true);
                return PartialView("_DeliveryReportGrid");
            }
        }
        #endregion

        #region Delivery Rport

        [HttpGet]
        public IActionResult _DeliveryReport()
        {
           
            return View();
        }


        #region Data Grid for DeliveryList
        /// <summary>
        /// Author :  Kinjal
        /// This Method Get List Using Default grid list method from DeliveryList Table and Bind in MVC Gridview by username 
        /// </summary>
        /// <param name = "startDate" ></ param >
        /// < param name="endDate"></param>
        /// <param name = "page" ></ param >
        /// < param name="rows"></param>
        /// <returns>Return DeliveryList List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> DeliveryList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            try
            {
                var userFromSessionJson = HttpContext.Session.GetString("SetUser");
                Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
                int rcsCampaignId = HttpContext.Session.GetInt32("RCSCampaignId") ?? 0;
                var number = HttpContext.Request.Query["Number"].ToString();
                var maskId = HttpContext.Request.Query["MaskId"].ToString();
                var deliveryStatus = HttpContext.Request.Query["DeliveryStatus"].ToString();

                // Store the campaignName value sent to the searchkeyvalue
                HttpContext.Session.SetString("number", number);
                HttpContext.Session.SetString("maskId", maskId);
                HttpContext.Session.SetString("deliveryStatus", deliveryStatus);
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (userFromSession != null)
                {
                    TempData["Number"] = number;
                    TempData["MaskId"] = maskId;
                    TempData["DeliveryStatus"] = deliveryStatus;
                    if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                        searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                    if (!string.IsNullOrEmpty(number))
                    {
                        searchKeyValue.Add("Number", number);
                    }
                    if (!string.IsNullOrEmpty(maskId))
                    {
                        searchKeyValue.Add("MaskId", maskId);
                    }
                    if (!string.IsNullOrEmpty(deliveryStatus))
                    {
                        searchKeyValue.Add("DeliveryStatus", deliveryStatus);
                    }

                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                    //if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                    //{
                        whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                    //}
                    if (rcsCampaignId != 0)
                    {
                        whereFilter.Add(new DataSourceFilter  { FilterType = FilterType.Equal, Column = "RCSCampaignId", ColumnValue = rcsCampaignId });
                      
                    }
                    DataSourceRequest request = new DataSourceRequest
                    {
                        Page = page,
                        Rows = (rows ?? 10),
                        WhereFilter = whereFilter,
                        SearchKeyValue = searchKeyValue,
                    };
                    DataSourceResult result = await rCSDeliveryReportService.GetListForGrid(request);
                    ViewBag.TotalRows = result.Total;
                    if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return PartialView("_DeliveryReportGrid", result.Data);
                    }
                    return PartialView("_DeliveryReportGrid", result.Data);
                }
                else
                {
                    ErrorNotification("User Not Found", true);
                    return PartialView("_DeliveryReportGrid");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred.", true);
                return PartialView("_DeliveryReportGrid");
            }
        }
        #endregion
        #endregion

        #region Private Method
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
        #endregion
    }
}
