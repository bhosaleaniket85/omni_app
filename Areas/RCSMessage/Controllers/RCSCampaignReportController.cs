using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.RCSModels;
using OmniApp.Services.ExportService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using System.IO.Compression;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class RCSCampaignReportController(IWorkContext workContext, IDbService dbService, IRCSDeliveryReportService rcsDeliveryReportService,IRCSCampaignReportService rcsCampaignreportService, DataCryptography dataCryptography, IExportService<ViewSentBoxModel> exportService) : BaseController
    {
        #region Public Methods
        /// <summary>
        /// Author :  Kinjal
        /// To create View for this Action result 
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            if (Request.Headers["X-Requested-With"] == "RCSDailyCampaignXMLHttpRequest")
            {
                // Return partial view for AJAX requests (without layout)
                ViewData["Layout"] = null;
                return View();
            }
            return View();
        }
        #endregion

        #region Grid Data
        /// <summary>
        /// Author :  Kinjal
        /// This Method Get List Using Default grid list method from CampaignList Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return DeliveryList List</returns>


        [HttpGet]
        public async Task<IActionResult> CampaignList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            var user = workContext.CurrentUser;
            var campaignName = HttpContext.Request.Query["CampaignName"].ToString();
            var templateId = HttpContext.Request.Query["TemplateName"].ToString();
            var messageType = HttpContext.Request.Query["RCSMessageType"].ToString();
            var rcsinterface = HttpContext.Request.Query["Interface"].ToString();

            // 🟢 Set default startDate and endDate if not provided
            if (string.IsNullOrEmpty(startDate) || string.IsNullOrEmpty(endDate))
            {
                var today = DateTime.Today;
                startDate = today.ToString("yyyy-MM-dd");
                endDate = today.ToString("yyyy-MM-dd");
            }

            // Store the campaignName value sent to the searchkeyvalue
            HttpContext.Session.SetString("CampaignName", campaignName);
            HttpContext.Session.SetString("TemplateName", templateId);
            HttpContext.Session.SetString("RCSMessageType", messageType);
            HttpContext.Session.SetString("Interface", rcsinterface);

            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (user != null)
            {
                TempData["CampaignName"] = campaignName;
                TempData["TemplateName"] = templateId;
                TempData["RCSMessageType"] = messageType;
                TempData["Interface"] = rcsinterface;

                // ✅ Always add the default or provided date range to filter
                searchKeyValue.Add("DateBetween", startDate + "|" + endDate);

                if (!string.IsNullOrEmpty(campaignName))
                {
                    searchKeyValue.Add("CampaignName", campaignName);
                }
                if (!string.IsNullOrEmpty(templateId))
                {
                    searchKeyValue.Add("TemplateName", templateId);
                }
                if (!string.IsNullOrEmpty(messageType))
                {
                    searchKeyValue.Add("RCSMessageType", messageType);
                }
                if (!string.IsNullOrEmpty(rcsinterface))
                {
                    searchKeyValue.Add("Interface", rcsinterface);
                }

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                    new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };

                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };

                DataSourceResult result = await rcsCampaignreportService.GetListForGrid(request);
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

        #region Methods
        public IActionResult OnClickDeliveryReport(string rcsCampaignId)
        {
            try
            {
                string encryptedId = dataCryptography.Encrypt(rcsCampaignId);
                // Redirect to the DeliveryReport/Index with the encrypted ID as a parameter
                return RedirectToAction("Index", "RCSDeliveryReport", new { rcsCampaignId = encryptedId });
            }
            catch (Exception ex)
            {
             
                return RedirectToAction("Error", "Home");
            }
        }

        [HttpGet]
        public string CampaignStatCountByCampaignId(int rcsCampaignId)
        {
            var list = rcsCampaignreportService.GetCampaignStatCountByCampaignId(rcsCampaignId);
            var jsonSelectListItem = JsonConvert.SerializeObject(list);
            return jsonSelectListItem;
        }
        #endregion

        #region Csv Report 
        /// <summary>
        /// 
        /// </summary>
        /// <param name="RCSCampaignId">Download Report on the basis of RCSCampaignId</param>
        /// <param name="Fromdate"></param>
        /// <param name="Todate"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportCsv(int rcsCampaignId)
        {
            try
            {
                List<RCSSentBox> campaignListByCampaignId = (List<RCSSentBox>)await rcsCampaignreportService.GetAllCampaignByCampaignId(rcsCampaignId);

                var list = campaignListByCampaignId.Select(c => new ViewSentBoxModel
                {
                    RCSCampaignId = c.RCSCampaignId,
                    ReceivedDate = c.ReceivedDate,
                    TemplateName = c.TemplateName,
                    MaskId = c.MaskId,
                    Number = c.Number,
                    DeliveryStatus = c.DeliveryStatus,
                    MessageType = c.MessageType,
                    Cost = c.Cost,
                    DeliveryDate = c.DeliveryDate,
                    ScheduledDate = c.ScheduledDate,
                    ReadDate = c.ReadDate,
                    IsFallback = c.IsFallback,
                    FallbackTo = c.FallbackTo,
                    SentDate = c.SentDate,
                    InterfaceName = Enum.GetName(typeof(EnumInterfaceType), c.Interface),
                    MessagePayload = c.MessagePayload,
                }).ToList();

                if (list == null || !list.Any())
                {
                    return Json(new { success = false, message = "No data found." });
                }

                var fileList = new List<byte[]>();
                var fileNames = new List<string>();
                int batchSize = 100000;
                int fileCount = (list.Count + batchSize - 1) / batchSize;

                for (int i = 0; i < fileCount; i++)
                {
                    var batchList = list.Skip(i * batchSize).Take(batchSize).ToList();
                    var fileName = $"RCSCampaign_{rcsCampaignId}_Report{i + 1}.CSV";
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

                    return File(memoryStream.ToArray(), "application/zip", $"RCSCampaign_{rcsCampaignId}_Report.zip");
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while exporting the CSV file." });
            }
        }

        #endregion download Csv Report

        #region download Delivery Report
        //[HttpGet]
        //public async Task<IActionResult> ExportReport(int rcsCampaignId, string Fromdate, string Todate)
        //{
        //    try
        //    {
        //        int userId = workContext.CurrentUser?.UserId ?? 0;
        //        List<RCSSentBox> RCSCampaigndatalist = (List<RCSSentBox>)await rcsDeliveryReportService.GetDeliveryReportByCampaignIdOrUserId(rcsCampaignId, userId, Fromdate, Todate);

        //        if (RCSCampaigndatalist != null && RCSCampaigndatalist.Any())
        //        {
        //            var list = RCSCampaigndatalist.Select(c => new ViewSentBoxModel
        //            {
        //                RCSCampaignId = c.RCSCampaignId,
        //                ReceivedDate = c.ReceivedDate,
        //                TemplateName = c.TemplateName,
        //                MaskId = c.MaskId,
        //                Number = c.Number,
        //                DeliveryStatus = c.DeliveryStatus,
        //                MessageType = c.MessageType,
        //                Cost = c.Cost,
        //                DeliveryDate = c.DeliveryDate,
        //                ScheduledDate = c.ScheduledDate,
        //                ReadDate = c.ReadDate,
        //                IsFallback = c.IsFallback,
        //                FallbackTo = c.FallbackTo,
        //                SentDate = c.SentDate,
        //                InterfaceName = Enum.GetName(typeof(EnumInterfaceType), c.Interface),
        //                MessagePayload = c.MessagePayload,
        //            }).ToList();
        //            var fileList = new List<byte[]>();
        //            var fileNames = new List<string>();
        //            int batchSize = 500000; //total number of data in one files
        //            int fileCount = (list.Count + batchSize - 1) / batchSize; // number of files ceated 
        //            for (int i = 0; i < fileCount; i++)
        //            {
        //                var batchList = list.Skip(i * batchSize).Take(batchSize).ToList();
        //                var fileName = rcsCampaignId == 0
        //                ? $"DeliveryUser{userId}_Report{i + 1}.CSV"
        //                    : $"Delivery{rcsCampaignId}_Report{i + 1}.CSV";

        //                var fileBytes = exportService.ExportToCsv(batchList);
        //                fileList.Add(fileBytes);
        //                fileNames.Add(fileName);
        //            }
        //            using (var memoryStream = new MemoryStream())
        //            {
        //                using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
        //                {
        //                    for (int i = 0; i < fileList.Count; i++)
        //                    {
        //                        var zipEntry = archive.CreateEntry(fileNames[i], CompressionLevel.Fastest);
        //                        using (var zipStream = zipEntry.Open())
        //                        {
        //                            zipStream.Write(fileList[i], 0, fileList[i].Length);
        //                        }
        //                    }
        //                }

        //                return File(memoryStream.ToArray(), "application/zip", rcsCampaignId == 0
        //                    ? $"DeliveryUser{userId}_Report.zip"
        //                    : $"Delivery{rcsCampaignId}_Report.zip");
        //            }
        //        }
        //        else
        //        {
        //            // Set error notification message
        //            ErrorNotification("No data found.", true);
        //            return RedirectToAction("Index");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        // Handle other exceptions
        //        ErrorNotification("An error occurred while exporting the CSV file.", true);
        //        return RedirectToAction(nameof(Index));
        //    }
        //}

        [HttpGet]
        public async Task<IActionResult> ExportReport(int rcsCampaignId,string Fromdate, string Todate, string Number = null, string MaskId = null, string DeliveryStatus = null, string MessageType = null, string Interface = null)
        {
            try
            {
                int userId = workContext.CurrentUser?.UserId ?? 0;

                // Get filtered data
                var campaignData = await rcsDeliveryReportService.GetDeliveryReportByCampaignIdOrUserId(
                    rcsCampaignId, userId, Fromdate, Todate, Number, MaskId, DeliveryStatus, MessageType, Interface
                ) ?? new List<RCSSentBox>();

                if (!campaignData.Any())
                {
                    ErrorNotification("No data found.", true);
                    return RedirectToAction(nameof(Index));
                }

                // Map to ViewSentBoxModel
                var exportList = campaignData.Select(c => new ViewSentBoxModel
                {
                    RCSCampaignId = c.RCSCampaignId,
                    ReceivedDate = c.ReceivedDate,
                    TemplateName = c.TemplateName,
                    MaskId = c.MaskId,
                    Number = c.Number,
                    DeliveryStatus = c.DeliveryStatus,
                    MessageType = c.MessageType,
                    Cost = c.Cost,
                    DeliveryDate = c.DeliveryDate,
                    ScheduledDate = c.ScheduledDate,
                    ReadDate = c.ReadDate,
                    IsFallback = c.IsFallback,
                    FallbackTo = c.FallbackTo,
                    SentDate = c.SentDate,
                    InterfaceName = Enum.GetName(typeof(EnumInterfaceType), c.Interface),
                    MessagePayload = c.MessagePayload,
                }).ToList();

                // Prepare CSV files in batches
                const int batchSize = 500000;
                int fileCount = (exportList.Count + batchSize - 1) / batchSize;
                var fileList = new List<byte[]>();
                var fileNames = new List<string>();

                for (int i = 0; i < fileCount; i++)
                {
                    var batchList = exportList.Skip(i * batchSize).Take(batchSize).ToList();
                    var fileName = rcsCampaignId == 0
                        ? $"DeliveryUser{userId}_Report{i + 1}.CSV"
                        : $"Delivery{rcsCampaignId}_Report{i + 1}.CSV";

                    fileList.Add(exportService.ExportToCsv(batchList));
                    fileNames.Add(fileName);
                }

                // Create ZIP archive
                using var memoryStream = new MemoryStream();
                using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                {
                    for (int i = 0; i < fileList.Count; i++)
                    {
                        var zipEntry = archive.CreateEntry(fileNames[i], CompressionLevel.Fastest);
                        using var zipStream = zipEntry.Open();
                        zipStream.Write(fileList[i], 0, fileList[i].Length);
                    }
                }

                // Return ZIP file
                var zipFileName = rcsCampaignId == 0
                    ? $"DeliveryUser{userId}_Report.zip"
                    : $"Delivery{rcsCampaignId}_Report.zip";

                return File(memoryStream.ToArray(), "application/zip", zipFileName);
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred while exporting the CSV file.", true);
                return RedirectToAction(nameof(Index));
            }
        }

        #endregion 

    }
}
