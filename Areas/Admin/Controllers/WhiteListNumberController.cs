using ExcelDataReader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Data;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class WhiteListNumberController(IWorkContext workContext, IWhiteListNumberService whiteListNumberService, INLogService nLogService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            return View();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from WhiteListNumbers Table and Bind in MVC GridView
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="Number">filter by Number</param>
        /// <returns>Return WhiteListNumber List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> NumbersList(int page = 1, int? rows = null, string Number = "")
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            if (userFromSessionJson != null)
            {
                Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(Number))
                    searchKeyValue.Add("Number", Number);
                //page = 1;//pagination resets to the first page

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "WhiteListNumberId", ColumnValue = 0 });
                if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                }
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await whiteListNumberService.GetListForGrid(request);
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
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Add WhiteListNumber Detail in WhiteListNumbers Table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddWhiteListNumber(WhiteListNumbers model, IFormFile file)
        {
            string msg = "";
            try
            {
                var userFromSessionJson = HttpContext.Session.GetString("SetUser");
                Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
                model.UserId = userFromSession.UserId;
                model.ModifyDate = DateTime.Now;

                if (file != null)
                {
                    List<string> numberList = new List<string>();
                    using (Stream stream = file.OpenReadStream())
                    {
                        IExcelDataReader reader = null;
                        if (file.FileName.EndsWith(".xls"))
                        {
                            reader = ExcelReaderFactory.CreateBinaryReader(stream);
                        }
                        else if (file.FileName.EndsWith(".xlsx"))
                        {
                            reader = ExcelReaderFactory.CreateOpenXmlReader(stream);
                        }
                        if (reader == null)
                        {
                            msg = "Unable to initialize Excel reader";
                            return Json(new { error = true, message = msg });
                        }
                        DataSet result = reader.AsDataSet();
                        DataTable dataTable = result.Tables[0];
                        reader.Close();
                        foreach (DataRow dr in dataTable.Rows)
                        {
                            numberList.Add(dr[0].ToString());
                            numberList = (from c in numberList
                                          select Utility.GetValidIndianFormatNumbers(c)).ToList();
                            if (await whiteListNumberService.AlredyExistNumber(numberList, model.UserId))
                            {
                                numberList.Remove(dr[0].ToString());
                            }
                        }
                        numberList.RemoveAll(string.IsNullOrWhiteSpace);
                        if (numberList.Count > 0)
                        {
                            await whiteListNumberService.BulkUploadToWhiteList(numberList, model.UserId, DateTime.Now);
                            nLogService.Info($"{numberList.Count()} Contacts are uploaded in whitelist for User {userFromSession.UserName} on {DateTime.Now} by user {workContext.CurrentUser.UserName}.", typeof(WhiteListNumberController));
                            msg = "File uploaded successfully.";
                            return Json(new { success = true, message = msg });
                        }
                        else
                        {
                            msg = "Found duplicate numbers in uploaded file.";
                            return Json(new { error = true, message = msg });
                        }
                    }
                }
                else if (model.Number != null && model.Number != "")
                {
                    if (model.WhiteListNumberId == 0)
                    {
                        if (String.IsNullOrEmpty(model.Number))
                        {
                            msg = "Please enter valid number.";
                            return Json(new { error = true, message = msg });
                        }
                        List<string> numberList = model.Number.Trim().Split(",".ToArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
                        var numbers = (from c in numberList
                                       select Utility.GetValidIndianFormatNumbers(c)).ToList();
                        numbers.RemoveAll(string.IsNullOrWhiteSpace);
                        if (!await whiteListNumberService.AlredyExistNumber(numbers, model.UserId))
                        {
                            //await whiteListNumberService.AddAsync(model);
                            await whiteListNumberService.BulkUploadToWhiteList(numbers, model.UserId, model.ModifyDate);
                            nLogService.Info("Add whitelisted number with UserId " + model.UserId + " and Number " + model.Number, typeof(WhiteListNumberController));
                            msg = "WhiteList Number Added Successfully.";
                            return Json(new { success = true, message = msg });
                        }
                        else
                        {
                            msg = "Number already exist.";
                            return Json(new { error = true, message = msg });
                        }
                    }
                }
                else
                {
                    msg = "Please enter numbers or upload a file.";
                    return Json(new { error = true, message = msg });
                }
            }
            catch (Exception ex)
            {
                msg = "An error occurred while processing the file: " + ex.Message;
                return Json(new { error = true, message = msg });
            }
            return Json(new { error = true, message = msg });
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Delete WhiteListNumber Detail from WhiteListNumbers Table
        /// </summary>
        /// <param name="whiteListNumberId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteWhiteListNumber(int whiteListNumberId)
        {
            string msg = "";
            try
            {
                //WhiteListNumbers whiteListNumbers = await whiteListNumberService.GetByIdAsync(whiteListNumberId);
                long deletedId = await whiteListNumberService.DeleteAsync(whiteListNumberId);
                nLogService.Info("Whitelisted number Id " + deletedId + " deleted by user " + workContext.CurrentUser.UserName + " on " + DateTime.Now, typeof(WhiteListNumberController));
                msg = "WhiteList Number Deleted SuccessFully.";
                return Json(new { success = true, message = msg });
            }
            catch (Exception ex)
            {
                msg = "Something went wrong.Please try again." + ex;
                return Json(new { error = true, message = msg });
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Delete WhiteListNumber Detail from WhiteListNumbers Table
        /// </summary>
        /// <param name="whiteListNumberIds"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteMultipleNumbers(List<int> whiteListNumberIds)
        {
            string msg = "";
            try
            {
                foreach (int numberId in whiteListNumberIds)
                {
                    WhiteListNumbers whiteListNumbers = await whiteListNumberService.GetByIdAsync(numberId);
                    nLogService.Info("Delete whitelisted numbers with UserId " + whiteListNumbers.UserId + " and Number " + whiteListNumbers.Number, typeof(WhiteListNumberController));
                }
                await whiteListNumberService.DeleteMultipleNumbers(whiteListNumberIds);
                msg = "WhiteList Numbers Deleted SuccessFully.";
                return Json(new { success = true, message = msg });
            }
            catch (Exception ex)
            {
                msg = "Something went wrong.Please try again." + ex;
                return Json(new { error = true, message = msg });
            }
        }
    }
}