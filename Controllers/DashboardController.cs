using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.DashboardModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Core.Utilities;
using OmniApp.Services.RepoServices;
using System.Data;
using System.Runtime.CompilerServices;
using static OmniApp.Domain.Models.SMSDashboardModel;
using Microsoft.AspNetCore.SignalR;
using OmniApp.UI.Models;

namespace OmniApp.UI.Controllers
{
    /// <summary>
    /// Author :  Zeni
    /// </summary>
    public class DashboardController(IWorkContext workContext, IUsersService usersService, IDashboardService dashboardService, INLogService nLogService, ISmppGatewayService smppGatewayService,IUserInProductsService userInProductsService) : BaseController
    {
        public async Task<IActionResult> Index()
        {
            //await nLogService.Info("dasbhoard page user logged in...", typeof(DashboardController));
            // var user = workContext.CurrentUser;
            //if (string.IsNullOrEmpty(product))
            //{
            //    product = HttpContext.Session.GetString("product") ?? "sms";
            //}
            //else
            //{
            //    HttpContext.Session.SetString("product", product);
            //}
            return View();
        }
        public async Task<IActionResult> LoadProductDashboard(string product, DateTime startDate, DateTime endDate)
        {
            try
            {
                var model = new NavbarDashboardModel
                {
                    Product = product
                };
               
                switch (product.ToLower())
                {
                    case "voice":
                        var voiceDashboardModel = await LoadVoiceDashboard(product, startDate, endDate, 0);
                        return PartialView("_VoiceDashboard", voiceDashboardModel);
                    case "texttospeech":
                        var ttsDashboardModel = await LoadTTSDashboard(product, startDate, endDate, 0);
                        return PartialView("_TTSDashboard", ttsDashboardModel);
                    case "ivr":
                        var ivrDashboardModel = await LoadIvrDashboard(product, startDate, endDate, "");
                        return PartialView("_IvrDashboard", ivrDashboardModel);
                    case "clicktocall":
                        var ctcDashboardModel = await LoadctcDashboard(product, startDate, endDate, 0);
                        return PartialView("_ctcDashboard", ctcDashboardModel);
                    case "whatsapp":
                        return PartialView("_WhatsAppDashboard", new NavbarDashboardModel { Product = product });
                    case "rcsmessage":
                        return PartialView("_RcsDashboard", new NavbarDashboardModel { Product = "rcs" });
                    default:
                        return PartialView("_SMSDashboard", new NavbarDashboardModel { Product = "sms" });
                }
            }
            catch (Exception ex)
            {
                Response.Headers["X-Result-Type"] = "json";
                return Json(new { status = "error", message = "Internal server error occurred." });
            }
        }

        #region Voice
        [HttpPost]
        public async Task<IActionResult> LoadVoiceDashboardData(string product, DateTime startDate, DateTime endDate, int campaignId)
        {
            var voiceDashboard = new VoiceDashboardModel();
            voiceDashboard = await LoadVoiceDashboard(product, startDate, endDate, campaignId);
            return Json(voiceDashboard);
        }
        private async Task<VoiceDashboardModel> LoadVoiceDashboard(string product, DateTime startDate, DateTime endDate, int campaignId)
        {
            try
            {
                var voiceDashboard = new VoiceDashboardModel();
                int role = workContext.CurrentUser.RoleId;
                int userId = workContext.CurrentUser.UserId;

                string start = Helper.GetSqlDateTime(startDate, DateConvertFormat.BeginingOfDay);
                string end = Helper.GetSqlDateTime(endDate, DateConvertFormat.EndOfDay);

                var campaigns = await dashboardService.GetAllVoiceCampaignsList(start, end, role == (int)EnumRole.Admin ? 0 : userId);

                if (campaigns == null || campaigns.Count() == 0)
                {
                    voiceDashboard.CampaignsList = new SelectList(Enumerable.Empty<object>(), "Value", "Text");
                }
                else
                {
                    voiceDashboard.CampaignsList = new SelectList(campaigns, "VoiceCampaignId", "CampaignName");
                }

                voiceDashboard.CampaignStatistics = await GetCampaignStatistics(startDate, endDate, campaignId);

                return voiceDashboard;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error in LoadVoiceDashboard: " + ex.Message);
                return new VoiceDashboardModel(); // Return Default Empty Model
            }
        }
        [HttpGet]
        public async Task<IEnumerable<CampaignStatistics>> GetCampaignStatistics(DateTime startDate, DateTime endDate, int campaignId)
        {
            int role = workContext.CurrentUser.RoleId;
            IEnumerable<CampaignStatistics> result;
            if (role == (int)EnumRole.Admin)
            {
                result = await dashboardService.GetVoiceCampaignStatistics(Helper.GetSqlDateTime(startDate, DateConvertFormat.BeginingOfDay), Helper.GetSqlDateTime(endDate, DateConvertFormat.EndOfDay), campaignId, 0);
            }
            else if (role == (int)EnumRole.Reseller)
            {
                result = await dashboardService.GetVoiceCampaignStatistics(Helper.GetSqlDateTime(startDate, DateConvertFormat.BeginingOfDay), Helper.GetSqlDateTime(endDate, DateConvertFormat.EndOfDay), 0, 0);
            }
            else
            {
                result = await dashboardService.GetVoiceCampaignStatistics(Helper.GetSqlDateTime(startDate, DateConvertFormat.BeginingOfDay), Helper.GetSqlDateTime(endDate, DateConvertFormat.EndOfDay), 0, workContext.CurrentUser.UserId);
            }

            return result;
        }
        #endregion

