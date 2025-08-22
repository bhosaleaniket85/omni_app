using Akka.Configuration.Hocon;
using DNTCaptcha.Core;
using MailChimp.Net.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Authentication;
using OmniApp.Domain.Commons;
using OmniApp.Domain.EmailTemplateModels;
using OmniApp.Domain.Mapper;
using OmniApp.Domain.UserModels;
using OmniApp.Services.Authentication;
using OmniApp.Services.EmailService;
using OmniApp.Services.LoggerService;
using OmniApp.Services.NotificationService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Areas.Admin.Controllers;
using RazorLight;
using Serilog;
using System.Drawing;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UAParser;

namespace OmniApp.UI.Controllers
{
    public class AuthServiceController(IAuthService authService, IWorkContext workContext, IUsersService usersService, ICountryService countryService, IUserSettingService userSettingService, INLogService nlogServices, IServiceProvider _serviceProvider, IDNTCaptchaValidatorService validatorService, IResellerService resellerService, IEmailNotificationSendingService emailNotificationSendingService, IPasswordResetTokenStoreService passwordResetTokenStoreService, DataCryptography dataCryptography, IUserProfileService userProfileService, IHttpContextAccessor HttpContextAccessor) : Controller
    {
        #region Fields
        //private readonly CaptchaSettings _captchaSettings;
        private bool DisplayCaptcha { get; set; }
        #endregion

        public async Task<IActionResult> IndexAsync()
        {
            return View();
        }

        #region Login / logout
        [HttpGet("signin")]
        public async Task<IActionResult> SignIn()
        {
            var model = new SignInModel
            {
                DisplayCaptcha = false
            };
            return View(model);
        }


        /// <summary>
        /// Mack
        /// Sign in async 
        /// </summary>
        /// <param name="model">refering username and password</param>
        /// <param name="returnUrl">Redirect url</param>
        /// <returns></returns> 
        /// 
        [HttpPost("signin")]
        ///[ValidateDNTCaptcha(ErrorMessage = "Please enter the security code as a number.")]
        public async Task<IActionResult> SignInAsync(SignInModel model, string? returnUrl)
        {
            string line = "";
            try
            {
                line += "1";
                returnUrl = string.IsNullOrEmpty(returnUrl) ? "" : returnUrl;
                if (ModelState.IsValid)
                {
                    line += "-2";
                    var(loginResult, message, user) = await usersService.ValidateUser(model.UserName, model.Password);
                    line += "-3";
                    switch (loginResult)
                    {
                        case UserLoginResults.Successful:
                            line += "-4";
                            // Login info email sending code
                            await HandleLoginNotificationEmailIfEnabledAsync(user.UserId);
                            line += "-15";
                            return await SignInAction(user, model.RememberMe, returnUrl);
                            break;
                        case UserLoginResults.RequiresTwoFactor:
                            line += "-23";
                            string verificationKey = Utility.PrepareRandomCode.ToString();
                            HttpContext.Session.SetString("RequiresTwoFactor", model.UserName);
                            HttpContext.Session.SetString("VerificationKey", verificationKey);
                            return Redirect("TwoFactorAuthorization");
                            break;
                        default:
                            line += "-24";
                            ErrorNotification(message ?? "Login failed due to an unknown error.");
                            break;
                    }
                    //switch (loginResult)
                    //{
                    //    case UserLoginResults.Successful:
                    //        {
                    //            var user1 = MappingExtensions.MapTo<Users, User>(user);
                    //            return await SignInAction(user1, model.RememberMe, returnUrl);
                    //        }
                    //    case UserLoginResults.RequiresTwoFactor:
                    //        {
                    //            string verificationKey = Utility.PrepareRandomCode.ToString();
                    //            HttpContext.Session.SetString("RequiresTwoFactor", model.UserName);
                    //            HttpContext.Session.SetString("VerificationKey", verificationKey);
                    //            return Redirect("TwoFactorAuthorization");
                    //        }
                    //}
                }
                //If we got this far, something failed, redisplay form
                line += "=25";
                model.DisplayCaptcha = DisplayCaptcha;
                return View(model);

            }
            catch (Exception ex)
            {
                line += "-26: Error: " + ex.ToString();
                LogException(ex);
                throw;
            }
            finally
            {
                //Log.Error("Login Line : " + line);
            }
        }

