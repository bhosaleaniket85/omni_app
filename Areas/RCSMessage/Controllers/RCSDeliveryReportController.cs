using System.IO.Compression;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.ExportService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Authorize]
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class RCSDeliveryReportController(IWorkContext workContext, IDbService dbService, IRCSDeliveryReportService rcsDeliveryReportService, DataCryptography dataCryptography, IExportService<RCSSentBox> exportService) : BaseController
    {
        //public IActionResult Index()
        //{
        //    return View();
        //}

        #region for Index Method
        /// <summary>
        /// Author :  Kinjal
        /// To create View for this Action result To achieve RCSCampaignId and UserId for the whole page
        /// </summary>
        /// <param name="RCSCampaignId"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> Index(string rcsCampaignId = null)
        {
            try
            {
                var user = workContext?.CurrentUser;
                if (user != null)
                {
                    int userId = user.UserId;
                    if (!string.IsNullOrEmpty(rcsCampaignId))
                    {
                        try
                        {
                            string decryptedId = dataCryptography.Decrypt(rcsCampaignId);
                            if (int.TryParse(decryptedId, out int decryptedRCSCampaignId))
                            {
                                HttpContext.Session.SetInt32("RCSCampaignId", decryptedRCSCampaignId);
                            }
                            else
                            {
                                HttpContext.Session.SetInt32("RCSCampaignId", 0);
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
                        HttpContext.Session.SetInt32("RCSCampaignId", 0);
                    }

                    // Pass SmsCampaignId to the view
                    ViewData["RCSCampaignId"] = HttpContext.Session.GetInt32("RCSCampaignId");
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
        /// Author :  Kinjal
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
                int rcsCampaignId = HttpContext.Session.GetInt32("RCSCampaignId") ?? 0;
                var number = HttpContext.Request.Query["Number"].ToString();
                var maskId = HttpContext.Request.Query["MaskId"].ToString();
                var deliveryStatus = HttpContext.Request.Query["DeliveryStatus"].ToString();
                var messagetype = HttpContext.Request.Query["MessageType"].ToString();
                var rcsinterface = HttpContext.Request.Query["Interface"].ToString();

                // Store the campaignName value sent to the searchkeyvalue
                HttpContext.Session.SetString("number", number);
                HttpContext.Session.SetString("maskId", maskId);
                HttpContext.Session.SetString("deliveryStatus", deliveryStatus);
                HttpContext.Session.SetString("messagetype", messagetype);
                HttpContext.Session.SetString("rcsinterface", rcsinterface);
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (user != null)
                {
                    TempData["Number"] = number;
                    TempData["MaskId"] = maskId;
                    TempData["DeliveryStatus"] = deliveryStatus;
                    TempData["MessageType"] = messagetype;
                    TempData["Interface"] = rcsinterface;
                    if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                        searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                    if (!string.IsNullOrEmpty(number))
                    {
                        searchKeyValue.Add("Number", number);
                    }
                    if (!string.IsNullOrEmpty(maskId))
                    {
                        searchKeyValue.Add("MaskId", maskId);
                    }
                    if (!string.IsNullOrEmpty(deliveryStatus))
                    {
                        searchKeyValue.Add("DeliveryStatus", deliveryStatus);
                    }
                    if (!string.IsNullOrEmpty(messagetype))
                    {
                        searchKeyValue.Add("MessageType", messagetype);
                    }
                    if (!string.IsNullOrEmpty(rcsinterface))
                    {
                        searchKeyValue.Add("Interface", rcsinterface);
                    }
                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                    {
                        new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                    };
                    if (rcsCampaignId != 0)
                    {
                        DataSourceFilter dataSourceFilter = new DataSourceFilter
                        { FilterType = FilterType.Equal, Column = "RCSCampaignId", ColumnValue = rcsCampaignId };
                        whereFilter.Add(dataSourceFilter);
                    }
                    DataSourceRequest request = new DataSourceRequest
                    {
                        Page = page,
                        Rows = (rows ?? 10),
                        WhereFilter = whereFilter,
                        SearchKeyValue = searchKeyValue,
                    };
                    DataSourceResult result = await rcsDeliveryReportService.GetListForGrid(request);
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
        ///   /// Author :  Kinjal
        /// This Method to download Report
        /// </summary>
        /// <param name="rcsCampaignId">Download Report on the basis of smsCampaignId</param>
        /// <param name="userId">Download Report on the basis of UserId if smsCampaignId is not availbale</param>
        /// <param name="Fromdate"></param>
        /// <param name="Todate"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportReport(int rcsCampaignId, string Fromdate, string Todate)
        {
            try
            {
                int userId = workContext.CurrentUser?.UserId ?? 0;
                List<RCSSentBox> RCSCampaigndatalist = (List<RCSSentBox>)await rcsDeliveryReportService.GetDeliveryReportByCampaignIdOrUserId(rcsCampaignId, userId, Fromdate, Todate);

                if (RCSCampaigndatalist != null && RCSCampaigndatalist.Any())
                {
                    var list = RCSCampaigndatalist.Select(c => new RCSSentBox
                    {
                        ReceivedDate = c.ReceivedDate,
                        AgentID = c.AgentID,
                        Number = c.Number,
                        DeliveryStatus = c.DeliveryStatus,
                        MessageType = c.MessageType,
                        DeliveryDate = c.DeliveryDate,
                        Interface = c.Interface,
                        MaskId = c.MaskId,
                        MessagePayload = c.MessagePayload,
                    }).ToList();
                    var fileList = new List<byte[]>();
                    var fileNames = new List<string>();
                    int batchSize = 500000; //total number of data in one files
                    int fileCount = (list.Count + batchSize - 1) / batchSize; // number of files ceated 
                    for (int i = 0; i < fileCount; i++)
                    {
                        var batchList = list.Skip(i * batchSize).Take(batchSize).ToList();
                        var fileName = rcsCampaignId == 0
                        ? $"DeliveryUser{userId}_Report{i + 1}.CSV"
                            : $"Delivery{rcsCampaignId}_Report{i + 1}.CSV";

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

                        return File(memoryStream.ToArray(), "application/zip", rcsCampaignId == 0
                            ? $"DeliveryUser{userId}_Report.zip"
                            : $"Delivery{rcsCampaignId}_Report.zip");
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