        #region IVR
        [HttpPost]
        public async Task<IActionResult> LoadIvrDashboardData(string product, DateTime startDate, DateTime endDate, string ChannelNumber)
        {
            var ivrDashboard = new IVRDashboard();
            ivrDashboard = await LoadIvrDashboard(product, startDate, endDate, ChannelNumber);
            return Json(ivrDashboard);
        }
        private async Task<IVRDashboard> LoadIvrDashboard(string product, DateTime startDate, DateTime endDate, string ChannelNumber)
        {
            try
            {
                var ivrDashboard = new IVRDashboard();
                int role = workContext.CurrentUser.RoleId;
                int userId = workContext.CurrentUser.UserId;
                bool isReseller = role == (int)EnumRole.Reseller;

                string start = Helper.GetSqlDateTime(startDate, DateConvertFormat.BeginingOfDay);
                string end = Helper.GetSqlDateTime(endDate, DateConvertFormat.EndOfDay);

                // If Admin, pass 0 to get all campaigns.
                // If Reseller, pass -1 to get all non-admin campaigns.
                // Otherwise, filter by userId.
                var campaigns = await dashboardService.GetAllIVRCampaignsList(end, role == (int)EnumRole.Admin ? 0 : (isReseller ? -1 : userId));

                ivrDashboard.CampaignsList = campaigns != null && campaigns.Any()
                  ? new SelectList(campaigns.Select(c => new
                  {
                      //c.CampaignId,
                      c.ChannelNumber,
                      // c.CampaignName
                      CampaignName = c.CampaignName + "(" + c.ChannelNumber + ")"
                  }), "ChannelNumber", "CampaignName")
                  : new SelectList(Enumerable.Empty<object>(), "Value", "Text");

                string iVRChannel = ChannelNumber.ToString();
                ivrDashboard.dispositionStatistics = await dashboardService.GetIVRDispositionStatistics(start, end, iVRChannel, userId);
                ivrDashboard.ivrCampaignStatistics = await dashboardService.GetIVRCampaignStatistics(start, end, iVRChannel, userId);

                return ivrDashboard;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error in LoadIVRDashboard: " + ex.Message);
                return new IVRDashboard();
            }
        }

        #endregion

        #region Click To Call
        [HttpPost]
        public async Task<IActionResult> LoadctcDashboardData(string product, DateTime startDate, DateTime endDate, int UserId)
        {
            var ivrDashboard = new CTCDashboard();
            ivrDashboard = await LoadctcDashboard(product, startDate, endDate, UserId);
            return Json(ivrDashboard);
        }

