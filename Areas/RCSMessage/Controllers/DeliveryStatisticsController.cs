using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.RCSModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using Serilog;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Authorize]
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class DeliveryStatisticsController(IRCSDeliveryStatisticsService deliveryService, IUsersService usersService, IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        public static bool AreDatesInSameMonth(DateTime fromDate, DateTime toDate)
        {
            return fromDate.Year == toDate.Year && fromDate.Month == toDate.Month;
        }

        [HttpPost]
        public async Task<IActionResult> StatisticsReport(IFormCollection form)
        {
            try
            {
                TempData.Keep();
                string fromDateRaw = GetValueFromForm(form, "FromDate");
                string toDateRaw = GetValueFromForm(form, "ToDate");
                string username = GetValueFromForm(form, "Username");

                if (!DateTime.TryParse(fromDateRaw?.Trim(), out DateTime _fromDate) ||
                    !DateTime.TryParse(toDateRaw?.Trim(), out DateTime _toDate))
                {
                    return Json(new { success = false, errorMessage = "Please select both From and To dates." });
                }

                if (_fromDate > _toDate)
                {
                    return Json(new { success = false, errorMessage = "The start date must be before the end date." });
                }

                var user = workContext.CurrentUser;
                var userId = user?.UserId;

                if (!string.IsNullOrWhiteSpace(username))
                {
                    // Try to get userId based on username
                    var targetUser = await usersService.GetUserByUserNameAsync(username.Trim());
                    if (targetUser == null || targetUser.UserId <= 0)
                    {
                        return Json(new { success = false, errorMessage = "Error# Username not found." });
                    }
                    userId = targetUser.UserId;
                }

                if (userId == null || userId <= 0)
                {
                    return Json(new { success = false, errorMessage = "Error# User not found." });
                }

                string fromDate = new DateTime(_fromDate.Year, _fromDate.Month, _fromDate.Day, 0, 0, 0).ToString("yyyy-MM-dd HH:mm:ss");
                string toDate = new DateTime(_toDate.Year, _toDate.Month, _toDate.Day, 23, 59, 59).ToString("yyyy-MM-dd HH:mm:ss");

                IEnumerable<RcsDeliveryStatisticModel> data = await deliveryService.RetrieveUserDailyDeliveryInfo(fromDate, toDate, userId.Value);

                if (data.Any())
                {
                    string jsonData = JsonConvert.SerializeObject(data);
                    TempData["DateWiseData"] = jsonData;
                    return PartialView("_DateRangeReport");
                }
                else
                {
                    return Json(new { success = false, errorMessage = "No data available for the selected date range." });
                }
            }
            catch (Exception ex)
            {
                LogException(ex, "StatisticsReport", "DeliveryStatistics");
                throw;
            }
        }
        [HttpPost]
        public async Task<string> DeliveryInfoReport(IFormCollection form)
        {
            try
            {

                var currentUser = workContext.CurrentUser;
                var userId = currentUser.UserId;
                //var user = await usersService.GetUserByUserIdAsync(currentUser.UserId);

                if (userId > 0)
                {
                    string deliveryStatus = GetValueFromForm(form, "deliveryStatus");
                    string fromDate = GetValueFromForm(form, "FromDate");
                    string toDate = GetValueFromForm(form, "ToDate");
                    DateTime _fromDate = DateTime.Now;
                    DateTime _toDate = DateTime.Now;
                    DateTime.TryParse(fromDate.Trim(), out _fromDate);
                    DateTime.TryParse(toDate.Trim(), out _toDate);
                    fromDate = new DateTime(_fromDate.Year, _fromDate.Month, _fromDate.Day, 00, 00, 00).ToString("yyyy-MM-dd HH:mm:ss");
                    toDate = new DateTime(_toDate.Year, _toDate.Month, _toDate.Day, 23, 59, 59).ToString("yyyy-MM-dd HH:mm:ss");

                    List<ViewRcsSentBox> data = await deliveryService.GetDeliveryStatusInfo(_fromDate, _toDate, userId, deliveryStatus);
                    if (data.Any())
                    {
                        string jsonData = JsonConvert.SerializeObject(data);
                        return jsonData;
                    }
                    else
                    {
                        return "Error# No data available !..";
                    }
                }
                return "";

            }
            catch (Exception ex)
            {
                LogException(ex, "DeliveryInfoReport", "DeliveryStatistics");
                //  LogException(ex);
                throw;
            }
        }
        #region Gridlist for Delivery Info List in New Window
        public virtual async Task<IActionResult> DeliveryInfoList(int page = 1, int? rows = null, bool ClearFilters = false /*,string fromdate = "",string todate ="", string deliverystatus = ""*/)
        {
            string line = "";
            try
            {
                line += "2";
                var currentUser = workContext.CurrentUser;
                var userId = currentUser.UserId;
                line += "-3";

                var fromdate = HttpContext.Request.Query["fromdate"].ToString();
                var todate = HttpContext.Request.Query["todate"].ToString();
                var deliverystatus = HttpContext.Request.Query["DeliveryStatus"].ToString();
                var filterColumnName = HttpContext.Request.Query["FilterColumnName"].ToString();
                var filterValue = HttpContext.Request.Query["FilterValue"].ToString();

                var username = HttpContext.Request.Query["Username"].ToString();

                if (!string.IsNullOrWhiteSpace(username))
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
                line += "-4";

                if (ClearFilters)
                {
                    line += "-5";
                    HttpContext.Session.Remove("FilterColumnName");
                    HttpContext.Session.Remove("FilterValue");
                    filterColumnName = "";
                    filterValue = "";
                }
                else
                {
                    line += "-6";
                    if (string.IsNullOrEmpty(filterColumnName))
                        filterColumnName = HttpContext.Session.GetString("FilterColumnName");
                    if (string.IsNullOrEmpty(filterValue))
                        filterValue = HttpContext.Session.GetString("FilterValue");
                    line += "-7";

                    HttpContext.Session.SetString("FilterColumnName", filterColumnName ?? "");
                    HttpContext.Session.SetString("FilterValue", filterValue ?? "");
                    line += "-8";
                }
                line += "-9";
                //6/13/2025 5:26:42 PM : Line : 2-3-4-6-7-8-9-10-11-12-13-14-15-16-17-18-2
                if (string.IsNullOrEmpty(fromdate))
                    fromdate = HttpContext.Session.GetString("fromdate");
                line += "-10";
                if (string.IsNullOrEmpty(todate))
                    todate = HttpContext.Session.GetString("todate");
                line += "-11";
                if (string.IsNullOrEmpty(deliverystatus))
                    deliverystatus = HttpContext.Session.GetString("DeliveryStatus");
                line += "-12";

                // Store values in session storage
                HttpContext.Session.SetString("fromdate", fromdate);
                HttpContext.Session.SetString("todate", todate);
                HttpContext.Session.SetString("DeliveryStatus", deliverystatus);
                line += "-13";

                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(deliverystatus))
                    searchKeyValue.Add("DeliveryStatus", deliverystatus);
                if (!string.IsNullOrEmpty(fromdate) && !string.IsNullOrEmpty(todate))
                    searchKeyValue.Add("DateBetween", fromdate + "|" + todate);
                line += "-14";

                if (!string.IsNullOrEmpty(filterColumnName) && !string.IsNullOrEmpty(filterValue))
                    searchKeyValue.Add(filterColumnName, filterValue);
                if (currentUser != null)
                {
                    line += "-15";
                    // Call GetErrorWiseStatusInfo method
                    //var errorwiseStatusInfo = await deliveryService.GetErrorWiseStatusInfo(DateTime.Parse(fromdate), DateTime.Parse(todate), userId, deliverystatus);
                    TempData["DeliveryStatus"] = deliverystatus;
                    TempData["Fromdate"] = fromdate;
                    TempData["Username"] = username;
                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId }
                };
                    line += "-16";
                    DataSourceRequest request = new DataSourceRequest
                    {
                        Page = (page),
                        Rows = (rows ?? 10),
                        SearchKeyValue = searchKeyValue,
                        WhereFilter = whereFilter
                    };
                    line += "-17";
                    DataSourceResult result = await deliveryService.GetListForGrid(request);
                    line += "-18";
                    ViewBag.TotalRows = result.Total;
                    if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        line += "-19";
                        return PartialView("_DeliveryGrid", result.Data);
                    }
                    line += "-20";
                    return PartialView("_DeliveryIndex", result.Data);
                    //return PartialView("_DeliveryIndex", errorwiseStatusInfo);
                }
                else
                {
                    line += "-21";
                    ErrorNotification($"Details Not Found", true);
                    return PartialView("_DeliveryIndex");
                }
            }
            catch (Exception ex)
            {
                line += "-22";
                LogException(ex, "DeliveryInfoList", "DeliveryStatistics");
                // LogException(ex);
                throw;
            }
            finally
            {

                //Log.Error("Line : " + line);
            }
        }
        #endregion
        // dowload method
        [HttpPost]
        public IActionResult DownloadCSV()
        {
            try
            {
                // Check if TempData contains the necessary data
                if (TempData.ContainsKey("DateWiseData"))
                {
                    // Retrieve JSON data from TempData
                    var jsonData = TempData["DateWiseData"] as string;

                    if (!string.IsNullOrEmpty(jsonData))
                    {
                        // Deserialize JSON data to a list of DeliveryStatisticInfo
                        var dataList = JsonConvert.DeserializeObject<List<RcsDeliveryStatisticModel>>(jsonData);

                        // Generate CSV content
                        StringBuilder csvContent = new StringBuilder();
                        csvContent.AppendLine("Date,Delivered,Undelivered,Expired,Sent,Rejected,Other,Total Submit");

                        foreach (var item in dataList)
                        {
                            //csvContent.AppendLine($"{item.ReceivedDate},{item.Delivered},{item.Undelivered},{item.Expired},{item.Sent},{item.Rejected},{item.Other},{item.TotalSubmit}");
                        }

                        // Return CSV file
                        byte[] bytes = Encoding.UTF8.GetBytes(csvContent.ToString());
                        return File(bytes, "text/csv", "Delivery_Statistics_Report.csv");
                    }
                    else
                    {
                        return BadRequest("No data available to download.");
                    }
                }
                else
                {
                    return BadRequest("No data available to download."); // TempData key not found
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred while downloading the CSV file: {ex.Message}");
            }
        }
    }
}
