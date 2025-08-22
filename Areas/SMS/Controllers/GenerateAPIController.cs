using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Services.RepoInterfaces;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class GenerateAPIController : Controller
    {
        /// <summary>
        /// Author : [Amey]
        /// Controller for handling/creating API URL for (Balance API, Delivery API, SendSMS API) generation in the Client area.
        /// </summary>
        /// Note: Security Key => Use the Security Key instead of API-Key.


        private readonly IUsersService _usersService;
        private readonly IWorkContext _workContext;
        private readonly DataCryptography _dataCryptography;
        //private readonly ISenderIdServices _senderIdServices;
        private readonly ISenderIdService _senderIdServices;
        private readonly ActionExecutingContext context;

        #region Constructor
        public GenerateAPIController(IUsersService usersService, DataCryptography dataCryptography, IWorkContext workContext, ISenderIdService senderIdServices)
        {
            this._usersService = usersService;
            this._workContext = workContext;
            this._dataCryptography = dataCryptography;
            this._senderIdServices = senderIdServices;
        }
        #endregion

        /// <summary>
        /// Action for displaying the index view.
        /// </summary>
        public ActionResult Index()
        {
            //if (!HttpMethods.IsPost(context.HttpContext.Request.Method))
            //    SetUserViewData();
            return View();
        }


        /// <summary>
        /// Sets user-specific view data for API generation.
        /// </summary>
        /// <returns>Returns a view with user-specific data.</returns>
        private async Task<IActionResult> SetUserViewData()
        {
            try
            {
                var currentUser = _workContext.CurrentUser;

                if (currentUser == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                var user = await _usersService.GetUserByUserIdAsync(currentUser.UserId);

                if (user != null)
                {
                    string decrypt_password = _dataCryptography.Decrypt(user.Password);
                    ViewBag.UserName = user.UserName;
                    ViewBag.APIKey = user.APIKey;
                    ViewBag.Password = decrypt_password;
                }
                return View();
            }
            catch (Exception)
            {
                // Log the exception or handle it as appropriate for your application
                //_logger.LogError(ex, "An error occurred in SetUserViewData");
                throw;
            }
        }


        /// <summary>
        /// Action for displaying the Balance API view.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> BalanceAPI()
        {
            try
            {
                await SetUserViewData();
                return View("BalanceAPI");
            }
            catch (Exception)
            {
                throw;
            }
        }


        /// <summary>
        /// Action for displaying the Delivery API view.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> DeliveryAPI()
        {
            try
            {
                await SetUserViewData();
                return View("DeliveryAPI");
            }
            catch (Exception)
            {
                throw;
                //return View("Error");
            }
        }


        /// <summary>
        /// Action for displaying the Send SMS API view.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> SendSmsAPI()
        {
            try
            {
                await SetUserViewData();
                // Dummy data for the dropdown
                var routeOptions = new List<SelectListItem>
                {
                    new SelectListItem { Value = "1", Text = "Route 1" },
                    new SelectListItem { Value = "2", Text = "Route 2" },
                    new SelectListItem { Value = "3", Text = "Route 3" },
                };
                ViewBag.RouteOptions = routeOptions;

                var senderidOptions = new List<SelectListItem>
                {
                    new SelectListItem { Value = "1", Text = "WebSms 1" },
                    new SelectListItem { Value = "2", Text = "WebSms 2" },
                    new SelectListItem { Value = "3", Text = "WebSms 3" },
                };
                ViewBag.SenderIdOptions = senderidOptions;

                var channelOptions = new List<SelectListItem>
                {
                    new SelectListItem { Value = "1", Text = "Domestic" },
                    new SelectListItem { Value = "2", Text = "International" },
                };
                ViewBag.ChannelOptions = channelOptions;

                return View("SendSmsAPI");
            }
            catch (Exception)
            {
                throw;
                //return View("Error");
            }
        }


        #region PopulateComposeSMSControls()
        //public async void PopulateComposeSMSControls()
        //{
        //    //ddSmsType.Items.Insert(0, new SelectListItem(EnumChannelType.Sms.ToString(), ((int)EnumChannelType.Sms).ToString()));
        //    //ddSmsType.Items.Insert(1, new ListItem(EnumChannelType.International.ToString(), ((int)EnumChannelType.Promotional).ToString()));
        //}

        //public async void PopulateComposeSMSControls()
        //{
        //    var currentUser = _workContext.CurrentUser;
        //    var senderIdList =  _senderIdServices.GetActiveList(currentUser.UserId, EnumChannelType.Sms);

        //    if (senderIdList != null && senderIdList.Any())
        //    {
        //        var senderOptions = senderIdList
        //            .Select(x => new SelectListItem
        //            {
        //                Text = x.SenderId,
        //                Value = $"{x.SenderUserId}-{x.DLTSenderId}",
        //                Selected = x.IsDefault
        //            })
        //            .OrderByDescending(r => r.Selected)
        //            .ToList();

        //    }
        //}

        #endregion
    }
}
