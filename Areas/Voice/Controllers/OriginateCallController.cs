using Akka.Dispatch.SysMsg;
using MailChimp.Net.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.OutboundModel.OgCallModels;
using OmniApp.Services.FactoryServices.Outbound;
using OmniApp.UI.Controllers;
using System.Data;
using System.Text.Json;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class OriginateCallController : BaseController
    {

        private readonly ISaveVoiceCallFactory _saveVoiceCallFactory;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IWorkContext _workContext;
        /// <summary>
        /// Author: Roshni  
        /// Initializes a new instance of the <see cref="OriginateCallController"/> class.
        /// </summary>
        /// <param name="saveVoiceCallFactory">The service responsible for saving voice calls.</param>
        /// <param name="webHostEnvironment">The environment information for the web hosting.</param>
        /// <param name="workContext">The work context, providing user-related information.</param>
        public OriginateCallController(ISaveVoiceCallFactory saveVoiceCallFactory, IWebHostEnvironment webHostEnvironment, IWorkContext workContext)
        {
            _saveVoiceCallFactory = saveVoiceCallFactory;
            _webHostEnvironment = webHostEnvironment;
            _workContext = workContext;
        }

        /// <summary>
        /// Author : Roshni
        /// Store User Uploaded Media File in TempSoundFiles Directory
        /// </summary>
        private string StorageRoot
        {
            get { return Path.Combine(_webHostEnvironment.WebRootPath, "JobUpload"); }
        }
        /// <summary>
        /// Author : Roshni
        /// Loads the initial data for the voice campaign index view, including user-specific settings, 
        /// voice plans, PRI numbers, and campaign flows. Sets ViewBags used by the view for dropdowns and toggles.
        /// </summary>
        /// <returns>Returns the Index view with a prepopulated <see cref="OutCampaignModel"/>.</returns>
        public IActionResult Index()
        {
            int userId = _workContext.CurrentUser.UserId;
            var userSetting = _saveVoiceCallFactory.GetUserSettingByIdAsync(userId).Result;
            if (userSetting != null)
            {
                ViewBag.IsCLIMode = userSetting.IsCLIMode;

                var voicePlan = _saveVoiceCallFactory.GetVoicePlansByUserPlanIdAsync(userSetting.AssignedVoicePlan).Result;
                voicePlan ??= new List<PlanDetails>();
                ViewBag.PlanId = new SelectList(voicePlan, "PlanId", "PlanName");

                var priNumbers = _saveVoiceCallFactory.GetPriNumbersByUserId(userId).Result;
                priNumbers ??= new List<PRINumbers>();
                ViewBag.PriNumberId = new SelectList(priNumbers, "PriNumberId", "Number");

                var campaignFlows = _saveVoiceCallFactory.GetVoiceCampaignFlowsUserIdAsync(userId).Result;
                campaignFlows ??= new List<CampaignsFlow>();
                ViewBag.VoiceCampaignFlowId = new SelectList(campaignFlows, "CampaignFlowId", "CampaignFlowName");
            }
            var model = new OutCampaignModel
            {
                CampaignName = DateTime.Now.ToString("dd-MMM-yyyy hh:mm:ss"),
                IsRetryModeEnabled = userSetting == null ? false : userSetting.IsRetryModeEnabled
            };
            return View(model);
        }
        /// <summary>
        /// Author : Roshni
        /// Handles the submission of a voice campaign. Saves the campaign data and returns a JSON result
        /// indicating success or failure. Redirects to the campaign report index on success.
        /// </summary>
        /// <param name="model">The campaign model submitted from the form.</param>
        /// <returns>JSON result with success status and redirect URL or error message.</returns>
        /// 
        [RequestFormLimits(MultipartBodyLengthLimit = long.MaxValue)]
        [DisableRequestSizeLimit]
        [HttpPost]
        public async Task<IActionResult> SubmitCampaign([FromForm] OutCampaignModel model)
        {
            try
            {
                var saveResult = await SaveVoiceCallAsync(model);
                if (saveResult.IsSuccess)
                {
                    return Json(new { success = true, redirectUrl = Url.Action("Index", "CampaignReport", new { Areas = "Voice" }) });
                }
                else
                {
                    return Json(new { success = false, message = "Error " + saveResult.Message });
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("SubmitCampaign :: Exception : " + ex.ToString(), true);
                return RedirectToAction("Index");
            }
        }
        /// <summary>
        /// Author : Roshni
        /// Handles scheduling of a voice campaign. Validates the model, attempts to save it,
        /// and returns a JSON response indicating the result.
        /// </summary>
        /// <param name="model">The campaign model to schedule.</param>
        /// <returns>JSON result with success status, redirect URL, or error message.</returns>
        public async Task<IActionResult> ScheduleVoiceCampaign(OutCampaignModel model)
        {
            try
            {
                var saveResult = await SaveVoiceCallAsync(model);
                if (saveResult.IsSuccess)
                {
                    return Json(new { success = true, redirectUrl = Url.Action("Index", "VoiceSchedule", new { Areas = "Voice" }) });
                }
                else
                {
                    return Json(new { success = false, message = "Error " + saveResult.Message });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Exception " + ex.ToString() });
            }
        }

        #region Private Method
        /// <summary>
        /// Author : Roshni
        /// Saves a voice call campaign if it passes validation, campaign timing, and user credit checks.
        /// </summary>
        /// <param name="model">The voice campaign model containing campaign configuration.</param>
        /// <returns>A tuple indicating success status and a corresponding message.</returns>
        private async Task<(bool IsSuccess, string Message)> SaveVoiceCallAsync(OutCampaignModel model)
        {
            bool isOriginate = false;
            List<string> numberList = new List<string>();
            List<NumberData> numberDataList = new List<NumberData>();
            decimal availableCredit = 0;
            int botFlowId = 0;
            bool IsValidCampaign = false;
            string message = "";
            int currentUserId = _workContext.CurrentUser.UserId;

            if (!await _saveVoiceCallFactory.IsCampaignNameExistsAsync(model.CampaignName))
            {
                var user = await _saveVoiceCallFactory.GetUserByIdAsync(currentUserId);
                var userSetting = await _saveVoiceCallFactory.GetUserSettingByIdAsync(currentUserId);
                var planDetail = await _saveVoiceCallFactory.GetVoicePlansByIdAsync(model.PlanId);
                var flowDetails = await _saveVoiceCallFactory.GetVoiceCampaignFlowsUserIdAsync(model.CampaignFlowId);
                var soundFile = await _saveVoiceCallFactory.GetSoundDetailsByIdAsync(model.SoundFileId);

                string startTime = userSetting.StartTime == null ? "08:02" : Convert.ToString(userSetting.StartTime);
                string endTime = userSetting.EndTime == null ? "20:50" : Convert.ToString(userSetting.EndTime);

                if (model.IsScheduleCall)
                {
                    if (Utility.ScheduleRightTime(startTime, endTime, model.ScheduleDateTime.ToString()))
                    {
                        IsValidCampaign = true;
                    }
                }
                else
                {
                    if (Utility.RightTime(startTime, endTime))
                    {
                        IsValidCampaign = true;
                    }
                }

                if (IsValidCampaign)
                {
                    if ((model.CampaignFlowId > 0 && model.SoundFileId > 0) || (model.CampaignFlowId == 0 && model.SoundFileId == 0))
                    {
                        return (false, "Please select either 'Flow' or 'Sound File,' but not both.");
                    }
                    else
                    {
                        if (model.IsTestVoiceCall)
                        {
                            model.CampaignName = model.CampaignName + "-Test";
                        }

                        int groupId = 0;
                        var groupIds = JsonSerializer.Deserialize<List<string>>(model.GroupId);
                        if (groupIds != null && groupIds.Count > 0)
                        {
                            int.TryParse(groupIds[0], out groupId);
                        }

                        numberList = await GetNumberListAsync(groupId, model.MobileNumbers, model.File, model.RemoveBlacklist, model.RemoveDuplicate);

                        if (numberList.Count > 0)
                        {
                            CallData data = new CallData
                            {
                                BotFlowId = model.CampaignFlowId,
                                BotType = flowDetails.Count() == 0 ? 1 : flowDetails.FirstOrDefault().CampaignFlowType,
                                VoiceFileId = soundFile.SoundFileResourcesId,
                                VoiceFileAliasName = soundFile.AliasName,
                                VoiceFileName = soundFile.SoundFileName,
                                PlanPulse = planDetail.Pulse,
                                PlanPulseCredit = planDetail.PulseCredit,
                                EnumPlanType = (EnumPlanType)planDetail.PlanType,
                                TotalSeconds = Convert.ToInt32(soundFile.TotalSeconds),
                                UserName = _workContext.CurrentUser.UserName,
                                TimeInterval = model.TimeInterval,
                                RetryOnCallStatus = string.IsNullOrEmpty(model.RetryOnCallStatus) ? "" : model.RetryOnCallStatus,
                                RetryCount = model.RetryAttempts,
                                IsDTMFFile = model.IsDTMFFile,
                                IsTestCampaign = model.IsTestVoiceCall,
                                UserMobileNumber = _workContext.CurrentUser.MobileNumber,
                                StartTime = startTime,
                                EndTime = endTime,
                            };
                            string objData = ConversionHelper.ObjectToJson(data);

                            numberDataList = numberList.Select(c => new NumberData
                            {
                                Number = c,
                                Status = (int)EnumDialStatus.Pending,
                                CallType = 2,
                                VoiceFileId = soundFile.SoundFileResourcesId,
                                PlanId = model.PlanId,
                                VoiceData = objData,
                                BotFlowId = model.CampaignFlowId
                            }).ToList();

                            decimal sellingPricePerCall = await _saveVoiceCallFactory.GetUserPricing(user.UserId, numberDataList.Count);
                            decimal costPerCall = Utility.GetTotalCreditsRequired(soundFile.TotalSeconds, planDetail.Pulse, sellingPricePerCall);
                            decimal creditsNeeded = costPerCall * numberDataList.Count();
                            var availableBalance = await _saveVoiceCallFactory.GetAvailableCredits(user.UserId);
                            //if (availableBalance >= creditsNeeded)
                            {
                                VoiceData voiceData = new VoiceData
                                {
                                    CampaignData = objData,
                                    CampaignName = model.CampaignName,
                                    NumberDatas = numberDataList,
                                    VoicePlanId = model.PlanId,
                                    CallerId = model.PriNumbers,
                                    CallType = EnumCallType.Transactional,
                                    RemoveBlacklist = model.RemoveBlacklist,
                                    UserId = currentUserId,
                                    AccountStatus = user.AccountStatus,
                                    Cost = costPerCall,
                                    TotalCreditneed = creditsNeeded,
                                    Interface = EnumInterfaceType.Web,
                                    CuttingEnable = userSetting.CuttingEnabled,
                                    TotalCallsCount = numberDataList.Count(),
                                    AvailableCredit = availableCredit,
                                    IsScheduleCall = model.IsScheduleCall,
                                    ScheduleDateTime = model.ScheduleDateTime
                                };


                                var saveVoiceCall = _saveVoiceCallFactory.Create(voiceData);
                                var (campaignId, msg) = await saveVoiceCall.SaveAsync();
                                isOriginate = campaignId > 0 ? true : false;
                                message = msg;
                            }
                            //else
                            //{
                            //    return (false, "Error : Failed InSufficient Credit please contact to your Administrator.");
                            //}
                        }
                        else
                        {
                            return (false, "Error : Failed to upload numbers.");
                        }
                    }
                }
                else
                {
                    return (false, "Error Sorry You Can not Do Campaign, Please Do Campaign Between " + startTime + " To " + endTime);
                }
            }
            else
            {
                return (false, "Campaign Name Already Exist, Use Different Campaign Name!");
            }
            return (isOriginate, message);
        }
        /// <summary>
        /// Author : Roshni
        /// Collects a list of valid phone numbers from group, input string, or uploaded file,
        /// and optionally removes duplicates and blacklisted entries.
        /// </summary>
        /// <param name="groupId">The contact group ID to pull numbers from.</param>
        /// <param name="numbers">Comma-separated or newline-separated string of numbers.</param>
        /// <param name="file">Uploaded file containing numbers.</param>
        /// <param name="removeBlacklist">Whether to remove blacklisted numbers.</param>
        /// <param name="removeDuplicate">Whether to remove duplicate numbers.</param>
        /// <param name="cancellationToken">Cancellation token (optional).</param>
        /// <returns>A list of cleaned and filtered numbers.</returns>
        private async Task<List<string>> GetNumberListAsync(int groupId, string numbers, IFormFile file, bool removeBlacklist, bool removeDuplicate, CancellationToken cancellationToken = default)
        {
            List<string> numberList = new List<string>();

            // Get contacts from group
            if (groupId > 0)
            {
                var groupContacts = await _saveVoiceCallFactory.GetContactsByGroupIdOrUserIdAsync(groupId, _workContext.CurrentUser.UserId);
                numberList.AddRange(groupContacts.Where(n => !string.IsNullOrWhiteSpace(n) && n.All(char.IsDigit)));
            }

            // Parse numbers from input string
            if (!string.IsNullOrWhiteSpace(numbers))
            {
                var parsedNumbers = Utility.GetListFromString(numbers);
                numberList.AddRange(parsedNumbers.Where(n => !string.IsNullOrWhiteSpace(n) && n.All(char.IsDigit)));
            }

            // Process uploaded file
            if (file != null && file.Length > 0)
            {
                Utility.SaveUploadedFile(file, _workContext.CurrentUser.UserName, StorageRoot);
                using (Stream stream = file.OpenReadStream())
                {
                    DataTable dtRecord = ExcelManager.ExcelToDataTable(stream, file.FileName, true);
                    foreach (DataRow row in dtRecord.Rows)
                    {
                        string contactNumber = row[0]?.ToString();
                        if (!string.IsNullOrWhiteSpace(contactNumber) && contactNumber.All(char.IsDigit))
                        {
                            numberList.Add(contactNumber);
                        }
                    }
                }

                //    DataTable fileContacts = Utility.GetFileContacts(file.FileName, _workContext.CurrentUser.UserName, StorageRoot);
                //foreach (DataRow row in fileContacts.Rows)
                //{
                //    string contactNumber = row[0]?.ToString();
                //    if (!string.IsNullOrWhiteSpace(contactNumber) && contactNumber.All(char.IsDigit))
                //    {
                //        numberList.Add(contactNumber);
                //    }
                //}
            }
            if (numberList.Count > 0)
            {
                // Remove duplicates if required
                if (removeDuplicate)
                {
                    numberList = numberList.Distinct().ToList();
                }

                // Check if list is empty after collection and filtering
                if (!numberList.Any())
                {
                    return numberList;
                }

                // Remove blacklisted numbers if required
                if (removeBlacklist)
                {
                    var blacklistedNumbers = await _saveVoiceCallFactory.GetBlackListNumbers(_workContext.CurrentUser.UserId);
                    numberList = numberList.Except(blacklistedNumbers).ToList();

                    var globalBlackListNumbers = await _saveVoiceCallFactory.GetBlackListGlobalNumbers(_workContext.CurrentUser.UserId);
                    numberList = numberList.Except(globalBlackListNumbers).ToList();
                }

                // Normalize numbers to valid Indian format
                numberList = numberList.Select(Utility.GetValidIndianFormatNumbers).ToList();
                return numberList;
            }
            else
            {
                return numberList;
            }
        }
        #endregion

        #region Groups
        /// <summary>
        /// Author : Roshni
        /// Retrieves a list of contact groups for the current user and formats them for display,
        /// including the group name and total contact count.
        /// </summary>
        /// <returns>A JSON result containing the list of formatted groups.</returns>

        [HttpGet]
        public async Task<JsonResult> GetGroupsList()
        {
            List<Groups> groups = new List<Groups>();
            int userId = _workContext.CurrentUser.UserId;
            string userName = _workContext.CurrentUser.UserName;
            groups = await _saveVoiceCallFactory.GetGroupsListAsync(userId);
            var list = (from c in groups
                        select new
                        {
                            c.GroupId,
                            GroupContact = c.GroupName + " --> [TotalContacts : " + c.TotalContacts + "]",
                            TotalContact = c.TotalContacts
                        }).ToList();
            return Json(list);
        }
        #endregion

        #region AudioFile
        /// <summary>
        /// Author : Roshni
        /// Get All SoundFileResource by UserId
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<JsonResult> GetSoundFileResourceList()
        {
            int userId = _workContext.CurrentUser.UserId;
            string userName = _workContext.CurrentUser.UserName;

            var soundFiles = await _saveVoiceCallFactory.GetSoundFileResourceListAsync(userId);

            var list = soundFiles.Select(c => new
            {
                Value = c.SoundFileResourcesId.ToString(),
                Text = c.SoundFileName,
                Url = $"/TempSoundFiles/{userName}/{c.AliasName}"
            }).ToList();

            return Json(list);
        }
        /// <summary>
        /// Author : Roshni
        /// Upload Sound File to SoundFileResource table
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public string UploadFile()
        {
            string message = string.Empty;
            var file = Request.Form.Files[0];
            try
            {
                string pathForSaving = Path.Combine(StorageRoot, _workContext.CurrentUser.UserName);
                var fileExtension = Path.GetExtension(file.FileName);
                string nameOfFile = Path.GetFileNameWithoutExtension(file.FileName);

                var userId = _workContext.CurrentUser.UserId;
                string FileName = $"{userId}_{nameOfFile}_{Guid.NewGuid()}{fileExtension}";

                if (!Directory.Exists(pathForSaving))
                {
                    Directory.CreateDirectory(pathForSaving);
                }
                var filePath = Path.Combine(pathForSaving, FileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    file.CopyToAsync(stream);
                }

                if (!_saveVoiceCallFactory.IsSoundFileExistsAsync(file.FileName).Result)
                {
                    int audioDuration = SoundInfo.AudioDuration(filePath);
                    var voiceUserSetttings = _saveVoiceCallFactory.GetUserSettingByIdAsync(userId).Result;
                    bool isFileApproval = voiceUserSetttings.IsFileApprovalRights;

                    var objSoundFileResource = new SoundFileResource
                    {
                        AliasName = FileName,
                        UserId = userId,
                        SoundFileName = nameOfFile,
                        UploadDateTime = DateTime.Now,
                        TotalSeconds = audioDuration,
                        Status = isFileApproval ? (int)EnumFileStatus.Approve : (int)EnumFileStatus.Pending,
                    };
                    _saveVoiceCallFactory.AddAsync(objSoundFileResource);
                    message = "File Uploaded Successfully.";
                }
                else
                {
                    message = "Sound File already exists!";
                }
            }
            catch (Exception ex)
            {
                message = ex.ToString();
            }
            return message;
        }
        #endregion
    }
}