        [HttpGet("twofactorauthorization")]
        public async Task<IActionResult> TwoFactorAuthorization()
        {
            var username = HttpContext.Session.GetString("RequiresTwoFactor");
            username = string.IsNullOrEmpty(username) ? "admin" : username;
            if (string.IsNullOrEmpty(username))
                return RedirectToAction("signin");
            var verificationKey = HttpContext.Session.GetString("VerificationKey");
            var user = await usersService.GetUserByUserNameAsync(username);
            if (user != null)
            {
                var userSetings = await userSettingService.GetByIdAsync(user.UserId);
                if (userSetings != null)
                {
                    string verificationCode = Utility.PrepareRandomCode.ToString();
                    //userSetings.VerificationCode = verificationCode;
                    await userSettingService.UpdateAsync(userSetings);
                    string message = "Your login verification code is " + verificationCode;
                    var smsNotificationService = _serviceProvider.GetRequiredService<ISmsNotificationService>();
                    var emailNotificationService = _serviceProvider.GetRequiredService<IEmailNotificationService>();
                    //To Do Send Email or sms here
                    return View();
                }
                else
                {
                    ModelState.AddModelError("User not found.", "No data found, Please try again!");
                    return RedirectToAction("signin");
                }
            }
            else
            {
                ModelState.AddModelError("User not found.", "No data found, Please try again!");
                return RedirectToAction("signin");
            }
        }


        [HttpPost]
        public async Task<IActionResult> TwoFactorAuthorization(string token, string? returnUrl)
        {

            var username = HttpContext.Session.GetString("RequiresTwoFactor");
            if (string.IsNullOrEmpty(username))
                return RedirectToAction("signin");

            if (string.IsNullOrEmpty(token))
            {
                ErrorNotification("OTP can not be blank");
            }
            var user = await usersService.GetUserByUserNameAsync(username);
            if (user != null)
            {
                var userSetings = await userSettingService.GetByIdAsync(user.UserId);
                //if (userSetings != null && userSetings.VerificationCode == token)
                //{
                //    HttpContext.Session.Remove("RequiresTwoFactor");
                return await SignInAction(user, false, returnUrl);
                //}
                //else
                //{
                //    ModelState.AddModelError("User not found.", "No data found, Please try again!");
                //    return RedirectToAction("signin");
                //}
            }
            else
            {
                ModelState.AddModelError("User not found.", "No data found, Please try again!");
                return RedirectToAction("signin");
            }
        }

        private async Task<IActionResult> SignInAction(Users user, bool createPersistentCookie = false, string returnUrl = null)
        {
            //raise event       
            //await _mediator.Publish(new CustomerLoggedInEvent(user));
            User logingUser = MappingExtensions.MapTo<Users, User>(user);

            //sign in new customer
            await authService.SignInAsync(logingUser, createPersistentCookie);

            if (string.IsNullOrEmpty(returnUrl) || !Url.IsLocalUrl(returnUrl))
                returnUrl = "dashboard";
            SuccessNotification("Welcome to Product Page", true);
            returnUrl = "productshome";
            return Redirect(returnUrl);
        }

