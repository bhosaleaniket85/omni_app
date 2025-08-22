using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Services.RepoInterfaces;
using Microsoft.AspNetCore.Authorization;
using OmniApp.Core.Utilities;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.Commons;
using OmniApp.Services.RepoServices;
using NonFactors.Mvc.Lookup;
using OmniApp.Data.Services;
using OmniApp.UI.Models;
using System.IO.Compression;
using System.Text;
using Org.BouncyCastle.Asn1.Ocsp;
using MediatR;
using System.Linq.Dynamic.Core;
using OmniApp.Domain.UserModels;
using OmniApp.UI.Controllers;
using OmniApp.Services.LoggerService;


namespace OmniApp.UI.Areas.SMS.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class DeliveryMISController(IDeliveryStatisticsService deliveryService, IUsersService usersService, IWorkContext workContext,IDbService dbService,INLogService nLogService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }


        #region Delivery MIS Count report

        /// <summary>
        /// Author : Amey
        /// Retrieves a list of delivery statistics based on the provided filters and pagination parameters.
        /// </summary>
        /// <param name="startDate">The start date filter in string format.</param>
        /// <param name="endDate">The end date filter in string format.</param>
        /// <param name="username">The username filter for filtering deliveries by user.</param>
        public async Task<IActionResult> DeliveryMISGridList(int page = 1, int? rows = null, string startDate = "", string endDate = "", string username = "", bool isRedirected = false)
        {
            ViewBag.IsRedirected = isRedirected;
            nLogService.Info("DeliveryMISGridList called.", typeof(DeliveryMISController));
            nLogService.Info($"Parameters: page={page}, rows={rows}, startDate={startDate}, endDate={endDate}, username={username}, isRedirected={isRedirected}", typeof(DeliveryMISController));

            try
            {
                if (string.IsNullOrWhiteSpace(startDate) || string.IsNullOrWhiteSpace(endDate))
                {
                    nLogService.Info("StartDate or EndDate is empty. Returning empty result.", typeof(DeliveryMISController));
                    return PartialView("_IndexGrid", Enumerable.Empty<DeliveryStatisticModel>());
                }

                DateTime fromDate = DateTime.Parse(startDate);
                DateTime toDate = DateTime.Parse(endDate);
                nLogService.Info($"Parsed Dates - From: {fromDate}, To: {toDate}", typeof(DeliveryMISController));

                string fromDateSql = Helper.GetSqlDateTime(fromDate, DateConvertFormat.BeginingOfDay);
                string toDateSql = Helper.GetSqlDateTime(toDate, DateConvertFormat.EndOfDay);
                nLogService.Info($"Converted SQL Dates - FromDateSql: {fromDateSql}, ToDateSql: {toDateSql}", typeof(DeliveryMISController));

                int userId;

                if (!string.IsNullOrEmpty(username))
                {
                    nLogService.Info($"Fetching userId for username: {username}", typeof(DeliveryMISController));
                    var userEntity = await usersService.GetUserIdByName(username);

                    if (userEntity != null)
                    {
                        userId = userEntity.UserId;
                        nLogService.Info($"Found userId: {userId} for username: {username}", typeof(DeliveryMISController));
                    }
                    else
                    {
                        nLogService.Warn($"Username not found: {username}. Returning empty result.", typeof(DeliveryMISController));
                        return PartialView("_IndexGrid", Enumerable.Empty<DeliveryStatisticModel>());
                    }
                }
                else
                {
                    userId = workContext.CurrentUser.UserId;
                    nLogService.Info($"No username provided. Using current userId: {userId}", typeof(DeliveryMISController));
                }

                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                {
                    searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                    nLogService.Info($"Search Date Range Filter: {startDate}|{endDate}", typeof(DeliveryMISController));
                }

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
        {
            new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId.ToString() }
                };

                nLogService.Info("Created filter with UserId.", typeof(DeliveryMISController));

                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue
                };

                nLogService.Info($"Sending DataSourceRequest: Page={request.Page}, Rows={request.Rows}", typeof(DeliveryMISController));

                var result = await deliveryService.GetListForGridDeliveryInfo(request, userId, fromDateSql, toDateSql);

                ViewBag.TotalRows = result.Total;
                nLogService.Info($"Data fetched successfully. Total Rows: {result.Total}", typeof(DeliveryMISController));

                bool isAjax = HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest";
                nLogService.Info($"Is AJAX Request: {isAjax}", typeof(DeliveryMISController));

                return PartialView("_IndexGrid", result.Data);
            }
            catch (Exception ex)
            {
                nLogService.Error("Exception in DeliveryMISGridList: " + ex.ToString(), typeof(DeliveryMISController));
                return View("Error");
            }
        }


        #endregion


        #region Autocomplete Username

        /// <summary>
        /// Author : Amey
        /// Retrieves JSON data representing people based on the provided filter or Autocomplete name suggestions.
        /// </summary>
        /// <param name="filter">Filter criteria for retrieving people data.</param>
        /// <returns>JSON data representing people.</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(dbService,workContext);
            lookup.Filter = filter;
            return Json(lookup.GetData());
        }

        #endregion


        #region For Delivery Detailed  Report 

        /// <summary>
        /// Author: [Amey]
        /// Exports delivery statistics report within a specified date range.
        /// </summary>
        /// <param name="startDate">The start date for the report in string format.</param>
        /// <param name="endDate">The end date for the report in string format.</param>
        /// <param name="username">Optional: The username to filter delivery statistics by user.</param>
        [HttpGet]
        public virtual async Task<IActionResult> DeliveryInfoList(int page = 1, string fromdate = "", string todate = "", string deliverystatus = "", string username = "", int? rows = null)
        {
            try
            {
                ViewBag.Fromdate = fromdate;
                ViewBag.Todate = todate;
                ViewBag.DeliveryStatus = deliverystatus;
                ViewBag.Username = username;

                if (string.IsNullOrEmpty(fromdate))
                    fromdate = HttpContext.Session.GetString("fromdate");
                if (string.IsNullOrEmpty(todate))
                    todate = HttpContext.Session.GetString("todate");
                if (string.IsNullOrEmpty(deliverystatus))
                    deliverystatus = HttpContext.Session.GetString("deliverystatus");

                HttpContext.Session.SetString("fromdate", fromdate);
                HttpContext.Session.SetString("todate", todate);
                HttpContext.Session.SetString("deliverystatus", deliverystatus);

                if (string.IsNullOrWhiteSpace(fromdate) || string.IsNullOrWhiteSpace(todate))
                    return PartialView("_DeliveryIndex", Enumerable.Empty<DeliveryStatisticModel>());

                DateTime fromDate = DateTime.Parse(fromdate);
                DateTime toDate = DateTime.Parse(todate);

                string fromDateSql = Helper.GetSqlDateTime(fromDate, DateConvertFormat.BeginingOfDay);
                string toDateSql = Helper.GetSqlDateTime(toDate, DateConvertFormat.EndOfDay);

                var currentUser = workContext.CurrentUser;
                int userId;

                if (!string.IsNullOrEmpty(username))
                {
                    var validresult = await ValidateParentAndItsChildUserAccessAsync(username);
                    if (validresult.Success)
                    {
                        userId = validresult.User.UserId;
                    }
                    else
                    {
                        return validresult.RedirectResult;
                    }
                }
                else if (TempData["UserId"] != null)
                {
                    userId = (int)TempData["UserId"];
                }
                else
                {
                    userId = currentUser.UserId;
                }

                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(deliverystatus))
                    searchKeyValue.Add("DeliveryStatus", deliverystatus);
                if (!string.IsNullOrEmpty(fromdate) && !string.IsNullOrEmpty(todate))
                    searchKeyValue.Add("DateBetween", fromdate + "|" + todate);

                TempData["DeliveryStatus"] = deliverystatus;
                TempData["Fromdate"] = fromdate;
                TempData["UserId"] = userId;
                TempData["Username"] = username;

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
        {
            new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId.ToString() }
        };

                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue
                };

                var result = await deliveryService.GetListForInternalReport(request);
                ViewBag.TotalRows = result.Total;

                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return PartialView("_DeliveryGrid", result.Data);

                return PartialView("_DeliveryIndex", result.Data);
            }
            catch (Exception ex)
            {
                Console.WriteLine("An error occurred: " + ex.Message);
                return View("Error");
            }
        }

        #endregion


        #region For Export CSV File

        /// <summary>
        /// Exports delivery statistics to a CSV file within a specified date range.
        /// </summary>
        /// <param name="startDate">The start date for the report.</param>
        /// <param name="endDate">The end date for the report.</param>
        /// <param name="username">Optional: The username to filter delivery statistics by user.</param>
        [HttpPost]
        public async Task<IActionResult> ExportCSV(string startDate, string endDate, string username = "")
        {
            try
            {
                if (string.IsNullOrWhiteSpace(startDate) || string.IsNullOrWhiteSpace(endDate))
                {
                    return BadRequest("Invalid date range.");
                }
                if (!DateTime.TryParse(startDate, out DateTime fromDate) || !DateTime.TryParse(endDate, out DateTime toDate))
                {
                    return BadRequest("Invalid date format.");
                }
                string fromDateSql = Helper.GetSqlDateTime(fromDate, DateConvertFormat.BeginingOfDay);
                string toDateSql = Helper.GetSqlDateTime(toDate, DateConvertFormat.EndOfDay);
                int userId;
                if (!string.IsNullOrEmpty(username))
                {
                    var userEntity = await usersService.GetUserIdByName(username);
                    if (userEntity == null)
                    {
                        return BadRequest("User not found.");
                    }
                    userId = userEntity.UserId;
                }
                else
                {
                    userId = workContext.CurrentUser.UserId;
                }
                var searchKeyValue = new Dictionary<string, string>
                {
                    { "DateBetween", $"{startDate}|{endDate}" }
                };
                var whereFilter = new List<DataSourceFilter>
                {
                    new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId.ToString() }
                };
                var request = new DataSourceRequest
                {
                    Page = 1,
                    Rows = int.MaxValue, // Fetch all rows for export
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue
                };
                var result = await deliveryService.GetListForGridDeliveryInfo(request, userId, fromDateSql, toDateSql);
                if (result == null || result.Data == null || !result.Data.Any())
                {
                    return BadRequest("No data found.");
                }
                var csvContent = new StringBuilder();
                csvContent.AppendLine("ReceivedDate,Delivered,Undelivered,Expired,Sent,Rejected,Other,TotalSubmit");
                foreach (var item in result.Data.Cast<DeliveryStatisticModel>())
                {
                    csvContent.AppendLine($"{item.ReceivedDate},{item.Delivered},{item.Undelivered},{item.Expired},{item.Sent},{item.Rejected},{item.Other},{item.TotalSubmit}");
                }
                byte[] csvBytes = Encoding.UTF8.GetBytes(csvContent.ToString());
                using (var memoryStream = new MemoryStream())
                {
                    using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                    {
                        var fileName = $"DeliveryReport_{DateTime.Now:ddMMMyyyy}.csv";
                        var zipEntry = archive.CreateEntry(fileName, CompressionLevel.Fastest);

                        using (var zipStream = zipEntry.Open())
                        {
                            zipStream.Write(csvBytes, 0, csvBytes.Length);
                        }
                    }
                    string base64Zip = Convert.ToBase64String(memoryStream.ToArray());
                    return Json(new { success = true, FileName = "DeliveryMISReport.zip", FileContent = base64Zip });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error exporting CSV file: {ex.Message}");
                return StatusCode(500, $"An error occurred while exporting CSV file: {ex.Message}");
            }
        }

        #endregion



    }
}


