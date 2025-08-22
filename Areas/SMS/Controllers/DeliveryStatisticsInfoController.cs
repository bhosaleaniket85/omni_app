using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using System.Text;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    /// <summary>
    /// Author : [Amey]
    /// Controller responsible for displaying reports based on daily/daywise.
    /// </summary>

    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class DeliveryStatisticsInfoController(IDeliveryStatisticsService deliveryService, IUsersService usersService, IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Author : [Amey]
        /// Checks if two dates are in the same month.
        /// </summary>
        /// <param name="fromDate">The first date to compare.</param>
        /// <param name="toDate">The second date to compare.</param>
        /// <returns>Returns true if the dates are in the same month; otherwise, false.</returns>
        public static bool AreDatesInSameMonth(DateTime fromDate, DateTime toDate)
        {
            return fromDate.Year == toDate.Year && fromDate.Month == toDate.Month;
        }


        /// <summary>
        /// Author : [Amey] 
        /// Retrieves delivery statistics report for a specified date range.
        /// </summary>
        /// <param name="form">Form collection containing the date range.</param>
        /// <returns>Returns a partial view containing the delivery statistics report for the specified date range.</returns>
        [HttpPost]
        public async Task<IActionResult> StatisticsReport(IFormCollection form)
        {
            string fromDate = GetValueFromForm(form, "FromDate");
            string toDate = GetValueFromForm(form, "ToDate");
            DateTime.TryParse(fromDate.Trim(), out DateTime _fromDate);
            DateTime.TryParse(toDate.Trim(), out DateTime _toDate);

            var user = workContext.CurrentUser;
            var userId = user?.UserId ?? -1;

            if (userId < 0)
            {
                TempData["DateWiseData"] = "[]"; // Use TempData instead of ViewData
                ViewData["NoData"] = true;
                return PartialView("_DateRangeReport");
            }

            if (!AreDatesInSameMonth(_fromDate, _toDate))
            {
                TempData["DateWiseData"] = "[]"; // Use TempData instead of ViewData
                ViewData["NoData"] = true;
                return PartialView("_DateRangeReport");
            }

            fromDate = new DateTime(_fromDate.Year, _fromDate.Month, _fromDate.Day, 0, 0, 0).ToString("yyyy-MM-dd");
            toDate = new DateTime(_toDate.Year, _toDate.Month, _toDate.Day, 23, 59, 59).ToString("yyyy-MM-dd");

            var data = await deliveryService.RetrieveUserDailyDeliveryInfo(fromDate, toDate, userId);

            // Check if data is null or empty
            if (data == null || data.Count == 0)
            {
                TempData["DateWiseData"] = "[]";
                ViewData["NoData"] = true;
            }
            else
            {
                TempData["DateWiseData"] = JsonConvert.SerializeObject(data);
                ViewData["NoData"] = false;
            }

            return PartialView("_DateRangeReport");
        }




        /// <summary>
        /// Author : [Amey]
        /// Generates a delivery information report based on the provided form data.
        /// </summary>
        /// <param name="form">The form collection containing delivery report parameters.</param>
        /// <returns>A JSON string representing the delivery information report, or an error message if no data is available.</returns>
        [HttpPost]
        public async Task<string> DeliveryInfoReport(IFormCollection form)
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
                fromDate = new DateTime(_fromDate.Year, _fromDate.Month, _fromDate.Day, 00, 00, 00).ToString("yyyy-MM-dd");
                toDate = new DateTime(_toDate.Year, _toDate.Month, _toDate.Day, 23, 59, 59).ToString("yyyy-MM-dd");

                List<ViewSentBox> data = await deliveryService.GetDeliveryStatusInfo(_fromDate, _toDate, userId, deliveryStatus);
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


        #region Gridlist for Delivery Info List in New Window
        /// <summary>
        /// Author : [Amey] 
        /// Retrieves a list of delivery information for the current user.
        /// </summary>
        /// <param name="page">The page number of the results.</param>
        /// <param name="rows">The number of rows per page.</param>
        /// <param name="ClearFilters">Used to clear filters column and values.</param>
        /// <param name="fromdate">The start date for filtering deliveries.</param>
        /// <param name="todate">The end date for filtering deliveries.</param>
        /// <param name="DeliveryStatus">The status of the delivery to filter by.</param>
        /// <returns>A partial view containing the delivery Info Grid List information for the current user.</returns>
        [HttpGet]
        public virtual async Task<IActionResult> DeliveryInfoList(int page = 1, int? rows = null, bool ClearFilters = false /*,string fromdate = "",string todate ="", string deliverystatus = ""*/)
        {
            var user = workContext.CurrentUser;
            var userId = user.UserId;

            var fromdate = HttpContext.Request.Query["fromdate"].ToString();
            var todate = HttpContext.Request.Query["todate"].ToString();
            var deliverystatus = HttpContext.Request.Query["DeliveryStatus"].ToString();
            var filterColumnName = HttpContext.Request.Query["FilterColumnName"].ToString();
            var filterValue = HttpContext.Request.Query["FilterValue"].ToString();

            /// <summary>
            /// Author : Aamin
            /// Clears and store filter column value applied.
            /// </summary>
            if (ClearFilters)
            {
                HttpContext.Session.Remove("FilterColumnName");
                HttpContext.Session.Remove("FilterValue");
                filterColumnName = "";
                filterValue = "";
            }
            else
            {
                if (string.IsNullOrEmpty(filterColumnName))
                    filterColumnName = HttpContext.Session.GetString("FilterColumnName");
                if (string.IsNullOrEmpty(filterValue))
                    filterValue = HttpContext.Session.GetString("FilterValue");

                HttpContext.Session.SetString("FilterColumnName", filterColumnName ?? "");
                HttpContext.Session.SetString("FilterValue", filterValue ?? "");
            }

            if (string.IsNullOrEmpty(fromdate))
                fromdate = HttpContext.Session.GetString("fromdate");
            if (string.IsNullOrEmpty(todate))
                todate = HttpContext.Session.GetString("todate");
            if (string.IsNullOrEmpty(deliverystatus))
                deliverystatus = HttpContext.Session.GetString("DeliveryStatus");

            // Store values in session storage
            HttpContext.Session.SetString("fromdate", fromdate);
            HttpContext.Session.SetString("todate", todate);
            HttpContext.Session.SetString("DeliveryStatus", deliverystatus);

            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(deliverystatus))
                searchKeyValue.Add("DeliveryStatus", deliverystatus);
            if (!string.IsNullOrEmpty(fromdate) && !string.IsNullOrEmpty(todate))
                searchKeyValue.Add("DateBetween", fromdate + "|" + todate);

            if (!string.IsNullOrEmpty(filterColumnName) && !string.IsNullOrEmpty(filterValue))
                searchKeyValue.Add(filterColumnName, filterValue);
            if (user != null)
            {
                // Call GetErrorWiseStatusInfo method
                //var errorwiseStatusInfo = await deliveryService.GetErrorWiseStatusInfo(DateTime.Parse(fromdate), DateTime.Parse(todate), userId, deliverystatus);
                TempData["DeliveryStatus"] = deliverystatus;
                TempData["Fromdate"] = fromdate;

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = (page),
                    Rows = (rows ?? 10),
                    SearchKeyValue = searchKeyValue,
                    WhereFilter = whereFilter
                };
                DataSourceResult result = await deliveryService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_DeliveryGrid", result.Data);
                }
                return PartialView("_DeliveryIndex", result.Data);
                //return PartialView("_DeliveryIndex", errorwiseStatusInfo);
            }
            else
            {
                ErrorNotification($"Details Not Found", true);
                return PartialView("_DeliveryIndex");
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
                        var dataList = JsonConvert.DeserializeObject<List<DeliveryStatisticModel>>(jsonData);

                        // Generate CSV content
                        StringBuilder csvContent = new StringBuilder();
                        csvContent.AppendLine("Date,Delivered,Undelivered,Expired,Sent,Rejected,Other,Total Submit");

                        foreach (var item in dataList)
                        {
                            csvContent.AppendLine($"{item.ReceivedDate},{item.Delivered},{item.Undelivered},{item.Expired},{item.Sent},{item.Rejected},{item.Other},{item.TotalSubmit}");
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