        [HttpGet("signup")]
        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost("signup")]
        public async Task<IActionResult> SignUp(SignUpModel model)
        {
            await ValidateNewUserInputAsync(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Default product setting for sign up only 
            model.SelectedProductIds = new List<int> { (int)EnumProducts.DefaultProduct };

            string encryptedPassword = dataCryptography.Encrypt(model.Password);
            Users user = new Users
            {
                UserName = model.UserName.Trim(),
                Password = encryptedPassword,
                MobileNumber = Utility.GetValidIndianFormatNumbers(model.MobileNumber.Trim()),
                EmailId = model.EmailId.Trim(),
                RegistrationDate = DateTime.Now,
                BillingType = (int)EnumBillingType.Prepaid,
                RoleId = (int)EnumUserRoles.User,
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



            var request = HttpContext.Request;
            string currentDomain = $"{request.Host}";

            var resellerUserInfo = await resellerService.GetResellerUserInfoByDomainName(currentDomain);
            if (resellerUserInfo != null)
            {
                EnumUserRoles accountBy = EnumUserRoles.None;

                user.ParentId = resellerUserInfo.UserId;
                user.AccountExpiryDate = DateTime.Now.Date.AddMonths(resellerUserInfo.DefaultValidityInMonth);
                string reason = string.Empty;

                string baseUrl = $"{request.Scheme}://{request.Host}";

                if (await usersService.AddNewUser(user, (int)EnumUserRoles.User, accountBy, reason, resellerUserInfo.UserId, model.SelectedProductIds, baseUrl))
                {
                    nlogServices.Info("Add user " + user.UserName + " and Role " + user.RoleId + " by UserId " + resellerUserInfo.UserId, typeof(UserManagementController));
                    SuccessNotification("Registration Successfully Completed.", true);
                    return RedirectToAction("signin");
                }
                else
                {
                    ErrorNotification($"Some error occurred: {reason}", true);
                    return View(model);
                }
            }
            else
            {
                ErrorNotification($"Some error occurred. Please Try after some times.", true);
                return View(model);
            }

        }


        #endregion


        #region New User sign up Validation Method
        /// <summary>
        /// Author :  Aamin
        /// This method Check validation for New User add input
        /// </summary>
        /// <param name="viewModel"></param>
        /// <returns></returns>
        private async Task ValidateNewUserInputAsync(SignUpModel viewModel)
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

            if (!PasswordPolicy.ValidatePassword(viewModel.Password, out string passwordError))
            {
                ModelState.AddModelError(nameof(viewModel.Password), passwordError);
            }
            if (!PasswordPolicy.ValidatePassword(viewModel.ConfirmPassword, out string cnfpasswordError))
            {
                ModelState.AddModelError(nameof(viewModel.ConfirmPassword), cnfpasswordError);
            }
        }
        #endregion


        #region Forgot-Password and Password-Reset

        /// <summary>
        /// Author :  Aamin
        /// It will return forgot password view
        /// </summary>
        [HttpGet("forgot-password")]
        public async Task<IActionResult> ForgotPassword()
        {
            return View();
        }

        /// <summary>
        /// Author :  Aamin
        /// It will return send email for reset password 
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordModel model)
        {
            if (!ModelState.IsValid)
                return View(model);
            var existingUserEmail = await usersService.GetUserByEmailAsync(model.UserNameOrEmailId) ?? await usersService.GetUserByUserNameAsync(model.UserNameOrEmailId);
            if (existingUserEmail == null)
            {
                ErrorNotification("No user found for the given Email or Username.", true);
                return View(model);
            }
            else
            {
                var token = Guid.NewGuid().ToString();
                var tokenModel = new ResetTokenCacheModel
                {
                    UserId = existingUserEmail.UserId,
                    Token = token,
                    IsUsed = false,
                    ExpiryTime = DateTime.Now.AddMinutes(15)
                };

                passwordResetTokenStoreService.StoreToken(token, tokenModel);

                #region Send Mail Notification
                var request = HttpContext.Request;
                string baseUrl = $"{request.Scheme}://{request.Host}";

                _ = Task.Run(async () =>
                {
                    await emailNotificationSendingService.SendForgotPasswordEmailAsync(existingUserEmail.UserId, tokenModel.Token, baseUrl);
                });

                #endregion
            }
            SuccessNotification("A password reset link has been sent to your email address.", true);
            return View(model);
        }

