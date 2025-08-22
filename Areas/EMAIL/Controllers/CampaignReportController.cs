using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.ExportService;
using OmniApp.Services.RepoInterfaces;
using System.IO.Compression;
using OmniApp.UI.Controllers;
using OmniApp.Domain.SmsModels;

namespace OmniApp.UI.Areas.EMAIL.Controllers
{
    [Authorize]
    [Area("EMAIL")]
    [Route("[area]/[controller]/[action]")]
    public class CampaignReportController(IWorkContext workContext, IDbService dbService, ISmsCampaignService smsCampaignService, ISmsDeliveryService smsDeliveryService, DataCryptography dataCryptography, IExportService<SentBoxModel> exportService) : BaseController
    {
        #region Public Methods
        /// <summary>
        /// Author :  Rahul
        /// To create View for this Action result 
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Author :  Rahul
        /// This Method to get Data in json form and return in that format
        /// </summary>
        /// <param name="SmsCampaignId"></param>
        /// <returns>Return DeliveryList List</returns>
        [HttpGet]
        public string CampaignStatCountByCampaignId(int SmsCampaignId)
        {
            var list = smsDeliveryService.GetCampaignStatCountByCampaignId(SmsCampaignId);
            var jsonSelectListItem = JsonConvert.SerializeObject(list);
            return jsonSelectListItem;
        }

        /// <summary>
        /// Author :  Rahul
        /// To create View for this Action result 
        /// </summary>
        /// <returns></returns>
        public IActionResult OnClickDeliveryReport(string smsCampaignId)
        {
            try
            {
                string encryptedId = dataCryptography.Encrypt(smsCampaignId);
                // Redirect to the DeliveryReport/Index with the encrypted ID as a parameter
                return RedirectToAction("Index", "DeliveryReport", new { smsCampaignId = encryptedId });
            }
            catch (Exception ex)
            {
                // Handle encryption error, log the exception, or perform appropriate actions
                // For example: return an error view or redirect to a generic error page
                return RedirectToAction("Error", "Home");
            }
        }
        #endregion

        #region Grid Data
        /// <summary>
        /// Author :  Rahul
        /// This Method Get List Using Default grid list method from CampaignList Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return DeliveryList List</returns>
        [HttpGet]
        public async Task<IActionResult> CampaignList(int page = 1, int? rows = null,  string startDate = "", string endDate = "")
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
                    Page = page ,
                    Rows = (rows ?? 10),
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue,
                };
                DataSourceResult result = await smsCampaignService.GetListForGrid(request);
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

        #region Csv Report 
        /// <summary>
        /// 
        /// </summary>
        /// <param name="smsCampaignId">Download Report on the basis of smsCampaignId</param>
        /// <param name="Fromdate"></param>
        /// <param name="Todate"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportCsv(int smsCampaignId)
        {
            try
            {
                List<SmsSentBox> campaignListByCampaignId =(List<SmsSentBox>) await smsDeliveryService.GetAllCampaignByCampaignId(smsCampaignId);

                var list = campaignListByCampaignId.Select(c => new SentBoxModel
                {
                    ReceivedDate = c.ReceivedDate,
                    SenderId = c.SenderId,
                    Number = c.Number,
                    DeliveryStatus = c.DeliveryStatus,
                    SmsType = Enum.GetName(typeof(EnumChannelType), c.SmsType),
                    DeliveryDate = c.DeliveryDate,
                    Interface = Enum.GetName(typeof(EnumInterfaceType), c.Interface),
                    MaskId = c.MaskId,
                    DataCoding = c.DataCoding == "0" ? "Normal" : "Unicode",
                    Circle = c.Circle,
                    Message = c.Message,
                }).ToList();

                if (list != null && list.Any())
                {
                    var fileList = new List<byte[]>();
                    var fileNames = new List<string>();

                    int batchSize = 100000; //total data in one file
                    int fileCount = (list.Count + batchSize - 1) / batchSize; // Calculate the number of files 

                    for (int i = 0; i < fileCount; i++)
                    {
                        var batchList = list.Skip(i * batchSize).Take(batchSize).ToList();
                        var fileName = $"SmsCampaign_{smsCampaignId}_Report{i + 1}.CSV";

                        var fileBytes = exportService.ExportToCsv(batchList);
                        fileList.Add(fileBytes);
                        fileNames.Add(fileName);
                    }

                    using (var memoryStream = new MemoryStream())
                    {
                        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                        {
                            for (int i = 0; i < fileList.Count; i++)
                            {
                                var zipEntry = archive.CreateEntry(fileNames[i], CompressionLevel.Fastest);
                                using (var zipStream = zipEntry.Open())
                                {
                                    zipStream.Write(fileList[i], 0, fileList[i].Length);
                                }
                            }
                        }

                        return File(memoryStream.ToArray(), "application/zip", $"SmsCampaign_{smsCampaignId}_Report.zip");
                    }
                }
                else
                {
                    return Json(new { success = false, message = "No data found." });
                }
            }
            catch (Exception ex)
            {
                // Handle other exceptions
                return Json(new { success = false, message = "An error occurred while exporting the CSV file." });
            }
        }
        #endregion download Csv Report
    }
}