        private async Task<CTCDashboard> LoadctcDashboard(string product, DateTime startDate, DateTime endDate, int userId)
        {
            var ivrDashboard = new CTCDashboard();
            try
            {
                EnumUserRoles userRole = (EnumUserRoles)workContext.CurrentUser.RoleId;
                string start = Helper.GetSqlDateTime(startDate, DateConvertFormat.BeginingOfDay);
                string end = Helper.GetSqlDateTime(endDate, DateConvertFormat.EndOfDay);
                var campaigns = await dashboardService.GetAgentDetails(userId);
                ivrDashboard.CampaignsList = campaigns?.Any() == true
                    ? new SelectList(campaigns.Select(c => new { c.UserId, c.UserName, CampaignName = $"{c.UserName} ({c.MobileNumber})" }), "UserId", "CampaignName")
                    : new SelectList(Enumerable.Empty<object>(), "Value", "Text");

                if (userRole == EnumUserRoles.Agent)
                {
                    userId = workContext.CurrentUser.UserId;
                    string mobileNumber = workContext.CurrentUser.MobileNumber;
                    ivrDashboard.dispositionStatistics = await dashboardService.GetAgentCTCDispositionStatistics(start, end, userId, mobileNumber);
                    ivrDashboard.ctcRemarksStatistics = await dashboardService.GetAgentCTCRemarksStatistics(start, end, userId, mobileNumber);
                    ivrDashboard.ctcPendingRemarksStatistics = await dashboardService.GetAgentPendingRemarksFollowUp(start, end, userId, mobileNumber);

                }
                else if(userRole == EnumUserRoles.Admin || userRole == EnumUserRoles.Reseller)
                {
                    ivrDashboard.dispositionStatistics = await dashboardService.GetCTCDispositionStatistics(start, end, userId);
                    ivrDashboard.ctcRemarksStatistics = await dashboardService.GetCTCRemarksStatistics(start, end, userId);
                    ivrDashboard.ctcPendingRemarksStatistics = await dashboardService.GetPendingRemarksFollowUp(start, end, userId);
                }
                else if (userRole == EnumUserRoles.User)
                {
                    userId = workContext.CurrentUser.UserId;
                    ivrDashboard.dispositionStatistics = await dashboardService.GetCTCDispositionStatistics(start, end, userId);
                    ivrDashboard.ctcRemarksStatistics = await dashboardService.GetCTCRemarksStatistics(start, end, userId);
                    ivrDashboard.ctcPendingRemarksStatistics = await dashboardService.GetPendingRemarksFollowUp(start, end, userId);
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in LoadctcDashboard: {ex.Message}");
            }
            return ivrDashboard;
        }
        #endregion

        #region TTS
        [HttpPost]
        public async Task<IActionResult> LoadTTSDashboardData(string product, DateTime startDate, DateTime endDate, int userid)
        {
            var ttsDashboard = new TTSDashboardModel();
            ttsDashboard = await LoadTTSDashboard(product, startDate, endDate, userid);
            return Json(ttsDashboard);
        }
        private async Task<TTSDashboardModel> LoadTTSDashboard(string product, DateTime startDate, DateTime endDate, int userid)
        {
            try
            {
                var ttsDashboard = new TTSDashboardModel();
                int role = workContext.CurrentUser.RoleId;
                int userId = workContext.CurrentUser.UserId;
                string start = Helper.GetSqlDateTime(startDate, DateConvertFormat.BeginingOfDay);
                string end = Helper.GetSqlDateTime(endDate, DateConvertFormat.EndOfDay);

                bool isReseller = role == (int)EnumRole.Reseller;

                var campaigns = await dashboardService.GetAllTTSCampaignsList(start, end, role == (int)EnumRole.Admin ? 0 : userId, isReseller);

                ttsDashboard.CampaignsList = campaigns == null || !campaigns.Any()
                    ? new SelectList(Enumerable.Empty<object>(), "Value", "Text")
                    : new SelectList(campaigns, "UserId", "MobileNumber");

                ttsDashboard.CampaignStatistics = await GetTTSCampaignStatistics(startDate, endDate, userid);

                return ttsDashboard;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error in LoadVoiceDashboard: " + ex.Message);
                return new TTSDashboardModel();
            }
        }
        public async Task<IEnumerable<TTSCampaignStatistics>> GetTTSCampaignStatistics(DateTime startDate, DateTime endDate, int userid)
        {
            int role = workContext.CurrentUser.RoleId;
            IEnumerable<TTSCampaignStatistics> result;
            if (role == (int)EnumRole.Admin)
            {
                result = await dashboardService.GetTTSCampaignStatistics(Helper.GetSqlDateTime(startDate, DateConvertFormat.BeginingOfDay), Helper.GetSqlDateTime(endDate, DateConvertFormat.EndOfDay), userid);
            }
            else if (role == (int)EnumRole.Reseller)
            {
                result = await dashboardService.GetTTSCampaignStatistics(Helper.GetSqlDateTime(startDate, DateConvertFormat.BeginingOfDay), Helper.GetSqlDateTime(endDate, DateConvertFormat.EndOfDay), userid);
            }
            else
            {
                result = await dashboardService.GetTTSCampaignStatistics(Helper.GetSqlDateTime(startDate, DateConvertFormat.BeginingOfDay), Helper.GetSqlDateTime(endDate, DateConvertFormat.EndOfDay), workContext.CurrentUser.UserId);
            }

            return result;
        }
        #endregion


        /// <summary>
        /// Author :  Zeni
        /// It will return Over All Dashboard data.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> OverAllDashboardData()
        {
            TempData["TotalClients"] = usersService.GetAllAsync().Result.Count();
            TempData["TodayRegister"] = usersService.GetTodaysRegisterUserList().Result.Count();
            TempData["SevenDaysRegister"] = usersService.GetSevenDaysRegisterUserList().Result.Count();
            TempData["OnlineClients"] = usersService.GetAllAsync().Result.Count();
            List<SMSDeliveryInfo> list = new List<SMSDeliveryInfo>();
            //DateTime fromdate = DateTime.Today;
            //DateTime todate = DateTime.Today;
            //list = await dashboardService.Get7daysSMSStatics();
            //if (list.Any())
            //{
            //    string jsonOverAllSmsData = JsonConvert.SerializeObject(list);
            //    TempData["jsonOverAllSmsData"] = jsonOverAllSmsData;
            //}
            return PartialView("_OverAllDashboard");
        }

   

        /// <summary>
        /// Author :  Zeni
        /// It will return Gateway Dashboard data Day Wise
        /// </summary>

        [HttpPost]
        public async Task<string> SMSGatewayDataByDayPeriod(string timePeriod, List<int> gatewayIds)
        {
            DateTime fromdate, todate;

            (fromdate, todate) = timePeriod switch
            {
                "Today" => (DateTime.Today, DateTime.Today),
                "Yesterday" => (DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-1)),
                "5Days" => (DateTime.Today.AddDays(-4), DateTime.Today),
                "7Days" => (DateTime.Today.AddDays(-6), DateTime.Today),
                _ => throw new ArgumentException("Invalid time period"),
            };

            var gatewayList = await dashboardService.GetGatewaySummary(fromdate, todate, gatewayIds);
            string jsonGatewayData = JsonConvert.SerializeObject(gatewayList);
            return jsonGatewayData;
        }


