using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using System.Collections.Generic;
using OmniApp.Domain.Commons;
using OmniApp.Common;
using OmniApp.Services.ExportService.CsvService;
using System.Globalization;
using OmniApp.Common.Infrastructure;
using System.IO.Compression;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Reports.Controllers
{
    /// <summary>
    /// Author : [Amey]
    /// Controller responsible for managing and displaying reports related to gateway statistics and archives.
    /// </summary>
    [Authorize(Roles = RoleNames.Admin)]
    [Area("Reports")]
    [Route("[area]/[controller]/[action]")]
    public class GatewayReportController(IArchiveService archiveService, ISmppGatewayService gatewayService, IWorkContext workContext, ICsvService csvService, IUsersService usersService) : BaseController
    {
        /// <summary>
        /// Displays the index page for managing gateway reports.
        /// </summary>
        /// <returns>The view for managing gateway reports.</returns>
        [HttpGet]
        public IActionResult Index()
        {
            List<Gateways> activeGateways = gatewayService.GetActiveGatewaysOnlyAsync().Result;
            var jsonActiveGatewaysItem = JsonConvert.SerializeObject(activeGateways);
            TempData["ActiveGateways"] = jsonActiveGatewaysItem;
            return View();
        }

        #region For Gateway Usage Report

        /// <summary>
        /// Author : Amey
        /// Retrieves delivery status data for a specific gateway within a given date range,
        /// serializes the data into JSON format, and returns it as a successful JSON response.
        /// </summary>
        /// <param name="form">The form collection containing the date range, gateway ID, and other parameters.</param>
        [HttpPost]
        public async Task<IActionResult> GatewayWiseReport(IFormCollection form)
        {
            string fromDate = GetValueFromForm(form, "FromDate");
            string toDate = GetValueFromForm(form, "ToDate");
            if (!DateTime.TryParse(fromDate.Trim(), out DateTime _fromDate) || !DateTime.TryParse(toDate.Trim(), out DateTime _toDate))
            {
                return Json(new { success = false, errorMessage = "Required fields must be filled in." });
            }
            if (_fromDate > _toDate)
            {
                return Json(new { success = false, errorMessage = "The start date must be before the end date." });
            }
            string fromDateSql = Helper.GetSqlDateTime(_fromDate, DateConvertFormat.BeginingOfDay);
            string toDateSql = Helper.GetSqlDateTime(_toDate, DateConvertFormat.EndOfDay);
            string ddlMonthYear = GetValueFromForm(form, "ddlMonthYear");
            int ddlGateways = GetIntValueFromForm(form, "ddlGateways");
            if (ddlGateways <= 0)
            {
                return Json(new { success = false, errorMessage = "Please select a gateway from the dropdown." });
            }
            else
            {
                List<DeliveryStatusModel> list = gatewayService.GetGatewayArchiveData(ddlGateways, fromDateSql, toDateSql).ToList();
                if (list == null || !list.Any())
                {
                    string gateway = gatewayService.GetGatewayName(ddlGateways);
                    return Json(new { success = false, errorMessage = "No data available for this gateway : " + (gateway) + "." });
                }
                else
                {
                    string jsonData = JsonConvert.SerializeObject(list);
                    return Json(new { success = true, data = jsonData });
                }
            }
        }

         #endregion


        #region For Downloading CSV File

        /// <summary>
        /// Author : Amey
        /// Exports gateway data to a CSV file within a specified date range, 
        /// compresses the CSV files into a zip archive, and returns the archive as a base64 encoded string.
        /// </summary>
        /// <param name="form">The form collection containing the date range and gateway ID.</param>
        [HttpPost]
        public async Task<IActionResult> ExportCsvFile(IFormCollection form)
        {
            string fromDateStr = GetValueFromForm(form, "FromDate");
            string toDateStr = GetValueFromForm(form, "ToDate");
            int ddlGateways = GetIntValueFromForm(form, "ddlGateways");
            if (!DateTime.TryParse(fromDateStr.Trim(), out DateTime fromDate) || !DateTime.TryParse(toDateStr.Trim(), out DateTime toDate))
            {
                return Json(new { success = false, errorMessage = "Required fields must be filled in." });
            }
            if (fromDate > toDate)
            {
                return Json(new { success = false, errorMessage = "The start date must be before the end date." });
            }
            if (ddlGateways <= 0)
            {
                return Json(new { success = false, errorMessage = "Please select a gateway from the dropdown." });
            }
            try
            {
                string sqlFromDate = Helper.GetSqlDateTime(fromDate, DateConvertFormat.BeginingOfDay);
                string sqlToDate = Helper.GetSqlDateTime(toDate, DateConvertFormat.EndOfDay);
                var list = await gatewayService.GetGatewayCsvData(ddlGateways, sqlFromDate, sqlToDate);
                if (list == null || !list.Any())
                {
                    return Json(new { success = false, errorMessage = "No data available for download." });
                }
                else
                {
                    int MaxRowsPerFile = 700000;
                    var totalRows = list.Count();
                    var fileCount = (int)Math.Ceiling((double)totalRows / MaxRowsPerFile);
                    using (var memoryStream = new MemoryStream())
                    {
                        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                        {
                            for (int i = 0; i < fileCount; i++)
                            {
                                var batch = list.Skip(i * MaxRowsPerFile).Take(MaxRowsPerFile).ToList();
                                if (batch.Any())
                                {
                                    byte[] csvBytes = csvService.Write(batch, true);
                                    var fmonthName = fromDate.ToString("MMM", CultureInfo.InvariantCulture);
                                    var tmonthName = toDate.ToString("MMM", CultureInfo.InvariantCulture);
                                    var fileName = $"GatewayReport_{fromDate.Day}{fmonthName}{fromDate.Year}to{toDate.Day}{tmonthName}{toDate.Year}_part{i + 1}.csv";
                                    var zipEntry = archive.CreateEntry(fileName, CompressionLevel.Fastest);
                                    using (var zipStream = zipEntry.Open())
                                    {
                                        zipStream.Write(csvBytes, 0, csvBytes.Length);
                                    }
                                }
                            }
                        }
                        string base64Zip = Convert.ToBase64String(memoryStream.ToArray());
                        return Json(new { success = true, FileName = "GatewayReport.zip", FileContent = base64Zip });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error exporting CSV file: {ex.Message}");
                return Json(new { success = false, errorMessage = "An error occurred while exporting CSV file." });
            }
        }

        #endregion

    }
}
