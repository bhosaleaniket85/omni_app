using Ionic.Zip;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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
    public class ClickToCallCDRController(ICTCCampaignReportService ctcCampaignReportService, IRemarksService remarksService, IUsersService usersService, IWorkContext workContext, IWebHostEnvironment webHostEnvironment, IAsteriskServerService asteriskServerService, IManageAPIService manageAPIService) : BaseController
    {
        #region Private method
        private string StorageRoot
        {
            get { return Path.Combine(webHostEnvironment.WebRootPath, "TempRecordFile"); }
        }
        #endregion Private method

        #region CDR Report
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            var user = workContext.CurrentUser;

            var userId = (EnumUserRoles)user.RoleId == EnumUserRoles.Agent
                ? (await usersService.GetParentIdByUserId(user.UserId))
                : user.UserId;

            var remarksList = await remarksService.GetActiveCTCRemarksList(userId);
            ViewBag.remarks = new SelectList(remarksList, "RemarkName", "RemarkName");

            var channelsList = await ctcCampaignReportService.GetChannelNumbersList(user.RoleId, user.UserId);
            List<SelectListItem> channelsSelectList;
            if (((EnumUserRoles)user.RoleId == EnumUserRoles.Admin) || ((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller))
            {
                channelsSelectList = channelsList.Select(channel => new SelectListItem
                {
                    Value = channel.ChannelNumber.ToString(),
                    Text = $"{channel.ChannelNumber} ({channel.UserName})"
                }).ToList();
            }
            else
            {
                channelsSelectList = channelsList.Select(channel => new SelectListItem
                {
                    Value = channel.ChannelNumber.ToString(),
                    Text = channel.ChannelNumber.ToString()
                }).ToList();
            }
            ViewBag.ChannelsList = channelsSelectList;
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from ViewCTCCampaign view and Bind in MVC Gridview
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
        public virtual async Task<IActionResult> GetCTCCDRReport(int page = 1, int? rows = null, string channelNumber = "", string callerNumber = "", string agentNumber = "", string agentCallStatus = "", string callerCallStatus = "", string fromDate = "", string toDate = "")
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

                    DataSourceResult result = await ctcCampaignReportService.GetCDRListForGrid(request, where);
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
        /// This Method downloads the CDR Report into a Zip file format
        /// </summary>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportCTCCDRReport(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var user = workContext.CurrentUser;
                string domainName = await manageAPIService.GetDomainNameAsync();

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

                // Fetch the CampaignReport data from the service
                var reportList = (await ctcCampaignReportService.GetCTCCDRReport(fromDate, toDate, where)).ToList();

                if (reportList.Count > 0)
                {
                    int totalRecords = reportList.Count;
                    int recordsPerFile = 100000; // Number of records per CSV file
                    int numFiles = (totalRecords + recordsPerFile - 1) / recordsPerFile; // Round up to ensure all records are covered

                    // Create a memory stream for the ZIP archive
                    var zipStream = new MemoryStream();
                    using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
                    {
                        for (int i = 0; i < numFiles; i++)
                        {
                            int startIndex = i * recordsPerFile;
                            int endIndex = Math.Min((i + 1) * recordsPerFile, totalRecords);
                            int numRecords = endIndex - startIndex;

                            var csvContent = new StringBuilder();
                            csvContent.AppendLine("CallDateTime,ChannelNumber,AgentCallInitDateTime,AgentNumber,AgentCallStatus,CallerCallInitDateTime,CallerNumber,CallerCallStatus,CallerDuration,CreditUsed,RequestId");

                            for (int j = startIndex; j < endIndex; j++)
                            {
                                var item = reportList[j];
                                var requestIdUrl = $"{domainName}/TempRecordFile/{item.RequestId}";
                                csvContent.AppendLine($"{item.CallDateTime},{item.ChannelNumber},{item.AgentCallInitDateTime},{item.AgentNumber},{item.AgentCallStatus},{item.CallerCallInitDateTime},{item.CallerNumber},{item.CallerCallStatus},{item.CallerDuration},{item.CreditUsed},{requestIdUrl}");
                            }

                            byte[] csvBytes = Encoding.UTF8.GetBytes(csvContent.ToString());
                            MemoryStream csvStream = new MemoryStream(csvBytes);

                            var entry = archive.CreateEntry($"{user.UserName}ClickToCallCDR{i + 1}.csv");
                            using (var entryStream = entry.Open())
                            {
                                csvStream.Seek(0, SeekOrigin.Begin);
                                await csvStream.CopyToAsync(entryStream);
                            }
                        }
                    }

                    zipStream.Seek(0, SeekOrigin.Begin);

                    string fileName = $"{user.UserName}_ClickToCallCDR.zip";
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
        /// <returns></returns>
        //public FileResult DownloadMultiplePlayRecordingFile(List<string> requestId)
        //{
        //    List<string> selectedFile = new List<string>();
        //    foreach (var file in requestId[0].ToString().Split(','))
        //    {
        //        selectedFile.Add(file);
        //    }

        //    string zipName = DateTime.Now.ToString("yyyy-MMM-dd-HHmmss") + ".zip";

        //    using (DotNetZip.ZipFile zip = new DotNetZip.ZipFile())
        //    {
        //        zip.AlternateEncodingUsage = ZipOption.Always;
        //        zip.AlternateEncoding = Encoding.UTF8;

        //        int index = 1;
        //        foreach (var file in selectedFile)
        //        {
        //            string path = Path.Combine(webHostEnvironment.WebRootPath, StorageRoot, file);
        //            string fileName = Path.GetFileName(file);
        //            string entryName = fileName;

        //            // Check if the file already exists in the zip archive
        //            while (zip.EntryFileNames.Contains(entryName))
        //            {
        //                // If the file already exists, add a number to the filename to make it unique
        //                entryName = $"{Path.GetFileNameWithoutExtension(fileName)}_{index}{Path.GetExtension(fileName)}";
        //                index++;
        //            }

        //            zip.AddFile(path, entryName);
        //        }
        //        using (MemoryStream memoryStream = new MemoryStream())
        //        {
        //            zip.Save(memoryStream);
        //            return File(memoryStream.ToArray(), "application/zip", zipName);
        //        }
        //    }
        //}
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
