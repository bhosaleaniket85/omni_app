using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Domain.Commons;
using OmniApp.Domain.UserModels;
using OmniApp.Logging;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Models;
using Serilog;
using System.Globalization;
using System.Text;

namespace OmniApp.UI.Controllers
{
    [Authorize]
    public class BaseController : Controller
    {
        // public readonly Serilog.ILogger _logger;

        public BaseController()
        {
            // this._logger = loggerFactory.GetLogger("WebApp", "WebAppLogs");
            // _logger = new Logger("OmniApp", "OmniAppLogs");
        }

        public override RedirectToActionResult RedirectToAction(String? actionName, String? controllerName, Object? routeValues)
        {
            IDictionary<String, Object> values = HtmlHelper.AnonymousObjectToHtmlAttributes(routeValues);
            controllerName ??= values.ContainsKey("controller") ? values["controller"] as String : null;
            actionName ??= values.ContainsKey("action") ? values["action"] as String : null;
            Object? area = values.ContainsKey("area") ? values["area"] : null;
            controllerName ??= RouteData.Values["controller"] as String;
            actionName ??= RouteData.Values["action"] as String;
            area ??= RouteData.Values["area"];

            if (!IsAuthorizedFor($"{area}/{controllerName}/{actionName}".Trim('/')))
                return base.RedirectToAction(nameof(HomeController.Index), nameof(HomeController), new { area = "" });

            return base.RedirectToAction(actionName, controllerName, values);
        }

        public virtual Boolean IsAuthorizedFor(String permission)
        {
            return true;// Authorization.IsGrantedFor(User.Id(), permission);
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
                LogException(exception, exception?.Source);

            AddNotification(NotifyType.Error, exception.Message, persistForTheNextRequest);
        }

        /// <summary>
        /// Log exception
        /// </summary>
        /// <param name="exception">Exception</param>
        public void LogException(Exception exception, string fromClassOrAction, string fileName = "Webapp")
        {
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
            //_logger?.Error(logMessage.ToString(), exception);
            Log.Logger.Error($"Error@{fromClassOrAction}: {logMessage.ToString()}");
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

        #region Parsing FormCollection
        public bool GetBooleanValueFromForm(IFormCollection form, string name)
        {
            if (string.IsNullOrEmpty(name) || form == null || !form.ContainsKey(name))
            {
                return false; // or throw an exception based on your requirement
            }

            string value = form[name].ToString().ToLower(); // Convert to lower case for case-insensitive comparison

            if (value == "on" || value == "1" || value == "true")
            {
                return true;
            }
            else if (value == "false" || value == "0")
            {
                return false;
            }
            else
            {
                return false; // or handle the error accordingly
            }
        }
        public TimeSpan GetTimeSpanValueFromForm(IFormCollection form, string timeFieldName)
        {
            string timeValue = GetValueFromForm(form, timeFieldName);

            if (TimeSpan.TryParseExact(timeValue, "hh\\:mm", CultureInfo.InvariantCulture, out TimeSpan timeSpan))
            {
                return timeSpan;
            }

            // Handle the case where the value cannot be parsed to a TimeSpan, e.g., return a default value or throw an exception.
            // Here, I'm returning TimeSpan.Zero as a default value. Adjust based on your requirements.
            return TimeSpan.Zero;
        }
        public string GetValueFromForm(IFormCollection form, string name)
        {
            string value = string.IsNullOrEmpty(form[name]) ? string.Empty : form[name].ToString();
            return value;
        }
        public int GetIntValueFromForm(IFormCollection form, string name)
        {
            if (int.TryParse(form[name], out int value))
            {
                return value;
            }

            // Handle the case where the value cannot be parsed to an int, e.g., return a default value or throw an exception.
            // Here, I'm returning zero as a default value. Adjust based on your requirements.
            return 0;
        }
        #endregion Parsing FormCollection

        #region Is Valid Parent And Child User Access Method
        /// <summary>
        /// Author :  Aamin
        /// This method check if it is valid parent user or parent it self or not as well as allowed access and return user data if valid
        /// </summary>
        /// <param name="username"></param>
        /// <returns>Return user data  or redirect url </returns>
        public async Task<UserAccessResult> ValidateParentAndItsChildUserAccessAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                return new UserAccessResult
                {
                    Success = false,
                    RedirectResult = RedirectToAction("AccessDenied", "AuthService")
                };
            }

            var workContext = HttpContext.RequestServices.GetRequiredService<IWorkContext>();
            var usersService = HttpContext.RequestServices.GetRequiredService<IUsersService>();
            var selectedUser = await usersService.GetUserByUserNameAsync(username.Trim());

            if (selectedUser == null)
            {
                return new UserAccessResult
                {
                    Success = false,
                    ErrorMessage = "Username not found."
                };
            }

            bool hasAccess = false;

            if (workContext.CurrentUser.RoleId == (int)EnumUserRoles.Admin)
            {
                hasAccess = true;
            }
            else if (workContext.CurrentUser.RoleId == (int)EnumUserRoles.Reseller)
            {
                var allowedUsers = await usersService.GetParentAndAllChildUserDataAsync(workContext.CurrentUser.UserId, true);
                hasAccess = allowedUsers.Any(u => u.UserId == selectedUser.UserId);
            }

            if (!hasAccess)
            {
                return new UserAccessResult
                {
                    Success = false,
                    RedirectResult = RedirectToAction("AccessDenied", "AuthService")
                };
            }

            return new UserAccessResult
            {
                Success = true,
                User = selectedUser
            };
        }
        #endregion

        //public IActionResult RedirectToAction()
        //{
        //    var url = Url.RouteUrl("areas", new { controller = "[controller]", action = "Index", area = "[areaname]" });
        //    return Redirect(url);
        //}
    }
}
