using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.ExportService;
using OmniApp.Services.RepoInterfaces;
using System.IO.Compression;
using OmniApp.UI.Controllers;
using OmniApp.Core.Utilities;
using OmniApp.Common;
using OmniApp.Domain.SmsModels;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class DeliveryReportController(IWorkContext workContext, ISmsDeliveryService smsDeliveryService, ISmsCampaignService smsCampaignService, DataCryptography dataCryptography, IExportService<SentBoxModel> exportService) : BaseController
    {
        #region for Index Method
        /// <summary>
        /// Author :  Rahul
        /// To create View for this Action result To achieve SmsCampaignId and UserId for the whole page
        /// </summary>
        /// <param name="SmsCampaignId"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> Index(string smsCampaignId = null)
        {
            try
            {
                var user = workContext?.CurrentUser;
                if (user != null)
                {
                    int userId = user.UserId;
                    if (!string.IsNullOrEmpty(smsCampaignId))
                    {
                        try
                        {
                            string decryptedId = dataCryptography.Decrypt(smsCampaignId);
                            if (int.TryParse(decryptedId, out int decryptedSmsCampaignId))
                            {
                                HttpContext.Session.SetInt32("SmsCampaignId", decryptedSmsCampaignId);
                            }
                            else
                            {
                                HttpContext.Session.SetInt32("SmsCampaignId", 0);
                            }
                        }
                        catch (Exception ex)
                        {
                            ErrorNotification("Ids Not found.", true);
                            return RedirectToAction("Index");
                        }
                    }
                    else
                    {
                        HttpContext.Session.SetInt32("SmsCampaignId", 0);
                    }

                    // Pass SmsCampaignId to the view
                    ViewData["SmsCampaignId"] = HttpContext.Session.GetInt32("SmsCampaignId");

                    return View();
                }
                else
                {
                    // Handle the case where CurrentUser is null
                    ErrorNotification("User not found.", true);
                    return View();
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred.", true);
                return View();
            }
        }
        #endregion

        #region Data Grid for DeliveryList
        /// <summary>
        /// Author :  Rahul
        /// This Method Get List Using Default grid list method from DeliveryList Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return DeliveryList List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> DeliveryList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            try
            {
                var user = workContext.CurrentUser;
                int smsCampaignId = HttpContext.Session.GetInt32("SmsCampaignId") ?? 0;
                var number = HttpContext.Request.Query["Number"].ToString();
                var senderId = HttpContext.Request.Query["SenderId"].ToString();
                var deliveryStatus = HttpContext.Request.Query["DeliveryStatus"].ToString();
                var message = HttpContext.Request.Query["Message"].ToString();

                // Store the campaignName value sent to the searchkeyvalue
                HttpContext.Session.SetString("number", number);
                HttpContext.Session.SetString("senderId", senderId);
                HttpContext.Session.SetString("deliveryStatus", deliveryStatus);
                HttpContext.Session.SetString("message", message);
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (user != null)
                {
                    TempData["Number"] = number;
                    TempData["SenderId"] = senderId;
                    TempData["DeliveryStatus"] = deliveryStatus;
                    TempData["Message"] = message;
                    if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                        searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                    if (!string.IsNullOrEmpty(number))
                    {
                        searchKeyValue.Add("Number", number);
                    }
                    if (!string.IsNullOrEmpty(senderId))
                    {
                        searchKeyValue.Add("SenderId", senderId);
                    }
                    if (!string.IsNullOrEmpty(deliveryStatus))
                    {
                        searchKeyValue.Add("DeliveryStatus", deliveryStatus);
                    } 
                    if (!string.IsNullOrEmpty(message))
                    {
                        searchKeyValue.Add("Message", message);
                    }
                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                    {
                        new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                    };
                    if (smsCampaignId != 0)
                    {
                        DataSourceFilter dataSourceFilter = new DataSourceFilter
                        { FilterType = FilterType.Equal,Column = "SmsCampaignId",ColumnValue = smsCampaignId};
                        whereFilter.Add(dataSourceFilter);
                    }
                    DataSourceRequest request = new DataSourceRequest
                    {
                        Page = page,
                        Rows = (rows ?? 10),
                        WhereFilter = whereFilter,
                        SearchKeyValue = searchKeyValue,
                    };
                    DataSourceResult result = await smsDeliveryService.GetListForGrid(request);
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
            catch (Exception ex)
            {
                ErrorNotification("An error occurred.", true);
                return PartialView("_IndexGrid");
            }
        }
        #endregion

        #region download Csv Report 
        /// <summary>
        ///   /// Author :  Rahul
        /// This Method to download Report
        /// </summary>
        /// <param name="smsCampaignId">Download Report on the basis of smsCampaignId</param>
        /// <param name="userId">Download Report on the basis of UserId if smsCampaignId is not availbale</param>
        /// <param name="Fromdate"></param>
        /// <param name="Todate"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportReport(int smsCampaignId, string Fromdate, string Todate)
        {
            try
            {
                int userId = workContext.CurrentUser?.UserId ?? 0;
                List<SmsSentBox> SmsCampaigndatalist = (List<SmsSentBox>)await smsDeliveryService.GetDeliveryReportByCampaignIdOrUserId(smsCampaignId, userId, Fromdate, Todate);

                if (SmsCampaigndatalist != null && SmsCampaigndatalist.Any())
                {
                    var list = SmsCampaigndatalist.Select(c => new SentBoxModel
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
                    var fileList = new List<byte[]>();
                    var fileNames = new List<string>();
                    int batchSize = 500000; //total number of data in one files
                    int fileCount = (list.Count + batchSize - 1) / batchSize; // number of files ceated 
                    for (int i = 0; i < fileCount; i++)
                    {
                        var batchList = list.Skip(i * batchSize).Take(batchSize).ToList();
                        var fileName = smsCampaignId == 0
                            ? $"DeliveryUser{userId}_Report{i + 1}.CSV"
                            : $"Delivery{smsCampaignId}_Report{i + 1}.CSV";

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

                        return File(memoryStream.ToArray(), "application/zip", smsCampaignId == 0
                            ? $"DeliveryUser{userId}_Report.zip"
                            : $"Delivery{smsCampaignId}_Report.zip");
                    }
                }
                else
                {
                    // Set error notification message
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