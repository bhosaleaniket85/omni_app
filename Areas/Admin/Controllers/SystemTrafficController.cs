using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.Commons;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class SystemTrafficController(IUsersService usersService,IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Author: Aamin
        ///  It will load partial view based on tab id 
        /// </summary>
        /// <param name="tabName">refering tabid</param>
        /// <returns></returns> 
        public async Task<IActionResult> ChangeTabPannel(string tabName)
        {
            switch (tabName?.ToLower())
            {
                case "sms":
                    return PartialView("~/Areas/SMS/Views/SmsSystemTraffic/_SMSSystemTrafficPartial.cshtml");

                case "rcs":
                    return PartialView("~/Areas/RCSMessage/Views/RcsSystemTraffic/_RCSSystemTrafficPartial.cshtml");

                case "voice":
                    var users = await usersService.GetUsersUserNamesByProductAsync(workContext.CurrentUser.UserId, workContext.CurrentUser.RoleId, (int)EnumProducts.Voice);
                    var parentUserNames = await usersService.GetVoiceParentUsersUserNamesAsync(workContext.CurrentUser.UserId, workContext.CurrentUser.RoleId);
                    ViewBag.UserNames = users.Select(u => new SelectListItem { Value = u.UserName, Text = u.UserName }).ToList();
                    ViewBag.ParentUserNames = parentUserNames;
                    return PartialView("~/Areas/Voice/Views/VoiceSystemTraffic/_VoiceSystemTrafficPartial.cshtml");

                default:
                    return BadRequest("Invalid tab");
            }
        }

    }
}