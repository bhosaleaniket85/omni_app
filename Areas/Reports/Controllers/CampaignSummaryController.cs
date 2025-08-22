using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.ExportService.CsvService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using System.Linq.Dynamic.Core;
using WebMarkupMin.Core.Loggers;

namespace OmniApp.UI.Areas.Reports.Controllers
{
    /// <summary>
    /// Author: Amey
    /// Controller responsible for managing campaignwise summary reports.
    /// </summary>

    [Authorize]
    [Area("Reports")]
    [Route("[area]/[controller]/[action]")]
    public class CampaignSummaryController(IWorkContext workContext, ISmsCampaignService smsCampaignService, ICsvService csvService) : BaseController
    {
        /// <summary>
        /// Returns the default view for the CampaignSummary controller.
        /// </summary>
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Author: [Amey]
        /// Retrieves a list of campaign summaries based on user input parameters such as page number, rows per page, start date, and end date.
        /// </summary>
        /// <param name="page">The page number for pagination (default is 1).</param>
        /// <param name="rows">The number of rows per page (default is null).</param>
        /// <param name="startDate">The start date for filtering the campaign summaries (default is empty string).</param>
        /// <param name="endDate">The end date for filtering the campaign summaries (default is empty string).</param>
        /// <returns>Returns a partial view with the generated campaign summary statistics.</returns>
        public async Task<IActionResult> CampaignSummaryList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            if (string.IsNullOrWhiteSpace(startDate) || string.IsNullOrWhiteSpace(endDate))
            {
                // Return an empty partial view if start or end date is empty
                return PartialView("_IndexGrid", Enumerable.Empty<CampaignSummaryModel>());
            }
            try
            {
                DateTime fromDate = DateTime.Parse(startDate);
                DateTime toDate = DateTime.Parse(endDate);

                string fromDateSql = Helper.GetSqlDateTime(fromDate, DateConvertFormat.BeginingOfDay);
                string toDateSql = Helper.GetSqlDateTime(toDate, DateConvertFormat.EndOfDay);

                var user = workContext.CurrentUser;
                if (user != null)
                {
                    IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                    if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                        searchKeyValue.Add("DateBetween", startDate + "|" + endDate);

                    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                    {
                      new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId.ToString() }
                    };

                    DataSourceRequest request = new DataSourceRequest
                    {
                        Page = page,
                        Rows = rows ?? 10,
                        WhereFilter = whereFilter,
                        SearchKeyValue = searchKeyValue
                    };

                    var result = await smsCampaignService.GetListForGridCampaignSummary(request, user.UserId, fromDateSql, toDateSql); // Corrected here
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
                throw ex;
                //Console.WriteLine("An error occurred: " + ex.Message);
                return View("Error");
            }
        }


        /// <summary>
        /// Author: [Amey]
        /// Exports campaign summary data to a CSV file based on user input parameters such as start date and end date.
        /// </summary>
        /// <param name="startDate">The start date for filtering the campaign summaries (default is empty string).</param>
        /// <param name="endDate">The end date for filtering the campaign summaries (default is empty string).</param>
        /// <returns>Returns a CSV file containing the campaign summary data.</returns>
        [HttpGet]
        public async Task<IActionResult> ExportCsv(string startDate = "", string endDate = "")
        {
            try
            {
                DateTime fromDate = DateTime.Parse(startDate);
                DateTime toDate = DateTime.Parse(endDate);

                string fromDateSql = Helper.GetSqlDateTime(fromDate, DateConvertFormat.BeginingOfDay);
                string toDateSql = Helper.GetSqlDateTime(toDate, DateConvertFormat.EndOfDay);

                var user = workContext.CurrentUser;
                if (user != null)
                {
                    var result = await smsCampaignService.GetListForGridCampaignSummary(new DataSourceRequest
                    {
                        Page = 1,
                        Rows = int.MaxValue, 
                        WhereFilter = new List<DataSourceFilter>
                {
                    new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId.ToString() }
                },
                        SearchKeyValue = new Dictionary<string, string>
                {
                    { "DateBetween", fromDateSql + "|" + toDateSql }
                }
                    }, user.UserId, fromDateSql, toDateSql); 

                    var dataList = result.Data.AsEnumerable().Select(d => new CampaignSummaryModel
                    {
                        //SmsCampaignId = d.SmsCampaignId,
                        CampaignDate = d.CampaignDate,
                        CampaignName = d.CampaignName,
                        SmsCredit = Convert.ToInt32(d.SmsCredit),
                        Submitted = Convert.ToInt32(d.Submitted),
                        Delivered = d.Delivered,
                        Failed = d.Failed,
                        SenderId = d.SenderId,
                        Message = d.Message
                    }).ToList();

                    var csvData = csvService.Write<CampaignSummaryModel>(dataList, true);

                    // Customize the filename with the date range
                    string fileName = $"CampaignSummary{fromDate:ddMMyyyy}_{toDate:ddMMyyyy}.csv";

                    return File(csvData, "text/csv", fileName);
                }
                else
                {
                    ErrorNotification("User Not Found", true);
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                throw;
                //Console.WriteLine("An error occurred: " + ex.Message);
                return View("Error");
            }
        }


    }

}


