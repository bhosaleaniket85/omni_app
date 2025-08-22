using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.ExportService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using System.IO.Compression;
using OmniApp.Data.Services;
using Newtonsoft.Json;
using System.Text;
using OmniApp.Core.Utilities;
using System.Linq.Dynamic.Core;
using System.Globalization;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class TinyCampaignReportController(IWorkContext workContext, IArchiveService archiveService, ISmsDeliveryService smsDeliveryService, ITinyCampaignReportService tinyCampaignReportService, IUsersService usersService,IExportService<ViewCampaignModel> exportService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        #region Grid Data
        /// <summary>
        /// Author :  Rahul
        /// This Method Get List Using Default grid list method from FileCampaignList Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return List List</returns>
        [HttpGet]
        public async Task<IActionResult> TinyCampaignList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            var user = workContext.CurrentUser;
            var campaignName = HttpContext.Request.Query["CampaignName"].ToString();
            var senderId = HttpContext.Request.Query["SenderId"].ToString();
            var creditUsed = HttpContext.Request.Query["CreditUsed"].ToString();

            // Store the campaignName value sent to the searchkeyvalue
                HttpContext.Session.SetString("campaignName", campaignName);
                HttpContext.Session.SetString("senderId", senderId);
            HttpContext.Session.SetString("creditUsed", creditUsed);
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (user != null)
            {
                TempData["CampaignName"] = campaignName;
                TempData["SenderId"] = senderId;
                TempData["CreditUsed"] = creditUsed;
                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                if (!string.IsNullOrEmpty(campaignName))
                {
                    searchKeyValue.Add("CampaignName", campaignName);
                }
                if (!string.IsNullOrEmpty(senderId))
                {
                    searchKeyValue.Add("SenderId", senderId);
                }
                if (!string.IsNullOrEmpty(creditUsed))
                {
                    searchKeyValue.Add("CreditUsed", creditUsed);
                }
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = (rows ?? 10),
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue,
                };
                DataSourceResult result = await tinyCampaignReportService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                return PartialView("_IndexGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("_IndexGrid");
            }
        }
        #endregion


        #region Get campaignStats 
        /// <summary>
        /// Author :  Rahul
        /// This Method to get Data in json form and return in that format
        /// </summary>
        /// <param name="SmsCampaignId"></param>
        /// <param name="fromDateSql"></param>
        /// <param name="toDateSql"></param>
        /// <returns>Return DeliveryList List</returns>
        [HttpGet]
        public async Task<string> CampaignStatCountByCampaignId(int SmsCampaignId, string fromDateSql, string toDateSql)
        {
            int userId = workContext.CurrentUser.RoleId;
            var jsonResult = await tinyCampaignReportService.GetCampaignStatCountByCampaignId(SmsCampaignId, fromDateSql, toDateSql, userId);
            return jsonResult;
        }

        #endregion

        #region Csv Report 
        /// <summary>
        /// 
        /// </summary>
        /// <param name="smsCampaignId">Download Report on the basis of smsCampaignId</param>
        /// <param name="Fromdate"></param>
        /// <param name="Todate"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportCSV(int smsCampaignId, string fromDateSql, string toDateSql)
        {
            try
            {
                int userId = workContext.CurrentUser.RoleId;
                if (!DateTime.TryParse(fromDateSql, out DateTime fromDate) || !DateTime.TryParse(toDateSql, out DateTime toDate))
                {
                    return BadRequest("Invalid date format.");
                }

                if (fromDate.Month != toDate.Month || fromDate.Year != toDate.Year)
                {
                    return BadRequest("To Date must be in the same month and year as From Date.");
                }

                var searchKeyValue = new Dictionary<string, string>
        {
            { "DateBetween", $"{fromDate}|{toDate}" }
        };
                var whereFilter = new List<DataSourceFilter>
        {
            new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId.ToString() }
        };
                var request = new DataSourceRequest
                {
                    Page = 1,
                    Rows = int.MaxValue, // Fetch all rows for export
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue
                };
                var result = await tinyCampaignReportService.GetListForGridDeliveryInfo(request, smsCampaignId, fromDateSql, toDateSql, userId);
                if (result == null || result.Data == null || !result.Data.Any())
                {
                    return BadRequest("No data found.");
                }

                var csvContent = new StringBuilder();
                csvContent.AppendLine("UniqueId, ReceivedDate,Number,DeliveryDate,SenderId,DeliveryStatus,SmsCost,MessageId,SmsType,MaskId,Interface,DataCoding,ErrorCode,Message,DLTTemplateID,DLTSenderId");
                foreach (var item in result.Data.Cast<SmsSentBox>())
                {
                    var interfaceType = Enum.IsDefined(typeof(EnumInterfaceType), item.Interface)
                        ? (EnumInterfaceType)item.Interface
                        : EnumInterfaceType.None;
                    var smsType = Enum.IsDefined(typeof(SmsSenderIdType), item.SmsType)
                 ? (SmsSenderIdType)item.SmsType
                 : SmsSenderIdType.Promotional;
                    csvContent.AppendLine($"{item.UniqueId},{item.ReceivedDate},{item.Number},{item.DeliveryDate},{item.SenderId},{item.DeliveryStatus},{item.SmsCost},{item.MessageId},{smsType},{item.MaskId},{interfaceType},{item.ErrorCode},{item.Message},{item.DLTTemplateID},{item.DLTEntityID}");
                }

                byte[] csvBytes = Encoding.UTF8.GetBytes(csvContent.ToString());
                using (var memoryStream = new MemoryStream())
                {
                    using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                    {
                        var fileName = $"TinyCampaign_{smsCampaignId}Report.csv";
                        var zipEntry = archive.CreateEntry(fileName, CompressionLevel.Fastest);

                        using (var zipStream = zipEntry.Open())
                        {
                            zipStream.Write(csvBytes, 0, csvBytes.Length);
                        }
                    }
                    // Set the position back to the beginning of the stream for reading
                    memoryStream.Seek(0, SeekOrigin.Begin);
                    return File(memoryStream.ToArray(), "application/zip", "TinyCampaignReport.zip");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error exporting CSV file: {ex.Message}");
                return StatusCode(500, $"An error occurred while exporting CSV file: {ex.Message}");
            }
        }

        #endregion download Csv Report

        #region Tiny Stats
        /// <summary>
        /// Author ;Rahul
        /// </summary>
        /// <param name="CampaignId"></param>
        /// <returns> Json data</returns>
        [HttpGet]
        public async Task<ActionResult> TinyCampaignStats(int CampaignId)
        {
            int userId = workContext.CurrentUser.RoleId;
            var result = await tinyCampaignReportService.GetStatsForCampaign(CampaignId,userId);
            return Json(result);
        }



        #endregion
    }
}
