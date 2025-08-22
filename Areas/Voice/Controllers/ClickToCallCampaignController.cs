using Ionic.Zip;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using System.IO.Compression;
using System.Text;
using DotNetZip = Ionic.Zip;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class ClickToCallCampaignController(ICTCCampaignReportService ctcCampaignReportService, IRemarksService remarksService, IWorkContext workContext, IUsersService usersService, IWebHostEnvironment webHostEnvironment, IManageAPIService manageAPIService, IAsteriskServerService asteriskServerService) : BaseController
    {
        #region Private method
        private string StorageRoot
        {
            get { return Path.Combine(webHostEnvironment.WebRootPath, "TempRecordFile"); }
        }
        #endregion Private method

        #region Campaign Report
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                // Return partial view for AJAX requests (without layout)
                ViewData["Layout"] = null;
                return View();
            }
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from ViewCTCCampaign view and Bind in MVC Gridview
        /// </summary>
        /// <param name="channelNumber"></param>
        /// <param name="agentNumber"></param>
        /// <param name="userName"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return campaign report </returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetCTCCampaignReport(int page = 1, int? rows = null, string channelNumber = "", string agentNumber = "", string userName = "", string fromDate = "", string toDate = "")
        {
            try
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                var user = workContext.CurrentUser;

                if (user.UserId > 0)
                {
                    if (!string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
                        searchKeyValue.Add("DateBetween", fromDate + "|" + toDate);
                    if (!string.IsNullOrEmpty(channelNumber))
                        searchKeyValue.Add("ChannelNumber", channelNumber);
                    if (!string.IsNullOrEmpty(agentNumber))
                        searchKeyValue.Add("AgentNumber", agentNumber);
                    if (!string.IsNullOrEmpty(userName))
                        searchKeyValue.Add("UserName", userName);

                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                    //whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "ClickToCallCampaignId", ColumnValue = 0 });
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "CtcCdrId", ColumnValue = 0 });
                    DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };

                    string where = "";

                    if ((EnumUserRoles)user.RoleId == EnumUserRoles.Admin)
                    {
                        where = "UserId != 0";
                    }
                    else if (((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller) || ((EnumUserRoles)user.RoleId == EnumUserRoles.User))
                    {
                        IEnumerable<int> userIds = await usersService.GetUserIdsByParentId(user.UserId);
                        string userIdsString = string.Join(", ", userIds); // Convert to comma-separated string
                        where = $"UserId IN ({userIdsString})";
                    }
                    else
                    {
                        where = $"UserId = {user.UserId}";   // for agent
                    }

                    DataSourceResult result = await ctcCampaignReportService.GetListForGrid(request, where);
                    ViewBag.TotalRows = result.Total;
                    if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return PartialView("_IndexGrid", result.Data);
                    }
                    return PartialView("_IndexGrid", result.Data);
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return Redirect("Index");
            }
            return Redirect("Index");
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Updates Campaign status either Start or Stop
        /// </summary>
        /// <param name="clickToCallCampaignId"></param>
        /// <param name="actionToPerform"></param>
        /// <returns></returns> 
        [HttpPost]
        public async Task<IActionResult> UpdateCampaign(int ctcCdrId, int actionToPerform)
        {
            try
            {
                var updateResult = await ctcCampaignReportService.UpdateCampaignStatus(ctcCdrId, actionToPerform);

                if (updateResult <= 0)
                {
                    return Json(new { success = false, message = "Failed to update campaign status." });
                }

                var campaign = await ctcCampaignReportService.GetCTCByIdAsync(ctcCdrId);
                if (campaign == null)
                {
                    return Json(new { success = false, message = "Campaign not found." });
                }

                await ctcCampaignReportService.UpdateCTCAsync(campaign);

                string message = actionToPerform == 1
                    ? "Campaign started successfully!"
                    : "Campaign stopped successfully!";

                return Json(new { success = true, message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred: " + ex.Message });
            }
        }


        /// <summary>
        /// Author :  Mayuri
        /// This Method downloads the Campaign Report into a Zip file format
        /// </summary>
        /// <param name="actionToPerform"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportCampaignReport(int ctcCdrId)
        {
            try
            {
                var user = workContext.CurrentUser;
                // Fetch the CampaignReport data from the service
                var ReportList = ctcCampaignReportService.GetClickToCallCDRReport(ctcCdrId).ToList();

                if (ReportList.Count > 0)
                {
                    // Determine the number of CSV files needed based on the record count
                    int totalRecords = ReportList.Count;
                    int recordsPerFile = 100000; // Number of records per CSV file
                    int numFiles = (totalRecords + recordsPerFile - 1) / recordsPerFile; // Round up to ensure all records are covered

                    // Create a memory stream for the ZIP archive
                    var zipStream = new MemoryStream();
                    using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
                    {
                        // Loop to create and add each CSV file to the ZIP archive
                        for (int i = 0; i < numFiles; i++)
                        {
                            // Determine the range of records for the current CSV file
                            int startIndex = i * recordsPerFile;
                            int endIndex = Math.Min((i + 1) * recordsPerFile, totalRecords);
                            int numRecords = endIndex - startIndex;

                            // Create a CSV content for the current range of records
                            var csvContent = new StringBuilder();
                            csvContent.AppendLine("CallDateTime,ChannelNumber,AgentCallInitDateTime,AgentNumber,AgentCallStatus,ReceiverCallInitDateTime,ReceiverNumber,ReceiverCallStatus,Duration,CreditUsed");

                            for (int j = startIndex; j < endIndex; j++)
                            {
                                var item = ReportList[j];
                                csvContent.AppendLine($"{item.CallDateTime},{item.ChannelNumber},{item.AgentCallInitDateTime},{item.AgentNumber},{item.AgentCallStatus},{item.CallerCallInitDateTime},{item.CallerNumber},{item.CallerCallStatus},{item.CallerDuration},{item.CreditUsed}");
                            }

                            // Create a memory stream for the CSV content
                            byte[] csvBytes = Encoding.UTF8.GetBytes(csvContent.ToString());
                            MemoryStream csvStream = new MemoryStream(csvBytes);

                            // Add the CSV file to the ZIP archive
                            var entry = archive.CreateEntry($"{user.UserName}_ClickToCallCDR{i + 1}.csv");
                            using (var entryStream = entry.Open())
                            {
                                csvStream.Seek(0, SeekOrigin.Begin);
                                await csvStream.CopyToAsync(entryStream);
                            }
                        }
                    }

                    // Set the position of the zipStream to 0 before returning
                    zipStream.Seek(0, SeekOrigin.Begin);

                    // Return the ZIP archive as a file download
                    string fileName = $"{user.UserName}_ClickToCallCDR Report.zip";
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

        #region Campaign Detail Report
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>   
        [HttpGet]
        public async Task<IActionResult> CampaignDetailReport(int id)
        {
            TempData["CtcCdrId"] = id;
            //TempData["CampaignId"] = id;
            var user = workContext.CurrentUser;

            var userId = (EnumUserRoles)user.RoleId == EnumUserRoles.Agent
                ? (await usersService.GetParentIdByUserId(user.UserId))
                : user.UserId;

            var remarksList = await remarksService.GetActiveCTCRemarksList(userId);
            ViewBag.remarks = new SelectList(remarksList, "RemarkName", "RemarkName");
            return View();
        }
        private string Decrypt(string encryptedText)
        {
            var base64EncodedBytes = Convert.FromBase64String(encryptedText);
            return Encoding.UTF8.GetString(base64EncodedBytes);
        }

        //[HttpGet]
        //public async Task<IActionResult> CampaignDetailReport(int page = 1, int? rows = null)
        //{
        //    var user = workContext.CurrentUser;
        //    var encryptedCtcCdrId = HttpContext.Request.Query["CtcCdrId"].ToString();
        //    string ctcCdrId = string.IsNullOrEmpty(encryptedCtcCdrId) ? null : Decrypt(encryptedCtcCdrId);
        //    var number = HttpContext.Request.Query["Number"].ToString();
        //    var callerId = HttpContext.Request.Query["CallerId"].ToString();
        //    var callStatus = HttpContext.Request.Query["CallStatus"].ToString();
        //    var searchKeyValue = new Dictionary<string, string>();
        //    if (!string.IsNullOrEmpty(ctcCdrId))
        //    {
        //        searchKeyValue.Add("CtcCdrId", ctcCdrId);
        //    }
        //    if (!string.IsNullOrEmpty(number))
        //    {
        //        searchKeyValue.Add("Number", number);
        //    }
        //    if (!string.IsNullOrEmpty(callerId))
        //    {
        //        searchKeyValue.Add("CallerId", callerId);
        //    }
        //    if (!string.IsNullOrEmpty(callStatus))
        //    {
        //        searchKeyValue.Add("CallStatus", callStatus);
        //    }
        //    if (user != null)
        //    {
        //        var whereFilter = new List<DataSourceFilter>
        //    {
        //        new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 }
        //    };
        //        var request = new DataSourceRequest
        //        {
        //            Page = page,
        //            Rows = rows ?? 10,
        //            WhereFilter = whereFilter,
        //            SearchKeyValue = searchKeyValue,
        //        };
        //        var result = await ctcCampaignReportService.GetCTCReportListForGrid(request);
        //        ViewBag.TotalRows = result.Total;
        //        if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        //        {
        //            return PartialView("_CampaignDetailGrid", result.Data);
        //        }
        //        return PartialView("_CampaignDetailGrid", result.Data);
        //    }
        //    else
        //    {
        //        ErrorNotification("User Not Found", true);
        //        return PartialView("_CampaignDetailGrid");
        //    }
        //}


        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from ClickToCallMaster and Bind in MVC Gridview
        /// </summary>
        /// <param name="channelNumber"></param>
        /// <param name="callerNumber"></param>
        /// <param name="agentNumber"></param>
        /// <param name="agentCallStatus"></param>
        /// <param name="callerCallStatus"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return campaign report </returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetClickToCallCampaignReport(int page = 1, int? rows = null, string channelNumber = "", string callerNumber = "", string agentNumber = "", string agentCallStatus = "", string callerCallStatus = "", string fromDate = "", string toDate = "")
        {
            try
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                var user = workContext.CurrentUser;
             //   var campaignId = TempData.Peek("CampaignId");
                var ctcCdrId = TempData.Peek("CtcCdrId");

                if (user.UserId > 0)
                {
                    if (!string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
                        searchKeyValue.Add("DateBetween", fromDate + "|" + toDate);
                    if (!string.IsNullOrEmpty(channelNumber))
                        searchKeyValue.Add("ChannelNumber", channelNumber);
                    if (!string.IsNullOrEmpty(callerNumber))
                        searchKeyValue.Add("CallerNumber", callerNumber);
                    if (!string.IsNullOrEmpty(agentNumber))
                        searchKeyValue.Add("AgentNumber", agentNumber);
                    if (!string.IsNullOrEmpty(agentCallStatus))
                        searchKeyValue.Add("AgentCallStatus", agentCallStatus);
                    if (!string.IsNullOrEmpty(callerCallStatus))
                        searchKeyValue.Add("CallerCallStatus", callerCallStatus);

                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "CtcCdrId", ColumnValue = 0 });
                    //whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "ClickToCallId", ColumnValue = 0 });
                    DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };

                    string where = "";

                    //if (campaignId != null)
                    //{
                    //    where = "ClickToCallCampaignId=" + campaignId;
                    //}  
                    if (ctcCdrId != null)
                    {
                        where = "CtcCdrId=" + ctcCdrId;
                    }
                    else
                    {
                        where = "UserId=" + user.UserId;
                    }

                    if ((EnumUserRoles)user.RoleId == EnumUserRoles.Agent)
                    {
                        string AgentNumber = Utility.GetValidIndianFormatNumbers(user.MobileNumber);
                        where += " and AgentNumber='" + AgentNumber + "'";
                    }

                    DataSourceResult result = await ctcCampaignReportService.GetCDRListForGrid(request, where);
                    ViewBag.TotalRows = result.Total;

                    // Serialize the result data and store it in TempData for  Export method
                    TempData["Report"] = JsonConvert.SerializeObject(result.Data);
                    if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return PartialView("_CampaignDetailGrid", result.Data);
                    }
                    return PartialView("_CampaignDetailGrid", result.Data);
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return Redirect("Index");
            }
            return Redirect("Index");
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method downloads the CDR Report into a Zip file format
        /// </summary>     
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportCTCCDRReport()
        {
            try
            {
                var user = workContext.CurrentUser;
                string domainName = await manageAPIService.GetDomainNameAsync();
                // Fetch the CampaignReport data from the service
                //var ReportList = ctcCampaignReportService.GetCTCCDRReport(fromDate, toDate, user.UserId).ToList();

                // Deserialize the data from TempData
                //List<ClickToCallMaster> ReportList = new List<ClickToCallMaster>();
                List<CtcCdr> ReportList = new List<CtcCdr>();
                if (TempData["Report"] != null)
                {
                    ReportList = JsonConvert.DeserializeObject<List<CtcCdr>>(TempData["Report"].ToString());
                    //ReportList = JsonConvert.DeserializeObject<List<ClickToCallMaster>>(TempData["Report"].ToString());
                }

                if (ReportList.Count > 0)
                {
                    // Determine the number of CSV files needed based on the record count
                    int totalRecords = ReportList.Count;
                    int recordsPerFile = 100000; // Number of records per CSV file
                    int numFiles = (totalRecords + recordsPerFile - 1) / recordsPerFile; // Round up to ensure all records are covered

                    // Create a memory stream for the ZIP archive
                    var zipStream = new MemoryStream();
                    using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
                    {
                        // Loop to create and add each CSV file to the ZIP archive
                        for (int i = 0; i < numFiles; i++)
                        {
                            // Determine the range of records for the current CSV file
                            int startIndex = i * recordsPerFile;
                            int endIndex = Math.Min((i + 1) * recordsPerFile, totalRecords);
                            int numRecords = endIndex - startIndex;

                            // Create a CSV content for the current range of records
                            var csvContent = new StringBuilder();
                            csvContent.AppendLine("CallDateTime,ChannelNumber,AgentCallInitDateTime,AgentNumber,AgentCallStatus,ReceiverCallInitDateTime,ReceiverNumber,ReceiverCallStatus,Duration,CreditUsed,RequestId");

                            for (int j = startIndex; j < endIndex; j++)
                            {
                                var item = ReportList[j];
                                var requestIdUrl = $"{domainName}/TempRecordFile/{item.RequestId}";
                                csvContent.AppendLine($"{item.CallDateTime},{item.ChannelNumber},{item.AgentCallInitDateTime},{item.AgentNumber},{item.AgentCallStatus},{item.CallerCallInitDateTime},{item.CallerNumber},{item.CallerCallStatus},{item.CallerDuration},{item.CreditUsed},{requestIdUrl}");
                            }

                            // Create a memory stream for the CSV content
                            byte[] csvBytes = Encoding.UTF8.GetBytes(csvContent.ToString());
                            MemoryStream csvStream = new MemoryStream(csvBytes);

                            // Add the CSV file to the ZIP archive
                            var entry = archive.CreateEntry($"{user.UserName}_CTCCamaignReport{i + 1}.csv");
                            using (var entryStream = entry.Open())
                            {
                                csvStream.Seek(0, SeekOrigin.Begin);
                                await csvStream.CopyToAsync(entryStream);
                            }
                        }
                    }

                    // Set the position of the zipStream to 0 before returning
                    zipStream.Seek(0, SeekOrigin.Begin);

                    // Return the ZIP archive as a file download
                    string fileName = $"{user.UserName}_CTCCamaignReport.zip";
                    return File(zipStream, "application/zip", fileName, true);
                }
                else
                {
                    ErrorNotification("No data found.", true);
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred while exporting the file.", true);
                return RedirectToAction(nameof(Index));
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// It will Download the multiple selected record files
        /// </summary>
        /// <param name="requestId"></param>
        /// <returns></returns>
        public IActionResult DownloadMultiplePlayRecordingFile(List<string> requestId)
        {
            List<string> selectedFiles = requestId[0].ToString().Split(',').ToList();
            List<string> existingFiles = new List<string>();

            foreach (var file in selectedFiles)
            {
                string path = Path.Combine(webHostEnvironment.WebRootPath, StorageRoot, file);
                if (System.IO.File.Exists(path))
                {
                    existingFiles.Add(file);
                }
            }

            if (!existingFiles.Any())
            {
                ErrorNotification("No data found.", true);
                return RedirectToAction("Index"); // Replace with the appropriate action/view
            }

            string zipName = DateTime.Now.ToString("yyyy-MMM-dd-HHmmss") + ".zip";
            using (DotNetZip.ZipFile zip = new DotNetZip.ZipFile())
            {
                zip.AlternateEncodingUsage = ZipOption.Always;
                zip.AlternateEncoding = Encoding.UTF8;

                int index = 1;
                foreach (var file in existingFiles)
                {
                    string path = Path.Combine(webHostEnvironment.WebRootPath, StorageRoot, file);
                    string fileName = Path.GetFileName(file);
                    string entryName = fileName;

                    // Ensure unique entry names
                    while (zip.EntryFileNames.Contains(entryName))
                    {
                        entryName = $"{Path.GetFileNameWithoutExtension(fileName)}_{index}{Path.GetExtension(fileName)}";
                        index++;
                    }

                    zip.AddFile(path, ""); // Add to root of zip
                }

                using (MemoryStream memoryStream = new MemoryStream())
                {
                    zip.Save(memoryStream);
                    return File(memoryStream.ToArray(), "application/zip", zipName);
                }
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method downloads the Recording File 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult> DownloadPlayRecordingFile(string id)
        {
            try
            {
                string message = "";
                var path = Path.Combine(StorageRoot, id);
                if (!System.IO.File.Exists(path))
                {
                    //string pathForSaving = Path.Combine(StorageRoot, workContext.CurrentUser.UserName);                  
                    string pathForSaving = Path.Combine(StorageRoot);
                    message = asteriskServerService.DownloadRecordFile(pathForSaving, id).Result;

                    if (message.StartsWith("Success"))
                    {
                        SuccessNotification("File Downloaded Successfully.", true);
                        //SuccessNotification("DownloadRecordingFile::RecordingFileName :" + id + "; Response: " + message, true);
                    }
                    else
                    {
                        ErrorNotification("Download failed.", true);
                    }
                }
                else
                {
                    SuccessNotification("File Downloaded Successfully", true);
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return Redirect("Index");
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// Get Remarks Details by CDRId from RemarksInfo Table
        /// </summary>
        /// <param name="cDRId"></param>
        /// <param name="campaignId"></param>
        /// <param name="uniqueId"></param>
        /// <param name="agentNumber"></param>
        /// <param name="callerNumber"></param>
        /// <param name="channelNumber"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<JsonResult> GetRemarks(int cDRId, int campaignId, string uniqueId, string agentNumber, string callerNumber, string channelNumber)
        {
            try
            {
                IEnumerable<RemarksInfo> remarkEnumerableList = await remarksService.GetCTCRemarks(cDRId);
                List<RemarksInfo> remarkList = remarkEnumerableList.ToList();

                if (remarkList.Any())
                {
                    return Json(remarkList);
                }
                else
                {
                    return Json(new List<RemarksInfo>());
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, errorMessage = ex.Message });
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// It will add the Remarks into RemarksInfo Table
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddRemark(IFormCollection form)
        {
            string remarkStatus = GetValueFromForm(form, "RemarksStatus");
            string remark = GetValueFromForm(form, "Remarks");
            var remarksReminder = GetValueFromForm(form, "RemarksReminder");
            string agentNumber = GetValueFromForm(form, "AgentNumber");
            string callerNumber = GetValueFromForm(form, "CallerNumber");
            string channelNumber = GetValueFromForm(form, "ChannelNumber");
            string uniqueId = GetValueFromForm(form, "UniqueId");
            var campaignId = GetIntValueFromForm(form, "CampaignId");
            var cDRId = GetIntValueFromForm(form, "CDRId");
            var userid = workContext.CurrentUser.UserId;

            try
            {
                if (!await remarksService.IsRemarksExistByCDRId(cDRId, (int)EnumProducts.ClickToCall))
                {
                    RemarksInfo remarksInfo = new RemarksInfo
                    {
                        CDRId = cDRId,
                        CampaignId = campaignId,
                        Remarks = !string.IsNullOrEmpty(remark.Trim()) ? remark.Trim() : "NA",
                        UserId = userid,
                        RemarksDate = DateTime.Now,
                        RemarksStatus = remarkStatus,
                        ProductId = (int)EnumProducts.ClickToCall,
                        RemarksReminder = string.IsNullOrEmpty(remarksReminder) ? (DateTime?)null : Convert.ToDateTime(remarksReminder),
                        UniqueId = uniqueId,
                        AgentNumber = agentNumber.Trim(),
                        CallerNumber = callerNumber.Trim(),
                        ChannelNumber = channelNumber.Trim(),
                    };
                    await remarksService.AddRemarksInfo(remarksInfo);
                    TempData["SuccessMsg"] = "Remark Added Successfully..";
                }
                else
                {
                    TempData["ErrorMSG"] = "Remarks Already Exists!!";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
            }
            return Json(new { success = true });
        }

        /// <summary>
        /// Author :  Mayuri
        /// Delete RemarkDetailsByRemarksInfoId from RemarksInfo Table
        /// </summary>
        /// <param name="remarksInfoId"></param>
        /// <returns></returns>
        public async Task<string> DeleteRemark(int remarksInfoId)
        {
            string message = string.Empty;
            try
            {
                var result = await remarksService.DeleteRemarkAsync(remarksInfoId);
                if (result != 0)
                {
                    message = "Success# Remark Deleted SuccessFully !!";
                    SuccessNotification(message, true);
                }
                else
                {
                    message = "Error# Occured while we are deleting Remark !!";
                    SuccessNotification(message, true);
                }
            }
            catch (Exception ex)
            {
                message = ex.Message;
                ErrorNotification("Error#" + message);
            }
            return message;
        }

        #endregion
    }
}
