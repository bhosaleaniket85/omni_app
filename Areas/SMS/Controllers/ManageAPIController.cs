using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NuGet.Protocol;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.SMS.Controllers
{

    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class ManageAPIController(IManageAPIService manageAPIService, IWorkContext workContext, IUsersService usersService) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this ManageHTTPAPI
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ManageHTTPAPI()
        {
            ViewBag.DomainName = await manageAPIService.GetDomainNameAsync();
            return View();
        }
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this ManageXMLAPI
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ManageXMLAPI()
        {
            ViewBag.DomainName = await manageAPIService.GetDomainNameAsync();

            string single_smsData = "<smsqueue><Account><User>ru1</User><Password>ru1</Password><SenderId>WEBSMS</SenderId><Channel>Promo</Channel><Route>##</Route><DCS>0</DCS><FlashSms>0</FlashSms></Account><Messages><Message><Number>91999xxxxxxx</Number><Text>This is test message</Text></Message></Messages></smsqueue>";
            string single_smsResponse = "<SmsRespons><ErrorCode>000</ErrorCode><ErrorMessage>Done</ErrorMessage><JobId>20042</JobId><MessageData><Messages><Number>91999xxxxxxx</Number><MessageId>qY100LoTRUOoHU2gzFcrWA</MessageId></Messages></MessageData></SmsRespons>";

            string multiple_smsData = "<smsqueue><Account><User>ru1</User><Password>ru1</Password><SenderId>WEBSMS</SenderId><Channel>Promo</Channel><Route>##</Route><DCS>0</DCS><FlashSms>0</FlashSms></Account><Messages><Message><Number>91999xxxxxxx</Number><Text>This is test message</Text></Message><Message><Number>91989xxxxxxx</Number><Text>This is test message</Text></Message></Messages></smsqueue>";
            string multiple_smsResponse = "<SmsRespons><ErrorCode>000</ErrorCode><ErrorMessage>Done</ErrorMessage><JobId>20042</JobId><MessageData><Messages><Number>91999xxxxxxx</Number><MessageId>qY100LoTRUOoHU2gzFcrWA</MessageId></Messages><Messages><Number>91989xxxxxxx</Number><MessageId>DS10054TRUOo2gzFDWrWM</MessageId></Messages></MessageData></SmsRespons>";

            string schedule_smsData = "<SmsQueue><Account><User>ru1</User><Password>ru1</Password><SenderId>WEBSMS</SenderId><Channel>Promo</Channel><Route>##</Route><DCS>0</DCS><FlashSms>0</FlashSms><SchedTime>0</SchedTime></Account><Messages><Message><Number>91999xxxxxxx</Number><Text>This is test message</Text></Message></Messages></SmsQueue>";
            string schedule_smsResponse = "<SmsRespons><ErrorCode>000</ErrorCode><ErrorMessage>Done</ErrorMessage><JobId>20042</JobId><MessageData><Messages><Number>91999xxxxxxx</Number><MessageId>qY100LoTRUOoHU2gzFcrWA</MessageId></Messages></MessageData></SmsRespons>";

            string group_smsData = "<SmsQueue><Account><User>ru1</User><Password>ru1</Password><SenderId>WEBSMS</SenderId><Channel>Promo</Channel><Route>##</Route><DCS>0</DCS><FlashSms>0</FlashSms><GroupId>0</GroupId></Account><Messages><Message><Number>91999xxxxxxx</Number><Text>This is test message</Text></Message></Messages></SmsQueue>";
            string group_smsResponse = "<SmsRespons><ErrorCode>000</ErrorCode><ErrorMessage>Done</ErrorMessage><JobId>20042</JobId><MessageData><Messages><Number>91999xxxxxxx</Number><MessageId>qY100LoTRUOoHU2gzFcrWA</MessageId></Messages></MessageData></SmsRespons>";

            ViewData["Single_SmsData"] = single_smsData;
            ViewData["Single_SmsResponse"] = single_smsResponse;

            ViewData["Multiple_SmsData"] = multiple_smsData;
            ViewData["Multiple_SmsResponse"] = multiple_smsResponse;

            ViewData["Schedule_SmsData"] = schedule_smsData;
            ViewData["Schedule_SmsResponse"] = schedule_smsResponse;

            ViewData["Group_SmsData"] = group_smsData;
            ViewData["Group_SmsResponse"] = group_smsResponse;
            return View();
        }
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this ManageAPICodes
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ManageAPICodes()
        {
            var user = workContext.CurrentUser;

            if (user != null)
            {
                var existingUser = await usersService.GetByIdAsync(user.UserId);
                ViewBag.APIKey = existingUser.APIKey;
            }
            return View();
        }
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this APIKey
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> SaveMyAPIKey(string apiKey)
        {
            var user = workContext.CurrentUser;

            if (user != null)
            {
                var existingUser = await usersService.GetByIdAsync(user.UserId);
                existingUser.APIKey = apiKey;
                await usersService.UpdateAsync(existingUser);
                SuccessNotification("API Key updated successfully.", true);
            }
            return RedirectToAction("ManageAPICodes");
        }

        /// <summary>
        /// Author :  Mayuri
        /// To create View of this ASPNETScript page
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ASPNETScript()
        {
            ViewBag.DomainName = await manageAPIService.GetDomainNameAsync();
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// To create View of this PHPScript page
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> PHPScript()
        {
            ViewBag.DomainName = await manageAPIService.GetDomainNameAsync();
            return View();
        }
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this CSHARPScript page
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> CSHARPScript()
        {
            ViewBag.DomainName = await manageAPIService.GetDomainNameAsync();
            return View();
        }
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this JAVAScript page
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> JAVAScript()
        {
            ViewBag.DomainName = await manageAPIService.GetDomainNameAsync();
            return View();
        }
    }
}
      
