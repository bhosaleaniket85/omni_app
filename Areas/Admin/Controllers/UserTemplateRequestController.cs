using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.EmailTemplateModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using RazorLight;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class UserTemplateRequestController(IUsersTemplatesService usersTemplatesService, IWorkContext workContext,IResellerService resellerService,IUsersService usersService, IEmailNotificationSendingService emailNotificationSendingService) : BaseController
    {
        #region Index Method
        /// <summary>
        /// Author :  Rahul
        /// This method will be used for ChangeStatus
        /// </summary>   
        /// <returns> The ChangedStatus</returns>
        public IActionResult Index()
        {
            return View();
        }
		#endregion

		#region GridData of AllUserTemplateRequest
		/// <summary>
		/// Author :  Rahul
		/// This Method will be for Getting All Template in GridView
		/// </summary>
		/// <param name="TemplateName"></param>
		/// <param name="TemplateMode"></param>
		/// <param name="UserName"></param>
		/// <param name="TemplateType"></param>
		/// <param name="page"></param>
		/// <param name="rows"></param>
		/// <returns>Return SenderIdRequestList</returns>
		[HttpGet]
        public virtual async Task<IActionResult> AllUserTemplateList(string TemplateName = "", string TemplateText = "", string UserName = "", string Status = "", string ModifyDate = "", string TemplateType = "", string TemplateMode = "", int page = 1, int? rows = null)
        {
            var currentUser = workContext.CurrentUser;
            if (currentUser != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                // Set the default value for Status to "0" (Pending) if not provided
                if (!string.IsNullOrEmpty(Status))
                    searchKeyValue.Add("Status", Status);
                //else
                //    searchKeyValue.Add("Status", "0");
                if (!string.IsNullOrEmpty(TemplateName))
                    searchKeyValue.Add("TemplateName", TemplateName);
                if (!string.IsNullOrEmpty(UserName))
                    searchKeyValue.Add("UserName", UserName);
                if (!string.IsNullOrEmpty(TemplateType))
                    searchKeyValue.Add("TemplateType", TemplateType);
                if (!string.IsNullOrEmpty(TemplateMode))
                    searchKeyValue.Add("TemplateMode", TemplateMode);
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();

                if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });//admin
                }
                else if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Reseller)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "ParentId", ColumnValue = currentUser.UserId });//Reseller
                }
                // whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await usersTemplatesService.GetAllListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                return PartialView("_IndexGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("_IndexGrid");
            }
        }
        #endregion

        #region ChangeStatus Method
        /// <summary>
        /// Author :  Rahul
        /// This method will be used for ChangeStatus
        /// </summary>   
        /// <returns> The ChangedStatus</returns>
        [HttpPost]
        public async Task<IActionResult> ChangeStatus(int userTemplateId, EnumFileStatus statusToUpdate)
        {
            try
            {
                var existingTemplate = await usersTemplatesService.GetByIdAsync(userTemplateId);
                if (existingTemplate == null)
                {
                    return Json(new { success = false, message = "Template not found." });
                }

                string resultMessage;
                string requestStatusText;

                switch (statusToUpdate)
                {
                    case EnumFileStatus.Pending:
                        return Json(new { success = false, message = "Status update to 'Pending' is not supported." });

                    case EnumFileStatus.Approve:
                        existingTemplate.Status = (int)EnumFileStatus.Approve;
                        resultMessage = "Template approved successfully.";
                        requestStatusText = "Approved";
                        break;

                    case EnumFileStatus.Disapprove:
                        existingTemplate.Status = (int)EnumFileStatus.Disapprove;
                        resultMessage = "Template disapproved successfully.";
                        requestStatusText = "Disapproved";
                        break;

                    default:
                        return Json(new { success = false, message = "Invalid status value." });
                }

                await usersTemplatesService.UpdateAsync(existingTemplate);
                
                var templateUser = await usersService.GetByIdAsync(existingTemplate.UserId);
                _ = Task.Run(async () =>
                {
                    await emailNotificationSendingService.SendTemplateApprovalStatusEmailAsync(templateUser.UserId, existingTemplate.TemplateName, "SMS Template", requestStatusText);
                });

                // response message
                return Json(new { success = true, message = resultMessage });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"An error occurred while updating the status: {ex.Message}" });
            }
        }



        #endregion

        #region Delete UserTemplateRequest
        /// <summary>
        /// Author :  Rahul
        /// This method will be used for ChangeStatus
        /// </summary>   
        /// <returns> The ChangedStatus</returns>
        public async Task<IActionResult> DeleteAllUserTemplate(int userTemplateId)
        {
            string message = string.Empty;
            try
            {
                var result = await usersTemplatesService.DeleteAsync(userTemplateId);
                if (result != 0)
                {
                    //TempData["SuccessMsg"] = "Template Request Deleted Successfully !!";
                    return Json(new {success=true, message= "Template Request Deleted Successfully !!" });
                }
                else
                {
                    //TempData["ErrorMsg"] = "Error occurred while deleting Template Request !!";
                    return Json(new { success = false, message = "Error occurred while deleting Template Request !!" });

                }
                //return message;
            }
            catch (Exception ex)
            {
                //TempData["ErrorMsg"] = ex.Message;
                return Json(new { success = false, message = ex.Message });
            }
            //return message;
        }
        #endregion
    }
}
