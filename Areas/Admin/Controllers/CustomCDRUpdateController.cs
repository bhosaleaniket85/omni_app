using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NonFactors.Mvc.Lookup;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.OutboundModel.OgCallModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.Admin)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class CustomCDRUpdateController(IDbService dbService, IWorkContext workContext, IVoiceCampaignService voiceCampaignService, IVoiceCdrService voiceCdrService, IUsersService usersService, IUserWalletBalanceService userWalletBalanceService) : Controller
    {
        public IActionResult Index()
        {
            return View();
        }


        /// <summary>
        /// Author : Aamin
        /// It will get voice use campaign names and Id by userId
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> GetUserCampaigns(string userName, string fromDate, string toDate)
        {
            var user = await usersService.GetUserByUserNameAsync(userName);
            if(user.AccountStatus == (int)EnumAccountStatus.Active)
            {
                if(user.AccountExpiryDate >= DateTime.Now)
                {
                    var data = await voiceCampaignService.GetCampaignNamesByUserIdAndPeriod(user.UserId, fromDate, toDate);

                    return Json(data.Select(x => new { id = x.VoiceCampaignId, name = x.CampaignName }));
                }
                else
                {
                    return Json(new { success = false, message = "User account is expired." });
                }
            }
            else
            {
                return Json(new{ success=false,message="User account is not active."});
            }
           
        }



        /// <summary>
        /// Author : Aamin
        /// It will get voice call statistics data by voice Campaign Id and userId
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="VoiceCampaignId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> FilterData(string userName, string fromDate, string toDate, int VoiceCampaignId)
        {
            List<DeliveryStatus> statusCount = new List<DeliveryStatus>();
            decimal totalWallet = 0;

            var user = await usersService.GetUserByUserNameAsync(userName);

            statusCount = await voiceCdrService.GetVoiceStaticDataByCampaign(user.UserId, VoiceCampaignId, DateTime.Parse(fromDate), DateTime.Parse(toDate));
            var enumCallStatus = from EnumDialStatus d in Enum.GetValues(typeof(EnumDialStatus))
                                 select new
                                 {
                                     ID = d.ToString(),
                                     Name = d.ToString()
                                 };

            ViewBag.FromStatus = new SelectList(enumCallStatus, "ID", "Name");
            ViewBag.ToStatus = new SelectList(enumCallStatus, "ID", "Name");
            var userWalletBalance = await userWalletBalanceService.GetByUserIdAsync(user.UserId);
            totalWallet = userWalletBalance.Sum(item => item.WalletBalance);
            ViewBag.AvailableBalance = totalWallet;
            return PartialView("_ShowStatusCount", statusCount);
        }

        /// <summary>
        /// Author : Aamin
        /// It will update voice call statistics data by randomly
        /// </summary>
        /// <param name="rowToUpdate"></param>
        /// <param name="callDuration"></param>
        /// <param name="fromStatus"></param>
        /// <param name="toStatus"></param>
        /// <param name="cost"></param>
        /// <param name="userName"></param>
        /// <param name="VoiceCampaignId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult> UpdateCustomVoiceCall(int rowToUpdate, string fromStatus, string toStatus, int callDuration, int cost, string VoiceCampaignId, string userName)
        {
            try
            {
                if (rowToUpdate > 20000)
                {
                    return Json(new { success = false, message = "Please enter less than 20,000 records to update." });
                }

                if (!long.TryParse(VoiceCampaignId, out long campaignId) || campaignId <= 0)
                {
                    return Json(new { success = false, message = "Please select a valid campaign." });
                }

                if (toStatus?.ToUpperInvariant() == "ANSWERED" && (callDuration <= 0 || cost <= 0))
                {
                    return Json(new { success = false, message = "Please enter Call Duration and Cost for ANSWERED status." });
                }

                var user = await usersService.GetUserByUserNameAsync(userName);

                var (affectedRows, message) = await voiceCdrService.UpdateCallStatusAsync(rowToUpdate, campaignId, user.UserId, fromStatus, toStatus, callDuration, cost);

                // Deduct credits if status is ANSWERED
                if (toStatus.Contains("ANSWERED") && affectedRows > 0)
                {
                    decimal totalDeduction = affectedRows * cost;
                    await userWalletBalanceService.TryDeductCredits(user.UserId, totalDeduction);
                }

                // Return success response
                if (affectedRows > 0)
                {
                    return Json(new { success = true, message, affectedRows });

                }
                else
                {
                    return Json(new { success = false, message, affectedRows });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }


        #region Autocomplete Username

        /// <summary>
        /// Author : Aamin
        /// Retrieves JSON data representing people based on the provided filter or Autocomplete name suggestions.
        /// </summary>
        /// <param name="filter">Filter criteria for retrieving people data.</param>
        /// <returns>JSON data representing people.</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(dbService, workContext);
            lookup.Filter = filter;
            return Json(lookup.GetData());
        }

        #endregion
    }
}
