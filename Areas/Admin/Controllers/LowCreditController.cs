using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Areas.Client.Models;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class LowCreditController(IUsersService usersService, IUserSettingService userSettingService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            var user = await usersService.GetUserByUserNameAsync(userFromSession.UserName);
            var getSmsUserSetting = await userSettingService.GetAllWithRef(user.UserId);
            if (getSmsUserSetting == null)
            {
                ErrorNotification("There are no data for user " + userFromSession.UserName + " yet.", true);
            }
            else
            {
                UserProfileViewModel userProfileViewModel = new UserProfileViewModel
                {
                    Users = user,
                    SmsUsersettings = getSmsUserSetting
                };
                return View(userProfileViewModel);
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
            var getUser = await usersService.GetByIdAsync(userProfileViewModel.Users.UserId);
            var getSmsUserSetting = await userSettingService.GetAllWithRef(userProfileViewModel.Users.UserId);

            userProfileViewModel.Users = getUser;
            userProfileViewModel.SmsUsersettings.SmsUserSettingId = getSmsUserSetting.SmsUserSettingId;
            userProfileViewModel.SmsUsersettings.NextCreditNotificationDate = DateTime.Today.Date;

            if (getUser != null)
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
                    SuccessNotification("Low credit unit Changed Successfully.", true);
                }

                if (userProfileViewModel.SmsUsersettings.EmailLowCreditNotification == true)
                {
                    if (userProfileViewModel.SmsUsersettings.LowCreditEmailIds == null)
                    {
                        ErrorNotification("Please Enter Email Id.", true);
                    }
                    List<string> emailList = Utility.GetListFromString(userProfileViewModel.SmsUsersettings.LowCreditEmailIds);
                    if (!(emailList.Count > 3))
                    {
                        getSmsUserSetting.EmailLowCreditNotification = userProfileViewModel.SmsUsersettings.EmailLowCreditNotification;
                        getSmsUserSetting.LowCreditEmailIds = userProfileViewModel.SmsUsersettings.LowCreditEmailIds;

                        await userSettingService.UpdateSMSUserSetting(getSmsUserSetting);
                        await usersService.UpdateAsync(userProfileViewModel.Users);
                        SuccessNotification("Email Changed Successfully.", true);
                    }
                    else
                    {
                        ErrorNotification("Email Address not allow more then 3", true);
                    }
                }

                if (userProfileViewModel.SmsUsersettings.SmsLowCreditNotification == true)
                {
                    if (userProfileViewModel.SmsUsersettings.LowCreditSmsNumbers == null)
                    {
                        ErrorNotification("Please Enter Mobile number.", true);
                    }
                    List<string> numberList = Utility.GetListFromString(userProfileViewModel.SmsUsersettings.LowCreditSmsNumbers);
                    if (!(numberList.Count > 3))
                    {
                        getSmsUserSetting.SmsLowCreditNotification = userProfileViewModel.SmsUsersettings.SmsLowCreditNotification;
                        getSmsUserSetting.LowCreditSmsNumbers = userProfileViewModel.SmsUsersettings.LowCreditSmsNumbers;
                        await userSettingService.UpdateSMSUserSetting(getSmsUserSetting);
                        await usersService.UpdateAsync(userProfileViewModel.Users);
                        SuccessNotification("Mobile number Changed Successfully.", true);
                    }
                    else
                    {
                        ErrorNotification("Mobile number not allow more then 3", true);
                    }
                }
                else
                {
                    ErrorNotification("Please give appropriate data.", true);
                }
                return PartialView("Index");
            }
            else
            {
                ErrorNotification("User not found.", true);
                return PartialView("Index");
            }
        }
    }
}
