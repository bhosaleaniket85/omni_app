using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.ExportService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using OmniApp.Domain.UserModels;
using NAudio.CoreAudioApi;

namespace OmniApp.UI.Areas.Reports.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Reports")]
    [Route("[area]/[controller]/[action]")]
    public class ExportSenderIdController(IExportSenderIdService exportSenderIdService, IWorkContext workContext, IUsersService usersService,IExportService<DownloadSenderId> exportService) : BaseController
    {
        public async Task<IActionResult> Index()
        {
            try
            {
                var gatewayList = await exportSenderIdService.GetAllAsync();
                if (gatewayList != null)
                {
                    var List = gatewayList.Select(c => new
                    {
                        GatewayId = c.GatewayId,
                        GatewayName = c.GatewayName,
                    }).ToList();
                    ViewBag.GatewayList = new SelectList(List, "GatewayId", "GatewayName");
                }
                ViewBag.ArchiveTblList = exportSenderIdService.GetMonthYearOfArchive();
                return View();
            }
            catch (Exception ex)
            {         
                return View("Error");
            }
        }

        /// <summary>
        /// Author: Dhiraj
        /// Export SenderId In Csv
        /// </summary>     
        /// <param name="ddlMonthYear">Archive Month.</param>
        /// <param name="gateway">GatewayName.</param>
        /// <param name="FromDate"> FromDate  .</param>
        /// <param name="ToDate"> ToDate .</param>
        /// <returns>Csv file.</returns>
        public async Task<IActionResult> DownloadSenderid(string FromDate = "", string ToDate = "", string ddlMonthYear = "", string gateway = "")
        {
            var currentuser = workContext.CurrentUser;
            DateTime _fromDate, _toDate;
            if (!DateTime.TryParse(FromDate.Trim(), out _fromDate) || !DateTime.TryParse(ToDate.Trim(), out _toDate))
            {
                ErrorNotification("Invalid date format.", true);
                return RedirectToAction("Index");
            }
            if (!AreDatesInSameMonth(_fromDate, _toDate))
            {
                ErrorNotification("Error# The dates should be from the same month. Please select the correct dates.", true);
                return RedirectToAction("Index");
            }
            var gatewayid = await exportSenderIdService.getgatewayidFromName(gateway);
            if (gatewayid <= 0)
            {
                ViewData["ErrorMessage"] = "Please select a valid gateway.";
                return RedirectToAction("Index");
            }
            string expectedTableName = $"sms_archive_{_fromDate.Year}";
            if (!string.Equals(expectedTableName, ddlMonthYear, StringComparison.OrdinalIgnoreCase))
            {
                ErrorNotification("Invalid archive month selected. Please select the correct month-year.", true);
                return RedirectToAction("Index");
            }
            string formattedFromDate = _fromDate.ToString("yyyy-MM-dd 00:00:00");
            string formattedToDate = _toDate.ToString("yyyy-MM-dd 23:59:59");
            List<DownloadSenderId> senderIds = new List<DownloadSenderId>();
            if ((EnumUserRoles)currentuser.RoleId == EnumUserRoles.Admin)
            {
                var allUsers = await usersService.GetAllAsync(); // Fetch all user objects
                var allUserIds = allUsers.Select(u => u.UserId).ToList(); // Extract UserIds
                senderIds = await exportSenderIdService.GetDataByUserIds(formattedFromDate, formattedToDate, ddlMonthYear, gatewayid, allUserIds);
            }
            else if ((EnumUserRoles)currentuser.RoleId == EnumUserRoles.Reseller)
            {
                var resellerUsers = await usersService.GetParentByUserIdAsync(currentuser.UserId);
                var resellerUserIds = resellerUsers.Select(u => u.UserId).ToList();
                senderIds = await exportSenderIdService.GetDataByUserIds(formattedFromDate, formattedToDate, ddlMonthYear, gatewayid, resellerUserIds);
            }
            else
            {
                senderIds = await exportSenderIdService.GetDataByUserIds(formattedFromDate, formattedToDate, ddlMonthYear, gatewayid, new List<int> { currentuser.UserId });
            }

            if (senderIds != null && senderIds.Any())
            {
                var fileBytes = exportService.ExportToCsv(senderIds);
                return File(fileBytes, "application/csv", $"SmsCampaign_{gateway}_Campaign.CSV");
            }
            else
            {
                return Content("No data found for the selected criteria.");
            }
        }


        /// <summary>
        /// Author: Dhiraj
        /// check from date or Todate are from same month
        /// </summary>     
        /// <param name="FromDate">From Date.</param>
        /// <param name="ToDate"> ToDate.</param>
        public static bool AreDatesInSameMonth(DateTime fromDate, DateTime toDate)
        {
            return fromDate.Year == toDate.Year && fromDate.Month == toDate.Month;
        }
        /// <summary>
        /// Author: Dhiraj
        /// Get Archive table Name
        /// </summary>     
        /// <param name="tableName">table Name).</param>
        /// <param name="date">Date.</param>
        public static string GetArchiveTableName(string tableName, DateTime date)
        {
            string tableAliasName = tableName + "_archive_" + date.Month.ToString("00") + "_" + date.ToString("yyyy");
            return tableAliasName;
        }
    }
}
