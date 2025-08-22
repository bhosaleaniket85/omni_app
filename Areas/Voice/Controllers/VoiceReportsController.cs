using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.Commons;
using OmniApp.Domain.UserModels;
using OmniApp.Domain.VoiceModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using System.Threading.Tasks;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]

    public class VoiceReportsController(IVoiceCampaignService voiceCampaignService, IWorkContext workContext,IVoiceScheduleService voiceScheduleService) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var currentUser = workContext.CurrentUser;
            ViewBag.EnumMonths = Enum.GetValues(typeof(EnumMonths)).Cast<EnumMonths>().ToDictionary(m => (int)m, m => m.ToString());
            return View();
        }


        /// <summary>
        /// Author : Aamin
        /// This Method get Voice Campaign names and id from Schedule, API and Voice Campaign based on paramters.
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="isApi"></param>
        /// <param name="isSchedule"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> GetUserCampaigns(string userName, string fromDate, string toDate, bool isApi = false, bool isSchedule = false)
        {
            if (isSchedule)
            {
                var data = await voiceScheduleService.GetScheduleCampaignNamesByUserIdAndPeriod(workContext.CurrentUser.UserId, fromDate, toDate);

                return Json(data.Select(x => new { id = x.VoiceCampaignId, name = x.CampaignName }));
            }
            else
            {
                var data = await voiceCampaignService.GetCampaignNamesByUserIdAndPeriod(workContext.CurrentUser.UserId, fromDate, toDate, isApi);

                return Json(data.Select(x => new { id = x.VoiceCampaignId, name = x.CampaignName }));
            }
        }

        /// <summary>
        /// Author : Aamin
        /// This Method Load partial view according to tab name.
        /// </summary>
        /// <param name="model">common searching model data</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> LoadVoiceReport(VoiceReportSearchViewModel model)
        {
            try
            {
                switch (model.TabId)
                {
                    case "GUI":
                    case "Search":
                    case "API":
                        return PartialView("_ViewCommonGSAReportPartial", model);
                    case "Summary":
                        return PartialView("_VoiceReportSummaryResultPartial", model);
                    case "Schedule":
                        ViewBag.CommonVoiceCampaignId = model.CommonVoiceCampaignId;
                        return PartialView("_ViewScheduleReportPartial");
                    default:
                        return BadRequest("Invalid TabId");
                }
            }
            catch (Exception ex)
            {
                // Log error (use logger or console for now)
                Console.WriteLine($"[LoadVoiceReport Error] {ex.Message} \n {ex.StackTrace}");
                return StatusCode(500, "An error occurred.");
            }
        }


    }
}
