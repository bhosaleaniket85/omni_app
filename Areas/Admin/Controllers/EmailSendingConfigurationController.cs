using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class EmailSendingConfigurationController(IUsersService usersService,IUserEmailNotificationAllowed userEmailSendingAllowed,IUserInProductsService userInProductsService) : BaseController
    {
        /// <summary>
        /// Author: Aamin
        /// It will Fetch the record by userId
        /// </summary>
        /// <param name="userId"></param>
        /// <returns>email setting allowance according to product access wise </returns>
        [HttpGet]
        public async Task<IActionResult> Index(int userId)
        {
            if (userId <= 0)
                return BadRequest("User ID is required.");

            Users user = await usersService.GetByIdAsync(userId);
            if (user == null)
                return NotFound("User not found.");

            var emailSettings = await userEmailSendingAllowed.GetByUserIdAsync(userId);
            if (emailSettings == null)
            {
                emailSettings = new UserEmailNotification
                {
                    UserId = userId,
                    Settings = new AllowedEmailSettings()
                };
            }
            List<int> productIds;

            if ((EnumUserRoles)user.RoleId == EnumUserRoles.Admin)
            {
                // Admin gets access to all EnumProducts
                productIds = Enum.GetValues(typeof(EnumProducts)).Cast<EnumProducts>().Select(p => (int)p).ToList();
            }
            else
            {
                // Others get access based on userinproduct table
                productIds = await userInProductsService.GetAccessProductIdsByUserId(userId);
            }

            ViewBag.AllowedProducts = productIds;
            return View(emailSettings);
        }


        /// <summary>
        /// Author: Aamin
        /// It will add or update the record into database 
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> SaveEmailSettings(UserEmailNotification model)
        {
            var existing = await userEmailSendingAllowed.GetByUserIdAsync(model.UserId);

            if (existing == null)
            {
                // New insert
                model.AllowedEmailSending = JsonConvert.SerializeObject(model.Settings);
                await userEmailSendingAllowed.AddAsync(model);
            }
            else
            {
                // Update: Merge new with existing
                existing.Settings = model.Settings;
                existing.AllowedEmailSending = JsonConvert.SerializeObject(model.Settings); 
                await userEmailSendingAllowed.UpdateAsync(existing);
            }

            return Json(new { success = true, message = "Email settings updated successfully." });
        }


    }
}