        /// <summary>
        /// Author :  Aamin
        /// It will return view for reset password  
        /// </summary>
        /// <param name="token"></param>
        /// <returns></returns>
        [HttpGet("reset-password")]
        public async Task<IActionResult> ResetPassword(string token)
        {
            if (string.IsNullOrEmpty(token) || !passwordResetTokenStoreService.TryGetToken(token, out var tokenData))
            {
                ViewBag.TokenInvalid = true;
                return View(new ResetPasswordModel());
            }

            ViewBag.Token = token;
            ViewBag.TokenInvalid = false;
            return View(new ResetPasswordModel());
        }


        /// <summary>
        /// Author :  Aamin
        /// It will reset and update password based on token recieved from link  
        /// </summary>
        /// <param name="model"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordModel model, [FromForm] string token)
        {
            // Token not found or expired or used
            if (!passwordResetTokenStoreService.TryGetToken(token, out var tokenData))
            {
                ErrorNotification("Invalid or expired reset token.");
                ViewBag.Token = token;
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Token = token;
                return View(model);
            }

            var user = await usersService.GetByIdAsync(tokenData.UserId);
            if (user == null)
            {
                ErrorNotification("User not found.");
                ViewBag.Token = token;
                return View(model);
            }

            string encryptedPassword = dataCryptography.Encrypt(model.Password);
            user.Password = encryptedPassword;

            await usersService.UpdateAsync(user);

            passwordResetTokenStoreService.MarkTokenUsed(token);
            passwordResetTokenStoreService.RemoveToken(token);

            SuccessNotification("Password has been reset successfully.");
            return RedirectToAction("signin");
        }



        #endregion

        [HttpGet("denied")]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [Authorize]
        public async Task<IActionResult> Logout()
        {
            //if (_workContext.OriginalUserIfImpersonated != null)
            //{
            //    //redirect back to customer details page (admin area)
            //    return RedirectToAction("Edit", "Customer",
            //        new { id = _workContext.CurrentCustomer.Id, area = "Admin" });
            //}
            //raise event       
            //await _mediator.Publish(new CustomerLoggedOutEvent(_workContext.CurrentCustomer));
            //standard logout 
            await authService.SignOutAsync();
            ErrorNotification(" Logout Successfully", true);
            //await HttpContext.SignOutAsync();
            return Redirect("/");
        }


        #region Notifications

        /// <summary>
        /// Display success notification
        /// </summary>
        /// <param name="message">Message</param>
        /// <param name="persistForTheNextRequest">A value indicating whether a message should be persisted for the next request</param>
        public void SuccessNotification(string message, bool persistForTheNextRequest = false)
        {
            AddNotification(NotifyType.Success, message, persistForTheNextRequest);
        }

        /// <summary>
        /// Display warning notification
        /// </summary>
        /// <param name="message">Message</param>
        /// <param name="persistForTheNextRequest">A value indicating whether a message should be persisted for the next request</param>
        public void WarningNotification(string message, bool persistForTheNextRequest = false)
        {
            AddNotification(NotifyType.Warning, message, persistForTheNextRequest);
        }

        /// <summary>
        /// Display error notification
        /// </summary>
        /// <param name="message">Message</param>
        /// <param name="persistForTheNextRequest">A value indicating whether a message should be persisted for the next request</param>
        public void ErrorNotification(string message, bool persistForTheNextRequest = false)
        {
            AddNotification(NotifyType.Error, message, persistForTheNextRequest);
        }

        /// <summary>
        /// Display error notification
        /// </summary>
        /// <param name="persistForTheNextRequest">A value indicating whether a message should be persisted for the next request</param>
        public void ErrorNotification(ModelStateDictionary ModelState, bool persistForTheNextRequest = false)
        {
            var modelErrors = new List<string>();
            foreach (var modelState in ModelState.Values)
            {
                foreach (var modelError in modelState.Errors)
                {
                    modelErrors.Add(modelError.ErrorMessage);
                }
            }
            AddNotification(NotifyType.Error, string.Join(',', modelErrors), persistForTheNextRequest);
        }

