using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using NonFactors.Mvc.Lookup;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Authentication;
using OmniApp.Domain.Commons;
using OmniApp.Domain.Mapper;
using OmniApp.Domain.UserModels;
using OmniApp.Services.Authentication;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Areas.Client.Models;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Data;
using System.Text;
using System.Text.RegularExpressions;
//using static Pipelines.Sockets.Unofficial.SocketConnection;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class UserManagementController(IWorkContext workContext, IDbService dbService, IUsersService usersService, IAuthService authService, IUserProfileService userProfileService, IUserSettingService userSettingService, DataCryptography dataCryptography, INLogService nLogService, ICountryService countryService, IHttpContextAccessor httpContextAccessor, IUserInProductsService userInProductsService, IResellerService resellerService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index(string userName)
        {
            nLogService.Info("UserManagement page user logged in...", typeof(UserManagementController));
            try
            {
                var user = workContext.CurrentUser;
                if (user.RoleId != (int)EnumUserRoles.Admin && user.RoleId != (int)EnumUserRoles.Reseller)
                {
                    ErrorNotification("User can not have permission to access this page.", true);
                    return View("~/Views/AuthService/AccessDenied.cshtml");
                }
                else if (user.RoleId == (int)EnumUserRoles.Reseller)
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
                await BindProducts();
            }
            catch (Exception ex)
            {
                nLogService.Info("UserManagement Index...Exception : " + ex.ToString(), typeof(UserManagementController));
            }
            return View();
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Get User Detail By userName 
        /// </summary>
        /// <param name="userName"></param>
        /// <returns>Return UserName</returns>`
        [HttpPost]
        public async Task<JsonResult> GetSearchedUserName(string userName)
        {
            try
            {
                var getUser = await usersService.GetUserByUserNameAsync(userName);
                if (getUser == null)
                {
                    ErrorNotification("User not found.", true);
                    return Json(new { SignOut = true, Message = "User not found." });
                }
                else
                {
                    if (getUser.RoleId != (int)EnumUserRoles.Admin)
                    {
                        if (userName == workContext.CurrentUser.UserName)
                        {
                            ErrorNotification("User not found.Please check and try again.", true);
                            await authService.SignOutAsync();
                            return Json(new { UserName = "" });
                        }
                    }

                    //User Store in Session
                    HttpContext.Session.SetString("SetUser", JsonConvert.SerializeObject(getUser));

                    List<string> allowedTabs = new List<string>();
                    // add tabs that are not in Enumproducts 
                    var nonProductTabs = new[] { "Profile", "Funds", "Other", "Products", "Emails" };

                    if (getUser.RoleId == (int)EnumUserRoles.Admin)
                    {
                        allowedTabs = Enum.GetNames(typeof(EnumProducts)).ToList();
                    }
                    else
                    {
                        var productIds = await userInProductsService.GetAccessProductIdsByUserId(getUser.UserId);
                        allowedTabs = productIds
                            .Where(id => Enum.IsDefined(typeof(EnumProducts), id))
                            .Select(id => ((EnumProducts)id).ToString())
                            .ToList();
                    }

                    // Adding non-product tabs that aren't already in the list
                    allowedTabs.AddRange(nonProductTabs.Where(tab => !allowedTabs.Contains(tab)));
                    allowedTabs = allowedTabs.Distinct().ToList();

                    var result = new
                    {
                        UserName = userName,
                        AllowedTabs = allowedTabs,
                        Success = true,
                        TabCount = allowedTabs.Count
                    };

                    return Json(result);
                }
            }
            catch (Exception ex)
            {
                return Json(new { Error = ex.Message, Success = false });
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Redirect according to tabName
        /// </summary>
        /// <param name="tabName"></param>
        /// <returns>Return Redirect to Action</returns>
        public async Task<IActionResult> ChangePanel(string tabName)
        {

            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            switch (tabName)
            {
                case "Profile":
                    return PartialView("~/Areas/Admin/Views/UserManagement/_Profile.cshtml");
                case "SMS":
                    // Redirecting to Index action with userId as a parameter
                    return RedirectToAction("Index", "SmsConfiguration", new { userId = userFromSession.UserId });
                case "MO":
                    return RedirectToAction("Index", "MoConfiguration", new { userId = userFromSession.UserId });
                case "Credits":
                    return RedirectToAction("Index", "CreditConfiguration", new { userId = userFromSession.UserId });
                case "MissCall":
                    return RedirectToAction("Index", "MissCallConfiguration", new { userId = userFromSession.UserId });
                case "Voice":
                    return RedirectToAction("Index", "VoiceConfiguration", new { userId = userFromSession.UserId });
                case "RCS":
                    return RedirectToAction("Index", "RCSConfiguration", new { userId = userFromSession.UserId });
                case "Products":
                    return RedirectToAction("Index", "UserProductsConfiguration", new { userId = userFromSession.UserId });
                case "Emails":
                    return RedirectToAction("Index", "EmailSendingConfiguration", new { userId = userFromSession.UserId });
                case "Other":
                    return RedirectToAction("Index", "WhiteListNumber", new { userId = userFromSession.UserId });
                default:
                    break;
            }
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Author :  Nisha 
        /// This LookupFilter Method Gives User's Name suggestions List From one or two words typed for AutoComplete feature
        /// <param name="filter">filter</param>
        /// <returns>Return User Names list</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(dbService, workContext);
            lookup.Filter = filter;
            return Json(lookup.GetData());
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Add user Detail in Users Table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        //[HttpPost]
        //public async Task<IActionResult> AddUser(Users model) //Work in progress
        //{
        //    var currentUser = workContext.CurrentUser;
        //    if (model.UserId == 0)
        //    {
        //        Users user = new Users();
        //        //user.ParentId = currentUser.UserId;
        //        user.UserName = model.UserName.Trim();
        //        string encryptedPassword = dataCryptography.Encrypt(model.Password);
        //        user.Password = encryptedPassword;
        //        user.MobileNumber = Utility.GetValidIndianFormatNumbers(model.MobileNumber.Trim());
        //        if (user.MobileNumber.StartsWith("91"))
        //        {
        //            Countries countries = await countryService.GetCountryByCode("91");
        //            user.Country = countries.CountryName;
        //            user.CurrencySymbol = countries.Currency;
        //            user.UserTimeZone = "IN";
        //        }
        //        else
        //        {
        //            user.Country = "";
        //            user.CurrencySymbol = "";
        //            user.UserTimeZone = "";
        //        }
        //        user.EmailId = model.EmailId.Trim();
        //        user.RegistrationDate = DateTime.Now;
        //        DateTime expiredDate = DateTime.Now.AddYears(5);
        //        user.AccountExpiryDate = expiredDate;
        //        user.BillingType = (int)EnumBillingType.Prepaid;
        //        //user.AccountStatus = model.AccountStatus;
        //        user.RoleId = model.RoleId;
        //        user.IsOnline = true;

        //        EnumUserRoles accountBy = EnumUserRoles.Reseller;
        //        if (user.RoleId != (int)EnumUserRoles.Admin)
        //        {
        //            accountBy = EnumUserRoles.Admin;
        //        }
        //        else if (user.RoleId != (int)EnumUserRoles.Reseller)
        //        {
        //            accountBy = EnumUserRoles.Reseller;
        //        }
        //        string reason = string.Empty;
        //        if (await usersService.AddNewUser(user, model.RoleId, accountBy, reason, currentUser.UserId))
        //        {
        //            Response.Redirect("~/Areas/Admin/Controllers/UserManagement/Index?userName=" + model.UserName);
        //        }
        //        else
        //        {
        //            ErrorNotification("Some error occur : " + reason + ". Please try again.");
        //        }
        //        await usersService.AddAsync(user);
        //        await nLogService.Info("Add user " + user.UserName + " and Role " + user.RoleId + " by User " + workContext.CurrentUser.UserName, typeof(UserManagementController));
        //        SuccessNotification("User Added Successfully.", true);
        //    }
        //    else
        //    {
        //        ErrorNotification("User not found.", true);
        //    }
        //    return RedirectToAction("Index");
        //}


        /// <summary>
        /// Author :  Nisha
        /// This method Add user Detail in Users Table
        /// </summary>
        /// <param name="viewModel"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddUser(UserViewModels viewModel)
        {
            try
            {
                await ValidateNewUserInputAsync(viewModel);

                if (!ModelState.IsValid)
                {
                    await BindProducts();
                    return PartialView("_AddUser", viewModel);
                }

                //if (await workContext.IsValidParentUser(viewModel.UserName.Trim()))//Valid parent user do the needfull
                //{
                if (viewModel.UserId == 0)
                {
                    string encryptedPassword = dataCryptography.Encrypt(viewModel.Password);
                    Users user = new Users
                    {
                        UserName = viewModel.UserName.Trim(),
                        Password = encryptedPassword,
                        MobileNumber = Utility.GetValidIndianFormatNumbers(viewModel.MobileNumber.Trim()),
                        EmailId = viewModel.EmailId.Trim(),
                        RegistrationDate = DateTime.Now,
                        AccountExpiryDate = viewModel.AccountExpiryDate,
                        BillingType = (int)EnumBillingType.Prepaid,
                        RoleId = viewModel.RoleId,
                        AccountStatus = 1,
                        IsOnline = true,
                        AccessToken = Guid.NewGuid().ToString("N").Substring(0, 8)
                    };

                    if (user.MobileNumber.StartsWith("91"))
                    {
                        Countries countries = await countryService.GetCountryByCode("91");
                        user.Country = countries.CountryName;
                        user.CurrencySymbol = countries.Currency;
                        user.UserTimeZone = "IN";
                    }
                    else
                    {
                        user.Country = "";
                        user.CurrencySymbol = "";
                        user.UserTimeZone = "";
                    }

                    EnumUserRoles accountBy = EnumUserRoles.Reseller;
                    if (user.RoleId != (int)EnumUserRoles.Admin)
                    {
                        accountBy = EnumUserRoles.Admin;
                    }
                    else if (user.RoleId != (int)EnumUserRoles.Reseller)
                    {
                        accountBy = EnumUserRoles.Reseller;
                    }

                    string reason = string.Empty;
                    var request = HttpContext.Request;
                    string baseUrl = $"{request.Scheme}://{request.Host}";

                    if (await usersService.AddNewUser(user, viewModel.RoleId, accountBy, reason, workContext.CurrentUser.UserId, viewModel.SelectedProductIds, baseUrl))
                    {
                        nLogService.Info("Add user " + user.UserName + " and Role " + user.RoleId + " by User " + workContext.CurrentUser.UserName, typeof(UserManagementController));
                        SuccessNotification("User Added Successfully.", true);
                        return Json(new { success = true, message = "User Added Successfully." });
                    }
                    else
                    {
                        return Json(new { success = false, message = "Some error occurred: " + reason });
                    }


                }
                else
                {
                    ErrorNotification("User not found.", true);
                }
                //}
                //else
                //{
                //    ErrorNotification("InValid User.", true);
                //    return Json(new { success = false, message = "Invalid user." });
                //}

                var currentUser = workContext.CurrentUser;
            }
            catch (Exception ex)
            {
                nLogService.Info("UserManagement AddUser...Exception : " + ex.ToString(), typeof(UserManagementController));
            }

            return RedirectToAction("Index");
        }

        #region Add New User Validation Method
        /// <summary>
        /// Author :  Aamin
        /// This method Check validation for New User add input
        /// </summary>
        /// <param name="viewModel"></param>
        /// <returns></returns>
        private async Task ValidateNewUserInputAsync(UserViewModels viewModel)
        {
            string inputUserName = viewModel.UserName?.Trim();
            string inputEmail = viewModel.EmailId?.Trim();
            string inputMobile = viewModel.MobileNumber?.Trim();


            if (string.IsNullOrWhiteSpace(inputUserName) || inputUserName.Length < 6)
            {
                ModelState.AddModelError(nameof(viewModel.UserName), "Username must be at least 6 characters long.");
            }
            else
            {
                var isValid = Regex.IsMatch(inputUserName, @"^[a-zA-Z0-9_-]+$");
                if (!isValid)
                    ModelState.AddModelError(nameof(viewModel.UserName), "Username can only contain letters, digits, underscores (_) and hyphens (-).");

                var existingUserName = await usersService.GetUserNameOnlyByUserNameAsync(inputUserName);
                if (existingUserName != null)
                {
                    ModelState.AddModelError(nameof(viewModel.UserName), "This username is already taken.");
                }
            }

            string validMobile = Utility.GetValidIndianFormatNumbers(inputMobile);
            if (string.IsNullOrWhiteSpace(validMobile))
            {
                ModelState.AddModelError(nameof(viewModel.MobileNumber), "Invalid Mobile Number. Number must be 10 digits, or 12 digits starting with '91'.");
            }
            else
            {
                var existingMobileUser = await usersService.GetUserMobileNumberByMobileAsync(validMobile);
                if (existingMobileUser?.MobileNumber != null)
                {
                    ModelState.AddModelError(nameof(viewModel.MobileNumber), "This mobile number is already registered.");
                }
            }

            if (string.IsNullOrWhiteSpace(inputEmail) || !Regex.IsMatch(inputEmail, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ModelState.AddModelError(nameof(viewModel.EmailId), "Email address is not valid.");
            }
            else
            {
                var existingEmailUser = await usersService.GetUserEmailByEmailAsync(inputEmail);
                if (existingEmailUser != null)
                {
                    ModelState.AddModelError(nameof(viewModel.EmailId), "This email is already in use.");
                }
            }

            if (workContext.CurrentUser.RoleId == (int)EnumUserRoles.Reseller && viewModel.RoleId == (int)EnumUserRoles.Reseller)
            {
                var allChildUsers = await usersService.GetParentAndAllChildUserDataAsync(workContext.CurrentUser.UserId);
                if (allChildUsers != null)
                {
                    bool hasReseller = allChildUsers.Any(u => u.RoleId == (int)EnumUserRoles.Reseller);
                    if (hasReseller)
                    {
                        ModelState.AddModelError(nameof(viewModel.RoleId), "A parent user cannot have more than one Reseller.");
                    }
                }
            }

            if (!PasswordPolicy.ValidatePassword(viewModel.Password, out string passwordError))
            {
                ModelState.AddModelError(nameof(viewModel.Password), passwordError);
            }
        }

        /// <summary>
        /// Author :  Aamin
        /// This method Check username already exist in user table. if yes then throw error
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> CheckUsernameExists([FromBody] UserViewModels model)
        {
            if (string.IsNullOrWhiteSpace(model?.UserName))
                return Json(new { exists = false });

            var userName = model.UserName.Trim();

            // Length validation
            if (userName.Length < 6)
                return Json(new { exists = false, error = "Username must be at least 6 characters." });

            // username special character check
            var isValid = Regex.IsMatch(userName, @"^[a-zA-Z0-9_-]+$");
            if (!isValid)
                return Json(new { exists = false, error = "Username can only contain letters, digits, underscores (_) and hyphens (-)." });

            try
            {
                var existingUser = await usersService.GetUserNameOnlyByUserNameAsync(userName);
                return Json(new { exists = existingUser != null });
            }
            catch (Exception)
            {
                return StatusCode(500, "Error checking username availability.");
            }
        }

        /// <summary>
        /// Author :  Aamin
        /// This method Check mobile number already exist in user table. if yes then throw error
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> CheckMobileExists([FromBody] UserViewModels model)
        {
            if (string.IsNullOrWhiteSpace(model?.MobileNumber))
                return Json(new { exists = false });

            var mobileNumber = Utility.GetValidIndianFormatNumbers(model.MobileNumber.Trim());
            // Length validation
            if (string.IsNullOrEmpty(mobileNumber))
                return Json(new { exists = false, error = "Invalid Mobile Number. Number must be either 10 or 12. If 12 it must be start with 91." });

            try
            {
                var existingUser = await usersService.GetUserMobileNumberByMobileAsync(mobileNumber);
                return Json(new { exists = existingUser?.MobileNumber != null });
            }
            catch (Exception)
            {
                return StatusCode(500, "Error checking mobile number availability.");
            }
        }

        /// <summary>
        /// Author :  Aamin
        /// This method Check email already exist in user table. if yes then throw error
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> CheckEmailExists([FromBody] UserViewModels model)
        {
            if (string.IsNullOrWhiteSpace(model?.EmailId))
                return Json(new { exists = false });

            var emailId = model.EmailId.Trim();

            try
            {
                var existingUser = await usersService.GetUserEmailByEmailAsync(emailId);
                return Json(new { exists = existingUser != null });
            }
            catch (Exception)
            {
                return StatusCode(500, "Error checking email availability.");
            }
        }


        /// <summary>
        /// Author :  Aamin
        /// This method Check reseller or admin registered in Site Branding information 
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> CheckIsSiteBrandingInfoExist()
        {
            var currentUserId = workContext.CurrentUser.UserId;

            bool isExist = await resellerService.IsSiteBrandingInfoExist(currentUserId);

            if (isExist)
                return Json(new { success = true, message = "" });
            else
                return Json(new { success = false, message = "Please Fill Site Branding Information." });
        }

        #endregion

        //public async Task<IActionResult> AddUser(UserViewModels viewModel) // Work in progress
        //{
        //    try
        //    {
        //        var currentUser = workContext.CurrentUser;
        //        if (ModelState.IsValid)
        //        {
        //            if (viewModel.UserId == 0)
        //            {
        //                // 🔍 Check for duplicate UserName (case-insensitive)
        //                var existingUser = await usersService.GetUserByUserNameAsync(viewModel.UserName.Trim());
        //                if (existingUser != null)
        //                {
        //                    ErrorNotification("A user with the same username already exists. Please choose a different username.", true);
        //                }

        //                string encryptedPassword = dataCryptography.Encrypt(viewModel.Password);
        //                Users user = new Users
        //                {
        //                    UserName = viewModel.UserName.Trim(),
        //                    Password = encryptedPassword,
        //                    MobileNumber = Utility.GetValidIndianFormatNumbers(viewModel.MobileNumber.Trim()),
        //                    EmailId = viewModel.EmailId.Trim(),
        //                    RegistrationDate = DateTime.Now,
        //                    AccountExpiryDate = viewModel.AccountExpiryDate,
        //                    BillingType = (int)EnumBillingType.Prepaid,
        //                    RoleId = viewModel.RoleId,
        //                    AccountStatus = 1,
        //                    IsOnline = true,
        //                    AccessToken = Guid.NewGuid().ToString("N").Substring(0, 8)
        //                };

        //                if (user.MobileNumber.StartsWith("91"))
        //                {
        //                    Countries countries = await countryService.GetCountryByCode("91");
        //                    user.Country = countries.CountryName;
        //                    user.CurrencySymbol = countries.Currency;
        //                    user.UserTimeZone = "IN";
        //                }
        //                else
        //                {
        //                    user.Country = "";
        //                    user.CurrencySymbol = "";
        //                    user.UserTimeZone = "";
        //                }

        //                EnumUserRoles accountBy = EnumUserRoles.Reseller;
        //                if (user.RoleId != (int)EnumUserRoles.Admin)
        //                {
        //                    accountBy = EnumUserRoles.Admin;
        //                }
        //                else if (user.RoleId != (int)EnumUserRoles.Reseller)
        //                {
        //                    accountBy = EnumUserRoles.Reseller;
        //                }

        //                string reason = string.Empty;
        //                if (await usersService.AddNewUser(user, viewModel.RoleId, accountBy, reason, currentUser.UserId, viewModel.SelectedProductIds))
        //                {
        //                    Response.Redirect("~/Areas/Admin/Controllers/UserManagement/Index?userName=" + viewModel.UserName);
        //                }
        //                else
        //                {
        //                    ErrorNotification("Some error occurred: " + reason + ". Please try again.");
        //                }

        //                await nLogService.Info("Add user " + user.UserName + " and Role " + user.RoleId + " by User " + workContext.CurrentUser.UserName, typeof(UserManagementController));
        //                SuccessNotification("User Added Successfully.", true);
        //            }
        //            else
        //            {
        //                ErrorNotification("User not found.", true);
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        await nLogService.Info("UserManagement AddUser...Exception : " + ex.ToString(), typeof(UserManagementController));
        //    }
        //    return RedirectToAction("Index");
        //}



        /// <summary>
        /// Author :  Nisha
        /// This method Login with searched user
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="model"></param>
        /// <param name="returnUrl"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> LoginAsUser(string userName, SignInModel model, string? returnUrl)
        {
            string msg = "";
            if (userName == null)
            {
                msg = "User not found.";
                return Json(new { returnUrl = "", message = msg });
            }
            else
            {
                bool isvalid = await workContext.IsValidParentUser(userName);
                if (isvalid)
                {
                    returnUrl = string.IsNullOrEmpty(returnUrl) ? "" : returnUrl;
                    Users users = await usersService.GetUserByUserNameAsync(userName);
                    string encryptedPassword = dataCryptography.Decrypt(users.Password);
                    users.Password = encryptedPassword;
                    var (loginResult, message, user) = await usersService.ValidateUser(users.UserName, users.Password,workContext.CurrentUser.RoleId);
                    if (loginResult != UserLoginResults.Successful)
                    {
                        return Json(new { returnUrl = "", message = message });
                    }
                    //sign out existing user
                    await authService.SignOutAsync();

                    User logingUser = MappingExtensions.MapTo<Users, User>(users);
                    //sign in new user (searched user)
                    await authService.SignInAsync(logingUser, model.RememberMe);
                    //if (string.IsNullOrEmpty(returnUrl) || !Url.IsLocalUrl(returnUrl))
                    //    returnUrl = Url.Action("Index", "Dashboard");
                    returnUrl = Url.Action("Index", "ProductsHome");
                    msg = "User login successfully.";

                    var context = httpContextAccessor.HttpContext.Request;
                    if (context == null)
                    {
                        msg = "No context available";
                        return Json(new { returnUrl = "", message = msg });
                    }
                    var getIPAddress = $"{context.HttpContext.Connection.RemoteIpAddress}";
                    var browserInfo = $"User-Agent={context.Headers["User-Agent"].FirstOrDefault()};\n" +
                                      //$"Host={context.HttpContext.Connection.RemoteHost};\n" +
                                      $"Scheme={context.Scheme};\n" +
                                      $"Path={context.Path};\n" +
                                      $"Method={context.Method};\n";

                    nLogService.Info("Login As User From " + User.Identity.Name + " UserAccess : " + userName + " IP Address: " + getIPAddress + " Browser Data : " + browserInfo, typeof(UserManagementController));

                    return Json(new { returnUrl = returnUrl, message = msg });
                }
                else
                {
                    return RedirectToAction("AccessDenied", "AuthService");
                }

            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Deleted searched user Detail in Users Table
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteSearchedUser()
        {
            string msg = "";
            var currentUser = workContext.CurrentUser;//3
            //Find searched username using session
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            if (userFromSessionJson != null)
            {
                Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
                if (currentUser.RoleId == (int)EnumUserRoles.Admin)
                {
                    //var userList = await usersService.GetParentByUserIdAsync(currentUser.UserId);
                    //if (userList != null)
                    //{
                    //    foreach (var user in userList)
                    //    {
                    //        if (userFromSession.ParentId == user.UserId)
                    //        {
                    //await usersService.DeleteAsync(userFromSession.UserId);

                    userFromSession.AccountStatus = (int)EnumAccountStatus.Deleted;
                    await usersService.UpdateAsync(userFromSession);
                    nLogService.Info("Delete user " + userFromSession.UserName + " and roleId " + userFromSession.RoleId + " by User " + workContext.CurrentUser.UserName, typeof(UserManagementController));
                    msg = "User Deleted Successfully.";
                    return Json(new { success = true, message = msg });
                    //        }
                    //        else
                    //        {
                    //            msg = "You don't have an rights to delete other user.";
                    //            return Json(new { error = true, message = msg });
                    //        }
                    //    }
                    //}
                    //if (userFromSession.UserId > 0)
                    //{
                    //    await usersService.DeleteUser(userFromSession.UserId);
                    //    await nLogService.Info("Delete user " + userFromSession.UserName + " and roleId " + userFromSession.RoleId + " by User " + workContext.CurrentUser.UserName, typeof(UserManagementController));
                    //    msg = "User Deleted Successfully.";
                    //    return Json(new { success = true, message = msg });
                    //}
                }
                else
                {
                    msg = "You don't have an rights to delete user.";
                    return Json(new { error = true, message = msg });
                }
            }
            else
            {
                msg = "User not found.";
                return Json(new { error = true, message = msg });
            }
            //return Json(new { message = msg });
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Fetch all the record by username form Users Table
        /// </summary>
        /// <param name="userName"></param>
        /// <returns>Return model</returns>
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
            userProfileViewModel.Users.ForceFullyPasswordChange = false;
            //string decriptedPassword = dataCryptography.Decrypt(userProfileViewModel.Users.Password);
            //userProfileViewModel.Users.Password = decriptedPassword;
            return Json(userProfileViewModel);
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Saved searched user Detail in Users Table
        /// </summary>
        /// <param name="viewModel"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> SaveProfileData(UserProfileViewModel viewModel)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            Users users = await usersService.GetByIdAsync(userFromSession.UserId);

            if (string.IsNullOrEmpty(viewModel.Users.MobileNumber))
            {
                ErrorNotification("Mobile number can not be blank", true);
                return RedirectToAction("Index");
            }
            if (string.IsNullOrEmpty(viewModel.Users.EmailId))
            {
                ErrorNotification("Email can not be blank", true);
                return RedirectToAction("Index");
            }
            users.ForceFullyPasswordChange = viewModel.Users.ForceFullyPasswordChange;
            if (viewModel.Users.ForceFullyPasswordChange == true)
            {
                if (dataCryptography.Encrypt(users.Password) != viewModel.Users.Password)
                {
                    string error = "";
              
                    if (!PasswordPolicy.ValidatePassword(viewModel.Users.Password, out error))
                    {
                        // ErrorNotification(error,true);
                        //WarningNotification("Password must contain: Minimum 8 characters atleast 1 Uppercase Alphabet, 1 Lowercase Alphabet, 1 Number and 1 Special Character.", true);
                        return Json(new { warning = true, message = "Password must be between 8 and 15 characters long and include at least one uppercase letter, one lowercase letter, one number, and one special character." });

                    }
                    string encryptedPassword = dataCryptography.Encrypt(viewModel.Users.Password);
                    viewModel.Users.Password = encryptedPassword;
                }
                users.Password = viewModel.Users.Password;
            }

            var mobileNumber = Utility.GetValidIndianFormatNumbers(viewModel.Users.MobileNumber.Trim());
            if (string.IsNullOrEmpty(mobileNumber))
            {
                return Json(new { warning = true, message = "Invalid Mobile Number. Number must be either 10 or 12. If 12 it must be start with 91." });
            }
            var existingUserNumber = await usersService.GetUserByMobileAsync(mobileNumber);
            if (existingUserNumber != null && existingUserNumber.UserId != userFromSession.UserId)
            {
                return Json(new { warning = true, message = "This mobile number is already registered." });
            }

            users.MobileNumber = mobileNumber;


            var existingUserEmail = await usersService.GetUserByEmailAsync(viewModel.Users.EmailId);
            if (existingUserEmail != null && existingUserEmail.UserId != userFromSession.UserId)
            {
                return Json(new { warning = true, message = "This email is already registered." });
            }
            users.EmailId = viewModel.Users.EmailId;


            users.AccountStatus = viewModel.Users.AccountStatus;

            if (workContext.CurrentUser.RoleId == (int)EnumUserRoles.Reseller && viewModel.Users.RoleId != userFromSession.RoleId && viewModel.Users.RoleId == (int)EnumUserRoles.Reseller)
            {
                var allChildUsers = await usersService.GetParentAndAllChildUserDataAsync(workContext.CurrentUser.UserId);
                if (allChildUsers != null)
                {
                    bool hasReseller = allChildUsers.Any(u => u.RoleId == (int)EnumUserRoles.Reseller);
                    if (hasReseller)
                    {
                        return Json(new { warning = true, message = "A parent user cannot have more than one Reseller." });
                    }
                }
            }

            users.RoleId = viewModel.Users.RoleId;
            if (viewModel.Users.AccountExpiryDate.HasValue)
            {
                users.AccountExpiryDate = viewModel.Users.AccountExpiryDate.Value.Date;
            }
            await usersService.UpdateAsync(users);
            if (users != null)
            {
                //Set user in workcontext after update by admin
                // await workContext.SetImpersonatedUser(users);
            }
            //SuccessNotification("Users account Setting Updated Successfully.", true);
            return Json(new { success = true, message = "Users account Setting Updated Successfully." });
        }

        /// <summary>
        /// Author :  Aamin
        /// Set products according to reseller purchased product for add new user product selection dropdown
        /// </summary>
        /// <returns></returns>
        private async Task BindProducts()
        {
            var currentUser = workContext.CurrentUser;

            List<int> availableProductIds;
            if ((int)EnumUserRoles.Reseller == currentUser.RoleId)
            {
                availableProductIds = await workContext.GetAllowedProductIdsAsync();
            }
            else
            {
                availableProductIds = Enum.GetValues(typeof(EnumProducts)).Cast<EnumProducts>().Select(p => (int)p).ToList();
            }

            ViewBag.allProducts = availableProductIds.Select(id => new SelectListItem
            {
                Value = id.ToString(),
                Text = ((EnumProducts)id).ToString()
            }).ToList();
        }

    }
}