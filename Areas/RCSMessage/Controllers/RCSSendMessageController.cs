using ExcelDataReader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OfficeOpenXml;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.RCSModels;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.SaveMessage.RCS;
using OmniApp.UI.Areas.RCSMessage.Models;
using OmniApp.UI.Controllers;
using System.Data;
using System.Text.Json;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Authorize]
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class RCSSendMessageController(IRCSTemplateService rcsTemplateService, IRCSAgentService _rcsAgentService, IUserSettingService userSettingService,
        ISenderIdService senderIdService, IWorkContext workContext, IGroupService groupService, IContactService contactService, IBlackListNumbersService blacklistnumbersService,
        IWebHostEnvironment webHostEnvironment, ISaveRcsMessageFactory _saveRcsMessageFactory, IEmailNotificationSendingService emailNotificationSendingService) : BaseController
    {
        #region Method
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var agentList = await _rcsAgentService.GetAllActiveAsync(workContext.CurrentUser.UserId);
            var agents = from c in agentList
                         select new RCSAgentModel
                         {
                             AgentID = c.AgentID,
                             AgentName = c.AgentName,
                             RCSAgentId = c.RCSAgentId,
                             AgentUseCase = (int)(EnumRCSAccountType)c.AgentUseCase
                         };
            var model = new SaveMessageViewModel
            {
                //Campaign = new SaveCampaignModel(),
                AgentList = agents.ToList()
            };
            return View(model);
        }


        [HttpGet]
        public async Task<IActionResult> GetTemplateNames(string templateType, string agentId)
        {
            // Extract the numeric part of the agentId
            string _agentId = agentId.Split('_')[1];

            // Fetch templates as before
            var templates = await rcsTemplateService.GetTemplatesAsync(templateType, workContext.CurrentUser.UserId, _agentId);

            // Fetch all active agents
            var agentList = await _rcsAgentService.GetAllActiveAsync(workContext.CurrentUser.UserId);

            // Filter agentList to find the specific agent based on _agentId
            var specificAgent = agentList?
                .FirstOrDefault(c => c.AgentID.ToString() == _agentId); // Assuming AgentId is a property in your agent object

            // Get AgentImage and AgentLogo for the specific agent, if found
            var agentImageAndLogo = specificAgent != null ?
                new
                {
                    AgentImage = specificAgent.AgentImage,
                    AgentLogo = specificAgent.AgentLogo
                } : null;

            if (templates != null || agentImageAndLogo != null)
            {
                // Return a combined object with filtered agent data
                var response = new
                {
                    Templates = templates?
                        .Select(t => new { id = t.RCSTemplateId, name = t.TemplateName })
                        .ToList(),
                    AgentImageAndLogo = agentImageAndLogo // Now it's a single object, not a list
                };
                return Json(response);
            }

            return NotFound("No templates or active agents found.");
        }

        [HttpGet]
        public async Task<IActionResult> GetTemplateDetails(int templateId)
        {
            if (templateId <= 0)
            {
                return BadRequest("Template is required");
            }
            var templateDetails = await rcsTemplateService.GetByIdAsync(templateId);
            if (templateDetails == null)
            {
                return NotFound("Template not found");
            }
            // Save templateName to TempData and Session
            //TempData["TemplateName"] = templateName;
            //HttpContext.Session.SetString("TemplateName", templateName);

            return Ok(templateDetails);
        }

        [HttpPost]
        [DisableRequestSizeLimit]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> UploadFile([FromForm] IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return BadRequest("No file uploaded");

                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                // Get current username (fallback to "anonymous" if null)
                string username = User.Identity?.Name ?? "anonymous";

                // Get the original file name from the uploaded file
                string originalFileName = Path.GetFileName(file.FileName); // Get the original file name from the uploaded file
                string originalName = Path.GetFileNameWithoutExtension(originalFileName); // File name without extension
                string extension = Path.GetExtension(originalFileName); // Extension
                string uniqueSuffix = Guid.NewGuid().ToString("N").Substring(0, 5); // 5-char unique suffix
                string excelFileName = $"{originalName}_{uniqueSuffix}{extension}";

                // Define relative and full file paths
                string relativePath = Path.Combine("RCSMediaLib", "SendMsgFile", username);
                string fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath);


                // Ensure the directory exists
                if (!Directory.Exists(fullPath))
                    Directory.CreateDirectory(fullPath);

                // Save the file
                string savedFilePath = Path.Combine(fullPath, excelFileName);
                using (var fileStream = new FileStream(savedFilePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                // Read the saved Excel file
                using (var stream = new FileStream(savedFilePath, FileMode.Open, FileAccess.Read))
                using (var package = new ExcelPackage(stream))
                {
                    var worksheet = package.Workbook.Worksheets[0];
                    if (worksheet == null)
                        return BadRequest("No worksheet found");

                    int rowCount = worksheet.Dimension?.Rows ?? 0;
                    int colCount = worksheet.Dimension?.Columns ?? 0;

                    List<Dictionary<string, string>> allData = new();
                    List<string> columnNames = new();
                    List<string> excelNumbers = new();

                    // Extract column headers
                    for (int col = 1; col <= colCount; col++)
                    {
                        columnNames.Add(worksheet.Cells[1, col]?.Text?.Trim() ?? $"Column{col}");
                    }

                    // Extract row data and phone numbers (limit to first 10 rows only)
                    int processedRows = 0;

                    for (int row = 2; row <= rowCount; row++)
                    {
                        if (processedRows >= 10)
                            break; // ✅ Stop after 10 rows

                        Dictionary<string, string> rowData = new();

                        for (int col = 1; col <= colCount; col++)
                        {
                            string cellValue = worksheet.Cells[row, col]?.Text?.Trim() ?? "";
                            rowData[columnNames[col - 1]] = cellValue;

                            // Simple phone number pattern check
                            if (!string.IsNullOrEmpty(cellValue) && System.Text.RegularExpressions.Regex.IsMatch(cellValue, @"(^\+\d{1,3})?\d{10,}$"))
                            {
                                excelNumbers.Add(cellValue); // Add phone number
                            }
                        }

                        allData.Add(rowData);
                        processedRows++; // ✅ Count processed row
                    }


                    // Save to TempData and Session
                    TempData["SavedFilePath"] = savedFilePath;  // Save original file name to TempData
                    HttpContext.Session.SetString("SavedFilePath", savedFilePath); // Save original file name to Session

                    // Save Excel numbers to TempData and Session
                    //TempData["ExcelNumbers"] = JsonConvert.SerializeObject(excelNumbers.ToList());
                    //HttpContext.Session.SetString("ExcelNumbers", JsonConvert.SerializeObject(excelNumbers.ToList()));

                    return Ok(new
                    {
                        originalFileName, // Return original file name
                        savedFilePath = excelFileName, // Return saved file name
                        columnNames,
                        allData
                    });
                }
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        [HttpPost]
        public async Task<IActionResult> GetGroup(int groupId)
        {
            if (groupId > 0)
            {
                List<string> groupNumbers = new List<string>();

                // Fetch contacts for the group
                var contacts = await contactService.GetAllContactsByGroupId(groupId);

                // Add mobile numbers to the list
                if (contacts != null)
                {
                    groupNumbers.AddRange(contacts
                        .Where(c => !string.IsNullOrEmpty(c.CellNumber))
                        .Select(c => c.CellNumber));
                }

                // Optional: Remove duplicates
                groupNumbers = groupNumbers.Distinct().ToList();

                // Save to TempData
                TempData["CellNumber"] = JsonConvert.SerializeObject(groupNumbers);

                // Save to Session
                HttpContext.Session.SetString("CellNumber", JsonConvert.SerializeObject(groupNumbers));

                return Json(new { numbers = groupNumbers });
            }
            else
            {
                return Json(new { numbers = new List<string>(), message = "Invalid group ID." });
            }
        }
        #endregion


        #region Save RCS Message
        [HttpPost]
        public async Task<IActionResult> SaveRcsMessage()
        {
            try
            {
                var model = HttpContext.Session.GetObject<SaveMessageViewModel>("CampaignData");
                RcsMessageData rcsMessageData = new RcsMessageData();
                rcsMessageData.Numbers = model.Numbers;
                rcsMessageData.CampaignName = model.CampaignName;
                rcsMessageData.IsScheduleCampaign = model.IsScheduleCampaign;
                rcsMessageData.AgentID = model.AgentID.Split('_')[1];
                rcsMessageData.ClientIP = workContext.GetCurrentIpAddress();
                rcsMessageData.Channel = EnumChannel.RCS;
                rcsMessageData.FilePath = model.FilePath;
                rcsMessageData.Interface = EnumInterfaceType.Web;
                rcsMessageData.RCSAgentId = Convert.ToInt32(model.AgentID.Split('_')[0]);
                EnumRCSTemplateType rcsMessageType = EnumRCSTemplateType.RichCard;
                if (model.RCSMessageType == 2)
                {
                    rcsMessageType = EnumRCSTemplateType.Carousel;
                }
                else if (model.RCSMessageType == 3)
                {
                    rcsMessageType = EnumRCSTemplateType.TextMessage;
                }
                rcsMessageData.RCSMessageType = rcsMessageType;
                rcsMessageData.RCSTemplateId = model.RCSTemplateId;
                rcsMessageData.TemplateName = model.TemplateName;
                rcsMessageData.MessagePayload = model.RCSTemplatePayload;
                rcsMessageData.ScheduleDateTime = model.ScheduleDateTime;
                rcsMessageData.UserId = model.UserId;
                rcsMessageData.RemoveDublicate = model.ISRemoveDuplicate;
                rcsMessageData.MobileColumnName = model.MobileColumnName;
                RcsTemplatePayload rcsTemplatePayload = new RcsTemplatePayload();
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                rcsTemplatePayload.RcsTemplateId = model.RCSTemplateId;
                rcsTemplatePayload.TemplateName = model.TemplateName;
                if (!string.IsNullOrEmpty(model.headerData))
                    rcsTemplatePayload.HeaderData = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(model.headerData, options);
                if (!string.IsNullOrEmpty(model.footerData))
                    rcsTemplatePayload.FooterData = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(model.footerData, options);
                if (!string.IsNullOrEmpty(model.bodyData))
                    rcsTemplatePayload.BodyData = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(model.bodyData, options);
                if (!string.IsNullOrEmpty(model.cardData))
                    rcsTemplatePayload.Cards = System.Text.Json.JsonSerializer.Deserialize<List<RcsCardItem>>(model.cardData, options);
                rcsMessageData.RcsTemplatePayload = rcsTemplatePayload;
                // Create new child actor for this campaign
                //var campaignWorker = actorSystem.ActorOf(Props.Create(() => new CampaignWorkerActor(saveRcsMessageFactory, hubContext)));
                //// Tell the job to the fresh actor
                //campaignWorker.Tell(new CampaignJob(campaignData, user));
                SaveRcsMessageResult rcsMessageResult = await _saveRcsMessageFactory.SaveRcsCampaignAsync(rcsMessageData, workContext.CurrentUser);
                if (rcsMessageResult.Success)
                {
                    //try
                    //{
                    //    //  send email about RCS Campaign Summary
                    //    var currentUser = workContext.CurrentUser;
                    //    if (currentUser.RoleId != (int)EnumUserRoles.Admin)
                    //    {
                    //        HttpContext.Session.Remove("SavedFilePath"); // Clean after use
                    //        HttpContext.Session.Remove("CellNumber"); // Clean after use
                    //        var numbersResult = ExtractAllCampaignNumbers(model.Numbers, model.MobileColumnName);
                    //        await emailNotificationSendingService.SendRCSCampaignSummaryEmailAsync(currentUser.UserId, model.CampaignName, model.AgentID.Split('_')[1], model.TemplateName, rcsMessageType.ToString(), Path.GetFileName(model.FilePath), numbersResult.TotalCount, numbersResult.DuplicateCount);
                    //    }

                    //}

                    try
                    {
                        //  send email about RCS Campaign Summary
                        var currentUser = workContext.CurrentUser;
                        if (currentUser.RoleId != (int)EnumUserRoles.Admin)
                        {
                            var parsedNumbersJson = HttpContext.Session.GetString("ParsedCampaignNumbers");
                            CampaignNumbersResult numbersResult;

                            if (!string.IsNullOrEmpty(parsedNumbersJson))
                            {
                                numbersResult = JsonConvert.DeserializeObject<CampaignNumbersResult>(parsedNumbersJson);
                            }
                            else
                            {
                                numbersResult = ExtractAllCampaignNumbers(model.Numbers, model.MobileColumnName);
                            }
                            await emailNotificationSendingService.SendRCSCampaignSummaryEmailAsync(currentUser.UserId, model.CampaignName, model.AgentID.Split('_')[1], model.TemplateName, rcsMessageType.ToString(), Path.GetFileName(model.FilePath), numbersResult.TotalCount, numbersResult.DuplicateCount);
                        }
                    }



                    //try
                    //{
                    //    //  send email about RCS Campaign Summary
                    //    var currentUser = workContext.CurrentUser;
                    //    if (currentUser.RoleId != (int)EnumUserRoles.Admin)
                    //    {
                    //        var numbersResult = ExtractAllCampaignNumbers(model.Numbers, model.MobileColumnName);
                    //        await emailNotificationSendingService.SendRCSCampaignSummaryEmailAsync(currentUser.UserId, model.CampaignName, model.AgentID.Split('_')[1], model.TemplateName, rcsMessageType.ToString(), Path.GetFileName(model.FilePath), numbersResult.TotalCount, numbersResult.DuplicateCount);
                    //    }
                    //}
                    catch (Exception ex)
                    {
                        LogException(ex, "SaveRcsMessage:CampaignEmailToAdmin", "SendRCSMessage");
                    }
                    HttpContext.Session.Remove("SavedFilePath"); // Clean after use
                    //HttpContext.Session.Remove("ExcelNumbers"); // Clean after use
                    HttpContext.Session.Remove("CampaignData"); // Clean after use
                    HttpContext.Session.Remove("CellNumber"); // Clean after use
                    HttpContext.Session.Remove("ParsedCampaignNumbers");
                    base.SuccessNotification(rcsMessageResult.Message, true);
                    base.RedirectToAction("Index", "RCSCampaignReport");
                    string redirectUrl = Url.Action("Index", "RCSCampaignReport", new { area = "RCSMessage" });
                    return Json(new { success = true, redirectUrl = redirectUrl, message = "Rcs campaign submitted successfully to send." });
                }
                else
                {

                    return Json(new { success = false, message = rcsMessageResult.Message });
                }

            }
            catch (Exception ex)
            {
                LogException(ex, "SaveRcsMessage", "SendRCSMessage");
                throw;
            }
        }
        #endregion

        #region Validation Form
        [HttpPost]
        public async Task<IActionResult> ValidateForm(SaveMessageViewModel model)
        {
            //string templateName = HttpContext.Session.GetString("TemplateName");
            if (string.IsNullOrEmpty(model.TemplateName))
            {
                return Json(new { success = false, message = "Please Select Template Name." });
            }

            if (string.IsNullOrEmpty(model.CampaignName))
            {
                return Json(new { success = false, message = "Campaign Name is required." });
            }

            if (string.IsNullOrEmpty(model.AgentID))
            {
                return Json(new { success = false, message = "Agent ID is required." });
            }

            if (model.RCSMessageType == 0)
            {
                return Json(new { success = false, message = "RCS message type is required." });
            }

            var typeName = ((EnumRCSTemplateType)model.RCSMessageType).ToString();

            // it will count the total number and duplicate numbers  via this method for all excel and text
            var numbersResult = ExtractAllCampaignNumbers(model.Numbers, model.MobileColumnName);
            if (numbersResult.TotalCount == 0)
            {
                return Json(new { success = false, message = "Either Number(s), Excel file, or Group is required." });
            }

            //var numCountInfo = new { TotalCount = numbersResult.TotalCount, Duplicate = numbersResult.DuplicateCount };
            //HttpContext.Session.SetString("ParsedCampaignNumbers", JsonConvert.SerializeObject(numCountInfo));

            var numCountInfo = new
            {
                TotalCount = numbersResult.TotalCount,
                AllNumbers = numbersResult.AllNumbers,
                DuplicateCount = numbersResult.DuplicateCount
            };
            HttpContext.Session.SetString("ParsedCampaignNumbers", JsonConvert.SerializeObject(numCountInfo));


            model.FilePath = "";
            string SavedFilePath = "";
            if (!string.IsNullOrWhiteSpace(model.MobileColumnName))
            {
                SavedFilePath = HttpContext.Session.GetString("SavedFilePath");
                model.FilePath = HttpContext.Session.GetString("SavedFilePath");
            }
            //string SavedFilePath = HttpContext.Session.GetString("SavedFilePath");

            if (numbersResult?.AllNumbers != null)
                model.Numbers = string.Join(',', numbersResult.AllNumbers);

            var currentUser = workContext.CurrentUser;
            int userId = currentUser.UserId;

            //model.IsRemoveBlackList

            //var blacklistedNumbers = await GetBlacklistedNumbersAsync(allNumbersCombined, userId);

            // ✅ Replace the previous template query with your service call
            var templateDetails = await rcsTemplateService.GetTemplateDetails(model.TemplateName);

            if (templateDetails == null)
            {
                return Json(new { success = false, message = "Template not found." });
            }

            // Assuming componentData is part of the templateDetails returned by the service
            var componentData = templateDetails.Component; // Adjust based on the actual structure of templateDetails
            //model.FilePath = HttpContext.Session.GetString("SavedFilePath");
            model.UserId = userId;
            // Create the result object
            var result = new SaveCampaignModel
            {
                ShowModal = true,
                FilePath = SavedFilePath,
                MobileColumnName = model.MobileColumnName,
                Campaigndata = new CampaignInfo
                {
                    CampaignName = model.CampaignName,
                    AgentID = model.AgentName,
                    RcsMessageTypeName = typeName,
                    TotalNumberCount = numbersResult.TotalCount,
                    DuplicateNumberCount = numbersResult.DuplicateCount,
                    //BlacklistedCount = 0,// blacklistedNumbers.Count,
                    OriginalFileName = SavedFilePath,
                    TemplateName = model.TemplateName,
                    ComponentData = componentData, // Add componentData to the result
                }
            };
            HttpContext.Session.SetObject("CampaignData", model);
            //OmniApp.Core.Utilities.SessionExtensions.SetObject(HttpContext.Session, "CampaignData", model);

            //TempData["CampaignData"] = model;

            return Json(result);
        }
        #endregion

        #region Private Method

        // Helper to manually get row count
        private int GetRowCount(ExcelWorksheet worksheet)
        {
            int lastRow = worksheet.Dimension?.End.Row ?? 0;
            while (lastRow > 0 && string.IsNullOrWhiteSpace(worksheet.Cells[lastRow, 1].Text))
            {
                lastRow--;
            }
            return lastRow;
        }

        // Helper to manually get column count
        private int GetColumnCount(ExcelWorksheet worksheet)
        {
            int lastCol = worksheet.Dimension?.End.Column ?? 0;
            while (lastCol > 0 && string.IsNullOrWhiteSpace(worksheet.Cells[1, lastCol].Text))
            {
                lastCol--;
            }
            return lastCol;
        }

        #endregion

        #region GroupList
        [HttpGet]
        public virtual async Task<IActionResult> GroupList(int page = 1, int? rows = null, string GroupName = "")
        {
            var user = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(GroupName))
                searchKeyValue.Add("GroupName", GroupName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });

            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await groupService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;

            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_GroupGrid", result.Data);
            }
            return PartialView("_GroupGrid", result.Data);
        }
        #endregion

        #region FailOver
        public async Task<IActionResult> LoadFailOverData()
        {
            int userId = workContext.CurrentUser.UserId;

            // Fetch user settings
            SmsUserSettings smsUserSetting = await userSettingService.GetAllWithRef(userId);
            var senderIdList = senderIdService.GetActiveSenderIdList(userId, 2)
                .Select(s => new SenderIdViewModel
                {
                    SenderUserId = s.SenderUserId,
                    SenderId = s.SenderId,
                    Peid = s.EntityId // use this as PEID
                }).ToList();
            List<Dictionary<string, string>> fileDataList = new List<Dictionary<string, string>>();
            string uploadedFileName = @"uploads\SmsFileTesting.xlsx\SmsFileTesting.xlsx";

            if (!string.IsNullOrEmpty(uploadedFileName))
            {
                //string filePath = Path.Combine(webHostEnvironment.WebRootPath, "uploads", uploadedFileName);
                string filePath = Path.Combine(webHostEnvironment.WebRootPath, uploadedFileName);

                string extension = Path.GetExtension(uploadedFileName).ToLower();

                if (System.IO.File.Exists(filePath) && (extension == ".xls" || extension == ".xlsx"))
                {
                    System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

                    using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                    using (var reader = ExcelReaderFactory.CreateReader(stream))
                    {
                        var result = reader.AsDataSet(new ExcelDataSetConfiguration()
                        {
                            ConfigureDataTable = (_) => new ExcelDataTableConfiguration()
                            {
                                UseHeaderRow = true
                            }
                        });

                        var dataTable = result.Tables[0];
                        foreach (DataRow row in dataTable.Rows)
                        {
                            var rowDict = new Dictionary<string, string>();
                            foreach (DataColumn col in dataTable.Columns)
                            {
                                rowDict[col.ColumnName] = row[col]?.ToString();
                            }
                            fileDataList.Add(rowDict);
                        }
                    }
                }
            }

            var model = new FailOverDataViewModel
            {
                IsOpenSenderId = smsUserSetting.OpenSenderIdUser,
                //SenderIds = new SelectList(senderIdList, "SenderUserId", "SenderId"),
                SenderIds = senderIdList,
                ExcelFileData = fileDataList, // <-- Add this to your ViewModel
                PreferredColumns = fileDataList.FirstOrDefault()?.Keys.ToList() ?? new List<string>()
            };

            return PartialView("_FailOverData", model);
        }

        [HttpPost]
        public IActionResult SaveFailOverData([FromBody] FailOverSaveModel model)
        {
            if (string.IsNullOrEmpty(model.SenderText) || string.IsNullOrEmpty(model.TemplateText) || string.IsNullOrEmpty(model.DltTemplateId))
            {
                return BadRequest("Missing required fields");
            }

            // You can save to DB or just return the received model
            return Json(new
            {
                status = "success",
                data = model
            });
        }
        #endregion

        #region Number Count and Extraction Method

        private CampaignNumbersResult ExtractAllCampaignNumbers(string manualNumbersCsv, string mobileColumnNameFromFile)
        {
            List<string> excelNumbers = new();
            List<string> groupNumbers = new();
            List<string> manualNumberList = new();

            //var excelSessionData = HttpContext.Session.GetString("ExcelNumbers");
            //if (!string.IsNullOrEmpty(excelSessionData))
            //{
            //    excelNumbers = JsonConvert.DeserializeObject<List<string>>(excelSessionData);
            //}


            if (HttpContext.Session.GetString("SavedFilePath") != null && !string.IsNullOrEmpty(mobileColumnNameFromFile))
            {
                string savedFilePath = HttpContext.Session.GetString("SavedFilePath");
                using (var stream = new FileStream(savedFilePath, FileMode.Open, FileAccess.Read))
                using (var package = new ExcelPackage(stream))
                {
                    var worksheet = package.Workbook.Worksheets[0];
                    if (worksheet != null)
                    {



                        int rowCount = worksheet.Dimension?.Rows ?? 0;
                        int colCount = worksheet.Dimension?.Columns ?? 0;
                        List<string> columnNames = new();

                        // Extract column headers
                        for (int col = 1; col <= colCount; col++)
                        {
                            columnNames.Add(worksheet.Cells[1, col]?.Text?.Trim() ?? $"Column{col}");
                        }

                        int numberColIndex = columnNames.FindIndex(c => c.Equals(mobileColumnNameFromFile, StringComparison.OrdinalIgnoreCase)) + 1;

                        if (numberColIndex == 0)
                        {
                            throw new Exception("Column 'number' not found in the header.");
                        }

                        for (int row = 2; row <= rowCount; row++)
                        {
                            string cellValue = worksheet.Cells[row, numberColIndex]?.Text?.Trim() ?? "";

                            if (!string.IsNullOrEmpty(cellValue) &&
                                System.Text.RegularExpressions.Regex.IsMatch(cellValue, @"(^\+\d{1,3})?\d{10,}$"))
                            {
                                excelNumbers.Add(cellValue); // Store the number directly
                            }
                        }


                        //// Extract row data and phone numbers
                        //for (int row = 2; row <= rowCount; row++)
                        //{
                        //    Dictionary<string, string> rowData = new();
                        //    for (int col = 1; col <= colCount; col++)
                        //    {
                        //        string cellValue = worksheet.Cells[row, col]?.Text?.Trim() ?? "";
                        //        rowData[columnNames[col - 1]] = cellValue;

                        //        // Simple phone number pattern check (can be refined)
                        //        if (!string.IsNullOrEmpty(cellValue) && System.Text.RegularExpressions.Regex.IsMatch(cellValue, @"(^\+\d{1,3})?\d{10,}$"))
                        //        {
                        //            excelNumbers.Add(cellValue); // Add directly without filtering duplicates
                        //        }
                        //    }
                        //}
                    }
                }
            }

            var groupSessionData = HttpContext.Session.GetString("CellNumber");
            if (!string.IsNullOrEmpty(groupSessionData))
            {
                groupNumbers = JsonConvert.DeserializeObject<List<string>>(groupSessionData);
            }

            if (!string.IsNullOrEmpty(manualNumbersCsv))
            {
                manualNumberList = manualNumbersCsv
                    .Split(',')
                    .Select(n => n.Trim())
                    .Where(n => !string.IsNullOrEmpty(n))
                    .ToList();
            }


            //        var duplicateNumbers = excelNumbers
            //.GroupBy(x => x)
            //.Where(g => g.Count() > 1)
            //.Select(g => new { Number = g.Key, Count = g.Count() })
            //.ToList();



            var allNumbersCombined = new List<string>();
            allNumbersCombined.AddRange(excelNumbers);
            allNumbersCombined.AddRange(groupNumbers);
            allNumbersCombined.AddRange(manualNumberList);
            return new CampaignNumbersResult
            {
                AllNumbers = allNumbersCombined
            };
        }

        #endregion
    }
}
