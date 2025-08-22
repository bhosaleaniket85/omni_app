using System.Text.RegularExpressions;
using MailChimp.Net.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.EmailTemplateModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.RCSModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Areas.Admin.Controllers;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using RazorLight;
using Wangkanai.Extensions;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Authorize]
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class RCSTemplateController(IRCSTemplateService rcsTemplateService, IWorkContext workContext, IWebHostEnvironment WebHostEnvironment, INLogService nLogService, IUsersService usersService, IEmailNotificationSendingService emailSendingService) : BaseController
    {

        /// <summary>
        /// Author :  Kinjal
        /// </summary>
        /// <returns></returns>

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return View();
        }

        #region GridData
        public virtual async Task<IActionResult> TemplateList(string TemplateName = "", string TemplateText = "", string TemplateStatus = "", string TemplateType = "", string ModifyDate = "", int page = 1, int? rows = null)
        {
            var userId = workContext.CurrentUser.UserId;

            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(TemplateName))
                searchKeyValue.Add("TemplateName", TemplateName);
            if (!string.IsNullOrEmpty(TemplateStatus))
                searchKeyValue.Add("TemplateStatus", TemplateStatus);
            if (!string.IsNullOrEmpty(TemplateType))
                searchKeyValue.Add("TemplateType", TemplateType);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await rcsTemplateService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }
        #endregion

        #region User Wise GridData
        [Authorize(Roles = RoleNames.AdminAndReseller)]
        public ActionResult UserTempIndex()
        {
            return View();
        }
      
        [Authorize(Roles = RoleNames.AdminAndReseller)]
        [HttpGet]
        public virtual async Task<IActionResult> AllUserTemlateList(string TemplateName = "", string UserName = "", string TemplateText = "", string TemplateStatus = "", string TemplateType = "", int page = 1, int? rows = null)
        {
            var currentUser = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(TemplateName))
                searchKeyValue.Add("TemplateName", TemplateName);
            if (!string.IsNullOrEmpty(TemplateStatus))
                searchKeyValue.Add("TemplateStatus", TemplateStatus);
            if (!string.IsNullOrEmpty(TemplateType))
                searchKeyValue.Add("TemplateType", TemplateType);
            if (!string.IsNullOrEmpty(UserName))
            {
                int? filterUserId = await usersService.GetOnlyUserIdByUserNameAsync(UserName);

                if (filterUserId.HasValue)
                {
                    searchKeyValue.Add("UserName", filterUserId.ToString());
                }
            }

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Admin)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });//admin
            }
            else if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Reseller)
            {
                var subUsers = await usersService.GetParentAllChildUserIdsAsync(workContext.CurrentUser.UserId);
                if (subUsers != null && subUsers.Any())
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.In, Column = "UserId", ColumnValue = string.Join(",", subUsers) });
                }
                else
                {
                    // Add no records are shown
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = -1 });
                }

            }
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await rcsTemplateService.GetAllListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_UserIndexGrid", result.Data);
            }
            return PartialView("_UserIndexGrid", result.Data);
        }

        #endregion

        [HttpGet]
        public async Task<JsonResult> CheckNameExists(string name)
        {
            bool exists = false;

            // Get the current user ID
            int userId = workContext.CurrentUser.UserId; // Assuming workContext is available and provides the current user.

            var templates = await rcsTemplateService.GetAllAsync();

            if (templates != null)
            {
                exists = templates.Any(t => t.UserId == userId && // Add this condition to filter by UserId
                                            t.TemplateName != null &&
                                            t.TemplateName.Equals(name, StringComparison.OrdinalIgnoreCase));
            }

            return Json(new { exists });
        }

        [HttpGet]
        public async Task<IActionResult> AddEditTemplate(int? rcsTemplateId)
        {
            RCSTemplateModel model = new RCSTemplateModel();

            if (workContext != null && workContext.CurrentUser != null)
            {
                string username = workContext.CurrentUser.UserName;
                int userId = workContext.CurrentUser.UserId;

                // Assign user info to model
                model.Username = username;
                model.UserId = userId;

                // Fetch Agent Info
                var agents = await rcsTemplateService.GetAgentsByUserIdAsync(userId); // Get list of agents

                if (agents != null && agents.Any())
                {
                    ViewBag.Agents = agents; // Pass the agent list to the view
                }
                else
                {
                    ViewBag.Agents = new List<(int RCSAgentId, string AgentName)>(); // Empty list if no agents
                }
            }

            if (rcsTemplateId.HasValue)
            {
                model = await rcsTemplateService.GetTemplateByIdAsync(rcsTemplateId);
                if (model == null)
                {
                    TempData["ErrorMessage"] = "Template not found.";
                    return RedirectToAction("Index");
                }
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult GetCurrentUserInfo()
        {
            var currentUser = workContext.CurrentUser; // Get current user

            if (currentUser == null || string.IsNullOrEmpty(currentUser.UserName))
            {
                return BadRequest(new { message = "User not found." });
            }

            return Ok(new
            {
                userId = currentUser.UserId,  // Include UserId
                username = currentUser.UserName
            });
        }

        //[RequestSizeLimit(152428800)] // 150MB
        //[HttpPost]
        //public IActionResult UploadMedia(IFormFile mediaFile, IFormFile thumbnailFile, string fileType, string username, string originalFileName, [FromServices] IHttpContextAccessor httpContextAccessor)
        //{
        //    try
        //    {
        //        string fileExtension = Path.GetExtension(originalFileName).ToLower();
        //        string folderName = fileType == "image" ? "Images" : fileType == "video" ? "Videos" : null;

        //        if (folderName == null)
        //        {
        //            return BadRequest("Invalid file type.");
        //        }

        //        string mediaUrl = "";
        //        string domainUrl = $"{httpContextAccessor.HttpContext.Request.Scheme}://{httpContextAccessor.HttpContext.Request.Host}";

        //        string relativePath = Path.Combine("RCSMediaLib", "Template", folderName, username);
        //        string userDirectory = Path.Combine(WebHostEnvironment.WebRootPath, relativePath);
        //        if (!Directory.Exists(userDirectory))
        //        {
        //            Directory.CreateDirectory(userDirectory);
        //        }

        //        // Sanitize original name (remove special characters)
        //        string baseFileName = Path.GetFileNameWithoutExtension(originalFileName);
        //        string sanitizedOriginalName = Regex.Replace(baseFileName, @"[^a-zA-Z0-9_-]", "");

        //        if (fileType == "image")
        //        {
        //            string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 5);
        //            string newFileName = $"{username}_{sanitizedOriginalName}_{uniqueId}{fileExtension}";
        //            string filePath = Path.Combine(userDirectory, newFileName);

        //            mediaUrl = $"{domainUrl}/{relativePath.Replace("\\", "/")}/{newFileName}";

        //            using (var stream = new FileStream(filePath, FileMode.Create))
        //            {
        //                mediaFile.CopyTo(stream);
        //            }

        //            return Ok(new { success = true, fileType, mediaUrl });
        //        }
        //        else if (fileType == "video")
        //        {
        //            string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 5);
        //            string videoFileName = $"{username}_{sanitizedOriginalName}_{uniqueId}{fileExtension}";
        //            string videoPath = Path.Combine(userDirectory, videoFileName);

        //            mediaUrl = $"{domainUrl}/{relativePath.Replace("\\", "/")}/{videoFileName}";

        //            using (var stream = new FileStream(videoPath, FileMode.Create))
        //            {
        //                mediaFile.CopyTo(stream);
        //            }

        //            string thumbnailUrl = null;
        //            if (thumbnailFile != null)
        //            {
        //                string thumbExtension = Path.GetExtension(thumbnailFile.FileName).ToLower();
        //                string thumbnailFileName = $"{username}_{sanitizedOriginalName}_thumbnail_{uniqueId}{thumbExtension}";
        //                string thumbnailPath = Path.Combine(userDirectory, thumbnailFileName);

        //                thumbnailUrl = $"{domainUrl}/{relativePath.Replace("\\", "/")}/{thumbnailFileName}";

        //                using (var thumbStream = new FileStream(thumbnailPath, FileMode.Create))
        //                {
        //                    thumbnailFile.CopyTo(thumbStream);
        //                }
        //            }

        //            return Ok(new { success = true, fileType, mediaUrl, thumbnailUrl });
        //        }

        //        return BadRequest("Invalid file processing.");
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, $"Internal server error: {ex.Message}\n{ex.StackTrace}");
        //    }
        //}

        [RequestSizeLimit(152428800)] // 150MB
        [HttpPost]
        public IActionResult UploadMedia(IFormFile mediaFile, IFormFile thumbnailFile, string fileType, string username, string originalFileName, [FromServices] IHttpContextAccessor httpContextAccessor)
        {
            try
            {
                string fileExtension = Path.GetExtension(originalFileName).ToLower();
                string folderName = fileType == "image" ? "Images" : fileType == "video" ? "Videos" : null;

                if (folderName == null)
                {
                    return BadRequest("Invalid file type.");
                }

                string mediaUrl = "";
                string domainUrl = $"{httpContextAccessor.HttpContext.Request.Scheme}://{httpContextAccessor.HttpContext.Request.Host}";

                string relativePath = Path.Combine("RCSMediaLib", "Template", folderName, username);
                string userDirectory = Path.Combine(WebHostEnvironment.WebRootPath, relativePath);
                if (!Directory.Exists(userDirectory))
                {
                    Directory.CreateDirectory(userDirectory);
                }

                // Sanitize base name from original file
                string baseFileName = Path.GetFileNameWithoutExtension(originalFileName);
                string sanitizedOriginalName = Regex.Replace(baseFileName, @"[^a-zA-Z0-9_-]", "");

                if (fileType == "image")
                {
                    string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 5);
                    string newFileName = $"{username}_{sanitizedOriginalName}_{uniqueId}{fileExtension}";
                    string filePath = Path.Combine(userDirectory, newFileName);

                    mediaUrl = $"{domainUrl}/{relativePath.Replace("\\", "/")}/{newFileName}";

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        mediaFile.CopyTo(stream);
                    }

                    return Ok(new { success = true, fileType, mediaUrl });
                }
                else if (fileType == "video")
                {
                    string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 5);

                    // Sanitize video filename
                    string videoFileName = $"{username}_{sanitizedOriginalName}_{uniqueId}{fileExtension}";
                    string videoPath = Path.Combine(userDirectory, videoFileName);

                    mediaUrl = $"{domainUrl}/{relativePath.Replace("\\", "/")}/{videoFileName}";

                    using (var stream = new FileStream(videoPath, FileMode.Create))
                    {
                        mediaFile.CopyTo(stream);
                    }

                    string thumbnailUrl = null;
                    if (thumbnailFile != null)
                    {
                        // Sanitize thumbnail filename
                        string thumbExtension = Path.GetExtension(thumbnailFile.FileName).ToLower();
                        string thumbBaseName = Path.GetFileNameWithoutExtension(thumbnailFile.FileName);
                        string sanitizedThumbName = Regex.Replace(thumbBaseName, @"[^a-zA-Z0-9_-]", "");

                        string thumbnailFileName = $"{username}_{sanitizedThumbName}_thumbnail_{uniqueId}{thumbExtension}";
                        string thumbnailPath = Path.Combine(userDirectory, thumbnailFileName);

                        thumbnailUrl = $"{domainUrl}/{relativePath.Replace("\\", "/")}/{thumbnailFileName}";

                        using (var thumbStream = new FileStream(thumbnailPath, FileMode.Create))
                        {
                            thumbnailFile.CopyTo(thumbStream);
                        }
                    }

                    return Ok(new { success = true, fileType, mediaUrl, thumbnailUrl });
                }

                return BadRequest("Invalid file processing.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}\n{ex.StackTrace}");
            }
        }



        //[RequestSizeLimit(152428800)] // 150MB
        //[HttpPost]
        //public IActionResult UploadMedia(IFormFile mediaFile, IFormFile thumbnailFile, string fileType, string username, string originalFileName, [FromServices] IHttpContextAccessor httpContextAccessor)
        //{

        //    try
        //    {
        //        string fileExtension = Path.GetExtension(originalFileName).ToLower();
        //        string folderName = fileType == "image" ? "Images" : fileType == "video" ? "Videos" : null;

        //        if (folderName == null)
        //        {
        //            return BadRequest("Invalid file type.");
        //        }
        //        string mediaUrl = "";
        //        // Get the domain part including scheme, host, and port
        //        string domainUrl = $"{httpContextAccessor.HttpContext.Request.Scheme}://{httpContextAccessor.HttpContext.Request.Host}";

        //        // Set the physical path for storing files
        //        string relativePath = Path.Combine("RCSMediaLib", "Template", folderName, username);
        //        string userDirectory = Path.Combine(WebHostEnvironment.WebRootPath, relativePath);
        //        if (!Directory.Exists(userDirectory))
        //        {
        //            Directory.CreateDirectory(userDirectory);
        //        }

        //        if (fileType == "image")
        //        {
        //            string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 5);
        //            string sanitizedOriginalName = Path.GetFileNameWithoutExtension(originalFileName).Replace(" ", "_");
        //            string newFileName = $"{username}_{sanitizedOriginalName}_{uniqueId}{fileExtension}";
        //            string fileUrl = Path.Combine(userDirectory, newFileName);

        //            // Create URL using domain part + relative path
        //            mediaUrl = $"{domainUrl}/{relativePath.Replace("\\", "/")}/{newFileName}";

        //            using (var stream = new FileStream(fileUrl, FileMode.Create))
        //            {
        //                mediaFile.CopyTo(stream);
        //            }

        //            return Ok(new { success = true, fileType, mediaUrl });
        //        }
        //        else if (fileType == "video")
        //        {
        //            string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 5);
        //            string sanitizedOriginalName = Path.GetFileNameWithoutExtension(originalFileName).Replace(" ", "_");
        //            string videoFileName = $"{username}_{sanitizedOriginalName}_{uniqueId}{fileExtension}";
        //            string videoPath = Path.Combine(userDirectory, videoFileName);

        //            // Create URL using domain part + relative path
        //            mediaUrl = $"{domainUrl}/{relativePath.Replace("\\", "/")}/{videoFileName}";

        //            using (var stream = new FileStream(videoPath, FileMode.Create))
        //            {
        //                mediaFile.CopyTo(stream);
        //            }

        //            string thumbnailUrl = null;
        //            if (thumbnailFile != null)
        //            {
        //                string thumbExtension = Path.GetExtension(thumbnailFile.FileName).ToLower();
        //                string thumbnailFileName = $"{username}_{sanitizedOriginalName}_thumbnail_{uniqueId}{thumbExtension}";
        //                string thumbnailPath = Path.Combine(userDirectory, thumbnailFileName);

        //                // Create thumbnail URL using domain part + relative path
        //                thumbnailUrl = $"{domainUrl}/{relativePath.Replace("\\", "/")}/{thumbnailFileName}";

        //                using (var thumbStream = new FileStream(thumbnailPath, FileMode.Create))
        //                {
        //                    thumbnailFile.CopyTo(thumbStream);
        //                }
        //            }

        //            return Ok(new { success = true, fileType, mediaUrl, thumbnailUrl });
        //        }

        //        return BadRequest("Invalid file processing.");
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, $"Internal server error: {ex.Message}\n{ex.StackTrace}");
        //    }
        //}


        [RequestSizeLimit(152428800)] // 150MB
        [HttpPost]
        public async Task<IActionResult> UploadMediaList([FromForm] List<IFormFile> mediaFiles, [FromForm] List<IFormFile> videoFiles, [FromForm] string cardImages, [FromForm] string username, [FromServices] IHttpContextAccessor httpContextAccessor)
        {
            if (((mediaFiles == null || mediaFiles.Count == 0) && (videoFiles == null || videoFiles.Count == 0)) || string.IsNullOrEmpty(cardImages))
            {
                return BadRequest("Missing media files or metadata.");
            }

            string domainUrl = $"{httpContextAccessor.HttpContext.Request.Scheme}://{httpContextAccessor.HttpContext.Request.Host}";

            List<dynamic> cardImageList;
            try
            {
                cardImageList = JsonConvert.DeserializeObject<List<dynamic>>(cardImages);
            }
            catch (Exception ex)
            {
                return BadRequest($"Invalid cardImage data: {ex.Message}");
            }

            if (cardImageList == null || cardImageList.Count == 0)
            {
                return BadRequest("No valid card metadata received.");
            }

            var resultList = new List<object>();
            var processedFileNames = new HashSet<string>();

            foreach (var card in cardImageList)
            {
                int cardId = (int)card.cardId;
                bool cardProcessed = false;

                // IMAGE
                if (card.image != null)
                {
                    string imageName = (string)card.image.name;
                    var imageFile = mediaFiles.FirstOrDefault(f => f.FileName == imageName && !processedFileNames.Contains(f.FileName));

                    if (imageFile != null)
                    {
                        var mediaInfo = await SaveMediaFileAsync(imageFile, "image", username, domainUrl, cardId);
                        //string imageUrl = await SaveMediaFileAsync(imageFile, "image", username, domainUrl, cardId);
                        processedFileNames.Add(mediaInfo.fileName);

                        resultList.Add(new
                        {
                            cardId,
                            fileName = imageFile.FileName,
                            mediaUrl = mediaInfo.fileUrl,
                            mediaType = "image"
                        });
                        cardProcessed = true;
                    }
                }

                // VIDEO + THUMBNAIL
                string videoUrl = null, thumbnailUrl = null;
                string videoName = card.video?.name;
                string thumbName = card.thumbnail?.name;

                if (!string.IsNullOrEmpty(videoName))
                {
                    var videoFile = videoFiles.FirstOrDefault(f => f.FileName == videoName && !processedFileNames.Contains(f.FileName));
                    if (videoFile != null)
                    {
                        //videoUrl = await SaveMediaFileAsync(videoFile, "video", username, domainUrl, cardId);
                        var mediaInfo = await SaveMediaFileAsync(videoFile, "video", username, domainUrl, cardId);
                        videoUrl = mediaInfo.fileUrl;
                        processedFileNames.Add(mediaInfo.fileName);
                    }
                }

                if (!string.IsNullOrEmpty(thumbName))
                {
                    var thumbFile = videoFiles.FirstOrDefault(f => f.FileName == thumbName && !processedFileNames.Contains(f.FileName));
                    if (thumbFile != null)
                    {
                        var mediaInfo = await SaveMediaFileAsync(thumbFile, "image", username, domainUrl, cardId);
                        //thumbnailUrl = await SaveMediaFileAsync(thumbFile, "image", username, domainUrl, cardId);
                        thumbnailUrl = mediaInfo.fileUrl;
                        processedFileNames.Add(mediaInfo.fileName);
                    }
                }

                if (videoUrl != null || thumbnailUrl != null)
                {
                    resultList.Add(new
                    {
                        cardId,
                        video = new { fileName = videoName, mediaUrl = videoUrl, mediaType = "video" },
                        thumbnail = new { fileName = thumbName, mediaUrl = thumbnailUrl }
                    });
                    cardProcessed = true;
                }

                if (!cardProcessed)
                {
                    resultList.Add(new { cardId, message = "No media files found for this card." });
                }
            }

            return Ok(resultList);
        }
        //private async Task<(string fileUrl, string fileName)> SaveMediaFileAsync(IFormFile file, string fileType, string username, string domainUrl, int cardId)
        //{
        //    string fileExtension = Path.GetExtension(file.FileName).ToLower();
        //    string folderName = fileType == "image" ? "Images" : fileType == "video" ? "Videos" : "Others";

        //    string relativeFolder = Path.Combine("RCSMediaLib", "Template", folderName, username);
        //    string saveFolder = Path.Combine(WebHostEnvironment.WebRootPath, relativeFolder);

        //    if (!Directory.Exists(saveFolder))
        //    {
        //        Directory.CreateDirectory(saveFolder);
        //    }

        //    string originalName = Path.GetFileNameWithoutExtension(file.FileName).Replace(" ", "_");
        //    string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 5);

        //    // 👉 here: prefix Card{cardId}_ to filename
        //    string newFileName = $"Card{cardId}_{username}_{originalName}_{uniqueId}{fileExtension}";

        //    string fullPath = Path.Combine(saveFolder, newFileName);
        //    string fileUrl = $"{domainUrl}/{relativeFolder.Replace("\\", "/")}/{newFileName}";

        //    using (var stream = new FileStream(fullPath, FileMode.Create))
        //    {
        //        await file.CopyToAsync(stream);
        //    }

        //    return (fileUrl, newFileName);
        //}
        private async Task<(string fileUrl, string fileName)> SaveMediaFileAsync(IFormFile file, string fileType, string username, string domainUrl, int cardId)
        {
            string fileExtension = Path.GetExtension(file.FileName).ToLower();
            string folderName = fileType == "image" ? "Images" : fileType == "video" ? "Videos" : "Others";

            string relativeFolder = Path.Combine("RCSMediaLib", "Template", folderName, username);
            string saveFolder = Path.Combine(WebHostEnvironment.WebRootPath, relativeFolder);

            if (!Directory.Exists(saveFolder))
            {
                Directory.CreateDirectory(saveFolder);
            }

            // 🔹 Get original base name
            string originalName = Path.GetFileNameWithoutExtension(file.FileName);

            // 🔹 Sanitize the base name (remove invalid chars)
            string sanitizedName = Regex.Replace(originalName, @"[^a-zA-Z0-9_-]", "");

            string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 5);

            // 👉 Prefix Card{cardId}_ to filename with sanitized name
            string newFileName = $"Card{cardId}_{username}_{sanitizedName}_{uniqueId}{fileExtension}";

            string fullPath = Path.Combine(saveFolder, newFileName);
            string fileUrl = $"{domainUrl}/{relativeFolder.Replace("\\", "/")}/{newFileName}";

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return (fileUrl, newFileName);
        }



        [HttpPost]
        public async Task<IActionResult> SaveTemplate(RCSTemplateModel model)
        {
            if (model == null)
            {
                return Json(new { success = false, message = "Template data cannot be null." });
            }

            try
            {
                // Get current logged-in user
                string username = workContext.CurrentUser.UserName;
                int userId = workContext.CurrentUser.UserId;

                // Assign user info to model
                model.Username = username;
                model.UserId = userId;

                // Get result from SaveTemplateAsync
                var (isSuccess, message) = await rcsTemplateService.SaveTemplateAsync(model);

                // If saving fails, return success = false with the specific validation message
                if (!isSuccess)
                {
                    return Json(new { success = false, message });
                }
                _ = Task.Run(async () =>
                {
                    await emailSendingService.SendTemplateCreatedNotificationEmailAsync(model.UserId, model.TemplateName, "RCS Template");
                });
                return Json(new { success = true, message = "Template saved successfully!", RcsTemplateId = model.RCSTemplateId });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> DeleteSelected(string rcsTemplateId)
        {
            if (string.IsNullOrWhiteSpace(rcsTemplateId))
            {
                return Json(new { success = false, message = "Please select at least one Number to delete." });
            }

            try
            {
                // Parse comma-separated string to int[]
                int[] rcsTemplateIdArray = rcsTemplateId
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(n => int.TryParse(n, out int id) ? id : -1)
                    .Where(id => id != -1)
                    .ToArray();

                if (rcsTemplateIdArray.Length == 0)
                {
                    return Json(new { success = false, message = "Invalid number format." });
                }

                var results = await rcsTemplateService.DeleteMultipleAsync(rcsTemplateIdArray);

                if (results.All(result => result != 0))
                {
                    return Json(new { success = true, message = "Templates Deleted Successfully " });
                }
                else
                {
                    return Json(new { success = false, message = "Error occurred while deleting Templates !" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Unexpected error: {ex.Message}" });
            }
        }

        public async Task<IActionResult> MobilePreview(int? rcsTemplateId)
        {
            RCSTemplateModel model = new RCSTemplateModel();

            if (workContext != null && workContext.CurrentUser != null)
            {
                string username = workContext.CurrentUser.UserName;
                int userId = workContext.CurrentUser.UserId;

                // Assign user info to model
                model.Username = username;
                model.UserId = userId;

                // Fetch Agent Info
                var agents = await rcsTemplateService.GetAgentsByUserIdAsync(userId); // Get list of agents

                if (agents != null && agents.Any())
                {
                    ViewBag.Agents = agents; // Pass the agent list to the view
                }
                else
                {
                    ViewBag.Agents = new List<(int RCSAgentId, string AgentName)>(); // Empty list if no agents
                }
            }

            if (rcsTemplateId.HasValue)
            {
                model = await rcsTemplateService.GetTemplateByIdAsync(rcsTemplateId);
                if (model == null)
                {
                    TempData["ErrorMessage"] = "Template not found.";
                    return RedirectToAction("Index");
                }
            }
            return PartialView("_MobilePrivew", model);
        }

        [HttpPost]
        public async Task<IActionResult> ApproveTemplate(int rcsTemplateId)
        {
            if (rcsTemplateId <= 0)
                return Json(new { success = false, message = "RCSTemplateId not found." });

            if (await rcsTemplateService.ApproveStatus(rcsTemplateId) == true)
            {
                var rcsTemplate = await rcsTemplateService.GetByIdAsync(rcsTemplateId);
                nLogService.Info($"Approved RCSTemplateId {rcsTemplate.RCSTemplateId} for UserId {rcsTemplate.UserId}", typeof(RCSConfigurationController));

                await SendRCSTemplateStatusEmail(rcsTemplate, "Approved");

                return Json(new { success = true, message = "RCSTemplateId Successfully Approved !!" });
            }

            return Json(new { success = false, message = "RCSTemplateId is not in Pending status." });
        }

        //[HttpPost]
        //public async Task<IActionResult> RejectTemplate(int rcsTemplateId)
        //{
        //    if (rcsTemplateId <= 0)
        //        return Json(new { success = false, message = "RCSTemplateId not found." });

        //    if (await rcsTemplateService.RejectStatus(rcsTemplateId) == true)
        //    {
        //        var rcsTemplate = await rcsTemplateService.GetByIdAsync(rcsTemplateId);
        //        nLogService.Info($"Rejected RCSTemplateId {rcsTemplate.RCSTemplateId} for UserId {rcsTemplate.UserId}", typeof(RCSConfigurationController));

        //        await SendRCSTemplateStatusEmail(rcsTemplate, "Rejected");

        //        return Json(new { success = true, message = "RCSTemplateId Successfully Rejected !!" });
        //    }

        //    return Json(new { success = false, message = "RCSTemplateId is not in Pending or Approved status." });
        //}


        [HttpPost]
        public async Task<IActionResult> RejectTemplate(int rcsTemplateId, string remarks)
        {
            if (rcsTemplateId <= 0)
                return Json(new { success = false, message = "RCSTemplateId not found." });

            if (await rcsTemplateService.RejectStatus(rcsTemplateId))
            {
                // Load existing remarks
                var remarksDict = LoadRemarks();

                // Update / add new remark
                remarksDict[rcsTemplateId] = remarks;

                // Save back to file
                SaveRemarks(remarksDict);

                var rcsTemplate = await rcsTemplateService.GetByIdAsync(rcsTemplateId);

                nLogService.Info(
                    $"Rejected RCSTemplateId {rcsTemplate.RCSTemplateId} for UserId {rcsTemplate.UserId} with Remarks: {remarks}",
                    typeof(RCSConfigurationController)
                );

                await SendRCSTemplateStatusEmail(rcsTemplate, "Rejected");

                return Json(new { success = true, message = "RCSTemplateId Successfully Rejected !!", remarks = remarks });
            }

            return Json(new { success = false, message = "RCSTemplateId is not in Pending or Approved status." });
        }

        // File path (relative or absolute)
        private static readonly string RemarksFile = Path.Combine(AppContext.BaseDirectory, "RCSTemplateRemarks.json");

        // Load remarks from file
        private static Dictionary<int, string> LoadRemarks()
        {
            if (!System.IO.File.Exists(RemarksFile))
                return new Dictionary<int, string>();

            var json = System.IO.File.ReadAllText(RemarksFile);
            return JsonConvert.DeserializeObject<Dictionary<int, string>>(json) ?? new Dictionary<int, string>();
        }

        // Save remarks to file
        private static void SaveRemarks(Dictionary<int, string> remarks)
        {
            var json = JsonConvert.SerializeObject(remarks, Formatting.Indented);
            System.IO.File.WriteAllText(RemarksFile, json);
        }

        private async Task SendRCSTemplateStatusEmail(RCSTemplates template, string statusText)
        {
            _ = Task.Run(async () =>
            {
                await emailSendingService.SendTemplateApprovalStatusEmailAsync(template.UserId, template.TemplateName, "RCS Template", statusText);
            });
        }

    }

}

