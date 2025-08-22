using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NuGet.Protocol.Plugins;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    /// <summary>
    /// Alerts is used to display alertmessage in different way to notify all or particular user.
    /// </summary>
    [Authorize(Roles =RoleNames.Admin)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class ManageAlertsController(IManageAlertsService manageAlertsService, IWorkContext workContext, IUsersService usersService) : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var usersList = await usersService.GetUserNameListAsync();
            ViewData["UserId"] = new SelectList(usersList, "UserId", "UserName");
            var model = new NotificationAlertDetail();
            return View(model);
        }
        [HttpGet]
        /// <summary>
        /// Author :  Priyanka 
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="Message">filter Message</param>
        /// <param name="AlertType">filter data for Alert Type</param>
        /// <returns>Grid list of records</returns>
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        [HttpGet]
        public virtual async Task<IActionResult> ManageAlertsList(int page = 1, int? rows = null, string? Message = "", string AlertType = "")
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(Message))
                searchKeyValue.Add("Message", Message);
            if (!string.IsNullOrEmpty(AlertType))
                searchKeyValue.Add("AlertType", AlertType);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.GreaterThen, Column = "NotificationAlertId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await manageAlertsService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Priyanka
        /// This Method Add or Edit Alerts
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>

        [HttpPost]
        public async Task<IActionResult> AddOrEditAlerts(NotificationAlertDetail model)
        {
            var user = workContext.CurrentUser;
            try
            {
                if (model.NotificationAlertId > 0)
                {
                    var existingNotification = await manageAlertsService.GetByIdAsync(model.NotificationAlertId);
                    if (existingNotification != null)
                    {

                        existingNotification.Message = model.Message;
                        existingNotification.AlertType = model.AlertType;
                        existingNotification.Status = model.Status;
                        existingNotification.NotifySpecificUser = model.NotifySpecificUser;

                        if (model.NotifySpecificUser)
                            existingNotification.UserId = model.UserId;
                        else
                            existingNotification.UserId = 0;

                        existingNotification.ParentUserId = user.UserId;

                        await manageAlertsService.UpdateAsync(existingNotification);
                        //SuccessNotification("Alert has been updated successfully.", true);
                        //return RedirectToAction("Index");
                        return Json(new { success = true, message = "Alert has been updated successfully." });
                    }
                }
                else
                {
                    model.ParentUserId = workContext.CurrentUser.UserId;
                    await manageAlertsService.AddAsync(model);
                    //SuccessNotification("Success# Alert has been saved successfully.", true);
                    //return RedirectToAction("Index");
                    return Json(new { success = true, message = "Alert has been saved successfully." });
                }
                //ErrorNotification("Model validation failed.");
                    return Json(new { success = false, message = "Model validation failed." });
                //return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                //ErrorNotification(ex.Message);
                //return RedirectToAction("Index");
                return Json(new { success = false, message = ex.Message });

            }
        }
        /// <summary>
        /// Author :  Priyanka
        /// Get Existing Alerts for editing from NotificationAlertDetail Table
        /// </summary>
        /// <param name="NotificationAlertId"></param>
        /// <returns>Return NotificationAlertDetail Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetAlerts(int NotificationAlertId)
        {
            NotificationAlertDetail model = await manageAlertsService.GetByIdAsync(NotificationAlertId);
            // Retrieve the list of users
            var usersList = await usersService.GetUserNameListAsync();
            // Select the user corresponding to the model's UserId
            ViewData["UserId"] = new SelectList(usersList, "UserId", "UserName", model.UserId);
            return PartialView("_AddEditAlerts", model);
        }
        /// <summary>
        /// Author :  Priyanka
        /// Delete NotificationAlert from NotificationAlertDetail Table
        /// </summary>
        /// <param name="NotificationAlertId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteAlert(int NotificationAlertId)
        {
            string message = string.Empty;
            try
            {
                var result= await manageAlertsService.DeleteAsync(NotificationAlertId);
                if (result != 0)
                {
                    //TempData["SuccessMsg"] = "Alert Deleted SuccessFully !!";
                    return Json(new { success = true, message = "Alert Deleted SuccessFully !!" });
                }
                else
                {
                    //TempData["SuccessMsg"] = "An error occurred while deleting alert!";
                    return Json(new { success = false, message = "An error occurred while deleting alert!" });
                }
            }
            catch (Exception ex)
            {
                //TempData["ErrorMsg"] = ex.Message;
                return Json(new { success = false, message = ex.Message });
            }
        }

    }
}
