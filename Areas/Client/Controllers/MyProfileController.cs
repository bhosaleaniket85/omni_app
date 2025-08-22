using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Areas.Client.Models;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Client.Controllers
{
    [Authorize]
    [Area("Client")]
    [Route("[area]/[controller]/[action]")]
    public class MyProfileController(IWorkContext workContext, IUserProfileService userProfileService, IUserSettingService userSettingService, IUsersService usersService, IWebHostEnvironment webHostEnvironment, IHttpContextAccessor httpContextAccessor) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            var user = workContext.CurrentUser;
            var getUser = await usersService.GetByIdAsync(user.UserId);
            var getUserProfile = await userProfileService.GetAllWithRef(user.UserId);
            var getUserSetting = await userSettingService.GetAllByUserId(user.UserId);
            var getSmsUserSetting = await userSettingService.GetAllWithRef(user.UserId);

            UserProfileViewModel userProfileViewModel = new UserProfileViewModel
            {
                Users = getUser,
                UserProfiles = getUserProfile,
                Usersettings = getUserSetting,
                SmsUsersettings = getSmsUserSetting,
            };
            return View(userProfileViewModel);
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method Add UserProfile Detail in UserProfileViewModel
        /// </summary>
        /// <param name="userProfileViewModel"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult> CreateUserProfile(UserProfileViewModel userProfileViewModel)
        {
            try
            {
                var user = workContext.CurrentUser;
                if (user.UserId != 0)
                {
                    var existingUser = await usersService.GetByIdAsync(user.UserId);
                    var existingUserProfile = await userProfileService.GetAllWithRef(user.UserId);

                    existingUser.MobileNumber = userProfileViewModel.Users.MobileNumber;
                    existingUser.EmailId = userProfileViewModel.Users.EmailId;
                    existingUserProfile.LoginOn = DateTime.Now;

                    var context = httpContextAccessor.HttpContext.Request;
                    if (context == null)
                    {
                        return Json(new { returnUrl = "", message = "No context available" });
                    }
                    var getIPAddress = $"{context.HttpContext.Connection.RemoteIpAddress}";
                    if (userProfileViewModel.UserProfiles != null)
                    {
                        existingUserProfile.Address = userProfileViewModel.UserProfiles.Address;
                        existingUserProfile.City = userProfileViewModel.UserProfiles.City;
                        existingUserProfile.State = userProfileViewModel.UserProfiles.State;
                        existingUserProfile.PinCode = userProfileViewModel.UserProfiles.PinCode;
                        existingUserProfile.LoginFromIP = getIPAddress;
                        existingUserProfile.IsLoginNotificationSent = userProfileViewModel.UserProfiles.IsLoginNotificationSent;
                        //existingUserProfile.IsLoginNotificationSent = false;
                    }

                    await usersService.UpdateAsync(existingUser);
                    await userProfileService.UpdateAsync(existingUserProfile);

                    SuccessNotification("User Profile Saved Successfully.", true);
                    return RedirectToAction("Index");
                }
                else
                {
                    ErrorNotification("User not found.", true);
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("Error found" + ex);
                return RedirectToAction("Index");
            }
            return View();
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method Add UserSettings Detail in UserProfileViewModel
        /// </summary>
        /// <param name="userProfileViewModel"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult> CreateUserSetting(UserProfileViewModel userProfileViewModel)
        {
            try
            {
                var user = workContext.CurrentUser;
                if (user.UserId > 0)
                {
                    var existingUser = await usersService.GetByIdAsync(userProfileViewModel.Users.UserId);
                    var existingUserSettings = await userSettingService.GetAllByUserId(existingUser.UserId);
                    var existingSmsUserSettings = await userSettingService.GetAllWithRef(existingUser.UserId);

                    if (userProfileViewModel.Usersettings != null)
                    {
                        existingUserSettings.IpValidateForLogin = userProfileViewModel.Usersettings.IpValidateForLogin;
                        existingUserSettings.IPAddress = userProfileViewModel.Usersettings.IPAddress;
                    }
                    if (userProfileViewModel.SmsUsersettings != null)
                    {
                        if (userProfileViewModel.SmsUsersettings.WebPushDeliveryEnabled != true)
                        {
                            existingSmsUserSettings.WebPushUrl = null;
                            existingSmsUserSettings.WebPushDeliveryEnabled = userProfileViewModel.SmsUsersettings.WebPushDeliveryEnabled;
                        }
                        else
                        {
                            existingSmsUserSettings.WebPushDeliveryEnabled = userProfileViewModel.SmsUsersettings.WebPushDeliveryEnabled;
                            existingSmsUserSettings.WebPushUrl = userProfileViewModel.SmsUsersettings.WebPushUrl;
                        }
                    }
                    await userSettingService.UpdateAsync(existingUserSettings);
                    await userSettingService.UpdateSMSUserSetting(existingSmsUserSettings);
                    SuccessNotification("Settings Saved Successfully.", true);
                    return RedirectToAction("Index");
                }
                else
                {
                    ErrorNotification("User not found.", true);
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("Error found." + ex, true);
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method Save ProfilePic in UserProfile Table
        /// </summary>
        /// <param name="file"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> SaveProfilePic(IFormFile file)
        {
            try
            {
                var user = workContext.CurrentUser;
                if (file != null && file.Length > 0)
                {
                    string imageFileName = Path.GetFileName(file.FileName);
                    int pos = imageFileName.LastIndexOf(".", StringComparison.Ordinal);

                    if (pos < 0 || !new[] { "jpg", "gif", "png" }.Contains(imageFileName.Substring(pos + 1), StringComparer.OrdinalIgnoreCase))
                    {
                        TempData["ErrorMsg"] = "Not a valid image file.";
                        return Json(new { error = true });
                    }
                    //change image name
                    string uploadFileName = $"{file.FileName}";
                    // Constructing the new file name
                    // string username = user.UserName;
                    // string extension = Path.GetExtension(file.FileName);
                    // string uploadFileName = $"{username}{extension}";

                    string imagePath = Path.Combine(webHostEnvironment.ContentRootPath, "wwwroot", "Image", "ProfilePic", uploadFileName);

                    using (var stream = new FileStream(imagePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }
                    var userProfiles = await userProfileService.GetAllWithRef(user.UserId);
                    if (userProfiles != null)
                    {
                        userProfiles.ProfilePic = uploadFileName;
                        await userProfileService.UpdateUserProfile(userProfiles);
                        TempData["SuccessMsg"] = "Your profile picture has been uploaded successfully.";
                        return Json(new { success = true });
                    }
                    else
                    {
                        TempData["ErrorMsg"] = "User Profile not found.";
                        return Json(new { error = true });
                    }
                }
                else
                {
                    TempData["ErrorMsg"] = "There was a problem uploading your profile picture.";
                    return Json(new { error = true });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "Error found." + ex;
                return Json(new { error = true });
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method Remove ProfilePic from UserProfile Table
        /// </summary>
        /// <param name="profilePic"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> RemoveProfilePic(string profilePic)
        {
            try
            {
                if (string.IsNullOrEmpty(profilePic))
                {
                    TempData["ErrorMsg"] = "Profile picture was not found.";
                    return Json(new { error = true });
                }

                var user = workContext.CurrentUser;
                var userProfile = await userProfileService.GetAllWithRef(user.UserId);
                if (profilePic != null)
                {
                    userProfile.ProfilePic = string.Empty;
                    await userProfileService.UpdateUserProfile(userProfile);
                    TempData["SuccessMsg"] = "Your profile picture has been deleted successfully.";
                    return Json(new { success = true });
                }
                else
                {
                    TempData["ErrorMsg"] = "There was a problem deleting your profile picture.";
                    return Json(new { error = true });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "Error found." + ex;
                return Json(new { error = true });
            }
        }
    }
}