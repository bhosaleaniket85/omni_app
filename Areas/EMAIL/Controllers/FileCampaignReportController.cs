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
using OmniApp.Services.RepoServices;
using OmniApp.Domain.SmsModels;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Akka.IO;
using OmniApp.Domain.UserModels;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class FileCampaignReportController(IWorkContext workContext ,IFileCampaignReportService fileCampaignReportService, IExportService<messageoutfileModel> exportService) : BaseController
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
        public async Task<IActionResult> FileCampaignList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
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
                DataSourceResult result = await fileCampaignReportService.GetListForGrid(request);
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

        #region Get campaignStatus 
        /// <summary>
        /// Author :  Rahul
        /// This Method to get Data in json form and return in that format
        /// </summary>
        /// <param name="SmsCampaignId"></param>
        /// <returns>Return DeliveryList List</returns>
        [HttpGet]
        public string CampaignStatCountByCampaignId(int SmsCampaignId)
        {
            var list = fileCampaignReportService.GetCampaignStatCountByCampaignId(SmsCampaignId);
            var jsonSelectListItem = JsonConvert.SerializeObject(list);
            return jsonSelectListItem;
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
                List<messageoutfile> campaignListByCampaignId = (List<messageoutfile>)await fileCampaignReportService.GetAllCampaignByCampaignId(smsCampaignId);

                var list = campaignListByCampaignId.Select(c => new messageoutfileModel
                {
                    UniqueId = c.UniqueId,
                    SenderId = c.SenderId,
                    Number = c.Number,
                    Message = c.Message,
                    Priority = c.Priority,
                    RouteId = c.RouteId,
                    SentDate = c.SentDate,
                    SmsCampaignId = smsCampaignId,
                    SmsCost = c.SmsCost,
                    SmsType = Enum.GetName(typeof(EnumChannelType), c.SmsType),
                    DeliveryDate = c.DeliveryDate,
                    Interface = Enum.GetName(typeof(EnumInterfaceType), c.Interface),
                    UDH = c.UDH,
                    MaskId = c.MaskId,
                    UserId = c.UserId,
                    DeliveryStatus = c.DeliveryStatus,
                    DataCoding = c.DataCoding == "0" ? "Normal" : "Unicode",
                    ErrorCode= c.ErrorCode,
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
                        var fileName = $"FileCampaign_{smsCampaignId}_Report{i + 1}.CSV";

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

                        return File(memoryStream.ToArray(), "application/zip", $"FileCampaign_{smsCampaignId}_Report.zip");
                    }
                }
                else
                {
                    ErrorNotification("No data found.", true);
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                // Handle other exceptions
                ErrorNotification("An error occurred while exporting the CSV file.", true);
                return RedirectToAction(nameof(Index));
            }
        }
        #endregion download Csv Report
    }
}
