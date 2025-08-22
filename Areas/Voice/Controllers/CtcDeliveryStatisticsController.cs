using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NonFactors.Mvc.Lookup;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.OutboundModels.CtcModels;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.IO.Compression;
using System.Linq.Dynamic.Core;
using System.Text;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class CtcDeliveryStatisticsController(IUsersService usersService, ICTCDeliveryStatisticsService cTCDeliveryStatisticsService, IDbService dbService, IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        #region To get the Delivery Statistics List for Admin,reseller and all
        /// <summary>
        /// Auhtor : Aamin
        /// it will get DeliveryStatistics List for Admin,reseller and all based on current userld
        /// </summary>
        /// <param name = "page" ></ param >
        /// < param name="rows"></param>
        /// <param name = "fromDate" ></ param >
        /// < param name="toDate"></param>
        /// <param name = "username" ></ param >
        /// < returns ></ returns >
        [HttpGet]
        public async Task<IActionResult> CtcDeliveryStatisticsList(int page = 1, int? rows = null, string fromDate = "", string toDate = "", string username = "")
        {
            try
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (fromDate == "" && toDate == "")
                    return PartialView("_IndexGrid", Enumerable.Empty<ViewCtcDeliveryStatistics>().AsQueryable());

                if (!DateTime.TryParse(fromDate, out DateTime fromDateTime))
                    return BadRequest("Invalid From Date");

                if (!DateTime.TryParse(toDate, out DateTime toDateTime))
                    return BadRequest("Invalid To Date");

                // Ensure start of fromDate and end of toDate
                fromDateTime = fromDateTime.Date;
                toDateTime = toDateTime.Date.AddDays(1).AddTicks(-1);
                if (fromDateTime != default && toDateTime != default)
                {
                    searchKeyValue["DateBetween"] = $"{fromDateTime:yyyy-MM-dd 00:00:00.000}|{toDateTime:yyyy-MM-dd 23:59:59.999}";
                }

                var currentUser = workContext.CurrentUser;
                int userId = currentUser.UserId;
                if (!string.IsNullOrWhiteSpace(username))
                {
                    var input = username.Trim();

                    if (int.TryParse(input, out int parsedId))
                    {
                        userId = parsedId;
                    }
                    else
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
                }

                var whereFilter = new List<DataSourceFilter>
        {
            new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId }
        };
                var request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue
                };

                DataSourceResult result = await cTCDeliveryStatisticsService.GetListForGrid(request);

                ViewBag.Usernames = username;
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

        #region For Export CSV File
        /// <summary>
        /// Author : Aamin
        /// Exports delivery statistics to a CSV file within a specified date range.
        /// </summary>
        /// <param name="fromdate">The start date for the report.</param>
        /// <param name="todate">The end date for the report.</param>
        /// <param name="username">Optional: The username to filter delivery statistics by user.</param>
        public async Task<IActionResult> ExportCSV(DateTime fromdate, DateTime todate, string username = "")
        {
            try
            {
                if (fromdate == default || todate == default)
                    return BadRequest("Invalid date range.");

                fromdate = fromdate.Date;
                todate = todate.Date.AddDays(1).AddTicks(-1);
                var currentUser = workContext.CurrentUser;
                int userId = currentUser.UserId;

                if (!string.IsNullOrWhiteSpace(username))
                {
                    var input = username.Trim();

                    if (int.TryParse(input, out int parsedId))
                    {
                        userId = parsedId;
                    }
                    else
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
                }

                var searchKeyValue = new Dictionary<string, string>
        {
            { "DateBetween", $"{fromdate:yyyy-MM-dd 00:00:00.000}|{todate:yyyy-MM-dd 23:59:59.999}" }
        };

                var whereFilter = new List<DataSourceFilter>
        {
            new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId }
        };

                var request = new DataSourceRequest
                {
                    Page = 1,
                    Rows = int.MaxValue,
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue
                };

                var result = await cTCDeliveryStatisticsService.GetListForGrid(request);

                if (result?.Data == null || !result.Data.Any())
                    return BadRequest("No data found.");

                var csv = new StringBuilder();
                csv.AppendLine("Date,AgentName,Answered,Pending,Busy,Rejected,Other,Total");

                foreach (var item in result.Data.Cast<ViewCtcDeliveryStatistics>())
                {
                    var dateStr = item.CallerCallInitDateTime.ToString("yyyy-MM-dd");
                    csv.AppendLine($"{dateStr},{item.AgentName},{item.Answered},{item.Pending},{item.Busy},{item.Rejected},{item.Other},{item.TotalCalls}");
                }

                var csvBytes = Encoding.UTF8.GetBytes(csv.ToString());

                using (var memoryStream = new MemoryStream())
                {
                    using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                    {
                        var zipEntry = archive.CreateEntry($"CTCDeliveryReport_{DateTime.Now:ddMMMyyyy}.csv", CompressionLevel.Fastest);
                        using var zipStream = zipEntry.Open();
                        zipStream.Write(csvBytes, 0, csvBytes.Length);
                    }

                    string base64Zip = Convert.ToBase64String(memoryStream.ToArray());
                    return Json(new { success = true, FileName = "CTCDeliveryReport.zip", FileContent = base64Zip });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error exporting Voice CSV: {ex.Message}");
                return StatusCode(500, $"An error occurred while exporting: {ex.Message}");
            }
        }
        #endregion


        #region Autocomplete Username

        /// <summary>
        /// Author : Aamin
        /// Retrieves JSON data representing people based on the provided filter or Autocomplete name suggestions.
        /// </summary>
        /// <param name="filter">Filter criteria for retrieving people data.</param>
        /// <returns>JSON data representing people.</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(dbService, workContext);
            lookup.Filter = filter;
            return Json(lookup.GetData());
        }

        #endregion
    }
}
