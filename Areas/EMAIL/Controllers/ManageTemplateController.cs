using ExcelDataReader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.EmailTemplateModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.Actor;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using RazorLight;
using System.Data;
using OmniApp.Domain.Commons;
using OmniApp.Common.Mvc.Filters;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.View;

namespace OmniApp.UI.Areas.Client.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.SMS)]
    public class ManageTemplateController(IUsersTemplatesService usersTemplatesService, IWorkContext workContext, ISenderIdService senderIdService, IDbService dbService, ISmppGatewayService smppGatewayService, IUserSettingService userSettingService, IEmailNotificationSendingService emailNotificationSendingService) : BaseController
    {
        private IConfiguration connectionString;
        #region Public Methods
        /// <summary>
        /// Author :  Rahul
        /// This Method will be Used for getting senderIdList on page load  
        ///<param name="SenderUserId"></param>
        /// </summary>   
        /// <returns>It Returns the senderId</returns>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int userId = workContext.CurrentUser.UserId;
            var senderIdList = await senderIdService.GetByUserIdIdAsync(userId);
            if (senderIdList != null)
            {
                var List = senderIdList.Select(c => new
                {
                    SenderUserId = c.SenderUserId,
                    SenderId = c.SenderId,
                }).ToList();
                ViewBag.SenderIdList = new SelectList(List, "SenderUserId", "SenderId");
            }
            //ViewBag.GatewayList = await smppGatewayService.GetAllAsync();
            return View();
        }
        /// <summary>
        /// Author :  Rahul
        /// This Method will be Used for getting senderIdList and Other Data on Edit Time 
        ///<param name="userTemplateId"></param>
        /// </summary>   
        /// <returns>It Returns the senderId and Model</returns>
        [HttpGet]
        public async Task<IActionResult> GetTemplateId(int userTemplateId)
        {
            try
            {
                int userId = workContext.CurrentUser.UserId;
                var senderIdList = await senderIdService.GetByUserIdIdAsync(userId);
                if (senderIdList != null)
                {
                    var List = senderIdList.Select(c => new
                    {
                        SenderUserId = c.SenderUserId,
                        SenderId = c.SenderId,
                    }).ToList();
                    ViewBag.SenderIdList = new SelectList(List, "SenderUserId", "SenderId");
                }
                UserTemplates model = await usersTemplatesService.GetByIdAsync(userTemplateId);
                return PartialView("_AddEditTemplate", model);
            }
            catch (Exception ex)
            {
                return View("Error");
            }
        }
        #endregion

        #region Add&Edit&Delete 
        /// Author :  Rahul
        /// This Method will be Used for Add and Update Tempalate  
        ///<param name="form"></param>
        /// </summary>   
        /// <returns>Return TO Index</returns
        [HttpPost]
        public async Task<IActionResult> AddOrEditTemplate(IFormCollection form)
        {
            try
            {
                var user = workContext.CurrentUser;

                int userTemplateId = GetIntValueFromForm(form, "UserTemplateId");
                int templateType = GetIntValueFromForm(form, "TemplateType");
                int templateMode = GetIntValueFromForm(form, "TemplateMode");
                string senderId = GetValueFromForm(form, "SenderId");
                string templateName = GetValueFromForm(form, "TemplateName");
                string templateText = GetValueFromForm(form, "TemplateText");
                string dLTTemplateId = GetValueFromForm(form, "DLTTemplateId");

                // Validate input
                if (!ValidateControls(new UserTemplates
                {
                    SenderId = senderId,
                    TemplateName = templateName,
                    TemplateText = templateText,
                    DLTTemplateId = dLTTemplateId,
                    TemplateType = templateType,
                    TemplateMode = templateMode
                }, out string validationMessage))
                {
                    return Json(new { success = false, message = validationMessage });
                }

                // Determine template status
                SmsUserSettings smsUserSettings = new SmsUserSettings();
                bool isOpenTemplateUser = await userSettingService.CheckOpenTemplateUser(user.UserId, smsUserSettings.OpenTemplateUser);
                int status = isOpenTemplateUser ? 1 : 0;

                if (userTemplateId == 0)
                {
                    // Add new template
                    if (!await usersTemplatesService.CheckDLTTemplateIdExist(user.UserId, dLTTemplateId))
                    {
                        var newTemplate = new UserTemplates
                        {
                            UserId = user.UserId,
                            SenderId = senderId,
                            TemplateType = templateType,
                            TemplateMode = templateMode,
                            TemplateName = templateName,
                            TemplateText = templateText,
                            DLTTemplateId = dLTTemplateId,
                            Status = status,
                            ModifyDate = DateTime.Now
                        };

                        await usersTemplatesService.AddAsync(newTemplate);
                        _ = Task.Run(async () =>
                        {
                            await emailNotificationSendingService.SendTemplateCreatedNotificationEmailAsync(newTemplate.UserId, newTemplate.TemplateName, "SMS Template");
                        });
                        return Json(new { success = true, message = "Template Added Successfully." });
                    }
                    else
                    {
                        return Json(new { success = false, message = $"TemplateId already exists for user {user.UserName}." });
                    }
                }
                else
                {
                    // Update existing template
                    var existingTemplate = await usersTemplatesService.GetByIdAsync(userTemplateId);
                    if (existingTemplate == null)
                    {
                        return Json(new { success = false, message = "Template not found." });
                    }

                    existingTemplate.UserId = user.UserId;
                    existingTemplate.SenderId = senderId;
                    existingTemplate.TemplateName = templateName;
                    existingTemplate.TemplateText = templateText;
                    existingTemplate.TemplateType = templateType;
                    existingTemplate.TemplateMode = templateMode;

                    // Check if DLTTemplateId has changed
                    if (!string.Equals(existingTemplate.DLTTemplateId, dLTTemplateId, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!await usersTemplatesService.CheckDLTTemplateIdExist(user.UserId, dLTTemplateId))
                        {
                            existingTemplate.DLTTemplateId = dLTTemplateId;
                        }
                        else
                        {
                            return Json(new { success = false, message = $"TemplateId already exists for user {user.UserName}." });
                        }
                        existingTemplate.ModifyDate = DateTime.Now;
                        existingTemplate.Status = status;
                        await usersTemplatesService.UpdateAsync(existingTemplate);
                        var dltEngine = new DltTemplateEngine(connectionString);
                        dltEngine.ResetAllTemplateOfUser(existingTemplate.UserId);

                    }

                    existingTemplate.ModifyDate = DateTime.Now;
                    existingTemplate.Status = status;

                    await usersTemplatesService.UpdateAsync(existingTemplate);
                    _ = Task.Run(async () =>
                    {
                        await emailNotificationSendingService.SendTemplateCreatedNotificationEmailAsync(existingTemplate.UserId, existingTemplate.TemplateName, "SMS Template");
                    });
                    return Json(new { success = true, message = "Template Updated Successfully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        /// Author :  Rahul
        /// This Method will be Used for DeleteTemplate 
        ///<param name="userTemplateId"></param>
        /// </summary>   
        /// <returns></returns
        public async Task<IActionResult> DeleteTemplate(int userTemplateId)
        {
            try
            {
                var result = await usersTemplatesService.DeleteAsync(userTemplateId);
                if (result != 0)
                {
                    //TempData["SuccessMsg"] = "Template Deleted Successfully !!";
                    return Json(new { success = true, message = "Template Deleted Successfully" });
                }
                else
                {
                    //TempData["ErrorMsg"] = "Error occurred while deleting Template !!";
                    return Json(new { success = true, message = "Error occurred while deleting Template !" });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
            }
            return RedirectToAction("Index");
        }

        #endregion

        #region GridData
        /// Author :  Rahul
        /// This Method will be Used for TemplateList and used for Filtering the data and Bind in MVCGrid
        ///<param name="page"></param>
        ///<param name="rows"></param>
        ///<param name="SenderId"></param>
        ///<param name="TemplateName"></param>
        ///<param name="TemplateText"></param>
        ///<param name="TemplateType"></param>
        ///<param name="TemplateMode"></param>
        ///<param name="DLTTemplateId"></param>
        ///<param name="ModifyDate"></param>
        /// </summary>   
        /// <returns>It Returns the Gridlist</returns
        public virtual async Task<IActionResult> TemplateList(string SenderId = "", string TemplateName = "", string TemplateText = "", string TemplateType = "", string TemplateMode = "", string DLTTemplateId = "", string ModifyDate = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(SenderId))
                searchKeyValue.Add("SenderId", SenderId);
            if (!string.IsNullOrEmpty(TemplateName))
                searchKeyValue.Add("TemplateName", TemplateName);
            if (!string.IsNullOrEmpty(TemplateType))
                searchKeyValue.Add("TemplateType", TemplateType);
            if (!string.IsNullOrEmpty(DLTTemplateId))
                searchKeyValue.Add("DLTTemplateId", DLTTemplateId);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();

            var user = workContext.CurrentUser;
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await usersTemplatesService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }


        //public virtual async Task<IActionResult> TemplateList(Int32? page, Int32? rows, string SenderId = "", string TemplateName = "", string TemplateText = "", string TemplateType = "", string TemplateMode = "", string DLTTemplateId = "", string ModifyDate = "")
        //{
        //    var user = workContext.CurrentUser;
        //    // Check if user is null
        //    if (user != null)
        //    {
        //        IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
        //        if (!string.IsNullOrEmpty(SenderId))
        //            searchKeyValue.Add("SenderId", SenderId);
        //        if (!string.IsNullOrEmpty(TemplateName))
        //            searchKeyValue.Add("TemplateName", TemplateName);
        //        if (!string.IsNullOrEmpty(TemplateText))
        //            searchKeyValue.Add("TemplateText", TemplateText);
        //        if (!string.IsNullOrEmpty(TemplateType))
        //            searchKeyValue.Add("TemplateType", TemplateType);
        //        if (!string.IsNullOrEmpty(TemplateMode))
        //            searchKeyValue.Add("TemplateMode", TemplateMode);
        //        if (!string.IsNullOrEmpty(DLTTemplateId))
        //            searchKeyValue.Add("DLTTemplateId", DLTTemplateId);
        //        if (!string.IsNullOrEmpty(ModifyDate))
        //            searchKeyValue.Add("ModifyDate", ModifyDate);
        //        List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
        //        whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = 1 });
        //        DataSourceRequest request = new DataSourceRequest { Page = (page - 1 ?? 0), Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
        //        DataSourceResult result = await usersTemplatesService.GetListForGrid(request);
        //        ViewBag.TotalRows = result.Total;
        //        if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        //        {
        //            return PartialView("_IndexGrid", result.Data);
        //        }

        //        return PartialView("_IndexGrid", result.Data);
        //    }
        //    else
        //    {
        //        ErrorNotification("User Not Found", true);
        //        return PartialView("_IndexGrid");
        //    }
        //}


        #endregion

        #region For BulkUpload Data 
        #region LoadExcelData
        /// <summary>
        /// Author :  Rahul
        /// This Method will be used for To Load Data from Excel to Form
        /// </summary>
        /// <param name="uploadfile"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> LoadExcelData(IFormFile uploadfile)
        {
            DataSet dsDataSet = null;
            List<SelectListItem> listSheet = new List<SelectListItem>();
            try
            {
                string message = string.Empty;
                if (!ValidateControls(uploadfile, out message))
                {
                    ErrorNotification(message, true);
                    return View("Index");
                }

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
                    DataTable dataTable = dsDataSet.Tables[0];
                    foreach (DataColumn dr in dataTable.Columns)
                    {
                        listSheet.Add(new SelectListItem { Text = dr.ColumnName, Value = dr.ColumnName });
                    }

                    // Convert the List<SelectListItem> to a JSON string
                    var jsonSelectListItem = JsonConvert.SerializeObject(listSheet);
                    string jsonData = JsonConvert.SerializeObject(dataTable);

                    //     ViewBag.DvUpload = "Active";
                    TempData["ColumnList"] = jsonSelectListItem;
                    ViewBag.GatewayList = await smppGatewayService.GetAllAsync();
                    TempData["dataTable"] = jsonData;
                    TempData.Keep("dataTable");
                    SuccessNotification("File loaded successfully!!", true);
                    return PartialView("_TemplateBulkUploads");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message, true);
                return View("_TemplateBulkUploads");
            }
        }
        #endregion

        #region validation control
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
        /// This Method will be used for uploadig data from Form to database
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        [RequestFormLimits(MultipartBodyLengthLimit = 6104857600)]
        public async Task<IActionResult> UploadExcelData(DLTBulkUploadModel model)
        {
            var user = workContext.CurrentUser;
            int totalSenderIdCount = 0;
            int totalTemplateCount = 0;
            List<DLTBulkUploadModel> list = new List<DLTBulkUploadModel>();

            if (user.UserId <= 0)
            {
                //ErrorNotification("Invalid User or User not selected.", true);
                //return RedirectToAction("Index");
                return Json(new { success = false, message = "Invalid User or User not selected." });
            }

            if (TempData["dataTable"] == null)
            {
                //ErrorNotification("Data Not Found.", true);
                //return RedirectToAction("Index");
                return Json(new { success = false, message = "Data Not Found." });
            }
            string telemarketerId = string.IsNullOrEmpty(model.TelemarketerId) ? "" : model.TelemarketerId.Trim();
            string dLTTemplateId = string.IsNullOrEmpty(model.DLTTemplateId) ? "" : model.DLTTemplateId.Trim();
            string templateName = string.IsNullOrEmpty(model.TemplateName) ? "" : model.TemplateName.Trim();
            string templateType = string.IsNullOrEmpty(model.TemplateType) ? "" : model.TemplateType.Trim();
            string templateMode = string.IsNullOrEmpty(model.TemplateMode) ? "" : model.TemplateMode.Trim();
            string template = string.IsNullOrEmpty(model.Template) ? "" : model.Template;
            string senderId = string.IsNullOrEmpty(model.SenderId) ? "" : model.SenderId.Trim();
            string entityId = string.IsNullOrEmpty(model.EntityId) ? "" : model.EntityId.Trim();
            string jsonData = TempData["dataTable"] as string;
            DataTable dataTable = JsonConvert.DeserializeObject<DataTable>(jsonData);
            //converts the DataTable into a list of DLTUploadExcelData
            list = usersTemplatesService.DataTableToTemplate(dataTable, senderId, entityId, templateName, template, dLTTemplateId, telemarketerId, templateType, templateMode);
            list.ForEach(list => list.UserId = user.UserId);

            if (list == null || !list.Any())
            {
                //ErrorNotification("No data found on excel.", true);
                //return RedirectToAction("Index");
                return Json(new { success = false, message = "No data found on excel." });
            }
            var (success, finalmessage) = await UploadTemplates(list, user.UserId, model.IsOverride);
            totalTemplateCount = list.Count;
            return Json(new { success = success, message = finalmessage });

            //SuccessNotification($"All senderid uploaded successfully. Total records: {totalSenderIdCount}", true);
            //SuccessNotification($"All Templates uploaded successfully. Total records: {totalTemplateCount}", true);
            //return RedirectToAction("Index");
        }
        #endregion

        #region For UploadTemplates
        /// <summary>
        /// Author :  Rahul
        /// This Method will be used for uploadig BulkSenderId
        /// </summary>
        /// <param name="dataList"></param>
        /// <param name="userId"></param>
        /// <param name="isOverride"></param>
        /// <returns></returns>
        public async Task<(bool success, string message)> UploadTemplates(List<DLTBulkUploadModel> data, int userId, bool isOverride)
        {
            var currentUser = workContext.CurrentUser;
            List<UserTemplates> templateList = new List<UserTemplates>();
            // Checking existing user templates for the userId
            var existingUserTemplates = (await usersTemplatesService.GetUserWiseTemplateList(userId)).ToList();
            int updatedRecordsCount = 0;
            int newRecordsCount = 0;
            SmsUserSettings smsUserSettings = new SmsUserSettings();
            // Check if OpenTemplateUser is true for the current user
            bool checkOpenTemplateUser = await userSettingService.CheckOpenTemplateUser(currentUser.UserId, smsUserSettings.OpenTemplateUser);
            // Group data by TemplateName and TemplateText
            var groupedData = data
                .Where(d => !string.IsNullOrWhiteSpace(d.SenderId) && !string.IsNullOrWhiteSpace(d.TemplateName) &&
                            !string.IsNullOrWhiteSpace(d.Template) && !string.IsNullOrWhiteSpace(d.DLTTemplateId))
                .GroupBy(d => new { d.TemplateName, d.Template })
                .Select(g => new
                {
                    TemplateName = g.Key.TemplateName.Trim(),
                    TemplateText = g.Key.Template.Trim(),
                    DLTTemplateId = g.First().DLTTemplateId.ToString().Trim(),
                    TemplateType = g.First().TemplateType.ToString().Trim(),
                    TemplateMode = g.First().TemplateMode.ToString().Trim(),
                    SenderIds = g.SelectMany(d => d.SenderId.Split(',').Select(s => s.Trim())).Distinct()
                });
            foreach (var dataRow in groupedData)
            {
                var templateName = dataRow.TemplateName;
                var dltTemplateId = dataRow.DLTTemplateId;
                var templateText = dataRow.TemplateText;
                var templateType = dataRow.TemplateType;
                var templateMode = dataRow.TemplateMode;
                // Validate DLTTemplateId length
                if (dltTemplateId.Length < 10 || dltTemplateId.Length > 50)
                {
                    ErrorNotification($"DLTTemplateId Length must be between 10 and 50.", true);
                    continue;
                }
                // Filter the invalid senderIds
                var validSenderIds = new List<string>();
                foreach (var senderId in dataRow.SenderIds)
                {
                    if (await senderIdService.CheckSenderIdIsExist(senderId, userId))
                    {
                        validSenderIds.Add(senderId);
                    }
                    else
                    {
                        ErrorNotification($"SenderId {senderId} doesn't exist.", true);
                    }
                }

                if (!validSenderIds.Any())
                {
                    // Skip this template as all sender IDs are invalid
                    continue;
                }

                var senderIds = string.Join(",", validSenderIds);

                // Determine the templateTypeValue
                int templateTypeValue = templateType.Equals("Normal", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
                int templateModeValue = templateMode.Equals("Implicit", StringComparison.OrdinalIgnoreCase) ? 0 : 1;

                // Find if the template already exists
                var existingTemplate = existingUserTemplates.FirstOrDefault(t =>
                    t.DLTTemplateId == dltTemplateId &&
                    t.TemplateName == templateName &&
                    t.TemplateText == templateText);

                if (isOverride)
                {
                    if (existingTemplate != null)
                    {
                        // Update existing template
                        existingTemplate.SenderId = senderIds; // Update SenderIds
                        existingTemplate.TemplateText = templateText;
                        existingTemplate.ModifyDate = DateTime.Now;
                        existingTemplate.TemplateType = templateTypeValue;
                        existingTemplate.TemplateMode = templateModeValue;
                        existingTemplate.Status = checkOpenTemplateUser ? 1 : 0;

                        await usersTemplatesService.UpdateAsync(existingTemplate);
                        updatedRecordsCount++;
                    }
                    else
                    {
                        // Add new template
                        var newTemplate = new UserTemplates
                        {
                            TemplateName = templateName,
                            TemplateText = templateText,
                            ModifyDate = DateTime.Now,
                            DLTTemplateId = dltTemplateId,
                            SenderId = senderIds,
                            UserId = userId,
                            TemplateType = templateTypeValue,
                            TemplateMode = templateModeValue,
                            Status = checkOpenTemplateUser ? 1 : 0
                        };

                        templateList.Add(newTemplate);
                        newRecordsCount++;
                    }
                }
                else
                {
                    // Check if the template already exists
                    bool templateExists = await usersTemplatesService.CheckTemplateIsExist(templateName, userId);
                    if (templateExists)
                    {
                        // Template already exists, skip operation
                        ErrorNotification($"Template {templateName} already exists for the user.", true);
                        continue;
                    }

                    // Add new template
                    var newTemplate = new UserTemplates
                    {
                        TemplateName = templateName,
                        TemplateText = templateText,
                        ModifyDate = DateTime.Now,
                        DLTTemplateId = dltTemplateId,
                        SenderId = senderIds,
                        UserId = userId,
                        TemplateType = templateTypeValue,
                        TemplateMode = templateModeValue,
                        Status = checkOpenTemplateUser ? 1 : 0,
                    };

                    templateList.Add(newTemplate);
                    newRecordsCount++;
                }
            }

            if (templateList.Any())
            {
                await usersTemplatesService.BulkUploadToTemplateList(templateList);
            }

            int totalRecordsCount = updatedRecordsCount + newRecordsCount;
            if (totalRecordsCount <= 0)
            {
                return (false, "Uploaded data is not in the correct format. Please check and try again.");
            }
            string message = $"All Template uploaded successfully. Total records: {totalRecordsCount}. " +
                               $"Updated records: {updatedRecordsCount}. New records inserted: {newRecordsCount}.";


            return (true, message);
            //SuccessNotification(message, true);
        }
        #endregion

        #endregion

        #region validation control for Form
        public bool ValidateControls(UserTemplates model, out string message)
        {
            message = "";
            bool isValidate = true;
            // Validate SenderId
            if (string.IsNullOrEmpty(model.SenderId))
            {
                message = "SenderId can not be blank.";
                return false;
            }
            // Validate TemplateName
            if (string.IsNullOrEmpty(model.TemplateName))
            {
                message = "TemplateName can not be blank.";
                return false;
            }
            // Validate TemplateText
            if (string.IsNullOrEmpty(model.TemplateText))
            {
                message = "TemplateText can not be blank.";
                return false;
            }
            // Validate EntityId
            if (string.IsNullOrEmpty(model.DLTTemplateId))
            {
                message = "EntityId can not be blank.";
                return false;
            }
            else if (!IsNumeric(model.DLTTemplateId))
            {
                message = "EntityId must contain only numeric characters.";
                return false;
            }
            else if (model.DLTTemplateId.Length < 10 || model.DLTTemplateId.Length > 50)
            {
                message = "DLTTemplateId must be between 10 and 50 digits.";
                return false;
            }
            // Validate TemplateType
            if (model.TemplateType == 0)
            {
                // TemplateType is not valid
                message = "TemplateType is required,pls select at least one.";
                return false;
            }
            //// Validate TemplateMode
            //if (model.TemplateMode < 0)
            //{
            //    // TemplateType is not valid
            //    message = "TemplateMode is required,pls select at least one.";
            //    return false;
            //}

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

    }
}