        /// <summary>
        /// Display error notification
        /// </summary>
        /// <param name="exception">Exception</param>
        /// <param name="persistForTheNextRequest">A value indicating whether a message should be persisted for the next request</param>
        /// <param name="logException">A value indicating whether exception should be logged</param>
        public void ErrorNotification(Exception exception, bool persistForTheNextRequest = false, bool logException = true)
        {
            if (logException)
                LogException(exception);

            AddNotification(NotifyType.Error, exception.Message, persistForTheNextRequest);
        }

        /// <summary>
        /// Log exception
        /// </summary>
        /// <param name="exception">Exception</param>
        public void LogException(Exception exception)
        {
            //var workContext = HttpContext.RequestServices.GetRequiredService<IWorkContext>();
            //var logger = HttpContext.RequestServices.GetRequiredService<ILogger>();


            var workContext = HttpContext.RequestServices.GetRequiredService<IWorkContext>();
            //var customer = workContext.CurrentCustomer;
            //_logger.Error(exception.Message, exception, customer);
            var logMessage = new StringBuilder();
            logMessage.AppendLine("💥 Exception Caught in Controller:");
            logMessage.AppendLine($"➡ User: {(workContext?.CurrentUser?.UserName ?? "NA")}");
            logMessage.AppendLine($"➡ Message: {exception.Message}");
            logMessage.AppendLine($"➡ Source: {exception.Source}");
            logMessage.AppendLine($"➡ TargetSite: {exception.TargetSite}");
            logMessage.AppendLine($"➡ StackTrace: {exception.StackTrace}");
            logMessage.AppendLine($"➡ Full Exception: {exception}");
            //logger?.LogError(logMessage.ToString(), exception);
            Log.Error($"Error@AuthService :: {logMessage.ToString()}; Error: {exception}");
            //var customer = workContext.CurrentCustomer;
            //logger.Error(exception.Message, exception, customer);
        }

        /// <summary>
        /// Display notification
        /// </summary>
        /// <param name="type">Notification type</param>
        /// <param name="message">Message</param>
        /// <param name="persistForTheNextRequest">A value indicating whether a message should be persisted for the next request</param>
        public void AddNotification(NotifyType type, string message, bool persistForTheNextRequest)
        {
            var dataKey = string.Format("OmniApp.notifications.{0}", type);

            if (persistForTheNextRequest)
            {
                //1. Compare with null (first usage)
                //2. For some unknown reasons sometimes List<string> is converted to string[]. And it throws exceptions. That's why we reset it
                if (TempData[dataKey] == null || !(TempData[dataKey] is List<string>))
                    TempData[dataKey] = new List<string>();
                ((List<string>)TempData[dataKey]).Add(message);
            }
            else
            {
                //1. Compare with null (first usage)
                //2. For some unknown reasons sometimes List<string> is converted to string[]. And it throws exceptions. That's why we reset it
                if (ViewData[dataKey] == null || !(ViewData[dataKey] is List<string>))
                    ViewData[dataKey] = new List<string>();
                ((List<string>)ViewData[dataKey]).Add(message);
            }
        }

        #endregion

