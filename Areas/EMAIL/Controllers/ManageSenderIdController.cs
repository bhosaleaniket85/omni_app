using ExcelDataReader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using NuGet.Protocol.Plugins;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using System.Data;
using System.Diagnostics;
namespace OmniApp.UI.Areas.Client.Controllers
{

    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.SMS)]
    public class ManageSenderIdController(ISenderIdService senderIdServices, IWorkContext workContext, IUsersService usersService, IUserSettingService userSettingService, IUserInProductsService userInProductsService, IEmailNotificationSendingService emailNotificationSendingService) : BaseController
    {
        #region Public Method
        /// <summary>
        /// Author :  Rahul
        /// This Method will be show the SenderList in GridView
        /// </summary>   
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            if (await userInProductsService.CurrentUserHasProductAccessAsync(workContext.CurrentUser.UserId, workContext.CurrentUser.RoleId, EnumProducts.SMS))
            {
                return View();
            }
            else
            {
                return Json(new { success = false, message = "Please contact Administrator." });
            }

        }
        /// <summary>
        /// Author :  Rahul
        /// This Method will be Used for Edit 
        ///<param name="SenderUserId"></param>
        /// </summary>   
        /// <returns>It Returns the Edited data with that SenderUserId</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetSenderId(int SenderUserId)
        {
            SenderIds model = await senderIdServices.GetByIdAsync(SenderUserId);

            return PartialView("_AddEditSenderId", model);
        }
        #endregion

        #region Grid Data
        /// <summary>
        /// Author :  Rahul
        /// This Method will be show the SenderList in GridView
        /// </summary>
        /// <param name="SenderId"></param>
        /// <param name="Purpose"></param>
        /// <param name="EntityId"></param>
        /// <param name="SenderIdType"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return SenderList </returns>
        [HttpGet]
        public virtual async Task<IActionResult> SenderList(string SenderId = "", string Purpose = "", string EntityId = "", string SenderIdType = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(SenderId))
                searchKeyValue.Add("SenderId", SenderId);
            if (!string.IsNullOrEmpty(Purpose))
                searchKeyValue.Add("Purpose", Purpose);
            if (!string.IsNullOrEmpty(EntityId))
                searchKeyValue.Add("EntityId", EntityId);
            if (!string.IsNullOrEmpty(SenderIdType))
                searchKeyValue.Add("SenderIdType", SenderIdType);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            var user = workContext.CurrentUser;

            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });


            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await senderIdServices.GetListForGrid(request);

            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        #endregion

        #region Add&Edit&Delete
        /// <summary>
        /// Author :  Rahul
        /// This Method will be for AddOrEditSenderId
        /// </summary>
        /// <param name="form"></param>
        /// <returns>AddOrEditSenderId </returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditSenderId(SenderIds model)
        {
            string message = string.Empty;
            if (ValidateControls(model, out message))
            {
                var user = workContext.CurrentUser;
                SmsUserSettings smsUserSettings = new SmsUserSettings();
                // Check if OpenSenderIdUser is true for the current user
                bool checkOpenSenderIdUser = await userSettingService.CheckOpenSenderIdUser(user.UserId, smsUserSettings.OpenSenderIdUser);
                // set Status accordig to OpenSenderIdUser is Active(1)  or InActive(0) 
                if (checkOpenSenderIdUser == true)
                {
                    //Active(1) then Status=1
                    model.Status = 1;
                }
                else
                {
                    //InActive(0) then Status=0
                    model.Status = 0;
                }
                if (model.SenderUserId > 0)
                {
                    var senderIds = await senderIdServices.GetByIdAsync(model.SenderUserId);
                    if (senderIds != null)
                    {
                        senderIds.UserId = user.UserId;
                        if (!string.Equals(senderIds.SenderId, model.SenderId, StringComparison.OrdinalIgnoreCase))
                        {
                            if (!await senderIdServices.CheckSenderIdIsExist(model.SenderId, user.UserId))
                            {
                                senderIds.SenderId = model.SenderId;
                            }
                            else
                            {
                                return Json(new { success = false, message = "SenderId already exist for " + user.UserName });
                            }
                        }
                        senderIds.Purpose = model.Purpose;
                        senderIds.EntityId = model.EntityId;
                        senderIds.Status = model.Status;
                        senderIds.ModifyDate = DateTime.Now;
                        senderIds.SenderIdType = model.SenderIdType;
                        await senderIdServices.UpdateAsync(senderIds);
                        _ = Task.Run(async () =>
                        {
                            await emailNotificationSendingService.SendTemplateCreatedNotificationEmailAsync(senderIds.UserId, senderIds.SenderId, "SenderId Request");
                        });
                    }
                    return Json(new { success = true, message = "SenderIds Updated Successfully." });
                }
                else
                {
                    if (!await senderIdServices.CheckSenderIdIsExist(model.SenderId, user.UserId))
                    {
                        SenderIds senderId = new SenderIds
                        {
                            UserId = user.UserId,
                            SenderId = model.SenderId,
                            Purpose = model.Purpose,
                            EntityId = model.EntityId,
                            Status = model.Status,
                            SenderIdType = model.SenderIdType,
                            ModifyDate = DateTime.Now
                        };
                        await senderIdServices.AddAsync(senderId);
                        _ = Task.Run(async () =>
                        {
                            await emailNotificationSendingService.SendTemplateCreatedNotificationEmailAsync(senderId.UserId, senderId.SenderId, "SenderId Request");
                        });
                        return Json(new { success = true, message = "SenderId Added Successfully." });
                    }
                    else
                    {
                        return Json(new { success = false, message = "SenderId already exist for " + user.UserName });
                    }
                }
            }
            else
            {
                return Json(new { success = false, message = message });
            }
        }
        /// <summary>
        /// Author :  Rahul
        /// This Method will be for Delete SenderId
        /// </summary>
        /// <param name="senderUserId"></param>
        /// <returns>DeleteSenderId </returns>
        public async Task<IActionResult> DeleteSenderId(int senderUserId)
        {
            try
            {
                var result = await senderIdServices.DeleteAsync(senderUserId);
                if (result != 0)
                {
                    //TempData["SuccessMsg"] = "SenderId Deleted Successfully ";
                    return Json(new { success = true, message = "SenderId Deleted Successfully" });
                }
                else
                {
                    //TempData["ErrorMsg"] = "Error occurred while deleting SenderId !";
                    return Json(new { success = true, message = "Error occurred while deleting SenderId !" });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
            }
            return RedirectToAction("Index");
        }
        #endregion

        #region validation control for Form
        public bool ValidateControls(SenderIds model, out string message)
        {
            message = "";
            bool isValidate = true;

            // Validate SenderId
            if (string.IsNullOrEmpty(model.SenderId))
            {
                message = "DLTTemplateId can not be blank.";
                return false;
            }
            else if (model.SenderId.Length < 3 || model.SenderId.Length > 8)
            {
                message = "SenderId must be between 3 and 8 digits.";
                return false;
            }
            // Validate EntityId
            if (string.IsNullOrEmpty(model.EntityId))
            {
                message = "EntityId can not be blank.";
                return false;
            }
            else if (!IsNumeric(model.EntityId))
            {
                message = "EntityId must contain only numeric characters.";
                return false;
            }
            else if (model.EntityId.Length < 8 || model.EntityId.Length > 50)
            {
                message = "EntityId must be between 4 and 50 digits.";
                return false;
            }
            // Validate Purpose
            if (string.IsNullOrEmpty(model.Purpose))
            {
                message = "Purpose can not be blank.";
                return false;
            }

            return isValidate;
        }
        private bool IsNumeric(string str)
        {
            // string contains only numeric characters.
            foreach (char c in str)
            {
                if (!char.IsDigit(c) && c != '.' && c != '-')
                {
                    //  string is not entirely numeric
                    return false;
                }
            }
            return true;
        }
        #endregion

        #region For BulkUpload Data 

        #region For LoadExcelData
        /// <summary>
        /// Author :  Rahul
        /// This Method will be used for To Load Data from Excel to Form
        /// </summary>
        /// <param name="uploadfile"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> LoadExcelData(IFormFile uploadfile)
        {
            try
            {
                // Validate the uploaded file
                string message;
                if (!ValidateControls(uploadfile, out message))
                {
                    return BadRequest(message);
                }
                // Read Excel data
                DataSet dsDataSet;
                List<SelectListItem> listSheet = new List<SelectListItem>();
                using (Stream stream = uploadfile.OpenReadStream())
                {
                    System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
                    using (var reader = ExcelReaderFactory.CreateReader(stream))
                    {
                        dsDataSet = reader.AsDataSet(new ExcelDataSetConfiguration()
                        {
                            ConfigureDataTable = (data) => new ExcelDataTableConfiguration() { UseHeaderRow = true }
                        });
                    }
                }
                DataTable dataTable = dsDataSet.Tables[0];
                foreach (DataColumn dr in dataTable.Columns)
                {
                    listSheet.Add(new SelectListItem { Text = dr.ColumnName, Value = dr.ColumnName });
                }
                // Convert the List<SelectListItem> to a JSON string
                var jsonSelectListItem = JsonConvert.SerializeObject(listSheet);
                var jsonData = JsonConvert.SerializeObject(dataTable);
                // Store serialized data in TempData
                TempData["ColumnList"] = jsonSelectListItem;
                TempData["dataTable"] = jsonData;
                TempData.Keep("dataTable");
                SuccessNotification("File loaded successfully!!", true);
                return PartialView("_SenderIdBulkUploads");
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message, true);
                return View("_SenderIdBulkUploads");
            }
        }
        #endregion

        #region validation control for File Upload
        public bool ValidateControls(IFormFile uploadfile, out string message)
        {
            message = "";
            bool isValidate = true;

            if (uploadfile == null || uploadfile.Length == 0)
            {
                message = "Please Upload File!";
                return false;
            }
            if (!(uploadfile.FileName.EndsWith(".xls") || uploadfile.FileName.EndsWith(".xlsx")))
            {
                message = "This file format is not supported. Try with Excel.";
                return false;
            }
            return isValidate;
        }
        #endregion validation control

        #region For UploadExcelData
        /// <summary>
        /// Author :  Rahul
        /// This Method will be used for uploadig data from Form to our database
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        [RequestFormLimits(MultipartBodyLengthLimit = 6104857600)]
        public async Task<IActionResult> UploadExcelData(DLTBulkUploadModel model)
        {
            var user = workContext.CurrentUser;
            int totalSenderIdCount = 0;
            List<DLTBulkUploadModel> list = new List<DLTBulkUploadModel>();

            if (user.UserId <= 0)
            {
                return Json(new { success = false, message = "Invalid User or User not selected." });
            }

            if (TempData["dataTable"] == null)
            {
                return Json(new { success = false, message = "Data Not Found." });
            }

            string senderId = string.IsNullOrEmpty(model.SenderId) ? "" : model.SenderId.Trim();
            string entityId = string.IsNullOrEmpty(model.EntityId) ? "" : model.EntityId.Trim();
            string purpose = string.IsNullOrEmpty(model.Purpose) ? "" : model.Purpose.Trim();
            string senderIdType = string.IsNullOrEmpty(model.SenderIdType) ? "" : model.SenderIdType.Trim();

            string jsonData = TempData["dataTable"] as string;
            DataTable dataTable = JsonConvert.DeserializeObject<DataTable>(jsonData);

            list = senderIdServices.DataTableToSenderIdClass(dataTable, senderId, entityId, purpose, senderIdType);
            list.ForEach(x => x.UserId = user.UserId);

            if (list == null || !list.Any())
            {
                return Json(new { success = false, message = "No data found on excel." });
            }

            var (success, finalmessage) = await UploadSenderIds(list, model.UserId, model.IsOverride);
            totalSenderIdCount = list.Count;

            return Json(new { success = success, message = finalmessage });
        }

        #endregion

        #region For Bulk Upload SenderIds
        /// <summary>
        /// Author :  Rahul
        /// This Method will be used for uploadig BulkSenderId
        /// </summary>
        /// <param name="dataList"></param>
        /// <param name="userId"></param>
        /// <param name="isOverride"></param>
        /// <returns></returns>
        public async Task<(bool success, string message)> UploadSenderIds(List<DLTBulkUploadModel> dataList, int userId, bool isOverride)
        {
            var currentUser = workContext.CurrentUser;
            var senderIdList = new List<SenderIds>();
            var existingUserSenderIds = (await senderIdServices.GetSenderIdsByUserId(currentUser.UserId)).ToList();
            int updatedRecordsCount = 0;
            int newRecordsCount = 0;

            SmsUserSettings smsUserSettings = new SmsUserSettings();
            bool checkOpenSenderIdUser = await userSettingService.CheckOpenSenderIdUser(currentUser.UserId, smsUserSettings.OpenSenderIdUser);

            foreach (var rowData in dataList)
            {
                // Check if any column has null or empty value then Skip that row
                if (string.IsNullOrWhiteSpace(rowData.SenderId) || string.IsNullOrWhiteSpace(rowData.EntityId) || string.IsNullOrWhiteSpace(rowData.Purpose))
                {
                    // Skip this row
                    continue;
                }
                var entityId = rowData.EntityId?.ToString().Trim(); // Handle possibility of null entityId
                var purpose = rowData.Purpose.ToString().Trim();
                var senderIdType = rowData.SenderIdType.ToString().Trim();
                var senderIds = rowData.SenderId.Split(',').Select(s => s.Trim()); // Split multiple SenderIds
                foreach (var senderId in senderIds)
                {
                    // Validate the length of the senderId
                    if (senderId.Length < 3 || senderId.Length > 8 || !senderId.All(char.IsLetterOrDigit))
                    {
                        //Skip this senderId
                        continue;
                    }
                    int senderIdTypeValue = senderIdType.Equals("Promotional", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
                    // Find if the senderid already exists
                    var existingSenderId = existingUserSenderIds.FirstOrDefault(t =>
                        t.SenderId == senderId &&
                        t.EntityId == entityId);
                    if (isOverride)
                    {
                        if (existingSenderId != null)
                        {
                            // Update existing records
                            existingSenderId.ModifyDate = DateTime.Now;
                            existingSenderId.EntityId = entityId;
                            existingSenderId.Purpose = purpose;
                            existingSenderId.SenderIdType = senderIdTypeValue;
                            existingSenderId.Status = checkOpenSenderIdUser ? 1 : 0;

                            await senderIdServices.UpdateAsync(existingSenderId);
                            updatedRecordsCount++;
                        }
                        else
                        {
                            // Add new senderid
                            var newSender = new SenderIds
                            {
                                SenderId = senderId,
                                EntityId = entityId,
                                ModifyDate = DateTime.Now,
                                Purpose = purpose,
                                UserId = currentUser.UserId,
                                SenderIdType = senderIdTypeValue,
                                Status = checkOpenSenderIdUser ? 1 : 0
                            };
                            senderIdList.Add(newSender);
                            newRecordsCount++;
                        }
                    }
                    else
                    {
                        bool senderIdExists = await senderIdServices.CheckSenderIdIsExist(senderId, currentUser.UserId);
                        if (senderIdExists)
                        {
                            // SenderId already exists, then skip insertion
                            ErrorNotification($"Record with SenderId {senderId} already exists.", true);
                            continue;
                        }
                        else
                        {
                            // Add new senderid
                            var newSender = new SenderIds
                            {
                                SenderId = senderId,
                                EntityId = entityId,
                                ModifyDate = DateTime.Now,
                                Purpose = purpose,
                                UserId = currentUser.UserId,
                                SenderIdType = senderIdTypeValue,
                                Status = checkOpenSenderIdUser ? 1 : 0
                            };
                            senderIdList.Add(newSender);
                            newRecordsCount++;
                        }
                    }
                }
            }
            // Bulk upload new senderid
            if (senderIdList.Any())
            {
                await senderIdServices.BulkUploadToSenderIdList(senderIdList);
            }
            int totalRecordsCount = updatedRecordsCount + newRecordsCount;
            if (totalRecordsCount <= 0)
            {
                return (false, "Uploaded data is not in the correct format. Please check and try again.");
            }

            // After successful processing...
            string message = $"All senderids uploaded successfully. Total records: {totalRecordsCount}. " +
                             $"Updated records: {updatedRecordsCount}. New records inserted: {newRecordsCount}.";

            return (true, message);
            //SuccessNotification(message, true);
        }
        #endregion


        #endregion
    }
}

