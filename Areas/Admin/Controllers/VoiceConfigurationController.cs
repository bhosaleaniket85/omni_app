using MailChimp.Net.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class VoiceConfigurationController(IVoiceUserSettingService voiceUserSettingService, IIVRCampaignService iVRCampaignService, IPlanDetailService planDetailService, IPRINumbersService pRINumbersService, ICampaignFlowService voiceCampaignFlowService, IIVRCDRReportService iVRCDRReportService, ICTCUserCampaignService cTCUserCampaignService, IAsteriskServerService asteriskServerService, IUsersService usersService, IPRINumbersService priNumbersService, IResourceFilesService resourceFilesService, ITTSTemplatesService tTSTemplatesService, INLogService nLogService, IWorkContext workContext,IEmailNotificationSendingService emailNotificationSendingService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index(int userId)
        {
            VoiceUserSettings voiceUserSettings = await voiceUserSettingService.GetUserSettings(userId);

            //var voicePlans = await voiceUserSettingService.GetVoicePlanAsync();
            //// Convert VoicePlans to SelectListItem
            //ViewBag.AssignedVoicePlan = voicePlans.Select(vp => new SelectListItem
            //{
            //    Value = vp.PlanId.ToString(),
            //    Text = vp.PlanName
            //}).ToList();
            //ViewBag.AssignedVoicePlan = await voiceUserSettingService.GetVoicePlanAsync();
            var user = await usersService.GetByIdAsync(userId); // Assuming you have a method like this
            int userRole = user.RoleId; // Assuming the user's role is stored in `RoleId`
            BindIncomingFreePriNumbers(userId, userRole);
            BindUserBotFlows(userId);
            // BindIncomingFreePriNumbers(userId);
            BindUserVoicePlan(voiceUserSettings.AssignedVoicePlan);
            // BindVoicePriNumbers(userId);
            BindVoicePriNumbers(userId, userRole);
            var asteriskServersList = await asteriskServerService.GetAllActiveAsteriskServersAsync();
            ViewBag.AsteriskServers = new SelectList(asteriskServersList, "AsteriskServerId", "ServerName");
            var usersList = await usersService.GetAllUsersList();
            ViewBag.UsersList = new SelectList(usersList, "UserId", "UserName");
            return View();
        }

        /// <summary>
        /// Author :  Nisha
        /// This method will add the records in voiceusersetting Table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        //[HttpPost]
        //public async Task<IActionResult> AddVoiceSettings(VoiceUserSettings model)
        //{
        //    var userFromSessionJson = HttpContext.Session.GetString("SetUser");
        //    Users user = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
        //    VoiceUserSettings existModel = await voiceUserSettingService.GetByUserIdAsync(model.UserId);
        //    if (model.VoiceUserSettingId > 0)
        //    {
        //        if (model.LowCreditNotification == true && model.LowCreditUnit < 0)
        //        {
        //            return Json(new { error = true, message = "Please enter low credit units." });
        //        }
        //        if (model.EmailLowCreditNotification == true && model.LowCreditEmailId == null)
        //        {
        //            return Json(new { error = true, message = "Please enter email address." });
        //        }
        //        if (model.VoiceLowCreditNotification == true && model.LowCreditVoiceNumbers == null)
        //        {
        //            return Json(new { error = true, message = "Please enter voice number for low credit." });
        //        }
        //        await voiceUserSettingService.UpdateAsync(model);
        //        await nLogService.Info($"User status changed by {workContext.CurrentUser.UserName} for user {user.UserName}.", typeof(VoiceConfigurationController));
        //        return Json(new { success = true, message = "User status updated successfully." });
        //    }
        //    //return RedirectToAction(nameof(Index));
        //    return RedirectToAction(nameof(Index));

        //}
        [HttpPost]
        public async Task<IActionResult> AddVoiceSettings(VoiceUserSettingsViewModel model)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users user = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            var existingModel = await voiceUserSettingService.GetUserSettings(model.UserId);

            if (existingModel != null)
            {
                // Only update fields that are explicitly provided
                existingModel.TransCuttingLimit = model.TransCuttingLimit > 0 ? model.TransCuttingLimit : existingModel.TransCuttingLimit;
                existingModel.TransCuttingPercentage = model.TransCuttingPercentage > 0 ? model.TransCuttingPercentage : existingModel.TransCuttingPercentage;
                existingModel.ResellerEnabledForCutting = model.ResellerEnabledForCutting;
                existingModel.IsDeliveryBaseUser = model.IsDeliveryBaseUser;
                existingModel.CreditAdjustmentDays = model.CreditAdjustmentDays > 0 ? model.CreditAdjustmentDays : existingModel.CreditAdjustmentDays;
                existingModel.NextCreditAdjustDate = model.NextCreditAdjustDate > DateTime.MinValue ? model.NextCreditAdjustDate : existingModel.NextCreditAdjustDate;
                existingModel.SecureReportingEnabled = model.SecureReportingEnabled;
                existingModel.IsAPIUser = model.IsAPIUser;
                existingModel.IsRetryModeEnabled = model.IsRetryModeEnabled;
                existingModel.IsFileApprovalRights = model.IsFileApprovalRights;
                existingModel.IsCLIMode = model.IsCLIMode;
                existingModel.IsIVRPlanEnabled = model.IsIVRPlanEnabled;
                existingModel.AutoRefundDeliveryStatus = !string.IsNullOrEmpty(model.AutoRefundDeliveryStatus) ? model.AutoRefundDeliveryStatus : existingModel.AutoRefundDeliveryStatus;
                existingModel.LastDeliveryRefundCalculated = model.LastDeliveryRefundCalculated > DateTime.MinValue ? model.LastDeliveryRefundCalculated : existingModel.LastDeliveryRefundCalculated;
                existingModel.CuttingEnabled = model.CuttingEnabled;
                existingModel.IsOverSellingUser = model.IsOverSellingUser;
                existingModel.IsTTSUserEnabled = model.IsTTSUserEnabled;
                existingModel.StartTime = model.StartTime.HasValue ? model.StartTime : existingModel.StartTime;
                existingModel.EndTime = model.EndTime.HasValue ? model.EndTime : existingModel.EndTime;

                await voiceUserSettingService.UpdateAsync(existingModel);
                nLogService.Info($"User settings updated by {user.UserName}.", typeof(VoiceConfigurationController));
                return Json(new { success = true, message = "User settings updated successfully." });
            }
            {
                var newSettings = new VoiceUserSettings
                {
                    UserId = model.UserId,
                    TransCuttingLimit = model.TransCuttingLimit,
                    TransCuttingPercentage = model.TransCuttingPercentage,
                    ResellerEnabledForCutting = model.ResellerEnabledForCutting,
                    IsDeliveryBaseUser = model.IsDeliveryBaseUser,
                    CreditAdjustmentDays = model.CreditAdjustmentDays,
                    SecureReportingEnabled = model.SecureReportingEnabled,
                    IsAPIUser = model.IsAPIUser,
                    IsRetryModeEnabled = model.IsRetryModeEnabled,
                    IsFileApprovalRights = model.IsFileApprovalRights,
                    IsCLIMode = model.IsCLIMode,
                    IsIVRPlanEnabled = model.IsIVRPlanEnabled,
                    AutoRefundDeliveryStatus = model.AutoRefundDeliveryStatus,
                    LastDeliveryRefundCalculated = model.LastDeliveryRefundCalculated,
                    NextCreditNotificationDate = DateTime.UtcNow,
                    CuttingEnabled = model.CuttingEnabled,
                    IsOverSellingUser = model.IsOverSellingUser,
                    IsTTSUserEnabled = model.IsTTSUserEnabled,
                    StartTime = model.EndTime,
                    EndTime = model.EndTime
                };

                await voiceUserSettingService.AddAsync(newSettings);
                nLogService.Info($"Voice settings created by {user.UserName}.", typeof(VoiceConfigurationController));
                return Json(new { success = true, message = "Voice settings added successfully." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddupdateLowCreditVoiceSettings(VoiceLowCreditSettingsViewModel model)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users user = JsonConvert.DeserializeObject<Users>(userFromSessionJson);

            // Validations
            if (model.LowCreditNotification && model.LowCreditUnit <= 0)
                return Json(new { success = false, message = "Please enter low credit units." });

            if (model.EmailLowCreditNotification && string.IsNullOrWhiteSpace(model.LowCreditEmailId))
                return Json(new { success = false, message = "Please enter email address." });

            if (model.VoiceLowCreditNotification && string.IsNullOrWhiteSpace(model.LowCreditVoiceNumbers))
                return Json(new { success = false, message = "Please enter voice number for low credit." });

            // Fetch existing settings
            var existingModel = await voiceUserSettingService.GetUserSettings(model.UserId);

            if (existingModel != null)
            {
                existingModel.LowCreditNotification = model.LowCreditNotification;
                existingModel.LowCreditUnit = model.LowCreditUnit > 0 ? model.LowCreditUnit : existingModel.LowCreditUnit;
                existingModel.EmailLowCreditNotification = model.EmailLowCreditNotification;
                existingModel.LowCreditEmailId = !string.IsNullOrWhiteSpace(model.LowCreditEmailId)
                    ? model.LowCreditEmailId
                    : existingModel.LowCreditEmailId;
                existingModel.VoiceLowCreditNotification = model.VoiceLowCreditNotification;
                existingModel.LowCreditVoiceNumbers = !string.IsNullOrWhiteSpace(model.LowCreditVoiceNumbers)
                    ? model.LowCreditVoiceNumbers
                    : existingModel.LowCreditVoiceNumbers;
                existingModel.AssignedVoicePlan = model.AssignedVoicePlan > 0
                    ? model.AssignedVoicePlan
                    : existingModel.AssignedVoicePlan;

                await voiceUserSettingService.UpdateAsync(existingModel);
                nLogService.Info($"Voice Lowcredit settings updated by {user.UserName}.", typeof(VoiceConfigurationController));
                return Json(new { success = true, message = "Voice Lowcredit settings updated successfully." });
            }
            else
            {
                var newSettings = new VoiceUserSettings
                {
                    UserId = model.UserId,
                    LowCreditNotification = model.LowCreditNotification,
                    LowCreditUnit = model.LowCreditUnit,
                    EmailLowCreditNotification = model.EmailLowCreditNotification,
                    LowCreditEmailId = model.LowCreditEmailId,
                    VoiceLowCreditNotification = model.VoiceLowCreditNotification,
                    LowCreditVoiceNumbers = model.LowCreditVoiceNumbers,
                    AssignedVoicePlan = model.AssignedVoicePlan,
                    NextCreditNotificationDate = DateTime.UtcNow
                };

                await voiceUserSettingService.AddAsync(newSettings);
                nLogService.Info($"Voice Lowcredit settings created by {user.UserName}.", typeof(VoiceConfigurationController));
                return Json(new { success = true, message = "Voice Lowcredit settings added successfully." });
            }
        }

        #region Incoming
        [HttpGet]
        public IActionResult Incoming()
        {
            return View();
        }
        [HttpGet]
        public virtual async Task<IActionResult> IncomingList(int page = 1, int? rows = null, string CampaignId = "", string number = "", string maskNumber = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(CampaignId))
                    searchKeyValue.Add("CampaignId", CampaignId);
                if (!string.IsNullOrEmpty(number))
                    searchKeyValue.Add("Number", number.Trim());
                if (!string.IsNullOrEmpty(maskNumber))
                    searchKeyValue.Add("MaskNumber", maskNumber.Trim());
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "CampaignId", ColumnValue = 0 });
                if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                }
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await iVRCampaignService.GetCampaignInfoListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IncomingGrid", result.Data);
                }

                return PartialView("_IncomingGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("Index");
            }
        }
        [HttpPost]

        public async Task<IActionResult> ChangeCampStatus(int campaignId, EnumVoiceCampaignStatus statusToUpdate)
        {
            string message = string.Empty;
            try
            {
                var existingCampaignId = await iVRCampaignService.GetStatusById(campaignId);
                if (existingCampaignId != null)
                {
                    switch (statusToUpdate)
                    {
                        case EnumVoiceCampaignStatus.Blocked:
                            //existingCampaignId.Status = (int)EnumCampaignStatus.Running;
                            //await iVRCDRReportService.UpdateStatus(existingCampaignId);
                            //TempData["SuccessMsg"] = "Campaign Bloked successfully";
                            break;
                        case EnumVoiceCampaignStatus.Running:
                            existingCampaignId.Status = (int)EnumVoiceCampaignStatus.Running;
                            await iVRCampaignService.UpdateStatus(existingCampaignId);
                            message = "Campaign Start successfully";
                            break;
                        case EnumVoiceCampaignStatus.Stopped:
                            existingCampaignId.Status = (int)EnumVoiceCampaignStatus.Stopped;
                            await iVRCampaignService.UpdateStatus(existingCampaignId);
                            message = "Campaign Stopped successfully";
                            break;
                        default:
                            break;
                    }
                }
                else
                {
                    message = "Error occurred while changing request";
                }

            }
            catch (Exception ex)
            {
                message = ex.Message;
            }
            nLogService.Info("ChangeStatus by UserId " + workContext.CurrentUser.UserId + " and campaignId " + campaignId + " and statusToUpdate " + statusToUpdate, typeof(SmsConfigurationController));
            return Json(new { success = true, message = message });
        }
        [HttpPost]
        public async Task<IActionResult> AddNewIncomingNumber(IVRCampaigns model)
        {
            try
            {
                var userFromSessionJson = HttpContext.Session.GetString("SetUser");
                Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
                IVRCampaigns newCampaign = new IVRCampaigns
                {
                    CampaignName = model.CampaignName.Trim(),
                    Status = (int)EnumVoiceCampaignStatus.Running,
                    PriNumberId = model.PriNumberId,
                    BotFlowId = model.BotFlowId,
                    UserId = userFromSession.UserId,
                };
                await iVRCampaignService.AddAsync(newCampaign);
                return Json(new { success = true, message = "Number Configured Successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { error = true, message = ex.Message });
            }
            return View();
        }

        public async Task<IActionResult> DeleteCampaign(int campaignId)
        {
            string message = string.Empty;
            try
            {
                var result = await iVRCampaignService.DeleteCamapigndata(campaignId);
                if (result != 0)
                {
                    message = "Campaign Deleted Successfully ";
                    return Json(new { success = true, message = message });
                }
                else
                {
                    message = "Error occurred while deleting !";
                    return Json(new { success = false, message = message });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
            }
            return RedirectToAction("Index");
        }


        #endregion

        #region OutGoing
        [HttpGet]
        public IActionResult OutGoing()
        {
            return View();
        }

        [HttpGet]
        public virtual async Task<IActionResult> OutgoingList(int page = 1, int? rows = null, string CampaignId = "", string number = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(CampaignId))
                    searchKeyValue.Add("CampaignId", CampaignId);
                if (!string.IsNullOrEmpty(number))
                    searchKeyValue.Add("Number", number.Trim());

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });
                if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "ResellerUserId", ColumnValue = userFromSession.UserId });
                }

                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await pRINumbersService.GetListForGrid(request);
                //DataSourceResult result = await iVRCampaignService.GetVoiceCampaignInfoListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_OutGoingGrid", result.Data);
                }

                return PartialView("_OutGoingGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddNewOutgoingNumber(IVRCampaigns model)
        {
            try
            {
                var userFromSessionJson = HttpContext.Session.GetString("SetUser");
                Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
                IVRCampaigns newCampaign = new IVRCampaigns
                {
                    CampaignName = model.CampaignName.Trim(),
                    PriNumberId = model.PriNumberId,
                    BotFlowId = model.BotFlowId,
                    UserId = userFromSession.UserId,
                    Status = 1
                };
                await iVRCampaignService.AddAsync(newCampaign);
                return Json(new { success = true, message = "Voice Number Configured Successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { error = true, message = ex.Message });
            }
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> DeletePriNumber(int priNumberId, int productId)
        {
            try
            {
                var result = await iVRCampaignService.DeletePrimenodata(priNumberId, productId);
                if (result != 0)
                {
                    TempData["SuccessMsg"] = "Campaign Deleted Successfully.";
                    return Json(new { success = true, message = "Campaign deleted successfully." });
                }
                else
                {
                    TempData["ErrorMsg"] = "Error occurred while deleting!";
                    return Json(new { success = false, message = "Deletion failed." });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region ClickToCall
        [HttpGet]
        public IActionResult ClickToCall()
        {
            return View();
        }

        [HttpGet]
        public virtual async Task<IActionResult> ClickToCallList(int page = 1, int? rows = null, string CTCUserCampaignId = "", string ChannelNumber = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(CTCUserCampaignId))
                    searchKeyValue.Add("CTCUserCampaignId", CTCUserCampaignId);
                if (!string.IsNullOrEmpty(ChannelNumber))
                    searchKeyValue.Add("ChannelNumber", ChannelNumber.Trim());

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "CTCUserCampaignId", ColumnValue = 0 });
                if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                }
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await iVRCampaignService.GetC2CCampaignInfoListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_ClickToCallGrid", result.Data);
                }

                return PartialView("_ClickToCallGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddNewCTCCampaign(CtcUserCampaign model)
        {
            try
            {
                var userFromSessionJson = HttpContext.Session.GetString("SetUser");
                Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
                CtcUserCampaign newCampaign = new CtcUserCampaign
                {
                    CampaignName = model.CampaignName.Trim(),
                    AgentAllowed = model.AgentAllowed,
                    Status = (int)EnumVoiceCampaignStatus.Running,
                    UserId = userFromSession.UserId,
                    PriNumberId = model.PriNumberId,
                };
                await cTCUserCampaignService.AddAsync(newCampaign);
                return Json(new { success = true, message = "CTCCampaign Configured Successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { error = true, message = ex.Message });
            }
            return View();
        }

        //[HttpGet]
        //public async Task<IActionResult> GetCTCCampaignData(int cTCUserCampaignId)
        //{
        //    Viewctcusercampaign campaign = await cTCUserCampaignService.GetCtcUserCampaignById(cTCUserCampaignId);
        //    if (campaign == null)
        //        return NotFound();

        //    return PartialView("_EditCTCConfiguration", campaign); // must match view filename
        //}
        [HttpGet]
        public async Task<IActionResult> GetCTCCampaignData(int cTCUserCampaignId)
        {
            Viewctcusercampaign campaign = await cTCUserCampaignService.GetCtcUserCampaignById(cTCUserCampaignId);

            if (campaign == null)
                return NotFound();

            return Json(campaign);
        }



        [HttpGet]
        public IActionResult GetCTCUserCampaignById(int id)
        {
            var model = cTCUserCampaignService.GetCtcUserCampaignById(id);

            if (model == null)
                return NotFound();

            return Json(model);
        }

        public async Task<IActionResult> EditCTCCampaign(Viewctcusercampaign model)
        {
            var user = workContext.CurrentUser;

            if (model.CTCUserCampaignId > 0)
            {
                var ctcUserCampaign = await cTCUserCampaignService.GetByIdAsync(model.CTCUserCampaignId);
                if (ctcUserCampaign != null)
                {
                    ctcUserCampaign.CampaignName = model.CampaignName;
                    ctcUserCampaign.Status = model.Status;
                    ctcUserCampaign.PriNumberId = model.PriNumberId;
                    ctcUserCampaign.UserId = model.UserId;
                    ctcUserCampaign.IsWebHookEnable = model.IsWebHookEnable;
                    ctcUserCampaign.WebHookUrl = model.WebHookUrl;
                    ctcUserCampaign.NotifyOnCallStatus = model.NotifyOnCallStatus;
                    ctcUserCampaign.CTCAutoReplyApi = model.CTCAutoReplyApi;
                    ctcUserCampaign.CTCAutoReplyMessage = model.CTCAutoReplyMessage;
                    ctcUserCampaign.NotifyOnCallStatus = model.NotifyOnCallStatus;
                    ctcUserCampaign.AgentAllowed = model.AgentAllowed;

                    await cTCUserCampaignService.Updatedata(ctcUserCampaign);
                    return Json(new { success = true, message = "CTC Campaign updated successfully." });
                }
                else
                {
                    return Json(new { success = false, message = "CTC Campaign not found." });
                }
            }
            else
            {
                var newCampaign = new CtcUserCampaign
                {
                    CampaignName = model.CampaignName,
                    UserId = user.UserId,
                    Status = model.Status,
                    PriNumberId = model.PriNumberId,
                    IsNotificationEnable = model.IsNotificationEnable,
                    CTCAutoReplyApi = model.CTCAutoReplyApi,
                    CTCAutoReplyMessage = model.CTCAutoReplyMessage,
                    IsWebHookEnable = model.IsWebHookEnable,
                    WebHookUrl = model.WebHookUrl,
                    NotifyOnCallStatus = model.NotifyOnCallStatus,
                    AgentAllowed = model.AgentAllowed,
                    IsSoftDeleted = false,

                };

                await cTCUserCampaignService.AddAsync(newCampaign);
                return Json(new { success = true, message = "CTC Campaign created successfully." });
            }
        }


        public async Task<IActionResult> ChangeCTCCampStatus(int cTCUserCampaignId, EnumVoiceCampaignStatus statusToUpdate)
        {
            string message = string.Empty;
            try
            {
                var existingCampaignId = await cTCUserCampaignService.GetStatusById(cTCUserCampaignId);
                if (existingCampaignId != null)
                {
                    switch (statusToUpdate)
                    {
                        case EnumVoiceCampaignStatus.Blocked:
                            //existingCampaignId.Status = (int)EnumCampaignStatus.Running;
                            //await iVRCDRReportService.UpdateStatus(existingCampaignId);
                            //TempData["SuccessMsg"] = "Campaign Bloked successfully";
                            break;
                        case EnumVoiceCampaignStatus.Running:
                            existingCampaignId.Status = (int)EnumVoiceCampaignStatus.Running;
                            await cTCUserCampaignService.UpdateStatus(existingCampaignId);
                            message = "Campaign Start successfully";
                            break;
                        case EnumVoiceCampaignStatus.Stopped:
                            existingCampaignId.Status = (int)EnumVoiceCampaignStatus.Stopped;
                            await cTCUserCampaignService.UpdateStatus(existingCampaignId);
                            message = "Campaign Stopped successfully";
                            break;
                        default:
                            break;
                    }
                }
                else
                {
                    message = "Error occurred while changing request";
                }

            }
            catch (Exception ex)
            {
                message = ex.Message;
            }
            nLogService.Info("ChangeStatus by UserId " + workContext.CurrentUser.UserId + " and CTCUserCampaignId " + cTCUserCampaignId + " and statusToUpdate " + statusToUpdate, typeof(SmsConfigurationController));
            return Json(new { success = true, message = message });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCTCCampaign(int cTCUserCampaignId)
        {
            try
            {
                var result = await iVRCampaignService.DeleteCTCCamapigndata(cTCUserCampaignId);
                if (result != 0)
                {
                    TempData["SuccessMsg"] = "CTCCampaign Deleted Successfully.";
                    return Json(new { success = true, message = "CTCCampaign deleted successfully." });
                }
                else
                {
                    TempData["ErrorMsg"] = "Error occurred while deleting!";
                    return Json(new { success = false, message = "Deletion failed." });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region TextToSpeech
        [HttpGet]
        public IActionResult TextToSpeech()
        {
            return View();
        }
        [HttpGet]
        public virtual async Task<IActionResult> TextToSpeechList(int page = 1, int? rows = null, string CampaignId = "", string number = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(CampaignId))
                    searchKeyValue.Add("CampaignId", CampaignId);
                if (!string.IsNullOrEmpty(number))
                    searchKeyValue.Add("Number", number.Trim());

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });
                if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "ResellerUserId", ColumnValue = userFromSession.UserId });
                }
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await pRINumbersService.GetTTSListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_TextToSpeechGrid", result.Data);
                }

                return PartialView("_TextToSpeechGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddNewTTSNumber(IVRCampaigns model)
        {
            try
            {
                var userFromSessionJson = HttpContext.Session.GetString("SetUser");
                Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
                IVRCampaigns newCampaign = new IVRCampaigns
                {
                    CampaignName = model.CampaignName.Trim(),
                    PriNumberId = model.PriNumberId,
                    UserId = userFromSession.UserId,
                    Status = 0,

                };
                await iVRCampaignService.AddAsync(newCampaign);
                return Json(new { success = true, message = "Voice Number Configured Successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { error = true, message = ex.Message });
            }
            return View();
        }

        public async Task<IActionResult> DeleteTTSCampaign(int priNumberId, int productId)
        {
            try
            {
                var result = await iVRCampaignService.DeleteTTSCamapigndata(priNumberId, productId);
                if (result != 0)
                {
                    TempData["SuccessMsg"] = "TTSCampaign Deleted Successfully.";
                    return Json(new { success = true, message = "TTSCampaign deleted successfully." });
                }
                else
                {
                    TempData["ErrorMsg"] = "Error occurred while deleting!";
                    return Json(new { success = false, message = "Deletion failed." });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public virtual async Task<IActionResult> TemplateList(string TemplateName = "", string Status = "", int page = 1, int? rows = null)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(TemplateName))
                    searchKeyValue.Add("TemplateName", TemplateName);
                if (!string.IsNullOrEmpty(Status))
                    searchKeyValue.Add("Status", Status);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
        {
            new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 }
        };

                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    SearchKeyValue = searchKeyValue,
                    WhereFilter = whereFilter
                };

                DataSourceResult result = await tTSTemplatesService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;

                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_TTSTemplateGrid", result.Data);
                }

                return PartialView("_TTSTemplateGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> ChangeStatus(int ttsTemplateId, EnumTemplateStatus statusToUpdate)
        {
            bool success = false;
            string resultMessage = string.Empty;
            string requestStatusText = string.Empty;

            try
            {
                var template = await tTSTemplatesService.GetByIdAsync(ttsTemplateId);

                if (template == null)
                {
                    resultMessage = "Template not found.";
                }
                else if (!Enum.IsDefined(typeof(EnumTemplateStatus), statusToUpdate))
                {
                    resultMessage = "Invalid status value.";
                }
                else if (statusToUpdate == EnumTemplateStatus.Pending)
                {
                    resultMessage = "No change applied for 'Pending' status.";
                }
                else
                {
                    // Update status
                    template.Status = (int)statusToUpdate;
                    await tTSTemplatesService.UpdateAsync(template);

                    success = true;
                    resultMessage = statusToUpdate == EnumTemplateStatus.Approve
                        ? "Template approved successfully."
                        : "Template disapproved successfully.";

                    requestStatusText = statusToUpdate == EnumTemplateStatus.Approve ? "Approved" : "Disapproved";

                    // Email logic
                    _ = Task.Run(async () =>
                    {
                        await emailNotificationSendingService.SendTemplateApprovalStatusEmailAsync(template.UserId, template.TemplateName, "TTS Template", requestStatusText);
                    });
                }
            }
            catch (Exception ex)
            {
                resultMessage = $"Exception: {ex.Message}";
            }

            return Json(new { success, message = resultMessage });
        }
        

        #endregion

        #region File Gallery
        [HttpGet]
        public virtual async Task<IActionResult> FileGalleryList(int page = 1, int? rows = null, string fileName = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(fileName))
                    searchKeyValue.Add("SoundFileName", fileName);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "SoundFileResourcesId", ColumnValue = 0 });
                if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                }
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await resourceFilesService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_FileGalleryGrid", result.Data);
                }

                return PartialView("_FileGalleryGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("Index");
            }
        }
        [HttpPost]
        public async Task<IActionResult> DeleteFileGallery(int soundFileResourcesId)
        {
            try
            {
                var result = await resourceFilesService.DeleteAsync(soundFileResourcesId);
                if (result != 0)
                {
                    TempData["SuccessMsg"] = "File Deleted Successfully.";
                    return Json(new { success = true, message = "File deleted successfully." });
                }
                else
                {
                    TempData["ErrorMsg"] = "Error occurred while deleting!";
                    return Json(new { success = false, message = "Deletion failed." });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
                return Json(new { success = false, message = ex.Message });
            }
        }


        #endregion

        #region Private Method
        private void BindUserBotFlows(int userId)
        {
            var campaignFlows = voiceCampaignFlowService.GetCampaignFlowsUserIdAsync(userId).Result;
            ViewBag.VoiceCampaignFlowId = new SelectList(campaignFlows ?? Enumerable.Empty<CampaignsFlow>(), "CampaignFlowId", "CampaignFlowName");

        }
        //private void BindIncomingFreePriNumbers(int userId)
        //{
        //    var pRINumbers = pRINumbersService.GetIncomingFreePriNumbers(userId).Result;
        //    ViewBag.pRINumbers = new SelectList(pRINumbers, "PriNumberId", "Number");
        //}
        private void BindIncomingFreePriNumbers(int userId, int userRole)
        {
            var pRINumbers = pRINumbersService.GetIncomingFreePriNumbers(userId, userRole).Result;
            ViewBag.pRINumbersIncoming = new SelectList(pRINumbers ?? Enumerable.Empty<PRINumbers>(), "PriNumberId", "Number");
        }



        private void BindUserVoicePlan(int planId)
        {
            var voicePlans = planDetailService.GetVoicePlansByUserPlanIdAsync(planId).Result;
            //ViewBag.AssignedVoicePlan = new SelectList(voicePlans, "PlanId", "PlanName");
            ViewBag.AssignedVoicePlan = new SelectList(voicePlans ?? Enumerable.Empty<PlanDetails>(), "PlanId", "PlanName");

        }

        private void BindVoicePriNumbers(int userId, int userRole)
        {
            var pRINumbers = pRINumbersService.GetPriNumbersByUserId(userId).Result;
            //ViewBag.pRINumbers = new SelectList(pRINumbers, "PriNumberId", "Numbers");
            ViewBag.pRINumbers = new SelectList(pRINumbers ?? Enumerable.Empty<PRINumbers>(), "PriNumberId", "Number");

        }








        #endregion





    }
}