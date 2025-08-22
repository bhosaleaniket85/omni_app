using ExcelDataReader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Data;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles =RoleNames.Admin)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class GlobalNumbersController(IGlobalNumbersService globalNumbersService, IWorkContext workContext) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from GlobalNumbers Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="number"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return GlobalNumbers List</returns>
        [HttpGet] 
        public virtual async Task<IActionResult> GlobalNumbersList(string number = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(number))
                searchKeyValue.Add("Number", number);         

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "Number", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await globalNumbersService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }
     
        /// <summary>
        /// This Method Add or Edit GlobalNumber
        /// </summary>
        /// <param name="form"></param>
        /// <param name="uploadfile"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditGlobalNumber(IFormCollection form, IFormFile uploadfile)
        {
            var user = workContext.CurrentUser;
            try
            {
                string number = GetValueFromForm(form, "Number");
                int TypeOfNumber = Convert.ToInt32(form["TypeOfNumber"]);
                string remarks = GetValueFromForm(form, "Remarks");

                if (!string.IsNullOrEmpty(number) || uploadfile != null)
                {
                    if (TypeOfNumber == 1)
                    {
                        string formattedNumber = Utility.GetValidIndianFormatNumbers(number);
                        if (await globalNumbersService.IsGlobalNumberExist(formattedNumber))
                        {
                            var result = await globalNumbersService.RemoveGlobalNumber(formattedNumber);  // number is deleted here
                            //SuccessNotification("Global number removed from blacklist and whitelist successfully.", true);
                            return Json(new { success = true, message = "Global number removed from blacklist successfully." });
                        }
                        else
                        {
                            return Json(new { success = false, message = "Global number already not in blacklist." });
                        }
                    }
                    else if (TypeOfNumber == 2 && uploadfile == null)
                    {                      
                        string formattedNumber = Utility.GetValidIndianFormatNumbers(number);
                        if (!await globalNumbersService.IsGlobalNumberExist(formattedNumber))                      
                        {
                            var objNumber = new GlobalNumbers
                            {
                                Number = formattedNumber,
                                Remarks = remarks,
                                TypeOfNumber = TypeOfNumber,
                                DateTimeAdded = DateTime.Now,
                            };
                            await globalNumbersService.AddAsync(objNumber);
                            return Json(new { success = true, message = "Global Number Added Successfully." });
                        }
                        else
                        {
                            return Json(new { success = false, message = "Number already exists!..." });
                        }
                    }
                    else
                    {
                        if (uploadfile != null)
                        {
                            string message = string.Empty;

                            if (ValidateControls(uploadfile, out message))
                            {
                                List<string> fileNumberList = new List<string>();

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

                                    if (reader != null)
                                    {
                                        DataSet result = reader.AsDataSet();
                                        DataTable dataTable = result.Tables[0];
                                        reader.Close();

                                        foreach (DataRow dr in dataTable.Rows)
                                        {
                                           string formattedNumber = Utility.GetValidIndianFormatNumbers(dr[0].ToString());
                                            fileNumberList.Add(formattedNumber);
                                        }

                                        fileNumberList.RemoveAll(string.IsNullOrWhiteSpace);
                                        bool isUpload = await globalNumbersService.BulkUploadToBlackList(fileNumberList, TypeOfNumber, remarks);
                                        if (isUpload)
                                        {
                                            return Json(new { success = true, message = "Bulk upload to blacklist completed successfully." });
                                        }
                                        else
                                        {
                                            return Json(new { success = false, message = "Error during bulk upload - some Numbers allready blacklisted." });
                                        }
                                    }
                                }
                            }
                        }                        
                    }
                }
                else
                {
                    return Json(new { success = false, message = "Not a valid number!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            return Redirect("Index");
        }

        /// <summary>
        /// Author :  Mayuri
        /// Delete GlobalNumber by Number from GlobalNumbers Table
        /// </summary>
        /// <param name="numbers"></param>
        /// <returns></returns>     
        public async Task<IActionResult> DeleteSelected(string numbers)
        {           
            // Check if no numbers are selected
            if (numbers == null || !numbers.Any())
            {
                return Json(new { success = false, message = "Please select at least one Number to delete." });
            }

            string[] numberArray = numbers.Split(',');
            try
            {
                var results = await globalNumbersService.DeleteAsync(numberArray);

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
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// upload file validation control
        /// </summary>
        /// <param name="uploadfile"></param>
        /// <returns>message</returns>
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
    }
}