        /// <summary>
        /// Author :  Zeni
        /// It will return Sms User Dashboard data Day Wise
        /// </summary>
        /// 
        public async Task<string> SMSUserDataByDayPeriod(string timePeriod)
        {
            try
            {
                List<UserSubmissionInfo> userList = new List<UserSubmissionInfo>();
                DateTime fromdate, todate;
                (fromdate, todate) = timePeriod switch
                {
                    "Today" => (DateTime.Today, DateTime.Today),
                    "Yesterday" => (DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-1)),
                    "5Days" => (DateTime.Today.AddDays(-4), DateTime.Today),
                    "7Days" => (DateTime.Today.AddDays(-6), DateTime.Today),
                    _ => throw new ArgumentException("Invalid time period"),
                };
                userList = await dashboardService.GetUserSubmissionSummary(fromdate, todate);
                string jsonUserData = JsonConvert.SerializeObject(userList);
                return jsonUserData;
            }
            catch (Exception ex)
            {
                // Handle exceptions
                return ex.Message;
            }
        }
        /// <summary>
        /// Author :  Zeni
        /// It will return SMS Dashboard data Day Wise
        /// </summary>

        public async Task<string> SMSDataByDayPeriod(string timePeriod)
        {
            try
            {
                SMSGraphVM vm = new SMSGraphVM();
                List<SMSDeliveryInfo> list = new List<SMSDeliveryInfo>();
                DateTime fromdate, todate;
                (fromdate, todate) = timePeriod switch
                {
                    "Today" => (DateTime.Today, DateTime.Today),
                    "Yesterday" => (DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-1)),
                    "5Days" => (DateTime.Today.AddDays(-4), DateTime.Today),
                    "7Days" => (DateTime.Today.AddDays(-6), DateTime.Today),
                    _ => throw new ArgumentException("Invalid time period"),
                };
                //list = await dashboardService.Get7daysSMSStatics();
                var deliveredCount = list.Where(x => x.DeliveryStatus.ToLower() == "delivered").Select(x => x.StatusCount).FirstOrDefault();
                var totalSentCount = list.Select(x => x.StatusCount).Sum();
                vm.DeliveryStatus = list;
                vm.TotalDeliverd = deliveredCount;
                vm.TotalSent = totalSentCount;
                string jsonSmsData = JsonConvert.SerializeObject(vm);
                return jsonSmsData;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        /// <summary>
        /// Author :  Zeni
        /// It will return SMS Dashboard data when tab change from overll to sms
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SMSDashboardData(List<int> gatewayIds)
        {
            DateTime fromdate = DateTime.Today;
            DateTime todate = DateTime.Today;

            // Fetch Data
            //List<SMSDeliveryInfo> list = await dashboardService.Get7daysSMSStatics();
            List<GatewayInfo> gatewayList = await dashboardService.GetGatewaySummary(fromdate, todate, gatewayIds);
            List<UserSubmissionInfo> userList = await dashboardService.GetUserSubmissionSummary(fromdate, todate);

            // Summary Stats
            //var deliveredCount = list.FirstOrDefault(x => x.DeliveryStatus.ToLower() == "delivered")?.StatusCount ?? 0;
            //var totalSentCount = list.Sum(x => x.StatusCount);

            //// TempData for Charts/Tables
            //TempData["DeliveredCount"] = deliveredCount;
            //TempData["TotalSentCount"] = totalSentCount;
            //TempData["jsonData"] = JsonConvert.SerializeObject(list);
            TempData["jsonGatawayData"] = JsonConvert.SerializeObject(gatewayList);
            TempData["jsonUserData"] = JsonConvert.SerializeObject(userList);

            return PartialView("_SMSDashboard");
        }

        /// <summary>
        /// Author :  Aamin
        /// It will return last 7 days sms data for dashboard 
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Get7DaysSMSDashboardData()
        {
            var user = workContext.CurrentUser;
            var list = await dashboardService.Get7daysSMSStatics(user.UserId, user.RoleId);
            var deliveredCount = list.FirstOrDefault(x => x.DeliveryStatus.ToLower() == "delivered")?.StatusCount ?? 0;
            var totalSentCount = list.Sum(x => x.StatusCount);

            return Json(new
            {
                deliveredCount,
                totalSentCount,
                smsList = list
            });

        }


        [HttpGet]
        public async Task<IActionResult> GetGatewayList()
        {
            var gateways = await smppGatewayService.GetAllAsync();

            var result = gateways
                .Select(g => new
                {
                    GatewayId = g.GatewayId,
                    GatewayName = g.GatewayName
                })
                .Distinct()
                .ToList();

            return Json(result);
        }


        #region RCS
        [HttpGet]
        public async Task<IActionResult> Get7DaysRcsDashboardData()
        {
            int userId = workContext.CurrentUser.UserId;

            // Get the last 7 days' data
            var list = await dashboardService.Get7daysRCSStatics(userId);

            // Get today's date in the same format used by your data (assumed DateTime.Date)
            var today = DateTime.Today;

            // Filter the list for today's data
            var todayList = list.Where(x => x.ReceivedDate.Date == today).ToList();

            // Now calculate today's counts
            var deliveredCount = todayList.FirstOrDefault(x => x.DeliveryStatus.ToLower() == "delivered")?.StatusCount ?? 0;
            var readCount = todayList.FirstOrDefault(x => x.DeliveryStatus.ToLower() == "read")?.StatusCount ?? 0;
            var totalSentCount = todayList.Sum(x => x.StatusCount);

            return Json(new
            {
                deliveredCount,
                totalSentCount,
                readCount,
                rcsList = list  // still return full 7-day list
            });
        }

        //public async Task<IActionResult> Get7DaysRcsDashboardData()
        //{
        //    int userId = workContext.CurrentUser.UserId;

        //    // Pass the current user's ID to the service method
        //    var list = await dashboardService.Get7daysRCSStatics(userId);

        //    var deliveredCount = list.FirstOrDefault(x => x.DeliveryStatus.ToLower() == "delivered")?.StatusCount ?? 0;
        //    var readCount = list.FirstOrDefault(x => x.DeliveryStatus.ToLower() == "read")?.StatusCount ?? 0;
        //    var totalSentCount = list.Sum(x => x.StatusCount);

        //    return Json(new
        //    {
        //        deliveredCount,
        //        totalSentCount,
        //        readCount,
        //        rcsList = list
        //    });
        //}
        #endregion
    }
}
