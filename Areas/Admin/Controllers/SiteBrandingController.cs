using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Data;
using OmniApp.Services.RepoServices;
using OmniApp.Domain.UserModels;
using System.Net.Mail;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using SendGrid.Helpers.Mail;
using SendGrid;
using OmniApp.UI.Models;
using System.Drawing;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class SiteBrandingController(IUsersService usersService, IResellerService resellerService, IEmailSenderService emailSenderService, IMailchimpService mailchimpService, IWorkContext workContext, ISenderIdService senderIdService, IWebHostEnvironment webHostEnvironment, IThemeList themeList, IUserThemeCache userThemeCache) : BaseController
    {
        #region Private method
        private string ThemeStorageRoot
        {
            get { return Path.Combine(webHostEnvironment.WebRootPath, "themes"); }
        }

        public object txtTestEmail { get; private set; }
        #endregion

        #region Index
        /// <summary>
        /// Author :  Rahul
        /// This Index Method will be getting value for RouteName and SenderId
        /// </summary>
        /// <param></param>
        /// <returns>RouteName & SenderId </returns>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int userId = workContext.CurrentUser.UserId;

            // Fetching and setting routeList for ViewBag
            var routeList = await usersService.GetUserRouting(userId);
            if (routeList != null)
            {
                var routeSelectList = routeList.Select(c => new
                {
                    RouteName = c.RouteName,
                    RouteId = c.RouteId,
                }).ToList();
                ViewBag.routeList = new SelectList(routeSelectList, "RouteId", "RouteName");
            }

            // Fetching and setting senderIdList for ViewBag
            var senderIdList = await senderIdService.GetByUserIdIdAsync(userId);
            if (senderIdList != null)
            {
                var senderIdSelectList = senderIdList.Select(c => new
                {
                    SenderUserId = c.SenderUserId,
                    SenderId = c.SenderId,
                }).ToList();
                ViewBag.SenderIdList = new SelectList(senderIdSelectList, "SenderUserId", "SenderId");
            }

            // Setting themes for ViewBag
            //var subDirectories = themeList.GetThemeDirectoriesName(ThemeStorageRoot);
            //ViewBag.Themes = subDirectories;

            // Fetching Reseller details
            Resellers reseller = await resellerService.GetResellerByUserIdAsync(userId);

            if (reseller != null)
            {
                ResellerInfo resellerInfo = await resellerService.GetResellerInfoByResellerId(reseller.ResellerId);
                ResellerNotification resellerNotification = await resellerService.GetNotificationByResellerId(reseller.ResellerId);

                // Setting ViewBag properties for Reseller
                if (reseller != null)
                {
                    ViewBag.DomainName = reseller.Domain;
                    ViewBag.CompanyName = reseller.CompanyName;
                    ViewBag.LogoName = reseller.LogoName;
                    ViewBag.SupportEmailId = reseller.SupportEmailId;
                    ViewBag.FooterNote = reseller.FooterNote;
                    ViewBag.SupportNumber = reseller.SupportNumber;
                }

                // Setting ViewBag properties for ResellerNotification
                if (resellerNotification != null)
                {
                    ViewBag.NotifyCustViaEmail = resellerNotification.NotifyCustViaEmail;
                    ViewBag.NotifyCustViaMobile = resellerNotification.NotifyCustViaMobile;
                    ViewBag.NotifyMeViaEmail = resellerNotification.NotifyMeViaEmail;
                    ViewBag.SentPasswordViaSMS = resellerNotification.SentPasswordViaSMS;
                    ViewBag.RoutForNotificationSMS = resellerNotification.RoutForNotificationSMS;
                    ViewBag.SenderIdForNotificationSMS = resellerNotification.SenderIdForNotificationSMS;
                    ViewBag.DefaultRoute = resellerNotification.DefaultRoute;
                    ViewBag.DefaultWalletBalance = resellerNotification.DefaultWalletBalance;
                    ViewBag.DefaultValidityInMonth = resellerNotification.DefaultValidityInMonth;
                }
                if (resellerInfo != null)
                {
                    ViewBag.SmtpHost = resellerInfo.SmtpHost;
                    ViewBag.SmtpPort = resellerInfo.SmtpPort;
                    ViewBag.SmtpUserName = resellerInfo.SmtpUserName;
                    ViewBag.SmtpPassword = resellerInfo.SmtpPassword;
                    ViewBag.EnableSSL = resellerInfo.EnableSSL;
                    ViewBag.BankName = resellerInfo.BankName;
                    ViewBag.BranchName = resellerInfo.BranchName;
                    ViewBag.AccountNumber = resellerInfo.AccountNumber;
                    ViewBag.IFSCCode = resellerInfo.IFSCCode;
                }

                // Preparing ResellerDetailsModel
                ResellerDetailsModel resellerDetails = new ResellerDetailsModel
                {
                    Reseller = reseller,
                    ResellerInfo = resellerInfo,
                    ResellerNotify = resellerNotification
                };

                return View(resellerDetails);
            }

            return View();

        }

        #endregion

        #region Add & Update Domain
        /// <summary>
        /// Author :  Rahul
        /// This Method will be for AddOrEditSenderId
        /// </summary>
        /// <param name="Domain"></param>
        /// <returns>AddOrEditSenderId </returns>
        [HttpPost]
        public async Task<IActionResult> SaveDomain(Resellers model)
        {
            try
            {
                var user = workContext.CurrentUser;
                //if (model.Domain.Trim().Split(',').Contains("5.189.191.102"))
                //{
                //    ErrorNotification("Invalid domain to configure.");
                //    return RedirectToAction("Index");
                //}
                if (model.Domain == "")
                    return Json(new { success = false, message = "Domain name is required.", action = "error" });


                //string domainNames = string.Empty;
                //var websiteUrl = model.Domain.Split(',');
                //foreach (var url in websiteUrl)
                //{
                //    if (url.Trim().StartsWith("http://"))
                //        domainNames += url.Trim().Substring(7) + ",";
                //    else
                //        domainNames += url.Trim() + ",";
                //}
                //domainNames = Utility.TrimLastCharFromString(domainNames, ',');

                var domainList = model.Domain.Split(',')
                    .Select(url => url.Trim().Replace("http://", "").Replace("https://", ""))
                    .Where(d => !string.IsNullOrEmpty(d)).ToList();

                // Check for duplicates
                foreach (var domain in domainList)
                {
                    var existing = await resellerService.GetResellerUserInfoByDomainName(domain);
                    if (existing != null && existing.UserId != user.UserId)
                    {
                        return Json(new { success = false, message = $"{domain} name already exists. Please use a different one.", action = "error" });
                    }
                }

                // Join cleaned domains into a single string
                string domainNames = string.Join(",", domainList);

                Resellers existingReseller = await resellerService.GetResellerByUserIdAsync(user.UserId);
                if (existingReseller == null) // Insert Domain
                {
                    Resellers newReseller = new Resellers();
                    newReseller.UserId = user.UserId;
                    newReseller.Domain = domainNames.Trim();
                    await resellerService.AddAsync(newReseller);
                    return Json(new { success = true, message = "Domain Saved Successfully !!", action = "added" });
                }
                else // Update Domain
                {
                    existingReseller.Domain = domainNames.Trim();
                    await resellerService.UpdateAsync(existingReseller);
                    return Json(new { success = true, message = "Domain Updated Successfully !!", action = "updated" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message, action = "error" });
            }
        }
        #endregion

        #region Add & Update ResellerInformation
        /// <summary>
        /// Author :  Rahul
        /// </summary>
        /// <param name="model"></param>
        /// <param name="file"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> ResellerInformation(Resellers model, IFormFile file)
        {
            try
            {
                var user = workContext.CurrentUser;

                // Validate image if provided
                if (file != null)
                {
                    var imageValidationResult = await ValidateImageAsync(file);
                    if (!imageValidationResult.IsValid)
                    {
                        return Json(new { success = false, message = imageValidationResult.ErrorMessage, action = "error" });
                    }
                }

                string uploadImageResult = await UploadImageAsync(file);

                // Check if upload failed
                if (!string.IsNullOrEmpty(uploadImageResult) && uploadImageResult.StartsWith("#Failed#"))
                {
                    string errorMessage = uploadImageResult.Replace("#Failed#", "");
                    return Json(new { success = false, message = errorMessage, action = "error" });
                }

                Resellers existingReseller = await resellerService.GetResellerByUserIdAsync(user.UserId);

                if (existingReseller == null) // Insert Reseller
                {
                    Resellers newReseller = new Resellers
                    {
                        CompanyName = model.CompanyName?.Trim(),
                        SupportEmailId = model.SupportEmailId?.Trim(),
                        SupportNumber = model.SupportNumber?.Trim(),
                        FooterNote = model.FooterNote?.Trim(),
                        LogoName = !string.IsNullOrEmpty(uploadImageResult) ? uploadImageResult : model.LogoName?.Trim(),
                        ResellerId = user.UserId
                    };

                    await resellerService.AddAsync(newReseller);
                    return Json(new { success = true, message = "Information Saved Successfully !!", action = "added" });
                }
                else // Update Reseller
                {
                    existingReseller.CompanyName = model.CompanyName?.Trim();
                    existingReseller.SupportEmailId = model.SupportEmailId?.Trim();
                    existingReseller.SupportNumber = model.SupportNumber?.Trim();
                    existingReseller.FooterNote = model.FooterNote?.Trim();

                    // Only update logo if a new one was uploaded
                    if (!string.IsNullOrEmpty(uploadImageResult))
                    {
                        // Delete old logo file if it exists
                        if (!string.IsNullOrEmpty(existingReseller.LogoName))
                        {
                            string oldLogoPath = Path.Combine("wwwroot", "Logo", existingReseller.LogoName);
                            if (System.IO.File.Exists(oldLogoPath))
                            {
                                System.IO.File.Delete(oldLogoPath);
                            }
                        }
                        existingReseller.LogoName = uploadImageResult;
                    }
                    else if (!string.IsNullOrEmpty(model.LogoName))
                    {
                        existingReseller.LogoName = model.LogoName.Trim();
                    }

                    await resellerService.UpdateAsync(existingReseller);
                    return Json(new { success = true, message = "Information Updated Successfully !!", action = "updated" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message, action = "error" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> RemoveCurrentLogo(string logoName)
        {
            var userId = workContext.CurrentUser.UserId;
            Resellers existingReseller = await resellerService.GetResellerByUserIdAsync(userId);
            if (!string.IsNullOrEmpty(logoName) && existingReseller.LogoName == logoName)
            {
                var filePath = Path.Combine("wwwroot", "Logo", logoName);
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                    existingReseller.LogoName = null;
                    await resellerService.UpdateAsync(existingReseller);
                    return Json(new { success = true, message= "Logo removed successfully." });
                }
            }
            return Json(new { success = false, message= "Failed to remove logo." });
        }

        #endregion

        #region For  UploadImage
        // Image Validation Method
        public async Task<(bool IsValid, string ErrorMessage)> ValidateImageAsync(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                return (false, "No image file provided.");
            }

            if (imageFile.Length > 300 * 1024) // 300 KB file size
            {
                return (false, "Image file size should not exceed 300KB.");
            }

            // Check file extension
            string fileExtension = Path.GetExtension(imageFile.FileName).ToLower();
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };

            if (!allowedExtensions.Contains(fileExtension))
            {
                return (false, "Invalid file type. Please select a .jpg, .jpeg, .png, or .gif file.");
            }

            // Check MIME type
            var allowedMimeTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/gif" };
            if (!allowedMimeTypes.Contains(imageFile.ContentType.ToLower()))
            {
                return (false, "Invalid file type. Please select a valid image file.");
            }
            try
            {
                // Validate image dimensions using System.Drawing
                using (var stream = imageFile.OpenReadStream())
                {
                    using (var image = Image.FromStream(stream)) // This requires System.Drawing
                    {
                        int width = image.Width;
                        int height = image.Height;

                        // Check if dimensions meet requirements (height = 35px, width between 50-180px)
                        if (height != 35 || width < 50 || width > 180)
                        {
                            return (false, $"Image dimensions ({width}x{height}px) do not meet requirements. Height must be exactly 35px and width must be between 50px and 180px.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return (false, "Invalid image file or corrupted image.");
            }
            return (true, string.Empty);
        }
        /// <summary>
        /// Author :  Rahul
        /// This Method will be for UploadImage
        /// </summary>
        /// <param name="imageFile"></param>
        /// <returns>FileName </returns>
        public async Task<string> UploadImageAsync(IFormFile imageFile)
        {
            try
            {
                var user = workContext.CurrentUser;

                if (imageFile != null && imageFile.Length > 0)
                {
                    // Get file extension
                    string fileExtension = Path.GetExtension(imageFile.FileName).ToLower();

                    string uploadFileName = $"{user.UserName}_{fileExtension}";

                    // Create directory if it doesn't exist
                    string logoDirectory = Path.Combine("wwwroot", "Logo");
                    if (!Directory.Exists(logoDirectory))
                    {
                        Directory.CreateDirectory(logoDirectory);
                    }

                    string imagePath = Path.Combine(logoDirectory, uploadFileName);

                    // Handle duplicate filenames
                    int counter = 1;
                    string originalFileName = uploadFileName;
                    string fileNameOnly = Path.GetFileNameWithoutExtension(originalFileName);

                    while (System.IO.File.Exists(imagePath))
                    {
                        uploadFileName = $"{fileNameOnly}_{counter}{fileExtension}";
                        imagePath = Path.Combine(logoDirectory, uploadFileName);
                        counter++;
                    }

                    // Save the file
                    using (var stream = new FileStream(imagePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(stream);
                    }

                    return uploadFileName;
                }

                return null; // No image uploaded
            }
            catch (Exception ex)
            {
                return "#Failed#" + ex.Message;
            }
        }
        #endregion

        #region Add & Update Notification
        /// <summary>
        /// Author :  Rahul
        /// This Method will be for AddOrUpdateNotification
        /// </summary>
        /// <param name="model"></param>
        /// <returns>AddOrEditSenderId </returns>
        [HttpPost]
        public async Task<IActionResult> AddUpdateNotification(ResellerNotification model)
        {

            var user = workContext.CurrentUser;
            try
            {
                if (model.RoutForNotificationSMS <= 0 && model.SenderIdForNotificationSMS == "" && model.DefaultValidityInMonth <= 0 && model.DefaultWalletBalance <= 0)
                    return Json(new { success = false, message = "Please fill all information.", action = "error" });

                Resellers existingReseller = await resellerService.GetResellerByUserIdAsync(user.UserId);
                ResellerNotification notification = await resellerService.GetNotificationByResellerId(existingReseller.ResellerId);
                // If notification doesn't exist, create a new one
                if (notification == null)
                {
                    notification = new ResellerNotification();
                }
                notification.ResellerId = existingReseller.ResellerId;
                notification.ResellerUserId = user.UserId;
                notification.NotifyCustViaEmail = model.NotifyCustViaEmail;
                notification.NotifyCustViaMobile = model.NotifyCustViaMobile;
                notification.NotifyMeViaEmail = model.NotifyMeViaEmail;
                notification.SentPasswordViaSMS = model.SentPasswordViaSMS;
                notification.RoutForNotificationSMS = model.RoutForNotificationSMS;
                notification.SenderIdForNotificationSMS = model.SenderIdForNotificationSMS;
                notification.DefaultRoute = model.DefaultRoute;
                notification.DefaultValidityInMonth = model.DefaultValidityInMonth;

                // Validate default number of SMS
                if (decimal.TryParse(model.DefaultWalletBalance.ToString(), out decimal defaultBalance) && defaultBalance > 100)
                {
                    return Json(new { success = false, message = "Cannot provide more than 100 default message credits.", action = "error" });
                }
                notification.DefaultWalletBalance = defaultBalance;
                // Add the notification
                if (notification.ResellerNotificationId == 0)
                {
                    await resellerService.AddNotificationAsync(notification);
                    return Json(new { success = true, message = "Notification Details Saved Successfully !!", action = "added" });
                }
                else
                {
                    // Update the notification
                    await resellerService.UpdateNotificationAsync(notification);
                    return Json(new { success = true, message = "Notification Details Updated Successfully !!", action = "updated" });
                }

            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message, action = "error" });
            }
        }
        #endregion

        #region Theme Layout
        /// <summary>
        /// Author :  Roshni
        /// Set Selected Theme Layout for User UI
        /// </summary>
        /// <param name="Domain"></param>
        /// <returns>AddOrEditSenderId </returns>
        /// 
        [HttpPost]
        public async Task<IActionResult> AddUpdateThemeLayout(string theme)
        {
            try
            {
                var user = workContext.CurrentUser;
                await resellerService.UpdateThemeAsync(theme, user.UserId);
                userThemeCache.SetUserTheme(user.UserId.ToString(), theme);
                SuccessNotification("Theme Updated Successfully.", true);
            }
            catch (Exception ex)
            {
                ex.ToString();
            }
            return Ok("updated");
        }
        #endregion

        #region private method
        public async Task<IActionResult> GetCurrentLogo()
        {
            try
            {
                var user = workContext.CurrentUser;
                var existingReseller = await resellerService.GetByIdAsync(user.UserId);

                if (existingReseller != null)
                {
                    var footerData = new
                    {
                        LogoName = existingReseller.LogoName ?? "",
                        FooterNote = existingReseller.FooterNote ?? "",
                        SupportEmailId = existingReseller.SupportEmailId ?? "",
                        SupportNumber = existingReseller.SupportNumber ?? "",
                        Domain = existingReseller.Domain ?? ""
                    };

                    return Ok(footerData);
                }
                return NotFound();
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred.", true);
                return View("Index");
            }
        }
        #endregion

        #region Add & Update Smtpsettings
        /// <summary>
        /// Author : Rahul
        /// Add and Update the smtp settings
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>

        [HttpPost]
        public async Task<IActionResult> AddUpdateSmtpSetting(ResellerInfo model)
        {
            var user = workContext.CurrentUser;
            try
            {
                if (model.SmtpHost == "" && model.SmtpPort <= 0 && model.SmtpUserName == "" && model.SmtpPassword == "")
                    return Json(new { success = false, message = "Please fill all Information.", action = "error" });

                Resellers existingReseller = await resellerService.GetResellerByUserIdAsync(user.UserId);
                ResellerInfo resellerInfo = await resellerService.GetResellerInfoByResellerId(existingReseller.ResellerId);
                // If notification doesn't exist, create a new one
                if (resellerInfo == null)
                {
                    resellerInfo = new ResellerInfo();
                }
                resellerInfo.ResellerId = existingReseller.ResellerId;
                resellerInfo.ResellerUserId = user.UserId;
                resellerInfo.SmtpHost = model.SmtpHost;
                resellerInfo.SmtpPort = model.SmtpPort;
                resellerInfo.SmtpUserName = model.SmtpUserName;
                resellerInfo.SmtpPassword = model.SmtpPassword;
                resellerInfo.EnableSSL = model.EnableSSL;


                if (resellerInfo.ResellerInfoId == 0)
                {
                    await resellerService.AddSmtpsetting(resellerInfo);
                    return Json(new { success = true, message = "SMTP Settings Saved Successfully !!", action = "added" });
                }
                else
                {
                    await resellerService.UpdateSmtpsetting(resellerInfo);
                    return Json(new { success = true, message = "SMTP Settings Updated Successfully !!", action = "updated" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "No data found" + user.UserName, action = "error" });
            }
        }
        #endregion

        #region To Test SmtpSettings for sending mails
        /// <summary>
        /// Author : Rahul
        /// </summary>
        /// <param name="smtpHost"></param>
        /// <param name="smtpPort"></param>
        /// <param name="smtpUsername"></param>
        /// <param name="smtpPassword"></param>
        /// <param name="enableSSL"></param>
        /// <param name="testEmail"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> TestSmtpSettings(string smtpHost, int smtpPort, string smtpUsername, string smtpPassword, bool enableSSL, string testEmail)
        {
            var subject = "SMTP Settings Test";
            var content = "<strong>This is a testing email to verify your SMTP settings.</strong>";
            var fromEmail = smtpUsername;
            try
            {
                string resultMessage = await emailSenderService.SendEmailAsync(subject, content, fromEmail, smtpHost, smtpPort, smtpUsername, smtpPassword, enableSSL, testEmail);
                if (resultMessage.Contains("send"))
                {
                    return Json(new { success = true, message = resultMessage });
                }
                else if (!resultMessage.Contains("send"))
                {
                    return Json(new { success = false, message = resultMessage });
                }
                else
                {
                    return Json(new { success = false, message = resultMessage });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Failed to send email. Error: {ex.Message}");
            }
        }
        #endregion

        #region Add&Edit Bank Account
        [HttpPost]
        public async Task<IActionResult> AddUpdateBankAccount(ResellerInfo model)
        {
            var user = workContext.CurrentUser;
            if (model.AccountNumber == "" && model.BankName == "" && model.BranchName == "" && model.IFSCCode == "")
                return Json(new { success = false, message = "Please fill all information.", action = "error" });

            try
            {
                Resellers existingReseller = await resellerService.GetResellerByUserIdAsync(user.UserId);
                ResellerInfo bankdetails = await resellerService.GetBankdetails(existingReseller.ResellerId);
                if (bankdetails == null)
                {
                    bankdetails = new ResellerInfo();
                }

                bankdetails.ResellerId = existingReseller.ResellerId;
                bankdetails.ResellerUserId = user.UserId;
                bankdetails.AccountNumber = model.AccountNumber;
                bankdetails.BankName = model.BankName;
                bankdetails.BranchName = model.BranchName;
                bankdetails.IFSCCode = model.IFSCCode;


                if (bankdetails.ResellerInfoId == 0)
                {
                    await resellerService.AddSmtpsetting(bankdetails);
                    return Json(new { success = true, message = "Account details Saved Successfully !!", action = "added" });
                }
                else
                {
                    await resellerService.UpdateSmtpsetting(bankdetails);
                    return Json(new { success = true, message = "Account details Updated Successfully !!", action = "updated" });
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("No data found" + user.UserName, true);
                return Json(new { success = false, message = ex.Message, action = "error" });
            }
        }
        #endregion
    }
}
