using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.OutboundModel.CdrModel;
using OmniApp.Domain.OutboundModel.OgCallModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using System.IO.Compression;
using System.Text;
using System.Data;
using OmniApp.Domain.UserModels;


namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class CampaignReportController(IWorkContext workContext, IDbService dbService, IVoiceCampaignService voiceCampaignService, IResourceFilesService resourceFilesService) : BaseController
    {
        public IActionResult Index()
        {
            if (Request.Headers["X-Requested-With"] == "PushedXMLHttpRequest")
            {
                // Return partial view for AJAX requests (without layout)
                ViewData["Layout"] = null;
                return View();
            }
            return View();
        }

        #region Grid Data
        /// <summary>
        /// Author :  Rahul
        /// This Method will be used to get VoiceCampaign List and  Bind in MVC Gridview
        /// </summary>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return DeliveryList List</returns>
        [HttpGet]
        public async Task<IActionResult> VoiceCampaignList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            try
            {
                var currentuser = workContext.CurrentUser;
                var campaignName = HttpContext.Request.Query["CampaignName"].ToString();

                // Store the campaignName value sent to the searchkeyvalue
                HttpContext.Session.SetString("campaignName", campaignName);

                if (currentuser != null)
                {
                    TempData["CampaignName"] = campaignName;

                    // Prepare search key-value pairs
                    var searchKeyValue = new Dictionary<string, string>();
                    if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    {
                        searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                    }
                    if (!string.IsNullOrEmpty(campaignName))
                    {
                        searchKeyValue.Add("CampaignName", campaignName);
                    }

                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();

                    if ((EnumUserRoles)currentuser.RoleId == EnumUserRoles.Admin)
                    {
                        // Admin: See all data
                        whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = "0" });
                    }
                    else if ((EnumUserRoles)currentuser.RoleId == EnumUserRoles.Reseller)
                    {
                        // Reseller: See own data and their users' data
                        whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = $"(ParentId = {currentuser.UserId} OR UserId = {currentuser.UserId})" });
                    }
                    else if ((EnumUserRoles)currentuser.RoleId == EnumUserRoles.User)
                    {
                        // User: See only their own data
                        whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = currentuser.UserId });
                    }

                    // Prepare the data source request
                    var request = new DataSourceRequest
                    {
                        Page = page,
                        Rows = rows ?? 10,
                        WhereFilter = whereFilter,
                        SearchKeyValue = searchKeyValue,
                    };

                    // Get data for the grid
                    var result = await voiceCampaignService.GetListForGrid(request);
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
                Console.WriteLine(ex +  " Error in VoiceCampaignList");
                return StatusCode(500, "Internal server error");
            }
        }

        #endregion

        #region Grid Data for Campaign Detail Report

        public async Task<IActionResult> ViewCampaignIndex(string voiceCampaignId)
        {
            ViewBag.EncryptedVoiceCampaignId = voiceCampaignId;
            return PartialView("_ViewCampaignReport");
        }
        /// <summary>
        /// it will be used to get ViewCampaignReport 
        /// </summary>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ViewCampaignReport(int page = 1, int? rows = null)
        {
            var user = workContext.CurrentUser;
            var encryptedVoiceCampaignId = HttpContext.Request.Query["voiceCampaignId"].ToString();
            string voiceCampaignId = string.IsNullOrEmpty(encryptedVoiceCampaignId) ? null : Decrypt(encryptedVoiceCampaignId);
            var number = HttpContext.Request.Query["Number"].ToString();
            var callerId = HttpContext.Request.Query["CallerId"].ToString();
            var callStatus = HttpContext.Request.Query["CallStatus"].ToString();
            var callInitDate = HttpContext.Request.Query["CallInitFromDate"].ToString();
            var callEndDate = HttpContext.Request.Query["CallInitToDate"].ToString();
            var interfaceApi = HttpContext.Request.Query["Interface"].ToString();
            var searchKeyValue = new Dictionary<string, string>();
            if (Convert.ToInt32(voiceCampaignId) > 0)
            {
                searchKeyValue.Add("VoiceCampaignId", voiceCampaignId);
            }
            if (!string.IsNullOrEmpty(number))
            {
                searchKeyValue.Add("Number", number);
            }
            if (!string.IsNullOrEmpty(callInitDate) && !string.IsNullOrEmpty(callEndDate))
            {
                searchKeyValue.Add("CallDateBetween", callInitDate + "|" + callEndDate);
            }
            if (!string.IsNullOrEmpty(callerId))
            {
                searchKeyValue.Add("CallerId", callerId);
            }
            if (!string.IsNullOrEmpty(callStatus))
            {
                searchKeyValue.Add("CallStatus", callStatus);
            }
            if (!string.IsNullOrEmpty(interfaceApi))
            {
                searchKeyValue.Add("Interface", interfaceApi);
            }
            if (user != null)
            {
                var whereFilter = new List<DataSourceFilter>();

                if (user.RoleId == (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0  });
                }
                else
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
                }

                var request = new DataSourceRequest
                    {
                        Page = page,
                        Rows = rows ?? 10,
                        WhereFilter = whereFilter,
                        SearchKeyValue = searchKeyValue,
                    };
                var result = await voiceCampaignService.GetReportListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_CampaignReportIndexGrid", result.Data);
                }
                return PartialView("_CampaignReportIndexGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("_ViewCampaignReport");
            }
        }

        private string Decrypt(string encryptedText)
        {
            var base64EncodedBytes = Convert.FromBase64String(encryptedText);
            return Encoding.UTF8.GetString(base64EncodedBytes);
        }
        #endregion

        #region To show the stats and table
        /// <summary>
        /// it will be used to get Campaign detail 
        /// </summary>
        /// <param name="voiceCampaignId"></param>
        /// <returns></returns>
        //[HttpGet]
        //public string CampaignStatCountByCampaignId(int voiceCampaignId)
        //{
        //    var list = voiceCampaignService.GetCampaignStatCountByCampaignId(voiceCampaignId);

        //    // Extracting specific properties and checking for missing fields
        //    var extractedData = list.Select(item => new
        //    {
        //        CampaignName = item.CampaignName,
        //        PlanId = item.PlanId,
        //        BeforeCredits = item.BeforeCredits,
        //        CampaignDate = item.CampaignDate,
        //        Soundfilename = item.Soundfilename,
        //        PlayButtonURL = GetPlayButtonURL(item.AliasName),
        //        CallStatus = item.CallStatus,
        //        IsValid = !(string.IsNullOrEmpty(item.CampaignName) || item.PlanId == 0 ||
        //                    item.BeforeCredits == 0 || item.CampaignDate == DateTime.MinValue ||
        //                    string.IsNullOrEmpty(item.Soundfilename) || string.IsNullOrEmpty(item.AliasName) ||
        //                    string.IsNullOrEmpty(item.CallStatus) || GetPlayButtonURL(item.AliasName) == "Alias not found")
        //    }).ToList();

        //    var jsonSelectListItem = JsonConvert.SerializeObject(extractedData);
        //    return jsonSelectListItem;
        //}
        [HttpGet]
        public string CampaignStatCountByCampaignId(int voiceCampaignId)
        {
            var list = voiceCampaignService.GetCampaignStatCountByCampaignId(voiceCampaignId);

            var extractedData = list.Select(item => new
            {
                CampaignName = item.CampaignName,
                PlanId = item.PlanId,
                BeforeCredits = item.BeforeCredits,
                CampaignDate = item.CampaignDate,
                Soundfilename = item.Soundfilename,
                PlayButtonURL = GetPlayButtonURL(item.AliasName),
                CallStatus = !string.IsNullOrEmpty(item.CallStatus)
                    ? string.Join(", ", item.CallStatus.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    : string.Empty,
                IsValid = !(string.IsNullOrEmpty(item.CampaignName) || item.PlanId == 0 ||
                            item.BeforeCredits == 0 || item.CampaignDate == DateTime.MinValue ||
                            string.IsNullOrEmpty(item.Soundfilename) || string.IsNullOrEmpty(item.AliasName) ||
                            string.IsNullOrEmpty(item.CallStatus) || GetPlayButtonURL(item.AliasName) == "Alias not found")
            }).ToList();

            return JsonConvert.SerializeObject(extractedData);
        }

        /// <summary>
        /// get URL for file to play the audio 
        /// </summary>
        /// <param name="AliasName"></param>
        /// <returns></returns>
        private string GetPlayButtonURL(string AliasName)
        {
            // Assuming the file path is constant for all files
            string filePath = "/TempSoundFiles/Admin/";
            if (string.IsNullOrWhiteSpace(AliasName))
            {
                return "Alias not found";
            }

            try
            {
                string trimmedAliasName = AliasName.Trim();
                string url = $"{filePath}{trimmedAliasName}";
                return url;
            }
            catch (Exception ex)
            {
                //Console.WriteLine("Error constructing play button URL: " + ex.Message);
                return "Error constructing play button URL";
            }
        }


        [HttpPost]
        public JsonResult UpdateCampaign(int CampaignId, int actionToPerform)
        {
            try
            {
                if (actionToPerform == 0 || actionToPerform == 1)
                {
                    voiceCampaignService.ResendStopCampaignCalls(CampaignId, actionToPerform);

                    string message = actionToPerform == 0
                        ? "Campaign Stopped Successfully!"
                        : "Campaign Started Successfully!";

                    return Json(new { success = true, message });
                }
                else
                {
                    return Json(new { success = false, message = "Invalid action specified." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error while starting/stopping the campaign." });
            }
        }

        #endregion

        #region Download All Report
        /// <summary>
        /// All Report doownload
        /// </summary>
        /// <param name="voiceCampaignId"></param>
        /// <returns></returns>

        [HttpGet]
        public async Task<IActionResult> ExportReport(int voiceCampaignId)
        {
            try
            {
                var currentuser = workContext.CurrentUser;
                List<CdrReportModel> ReportList = new List<CdrReportModel>();
                int userId = currentuser.UserId;
                ReportList = (List<CdrReportModel>)voiceCampaignService.GetVoiceCDRReport(voiceCampaignId);
                if (ReportList.Count > 0)
                {
                    var zipStream = new MemoryStream();
                    using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
                    {
                        var csvContent = new StringBuilder();
                        csvContent.AppendLine("VoiceCampaignId,CallerId,Number,CallInitDate,CallAnsDate,CallEndDate,CallType,CallStatus,CallDuration,Cost,InputValue,TotalSecond,PlanPulse");
                        int recordCount = 0;
                        foreach (var item in ReportList)
                        {
                            //CallData callData = JsonConvert.DeserializeObject<CallData>(item.VoiceData);
                            CallData callData = JsonConvert.DeserializeObject<CallData>(item.CampaignData);
                            csvContent.AppendLine($"{item.VoiceCampaignId},{item.CallerId},{item.Number},{item.CallInitDate},{item.CallAnsDate},{item.CallEndDate},{Enum.GetName(typeof(EnumCallType), item.CallType)},{item.CallStatus},{item.CallDuration},{item.Cost},{item.InputValue},{await resourceFilesService.GetTotalSecondsByFileIdAsync(callData.VoiceFileId)},{callData.PlanPulse}");
                            recordCount++;
                            if (recordCount >= 1000000)
                            {
                                var newCsvContent = new StringBuilder();
                                newCsvContent.AppendLine("VoiceCampaignId,CallerId,Number,CallInitDate,CallAnsDate,CallEndDate,CallType,CallStatus,CallDuration,Cost,InputValue,TotalSecond,PlanPulse");
                                var newCsvFileName = $"{currentuser.UserName}Report_Part2.csv";
                                var newEntry = archive.CreateEntry(newCsvFileName);
                                using (var newEntryStream = newEntry.Open())
                                using (var newCsvStream = new MemoryStream(Encoding.UTF8.GetBytes(newCsvContent.ToString())))
                                {
                                    newCsvStream.Seek(0, SeekOrigin.Begin);
                                    await newCsvStream.CopyToAsync(newEntryStream);
                                }
                                recordCount = 0;
                                newCsvContent.Clear();
                            }
                        }
                        var csvFileName = $"{currentuser.UserName}Report.csv";
                        var entry = archive.CreateEntry(csvFileName);
                        using (var entryStream = entry.Open())
                        using (var csvStream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent.ToString())))
                        {
                            csvStream.Seek(0, SeekOrigin.Begin);
                            await csvStream.CopyToAsync(entryStream);
                        }
                    }
                    zipStream.Seek(0, SeekOrigin.Begin);
                    string fileName = currentuser.UserName == null
                        ? $"UserWise{currentuser.UserId}Report.zip"
                        : $"User{currentuser.UserName}Report.zip";
                    return File(zipStream, "application/zip", fileName, true);
                }
                else
                {
                    return Json(new { success = false, message = "No data found." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while exporting the CSV file." });
            }
        }
        #endregion

        #region Download Pending Report
        /// <summary>
        /// Pending Report doownload
        /// </summary>
        /// <param name="voiceCampaignId"></param>
        /// <returns></returns>

        [HttpGet]
        public async Task<IActionResult> ExportPendingReport(int voiceCampaignId)
        {
            try
            {
                var user = workContext.CurrentUser;
                List<CdrReportModel> ReportList = new List<CdrReportModel>();
                int userId = user.UserId;
                ReportList = (List<CdrReportModel>)voiceCampaignService.GetPendingVoiceCDRReport(voiceCampaignId);
                if (ReportList.Count > 0)
                {
                    var zipStream = new MemoryStream();
                    using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
                    {
                        var csvContent = new StringBuilder();
                        csvContent.AppendLine("VoiceCampaignId,CallInitDate,VoiceData,Number,CallerId,UserId,CallStatus,CallType,Cost,PlanId,Priority,VoiceData");
                        int recordCount = 0; 
                        foreach (var item in ReportList)
                        {
                            CallData callData = JsonConvert.DeserializeObject<CallData>(item.CampaignData);
                            //CallData callData = JsonConvert.DeserializeObject<CallData>(item.VoiceData);
                            csvContent.AppendLine($"{item.VoiceCampaignId},{item.CallInitDate},{item.Number},{item.CallerId},{item.UserId},{Enum.GetName(typeof(EnumCallStatus), item.Status)},{Enum.GetName(typeof(EnumCallType), item.CallType)},{item.Cost},{item.PlanId},{item.Priority},{await resourceFilesService.GetTotalSecondsByFileIdAsync(callData.VoiceFileId)},{callData.PlanPulse}");
                            recordCount++;
                            if (recordCount >= 1000000)
                            {
                                var newCsvContent = new StringBuilder();
                                newCsvContent.AppendLine("VoiceCampaignId,CallInitDate,VoiceData,Number,CallerId,UserId,Status,CallType,Cost,PlanId,Priority,VoiceData");
                                var newCsvFileName = $"{user.UserName}PendingReport_Part2.csv";
                                var newEntry = archive.CreateEntry(newCsvFileName);
                                using (var newEntryStream = newEntry.Open())
                                using (var newCsvStream = new MemoryStream(Encoding.UTF8.GetBytes(newCsvContent.ToString())))
                                {
                                    newCsvStream.Seek(0, SeekOrigin.Begin);
                                    await newCsvStream.CopyToAsync(newEntryStream);
                                }
                                recordCount = 0;
                                newCsvContent.Clear();
                            }
                        }
                        var csvFileName = $"{user.UserName}PendingReport.csv";
                        var entry = archive.CreateEntry(csvFileName);
                        using (var entryStream = entry.Open())
                        using (var csvStream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent.ToString())))
                        {
                            csvStream.Seek(0, SeekOrigin.Begin);
                            await csvStream.CopyToAsync(entryStream);
                        }
                    }
                    zipStream.Seek(0, SeekOrigin.Begin);
                    string fileName = user.UserName == null
                        ? $"UserWise{user.UserId}PendingReport.zip"
                        : $"User{user.UserName}PendingReport.zip";
                    return File(zipStream, "application/zip", fileName, true);
                }
                else
                {
                    return Json(new { success = false, message = "No data found." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while exporting the CSV file." });
            }
        }
        #endregion
    }
}
