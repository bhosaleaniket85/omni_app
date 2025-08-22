using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.Commons;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Models;

namespace OmniApp.UI.Controllers
{
    [Authorize(Roles =RoleNames.AdminAndReseller)]
    public class ApprovalController(IUsersService usersService, ISenderIdService senderIdService, IWorkContext workContext) : BaseController
    {
        public async Task<IActionResult> Index()
        {
            return View();
        }


        /// <summary>
        /// Author: Aamin
        ///  It will load partial view based on tab id 
        /// </summary>
        /// <param name="tab">refering tabid</param>
        /// <returns></returns> 
        public async Task<IActionResult> LoadTabPartial(string tab)
        {
            switch (tab?.ToLower())
            {
                case "senderid":
                    return PartialView("~/Areas/Admin/Views/UserSenderIdRequest/_SenderIdRequest.cshtml");

                case "sms":

                    var senderIdList = await senderIdService.GetByUserIdIdAsync(workContext.CurrentUser.UserId);
                    if (senderIdList != null)
                    {
                        var List = senderIdList.Select(c => new
                        {
                            SenderUserId = c.SenderUserId,
                            SenderId = c.SenderId,
                        }).ToList();
                        ViewBag.SenderIdList = new SelectList(List, "SenderUserId", "SenderId");
                    }
                    return PartialView("~/Areas/Admin/Views/UserTemplateRequest/_SMSTemplateApproval.cshtml");

                case "rcs-agents":
                    return PartialView("~/Areas/RCSMessage/Views/RCSAgents/_RCSAgentRequest.cshtml");

                case "rcs-template":
                    return PartialView("~/Areas/RCSMessage/Views/RCSTemplate/_RCSTemplateRequest.cshtml");

                case "file-approval":
                    var userNames = await usersService.GetUserNamesAsync();
                    ViewBag.UserNames = userNames;
                    return PartialView("~/Areas/Voice/Views/ManageSoundResources/_FileApprovalRequest.cshtml");

                case "tts-template":
                    return PartialView("~/Areas/Voice/Views/CreateTTSTemplate/_TTSTemplateRequest.cshtml");

                default:
                    return BadRequest("Invalid tab");
            }
        }

    }
}
