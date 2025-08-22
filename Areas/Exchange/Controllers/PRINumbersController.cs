using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MySqlConnector;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Data;

namespace OmniApp.UI.Areas.Exchange.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Exchange")]
    [Route("[area]/[controller]/[action]")]
    public class PRINumbersController(IWorkContext workContext, IPRINumbersService priNumbersService, IUsersService usersService, IAsteriskServerService asteriskServerService, IDbService dbService) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            //var callingChannelsList = await callingChannelsService.GetAllActiveChannelsAsync();
            //ViewBag.CallingChannels = new SelectList(callingChannelsList, "CallingChannelId", "CallingChannel");
            var asteriskServersList = await asteriskServerService.GetAllActiveAsteriskServersAsync();
            ViewBag.AsteriskServers = new SelectList(asteriskServersList, "AsteriskServerId", "ServerName");
            var usersList = await usersService.GetAllUsersList();
            ViewBag.UsersList = new SelectList(usersList, "UserId", "UserName");
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from PRINumbers Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="number"></param>
        /// <param name="maskNumber"></param>
        /// <param name="userName"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return PRINumbers List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> PRINumbersList(string number = "", string maskNumber = "", string userName = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(number))
                searchKeyValue.Add("Number", number);
            if (!string.IsNullOrEmpty(maskNumber))
                searchKeyValue.Add("MaskNumber", maskNumber);
            if (!string.IsNullOrEmpty(userName))
                searchKeyValue.Add("UserName", userName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "PriNumberId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await priNumbersService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Mayuri
        /// Get PRINumberDetailByPRINumberId from PRINumbers Table
        /// </summary>
        /// <param name="priNumberId"></param>
        /// <returns></returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetPRINumber(int priNumberId)
        {
            PRINumbers model = await priNumbersService.GetByIdAsync(priNumberId);
            //var callingChannelsList = await callingChannelsService.GetAllActiveChannelsAsync();
            //ViewBag.CallingChannels = new SelectList(callingChannelsList, "CallingChannelId", "CallingChannel", model.CallingChannelId);
            var asteriskServersList = await asteriskServerService.GetAllActiveAsteriskServersAsync();
            ViewBag.AsteriskServers = new SelectList(asteriskServersList, "AsteriskServerId", "ServerName", model.AsteriskServerId);
            var usersList = await usersService.GetAllUsersList();
            ViewBag.UsersList = new SelectList(usersList, "UserId", "UserName");
            return PartialView("_AddOrEditPRINumber", model);
        }
        /// <summary>
        /// Author :  Mayuri
        /// This Method Add or Edit PRINumber
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditPRINumber(PRINumbers model)
        {
            try
            {
                if (!string.IsNullOrEmpty(Utility.GetValidIndianFormatIntegratedNumbers(model.Number)))
                {
                    string callingChannel = await asteriskServerService.GetCallingChannelByAsteriskServerId(model.AsteriskServerId);
                    int userId = 0;
                    int resellerUserId = 0;
                    int topResellerUserId = 0;
                    int userRoleId = usersService.GetUserRoleByUserId(workContext.CurrentUser.UserId).Result;
                    if (userRoleId == (int)EnumRole.Reseller)
                    {
                        var resellerUser = usersService.GetParentHeirarchyUserView(model.UserId);
                        resellerUserId = model.UserId;
                        topResellerUserId = resellerUser.Result.UserId;
                        userId = workContext.CurrentUser.UserId;
                    }
                    else
                    {
                        resellerUserId = model.ResellerUserId;
                        topResellerUserId = model.ResellerUserId;
                        userId = workContext.CurrentUser.UserId;
                    }

                    if (model.PriNumberId == 0)
                    {
                        if (!await priNumbersService.IsPRINumberExistsAsync(model.Number))
                        {
                            PRINumbers pRINumbers = new PRINumbers
                            {
                                Number = model.Number,
                                AsteriskServerId = model.AsteriskServerId,
                                MaskNumber = model.MaskNumber,
                                ConfigureDate = model.ConfigureDate,    // Currently Default
                                Status = model.Status,
                                CallingChannel = callingChannel,
                                CategoryType = 1,
                                LastCallReceived = DateTime.Now,
                                HitsPerDay = 10,
                                RingingWait = model.RingingWait,
                                ChannelAllowed=model.ChannelAllowed,
                                LastReleaseDate = DateTime.Now,    // Currently Default
                                TotalUnits = 1,
                                BillingCycleDate = DateTime.Now,
                                ProductId = model.ProductId,
                                NumberType = model.NumberType,
                                StartDate = model.StartDate,    // Currently Default
                                EndDate = model.EndDate,        // Currently Default
                                Remarks = model.Remarks,
                                UserId = userId,
                                ResellerUserId = resellerUserId,
                                TopResellerUserId = topResellerUserId
                            };
                            await priNumbersService.AddAsync(pRINumbers);
                            //SuccessNotification("PRI Number Added Successfully.", true);
                            return Json(new { success = true, message = "PRI Number Added Successfully." });
                            //return RedirectToAction("Index");
                        }
                        else
                        {
                            //ErrorNotification("PRINumber already exists!..", true);
                            return Json(new { success = false, message = "PRINumber already exists!.." });
                            //return RedirectToAction("Index");
                        }
                    }
                    else
                    {
                        var pRINumbers = await priNumbersService.GetByIdAsync(model.PriNumberId);
                        if (pRINumbers != null)
                        {
                            pRINumbers.Number = model.Number;
                            pRINumbers.AsteriskServerId = model.AsteriskServerId;
                            pRINumbers.MaskNumber = model.MaskNumber;
                            pRINumbers.ConfigureDate = model.ConfigureDate;
                            pRINumbers.Status = model.Status;
                            pRINumbers.CallingChannel = callingChannel;
                            pRINumbers.RingingWait = model.RingingWait;
                            pRINumbers.ChannelAllowed = model.ChannelAllowed;
                            pRINumbers.ProductId = model.ProductId;
                            pRINumbers.NumberType = model.NumberType;
                            pRINumbers.StartDate = model.StartDate;
                            pRINumbers.EndDate = model.EndDate;
                            pRINumbers.Remarks = model.Remarks;
                            pRINumbers.UserId = userId;
                            pRINumbers.ResellerUserId = resellerUserId;
                            pRINumbers.TopResellerUserId = topResellerUserId;

                            await priNumbersService.UpdateAsync(pRINumbers);
                        }
                        //SuccessNotification("PRI Number Updated Successfully.", true);
                        //return RedirectToAction("Index");
                        return Json(new { success = true, message = "PRI Number Updated Successfully." });
                    }
                }
                else
                {
                    //ErrorNotification("Please Enter Valid PRINumber !!", true);
                    //return Redirect("Index");
                    return Json(new { success = false, message = "Please Enter Valid PRINumber !!" });
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return Redirect("Index");
            }
        }

        /// <summary>
        /// Author :  Priyanka
        /// This Method Uploads Bulk PRINumbers.
        /// </summary>
        /// <param name="file"></param>
        /// <param name="callingChannelId"></param>
        /// <param name="asteriskServerId"></param>
        /// <returns>Returns Numbers of Uploads,Duplicates,NotValidNumber Counts.</returns>
        [HttpPost]
        public async Task<IActionResult> ImportPRINumber(IFormFile file, int AsteriskServerId, int ProductId)
        {
            bool isUploaded = true;
            string message = "File upload failed";
            string responseMessage = string.Empty;
            if (ValidateControls(file, out message))
            {
                try
                {
                    using (Stream stream = file.OpenReadStream())
                    {
                        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
                        DataTable dtRecord = ExcelManager.ExcelToDataTable(stream, file.FileName, true);

                        int rowsEffacted = 0;
                        if (dtRecord != null && dtRecord.Rows.Count > 0)
                        {
                            var asteriskServersList = await asteriskServerService.GetAllActiveAsteriskServersAsync();
                            IReadOnlyList<string> numbers = priNumbersService.GetPriNumbersOnly().Result;
                            var checkDuplication = new HashSet<string>(numbers);


                            DataTable dt = new DataTable();
                            var mySqlDataAdapterSelect = new MySqlDataAdapter("select * from prinumbers", dbService.GetConnectionString());
                            mySqlDataAdapterSelect.FillSchema(dt, SchemaType.Mapped);
                            int rowCounter = 1;



                            foreach (DataRow row in dtRecord.Rows)
                            {
                                DataRow dr = dt.NewRow();

                                #region prinumber validations
                                if (Convert.ToString(row[0]) == "")
                                {
                                    //isUploaded = false;
                                    rowCounter++;
                                    message += "Blank PriNumber at row " + rowCounter.ToString() + " \r\n ";
                                    continue;
                                }
                                else
                                {
                                    string number = Convert.ToString(row[0]).Trim();
                                    number = Utility.GetValidIndianFormatIntegratedNumbers(number);
                                    if (!string.IsNullOrEmpty(number))
                                    {
                                        if (!checkDuplication.Contains(number))
                                        {
                                            dr["Number"] = number;
                                            isUploaded = true;
                                        }
                                        else
                                        {
                                            rowCounter++;
                                            isUploaded = false;
                                            message += "Duplicate PriNumber at row " + rowCounter.ToString() + " \r\n ";
                                            continue;
                                        }
                                    }
                                    else
                                    {
                                        rowCounter++;
                                        isUploaded = false;
                                        message += "Not Valid PriNumber at row " + rowCounter.ToString() + " \r\n ";
                                        continue;
                                    }
                                }
                                #endregion

                                #region numbertype validations
                                int numberType = 0;
                                string nt = Convert.ToString(row[1]).Trim().Replace(" ", "");
                                if (string.IsNullOrEmpty(nt))
                                {
                                    rowCounter++;
                                    continue;
                                }
                                if (!int.TryParse(nt, out numberType))
                                {
                                    isUploaded = false;
                                    message += "Blank NumberType at row " + rowCounter.ToString() + " \r\n ";
                                }
                                else
                                {
                                    dr["NumberType"] = numberType;
                                    isUploaded = true;
                                }
                                #endregion

                                dr["MaskNumber"] = string.Empty;
                                dr["AsteriskServerId"] = AsteriskServerId;
                                dr["ConfigureDate"] = DateTime.Now;
                                dr["Status"] = 0;
                                dr["CallingChannel"] = asteriskServersList?.Where(r => r.AsteriskServerId == AsteriskServerId).Select(r => r.CallingChannel).FirstOrDefault();
                                dr["CategoryType"] = 1;
                                dr["LastCallReceived"] = DateTime.Now;
                                dr["HitsPerDay"] = 0;
                                dr["RingingWait"] = 1;
                                dr["LastReleaseDate"] = DateTime.Now;
                                dr["TotalUnits"] = 0;
                                dr["BillingCycleDate"] = DateTime.Now;
                                dr["ProductId"] = ProductId;
                                dr["StartDate"] = DateTime.Now;
                                dr["EndDate"] = DateTime.Now;
                                dr["Remarks"] = string.Empty;
                                dr["UserId"] = workContext.CurrentUser.UserId;
                                dr["UserId"] = workContext.CurrentUser.UserId;
                                dr["UserId"] = workContext.CurrentUser.UserId;
                                if (isUploaded)
                                    dt.Rows.Add(dr);
                            }
                            if (isUploaded)
                                rowsEffacted = priNumbersService.BulkUploadToPRINumbers(dt, out responseMessage);
                            if (rowsEffacted != 0)
                            {
                                SuccessNotification(message + responseMessage, true);
                            }
                            else
                            {
                                WarningNotification(message + responseMessage, true);
                            }
                        }
                        else
                        {
                            ErrorNotification("Error: No record found.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    ErrorNotification(ex.ToString(), true);
                }
            }
            else
            {
                ErrorNotification(message, true);
                return Redirect("Index");
            }
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Author : Mayuri
        /// Delete PRINumberDetailByPRINumberId from PRINumbers Table
        /// </summary>
        /// <param name="priNumberId"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeletePRINumber(int priNumberId)
        {
            string message = string.Empty;
            try
            {
                var result = await priNumbersService.DeleteAsync(priNumberId);
                if (result != 0)
                {
                    message = "Success# PRI Number Deleted SuccessFully !!";
                    return Json(new { success = true, message = message });
                    //SuccessNotification(message, true);
                }
                else
                {
                    message = "Error# Occured while we are deleting PRI Number !!";
                    return Json(new { success = false, message = message });
                    //SuccessNotification(message, true);
                }
            }
            catch (Exception ex)
            {
                message = ex.ToString();
                ErrorNotification("Error#" + message);
            }
            return RedirectToAction("Index");
        }

        #region validation control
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
        #endregion validation control
    }
}
