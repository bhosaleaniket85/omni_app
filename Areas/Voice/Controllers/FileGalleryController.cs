using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using System.Text.RegularExpressions;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class FileGalleryController(IResourceFilesService resourceFilesService, IWorkContext workContext, IVoiceUserSettingService voiceUserSettingService, IAsteriskServerService asteriskServerService, IWebHostEnvironment webHostEnvironment, IUsersService usersService,IEmailNotificationSendingService emailNotificationSendingService) : BaseController
    {
        private readonly IWebHostEnvironment _hostingEnvironment;

        #region Private method
        private string StorageRoot
        {
            get { return Path.Combine(webHostEnvironment.WebRootPath, "TempSoundFiles"); }
        }
        #endregion

        /// <summary>
        /// Author :  Mayuri
        /// File Gallery is for Uploading Voice files/SoundFiles.
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
           await BindUsers();

            //var userNames = await usersService.GetUserNamesAsync();
            //ViewBag.UserNames = userNames;
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from SoundFileResource Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="soundFileName"></param>
        /// <param name="userName">filter </param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return SoundFiles List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> FileGalleryList(string soundFileName = "", string userName = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            var user = workContext.CurrentUser;

            if (!string.IsNullOrEmpty(soundFileName))
                searchKeyValue.Add("SoundFileName", soundFileName);
            if (!string.IsNullOrEmpty(userName))
                searchKeyValue.Add("UserName", userName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "SoundFileResourcesId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };

            string where = "";

            if ((EnumUserRoles)user.RoleId == EnumUserRoles.Admin)
            {
                where = "UserId != 0";
            }
            else if (((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller) || ((EnumUserRoles)user.RoleId == EnumUserRoles.User))
            {
                IEnumerable<int> userIds = await usersService.GetUserIdsByParentId(user.UserId);
                string userIdsString = string.Join(", ", userIds); // Convert to comma-separated string
                where = $"UserId IN ({userIdsString})";
            }
            else
            {
                where = $"UserId = {user.UserId}";   // for agent
            }
            DataSourceResult result = await resourceFilesService.GetListForGrid(request, where);

            //DataSourceResult result = await resourceFilesService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Mayuri
        /// Upload SoundFiles in SoundFileResource Table
        /// </summary>
        /// <param name="uploadfile"></param>
        /// <param name="userId"></param>
        /// <returns>SuccessNotification/ErrorNotification</returns>
        [HttpPost]
        public async Task<IActionResult> UploadFile(IFormFile uploadfile, int userId)
        {
            string message = "#Error File upload failed!";

            if (uploadfile != null)
            {
                try
                {
                    var user = await usersService.GetUserByUserIdAsync(userId); // Get the user object by UserId
                    if (user == null)
                    {
                        return Json(new { success = false, message = "User not found!" });
                    }

                    decimal sizeInKb = Math.Round(((decimal)uploadfile.Length / (decimal)1024), 2);
                    string nameOfFile = Path.GetFileNameWithoutExtension(uploadfile.FileName);

                    if (ValidateFile(uploadfile, nameOfFile, sizeInKb, out message))
                    {
                        //string folderPath = @"/var/www/omniapp/wwwroot/TempSoundFiles/" + user.UserName;
                        string pathForSaving = Path.Combine(StorageRoot, user.UserName); // Use UserName from the user object
                        var fileExtension = Path.GetExtension(uploadfile.FileName);

                        string FileName = $"{userId}_{nameOfFile}_{Guid.NewGuid()}{fileExtension}";

                        if (!Directory.Exists(pathForSaving))
                        {
                            Directory.CreateDirectory(pathForSaving);
                        }
                        var localPath = Path.Combine("wwwroot", "TempSoundFiles", user.UserName, FileName); 

                        var filePath = Path.Combine(pathForSaving, FileName);
                        using (var stream = new FileStream(localPath, FileMode.Create))
                        {
                            await uploadfile.CopyToAsync(stream);
                        }

                        if (!await resourceFilesService.IsSoundFileExistsAsync(uploadfile.FileName))
                        {
                            int audioDuration = SoundInfo.AudioDuration(filePath);
                            var voiceUserSettings = await voiceUserSettingService.GetByIdAsync(userId);
                            bool isFileApproval = voiceUserSettings?.IsFileApprovalRights ?? false;

                            var objSoundFileResource = new SoundFileResource
                            {
                                AliasName = FileName,
                                UserId = userId,
                                SoundFileName = uploadfile.FileName,
                                UploadDateTime = DateTime.Now,
                                TotalSeconds = audioDuration,
                                Status = isFileApproval ? (int)EnumFileStatus.Approve : (int)EnumFileStatus.Pending,
                            };

                            message = await asteriskServerService.UploadSoundFile(localPath,user.UserName);
                            if (message.StartsWith("Success"))
                            {
                                await resourceFilesService.AddAsync(objSoundFileResource);
                                _ = Task.Run(async () =>
                                {
                                    await emailNotificationSendingService.SendTemplateCreatedNotificationEmailAsync(objSoundFileResource.UserId, objSoundFileResource.SoundFileName, "Voice File");
                                });
                                return Json(new { success = true, message = "File Uploaded Successfully." });
                            }
                            else
                            {
                                return Json(new { success = false, message = message });
                            }
                        }
                        else
                        {
                            return Json(new { success = false, message = "SoundFile already exists!" });
                        }
                    }
                    else
                    {
                        return Json(new { success = false, message = message });
                    }
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "Error: " + ex.Message });
                }
            }
            else
            {
                await BindUsers();
                return Json(new { success = false, message = "Please select a valid file!" });
            }
        }

        /// <summary>
        /// Delete SoundFile By SoundFileResourcesId from SoundFileResource Table
        /// </summary>
        /// <param name="soundFileResourcesId"></param>
        /// <param name="uploadfile"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> DeleteSoundFile(int soundFileResourcesId, IFormFile uploadfile)
        {
            string message = string.Empty;
            string userName = workContext.CurrentUser.UserName;

            try
            {
                var file = await resourceFilesService.GetByIdAsync(soundFileResourcesId);
                if (file == null)
                {
                    return Json(new { success = false, message = "File not found in DB." });
                }

                string fileName = file.AliasName; 
                string localPath = Path.Combine(StorageRoot, userName, fileName);

                if (System.IO.File.Exists(localPath))
                {
                    System.IO.File.Delete(localPath);
                }

                message = await asteriskServerService.DeleteFromServer(userName, fileName);

                var result = await resourceFilesService.DeleteAsync(soundFileResourcesId);
                if (result != 0)
                {
                    return Json(new { success = true, message = "File Deleted Successfully from local, remote and DB!" });
                }
                else
                {
                    return Json(new { success = false, message = "Error# File deleted from server, but DB record not deleted!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });

            }
        }

        #region private method
        /// <summary>
        /// This Method Validate File Control
        /// </summary>
        /// <param name="uploadfile"></param>
        /// <param name="nameOfFile"></param>
        /// <param name="sizeInKb"></param>
        /// <param name="message"></param>
        /// <returns></returns>
        private bool ValidateFile(IFormFile uploadfile, string nameOfFile, decimal sizeInKb, out string message)
        {
            message = "";
            bool isValidate = true;

            if (uploadfile == null || uploadfile.Length == 0)
            {
                message = "Please Upload File!";
                return false;
            }
            if (!(uploadfile.FileName.EndsWith(".wav") || uploadfile.FileName.EndsWith(".WAV")))    /*|| uploadfile.FileName.EndsWith(".mp3")*/
            {
                message = "This file format is not supported only wav files allowed";
                return false;
            }
            if (!string.IsNullOrEmpty(nameOfFile))
            {
                var regexItem = new Regex("^[a-zA-Z0-9 ]*$");
                if (!regexItem.IsMatch(nameOfFile))
                {
                    message = "File name is not supported, Special characters are not allowed in filename.";
                    return false;
                }
            }
            if (sizeInKb < 10 || sizeInKb > 20024)
            {
                message = "File must be of less than 20Mb and greater than 10Kb !!";
                return false;
            }
            else
            {
                return isValidate;
            }
        }
        private async Task BindUsers()
        {
            var user = workContext.CurrentUser;
            var usersList = await usersService.GetUsersList(user.UserId, user.RoleId);
            ViewBag.UsersList = new SelectList(usersList, "UserId", "UserName");
        }
        #endregion validation control
    }
}
