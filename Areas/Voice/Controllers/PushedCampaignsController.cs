using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.OutboundModel.OgCallModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    public class PushedCampaignsController(IWorkContext workContext, IVoiceUserSettingService voiceUserSetting, IUsersService usersService, IPlanDetailService planDetailService, IPRINumbersService pRINumbersService, ICampaignFlowService voiceCampaignFlowService, IVoiceCampaignService voiceCampaignService, IDbService dbService) : BaseController
    {
        public IActionResult Index()
        {
            int userId = workContext.CurrentUser.UserId;
            var userSetting = voiceUserSetting.GetByUserIdAsync(userId).Result;
            if (userSetting != null)
            {
                ViewBag.IsCLIMode = userSetting.IsCLIMode;

                var voicePlan = planDetailService.GetVoicePlansByUserPlanIdAsync(userSetting.AssignedVoicePlan).Result;
                ViewBag.PlanId = new SelectList(voicePlan, "PlanId", "PlanName");

                var priNumbers = pRINumbersService.GetPriNumbersByUserId(userId).Result;
                ViewBag.PriNumberId = new SelectList(priNumbers, "PriNumberId", "Number");

                var campaignFlows = voiceCampaignFlowService.GetCampaignFlowsUserIdAsync(userId).Result;
                ViewBag.VoiceCampaignFlowId = new SelectList(campaignFlows, "VoiceCampaignFlowId", "VoiceCampaignName");

            }
            var model = new OutCampaignModel
            {
                CampaignName = DateTime.Now.ToString("dd-MMM-yyyy hh:mm:ss") // Set the current date and time
            };
            return View(model);
        }   
    }
}
