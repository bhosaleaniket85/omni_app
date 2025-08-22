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

namespace OmniApp.UI.Areas.IVR.Controllers
{
    [Authorize]
    [Area("IVR")]
    [Route("[area]/[controller]/[action]")]
    public class IVRCDRReportController(IIVRCDRReportService iVRCDRReportService, IRemarksService remarksService, IResourceFilesService resourceFilesService, IWorkContext workContext, IAsteriskServerService asteriskServerService, IUsersService usersService, IBlackListNumbersService blackListNumbersService, IWebHostEnvironment webHostEnvironment, IManageAPIService manageAPIService) : BaseController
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
            var channelsList = await iVRCDRReportService.GetActiveChannelsList(user.UserId);

            List<SelectListItem> channelsSelectList;
            //if (((EnumUserRoles)user.RoleId == EnumUserRoles.Admin) || ((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller))
            //{
            //    channelsSelectList = channelsList.Select(channel => new SelectListItem
            //    {
            //        Value = channel.ChannelNumber.ToString(),
            //        Text = $"{channel.ChannelNumber} ({channel.UserName})"
            //    }).ToList();
            //}
            //else
            //{
            //    channelsSelectList = channelsList.Select(channel => new SelectListItem
            //    {
            //        Value = channel.ChannelNumber.ToString(),
            //        Text = channel.ChannelNumber.ToString()
            //    }).ToList();
            //}
            if (((EnumUserRoles)user.RoleId == EnumUserRoles.Admin) || ((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller))
            {
                channelsSelectList = channelsList.Select(channel => new SelectListItem
                {
                    Value = channel.CampaignId.ToString(),
                    Text = $"{channel.CampaignId} ({channel.UserName})"
                }).ToList();
            }
            else
            {
                channelsSelectList = channelsList.Select(channel => new SelectListItem
                {
                    Value = channel.CampaignId.ToString(),
                    Text = channel.CampaignId.ToString()
                }).ToList();
            }
            ViewBag.ChannelsList = channelsSelectList;

            var remarks = await remarksService.GetActiveRemarksList(user.UserId);
            var remarkslst = new SelectList(remarks, "UserId", "RemarkName");
            ViewBag.RemarksStatus = remarkslst;

            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from IVRCDR Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="ivrChannel"></param>
        /// <param name="caller"></param>
        /// <param name="destination"></param>
        /// <param name="disposition"></param>
        /// <param name="remarksStatus"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return CDRReport </returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetIVRCDRReport(int page = 1, int? rows = null, string ivrChannel = "", string caller = "", string destination = "", string disposition = "", string remarksStatus = "", string fromDate = "", string toDate = "")
        {
            try
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                var user = workContext.CurrentUser;

                if (user.UserId > 0)
                {
                    if (!string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
                        searchKeyValue.Add("DateBetween", fromDate + "|" + toDate);
                    if (!string.IsNullOrEmpty(ivrChannel))
                        searchKeyValue.Add("IVRChannel", ivrChannel);
                    if (!string.IsNullOrEmpty(caller))
                        searchKeyValue.Add("Caller", caller);
                    if (!string.IsNullOrEmpty(destination))
                        searchKeyValue.Add("Destination", destination);
                    if (!string.IsNullOrEmpty(disposition))
                        searchKeyValue.Add("Disposition", disposition);

                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();

                    //if ((EnumUserRoles)user.RoleId == EnumUserRoles.Admin)
                    //{
                    //    // Admin: See all data
                    //    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = "0" });
                    //}
                    //else if ((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller)
                    //{
                    //    // Reseller: See own data and their users' data
                    //    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = $"(ParentId = {user.UserId} OR UserId = {user.UserId})" });
                    //}
                    //else if ((EnumUserRoles)user.RoleId == EnumUserRoles.User)
                    //{
                    //    // User: See only their own data
                    //    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
                    //}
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

                    DataSourceResult result = await iVRCDRReportService.GetListForGrid(request, where);
                    //DataSourceResult result = await iVRCDRReportService.GetListForGrid(request);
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
        public async Task<IActionResult> ExportIVRCDRReport(DateTime fromDate, DateTime toDate)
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
                else if ((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller || (EnumUserRoles)user.RoleId == EnumUserRoles.User)
                {
                    IEnumerable<int> userIds = await usersService.GetUserIdsByParentId(user.UserId);
                    string userIdsString = string.Join(", ", userIds); // Convert to comma-separated string
                    where = $"UserId IN ({userIdsString})";
                }
                else
                {
                    where = $"UserId = {user.UserId}";   // for agent
                }
                // Fetch the IVRCDR data from the service
                var reportList = (await iVRCDRReportService.GetIVRCDRReport(fromDate, toDate, where)).ToList();

                if (reportList.Count > 0)
                {
                    // Determine the number of CSV files needed based on the record count
                    int totalRecords = reportList.Count;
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
                            csvContent.AppendLine("CallDateTime,IVRChannel,Caller,Circle,Operator,Duration,BilledSeconds,BilledPulsesTollFree,BilledPulses,Destination,Disposition,CallRecordingFileId");

                            for (int j = startIndex; j < endIndex; j++)
                            {
                                var item = reportList[j];
                                var callRecordingFileIdUrl = $"{domainName}/TempRecordFile/{item.CallRecordingFileId}";
                                csvContent.AppendLine($"{item.CallDateTime},{item.IVRChannel},{item.Caller},{item.Circle},{item.Operator},{item.Duration},{item.BilledSeconds},{item.BilledPulsesTollFree},{item.BilledPulses},{item.Destination},{item.Disposition},{callRecordingFileIdUrl}");
                            }

                            // Create a memory stream for the CSV content
                            byte[] csvBytes = Encoding.UTF8.GetBytes(csvContent.ToString());
                            MemoryStream csvStream = new MemoryStream(csvBytes);

                            // Add the CSV file to the ZIP archive
                            var entry = archive.CreateEntry($"{user.UserName}Report_{i + 1}.csv");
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
                    string fileName = $"{user.UserName}_CDR Report.zip";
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
        /// This Method Blocks the Numbers into blackList numbers
        /// </summary>
        /// <param name="number"></param>
        /// <returns></returns>
        public async Task<IActionResult> BlockNumber(string number)
        {
            try
            {
                var userId = workContext.CurrentUser.UserId;
                string formattedNumber = Utility.GetValidIndianFormatNumbers(number);

                bool isBlocked = await blackListNumbersService.BlackListNumberExistByUserId(formattedNumber, userId);

                if (!isBlocked)
                {
                    BlacklistNumbers objNumber = new BlacklistNumbers
                    {
                        Number = formattedNumber,
                        UserId = userId,
                        CreatedDate = DateTime.Now
                    };

                    await blackListNumbersService.AddAsync(objNumber);
                    return Json(new { success = true, message = "Number blocked successfully.", isBlocked = false });
                }
                else
                {
                    return Json(new { success = false, message = "Number already blocked.", isBlocked = true });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error blocking number: {ex.Message}" });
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
                IEnumerable<RemarksInfo> remarkEnumerableList = await remarksService.GetRemarks(cDRId);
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
        public async Task<IActionResult> AddRemark(IFormCollection form)
        {
            string remarkStatus = GetValueFromForm(form, "RemarksStatus");
            string remark = GetValueFromForm(form, "Remarks");
            var remarksReminder = GetValueFromForm(form, "RemarksReminder");
            string agentNumber = GetValueFromForm(form, "AgentNumber");
            string callerNumber = GetValueFromForm(form, "CallerNumber");
            string channelNumber = GetValueFromForm(form, "ChannelNumber");
            string uniqueId = GetValueFromForm(form, "UniqueId");
            var cDRId = GetIntValueFromForm(form, "CDRId");
            var userid = workContext.CurrentUser.UserId;

            try
            {
                if (!await remarksService.IsRemarksExistByCDRId(cDRId,(int)EnumProducts.IVR))
                {
                    RemarksInfo remarksInfo = new RemarksInfo
                    {
                        CDRId = cDRId,
                        CampaignId = 1,     // HardCoded passed
                        Remarks = !string.IsNullOrEmpty(remark.Trim()) ? remark.Trim() : "NA",
                        UserId = userid,
                        RemarksDate = DateTime.Now,
                        RemarksStatus = remarkStatus,
                        ProductId = (int)EnumProducts.IVR,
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

        /// <summary>
        /// Author :  Mayuri
        /// It will Download the multiple selected sound files
        /// </summary>
        /// <param name="callRecordingFileId"></param>
        /// <returns></returns>
        public FileResult DownloadMultiplePlayRecordingFile(List<string> callRecordingFileId)
        {
            List<string> selectedFile = new List<string>();
            foreach (var file in callRecordingFileId[0].ToString().Split(','))
            {
                selectedFile.Add(file);
            }

            string zipName = DateTime.Now.ToString("yyyy-MMM-dd-HHmmss") + ".zip";
            string soundFileFolder = Path.Combine(webHostEnvironment.WebRootPath, "IVRsoundfileDownload");

            // Create the folder if it doesn't exist
            if (!Directory.Exists(soundFileFolder))
            {
                Directory.CreateDirectory(soundFileFolder);
            }

            HashSet<string> addedEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // to track zip entries

            using (DotNetZip.ZipFile zip = new DotNetZip.ZipFile())
            {
                zip.AlternateEncodingUsage = ZipOption.Always;
                zip.AlternateEncoding = Encoding.UTF8;

                foreach (var file in selectedFile.Distinct())
                {
                    string sourcePath = Path.Combine(webHostEnvironment.WebRootPath, StorageRoot, file);
                    string fileName = Path.GetFileName(file);
                    string destinationPath = Path.Combine(soundFileFolder, fileName);

                    // Copy the file if not already present
                    if (!System.IO.File.Exists(destinationPath))
                    {
                        System.IO.File.Copy(sourcePath, destinationPath, true);
                    }

                    // Skip if this file name was already added to the zip
                    if (addedEntries.Contains(fileName))
                        continue;

                    // Add file and mark as added
                    zip.AddFile(destinationPath, "");
                    addedEntries.Add(fileName);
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
        /// It will Download the Recorded sound file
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
                    string pathForSaving = Path.Combine(StorageRoot);
                    message = asteriskServerService.DownloadRecordFile(pathForSaving, id).Result;

                    if (message.StartsWith("Success"))
                    {
                        SuccessNotification("File Downloaded Successfully.", true);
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
        #endregion
    }
}