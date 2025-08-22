using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using NonFactors.Mvc.Lookup;
using OmniApp.Domain.MvcGridData;
using OmniApp.Data.Services;
using OmniApp.UI.Models;
using OmniApp.Domain.OutboundModel.CdrModel;
using OmniApp.Domain.OutboundModel.StatisticsModels;
using OmniApp.Domain.OutboundModel.OgCallModels;
using OmniApp.Common.Infrastructure;
using OmniApp.Services.ExportService;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq.Dynamic.Core;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Services.RepoServices;
using OmniApp.Core.Utilities;
using Newtonsoft.Json;
using TagLib.Ape;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class ResendVoiceManagerController(IUserWiseVoiceReportService userWiseVoiceReportService, IVoiceCdrService voiceCdrService, IExportService<CdrReportModel> exportService, IResourceFilesService resourceFilesService, IUsersService usersService, IDbService dbService,IWorkContext workContext, IVoiceCampaignService voiceCampaignService, IUserWalletBalanceService smsWalletBalanceService) : BaseController
    {
        ///<summary>
        /// Author :  Priyanka
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Author :  Priyanka 
        /// This Method Get List and Resend Voicecall and sent data from VoiceSentbox Table To VoiceOutbox 
        /// </summary>
        /// <param name="username">UserName</param>
        /// <param name="FromDate">FromDate</param>
        /// <param name="ToDate">ToDate</param>
        /// <param name="VoiceCampaignId">no of searched VoiceCampaignId to move records and get selected campaign details.</param>
        /// <param name="resendStatus">no of selected dispositions for resend voice call </param>
        /// <returns></returns>

        [HttpPost]
        public async Task<IActionResult> ResendVoiceCallList(string username, string FromDate, string ToDate, string VoiceCampaignId, List<string> resendStatus)
        {
            try
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                var userid = workContext.CurrentUser.UserId;
                List<VoiceSentbox> resendData = null;


                if (userid > 0)
                {
                    if (!string.IsNullOrEmpty(FromDate))
                        searchKeyValue.Add("FromDate", FromDate);
                    if (!string.IsNullOrEmpty(ToDate))
                        searchKeyValue.Add("ToDate", ToDate);
                    if (!string.IsNullOrEmpty(VoiceCampaignId))
                        searchKeyValue.Add("VoiceCampaignId", VoiceCampaignId);
                    else
                        searchKeyValue.Add("VoiceCampaignId","0");
                    if (resendStatus != null && resendStatus.Any())
                        searchKeyValue.Add("resendStatus", string.Join(",", resendStatus));

                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = "0" }); // Change ColumnValue to string
                    DataSourceRequest request = new DataSourceRequest { SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };


                    try
                    {
                        long newcampaignid = 0;
                        #region Create new ResendCampaign
                        if (int.TryParse(VoiceCampaignId, out int voiceCampaignid))
                        {
                           var campaign = await voiceCampaignService.GetByIdAsync(voiceCampaignid);
                            if (campaign != null)
                            {
                                resendData = await voiceCampaignService.GetVoiceResendData(username, FromDate, ToDate, voiceCampaignid, string.Join(",", resendStatus));
                                CallData data = JsonConvert.DeserializeObject<CallData>(campaign.CampaignData);
                                int totalSeconds = data.TotalSeconds == null ? 0 : Convert.ToInt32(data.TotalSeconds);
                                if (totalSeconds > 0)
                                {
                                    decimal costPerCall = Utility.GetTotalCreditsRequired(totalSeconds, data.PlanPulse, data.PlanPulseCredit);
                                    decimal creditsNeeded = costPerCall * resendData.Count();
                                    decimal availableBalance = 0;
                                    availableBalance = await smsWalletBalanceService.GetByUserIdAndCampaignTypeAsync(userid, campaign.CampaignType);
                                    var enumDisplayStatus = (EnumCallType)campaign.CampaignType;
                                    string voiceType = enumDisplayStatus.ToString();
                                    if (availableBalance > creditsNeeded)
                                    {
                                        #region Save Campaign
                                        //Add to smscampaign
                                        VoiceCampaign newcampaign = new VoiceCampaign
                                        {
                                            CampaignName = campaign.CampaignName + "(-Repush)",
                                            CampaignDate = DateTime.Now,
                                            UserId = campaign.UserId,
                                            PlanId = campaign.PlanId,
                                            CampaignData = campaign.CampaignData,
                                            Status = (int)EnumDialStatus.Pending,
                                            CallerId = campaign.CallerId,
                                            CreditUsed = campaign.CreditUsed,
                                            CreditBeforeCampaign = availableBalance,
                                            ScheduleDate = DateTime.Now,
                                            Priority = 1,
                                            Reason = "OldCampaignId is" + voiceCampaignid,
                                            CampaignType = campaign.CampaignType,
                                        };
                                        newcampaignid = await voiceCampaignService.AddAsync(newcampaign);
                                        #endregion
                                        #region Upload Resend data Outbox
                                        if (newcampaignid > 0)
                                        {
                                            DataSourceResult result = await voiceCampaignService.ResendVoiceCall(request);

                                            if (result.Data != null && result.Data.Any())
                                            {
                                                TempData["SuccessMsg"] = "VoiceCall Resend Successfully!!";
                                            }
                                            else
                                            {
                                                TempData["ErrorMsg"] = "Failed# Record not found.!!";
                                            }
                                        }
                                        #endregion
                                    }
                                    else
                                    {
                                        TempData["ErrorMsg"] = "Failed# Insufficient credits to originate campaign.";
                                    }
                                }
                                else
                                {
                                    TempData["ErrorMsg"] = "Failed# Voice Data Not Found To Play.";
                                }
                            }
                            else
                            {
                                TempData["ErrorMsg"] = "Failed#  Voice Campaign Not Found.";
                            }
                        }
                        #endregion
                    }
                    catch (Exception ex)
                    {
                        TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
            }
            return Json(new { success = true });
        }

        /// <summary>
        /// Author :  Priyanka 
        /// This Method fetch Campaign list By Using Username between Fromdate and Todatefrom VoiceCampaign Table and show it in Report.
        /// <param name="UserName">UserName</param>
        /// <param name="FromDate">FromDate</param>
        /// <param name="ToDate">ToDate</param>
        /// <returns>Return Statistics report.</returns>
        [HttpPost]
        public async Task<IActionResult> Search(string UserName, string FromDate, string ToDate)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(FromDate) && !string.IsNullOrWhiteSpace(ToDate) && !string.IsNullOrWhiteSpace(UserName))
                {
                    var users = usersService.GetUserByUserNameAsync(UserName).Result;
                    if (users != null)
                    {
                        DateTime fromDate = Convert.ToDateTime(FromDate).Date;
                        DateTime toDate = Convert.ToDateTime(ToDate).Date.AddDays(1).AddTicks(-1);
                        var campaignList = await voiceCdrService.GetAllCampaignsData(users.UserId, fromDate, toDate);
                        ViewBag.CampaignList = new SelectList(campaignList, "CampaignName", "VoiceCampaignId", true);
                        return PartialView("_CampaignList", ViewBag.CampaignList);
                    }
                    else
                    {
                       TempData["ErrorMsg"] = "Error User Not Found!..!";
                        return Json(new { success = false });
                    }
                }
                else
                {
                    TempData["ErrorMsg"] = "Error.. data Not Found!.Please fill in the all fields.";
                    return Json(new { success = false });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "An error occurred: " + ex.Message;                
            }
            return Json(new { success = true });
        }


        /// <summary>
        /// Author :  Priyanka 
        /// This Method fetxh voice statistics data By Using UserId between Fromdate and Todatefrom from VoiceSentbox Table and show it in list.
        /// <param name="UserName">UserName</param>
        /// <param name="FromDate">FromDate</param>
        /// <param name="ToDate">ToDate</param>
        /// <param name="VoiceChannel">VoiceChannel</param>
        /// <returns>Return Statistics report.</returns>

        [HttpPost]
        public async Task<IActionResult> GetStatisticsData(VoiceStatisticReportModel model, string UserName,int VoiceChannel, DateTime FromDate, DateTime ToDate)
        {
            if (model != null)
            {
                if(UserName != null)
                {
                    var users = usersService.GetUserByUserNameAsync(UserName).Result;
                    if (users.UserId >= 0)
                    {

                        DateTime fromDate = Convert.ToDateTime(FromDate).Date;
                        DateTime toDate = Convert.ToDateTime(ToDate).Date.AddDays(1).AddTicks(-1);
                        List<DeliveryStatus> statusCount = await voiceCdrService.GetvoiceStaticDataByCampaignId(VoiceChannel, users.UserId, fromDate, toDate);
                        return PartialView("_VoiceStatisticsData", statusCount);
                    }
                }
            }
            TempData["ErrorMsg"] = "Data not found.. ";
            return View();
        }
        /// <summary>
        /// Author :  Priyanka 
        /// This LookupFilter Method Gives User's Name suggestions List From one or two words typed for AutoComlete feature
        /// <param name="filter">filter</param>
        /// <returns>Return User Names list</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(dbService,workContext);
            lookup.Filter = filter;
            return Json(lookup.GetData());
        }
 
    }
}