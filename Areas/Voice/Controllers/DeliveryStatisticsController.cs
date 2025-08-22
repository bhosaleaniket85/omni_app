using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json.Linq;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.OutboundModel.StatisticsModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using System.Linq.Dynamic.Core;
using System.Text;
using OmniApp.Domain.UserModels;
using System.IO.Compression;
using OmniApp.Domain.VoiceModels;
using OmniApp.Domain.Commons;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class DeliveryStatisticsController(IWorkContext workContext, IDbService dbService, IUsersService usersService, IDeliveryStatisticsVoiceService deliveryStatisticsVoiceService) : BaseController
    {
        #region Index Method 
        /// <summary>
        /// Author :Rahul
        /// </summary>
        /// This method for getting Delivery Statistics for admin,reseller,user 
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            int userId = workContext.CurrentUser.UserId;
            int userRoleId = workContext.CurrentUser.RoleId;

            var users = await usersService.GetUsersUserNamesByProductAsync(userId, userRoleId, (int)EnumProducts.Voice);

            ViewBag.Usernames = users.Select(u => new SelectListItem { Value = u.UserId.ToString(), Text = u.UserName }).ToList();
            return View();
        }

        #endregion

        #region To get the Delivery Statistics List for Admin,reseller and all
        /// <summary>
        /// Auhtor :Rahul
        /// Getting DeliveryStatistics List for Admin,reseller and all
        /// </summary>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="username"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> DeliveryStatisticsList(int page = 1, int? rows = null, string fromDate = "", string toDate = "", string username = "")
        {
            try
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (fromDate == "" && toDate == "")
                    return PartialView("_IndexGrid", Enumerable.Empty<DeliveryInfoStatus>().AsQueryable());

                if (!DateTime.TryParse(fromDate, out DateTime fromDateTime))
                    return BadRequest("Invalid From Date");

                if (!DateTime.TryParse(toDate, out DateTime toDateTime))
                    return BadRequest("Invalid To Date");

                if (fromDateTime != default(DateTime) && toDateTime != default(DateTime))
                {
                    searchKeyValue.Add("DateBetween", $"{fromDateTime:yyyy-MM-dd 00:00:00.000}|{toDateTime:yyyy-MM-dd 23:59:59.999}");
                }
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                    new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 }
                };
                List<long> userIdList = new List<long>(); // Initialize userIdList
                if (!string.IsNullOrWhiteSpace(username))
                {
                    var inputParts = username.Split(',').Select(x => x.Trim()).Where(x => !string.IsNullOrEmpty(x)).ToList();

                    // If all parts are numbers, treat them as user IDs
                    bool isAllNumeric = inputParts.All(x => long.TryParse(x, out _));

                    if (isAllNumeric)
                    {
                        userIdList = inputParts.Select(id => long.Parse(id)).ToList();
                    }
                    else
                    {
                        foreach (var uname in inputParts)
                        {
                            var user = await usersService.GetUserByUserNameAsync(uname);
                            if (user != null)
                                userIdList.Add(user.UserId);
                        }
                    }

                    if (userIdList.Any())
                        searchKeyValue["UserId"] = string.Join(",", userIdList);
                }

                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = (rows ?? 10),
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue,
                };
                DataSourceResult result = await deliveryStatisticsVoiceService.GetListForGrid(request);
                var usernames = new Dictionary<long, string>();
                foreach (var userId in userIdList)
                {
                    var user = await usersService.GetByIdAsync(userId);
                    usernames.Add(userId, user?.UserName ?? "Unknown");
                }
                ViewBag.Usernames = usernames;
                ViewBag.TotalRows = result.Total;
                return PartialView("_IndexGrid", result.Data);
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred.", true);
                return PartialView("_IndexGrid");
            }
        }
        #endregion

        #region To Export Delivery Statistics 
        /// <summary>
        /// Author :Rahul
        /// Export the DeliveryStatistics Download Report for Admin,reseller and all
        /// </summary>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="usernames"></param>
        /// <returns></returns>
        public async Task<IActionResult> ExportDeliveryStatistics(string fromDate, string toDate, string usernames)
        {
            try
            {
                DateTime fromDateTime = DateTime.Parse(fromDate).Date;
                DateTime toDateTime = DateTime.Parse(toDate).Date.AddDays(1).AddTicks(-1);

                List<string> usernameList = new();

                if (!string.IsNullOrWhiteSpace(usernames))
                {
                    var inputParts = usernames.Split(',')
                                              .Select(x => x.Trim())
                                              .Where(x => !string.IsNullOrEmpty(x))
                                              .ToList();

                    foreach (var value in inputParts)
                    {
                        if (long.TryParse(value, out _))
                        {
                            // ✅ It's numeric, use directly
                            usernameList.Add(value);
                        }
                        else
                        {
                            // ✅ It's a string username, resolve it
                            var user = await usersService.GetUserByUserNameAsync(value);
                            if (!string.IsNullOrWhiteSpace(user?.UserId.ToString()))
                                usernameList.Add(user.UserId.ToString());
                        }
                    }
                }

                var allData = new List<VoiceDailyDeliveryInfo>();

                if (usernameList.Any())
                {
                    var data = await deliveryStatisticsVoiceService.GetExportData(fromDateTime, toDateTime, usernameList);
                    if (data != null && data.Any())
                        allData.AddRange(data);
                }

                if (allData.Count == 0)
                {
                    ErrorNotification("No data found.", true);
                    return RedirectToAction("Index");
                }

                const int maxRowsPerFile = 1000000;
                var fileCounter = 1;
                var batchSize = allData.Count > maxRowsPerFile ? maxRowsPerFile : allData.Count;
                using (var memoryStream = new MemoryStream())
                {
                    using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                    {
                        for (int i = 0; i < allData.Count; i += batchSize)
                        {
                            var dataBatch = allData.Skip(i).Take(batchSize).ToList();
                            var csvContent = await GenerateCsvAsync(dataBatch);
                            var zipEntry = zipArchive.CreateEntry($"DeliveryStatistics_Part{fileCounter}.csv", CompressionLevel.Optimal);
                            fileCounter++;
                            using (var entryStream = zipEntry.Open())
                            using (var streamWriter = new StreamWriter(entryStream))
                            {
                                await streamWriter.WriteAsync(csvContent);
                            }
                        }
                    }
                    memoryStream.Position = 0;
                    return File(memoryStream.ToArray(), "application/zip", "DeliveryStatistics.zip");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred.", true);
                return PartialView("_IndexGrid");
            }
        }
        #endregion

        #region Public method
        #region mehtod to extract the DeliveryData
        /// <summary>
        /// Author :Rahul
        /// </summary>
        /// <param name="deliveryDataInfo"></param>
        /// <returns></returns>
        // Method to extract delivery statuses from json
        private List<DeliveryInfoStatus> ExtractDeliveryStatus(string deliveryDataInfo)
        {
            var callStatuses = new List<DeliveryInfoStatus>();

            if (!string.IsNullOrEmpty(deliveryDataInfo))
            {
                var jsonObject = JObject.Parse(deliveryDataInfo);
                var voiceSentBoxArray = jsonObject["DeliveryRoot"]?["VoiceSentBox"]?.ToObject<JArray>();

                if (voiceSentBoxArray != null)
                {
                    foreach (var item in voiceSentBoxArray)
                    {
                        var status = new DeliveryInfoStatus
                        {
                            CallStatus = item["CallStatus"].ToString(),
                            Count = item["Count"].ToObject<int>()
                        };
                        callStatuses.Add(status);
                    }
                }
            }

            return callStatuses;
        }
        #region method to extract xml data
        //private List<DeliveryInfoStatus> ExtractDeliveryStatus(string deliveryDataInfo)
        //{
        //    var callStatuses = new List<DeliveryInfoStatus>();

        //    if (!string.IsNullOrEmpty(deliveryDataInfo))
        //    {
        //        var xmlDoc = new XmlDocument();
        //        xmlDoc.LoadXml(deliveryDataInfo);

        //        foreach (XmlNode voicesentboxNode in xmlDoc.SelectNodes("//voicesentbox"))
        //        {
        //            var status = new DeliveryInfoStatus
        //            {
        //                CallStatus = voicesentboxNode.Attributes["CallStatus"].Value,
        //                Count = int.Parse(voicesentboxNode.Attributes["Count"].Value)
        //            };
        //            callStatuses.Add(status);
        //        }
        //    }
        //    return callStatuses;
        //}
        #endregion
        #endregion
        private async Task<string> GetUsernameByUserIdAsync(int userId)
        {
            var user = await usersService.GetByIdAsync(userId);
            return user?.UserName ?? "Unknown";
        }
        #endregion

        #region CSV method 
        /// <summary>
        /// Auhtor :Rahul
        /// </summary>
        /// <param name="allData"></param>
        /// <returns></returns>
        // Method to generate CSV content
        private async Task<string> GenerateCsvAsync(List<VoiceDailyDeliveryInfo> allData)
        {
            var sb = new StringBuilder();
            // Generate CSV header
            sb.AppendLine("Username,Date,TotalCost,Answered,Blocked,Busy,Rejected,NoAnswer,Pending,Others,Total");

            // Generate CSV rows
            foreach (var item in allData)
            {
                var callStatuses = ExtractDeliveryStatus(item.DeliveryDataInfo);

                var answeredCount = callStatuses.Where(ds => ds.CallStatus == "Answered").Sum(ds => ds.Count);
                var blockedCount = callStatuses.Where(ds => ds.CallStatus == "Blocked").Sum(ds => ds.Count);
                var busyCount = callStatuses.Where(ds => ds.CallStatus == "Busy").Sum(ds => ds.Count);
                var rejectedCount = callStatuses.Where(ds => ds.CallStatus == "Rejected").Sum(ds => ds.Count);
                var noAnswerCount = callStatuses.Where(ds => ds.CallStatus == "NoAnswer").Sum(ds => ds.Count);
                var pendingCount = callStatuses.Where(ds => ds.CallStatus == "Pending").Sum(ds => ds.Count);

                // Calculate count for 'Others' (statuses not explicitly listed)
                var othersCount = callStatuses
                    .Where(ds => !new[] { "Answered", "Blocked", "Busy", "Rejected", "NoAnswer", "Pending" }.Contains(ds.CallStatus))
                    .Sum(ds => ds.Count);

                var totalCount = answeredCount + blockedCount + busyCount + rejectedCount + noAnswerCount + pendingCount + othersCount;
                var username = await GetUsernameByUserIdAsync(item.UserId);

                sb.AppendLine($"{username},{item.DateTimeStamp},{item.TotalCost},{answeredCount},{blockedCount},{busyCount},{rejectedCount},{noAnswerCount},{pendingCount},{othersCount},{totalCount}");
            }

            return sb.ToString();
        }
        #endregion

        #region Delivery StatisticsList for User only
        /// <summary>
        /// Author :Rahul
        /// This method used for ( USers ) to get the Delivery StatisticsList
        /// </summary>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> UserDeliveryStatisticsList(int page = 1, int? rows = null, string fromDate = "", string toDate = "")
        {
            try
            {
                var user = workContext.CurrentUser;
                if (user == null)
                {
                    ErrorNotification("User Not Found", true);
                    return PartialView("_IndexGrid");
                }
                IDictionary<long, string> usernames = new Dictionary<long, string>
                {
                    { user.UserId, user.UserName }
                };
                if (!string.IsNullOrEmpty(fromDate))
                {
                    fromDate = $"{fromDate} 00:00:00.000";
                }
                if (!string.IsNullOrEmpty(toDate))
                {
                    toDate = $"{toDate} 23:59:59.999";
                }
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
                {
                    searchKeyValue.Add("DateBetween", $"{fromDate}|{toDate}");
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
                DataSourceResult result = await deliveryStatisticsVoiceService.GetListForGrid(request);
                ViewBag.Usernames = usernames;
                ViewBag.TotalRows = result.Total;
                return PartialView("_IndexGrid", result.Data);
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred.", true);
                return PartialView("_IndexGrid");
            }
        }
        #endregion

        #region To Export DeliveryStatistics for User
        /// <summary>
        /// Author :Rahul
        /// This method used for ( Users ) to Export DeliveryStatistics  data 
        /// </summary>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <returns></returns>
        public async Task<IActionResult> UserExportDeliveryStatistics(string fromDate, string toDate)
        {
            try
            {
                var userId = workContext.CurrentUser?.UserId;
                if (userId == null)
                {
                    return BadRequest("Current user ID is not available.");
                }
                DateTime fromDateTime = DateTime.Parse(fromDate).Date;
                DateTime toDateTime = DateTime.Parse(toDate).Date.AddDays(1).AddTicks(-1);
                var allData = new List<VoiceDailyDeliveryInfo>();
                var data = await deliveryStatisticsVoiceService.GetUserExportData(fromDateTime, toDateTime, userId.Value);
                allData.AddRange(data);
                if (allData.Count == 0)
                {
                    ErrorNotification("No data found.", true);
                    return RedirectToAction("Index");
                }
                const int maxRowsPerFile = 1000000;
                var fileCounter = 1;
                var batchSize = allData.Count > maxRowsPerFile ? maxRowsPerFile : allData.Count;
                using (var memoryStream = new MemoryStream())
                {
                    using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                    {
                        for (int i = 0; i < allData.Count; i += batchSize)
                        {
                            var dataBatch = allData.Skip(i).Take(batchSize).ToList();
                            var csvContent = await GenerateCsvAsync(dataBatch);
                            var zipEntry = zipArchive.CreateEntry($"UserDeliveryStatistics_Part{fileCounter}.csv", CompressionLevel.Optimal);
                            fileCounter++;
                            using (var entryStream = zipEntry.Open())
                            using (var streamWriter = new StreamWriter(entryStream))
                            {
                                await streamWriter.WriteAsync(csvContent);
                            }
                        }
                    }
                    memoryStream.Position = 0;
                    return File(memoryStream.ToArray(), "application/zip", "UserDeliveryStatistics.zip");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
                return PartialView("_IndexGrid");
            }
        }
        #endregion
    }
}
