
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
using NuGet.Protocol.Plugins;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class DailyCampaignActivityController(IWorkContext workContext, IDbService dbService, ISmsCampaignService smsCampaignService, ISmsDeliveryService smsDeliveryService, DataCryptography dataCryptography, IScheduleCampaignService scheduleCampaignService, IExportService<SentBoxModel> exportService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        #region For Campaign Report

        [HttpGet]
        public string CampaignStatCountByCampaignId(int SmsCampaignId)
        {
            var list = smsDeliveryService.GetCampaignStatCountByCampaignId(SmsCampaignId);
            var jsonSelectListItem = JsonConvert.SerializeObject(list);
            return jsonSelectListItem;
        }

        public IActionResult OnClickDeliveryReport(string smsCampaignId)
        {
            try
            {
                string encryptedId = dataCryptography.Encrypt(smsCampaignId);
                return RedirectToAction("_DeliveryReport", "DailyCampaignActivity", new { smsCampaignId = encryptedId });
            }
            catch (Exception ex)
            {
                return RedirectToAction("Error", "Home");
            }
        }

        [HttpGet]
        public async Task<IActionResult> CampaignList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {

            var user = workContext.CurrentUser;
            var campaignName = HttpContext.Request.Query["CampaignName"].ToString();
            var senderId = HttpContext.Request.Query["SenderId"].ToString();
            var creditUsed = HttpContext.Request.Query["CreditUsed"].ToString();

            // Store the campaignName value sent to the searchkeyvalue
            HttpContext.Session.SetString("campaignName", campaignName);
            HttpContext.Session.SetString("senderId", senderId);
            HttpContext.Session.SetString("creditUsed", creditUsed);
            //// Store dates in session
            //HttpContext.Session.SetString("startDate", startDate);
            //HttpContext.Session.SetString("endDate", endDate);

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
                DataSourceResult result = await smsCampaignService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_CampaignGrid", result.Data);
                }
                return PartialView("_CampaignGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("_CampaignGrid");
            }
        }

        #endregion


        #region For Schedule Campaign Report

        [HttpGet]
        public virtual async Task<IActionResult> ScheduleReportList(int page = 1, int? rows = null, string startDate = "", string endDate = "") 
        {
            int scheduleSmsCampaignsId = Convert.ToInt32(TempData["ScheduleSmsCampaignsId"]);
            var user = workContext.CurrentUser;
            var campaignName = HttpContext.Request.Query["CampaignName"].ToString();
            var senderId = HttpContext.Request.Query["SenderId"].ToString();
            var creditUsed = HttpContext.Request.Query["CreditUsed"].ToString();

            HttpContext.Session.SetString("campaignName", campaignName);
            HttpContext.Session.SetString("senderId", senderId);
            HttpContext.Session.SetString("creditUsed", creditUsed);
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (user != null)
            {
                //if (string.IsNullOrEmpty(startDate) && string.IsNullOrEmpty(endDate))
                //{
                //    startDate = DateTime.Today.ToString("yyyy-MM-dd");
                //    endDate = DateTime.Today.ToString("yyyy-MM-dd");
                //}
                //searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
               


                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                if (!string.IsNullOrEmpty(campaignName))
                    searchKeyValue.Add("CampaignName", campaignName);
                
                if (!string.IsNullOrEmpty(senderId))
                    searchKeyValue.Add("SenderId", senderId);
                
                if (!string.IsNullOrEmpty(creditUsed))
                    searchKeyValue.Add("CreditUsed", creditUsed);
                
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };
                if (scheduleSmsCampaignsId != 0)
                {
                    DataSourceFilter dataSourceFilter = new DataSourceFilter
                    {
                        FilterType = FilterType.Equal,
                        Column = "ScheduleSmsCampaignsId",
                        ColumnValue = scheduleSmsCampaignsId

                    };
                    whereFilter.Add(dataSourceFilter);
                }
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = (rows ?? 10),
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue,
                };
                // Pass the UserId to GetListForGrid method
                DataSourceResult result = await scheduleCampaignService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_ScheduleGridReport", result.Data);
                }
                return PartialView("_ScheduleGridReport", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("_ScheduleGridReport");
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteScheduledSms(int ScheduleSmsCampaignsId)
        {
            string message = string.Empty;
            if (ScheduleSmsCampaignsId > 0)
            {
                try
                {
                    long result = await scheduleCampaignService.DeleteAsync(ScheduleSmsCampaignsId);
                    if (result != 0)
                    {
                        //TempData["SuccessMsg"] = "ScheduledSMS Deleted SuccessFully !!";
                        return Json(new { success=true,message = "ScheduledSMS Deleted SuccessFully !!" });
                    }
                    else
                    {
                        //TempData["ErrorMsg"] = "Error Occured while we are deleting ScheduledSMS !!";
                        return Json(new { success = false, message = "Error Occured while we are deleting ScheduledSMS !!" });
                    }

                }
                catch (Exception ex)
                {

                    //TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
                    return Json(new { success = false, message = "An error occurred: " + ex.Message });

                }
            }
            else
            {
                //TempData["ErrorMsg"] = "Campaign not found !!";
                return Json(new { success = false, message = "Campaign not found !!" });

            }
            //return message;
        }

        [HttpPost]
        public async Task<IActionResult> ScheduleSmsCampaign(int ScheduleSmsCampaignsId, string ScheduleDate)
        {
            string message = string.Empty;
            try
            {
                DateTime parsedDate = DateTime.Now;
                if (!string.IsNullOrEmpty(ScheduleDate))
                {
                    var scheduleCampaign = await scheduleCampaignService.GetByIdAsync(ScheduleSmsCampaignsId);

                    if (DateTime.TryParse(ScheduleDate.Trim(), out parsedDate))
                    {
                        if (parsedDate > DateTime.Now)
                        {
                            scheduleCampaign.CampaignStatus = 0;
                            scheduleCampaign.Error = "";
                            scheduleCampaign.ScheduleDate = parsedDate;
                            await scheduleCampaignService.UpdateAsync(scheduleCampaign);

                            //TempData["SuccessMsg"] = "Schedule updated successfully..\"!!";
                            return Json(new { success = true , message = "Schedule updated successfully..\"!!" });
                        }
                        else
                        {
                            //TempData["ErrorMsg"] = "ScheduleDate must be after the current date and time. !!";
                            return Json(new { success = false, message = "ScheduleDate must be after the current date and time. !!" });
                        }
                    }
                    else
                    {
                        //TempData["ErrorMsg"] = "Invalid date format. !!";
                        return Json(new { success = false, message = "Invalid date format. !!" });
                    }
                }
                else
                {
                    //TempData["ErrorMsg"] = "ScheduleDate can't be blank. !!";
                    return Json(new { success = false, message = "ScheduleDate can't be blank. !!" });
                }

            }
            catch (Exception ex)
            {
                //TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
                return Json(new { success = false, message = "An error occurred: " + ex.Message });
            }
            //return Json(new { success = true });

        }

        #endregion


        #region For Delivery Report 

        [HttpGet]
        public async Task<IActionResult> _DeliveryReport(string smsCampaignId = null)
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

        [HttpGet]
        public virtual async Task<IActionResult> DeliveryList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            //// Retrieve dates from session if not provided
            //startDate = HttpContext.Session.GetString("startDate") ?? startDate;
            //endDate = HttpContext.Session.GetString("endDate") ?? endDate;

            //DateTime start = string.IsNullOrEmpty(startDate) ? DateTime.MinValue : DateTime.Parse(startDate);
            //DateTime end = string.IsNullOrEmpty(endDate) ? DateTime.MaxValue : DateTime.Parse(endDate);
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

                   // If no dates are provided, set default dates(e.g., today's date)
                    if (string.IsNullOrEmpty(startDate) && string.IsNullOrEmpty(endDate))
                    {
                        startDate = DateTime.Today.ToString("yyyy-MM-dd");
                        endDate = DateTime.Today.ToString("yyyy-MM-dd");
                    }

                    //searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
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
                        { FilterType = FilterType.Equal, Column = "SmsCampaignId", ColumnValue = smsCampaignId };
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
                        return PartialView("_DeliveryReportGrid", result.Data);
                    }
                    return PartialView("_DeliveryReportGrid", result.Data);
                }
                else
                {
                    ErrorNotification("User Not Found", true);
                    return PartialView("_DeliveryReportGrid");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred.", true);
                return PartialView("_DeliveryReportGrid");
            }
        }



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
                    int batchSize = 500000; 
                    int fileCount = (list.Count + batchSize - 1) / batchSize; 

                    for (int i = 0; i < fileCount; i++)
                    {
                        var batchList = list.Skip(i * batchSize).Take(batchSize).ToList();
                        var fileName = smsCampaignId != 0
                            ? $"DeliveryCampaignId{smsCampaignId}_Report{i + 1}.CSV" 
                            : $"DeliveryUser{userId}_Report{i + 1}.CSV"; 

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
                        var fileName = smsCampaignId != 0
                            ? $"DeliveryCampaignId{smsCampaignId}_Report.zip"  
                            : $"DeliveryUser{userId}_Report.zip";  
                        Response.Headers.Add("Content-Disposition", $"attachment; filename=\"{fileName}\"");

                        return File(memoryStream.ToArray(), "application/zip");
                    }

                }
                else
                {
                    // Set error notification message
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
        #endregion
    }
}
