using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.RcsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.Authentication;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Areas.Admin.Controllers;
using OmniApp.UI.Areas.Client.Models;
using OmniApp.UI.Controllers;
using System.Text;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Authorize]
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    public class RCSUserManagementController(IWorkContext workContext, IDbService dbService, IUsersService usersService, IAuthService authService, IUserProfileService userProfileService, IUserSettingService userSettingService, DataCryptography dataCryptography, INLogService nLogService, ICountryService countryService, IHttpContextAccessor httpContextAccessor) : BaseController
    {
        /// <summary>
        /// Author :  Kinjal
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index(string userName)
        {
            var user = workContext.CurrentUser;
            if (user.RoleId != (int)RCSEnumUserRoles.Admin && user.RoleId != (int)RCSEnumUserRoles.Reseller)
            {
                ErrorNotification("User can not have permission to access this page.", true);
                return View("~/Views/AuthService/AccessDenied.cshtml");
            }
            else if (user.RoleId == (int)RCSEnumUserRoles.Reseller)
            {
                ViewBag.UserName = "";
                ViewBag.UserId = "";
            }
            else
            {
                if (!string.IsNullOrEmpty(userName))
                {
                    var decodedUserName = Encoding.UTF8.GetString(Convert.FromBase64String(userName));
                    ViewBag.UserName = decodedUserName;
                    Users users = await usersService.GetUserByUserNameAsync(decodedUserName);
                    ViewBag.UserId = users.UserId;
                }
                else
                {
                    ViewBag.UserName = user.UserName;
                    ViewBag.UserId = user.UserId;
                }
            }
            return View();
        }
        [HttpPost]
        public async Task<JsonResult> GetSearchedUserName(string userName)
        {
            try
            {
                var getUser = await usersService.GetUserByUserNameAsync(userName);
                if (getUser == null)
                {
                    ErrorNotification("User not found.", true);
                    return Json(new { UserName = "" });
                }
                else
                {
                    if (getUser.RoleId != (int)RCSEnumUserRoles.Admin)
                    {
                        if (userName == workContext.CurrentUser.UserName)
                        {
                            ErrorNotification("User not found.Please check and try again.", true);
                            return Json(new { UserName = "" });
                        }
                    }
                    //User Store in Session
                    HttpContext.Session.SetString("SetUser", JsonConvert.SerializeObject(getUser));
                    return Json(new { UserName = userName });
                }
            }
            catch (Exception ex)
            {
                return Json(new { Error = ex.Message });
            }
        }
        public IActionResult ChangePanel(string tabName)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            switch (tabName)
            {
                case "Profile":
                    return PartialView("~/Areas/RCSMessage/Views/RCSUserManagement/_Profile.cshtml");
                case "Template":
                    // Redirecting to Index action with userId as a parameter
                    return RedirectToAction("Index", "RCSTemplate", new { userId = userFromSession.UserId });
                case "MO":
                    return RedirectToAction("Index", "MoConfiguration", new { userId = userFromSession.UserId });
                case "Credits":
                    return RedirectToAction("Index", "CreditConfiguration", new { userId = userFromSession.UserId });
                case "MissCall":
                    return RedirectToAction("Index", "MissCallConfiguration", new { userId = userFromSession.UserId });
                case "Voice":
                    return RedirectToAction("Index", "VoiceConfiguration", new { userId = userFromSession.UserId });
                case "Other":
                    return RedirectToAction("Index", "WhiteListNumber", new { userId = userFromSession.UserId });
                default:
                    break;
            }
            return RedirectToAction("Index");
        }
        [HttpGet]
        public PartialViewResult _AddUser(RCSUserModel model)
        {
            Users user = new Users();

            var currentUser = workContext.CurrentUser;

            RCSEnumUserRoles accountBy = RCSEnumUserRoles.Reseller;
            if (user.RoleId != (int)RCSEnumUserRoles.Admin)
            {
                accountBy = RCSEnumUserRoles.Admin;
            }
            else if (user.RoleId != (int)RCSEnumUserRoles.Reseller)
            {
                accountBy = RCSEnumUserRoles.Reseller;
            }

            return PartialView(model);
        }
        [HttpPost]
        public async Task<IActionResult> SaveUser(Users model)
        {
            var currentUser = workContext.CurrentUser;

            if (model.UserId == 0) // New user creation
            {
                string encryptedPassword = dataCryptography.Encrypt(model.Password);
                string accessToken = DateTime.Now.Ticks.ToString().Substring(0, 10); // First 10 characters of Ticks


                Users user = new Users
                {
                    UserName = model.UserName.Trim(),
                    Password = encryptedPassword,  // Assigning the encrypted password
                    MobileNumber = Utility.GetValidIndianFormatNumbers(model.MobileNumber.Trim()),
                    EmailId = model.EmailId.Trim(),
                    RegistrationDate = DateTime.Now,
                    AccountExpiryDate = DateTime.Now.AddYears(5),
                    BillingType = (int)EnumBillingType.Prepaid,
                    RoleId = model.RoleId,
                    AccountStatus = model.AccountStatus,
                    AccessToken = accessToken,
                    IsOnline = true
                };

                // Set Country, Currency, and TimeZone based on Mobile Number
                if (user.MobileNumber.StartsWith("91"))
                {
                    var countries = await countryService.GetCountryByCode("91");
                    if (countries != null)
                    {
                        user.Country = countries.CountryName;
                        user.CurrencySymbol = countries.Currency;
                        user.UserTimeZone = "IN";
                    }
                }
                else
                {
                    user.Country = "";
                    user.CurrencySymbol = "";
                    user.UserTimeZone = "";
                }

                // Determine AccountBy Role
                RCSEnumUserRoles accountBy = (user.RoleId == (int)RCSEnumUserRoles.Admin) ? RCSEnumUserRoles.Admin : RCSEnumUserRoles.Reseller;

                string reason = string.Empty;

                // Add user
                bool userAdded = await usersService.AddNewUser(user, model.RoleId, accountBy, reason, currentUser.UserId);
                if (userAdded)
                {
                    nLogService.Info($"User {user.UserName} (Role: {user.RoleId}) added by {currentUser.UserName}", typeof(UserManagementController));

                    SuccessNotification("User added successfully.", true);
                    return RedirectToAction("Index");
                }
                else
                {
                    ErrorNotification($"Error adding user: {reason}. Please try again.", true);
                }
            }
            else
            {
                ErrorNotification("User not found.", true);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> GetUserData(string userName)
        {
            Users users = await usersService.GetUserByUserNameAsync(userName);
            UserProfile userProfile = await userProfileService.GetAllWithRef(users.UserId);
            UserSettings userSettings = await userSettingService.GetAllByUserId(users.UserId);
            UserProfileViewModel userProfileViewModel = new UserProfileViewModel()
            {
                Users = users,
                UserProfiles = userProfile,
                Usersettings = userSettings
            };

            return Json(userProfileViewModel);
        }




    }
}