        #region Private Method
        private async Task HandleLoginNotificationEmailIfEnabledAsync(int userId)
        {
            string line = "";

            var userProfiles = await userProfileService.GetIsLoginNotificationSentByUserId(userId);
            line += "userprofiles details " + userProfiles;

            // skip if not enabled
            if (userProfiles == null || !userProfiles.IsLoginNotificationSent)
            {
                line += "Login notification not enabled or profile missing.";
                return;
            }

            line += "user profile login notification sent is enabled or disabled = " + userProfiles.IsLoginNotificationSent;

            string ipAddress = workContext.GetCurrentIpAddress();
            line += "user ipaddress " + ipAddress;

            var uaParser = UAParser.Parser.GetDefault();
            var userAgentString = HttpContext.Request.Headers["User-Agent"].ToString();
            var clientInfo = uaParser.Parse(userAgentString);

            string browser = $"{clientInfo.UA.Family} {clientInfo.UA.Major}.{clientInfo.UA.Minor}";
            string os = $"{clientInfo.OS.Family} {clientInfo.OS.Major}.{clientInfo.OS.Minor}";
            line += "user browser " + browser + " user os name: " + os;

            if (ipAddress == "::1")
            {
                ipAddress = "0.0.0.0";
            }

            var deviceName = clientInfo.Device.Family ?? "Unknown";
            if (deviceName == "Other")
            {
                deviceName = workContext.GetCurrentDeviceType();
            }
            else
            {
                deviceName += " " + clientInfo.Device.Model + " " + clientInfo.Device.Brand;
            }
            //var deviceName = System.Net.Dns.GetHostEntry(ipAddress).HostName ?? "Unknown";
            line += "user deviceName " + deviceName;
            string location = "";
            //try
            //{
            //    using var httpClient = new HttpClient();
            //    //string responseJson = await httpClient.GetStringAsync($"http://ip-api.com/json/{ipAddress}");
            //    //line += "ip location response " + responseJson;

            //    //using var doc = JsonDocument.Parse(responseJson);
            //    //var root = doc.RootElement;

            //    //if (root.GetProperty("status").GetString() == "success")
            //    //{
            //    //    string country = root.TryGetProperty("country", out var countryProp) ? countryProp.GetString() ?? "" : "";
            //    //    string region = root.TryGetProperty("regionName", out var regionProp) ? regionProp.GetString() ?? "" : "";
            //    //    string city = root.TryGetProperty("city", out var cityProp) ? cityProp.GetString() ?? "" : "";
            //    //    string zip = root.TryGetProperty("zip", out var zipProp) ? zipProp.GetString() ?? "" : "";
            //    //    string isp = root.TryGetProperty("isp", out var ispProp) ? ispProp.GetString() ?? "" : "";

            //    //    location = $"{city} - {zip}, {region}, {country} ({isp})";
            //    //    line += $"-9 Location: {location}";
            //    //}
            //    //else
            //    //{
            //    //    line += "-10";
            //    //    string message = root.TryGetProperty("message", out var msgProp) ? msgProp.GetString() : "Unknown error";
            //    //    location = $"Location lookup failed: {message}";
            //    //    line += $"Location lookup failed: {message}";
            //    //}

            //    //string responseJson = await httpClient.GetStringAsync($"https://ipinfo.io/{ipAddress}/json");
            //    //line += "ip location response " + responseJson;

            //    //using var doc = JsonDocument.Parse(responseJson);
            //    //var root = doc.RootElement;

            //    //string country = root.TryGetProperty("country", out var countryProp) ? countryProp.GetString() ?? "" : "";
            //    //string region = root.TryGetProperty("region", out var regionProp) ? regionProp.GetString() ?? "" : "";
            //    //string city = root.TryGetProperty("city", out var cityProp) ? cityProp.GetString() ?? "" : "";
            //    //string zip = root.TryGetProperty("postal", out var zipProp) ? zipProp.GetString() ?? "" : "";
            //    //string org = root.TryGetProperty("org", out var orgProp) ? orgProp.GetString() ?? "" : "";

            //    //location = $"{city} - {zip}, {region}, {country} ({org})";
            //    //line += $"-9 Location: {location}";

            //}
            //catch (Exception ex)
            //{
            //    location = "Error resolving IP location";
            //    line += $"Location lookup exception: {ex.Message}";
            //}

            line += "-11";

            _ = Task.Run(async () =>
            {
                line += "Processing for email sending ";
                await emailNotificationSendingService.SendLoginNotificationEmailAsync(userId: userId, browser: browser, deviceName: deviceName, location: location, ipAddress: ipAddress, os: os,useragent: userAgentString);
            });

            line += "-13";
            line += "-14";
        }

        #endregion


    }
}
