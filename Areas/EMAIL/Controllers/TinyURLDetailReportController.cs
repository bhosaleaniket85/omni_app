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

namespace OmniApp.UI.Areas.SMS.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class TinyURLDetailReportController(IWorkContext workContext,ITinyURLDetailReportService tinyURLDetailReportService , IExportService<ViewTinyUrlLinkCampaignModel> exportService) : BaseController
    {
        public IActionResult Index()
        {
            
            return View();
        }

        [HttpPost]
        public IActionResult SetTinyUrlLinkId(int tinyUrlLinkId)
        {
            HttpContext.Session.SetInt32("TinyUrlLinkId", tinyUrlLinkId);
            return Ok();
        }


        #region Grid Data
        /// <summary>
        /// Author :  Rahul
        /// This Method Get List Using Default grid list method from TinyCampaignDetailsList Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return List List</returns>
        [HttpGet]
        public async Task<IActionResult> TinyCampaignDetailsList(int page = 1, int? rows = null)
        {
            var user = workContext.CurrentUser;
            var number = HttpContext.Request.Query["Number"].ToString();
            var senderId = HttpContext.Request.Query["SenderId"].ToString();
            HttpContext.Session.SetString("Number", number);
            HttpContext.Session.SetString("senderId", senderId);
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

            if (user != null)
            {
                TempData["Number"] = number;
                TempData["SenderId"] = senderId;
                if (!string.IsNullOrEmpty(number))
                {
                    searchKeyValue.Add("Number", number);
                }
                if (!string.IsNullOrEmpty(senderId))
                {
                    searchKeyValue.Add("SenderId", senderId);
                }

                int tinyUrlLinkId = HttpContext.Session.GetInt32("TinyUrlLinkId") ?? 0;
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                        new DataSourceFilter { FilterType = FilterType.Equal, Column = "CampaignId", ColumnValue = tinyUrlLinkId }
                };

                if (!string.IsNullOrEmpty(number))
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "Number", ColumnValue = number });
                }
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue,
                };

                DataSourceResult result = await tinyURLDetailReportService.GetListForGrid(request);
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
        public async Task<IActionResult> ExportReport(int tinyUrlLinkId)
        {
            try
            {
                List<ViewTinyUrlLinkCampaign> SmsCampaigndatalist = (List<ViewTinyUrlLinkCampaign>)await tinyURLDetailReportService.GetAllReportByTinyUrlLinkId(tinyUrlLinkId);

                if (SmsCampaigndatalist != null && SmsCampaigndatalist.Any())
                {
                    var list = SmsCampaigndatalist.Select(c => new ViewTinyUrlLinkCampaignModel
                    {
                        TinyLinkTrackerId = c.TinyLinkTrackerId,
                        SmartGUID = c.SmartGUID,
                        CampaignId = c.CampaignId,
                        Number = c.Number,
                        Prefix = c.Prefix,
                        Link = c.Link,
                        LastLinkHitDateTime = c.LastLinkHitDateTime,
                        TotalHitCount = c.TotalHitCount,
                        DeviceInfo = c.DeviceInfo,
                        CampaignName = c.CampaignName,
                        CampaignDate = c.CampaignDate,
                        SenderId = c.SenderId,
                    }).ToList();

                    var fileName = $"TinyURLDetailReport.CSV";
                    var fileBytes = exportService.ExportToCsv(list);

                    using (var memoryStream = new MemoryStream())
                    {
                        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                        {
                            var zipEntry = archive.CreateEntry(fileName, CompressionLevel.Fastest);
                            using (var zipStream = zipEntry.Open())
                            {
                                zipStream.Write(fileBytes, 0, fileBytes.Length);
                            }
                        }
                        return File(memoryStream.ToArray(), "application/zip", $"TinyURLDetailReport.zip");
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
