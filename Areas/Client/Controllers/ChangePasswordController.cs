using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Domain.UserModels;
using OmniApp.Services.Authentication;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Client.Controllers
{

    [Authorize]
    [Area("Client")]
    [Route("[area]/[controller]/[action]")]
    public class ChangePasswordController(IUsersService usersService, DataCryptography dataCryptography, IWorkContext workContext) : BaseController
    {
        #region Index Method
        /// <summary>
        /// Author :  Rahul
        /// 
        /// </summary>   
        /// <returns> </returns>

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
        #endregion

        #region validation controlls for password
        /// <summary>
        /// Author :  Rahul
        /// This Method is for ValidateControls in Passowrd
        /// </summary>   
        /// <returns> validate messages</returns>
        public bool ValidateControls(ChangePasswordVewModel model, out string message)
        {
            message = "";
            bool isValidate = true;
            // Check if CurrentPassword is empty
            if (string.IsNullOrEmpty(model.CurrentPassword))
            {
                message = "Current Password cannot be blank.";
                return false;
            }
            // Check if NewPassword is empty
            if (string.IsNullOrEmpty(model.NewPassword))
            {
                message = "New Password cannot be blank.";
                return false;
            }
            // Check if RetypePassword is empty
            if (string.IsNullOrEmpty(model.RetypePassword))
            {
                message = "Retype Password cannot be blank.";
                return false;
            }
            // Check if NewPassword is same as CurrentPassword
            if (model.CurrentPassword.Trim().Equals(model.NewPassword.Trim()))
            {
                message = "New Password must be different from Current Password.";
                return false;
            }
            // Check if NewPassword matches RetypePassword
            if (!model.NewPassword.Trim().Equals(model.RetypePassword.Trim()))
            {
                message = "New Password and Retype Password do not match.";
                return false;
            }
            // Validate the new password with PasswordPolicy class
            if (!PasswordPolicy.ValidatePassword(model.NewPassword, out message))
            {
                this.ErrorNotification(message);
                this.WarningNotification("Password must contain: Minimum 8 characters, at least 1 Uppercase Alphabet, 1 Lowercase Alphabet, 1 Number, and 1 Special Character.");
                return false;
            }
            return isValidate;
        }

        #endregion validation controlls for password

        #region Change Password
        /// <summary>
        /// Author :  Rahul
        /// This Method is for ChangePassword
        /// <param name="model"></param>
        /// </summary>   
        /// <returns> </returns>
        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordVewModel model)
        {
            string message = string.Empty;        
                var user = workContext.CurrentUser;
                if (user != null)
                {
                    var existingUser = await usersService.GetByIdAsync(user.UserId);
                    string decryptOldPass = dataCryptography.Decrypt(existingUser.Password);
                    if (decryptOldPass == model.CurrentPassword)
                    {
                    if (ValidateControls(model, out message))
                    {
                        string encryptNewPassword = dataCryptography.Encrypt(model.NewPassword);
                        existingUser.Password = encryptNewPassword;
                        usersService.UpdateAsync(existingUser);
                        SuccessNotification("Password Changed Successfully.", true);
                    }
                    else
                    {
                        ErrorNotification(message, true);
                    }
                }
                else
                    {
                        ErrorNotification("Current Password not matched,fill the right password.", true);
                    }
                }
                else
                {
                    ErrorNotification("User not found.");
                }
           
            return RedirectToAction("Index");
        }
        #endregion
    }
}
