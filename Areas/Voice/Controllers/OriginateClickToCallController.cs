using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.OutboundModel.CtcModel;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.FactoryServices.Outbound;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Areas.Client.Models;
using OmniApp.UI.Controllers;
using Wangkanai.Extensions;
using OmniApp.Core.Utilities;
using OmniApp.Domain.OutboundModels.CtcModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.OutboundModel.OgCallModels;
using OmniApp.Services.CoreServices.OutBound;
using System.Data;
using Microsoft.AspNetCore.Hosting;
using OmniApp.Data.DBModels;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class OriginateClickToCallController(ISaveClickToCallFactory saveCtcCallFactory, IWorkContext workContext, IWebHostEnvironment webHostEnvironment) : BaseController
    {
        /// <summary>
        /// Author : Roshni
        /// Store User Uploaded File in JobUpload Directory
        /// </summary>
        private string StorageRoot
        {
            get { return Path.Combine(webHostEnvironment.WebRootPath, "JobUpload"); }
        }
        public async Task<IActionResult> Index()
        {
            return View();
        }
        /// <summary>
        /// Author: Roshni  
        /// Handles all types of click-to-call campaigns: single, bulk, and scheduled.  
        /// Determines campaign type from the model and calls a shared handler accordingly.  
        /// </summary>
        /// <param name="model">The ClickToCallModel containing campaign details including campaign type.</param>
        /// <returns>A JSON result indicating success or failure of the campaign submission.</returns>
        [HttpPost]
        public async Task<IActionResult> HandleCampaignUnified(ClickToCallModel model)
        {
            try
            {
                bool isBulk = (model.CampaignType == "bulk" || model.CampaignType == "scheduled") ? true : false;
                var (isSuccess, message) = await HandleCampaign(model, isBulk);
                if (isSuccess)
                {
                    string scheduleRedirectUrl = Url.Action("Index", "CtcSchedule", new { Areas = "Voice" });
                    string redirectUrl = Url.Action("Index", "ClickToCallCampaign", new { Areas = "Voice" });
                    return Json(new { success = true, redirectUrl = model.IsScheduleCall ? scheduleRedirectUrl : redirectUrl });
                }
                else
                {
                    return Json(new { success = false, message = message });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Exception " + ex.ToString() });
            }
        }
        /// <summary>
        /// Author : Roshni
        /// Retrieves a list of agents for the current user and formats each with their name and mobile number.
        /// </summary>
        /// <returns>A JSON result containing the formatted list of agents.</returns>

        [HttpGet]
        public async Task<JsonResult> GetAgentsList()
        {
            int userId = workContext.CurrentUser.UserId;
            var agents = await saveCtcCallFactory.GetAgentNumbersListByUserId(userId);
            var list = (from c in agents
                        select new
                        {
                            c.AgentId,
                            AgentName = c.AgentName + " --> [Number : " + c.MobileNumber + "]",
                            AgentNumber = c.MobileNumber
                        }).ToList();
            return Json(list);
        }

        #region Private Method(s)
        /// <summary>
        /// Author : Roshni
        /// Handles both single and bulk ClickToCall campaign submissions.
        /// </summary>
        /// <param name="model">Campaign details from the request.</param>
        /// <param name="isBulk">Indicates whether this is a bulk campaign.</param>
        /// <returns>Success status and message.</returns>
        private async Task<(bool IsSuccess, string Message)> HandleCampaign(ClickToCallModel model, bool isBulk)
        {
            int userId = workContext.CurrentUser.UserId;

            var userCampaign = await saveCtcCallFactory.GetCtcUserCampaignByUserId(userId);
            if (userCampaign == null)
                return (false, "Error: ClickToCallUserCampaign not found.");

            var prinumber = await saveCtcCallFactory.GetPRINumbersByIdAsync(userCampaign.PriNumberId);
            if (prinumber == null)
                return (false, "Error: ClickToCall Number not found.");

            if (prinumber.EndDate < DateTime.Now)
                return (false, "Error: ClickToCall is expired. Please contact admin.");

            string agentNumber = Utility.GetValidClickToCallChannelNumbers(model.AgentNumber);
            //var userAgentNumbers = await saveCtcCallFactory.GetAgentNumbersByUserId(userId);

            //if (!userAgentNumbers.Contains(agentNumber))
            //    return (false, "Error: Invalid AgentNumber.");

            List<string> callerNumbers = isBulk
                ? await GetNumberListAsync(model.File, model.RemoveBlacklist, model.RemoveDuplicate)
                : new List<string> { model.CallerNumber };

            var clickToCallData = new ClickToCallData
            {
                AgentNumber = agentNumber,
                CallerNumber = callerNumbers,
                CallDateTime = DateTime.Now,
                ChannelNumber = prinumber.Number,
                CreditBeforeCall = 0,
                IsBillGenerated = false,
                RequestId = isBulk ? 0 : (long)UniqueIntGuid.UniqueGuid,
                Status = EnumDialStatus.Pending,
                UserId = userId,
                CampaignId = 0,
                CampaignName = isBulk ? model.CampaignName : DateTime.Now.ToShortDateString(),
                NextCallDelay = isBulk ? model.CallDelay : 0,
                CampaignRecordCount = callerNumbers.Count,
                IsAgentCallFirst = true,
                IsCallRecording = isBulk ? model.IsCallRecording : true,
                RemoveBlacklist = isBulk ? model.RemoveBlacklist : true,
                RemoveDuplicate = isBulk ? model.RemoveDuplicate : true,
                IsScheduleCall = isBulk ? model.IsScheduleCall : false,
                ScheduleDateTime = isBulk ? model.ScheduleDateTime : DateTime.Now
            };

            var saveClickToCall = saveCtcCallFactory.Create(clickToCallData);
            var (campaignId, msg) = await saveClickToCall.SaveAsync();

            return (campaignId > 0 ? true : false, msg);
        }
        /// <summary>
        /// Author : Roshni
        /// Processes the uploaded file to extract phone numbers,
        /// optionally removes duplicates and blacklisted numbers,
        /// and normalizes the numbers into a valid format.
        /// </summary>
        /// <param name="file">The uploaded file containing phone numbers (expected in the first column).</param>
        /// <param name="removeBlacklist">Indicates whether to exclude numbers found in the user and global blacklist.</param>
        /// <param name="removeDuplicate">Indicates whether to remove duplicate numbers from the list.</param>
        /// <param name="cancellationToken">Token to cancel the asynchronous operation if needed.</param>
        /// <returns>A cleaned and validated list of phone numbers ready for campaign processing.</returns>
        private async Task<List<string>> GetNumberListAsync(IFormFile file, bool removeBlacklist, bool removeDuplicate, CancellationToken cancellationToken = default)
        {
            List<string> numberList = new List<string>();

            // Process uploaded file
            if (file != null && file.Length > 0)
            {
                Utility.SaveUploadedFile(file, workContext.CurrentUser.UserName, StorageRoot);
                DataTable fileContacts = Utility.GetFileContacts(file.FileName, workContext.CurrentUser.UserName, StorageRoot);
                foreach (DataRow row in fileContacts.Rows)
                {
                    string contactNumber = row[0]?.ToString();
                    if (!string.IsNullOrWhiteSpace(contactNumber) && contactNumber.All(char.IsDigit))
                    {
                        numberList.Add(contactNumber);
                    }
                }
            }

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
                var blacklistedNumbers = await saveCtcCallFactory.GetBlackListNumbers(workContext.CurrentUser.UserId);
                numberList = numberList.Except(blacklistedNumbers).ToList();

                var globalBlackListNumbers = await saveCtcCallFactory.GetBlackListGlobalNumbers(workContext.CurrentUser.UserId);
                numberList = numberList.Except(globalBlackListNumbers).ToList();
            }

            // Normalize numbers to valid Indian format
            numberList = numberList.Select(Utility.GetValidClickToCallChannelNumbers).ToList();

            return numberList;
        }
        /// <summary>
        /// Author : Roshni
        /// Extracts and filters model validation errors, skipping specific fields like 'File', 'AgentId', and 'CampaignName'
        /// if the campaign type is 'single'.
        /// </summary>
        /// <returns>
        /// An object with a `success` flag set to false and a list of relevant error messages.
        /// </returns>
        private object GetModelError()
        {
            var campaignType = Request.Form["CampaignType"].ToString().ToLowerInvariant();

            var errors = ModelState
                .Where(x => !(campaignType == "single" && (x.Key == "File" || x.Key == "AgentId" || x.Key == "CampaignName")))
                .SelectMany(x => x.Value.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return new { success = false, message = errors };
        }
        #endregion
    }
}
