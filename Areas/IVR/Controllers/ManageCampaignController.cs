using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.NotificationService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Text.RegularExpressions;
using System.Web;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace OmniApp.UI.Areas.IVR.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("IVR")]
    [Route("[area]/[controller]/[action]")]
    public class ManageCampaignController(IUsersService usersService, IIVRCampaignService iVRCampaignService, IWorkContext workContext, IPRINumbersService pRINumbersService, IEmailNotificationService emailNotificationService, IWebHostEnvironment webHostEnvironment) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from View ViewBalanceDetail and Bind in MVC Gridview
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="channelNumber"></param>
        /// <param name="campaignName"></param>
        /// <param name="mobileNumber"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return BalanceDetails List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> BalanceDetailsList(string userName = "", string channelNumber = "", string campaignName = "", string mobileNumber = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(userName))
                searchKeyValue.Add("UserName", userName);
            if (!string.IsNullOrEmpty(channelNumber))
                searchKeyValue.Add("ChannelNumber", channelNumber);
            if (!string.IsNullOrEmpty(campaignName))
                searchKeyValue.Add("CampaignName", campaignName); 
            if (!string.IsNullOrEmpty(mobileNumber))
                searchKeyValue.Add("MobileNumber", mobileNumber);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await iVRCampaignService.GetBalanceDetailsForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_BalanceDetailGrid", result.Data);
            }
            return PartialView("_BalanceDetailGrid", result.Data);
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get ExpiryCampaign Detail from View ViewBalanceDetail by CampaignName
        /// </summary>
        /// <param name="name"></param>       
        /// <returns>Return ExpiryCampaign details</returns>
        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> GetExpiryCampaignDetail(string name)
        {
            try
            {
                var campaignData = await iVRCampaignService.GetExpiryCampaignByName(name);

                if (campaignData != null && campaignData.Any())
                {
                    var campaign = campaignData.First();
                    var campaignDetails = new IVRCampaigns
                    {
                        CampaignId = campaign.CampaignId,
                        CampaignName = campaign.CampaignName,
                        //ChannelAllowed = campaign.ChannelAllowed,
                        PriNumberId = campaign.PriNumberId,
                       // ChannelUsed = campaign.ChannelUsed,
                       // EndDate = campaign.EndDate,
                       // StartDate = campaign.StartDate,
                        Status = campaign.Status,
                        UserId = campaign.UserId,
                    };
                    var username = await usersService.GetUserNameByUserId(campaign.UserId);
                    ViewBag.Username = username;
                    ViewBag.Status = campaign.Status;
                    return PartialView("_CampaignDetail", campaignDetails);
                }
                else
                {
                    TempData["ErrorMSG"] = "Campaign not found!";
                    return Json(new { success = false });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMSG"] = ex.Message;
                return Json(new { success = false });
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get ExpiryCampaigns List from View ViewBalanceDetail by days
        /// </summary>
        /// <param name="days"></param>       
        /// <returns>Return ExpiryCampaigns List</returns>
        [HttpPost]
        public async Task<IActionResult> GetExpiryCampaigns(int days)
        {
            DateTime currentDate = DateTime.Now;
            DateTime expiryDate = currentDate.AddDays(+days);
            //string currentDateString = currentDate.ToString("yyyy-MM-dd HH:mm:ss");
            //string expiryDateString = expiryDate.ToString("yyyy-MM-dd HH:mm:ss");

            string whereCondition = "EndDate <= @expiryDate AND EndDate >= @currentDate";
            // var expiryCampaignList = await iVRCDRReportService.GetExpiryList(whereCondition, new { expiryDate = expiryDateString, currentDate = currentDateString });
            var expiryCampaignList = await iVRCampaignService.GetExpiryList(whereCondition, new { expiryDate, currentDate });

            return PartialView("_IndexGrid", expiryCampaignList.AsQueryable());
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get BeforeExpiryCampaigns List from View ViewBalanceDetail by days
        /// </summary>
        /// <param name="days"></param>       
        /// <returns>Return BeforeExpiryCampaigns List</returns>
        [HttpPost]
        public async Task<IActionResult> GetBeforeExpiryCampaigns(int days)
        {
            var currentDate = DateTime.Now;
            var beforeExpiryDate = currentDate.AddDays(-days);
            //    string currentDateString = currentDate.ToString("yyyy-MM-dd HH:mm:ss");
            //    string expiryDateString = beforeExpiryDate.ToString("yyyy-MM-dd HH:mm:ss");

            var whereCondition = "EndDate >= @beforeExpiryDate AND EndDate <= @currentDate";
            //var beforeCampaignList = await iVRCDRReportService.GetExpiryList(whereCondition, new { beforeExpiryDate = expiryDateString, currentDate = currentDateString });
            var beforeCampaignList = await iVRCampaignService.GetExpiryList(whereCondition, new { beforeExpiryDate, currentDate });

            return PartialView("_IndexGrid", beforeCampaignList.AsQueryable());
        }

        /// <summary>
        /// Author :  Mayuri
        /// It will start the ExpireCampaign again by campaignId
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> EnableStatus(int campaignId)
        {
            try
            {
                var campaignData = await iVRCampaignService.GetByIdAsync(campaignId);
                if (campaignData != null)
                {
                    campaignData.Status = (int)EnumVoiceCampaignStatus.Running;
                    await iVRCampaignService.SaveChanges(campaignData.Status, campaignId);
                    int priNumberId = campaignData.PriNumberId;

                    var numberInfo = await pRINumbersService.GetByIdAsync(priNumberId);
                    if (numberInfo != null)
                    {
                        numberInfo.Status = (int)EnumNumberStatus.InUse;
                        await pRINumbersService.UpdateAsync(numberInfo);
                    }
                    TempData["SuccessMsg"] = "Campaign status updated SuccessFully !!";
                    return PartialView("_CampaignDetail");
                }
                else
                {
                    TempData["ErrorMsg"] = "Campaign not found!..";
                    return PartialView("_CampaignDetail");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
                return Redirect("Index");

            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// It will stop the Runnng ExpireCampaign by campaignId
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DisableStatus(int campaignId)
        {
            try
            {
                var campaignData = await iVRCampaignService.GetByIdAsync(campaignId);
                if (campaignData != null)
                {
                    campaignData.Status = (int)EnumVoiceCampaignStatus.Stopped;
                    await iVRCampaignService.SaveChanges(campaignData.Status, campaignId);
                    int prinumberId = campaignData.PriNumberId;

                    var number = await pRINumbersService.GetByIdAsync(prinumberId);
                    if (number != null)
                    {
                        number.Status = (int)EnumNumberStatus.Free;
                        await pRINumbersService.UpdateAsync(number);
                    }
                    TempData["SuccessMsg"] = "Campaign status updated SuccessFully !!";
                    return PartialView("_CampaignDetail");
                }
                else
                {
                    TempData["ErrorMsg"] = "Campaign not found!..";
                    return PartialView("_CampaignDetail");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
                return Redirect("Index");
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// It will Delete the ExpireCampaign by campaignId
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<string> DeleteIVRCampaign(int campaignId)
        {
            string message = string.Empty;
            try
            {
                var result = await iVRCampaignService.DeleteCampaign(campaignId);
                if (result != 0)
                {
                    TempData["SuccessMsg"] = "Campaign Deleted Successfully !!";
                }
                else
                {
                    TempData["ErrorMsg"] = "An error occurred while deleting Campaign!";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
            }
            return message;
        }

        //public async ActionResult SentMail(int UserId, string ChannelNumber, DateTime EndDate)
        //{
        //    Users userDetails = await usersService.GetUserEmailIdAndName(UserId);
        //    int getday;
        //    getday = 10;              
        //    DateTime currentDate = DateTime.Now;
        //    DateTime expiryDate = currentDate.AddDays(+getday);
        //    //int userId = UserId;
        //    string whereCondition = "EndDate <= @expiryDate AND EndDate >= @currentDate && UserId == UserId ";

        //    var campaignList = iVRCDRReportService.GetExpiryListById(whereCondition, new { expiryDate, currentDate, UserId });
        //    //ViewBalanceDetail campaigns = campaignList;

        //    using (EmailNotificationController objEmailNotificationController = new EmailNotificationController())
        //    {
        //        string body = string.Empty;
        //        body = Utility.ReadFileContent(HttpContext.Current.Server.MapPath(ConstantValue.ConfigureNumberPath));
        //        body = Regex.Replace(body, "{UserName}", userDetails.UserName.ToString(), RegexOptions.IgnoreCase);
        //        body = Regex.Replace(body, "{Number}", ChannelNumber.ToString(), RegexOptions.IgnoreCase);
        //        body = Regex.Replace(body, "{EndDate}", EndDate.ToString(), RegexOptions.IgnoreCase);
        //        body = Regex.Replace(body, "{SupportEmail}", "support@ivrlive.in", RegexOptions.IgnoreCase);
        //        body = Regex.Replace(body, "{CompanyName}", "Smart Technology", RegexOptions.IgnoreCase);
        //        objEmailNotificationController.SendMail(ConfigurationProperties.SMTPUsername, userDetails.EmailId, "info@smppsmshub.in", "Reminder for IVR Service Renewal", body);
        //    }
        //    TempData["SuccessMSG"] = "Mail Sent Successfully!!";
        //    return Json(new { success = true });

        //}

        [HttpPost]
        public async Task<ActionResult> SentMail(int userId, string channelNumber, DateTime endDate)
        {
            Users userDetails = await usersService.GetUserEmailIdAndName(userId);

            //int getday = 10;
            //DateTime currentDate = DateTime.Now;
            //DateTime expiryDate = currentDate.AddDays(getday);
            //string whereCondition = "EndDate <= @expiryDate AND EndDate >= @currentDate AND UserId = @UserId";
            //var campaignList = await iVRCDRReportService.GetExpiryListById(whereCondition, new { expiryDate, currentDate, userId });

            string templatePath = Path.Combine(ConstantValue.ConfigureNumberPath);
            string body = Utility.ReadFileContent(templatePath);
            body = Regex.Replace(body, "{UserName}", userDetails.UserName, RegexOptions.IgnoreCase);
            body = Regex.Replace(body, "{Number}", channelNumber, RegexOptions.IgnoreCase);
            body = Regex.Replace(body, "{EndDate}", endDate.ToString(), RegexOptions.IgnoreCase);
            body = Regex.Replace(body, "{SupportEmail}", "support@ivrlive.in", RegexOptions.IgnoreCase);
            body = Regex.Replace(body, "{CompanyName}", "Smart Technology", RegexOptions.IgnoreCase);

            var ResellerInfo = await iVRCampaignService.GetResellerInfo(userId);
            emailNotificationService.SendMail(
                ResellerInfo,
                ResellerInfo.SmtpUserName,
                userDetails.EmailId,
                "info@smppsmshub.in",
                "Reminder for IVR Service Renewal",
                body
            );

            TempData["SuccessMSG"] = "Mail Sent Successfully!!";
            return Json(new { success = true });
        }

    }
}

