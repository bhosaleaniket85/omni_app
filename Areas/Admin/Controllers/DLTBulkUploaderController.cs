using ExcelDataReader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Data;
using System.Text.RegularExpressions;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    /// <summary>
    /// Author :  Zeni
    /// </summary>
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class DLTBulkUploaderController(IUsersService usersService, ISmppGatewayService smppGatewayService, ISenderIdService senderIdService, IUsersTemplatesService usersTemplatesService, IWorkContext workContext) : BaseController
    {
        public async Task<IActionResult> Index()
        {
            var usersList = await usersService.GetUsersUserNamesByProductAsync(workContext.CurrentUser.UserId, workContext.CurrentUser.RoleId, (int)EnumProducts.SMS);
            ViewBag.UserList = (usersList ?? new List<(int UserId, string UserName)>())
                .Select(u => new SelectListItem
                {
                    Value = u.UserId.ToString(),
                    Text = u.UserName
                }).ToList();

            return View();
        }
        /// <summary>
        ///  Author :  Zeni
        /// It will Load excel data 
        /// <param name="uploadfile">uploaded file</param>
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> LoadExcelData(IFormFile uploadfile)
        {
            DataSet dsDataSet = null;
            List<SelectListItem> listSheet = new List<SelectListItem>();
            try
            {
                string message = string.Empty;
                if (ValidateControls(uploadfile, out message))
                {
                    List<string> numberList = new List<string>();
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
                            listSheet.Add(new SelectListItem { Text = dr.ToString(), Value = dr.ToString() });
                        }
                        // Convert the List<SelectListItem> to a JSON string
                        var jsonSelectListItem = JsonConvert.SerializeObject(listSheet);
                        string jsonData = JsonConvert.SerializeObject(dataTable);
                        // ViewBag["dvUpload"] = "Active";
                        ViewBag.DvUpload = "Active";
                        //  ViewBag.ColumnList = jsonSelectListItem;
                        TempData["ColumnList"] = jsonSelectListItem;
                        var usersList = await usersService.GetUsersUserNamesByProductAsync(workContext.CurrentUser.UserId, workContext.CurrentUser.RoleId, (int)EnumProducts.SMS);
                        ViewBag.UserList = (usersList ?? new List<(int UserId, string UserName)>())
                  .Select(u => new SelectListItem
                  {
                      Value = u.UserId.ToString(),
                      Text = u.UserName
                  }).ToList();

                        TempData["dataTable"] = jsonData;
                        TempData.Keep("dataTable");
                        SuccessNotification("File loaded successfully!!", true);
                        return View("Index");
                    }
                }
                else
                {
                    ErrorNotification(message, true);
                    return View("Index");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message, true);
                return View("Index");
            }
        }

        #region validation control
        /// <summary>
        ///  Author :  Zeni
        /// It will Validate uploaded file
        /// <param name="uploadfile">uploaded file</param>
        /// <param name="message">return error message</param>
        /// </summary>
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

        /// <summary>
        ///  Author :  Zeni
        /// It will Upload excel data 
        /// <param name="model"></param>
        /// </summary>
        [HttpPost]
        [RequestFormLimits(MultipartBodyLengthLimit = 6104857600)]
        public async Task<IActionResult> UploadExcelData(DLTBulkUploadModel model)
        {

            int totalSenderIdCount = 0;
            int totalTemplateCount = 0;
            List<DLTBulkUploadModel> list = new List<DLTBulkUploadModel>();
            if (model.UserId > 0)
            {
                if (TempData["dataTable"] != null)
                {
                    string telemarketerId = string.IsNullOrEmpty(model.TelemarketerId) ? "" : model.TelemarketerId.Trim();
                    string dLTTemplateId = string.IsNullOrEmpty(model.DLTTemplateId) ? "" : model.DLTTemplateId.Trim();
                    string templateName = string.IsNullOrEmpty(model.TemplateName) ? "" : model.TemplateName.Trim();
                    string template = string.IsNullOrEmpty(model.Template) ? "" : model.Template;
                    string senderId = string.IsNullOrEmpty(model.SenderId) ? "" : model.SenderId.Trim();
                    string entityId = string.IsNullOrEmpty(model.EntityId) ? "" : model.EntityId.Trim();
                    string senderIdType = string.IsNullOrEmpty(model.SenderIdType) ? "" : model.SenderIdType.Trim();
                    string jsonData = TempData["dataTable"] as string;
                    DataTable dataTable;
                    try
                    {
                        dataTable = JsonConvert.DeserializeObject<DataTable>(jsonData);
                    }
                    catch (Exception ex)
                    {
                        ErrorNotification("Failed to parse uploaded data. Please ensure all columns are valid and consistently formatted.", true);
                        return RedirectToAction("Index");
                    }

                    list = usersTemplatesService.DataTableToTemplateClass(dataTable, senderId, entityId, templateName, template, dLTTemplateId, telemarketerId);

                    if (list != null)
                    {
                        foreach (var item in list)
                        {
                            item.SenderIdType = senderIdType;
                        }

                        UploadSenderIds(list, model.UserId, out totalSenderIdCount);
                        totalTemplateCount = await UploadTemplates(list, model.UserId);

                        // Combined message
                        if (totalSenderIdCount > 0 || totalTemplateCount > 0)
                        {
                            string successMsg = $"Upload successful. SenderIds: {totalSenderIdCount}, Templates: {totalTemplateCount}";
                            SuccessNotification(successMsg, true);
                            return RedirectToAction("Index");
                        }
                        else
                        {
                            ErrorNotification("No SenderIds or Templates were uploaded. All records might already exist or Invalid data.", true);
                            return RedirectToAction("Index");
                        }

                    }
                    else
                    {
                        ErrorNotification("No data found on excel.", true);
                        return RedirectToAction("Index");
                    }
                }
                else
                {
                    ErrorNotification("Data Not Found.", true);
                    return RedirectToAction("Index");
                }
            }
            else
            {
                ErrorNotification("Invalid User or User not selected.", true);
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        ///  Author :  Zeni
        /// It will Upload SenderId data 
        /// <param name="data"></param>
        /// <param name="userId"></param>
        /// <param name="totalUpdatedCount"> return uploaded count</param>
        /// </summary>
        public void UploadSenderIds(List<DLTBulkUploadModel> data, int userId, out int totalUpdatedCount)
        {
            totalUpdatedCount = 0;
            List<SenderIdWithEntityId> objSenderEntityId = new List<SenderIdWithEntityId>();

            foreach (var item in data)
            {
                if (!string.IsNullOrEmpty(item.SenderId))
                {
                    if (item.SenderId.Contains(","))
                    {
                        string[] senderArray = item.SenderId.Split(',');
                        foreach (var s in senderArray)
                        {
                            var trimmedSenderId = s.Trim();
                            if (!objSenderEntityId.Any(r => r.SenderId.Equals(trimmedSenderId, StringComparison.OrdinalIgnoreCase)))
                            {
                                objSenderEntityId.Add(new SenderIdWithEntityId
                                {
                                    SenderId = trimmedSenderId,
                                    EntityId = item.EntityId,
                                    SenderIdType = item.SenderIdType
                                });
                            }
                        }
                    }
                    else
                    {
                        var trimmedSenderId = item.SenderId.Trim();
                        if (!objSenderEntityId.Any(r => r.SenderId.Equals(trimmedSenderId, StringComparison.OrdinalIgnoreCase)))
                        {
                            objSenderEntityId.Add(new SenderIdWithEntityId
                            {
                                SenderId = trimmedSenderId,
                                EntityId = item.EntityId,
                                SenderIdType = item.SenderIdType
                            });
                        }
                    }
                }
            }

            // Fetch senderIds already linked with the user
            var userSenderIdList = senderIdService.GetSenderIdsByUserId(userId).Result?.ToList() ?? new List<SenderIds>();
            var existingSenderIds = userSenderIdList.Select(c => c.SenderId).ToHashSet(StringComparer.OrdinalIgnoreCase);

            // Filter out existing senderIds
            var newSenderEntries = objSenderEntityId
                .Where(s => !existingSenderIds.Contains(s.SenderId))
                .ToList();

            // Convert to SenderIds model and validate
            List<SenderIds> senderListToAdd = new List<SenderIds>();

            foreach (var item in newSenderEntries)
            {
                var model = new SenderIds
                {
                    Purpose = "DLT",
                    SenderId = item.SenderId,
                    SenderIdType = Convert.ToInt32(item.SenderIdType),
                    Status = 1,
                    UserId = userId,
                    IsDefault = false,
                    ModifyDate = DateTime.Now,
                    TopParentId = 0,
                    EntityId = item.EntityId
                };

                // ✅ Validate before adding
                if (ValidateSenderIdControls(model, out string _))
                {
                    senderListToAdd.Add(model);
                }
            }

            // Bulk upload only valid and new entries
            if (senderListToAdd.Any())
            {
                senderIdService.BulkUploadToSenderIdList(senderListToAdd);
            }

            totalUpdatedCount = senderListToAdd.Count;
        }


        /// <summary>
        ///  Author :  Zeni
        /// It will Upload Template data 
        /// <param name="data"></param>
        /// <param name="userId"></param>
        /// <param name="totalTemplateCount"> return uploaded count</param>
        /// </summary>
        public async Task<int> UploadTemplates(List<DLTBulkUploadModel> data, int userId)
        {
            int totalTemplateCount = 0;
            List<UserTemplates> templateList = new List<UserTemplates>();
            List<string> senderIdList = new List<string>();

            var list = senderIdService.GetSenderIdsByUserId(userId).Result.ToList();
            if (list != null && list.Count > 0)
            {
                senderIdList = list.Select(c => c.SenderId).ToList();
            }

            foreach (var dataRow in data)
            {
                var templateName = Regex.Replace(dataRow.TemplateName ?? "", @"\t|\n|\r", "").Trim();
                var senderId = Regex.Replace(dataRow.SenderId ?? "", @"\t|\n|\r", "").Trim();
                var dltTemplateId = Regex.Replace(dataRow.DLTTemplateId ?? "", @"\t|\n|\r", "").Replace("'", "").Trim();
                var templateText = Regex.Replace(dataRow.Template ?? "", @"\t|\r", "").Trim();

                if (!string.IsNullOrEmpty(templateName) &&
                    !string.IsNullOrEmpty(senderId) &&
                    !string.IsNullOrEmpty(dltTemplateId) &&
                    !string.IsNullOrEmpty(templateText))
                {
                    var userTemplates = new UserTemplates
                    {
                        TemplateName = templateName,
                        TemplateText = templateText,
                        ModifyDate = DateTime.Now,
                        Status = 1,
                        DLTTemplateId = dltTemplateId,
                        TelemarketerId = dataRow.TelemarketerId?.ToString(),
                        SenderId = senderId,
                        UserId = userId,
                        TemplateType = 1,
                        TemplateMode = 1,
                    };

                    // Validate before adding
                    if (!ValidateTemplateControls(userTemplates, out _))
                        continue;

                    bool isExist = await usersTemplatesService.CheckTemplateIsExist(templateName, userId);
                    if (isExist)
                        continue;

                    templateList.Add(userTemplates);
                }
            }

            if (templateList.Any())
            {
                usersTemplatesService.BulkUploadToTemplateList(templateList);
                totalTemplateCount = templateList.Count;
            }

            return totalTemplateCount;
        }



        #region Validation Part for SenderId & Template
        private bool ValidateSenderIdControls(SenderIds model, out string message)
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


        private bool ValidateTemplateControls(UserTemplates model, out string message)
        {
            message = "";
            bool isValidate = true;
            // Validate SenderId
            if (string.IsNullOrEmpty(model.SenderId))
            {
                message = "SenderId can not be blank.";
                return false;
            }
            else if (model.SenderId.Length < 3 || model.SenderId.Length > 8)
            {
                message = "SenderId must be between 3 and 8 digits.";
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