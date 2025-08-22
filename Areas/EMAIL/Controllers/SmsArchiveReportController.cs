using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using Microsoft.AspNetCore.Authorization;
using OmniApp.UI.Controllers;
using Org.BouncyCastle.Bcpg;
using OmniApp.Domain.Commons;
using OmniApp.Core.Utilities;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.ExportService.CsvService;
using System.IO.Compression;
using System.Globalization;
using NonFactors.Mvc.Lookup;
using OmniApp.Data.Services;
using OmniApp.UI.Models;
using System.Text;
using OmniApp.UI.Areas.SMS.Actors;
using Akka.Actor;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Domain.UserModels;
using OmniApp.Services.LoggerService;
using OmniApp.UI.Areas.Admin.Controllers;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    /// <summary>
    /// Author : Amey
    /// Controller responsible for managing Archive Report.
    /// </summary>

    [Authorize]
    [Area("Sms")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.SMS)]
    public class SmsArchiveReportController : BaseController
    {
        private readonly IArchiveService _archiveService;
        private readonly IUsersService _usersService;
        private readonly IWorkContext _workContext;
        private readonly ICsvService _csvService;
        private readonly IDbService _dbService;
        private readonly INLogService nLogService;
        private readonly ActorSystem _actorSystem;
        private readonly IActorRef _archiveReportActor;
        private readonly IActorRef _csvExportActor;

        public SmsArchiveReportController(
            IArchiveService archiveService,
            IUsersService usersService,
            IWorkContext workContext,
            ICsvService csvService,
            IDbService dbService,
            IServiceProvider serviceProvider, INLogService nLogService)
        {
            _archiveService = archiveService;
            _usersService = usersService;
            _workContext = workContext;
            _csvService = csvService;
            _dbService = dbService;
            this.nLogService = nLogService;

            // Initialize Akka.NET actor system and actors
            //var setup = DependencyResolverSetup.Create(serviceProvider);
            _actorSystem = ActorSystem.Create("sms-archive-report-system");
            _archiveReportActor = _actorSystem.ActorOf(Props.Create(() => new ArchiveReportActor(archiveService, usersService)), "archiveReportActor");
            _csvExportActor = _actorSystem.ActorOf(Props.Create(() => new CsvExportActor(csvService)), "csvExportActor");
        }

        #region For public methods

        /// <summary>
        /// Author : Amey
        /// Displays the Index page for ArchiveDBReport.
        /// If a user is authenticated, sets the ViewBag with the current user's RoleId.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (Request.Headers["X-Requested-With"] == "ArchiveReportXMLHttpRequest")
            {
                // Return partial view for AJAX requests (without layout)
                ViewData["Layout"] = null;
                return View();
            }
            return View();
        }

        #endregion

        #region Autosuggestion Username

        /// <summary>
        /// Author : Amey
        /// Retrieves JSON data representing people based on the provided filter or Autocomplete name suggestions.
        /// </summary>
        /// <param name="filter">Filter criteria for retrieving people data.</param>
        /// <returns>JSON data representing people.</returns>
        [HttpGet]
        public JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(_dbService, _workContext);
            lookup.Filter = filter;
            return Json(lookup.GetData());
        }

        #endregion

        #region For Archive Report 

        /// <summary>
        /// Generates a delivery count report based on the provided date range and user information.
        /// Validates input dates and user roles before fetching data from the archive service.
        /// If the user has role ID 1, retrieves data for a specific username; otherwise, retrieves data based on the current user's ID.
        /// <param name="form">The form collection containing parameters.</param>
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> DeliveryCountReport(IFormCollection form)
        {
            nLogService.Info("Starting DeliveryCountReport...", typeof(SmsSystemTrafficController));

            string fromDate = GetValueFromForm(form, "FromDate");
            string toDate = GetValueFromForm(form, "ToDate");

            nLogService.Info($"Raw fromDate: {fromDate}, toDate: {toDate}", typeof(SmsSystemTrafficController));

            string dateFormat = "MM/dd/yyyy";

            if (!DateTime.TryParseExact(fromDate.Trim(), dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime _fromDate))
            {
                nLogService.Error("Invalid fromDate format.", typeof(SmsSystemTrafficController));
                return Json(new { success = false, errorMessage = "Invalid fromDate format." });
            }

            if (!DateTime.TryParseExact(toDate.Trim(), dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime _toDate))
            {
                nLogService.Error("Invalid toDate format.", typeof(SmsSystemTrafficController));
                return Json(new { success = false, errorMessage = "Invalid toDate format." });
            }

            if (_fromDate > _toDate)
            {
                nLogService.Error($"FromDate {_fromDate} is after ToDate {_toDate}.", typeof(SmsSystemTrafficController));
                return Json(new { success = false, errorMessage = "The start date must be before the end date." });
            }

            if (_fromDate.Month != _toDate.Month || _fromDate.Year != _toDate.Year)
            {
                nLogService.Error("Dates must be in the same month and year.", typeof(SmsSystemTrafficController));
                return Json(new { success = false, errorMessage = "Please select dates from the same month." });
            }

            fromDate = Helper.GetSqlDateTime(_fromDate, DateConvertFormat.BeginingOfDay);
            toDate = Helper.GetSqlDateTime(_toDate, DateConvertFormat.EndOfDay);

            nLogService.Info($"Normalized fromDate: {fromDate}, toDate: {toDate}", typeof(SmsSystemTrafficController));

            TempData.Keep();

            string username = GetValueFromForm(form, "username");
            nLogService.Info($"Form username: {username}", typeof(SmsSystemTrafficController));

            var user = _workContext.CurrentUser;

            if (user == null)
            {
                nLogService.Error("Current user is null.", typeof(SmsSystemTrafficController));
                return Json(new { success = false, errorMessage = "User not found." });
            }

            nLogService.Info($"Current user ID: {user.UserId}, Role: {user.RoleId}", typeof(SmsSystemTrafficController));

            if (user.RoleId == (int)EnumUserRoles.Admin || user.RoleId == (int)EnumUserRoles.Reseller)
            {
                if (string.IsNullOrWhiteSpace(username))
                {
                    nLogService.Error("Username is empty or null for Admin/Reseller.", typeof(SmsSystemTrafficController));
                    return Json(new { success = false, errorMessage = "Please enter initials and select username from the dropdown." });
                }

                var selectedUser = await ValidateParentAndItsChildUserAccessAsync(username);

                if (selectedUser == null)
                {
                    nLogService.Error($"Selected user not found for username: {username}", typeof(SmsSystemTrafficController));
                    return Json(new { success = false, errorMessage = "User not found." });
                }

                nLogService.Info($"Selected user ID: {selectedUser.User.UserId}", typeof(SmsSystemTrafficController));

                var list = _archiveService.GetDeliveryStatusInfo(selectedUser.User.UserId, fromDate, toDate).ToList();

                if (!list.Any())
                {
                    nLogService.Info($"No data found for username: {username}", typeof(SmsSystemTrafficController));
                    return Json(new { success = false, errorMessage = "No data available for username : " + username + "." });
                }

                nLogService.Info($"Returning data for selected user: {username} - {list.Count} rows.", typeof(SmsSystemTrafficController));
                return PartialView("_IndexGrid", list);
            }
            else
            {
                var list = _archiveService.GetDeliveryStatusInfo(user.UserId, fromDate, toDate).ToList();

                if (!list.Any())
                {
                    nLogService.Info("No data available for current user.", typeof(SmsSystemTrafficController));
                    return Json(new { success = false, errorMessage = "No data available." });
                }

                nLogService.Info($"Returning data for current user: {user.UserId} - {list.Count} rows.", typeof(SmsSystemTrafficController));
                return PartialView("_IndexGrid", list);
            }
        }

        #endregion

        #region For Downloading CSV File

        /// <summary>
        /// Author : Amey
        /// Generates and exports CSV files containing SMS archive data based on specified date range and user information.
        /// Validates input dates and user roles before exporting data. Supports multi-file ZIP archive creation if data exceeds size limits.
        /// </summary>
        /// <param name="form">The form collection containing export parameters.</param>
        [HttpPost]
        public async Task<IActionResult> ExportCsvFile(IFormCollection form)
        {
            string username = GetValueFromForm(form, "username");
            string fromDate = GetValueFromForm(form, "FromDate");
            string toDate = GetValueFromForm(form, "ToDate");

            //if (!DateTime.TryParse(fromDate.Trim(), out DateTime FromDate) || !DateTime.TryParse(toDate.Trim(), out DateTime ToDate))
            //{
            //    return Json(new { success = false, errorMessage = "Required fields must be filled in." });
            //}
            string dateFormat = "MM/dd/yyyy";

            if (!DateTime.TryParseExact(fromDate.Trim(), dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime FromDate))
            {
                Console.WriteLine("Invalid fromDate format.");
                return Json(new { success = false, errorMessage = "Invalid fromDate format." });
            }

            if (!DateTime.TryParseExact(toDate.Trim(), dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime ToDate))
            {
                Console.WriteLine("Invalid toDate format.");
                return Json(new { success = false, errorMessage = "Invalid toDate format." });
            }

            if (FromDate > ToDate)
            {
                return Json(new { success = false, errorMessage = "The start date must be before the end date." });
            }
            if (FromDate.Month != ToDate.Month || FromDate.Year != ToDate.Year)
            {
                Console.WriteLine("Dates must be within the same month.");
                return Json(new { success = false, errorMessage = "Please select dates from the same month." });
            }
            var user = _workContext.CurrentUser;
            if (user == null)
            {
                return Json(new { success = false, errorMessage = "User not found." });
            }

            // Generate the report by asking the ArchiveReportActor
            var archiveData = await _archiveReportActor.Ask<List<SmsArchiveData>>(
            //new GenerateReportRequest(username, FromDate, ToDate));
            new GenerateReportRequest(username, FromDate.ToString("yyyy-MM-dd"), ToDate.ToString("yyyy-MM-dd")));

            if (archiveData == null || archiveData.Count == 0)
            {
                return Json(new { success = false, errorMessage = "No data available for download." });
            }

            try
            {
                // Export the CSV by asking the CsvExportActor
                string base64Zip = await _csvExportActor.Ask<string>(
                    new ExportCsvRequest(archiveData, FromDate, ToDate));
                return Json(new { success = true, fileName = "ArchiveReports.zip", fileContent = base64Zip });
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

