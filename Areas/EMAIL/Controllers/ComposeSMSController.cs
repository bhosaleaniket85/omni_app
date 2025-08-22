using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Areas.SMS.Models;
using OmniApp.UI.Controllers;
using System.Linq;
using ExcelDataReader;
using OmniApp.UI.Areas.RCSMessage.Models;
using System.Data;
using OmniApp.Domain.RCSModels;
using Newtonsoft.Json;
using OmniApp.Domain.Commons;
using OmniApp.Services.RepoServices;
using OmniApp.Core.Utilities;
using OmniApp.Data;
using System.Text.RegularExpressions;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.Actor;
using NuGet.Protocol.Plugins;
using OmniApp.Domain.UserModels;
using OmniApp.UI.Areas.Client.Models;
using System.Threading.Channels;
using OfficeOpenXml;
using Wangkanai.Extensions;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class ComposeSMSController(IWorkContext workContext, ISenderIdService senderIdService, IRoutingService routingService, IUsersTemplatesService usersTemplatesService, IUserSettingService userSettingService, IUsersService usersService, IGroupService groupService, IWebHostEnvironment webHostEnvironment, IBlackListNumbersService blacklistnumbersService, IRoutingService routingService1, ISmsUserSettingsService smsUserSettingsService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            SmsMessageModel OBJ = new SmsMessageModel();

            int userId = workContext.CurrentUser.UserId;
            SmsUserSettings smsUserSetting = await userSettingService.GetAllWithRef(userId);

            //OBJ.OpenSenderIdUser = SMS
            ViewBag.IsOpenSenderId = smsUserSetting.OpenSenderIdUser;
            // Fetch sender IDs
            var senderIdList = senderIdService.GetActiveSenderIdList(userId, 1);
            ViewBag.SenderIds = senderIdList.Select(sender => new
            {
                Value = sender.SenderUserId.ToString(),
                Text = sender.SenderId.ToString()
            }).ToList();

            // Fetch routes
            Users user = await usersService.GetUserRouteId(userId);
            int userRouteId = user.RouteId;
            var routeList = await routingService.GetUserRouting(userId);
            ViewBag.Routes = routeList.Where(c => c.IsActive)
                                      .Select(c => new
                                      {
                                          Value = c.RouteId.ToString(),
                                          Text = c.RouteName,
                                          Selected = c.RouteId == userRouteId
                                      }).ToList();


            return View();
        }

        /// <summary>
        /// Author :  Nisha
        /// Get the data
        /// </summary>
        /// <param name="smsType"></param>
        /// <returns>Return partial view fill with data</returns>
        [HttpPost]
        public async Task<IActionResult> BindData(int smsType)
        {
            int userId = workContext.CurrentUser.UserId;
            //According to smstype got the senderId list
            //SmsSenderIdType smsSenderIdType = (SmsSenderIdType)smsType;
            var senderIdList = senderIdService.GetActiveSenderIdList(userId, smsType);
            var senderIdDropdownList = senderIdList.Select(sender => new SelectListItem
            {
                Value = sender.SenderUserId.ToString(),
                Text = sender.SenderId.ToString()
            });

            Users user = await usersService.GetUserRouteId(userId);
            int userRouteId = user.RouteId;
            var routeList = await routingService.GetUserRouting(userId);
            var routeToBind = routeList.Where(c => c.IsActive)
                                       .Select(c => new SelectListItem
                                       {
                                           Value = c.RouteId.ToString(),
                                           Text = c.RouteName,
                                           Selected = c.RouteId == userRouteId
                                       }).ToList();

            var model = new DropdownOptionsViewModel
            {
                SenderIdList = senderIdDropdownList,
                RouteList = routeToBind
            };
            return PartialView("_DropdownOptions", model);
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from UserTemplates Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="SenderId"></param>
        /// <param name="search"></param>
        /// <returns>Return User Template List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> TemplateList(int page = 1, int? rows = null, string SenderId = "", string search = "")
        {
            var user = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(SenderId))
                searchKeyValue.Add("SenderId", SenderId);
            if (!string.IsNullOrEmpty(search))
                searchKeyValue.Add("SearchItem", search);//For DLTTemplateId, SenderId,TemplateName
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await usersTemplatesService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_TemplateGrid", result.Data);
            }
            return PartialView("_TemplateGrid", result.Data);
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from Group Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="GroupName"></param>
        /// <returns>Return Group List</returns>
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

        //[HttpPost]
        //public async Task<IActionResult> GetGroup(List<int> groupIds)
        //{
        //    if (groupIds != null && groupIds.Any())
        //    {
        //        int totalContacts = 0;
        //        foreach (var groupId in groupIds)
        //        {
        //            var group = await groupService.GetByIdAsync(groupId);
        //            if (group != null)
        //            {
        //                totalContacts += group.TotalContacts;
        //            }
        //        }
        //        return Json(new { totalContacts });
        //    }
        //    else
        //    {
        //        return Json(new { totalContacts = 0, message = "No groups selected." });
        //    }
        //}

        //[HttpPost]
        //public IActionResult SaveMessage(SmsMessageModel model)
        //{
        //    int userid = workContext.CurrentUser.UserId;
        //    if (model != null)
        //    {
        //        model.UserId = userid;
        //        try
        //        {
        //            //var actorSystem = HttpContext.RequestServices.GetRequiredService<ActorSystem>();
        //            //var actorSelection = actorSystem.ActorSelection("/user/SmsCompossActor");
        //            //var smsActor = actorSelection.ResolveOne(TimeSpan.FromSeconds(10)).Result;

        //            //if (smsActor.IsNobody())
        //            //{
        //            //    return BadRequest(new { error = "SmsCompossActor is not available." });
        //            //}

        //            //var task = smsActor.Ask<SmsProcessingResponse>(model, TimeSpan.FromSeconds(5));
        //            //var response = task.Result;

        //            //if (!response.Success)
        //            //{
        //            //    return BadRequest(new { error = response.Message });
        //            //}

        //            return Ok(new { message = "Message sent successfully." });
        //        }

        //        catch (Exception ex)
        //        {
        //            Console.WriteLine($"Error in SaveMessage: {ex.Message}");
        //            return StatusCode(500, new { error = "An unexpected error occurred." });
        //        }
        //    }
        //    return BadRequest(new { error = "Invalid input data." });
        //}

        private static readonly Dictionary<string, string> LanguageMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    { "en", "ENGLISH" },
    { "hi", "HINDI" },
    { "bn", "BENGALI" },
    { "gu", "GUJARATI" },
    { "kn", "KANNADA" },
    { "ml", "MALAYALAM" },
    { "mr", "MARATHI" },
    { "ne", "NEPALI" },
    { "or", "ORIYA" },
    { "pa", "PUNJABI" },
    { "sa", "SANSKRIT" },
    { "si", "SINHALESE" },
    { "ta", "TAMIL" },
    { "te", "TELUGU" },
    { "ur", "URDU" }
};
        private IConfiguration _connectionString;

        public EnumInterfaceType Interface { get; private set; }

        private bool IsSpam(string message, EnumChannelType smsType, out string spamKeywords)
        {
            spamKeywords = "";
            // Example: check for some spammy words
            var spamWords = new List<string> { "free", "win", "offer" };
            foreach (var word in spamWords)
            {
                if (message.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    spamKeywords += word + ",";
                }
            }
            return !string.IsNullOrEmpty(spamKeywords);
        }

        // Example stub for whitelisted content check
        public class WhiteListedContentRepository : IDisposable
        {
            public bool IsWhiteListedText(int userId, string message)
            {
                // Implement your whitelist logic here
                return false;
            }
            public void Dispose() { }
        }



        [HttpPost]
        public async Task<IActionResult> SaveMessage([FromForm] SmsMessageModel model)
        {
            var currentUser = workContext.CurrentUser;
            int userId = currentUser.UserId;

            if (!currentUser.IsOnline)
                return Json(new { success = false, message = "Account is inactive, please contact your administrator." });

            if (model == null)
                return Json(new { success = false, message = "Invalid form submission." });

            #region SenderId Validation

            if (string.IsNullOrWhiteSpace(model.SenderId))
                return Json(new { success = false, message = "SenderId is required." });

            if (model.SenderId.Length < 4 || model.SenderId.Length > 6)
                return Json(new { success = false, message = "SenderId must be between 4 and 6 characters." });

            var SenderIds = await senderIdService.GetSenderIdByUserIdAndSenderId(userId, model.SenderId);
            if (SenderIds == null || !SenderIds.Any())
                return Json(new { success = false, message = "Sender ID not found for the current user." });

            var userSettings = await smsUserSettingsService.GetByIdAsync(userId);
            if (userSettings?.OpenSenderIdUser == false)
            {
                var defaultSenderId = ConfigurationProperties.DefaultSenderId;
                var allowedSenderIds = new[] { defaultSenderId, "WEBSMS", "UPDATE" };
                var userSenderIds = SenderIds.Select(s => s.SenderId.ToUpper()).ToList();

                if (!allowedSenderIds.Contains(model.SenderId.ToUpper()) && !userSenderIds.Contains(model.SenderId.ToUpper()))
                {
                    return Json(new { success = false, message = $"Invalid SenderId: {model.SenderId}" });
                }
            }

            var senderDetails = SenderIds.First();
            string entityId = senderDetails.EntityId;

            #endregion

            #region Basic Validations

            if (model.Channel <= 0)
                return Json(new { success = false, message = "Channel is required and must be greater than 0." });

            if (model.Route <= 0)
                return Json(new { success = false, message = "Route is required and must be greater than 0." });

            var routing = await routingService.GetByIdAsync(model.Route);
            string routeName = routing?.RouteName ?? "Unknown";

            if (string.IsNullOrWhiteSpace(model.CampaignName))
                return Json(new { success = false, message = "Campaign Name is required." });

            if (string.IsNullOrWhiteSpace(model.DltTemplateId))
                return Json(new { success = false, message = "DLT Template ID is required." });

            if (string.IsNullOrWhiteSpace(model.Numbers))
                return Json(new { success = false, message = "Numbers field is required." });

            if (string.IsNullOrWhiteSpace(model.MessageText))
                return Json(new { success = false, message = "   Text is required." });

            if (string.IsNullOrWhiteSpace(model.Language))
                return Json(new { success = false, message = "Language is required." });

            #endregion

            #region Parse Numbers

            var numbers = new List<string>();

            // 1. Try reading from ExcelFileData JSON
            if (!string.IsNullOrWhiteSpace(model.ExcelFileData))
            {
                try
                {
                    var parsedExcel = JsonConvert.DeserializeObject<List<Dictionary<string, string>>>(model.ExcelFileData);

                    // Default to first column if no preferred is sent
                    string preferredColumn = model.PreferredColumns?.FirstOrDefault() ?? parsedExcel.FirstOrDefault()?.Keys.FirstOrDefault() ?? "Mobile";

                    numbers.AddRange(
                        parsedExcel
                            .Where(row => row.ContainsKey(preferredColumn))
                            .Select(row => row[preferredColumn]?.Trim())
                            .Where(number => !string.IsNullOrWhiteSpace(number))
                    );
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = $"Failed to parse Excel data: {ex.Message}" });
                }
            }

            // 2. Add numbers from manual textarea input
            if (!string.IsNullOrWhiteSpace(model.Numbers))
            {
                var manualNumbers = model.Numbers
                    .Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(n => n.Trim())
                    .Where(n => !string.IsNullOrWhiteSpace(n));

                numbers.AddRange(manualNumbers);
            }

            // 3. Remove duplicates and invalid entries
            numbers = numbers
                .Select(n => n.Trim())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct()
                .ToList();

            if (!numbers.Any())
                return Json(new { success = false, message = "No valid numbers provided." });

            // 4. Blacklist check
            var blacklistedNumbers = await GetBlacklistedNumbersAsync(numbers, userId);
            if (blacklistedNumbers.Any())
            {
                return Json(new
                {
                    success = false,
                    message = $"Found {blacklistedNumbers.Count} blacklisted number(s).",
                    blacklisted = blacklistedNumbers
                });
            }

            #endregion


            #region Schedule SMS

            DateTime? scheduleDate = null;
            if (model.IsScheduleSms)
            {
                if (string.IsNullOrWhiteSpace(model.ScheduleDate) || string.IsNullOrWhiteSpace(model.ScheduleTime))
                    return Json(new { success = false, message = "Schedule date and time are required." });

                if (!DateTime.TryParse($"{model.ScheduleDate} {model.ScheduleTime}", out DateTime parsedDateTime))
                    return Json(new { success = false, message = "Invalid schedule date or time." });

                scheduleDate = parsedDateTime;
            }

            #endregion

            #region Format Number-Message Pairs

            string messageText = model.MessageText;
            var messageFormat = model.Language == "en" ? EnumTemplateType.Normal : EnumTemplateType.Unicode;

            var numberMessages = numbers.Select(n => new NumberAndMessage
            {
                Number = n,
                Message = messageText,
                SmsFormat = messageFormat,
                FlashSms = model.FlashSms,
                DLTTemplateId = model.DltTemplateId,
                TelemarketerId = ""
            }).ToList();

            #endregion

            #region Template Validation

            if (!userSettings.OpenTemplateUser)
            {
                int templateRouteId =0, 
                    templateGatewayId=0;
                string scrubbedDltTemplateId;
                List<string> approvedSenderList;

                string userDLTTemplateId = numberMessages.Select(r => r.DLTTemplateId).FirstOrDefault();

                var dltEngine = new DltTemplateEngine(_connectionString);

                bool isValid = dltEngine.IsValidTemplate(
                    userId,
                    model.SenderId,
                    messageText,
                    (int)model.Channel,
                    userDLTTemplateId,
                  //  model.DltTemplateId,
                    out scrubbedDltTemplateId,
                    out templateRouteId,
                    out templateGatewayId,
                    out approvedSenderList
                );


                if (!isValid)
                {
                    return Json(new { success = false, message = "Invalid template text." });
                }
                model.DltTemplateId = scrubbedDltTemplateId;

                // Override route/gateway unless excluded
                var excludedRoutes = new HashSet<int> { 58, 47, 35, 60, 61, 17, 34, 63, 1, 51, 52, 55 };
                if (!excludedRoutes.Contains(model.Route))
                {
                    if (templateRouteId > 0) model.Route = templateRouteId;
                    if (templateGatewayId > 0) model.GatewayId = templateGatewayId;
                }

                // Set missing DLT template IDs
                if (numberMessages.Any(x => string.IsNullOrEmpty(x.DLTTemplateId)))
                {
                    numberMessages.ForEach(m => m.DLTTemplateId = scrubbedDltTemplateId);
                }
            }
            else
            {
                int templateRouteId, templateGatewayId;
                string scrubbedDltTemplateId;
                List<string> approvedSenderList;
                messageText = numberMessages.Select(r => r.Message).FirstOrDefault();
                string userDLTTemplateId = numberMessages.Select(r => r.DLTTemplateId).FirstOrDefault();
                var dltEngine = new DltTemplateEngine(_connectionString);
                bool isValid = dltEngine.IsValidTemplate(userId, model.SenderId, messageText, (int)model.Channel, model.DltTemplateId, out scrubbedDltTemplateId, out templateRouteId, out templateGatewayId, out approvedSenderList);
                var excludedRoutes = new HashSet<int> { 58, 47, 35, 60, 61, 17, 34, 63, 1, 51, 52, 55 };
                if (!excludedRoutes.Contains(model.Route))
                {
                    if (templateRouteId > 0) model.Route = templateRouteId;
                    if (templateGatewayId > 0) model.GatewayId = templateGatewayId;
                }
                else
                {
                    templateRouteId = 0;
                    templateGatewayId = 0;
                }


            }

            #endregion

            #region Validate Spam Message
            var channel = EnumChannelType1.Transactional;
            if (userSettings.SpamValidation == true && model.UserId != 28237 && model.UserId != 36925 && routing.RouteId != 35 && routing.RouteId != 61 && routing.RouteId != 17 && routing.RouteId != 55
                && channel == EnumChannelType1.Transactional && model.UserId != 486 && model.UserId != 42371)
            {
                string spamKeywords = "";
                bool isSpamMessage = false;
                //  var Interface = EnumInterfaceType.XML
                // Check for spam in all messages
                switch (Interface)
                {
                    case EnumInterfaceType.File:
                        Parallel.ForEach(numberMessages, (NumberAndMessage item, ParallelLoopState state) =>
                        {
                            if (IsSpam(item.Message, (EnumChannelType)channel, out spamKeywords))
                            {
                                isSpamMessage = true;
                                state.Stop();
                            }
                        });
                        break;
                    default:
                        string messageTemplate = numberMessages.Select(r => r.Message).FirstOrDefault();
                        isSpamMessage = IsSpam(messageTemplate, (EnumChannelType)channel, out spamKeywords);
                        break;
                }


                //   sb.AppendLine("Spam Validation-3:" + objTimeBenchmark.TimeTaken());

                if (isSpamMessage)
                {
                    // Special handling for some users/keywords
                    if (model.UserId == 28237 && spamKeywords.ToUpper().Contains("ICICI"))
                    {
                        isSpamMessage = false;
                    }
                    else
                    {
                        bool isAllValidSpamText = false;
                        using (WhiteListedContentRepository objWhiteListedContentRepository = new WhiteListedContentRepository())
                        {
                            switch (Interface)
                            {
                                case EnumInterfaceType.Excel:
                                    Parallel.ForEach(numberMessages, (NumberAndMessage item, ParallelLoopState state) =>
                                    {
                                        if (objWhiteListedContentRepository.IsWhiteListedText(model.UserId, item.Message))
                                        {
                                            isAllValidSpamText = true;
                                            state.Stop();
                                        }
                                    });
                                    break;
                                default:
                                    string messageTemplate = numberMessages.Select(r => r.Message).FirstOrDefault();
                                    isAllValidSpamText = objWhiteListedContentRepository.IsWhiteListedText(model.UserId, messageTemplate);
                                    break;
                            }
                        }
                        if (!isAllValidSpamText)
                        {
                            // message = "This message was classified as SPAM due to SPAM word(s) or content and may not be delivered.";
                            //if (Interface == EnumInterfaceType.Http)
                            //{
                            //    SendMailWithAccountLock(spamKeywords);
                            //}
                            //return false;
                        }
                    }
                    //sb.AppendLine("Spam Validation-3.1:" + objTimeBenchmark.TimeTaken());
                }
            }
            #endregion


            #region Prepare SmsData

            var smsData = new SmsData
            {
                RemoveBlackList = model.RemoveBlackList,
                Message = messageText,
                Interface = EnumInterfaceType.Web,
                SmsFormat = messageFormat,
                NumberMessage = numberMessages,
                RouteId = model.Route,
                SenderId = model.SenderId,
                DLTSenderId = model.SenderId,
                UserId = userId,
                IsSchedule = model.IsScheduleSms,
                ScheduleDateTime = scheduleDate ?? DateTime.MinValue
            };

            // NOTE: You can call the SMS sending logic or queue it here if applicable.

            #endregion

            #region Return Response

            var result = new
            {
                SenderId = model.SenderId,
                RouteName = routeName,
                Channel = Enum.GetName(typeof(SmsSenderIdType), model.Channel) ?? "Unknown",
                CampaignName = model.CampaignName,
                DltTemplateId = model.DltTemplateId,
                Numbers = numbers,
                TotalNumbers = numbers.Count,
                MessageText = messageText,
                EntityId = entityId,
                Language = LanguageMap.TryGetValue(model.Language, out var lang) ? lang : "UNKNOWN",
                IsScheduled = model.IsScheduleSms,
                ScheduleDateTime = scheduleDate
            };

            return Json(new { success = true, data = result });

            #endregion
        }


        public bool ValidateText(string templateString, string templateStringToValidate, int type)
        {
            //i++;
            //if (i == 62 || i == 60)
            //{
            //    string s = "";
            //}
            //string pattern = GetPattern(templateString);
            //RegexOptions options = RegexOptions.None;
            //Regex regex = new Regex(@"[ ]{2,}", options);
            //pattern = regex.Replace(pattern, @" ");
            //templateStringToValidate = regex.Replace(templateStringToValidate, @" ");
            try
            {
                if (Regex.IsMatch(templateStringToValidate, templateString, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(1)))
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch (Exception ex)// drop on the floor.
            {
                //logger.Error("ValidateText: pattern : " + pattern + "; templateString : " + templateString + "; templateStringToValidate : " + templateStringToValidate + "; Error : " + ex.ToString());
                return false;
            }
        }
        public string RemoveSpecialCharactersFromUserText(string str)
        {
            str = Regex.Replace(str, "[:!@$%^&*()_+}{|\":?><\\[\\]\\;'/.,~]", "");
            str = Regex.Replace(str, @"\t|\n|\r", "");
            //str = str.Replace(@")", "").Replace(@"(", "").Replace(@"{", "").Replace(@"}", "").Replace("–", "")
            str = str.Replace(@"{", "").Replace(@"}", "").Replace("–", "").Replace("’", "")
                .Replace("—", "")
                .Replace("-", "")
                .Replace(@"\", "");
            return str.Trim().Replace(" ", string.Empty);
        }





        //[HttpPost]
        //public async Task<IActionResult> UploadFiles(FileUploadModel model)
        //{
        //    FileUploadData FileData = new FileUploadData();
        //    List<string> allowedFileTypes = new List<string> { ".xls", ".xlsx", ".csv" };
        //    int maxFileSize = 10 * 1024 * 1024;  // 10 MB max size

        //    if (model.Files != null && model.Files.Count > 0)
        //    {
        //        FileData.IsFileContainsDLTTemplate = model.IsFileContainsDLTTemplate;
        //        FileData.IsOneToManyFile = model.IsOneToManyFile;
        //        FileData.Files = new List<BulkFileData>();

        //        foreach (var file in model.Files)
        //        {
        //            if (file != null && file.Length > 0)
        //            {
        //                var fileExtension = Path.GetExtension(file.FileName).ToLower();
        //                if (!allowedFileTypes.Contains(fileExtension))
        //                {
        //                    ModelState.AddModelError("", "Invalid file type. Only .xls, .xlsx, and .csv are allowed.");
        //                    return View(model);  // Return to the form with the error message
        //                }

        //                if (file.Length > maxFileSize)
        //                {
        //                    ModelState.AddModelError("", "File size exceeded. Maximum allowed size is 5 MB.");
        //                    return View(model);  // Return to the form with the error message
        //                }

        //                BulkFileData bulkFileData = new BulkFileData();
        //                var fileName = Path.GetFileName(file.FileName);
        //                TempData["fileName"] = fileName;
        //                string userName = User.Identity.Name;
        //                if (userName != null)
        //                {
        //                    string path = Path.Combine(webHostEnvironment.WebRootPath, "uploads", file.FileName);

        //                    if (!Directory.Exists(path))
        //                    {
        //                        Directory.CreateDirectory(path);
        //                    }

        //                    HttpContext.Session.SetString("UploadedFailoverFile", fileName);

        //                    string filePath = Path.Combine(path, fileName);
        //                    using (var stream = new FileStream(filePath, FileMode.Create))
        //                    {
        //                        await file.CopyToAsync(stream);
        //                    }

        //                    bulkFileData.FileName = fileName;
        //                    bulkFileData.FilePath = filePath;
        //                    FileData.Files.Add(bulkFileData);
        //                }

        //                // Redirect to the Index view after successful upload
        //                return RedirectToAction("Index");  // This will redirect to the Index action
        //            }
        //        }
        //    }

        //    // If no files are selected or some validation fails, return to the same view
        //    return View("Index");
        //}

        [HttpPost]
        public async Task<IActionResult> UploadFiles(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded");

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            string username = User.Identity?.Name ?? "anonymous";

            string originalFileName = Path.GetFileName(file.FileName);
            string originalName = Path.GetFileNameWithoutExtension(originalFileName);
            string extension = Path.GetExtension(originalFileName);
            string uniqueSuffix = Guid.NewGuid().ToString("N").Substring(0, 5);
            string savedFileName = $"{originalName}_{uniqueSuffix}{extension}";

            // Define save path
            string relativePath = Path.Combine("SMSMediaLib", "SendMsgFile", username);
            string fullSaveDirectory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath);

            if (!Directory.Exists(fullSaveDirectory))
                Directory.CreateDirectory(fullSaveDirectory);

            string fullSavedFilePath = Path.Combine(fullSaveDirectory, savedFileName);

            // Save uploaded file
            using (var fileStream = new FileStream(fullSavedFilePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            // Read Excel
            using var stream = new FileStream(fullSavedFilePath, FileMode.Open, FileAccess.Read);
            using var package = new ExcelPackage(stream);

            var worksheet = package.Workbook.Worksheets.FirstOrDefault();
            if (worksheet == null)
                return BadRequest("No worksheet found in the Excel file.");

            int rowCount = worksheet.Dimension?.Rows ?? 0;
            int colCount = worksheet.Dimension?.Columns ?? 0;

            if (rowCount < 2)
                return BadRequest("The Excel file does not contain any data rows.");

            List<string> columnNames = new();
            List<Dictionary<string, string>> allData = new();
            List<string> excelNumbers = new();

            // Read header
            for (int col = 1; col <= colCount; col++)
            {
                columnNames.Add(worksheet.Cells[1, col]?.Text?.Trim() ?? $"Column{col}");
            }

            // Read data
            for (int row = 2; row <= rowCount; row++)
            {
                Dictionary<string, string> rowDict = new();
                for (int col = 1; col <= colCount; col++)
                {
                    string colName = columnNames[col - 1];
                    string value = worksheet.Cells[row, col]?.Text?.Trim() ?? "";
                    rowDict[colName] = value;

                    // Match mobile numbers: starts with +country or local, 10+ digits
                    if (!string.IsNullOrEmpty(value) && System.Text.RegularExpressions.Regex.IsMatch(value, @"(^\+?\d{10,15}$)"))
                    {
                        excelNumbers.Add(value);
                    }
                }

                allData.Add(rowDict);
            }

            // Store file info
            TempData["SavedFilePath"] = fullSavedFilePath;
            HttpContext.Session.SetString("SavedFilePath", fullSavedFilePath);

            TempData["ExcelNumbers"] = JsonConvert.SerializeObject(excelNumbers);
            HttpContext.Session.SetString("ExcelNumbers", JsonConvert.SerializeObject(excelNumbers));

            return Ok(new
            {
                originalFileName,
                savedFilePath = savedFileName,
                columnNames,
                allData
            });
        }


        public async Task<IActionResult> LoadFailOverData()
        {
            int userId = workContext.CurrentUser.UserId;

            // Fetch user settings
            SmsUserSettings smsUserSetting = await userSettingService.GetAllWithRef(userId);
            var senderIdList = senderIdService.GetActiveSenderIdList(userId, 2)
                .Select(s => new SmsSenderIdViewModel
                {
                    SenderUserId = s.SenderUserId,
                    SenderId = s.SenderId,
                    Peid = s.EntityId // use this as PEID
                }).ToList();
            List<Dictionary<string, string>> fileDataList = new List<Dictionary<string, string>>();
            string uploadedFileName = @"uploads\Number.xlsx\Number.xlsx";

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

            var model = new SmsFailOverDataViewModel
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

        [HttpGet]

        public virtual async Task<IActionResult> TemplateDataList(int page = 1, int? rows = null, string SenderId = "", string search = "")
        {
            var user = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(SenderId))
                searchKeyValue.Add("SenderId", SenderId);
            if (!string.IsNullOrEmpty(search))
                searchKeyValue.Add("SearchItem", search);//For DLTTemplateId, SenderId,TemplateName
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await usersTemplatesService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_TemplateGrid", result.Data);
            }
            return PartialView("_TemplateGrid", result.Data);
        }
        public IActionResult GetTemplateTable()
        {
            // Replace with actual database call if needed
            var templates = new List<string>
         {
              "Promotional Alert",
              "Transactional Message",
              "OTP Verification"
          };

            return PartialView("_TemplateTable", templates);
        }
        [HttpGet]
        public async Task<IActionResult> GetTemplatesBySenderId(string senderId)
        {
            var templates = await usersTemplatesService.GetTemplatesBySenderText(senderId);

            var templateList = templates.Select(t => new
            {
                //dltTemplateId = t.DLTTemplateId?.ToString() ?? "",
                //templateText = t.TemplateText 
                dltTemplateId = t.DLTTemplateId?.ToString() ?? "",
                templateText = t.TemplateText,

            }).ToList();

            return Json(templateList);
        }

        private async Task<List<string>> GetBlacklistedNumbersAsync(List<string> numbers, int userId)
        {
            var blacklistedNumbers = new List<string>();

            foreach (var number in numbers.Distinct())
            {
                if (await blacklistnumbersService.BlackListNumberExistByUserId(number, userId))
                {
                    blacklistedNumbers.Add(number);
                }
            }

            // Save to TempData
            TempData["Number"] = JsonConvert.SerializeObject(blacklistedNumbers);

            // Save to Session
            HttpContext.Session.SetString("Number", JsonConvert.SerializeObject(blacklistedNumbers));

            return blacklistedNumbers;
        }

        //[HttpPost]
        //public async Task<IActionResult> SendMessage(SmsFailOverDataViewModel model)
        //{
        //    if (model == null)
        //    {
        //        return Json(new { success = false, message = "Invalid form submission." });
        //    }

        //    if (!model.IsOpenSenderId || model.SenderIds == null || !model.SenderIds.Any())
        //    {
        //        return Json(new { success = false, message = "Sender ID(s) required." });
        //    }

        //    if (model.TemlateData == null || !model.TemlateData.Any())
        //    {
        //        return Json(new { success = false, message = "At least one template is required." });
        //    }

        //    if (model.ExcelFileData == null || !model.ExcelFileData.Any())
        //    {
        //        return Json(new { success = false, message = "Excel data is missing." });
        //    }

        //    if (model.PreferredColumns == null || !model.PreferredColumns.Any())
        //    {
        //        return Json(new { success = false, message = "Preferred column mapping is required." });
        //    }

        //    var allNumbersCombined = model.ExcelFileData
        //        .SelectMany(row => model.PreferredColumns.Select(col => row.ContainsKey(col) ? row[col] : null))
        //        .Where(number => !string.IsNullOrWhiteSpace(number))
        //        .Select(number => number.Trim())
        //        .ToList();

        //    if (!allNumbersCombined.Any())
        //    {
        //        return Json(new { success = false, message = "No valid numbers found in file." });
        //    }

        //    var duplicateNumberCount = allNumbersCombined.Count - allNumbersCombined.Distinct().Count();
        //    string originalFileName = HttpContext.Session.GetString("OriginalFileName");

        //    var currentUser = workContext.CurrentUser;
        //    int userId = currentUser.UserId;

        //    var blacklistedNumbers = await GetBlacklistedNumbersAsync(allNumbersCombined, userId);
        //    var selectedTemplate = model.TemlateData.FirstOrDefault();

        //    if (selectedTemplate == null)
        //    {
        //        return Json(new { success = false, message = "Template not found." });
        //    }

        //    var componentData = selectedTemplate.TemplateText;
        //    var validNumbers = allNumbersCombined.Except(blacklistedNumbers).Distinct().ToList();

        //    // Safe trimming for SenderId string
        //    string senderId = model.SenderIds.FirstOrDefault()?.ToString()?.Trim();
        //    string dltSenderId = "";
        //    if (!string.IsNullOrEmpty(senderId))
        //    {
        //        try
        //        {
        //            dltSenderId = senderId.Contains('-') ? senderId.Split('-')[1] : "";
        //        }
        //        catch
        //        {
        //            dltSenderId = "";
        //        }
        //    }

        //    DateTime? scheduleDate = null;
        //    if (model.IsScheduleSms)
        //    {
        //        if (!DateTime.TryParse($"{model.ScheduleDate} {model.ScheduleTime}", out DateTime parsedSchedule))
        //        {
        //            return Json(new { success = false, message = "Invalid schedule date or time." });
        //        }
        //        scheduleDate = parsedSchedule;
        //    }

        //    var numberMessages = validNumbers.Select(number => new NumberAndMessage
        //    {
        //        Number = number,
        //        Message = componentData,
        //        SmsFormat = model.Language == "en" ? EnumTemplateType.Normal : EnumTemplateType.Unicode,
        //        FlashSms = model.IsFlashSms,
        //        DLTTemplateId = selectedTemplate.DLTTemplateId,
        //        TelemarketerId = ""
        //    }).ToList();

        //    var smsData = new SmsData
        //    {
        //        // CampaignName will default from class if not explicitly set
        //        RemoveBlackList = model.RemoveBlacklisted,
        //        Message = componentData,
        //        Interface = EnumInterfaceType.Web,
        //        SmsFormat = model.Language == "en" ? EnumTemplateType.Normal : EnumTemplateType.Unicode,
        //        NumberMessage = numberMessages,
        //        RouteId = model.RouteId,
        //        SenderId = senderId,
        //        DLTSenderId = dltSenderId,
        //        UserId = userId
        //    };

        //    if (scheduleDate.HasValue)
        //    {
        //        smsData.IsSchedule = true;
        //        smsData.ScheduleDateTime = scheduleDate.Value;
        //    }

        //    // Optionally save SMS (currently commented out)
        //    // var saveResult = await _smsService.SaveAsync(smsData);
        //    // if (!saveResult.Success)
        //    // {
        //    //     return Json(new { success = false, message = saveResult.Message });
        //    // }

        //    var result = new SaveCampaignModel
        //    {
        //        ShowModal = true,
        //        Campaigndata = new CampaignInfo
        //        {
        //            CampaignName = smsData.CampaignName,
        //            AgentID = currentUser.UserId.ToString(),
        //            TotalNumberCount = allNumbersCombined.Count,
        //            DuplicateNumberCount = duplicateNumberCount,
        //            BlacklistedCount = blacklistedNumbers.Count,
        //            OriginalFileName = originalFileName,
        //            TemplateName = selectedTemplate.TemplateName,
        //            ComponentData = componentData
        //        }
        //    };

        //    return Json(new { success = true, data = result });
        //}

        [HttpPost]
        public async Task<IActionResult> SendMessage(SmsMessageModel model)
        {
            var currentUser = workContext.CurrentUser;
            int userId = currentUser.UserId;

            if (!currentUser.IsOnline)
                return Json(new { success = false, message = "Account is inactive, please contact your administrator." });

            if (model == null)
                return Json(new { success = false, message = "Invalid form submission." });

            #region SenderId Validation

            if (string.IsNullOrWhiteSpace(model.SenderId) || model.SenderId.Length < 4 || model.SenderId.Length > 6)
                return Json(new { success = false, message = "SenderId must be between 4 and 6 characters." });

            var senderIdList = await senderIdService.GetSenderIdByUserIdAndSenderId(userId, model.SenderId);
            if (senderIdList == null || !senderIdList.Any())
                return Json(new { success = false, message = "Sender ID not found for the current user." });

            var userSettings = await smsUserSettingsService.GetByIdAsync(userId);
            var allowedSenderIds = new[] { ConfigurationProperties.DefaultSenderId, "WEBSMS", "UPDATE" };
            var userSenderIds = senderIdList.Select(s => s.SenderId.ToUpper()).ToList();

            if (userSettings?.OpenSenderIdUser == false &&
                !allowedSenderIds.Contains(model.SenderId.ToUpper()) &&
                !userSenderIds.Contains(model.SenderId.ToUpper()))
            {
                return Json(new { success = false, message = $"Invalid SenderId: {model.SenderId}" });
            }

            var senderDetails = senderIdList.First();
            string entityId = senderDetails.EntityId;

            #endregion

            #region Basic Validations

            if (model.Channel <= 0)
                return Json(new { success = false, message = "Channel is required and must be greater than 0." });

            if (model.Route <= 0)
                return Json(new { success = false, message = "Route is required and must be greater than 0." });

            var routing = await routingService.GetByIdAsync(model.Route);
            string routeName = routing?.RouteName ?? "Unknown";

            if (string.IsNullOrWhiteSpace(model.CampaignName))
                return Json(new { success = false, message = "Campaign Name is required." });

            if (string.IsNullOrWhiteSpace(model.DltTemplateId))
                return Json(new { success = false, message = "DLT Template ID is required." });

            if (string.IsNullOrWhiteSpace(model.MessageText))
                return Json(new { success = false, message = "Message Text is required." });

            if (string.IsNullOrWhiteSpace(model.Language))
                return Json(new { success = false, message = "Language is required." });

            #endregion

            #region Get Numbers From Session & Manual Input

            List<string> excelNumbers = new();
            var excelSessionData = HttpContext.Session.GetString("ExcelNumbers");
            if (!string.IsNullOrEmpty(excelSessionData))
                excelNumbers = JsonConvert.DeserializeObject<List<string>>(excelSessionData);

            var manualNumbers = model.Numbers?
                .Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(n => n.Trim())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .ToList() ?? new List<string>();

            var allNumbers = excelNumbers.Concat(manualNumbers).Distinct().ToList();

            if (!allNumbers.Any())
                return Json(new { success = false, message = "No valid numbers provided." });

            #endregion

            #region Blacklist Validation

            var blacklistedNumbers = await GetBlacklistedNumbersAsync(allNumbers, userId);
            if (blacklistedNumbers.Any())
            {
                return Json(new
                {
                    success = false,
                    message = $"Found {blacklistedNumbers.Count} blacklisted number(s).",
                    blacklisted = blacklistedNumbers
                });
            }

            #endregion

            #region Schedule SMS

            DateTime? scheduleDate = null;
            if (model.IsScheduleSms)
            {
                if (!DateTime.TryParse($"{model.ScheduleDate} {model.ScheduleTime}", out DateTime parsedDateTime))
                    return Json(new { success = false, message = "Invalid schedule date or time." });

                scheduleDate = parsedDateTime;
            }

            #endregion

            #region Format Number-Message Pairs

            string messageText = model.MessageText;
            var messageFormat = model.Language == "en" ? EnumTemplateType.Normal : EnumTemplateType.Unicode;

            var numberMessages = allNumbers.Select(n => new NumberAndMessage
            {
                Number = n,
                Message = messageText,
                SmsFormat = messageFormat,
                FlashSms = model.FlashSms,
                DLTTemplateId = model.DltTemplateId,
                TelemarketerId = ""
            }).ToList();

            #endregion

            #region Template Validation

            if (!userSettings.OpenTemplateUser)
            {
                var dltEngine = new DltTemplateEngine(_connectionString);
                if (!dltEngine.IsValidTemplate(
                    userId, model.SenderId, messageText, (int)model.Channel, model.DltTemplateId,
                    out string scrubbedDltTemplateId, out int templateRouteId, out int templateGatewayId,
                    out List<string> approvedSenderList))
                {
                    return Json(new { success = false, message = "Invalid template text." });
                }

                var excludedRoutes = new HashSet<int> { 58, 47, 35, 60, 61, 17, 34, 63, 1, 51, 52, 55 };
                if (!excludedRoutes.Contains(model.Route))
                {
                    if (templateRouteId > 0) model.Route = templateRouteId;
                    if (templateGatewayId > 0) model.GatewayId = templateGatewayId;
                }

                numberMessages.ForEach(m => m.DLTTemplateId ??= scrubbedDltTemplateId);
            }

            #endregion

            #region Spam Validation 

            var channel = EnumChannelType1.Transactional;
            if (userSettings.SpamValidation == true &&
                model.UserId != 28237 && model.UserId != 36925 &&
                routing.RouteId != 35 && routing.RouteId != 61 && routing.RouteId != 17 && routing.RouteId != 55 &&
                channel == EnumChannelType1.Transactional &&
                model.UserId != 486 && model.UserId != 42371)
            {
                bool isSpam = false;
                string spamKeywords = "";

                string messageTemplate = numberMessages.First().Message;
                isSpam = IsSpam(messageTemplate, (EnumChannelType)channel, out spamKeywords);

                if (isSpam)
                {
                    using var whiteListRepo = new WhiteListedContentRepository();
                    bool isWhitelisted = whiteListRepo.IsWhiteListedText(model.UserId, messageTemplate);

                    if (!isWhitelisted)
                    {
                        // You can return a warning message or log here
                    }
                }
            }

            #endregion

            #region Prepare SmsData

            var smsData = new SmsData
            {
                RemoveBlackList = model.RemoveBlackList,
                Message = messageText,
                Interface = EnumInterfaceType.Web,
                SmsFormat = messageFormat,
                NumberMessage = numberMessages,
                RouteId = model.Route,
                SenderId = model.SenderId,
                DLTSenderId = model.SenderId,
                UserId = userId,
                IsSchedule = model.IsScheduleSms,
                ScheduleDateTime = scheduleDate ?? DateTime.MinValue
            };

            // Call SMS queue/push logic here

            #endregion

            #region Response

            var result = new
            {
                SenderId = model.SenderId,
                RouteName = routeName,
                Channel = Enum.GetName(typeof(SmsSenderIdType), model.Channel) ?? "Unknown",
                CampaignName = model.CampaignName,
                DltTemplateId = model.DltTemplateId,
                Numbers = allNumbers,
                TotalNumbers = allNumbers.Count,
                MessageText = messageText,
                EntityId = entityId,
                Language = LanguageMap.TryGetValue(model.Language, out var lang) ? lang : "UNKNOWN",
                IsScheduled = model.IsScheduleSms,
                ScheduleDateTime = scheduleDate
            };

            return Json(new { success = true, data = result });

            #endregion
        }




        [HttpPost]
        public void TinyUrlConverting(int isTinyUrl,string textMessage)
        {
            
        }
    }
}