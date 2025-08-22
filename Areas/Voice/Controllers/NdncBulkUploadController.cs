using CsvHelper;
using CsvHelper.Configuration;
using Dapper;
using ExcelDataReader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.VisualBasic.FileIO;
using OmniApp.Data.Services;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Areas.Voice.Models;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Collections.Concurrent;
using System.Data;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class NdncBulkUploadController(INdncBulkUploadService ndncBulkUploadService, IDbService dbService, IHubContext<UploadProgressHub> hubContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        #region single number uploadng
        [HttpPost]
        public async Task<IActionResult> UploadSingleNumber(string singleNumber)
        {
            try
            {
                var formattedNumber = FormatNumber(singleNumber);
                if (string.IsNullOrEmpty(formattedNumber))
                {
                    return BadRequest("Invalid mobile number.");
                }

                string tableName = $"ndnc{formattedNumber.Substring(0, 2)}";
                await ndncBulkUploadService.EnsureTableExists(tableName);

                if (await ndncBulkUploadService.IsNumberExists(tableName, formattedNumber))
                {
                    ErrorNotification("Number exist!", true);
                }

                await ndncBulkUploadService.InsertNumber(tableName, formattedNumber);

                SuccessNotification("Number added successfully!", true);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }
        #endregion
      
        #region Bulk number uploadng
        [HttpPost]
        public async Task<IActionResult> UploadFile(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return Json(new { success = false, message = "Please upload a valid file." });
                }
                string sessionId = Guid.NewGuid().ToString();
                UploadProgress[sessionId] = (0, 0);
                using (var stream = file.OpenReadStream())
                {
                    string fileExtension = Path.GetExtension(file.FileName).ToLower();
                    if (fileExtension == ".xlsx") await ProcessExcelFileInChunks(stream, sessionId);
                    else if (fileExtension == ".csv") await ProcessCsvFileInChunks(stream, sessionId);
                    else if (fileExtension == ".txt") await ProcessTxtFileInChunks(stream, sessionId);
                    else return Json(new { success = false, message = "Unsupported file format." });
                }
                return Json(new { success = true, sessionId });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        private async Task ProcessExcelFileInChunks(Stream stream, string sessionId)
        {
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
            using var reader = ExcelReaderFactory.CreateReader(stream);
            var ds = reader.AsDataSet(new ExcelDataSetConfiguration
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true }
            });

            if (ds.Tables.Count == 0) return;
            DataTable table = ds.Tables[0];

            // 👇 Normalize header
            if (table.Columns.Count > 0)
                table.Columns[0].ColumnName = "Ph";

            int totalNumbers = table.Rows.Count;
            int batchSize = 50000;
            int totalBatches = (int)Math.Ceiling((double)totalNumbers / batchSize);
            int uploadedBatches = 0;

            UploadProgress[sessionId] = (uploadedBatches, totalBatches);
            await hubContext.Clients.All.SendAsync("UpdateProgress", sessionId, uploadedBatches, totalBatches);

            var batch = new HashSet<string>();
            List<Task> uploadTasks = new();

            foreach (DataRow row in table.Rows)
            {
                string rawNumber = row["Ph"]?.ToString(); // 👈 use "Ph" now
                var formattedNumber = FormatNumber(rawNumber);
                if (!string.IsNullOrEmpty(formattedNumber))
                    batch.Add(formattedNumber);

                if (batch.Count >= batchSize)
                {
                    uploadTasks.Add(ProcessAndUploadNumbers(batch));
                    batch = new HashSet<string>();
                    uploadedBatches++;
                    UploadProgress[sessionId] = (uploadedBatches, totalBatches);
                    await hubContext.Clients.All.SendAsync("UpdateProgress", sessionId, uploadedBatches, totalBatches);
                }
            }

            if (batch.Count > 0)
            {
                uploadTasks.Add(ProcessAndUploadNumbers(batch));
                uploadedBatches++;
                UploadProgress[sessionId] = (uploadedBatches, totalBatches);
                await hubContext.Clients.All.SendAsync("UpdateProgress", sessionId, uploadedBatches, totalBatches);
            }

            await Task.WhenAll(uploadTasks);
        }
        private async Task ProcessCsvFileInChunks(Stream stream, string sessionId)
        {
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                PrepareHeaderForMatch = args => "Ph" // 👈 Map every header to "Ph"
            };

            using var csv = new CsvReader(reader, config);
            var allNumbers = new List<string>();

            await foreach (var record in csv.GetRecordsAsync<dynamic>())
            {
                string rawNumber = record.Ph;
                var formattedNumber = FormatNumber(rawNumber);
                if (!string.IsNullOrEmpty(formattedNumber))
                    allNumbers.Add(formattedNumber);
            }

            int totalNumbers = allNumbers.Count;
            int batchSize = 50000;
            int totalBatches = (int)Math.Ceiling((double)totalNumbers / batchSize);
            int uploadedBatches = 0;
            UploadProgress[sessionId] = (uploadedBatches, totalBatches);
            await hubContext.Clients.All.SendAsync("UpdateProgress", sessionId, uploadedBatches, totalBatches);

            List<Task> uploadTasks = new();
            for (int i = 0; i < totalNumbers; i += batchSize)
            {
                var batch = allNumbers.Skip(i).Take(batchSize).ToHashSet();
                uploadTasks.Add(ProcessAndUploadNumbers(batch));
                uploadedBatches++;
                UploadProgress[sessionId] = (uploadedBatches, totalBatches);
                await hubContext.Clients.All.SendAsync("UpdateProgress", sessionId, uploadedBatches, totalBatches);
            }

            await Task.WhenAll(uploadTasks);
        }
        private async Task ProcessTxtFileInChunks(Stream stream, string sessionId)
        {
            var allNumbers = new List<string>();
            using (var reader = new StreamReader(new BufferedStream(stream, 8192)))
            {
                while (!reader.EndOfStream)
                {
                    var line = await reader.ReadLineAsync();
                    var formattedNumber = FormatNumber(line);
                    if (!string.IsNullOrEmpty(formattedNumber))
                        allNumbers.Add(formattedNumber);
                }
            }
            int totalNumbers = allNumbers.Count;
            int batchSize = 50000;
            int totalBatches = (int)Math.Ceiling((double)totalNumbers / batchSize);
            int uploadedBatches = 0;
            UploadProgress[sessionId] = (uploadedBatches, totalBatches);
            await hubContext.Clients.All.SendAsync("UpdateProgress", sessionId, uploadedBatches, totalBatches);
            List<Task> uploadTasks = new();
            for (int i = 0; i < totalNumbers; i += batchSize)
            {
                var batch = allNumbers.Skip(i).Take(batchSize).ToHashSet();
                uploadTasks.Add(ProcessAndUploadNumbers(batch));
                uploadedBatches++;
                UploadProgress[sessionId] = (uploadedBatches, totalBatches);
                await hubContext.Clients.All.SendAsync("UpdateProgress", sessionId, uploadedBatches, totalBatches);
            }
            await Task.WhenAll(uploadTasks);
        }

        #endregion

        #region public methods
        private string FormatNumber(string number)
        {
            if (string.IsNullOrWhiteSpace(number)) return null;
            number = Regex.Replace(number, @"[^\d]", "");
            if (number.StartsWith("91")) number = number.Substring(2);
            else if (number.StartsWith("0")) number = number.TrimStart('0');
            return number.Length == 10 ? number : null;
        }

        private static readonly ConcurrentDictionary<string, (int UploadedBatches, int TotalBatches)> UploadProgress
            = new ConcurrentDictionary<string, (int, int)>();

        private async Task ProcessAndUploadNumbers(HashSet<string> numbers)
        {
            if (numbers.Count == 0) return;

            List<Task> uploadTasks = new List<Task>();

            foreach (var group in numbers.GroupBy(num => $"ndnc{num.Substring(0, 2)}"))
            {
                string tableName = group.Key;
                await ndncBulkUploadService.EnsureTableExists(tableName);
                uploadTasks.Add(ndncBulkUploadService.BulkInsertNumbers(tableName, group.ToList()));
            }

            await Task.WhenAll(uploadTasks);
        }

        #region upload prgress
        [HttpGet]
        public IActionResult GetUploadProgress(string sessionId)
        {
            if (string.IsNullOrEmpty(sessionId) || !UploadProgress.ContainsKey(sessionId))
            {
                return Json(new { uploadedBatches = 0, pendingBatches = 0 });
            }

            var progress = UploadProgress[sessionId];
            int pendingBatches = progress.TotalBatches - progress.UploadedBatches;

            return Json(new
            {
                uploadedBatches = progress.UploadedBatches,
                pendingBatches,
                totalBatches = progress.TotalBatches
            });
        }
        #endregion

        #endregion


    }
}


