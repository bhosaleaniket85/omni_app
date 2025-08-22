using ExcelDataReader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using System.Data;

namespace OmniApp.UI.Areas.Client.Controllers
{
    [Authorize]
    [Area("Client")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess]
    public class BlackListNumbersController(IBlackListNumbersService blacklistnumbersService, IWorkContext workContext) : BaseController
    {
        [HttpGet]
        // GET: BlackListNumbersController
        public async Task<ActionResult> Index()
        {
            return View();
        }

        [HttpGet]
        public virtual async Task<IActionResult> BlackListNumbersList(int page = 1, int? rows = null, string BlackListNumber = "")
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            var userid = workContext.CurrentUser.UserId;

            if (userid > 0)
            {
                if (!string.IsNullOrEmpty(BlackListNumber))
                    searchKeyValue.Add("Number", BlackListNumber);
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userid });
                //  DataSourceRequest request = new DataSourceRequest { Page = (page - 1 ?? 0), Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await blacklistnumbersService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                return PartialView("_IndexGrid", result.Data);
            }
            return View();
        }

        public async Task<string> DeleteBlackListNUmber(int blackListNumberId)
        {
            string message = string.Empty;
            try
            {
                var server = blacklistnumbersService.DeleteAsync(blackListNumberId).Result;
                message = "Success# Blacklist number Deleted SuccessFully !!";
                return message;
            }
            catch (Exception ex)
            {
                ErrorNotification("Error#" + ex.Message);
                return message;
            }
        }

        [HttpGet]
        public virtual async Task<IActionResult> GetBlackListNumbers(int blackListNumberId)
        {
            BlacklistNumbers model = await blacklistnumbersService.GetByIdAsync(blackListNumberId);
            return PartialView("_AddEditBlackListNumbers", model);
        }
        //AddOrEdit
        [HttpPost]
        public async Task<IActionResult> AddOrEditBlackListNumber(IFormCollection form)
        {
            var user = workContext.CurrentUser;

            try
            {
                int blackListNumberId = GetIntValueFromForm(form, "BlackListNumberId");
                string number = GetValueFromForm(form, "Number");
                int userId = user.UserId;

                if (blackListNumberId == 0)
                {
                    List<string> numberList = number
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(x => x.Trim())
                        .ToList();

                    List<string> validNumbers = new();
                    List<string> invalidNumbers = new();

                    foreach (var raw in numberList)
                    {
                        string validated = Utility.GetValidIndianFormatNumbers(raw);

                        if (string.IsNullOrWhiteSpace(validated))
                            invalidNumbers.Add(raw);
                        else
                            validNumbers.Add(validated);
                    }

                    if (invalidNumbers.Any())
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"Invalid numbers: {string.Join(", ", invalidNumbers)}. Each number must be 10 digits or 12 digits starting with 91."
                        });
                    }

                    await blacklistnumbersService.BulkUploadToBlackList(validNumbers, userId);
                    return Json(new { success = true, message = "BlackList Number(s) added successfully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }

            return View("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UploadExcelData(IFormFile uploadfile)
        {
            try
            {
                string message = string.Empty;
                if (ValidateControls(uploadfile,out message))
                {
                    List<string> numberList = new List<string>();
                    using (Stream stream = uploadfile.OpenReadStream())
                    {
                        IExcelDataReader reader = null;
                        if (uploadfile.FileName.EndsWith(".xls"))
                        {
                            reader = ExcelReaderFactory.CreateBinaryReader(stream);
                        }
                        else if (uploadfile.FileName.EndsWith(".xlsx"))
                        {
                            reader = ExcelReaderFactory.CreateOpenXmlReader(stream);
                        }
                        if (reader == null)
                        {
                            ErrorNotification("Unable to initialize Excel reader");
                            return Redirect("Index");
                        }
                       // reader.IsFirstRowAsColumnNames = true;
                        DataSet result = reader.AsDataSet();
                        DataTable dataTable = result.Tables[0];
                        reader.Close();
                        foreach (DataRow dr in dataTable.Rows)
                        {
                            numberList.Add(dr[0].ToString());
                            numberList = (from c in numberList
                                          select Utility.GetValidIndianFormatNumbers(c)).ToList();
                        }
                        numberList.RemoveAll(string.IsNullOrWhiteSpace);
                        await blacklistnumbersService.BulkUploadToBlackList(numberList, workContext.CurrentUser.UserId);
                        return Redirect("Index");
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorNotification($"An error occurred: {ex.Message}");
                return Redirect("Index");
            }
           return Redirect("Index");
        }

        /// <summary>
        /// Author :  Aamin
        /// Delete Manage Contacts by contactid from contacts Table
        /// </summary>
        /// <param name="numbers"></param>
        /// <returns></returns>     
        public async Task<IActionResult> DeleteSelected(string numbers)
        {
            if (string.IsNullOrWhiteSpace(numbers))
            {
                return Json(new { success = false, message = "Please select at least one Number to delete." });
            }

            try
            {
                // Parse comma-separated string to int[]
                int[] numberArray = numbers
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(n => int.TryParse(n, out int id) ? id : -1)
                    .Where(id => id != -1)
                    .ToArray();

                if (numberArray.Length == 0)
                {
                    return Json(new { success = false, message = "Invalid number format." });
                }

                var results = await blacklistnumbersService.DeleteMultipleAsync(numberArray);

                if (results.All(result => result != 0))
                {
                    return Json(new { success = true, message = "Numbers Deleted Successfully !!" });
                }
                else
                {
                    return Json(new { success = false, message = "An error occurred while deleting Numbers !!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Unexpected error: {ex.Message}" });
            }
        }



        #region validation control
        public bool ValidateControls(IFormFile uploadfile, out string message)
        {
            message = "";
            bool isValidate = true;

            if (uploadfile == null || uploadfile.Length == 0)
            {
                message = "Please upload your file";
                return false;
            }
            if (!(uploadfile.FileName.EndsWith(".xls") || uploadfile.FileName.EndsWith(".xlsx")))
            {
                message = "This file format is not supported";
                return false;
            }
            return isValidate;
        }
        #endregion validation control

    }
}
