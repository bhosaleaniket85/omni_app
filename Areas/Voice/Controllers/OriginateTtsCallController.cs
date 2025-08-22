using MailChimp.Net.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Domain.Commons;
using OmniApp.Domain.OutboundModel.OgCallModels;
using OmniApp.Domain.OutboundModels.TtsModels;
using OmniApp.Services.FactoryServices.Outbound;
using OmniApp.UI.Controllers;
using System.Data;
using System.Numerics;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class OriginateTtsCallController : BaseController
    {
        private readonly ISaveTtsCallFactory _saveTtsCallFactory;
        private readonly IWorkContext _workContext;
        private readonly IWebHostEnvironment _webHostEnvironment;
        /// <summary>
        /// Author: Roshni  
        /// Initializes a new instance of the <see cref="OriginateTtsCallController"/> class.
        /// </summary>
        /// <param name="saveTtsCallFactory">The service responsible for saving TTS calls.</param>
        /// <param name="workContext">The work context, providing user-related information.</param>
        /// <param name="webHostEnvironment">The environment information for the web hosting.</param>
        public OriginateTtsCallController(ISaveTtsCallFactory saveTtsCallFactory, IWorkContext workContext, IWebHostEnvironment webHostEnvironment)
        {
            _saveTtsCallFactory = saveTtsCallFactory;
            _workContext = workContext;
            _webHostEnvironment = webHostEnvironment;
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
        /// Retrieves and prepares data for the TTS campaign index view, including user settings, voice plans, PRI numbers, and TTS templates.
        /// </summary>
        /// <returns>An <see cref="IActionResult"/> representing the result of the action, which is the TTS campaign view model.</returns>
        public IActionResult Index()
        {
            int userId = _workContext.CurrentUser.UserId;
            var userSetting = _saveTtsCallFactory.GetUserSettingByIdAsync(userId).Result;
            if (userSetting != null)
            {
                ViewBag.IsCLIMode = userSetting.IsCLIMode;

                var voicePlan = _saveTtsCallFactory.GetVoicePlansByUserPlanIdAsync(userSetting.AssignedVoicePlan).Result;
                ViewBag.PlanId = new SelectList(voicePlan, "PlanId", "PlanName");

                var priNumbers = _saveTtsCallFactory.GetPriNumbersByUserId(userId).Result;
                ViewBag.PriNumberId = new SelectList(priNumbers, "PriNumberId", "Number");

                var ttsTemplate = _saveTtsCallFactory.GetTtsTemplatesByUserId(userId).Result;
                ViewBag.TtsTemplateId = new SelectList(ttsTemplate, "TtsTemplateId", "TemplateName");

                ViewBag.IsRetryModeEnabled = userSetting.IsRetryModeEnabled;
            }
            var model = new TtsCampaignModel
            {
                CampaignName = DateTime.Now.ToString("dd-MMM-yyyy hh:mm:ss")
            };
            return View(model);
        }
        /// <summary>
        /// Author : Roshni  
        /// Retrieves the template component details by template ID, including the blocks and template text.
        /// </summary>
        /// <param name="templateId">The ID of the template to retrieve the component for.</param>
        /// <returns>A <see cref="JsonResult"/> containing the list of blocks and template text.</returns>
        [HttpGet]
        public async Task<JsonResult> GetTemplateComponentById(int templateId)
        {
            var template = await _saveTtsCallFactory.GetTemplateByIdAsync(templateId);
            List<Block> blocks = new List<Block>();
            string templateText = string.Empty;
            if (template != null)
            {
                var component = JsonConvert.DeserializeObject<TtsTemplateModel>(template.Component);
                if (component != null)
                {
                    blocks = component.Blocks;
                    templateText = component.TemplateText;
                }
                blocks = component?.Blocks;
            }
            return Json(new
            {
                blocks = blocks,
                templateText = templateText
            });
        }
        /// <summary>
        /// Author : Roshni  
        /// Handles the submission of a TTS campaign. It attempts to save the voice call and redirects based on the success or failure of the operation.
        /// </summary>
        /// <param name="model">The <see cref="TtsCampaignModel"/> containing the campaign details to be submitted.</param>
        /// <returns>An <see cref="IActionResult"/> that indicates the outcome of the submission. It could be a JSON response with success/failure or a redirect to the index page.</returns>
        [HttpPost]
        public async Task<IActionResult> SubmitCampaign(TtsCampaignModel model)
        {
            try
            {
                var saveResult = await SaveTtsCallAsync(model);
                if (saveResult.IsSuccess)
                {
                    return Json(new { success = true, redirectUrl = Url.Action("Index", "TTSCampaignReport", new { Areas = "Voice" }) });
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
        public async Task<IActionResult> ScheduleTtsCampaign(TtsCampaignModel model)
        {
            //if (ModelState.IsValid)
            //{
            try
            {
                var saveResult = await SaveTtsCallAsync(model);
                if (saveResult.IsSuccess)
                {
                    return Json(new { success = true, redirectUrl = Url.Action("Index", "TTSSchedule", new { Areas = "Voice" }) });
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
            //}
            //else
            //{
            //    var errors = ModelState.Values.SelectMany(x => x.Errors).ToArray();
            //    if (errors.Any())
            //    {
            //        return Json(new { success = false, message = "Error " + errors[0].ErrorMessage });
            //    }
            //}
            //return Json(new { success = false, message = "Invalid data" });
        }

        #region Private Method
        /// <summary>
        /// Author : Roshni  
        /// Saves the voice call campaign asynchronously. Validates campaign data, checks available credits, and initiates the save operation.
        /// </summary>
        /// <param name="model">The <see cref="TtsCampaignModel"/> containing the campaign details to be saved.</param>
        /// <returns>A tuple containing:
        ///     - A boolean indicating whether the campaign was successfully saved.
        ///     - A string message with details of the success or failure of the operation.</returns>
        private async Task<(bool IsSuccess, string Message)> SaveTtsCallAsync(TtsCampaignModel model)
        {
            bool isOriginate = false;
            List<NumberWithBlock> numberBlocksList = new List<NumberWithBlock>();
            List<TtsNumberData> numberDataList = new List<TtsNumberData>();
            decimal availableCredit = 0;
            bool IsValidCampaign = false;
            string message = "";
            int currentUserId = _workContext.CurrentUser.UserId;

            if (!await _saveTtsCallFactory.IsCampaignNameExistsAsync(model.CampaignName))
            {
                var user = await _saveTtsCallFactory.GetUserByIdAsync(currentUserId);
                var userSetting = await _saveTtsCallFactory.GetUserSettingByIdAsync(currentUserId);
                var planDetail = await _saveTtsCallFactory.GetVoicePlansByIdAsync(model.PlanId);
                var template = await _saveTtsCallFactory.GetTemplateByIdAsync(model.TtsTemplateId);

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
                IsValidCampaign = true;
                if (IsValidCampaign)
                {
                    if (model.TtsTemplateId > 0)
                    {
                        numberBlocksList = await GetNumbersWithBlocksAsync(model.MobileNumbers, model.File, model.CallMode, model.TtsVariables, model.RemoveBlacklist, model.RemoveDuplicate);
                        if (numberBlocksList.Count > 0)
                        {
                            TtsCallData ttsCallData = new TtsCallData
                            {
                                TemplateId = template.TtsTemplateId,
                                TtsVariables = model.TtsVariables,
                                PlanPulse = planDetail.Pulse,
                                PlanPulseCredit = planDetail.PulseCredit,
                                EnumPlanType = (EnumPlanType)planDetail.PlanType,
                                UserName = _workContext.CurrentUser.UserName,
                                TimeInterval = model.TimeInterval,
                                RetryOnCallStatus = model.RetryOnCallStatus,
                                RetryCount = model.RetryAttempts,
                                IsDTMFFile = template.IsDTMF,
                                DtmfRetryCount = template.DtmfRetryCount,
                                Language = template.Language,
                                ThankYouFile = template.ThankYouFile,
                                UserMobileNumber = _workContext.CurrentUser.MobileNumber,
                                StartTime = startTime,
                                EndTime = endTime,
                            };
                            string objData = ConversionHelper.ObjectToJson(ttsCallData);

                            numberDataList = numberBlocksList.Select(c => new TtsNumberData
                            {
                                Number = c.MobileNumber,
                                TtsTemplateId = model.TtsTemplateId,
                                TtsVariables = c.BlockJson,
                                TtsData = objData,
                                Status = (int)EnumDialStatus.Pending,
                                PlanId = model.PlanId
                            }).ToList();

                            decimal costPerCall = Utility.GetTotalCreditsRequired(30, planDetail.Pulse, planDetail.PulseCredit);
                            decimal creditsNeeded = costPerCall * numberDataList.Count();
                            //availableCredit = await serviceManager.UserWalletBalanceService.GetAvailableCredits(serviceManager.WorkContext.CurrentUser.UserId, (int)EnumCreditType.Outbound);

                            availableCredit = 10000;
                            if (availableCredit >= creditsNeeded)
                            {
                                TtsData ttsData = new TtsData
                                {
                                    TtsTemplateId = template.TtsTemplateId,
                                    TtsDatas = objData,
                                    CampaignName = model.CampaignName,
                                    NumberDatas = numberDataList,
                                    VoicePlanId = model.PlanId,
                                    RemoveBlacklist = model.RemoveBlacklist,
                                    CallerId = model.PriNumbers,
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

                                var saveTtsCall = _saveTtsCallFactory.Create(ttsData);
                                var (campaignId, msg) = await saveTtsCall.SaveAsync();
                                isOriginate = campaignId > 0 ? true : false;
                                message = msg;
                            }
                            else
                            {
                                return (false, "Error : Failed InSufficient Credit please contact to your Administrator.");
                            }
                        }
                        else
                        {
                            return (false, "Error : Failed to upload numbers.");
                        }
                    }
                    else
                    {
                        return (false, "Please select template.");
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
        /// Retrieves a list of mobile numbers with their corresponding TTS blocks. This method supports both single and bulk modes for processing numbers.
        /// </summary>
        /// <param name="numbers">A string of comma-separated mobile numbers in single mode.</param>
        /// <param name="file">The file containing a list of mobile numbers in bulk mode.</param>
        /// <param name="callMode">The mode of the call, can be either "single" or "bulk".</param>
        /// <param name="ttsVariablesJson">The JSON string representing TTS variables to be applied on the numbers.</param>
        /// <param name="removeBlacklist">Flag indicating whether to remove numbers that are blacklisted.</param>
        /// <param name="removeDuplicate">Flag indicating whether to remove duplicate numbers.</param>
        /// <param name="cancellationToken">The token used to cancel the operation (optional).</param>
        /// <returns>A list of <see cref="NumberWithBlock"/> containing mobile numbers and their corresponding TTS block data.</returns>
        private async Task<List<NumberWithBlock>> GetNumbersWithBlocksAsync(
     string numbers,
     IFormFile file,
     string callMode,
     string ttsVariablesJson,
     bool removeBlacklist,
     bool removeDuplicate,
     CancellationToken cancellationToken = default)
        {
            List<NumberWithBlock> result = new();
            var variables = JsonConvert.DeserializeObject<List<Block>>(ttsVariablesJson)
                            ?? new List<Block>();

            if (callMode == "single")
            {
                var numberList = Utility.GetListFromString(numbers)
                                        .Where(n => !string.IsNullOrWhiteSpace(n) && n.All(char.IsDigit))
                                        .ToList();

                if (removeDuplicate)
                    numberList = numberList.Distinct().ToList();

                if (removeBlacklist)
                {
                    var userId = _workContext.CurrentUser.UserId;
                    var blacklist = await _saveTtsCallFactory.GetBlackListNumbers(userId);
                    var globalBlacklist = await _saveTtsCallFactory.GetBlackListGlobalNumbers(userId);
                    numberList = numberList.Except(blacklist).Except(globalBlacklist).ToList();
                }

                foreach (var mobile in numberList)
                {
                    string formatted = Utility.GetValidIndianFormatIntegratedNumbers(mobile);
                    var blocks = variables.OrderBy(v => v.LabelIndex).Select(v => new TtsBlock
                    {
                        Type = v.IsDynamic ? v.AsteriskVariable : "SoundFile",
                        Value = v.IsDynamic ? v.StaticTextContent : v.ParameterData
                    }).ToList();

                    result.Add(new NumberWithBlock
                    {
                        MobileNumber = formatted,
                        BlockJson = JsonConvert.SerializeObject(blocks)
                    });
                }
            }
            else if (callMode == "bulk" && file != null && file.Length > 0)
            {
                Utility.SaveUploadedFile(file, _workContext.CurrentUser.UserName, StorageRoot);
                DataTable table = Utility.GetFileContacts(file.FileName, _workContext.CurrentUser.UserName, StorageRoot);

                foreach (DataRow row in table.Rows)
                {
                    string mobile = row[0]?.ToString()?.Trim();
                    if (string.IsNullOrWhiteSpace(mobile) || !mobile.All(char.IsDigit))
                        continue;

                    string formatted = Utility.GetValidIndianFormatNumbers(mobile);
                    var blocks = new List<TtsBlock>();

                    foreach (var variable in variables.OrderBy(v => v.LabelIndex))
                    {
                        string value = "";

                        if (variable.IsDynamic)
                        {
                            if (!string.IsNullOrEmpty(variable.ParameterData) && table.Columns.Contains(variable.ParameterData))
                            {
                                value = row[variable.ParameterData]?.ToString()?.Trim() ?? "";
                            }
                        }
                        else
                        {
                            value = variable.ParameterData;
                        }

                        blocks.Add(new TtsBlock
                        {
                            Type = variable.IsDynamic ? variable.AsteriskVariable : "SoundFile",
                            Value = value
                        });
                    }

                    result.Add(new NumberWithBlock
                    {
                        MobileNumber = formatted,
                        BlockJson = JsonConvert.SerializeObject(blocks)
                    });
                }

                if (removeDuplicate)
                    result = result.GroupBy(x => x.MobileNumber).Select(g => g.First()).ToList();

                if (removeBlacklist)
                {
                    var userId = _workContext.CurrentUser.UserId;
                    var blacklist = await _saveTtsCallFactory.GetBlackListNumbers(userId);
                    var globalBlacklist = await _saveTtsCallFactory.GetBlackListGlobalNumbers(userId);

                    result = result
                             .Where(x => !blacklist.Contains(x.MobileNumber) && !globalBlacklist.Contains(x.MobileNumber))
                             .ToList();
                }
            }

            return result;
        }
        #endregion
    }
}
