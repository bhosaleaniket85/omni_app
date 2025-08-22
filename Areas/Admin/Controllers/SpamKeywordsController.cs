using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Data;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    /// <summary>
    /// Spam Keyword is used to add keyword as a spam for security reason.
    /// </summary>
    [Authorize(Roles = RoleNames.Admin)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class SpamKeywordsController(ISpamKeywordsService _spamKeywordService, IDbService dbService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Author :  Priyanka 
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="Keyword">filter Keyword</param>
        /// <returns>Grid list of records</returns>
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        [HttpGet]
        public async Task<IActionResult> SpamKeywordsList(int page = 1, int? rows = null, string? Keyword = "")

        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(Keyword))
                searchKeyValue.Add("Keyword", Keyword);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.GreaterThen, Column = "SpamKeywordId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await _spamKeywordService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;

            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }

            return PartialView("_IndexGrid", result.Data);
        }
        /// <summary>
        /// Author :  Priyanka
        /// This Method Add or Edit Spam Keywords
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditKeywords(SpamKeywords model)
        {
            try
            {
                int spamKeywordId = (int)model.SpamKeywordId;

                if (!await _spamKeywordService.IsKeywordExistsAsync(model.Keyword, spamKeywordId))
                {
                    if (spamKeywordId == 0)
                    {
                        SpamKeywords objKeyword = new SpamKeywords
                        {
                            Keyword = model.Keyword,
                            IsActive = model.IsActive,
                            NotifyEnabled = model.NotifyEnabled,
                            ModifyDate = DateTime.Now,
                            LockAccount = model.LockAccount,
                        };
                        await _spamKeywordService.AddAsync(objKeyword);
                        return Json(new { success = true, message = "SpamKeyword Added Successfully." });
                        //SuccessNotification("SpamKeyword Added Successfully.", true);
                        //return RedirectToAction("Index");
                    }
                    else
                    {
                        var objKeyword = await _spamKeywordService.GetByIdAsync(spamKeywordId);
                        if (objKeyword != null)
                        {
                            objKeyword.Keyword = model.Keyword;
                            objKeyword.IsActive = model.IsActive;
                            objKeyword.NotifyEnabled = model.NotifyEnabled;
                            objKeyword.ModifyDate = DateTime.Now;
                            objKeyword.LockAccount = model.LockAccount;
                            await _spamKeywordService.UpdateAsync(objKeyword);
                        }
                        //SuccessNotification("SpamKeyword Updated Successfully.", true);
                        //return RedirectToAction("Index");
                        return Json(new { success = true, message = "SpamKeyword Updated Successfully." });
                    }
                }
                else
                {
                    //SuccessNotification("Keyword already exists!..", true);
                    //return RedirectToAction("Index");
                    return Json(new { success = false, message = "Keyword already exists!.." });
                }
            }
            catch (Exception ex)
            {
                //ErrorNotification(ex.Message);
                //return Redirect("Index");
                return Json(new { success = false, message = ex.Message });
            }
        }
        /// <summary>
        /// Author :  Priyanka
        /// Delete Spam Keywords from SpamKeywords Table
        /// </summary>
        /// <param name="spamKeywordId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteSpamKeyword(int spamKeywordId)
        {
            string message = string.Empty;
            try
            {

                long keyword = await _spamKeywordService.DeleteAsync(spamKeywordId);
                if (keyword != 0)
                {
                    //TempData["SuccessMsg"] = "Spamkeyword Deleted SuccessFully !!";
                    return Json(new { success = true, message = "Spamkeyword Deleted SuccessFully !!" });
                }
                else
                {
                    //TempData["ErrorMsg"] = "Error Occured while we are deleting Spamkeyword !!";
                    return Json(new { success = false, message = "Error Occured while we are deleting Spamkeyword !!" });
                }

            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred: " + ex.Message });

                //TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
            }
            //return message;
        }

        #region BulkUpload
        /// <summary>
        /// This Method Uploads Bulk PRINumbers.
        /// </summary>
        /// <param name="file"></param>
        /// <param name="model"></param>
        /// <returns>Returns Numbers of Uploads,Duplicates,NotValidNumber Counts.</returns>
        [HttpPost]
        public async Task<IActionResult> ImportSpamkeyword(IFormFile file, SpamKeywords model)
        {
            bool isUploaded = true;
            string message = "File upload failed";
            string responseMessage = string.Empty;

            if (!ValidateControls(file, out message))
                return Json(new { success = false, message });

            try
            {
                using (Stream stream = file.OpenReadStream())
                {
                    System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
                    DataTable dtRecord = ExcelManager.ExcelToDataTable(stream, file.FileName, true);

                    if (dtRecord == null || dtRecord.Rows.Count == 0)
                        return Json(new { success = false, message = "No record found." });

                    // Get existing keywords for duplication check
                    IReadOnlyList<string> existingKeywords = _spamKeywordService.GetKeywordsOnly().Result;
                    HashSet<string> existingSet = new HashSet<string>(existingKeywords, StringComparer.OrdinalIgnoreCase);

                    // Schema prep
                    DataTable dt = new DataTable();
                    var adapter = new MySqlDataAdapter("SELECT * FROM SpamKeywords", dbService.GetConnectionString());
                    adapter.FillSchema(dt, SchemaType.Mapped);

                    // Error tracking
                    List<int> blankKeywordRows = new();
                    List<int> duplicateKeywordRows = new();

                    int successfulInserts = 0;
                    int rowIndex = 1;

                    foreach (DataRow row in dtRecord.Rows)
                    {
                        string keyword = Convert.ToString(row[0])?.Trim();

                        if (string.IsNullOrEmpty(keyword))
                        {
                            blankKeywordRows.Add(rowIndex);
                            rowIndex++;
                            continue;
                        }

                        if (existingSet.Contains(keyword))
                        {
                            duplicateKeywordRows.Add(rowIndex);
                            rowIndex++;
                            continue;
                        }

                        // Valid keyword row
                        DataRow newRow = dt.NewRow();
                        newRow["Keyword"] = keyword;
                        newRow["IsActive"] = model.IsActive;
                        newRow["LockAccount"] = model.LockAccount;
                        newRow["NotifyEnabled"] = model.NotifyEnabled;
                        newRow["ModifyDate"] = DateTime.Now;

                        dt.Rows.Add(newRow);
                        successfulInserts++;
                        rowIndex++;
                    }

                    // Only insert if valid rows exist
                    if (successfulInserts > 0)
                        _spamKeywordService.BulkUploadToSpamKeywords(dt, out responseMessage);

                    // Format result message
                    var errorMessages = new List<string>();
                    if (blankKeywordRows.Any())
                        errorMessages.Add($"Blank keyword at rows: {string.Join(", ", blankKeywordRows)}");
                    if (duplicateKeywordRows.Any())
                        errorMessages.Add($"Duplicate keyword at rows: {string.Join(", ", duplicateKeywordRows)}");

                    if (successfulInserts > 0)
                    {
                        string successMessage = $"{successfulInserts} record(s) inserted successfully. {responseMessage}";
                        errorMessages.Insert(0, successMessage);
                        return Json(new { success = true, message = string.Join("<br>", errorMessages) });
                    }
                    else
                    {
                        errorMessages.Insert(0, "No valid data to insert.");
                        return Json(new { success = false, message = string.Join("<br>", errorMessages) });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Exception occurred: " + ex.Message });
            }
        }

        #endregion

        #region OtherMethods
        /// <summary>
        /// This Method Validate File Control
        /// </summary>
        /// <param name="file"></param>
        /// <param name="message"></param>
        /// <returns></returns>
        public bool ValidateControls(IFormFile file, out string message)
        {
            message = "";
            bool isValidate = true;

            if (file == null || file.Length == 0)
            {
                message = "Please select file for upload.";
                return false;
            }
            if (!(file.FileName.ToLower().EndsWith(".xls") || file.FileName.ToLower().EndsWith(".xlsx")))
            {
                message = "This file format is not supported.";
                return false;
            }

            return isValidate;
        }
        /// <summary>
        /// Author :  Priyanka
        /// Get Spam Keywords from SpamKeywords Table
        /// </summary>
        /// <param name="spamKeywordId"></param>
        /// <returns>Return SpamKeywords Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetSpamKeywords(int spamKeywordId)
        {
            SpamKeywords model = await _spamKeywordService.GetByIdAsync(spamKeywordId);
            return PartialView("_AddEditKeywords", model);
        }
        #endregion
    }
}
