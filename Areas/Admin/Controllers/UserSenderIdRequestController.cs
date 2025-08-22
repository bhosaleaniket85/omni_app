using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class UserSenderIdRequestController(ISenderIdService senderIdServices, IWorkContext workContext, IEmailNotificationSendingService emailNotificationSendingService) : BaseController
    {
        #region Index Method
        /// <summary>
        /// Author :  Rahul
        /// 
        /// </summary>   
        /// <returns></returns>
        public ActionResult Index()
        {
            return View();
        }
        #endregion

        #region GridData of AllSenderIdRequest
        /// <summary>
        /// Author :  Rahul
        /// This Method will be show the SenderList in GridView
        /// </summary>
        /// <param name="SenderId"></param>
        /// <param name="Purpose"></param>
        /// <param name="UserName"></param>
        /// <param name="Status"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return SenderIdRequestList</returns>
        [HttpGet]
        public virtual async Task<IActionResult> AllSenderList(string SenderId = "", string UserName = "", string Status = "", string SenderIdType = "", int page = 1, int? rows = null)
        {
            var currentUser = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(Status))
                searchKeyValue.Add("Status", Status);
            //else
            //    searchKeyValue.Add("Status", "0");
            if (!string.IsNullOrEmpty(SenderId))
                searchKeyValue.Add("SenderId", SenderId);
            if (!string.IsNullOrEmpty(UserName))
                searchKeyValue.Add("UserName", UserName);
            if (!string.IsNullOrEmpty(SenderIdType))
                searchKeyValue.Add("SenderIdType", SenderIdType);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Admin)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });//admin
            }
            else if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Reseller)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "ParentId", ColumnValue = currentUser.UserId });//Reseller
            }
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await senderIdServices.GetAllListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }
        #endregion

        #region ChangeStatus Method
        /// <summary>
        /// Author :  Rahul
        /// This method will be used for ChangeStatus
        /// </summary>   
        /// <returns> The ChangedStatus</returns>
        [HttpPost]
        public async Task<IActionResult> ChangeStatus(int senderUserId, EnumFileStatus statusToUpdate)
        {
            try
            {
                var sender = await senderIdServices.GetByIdAsync(senderUserId);
                if (sender == null)
                    return Json(new { success = false, message = "Request not found" });

                if (statusToUpdate is EnumFileStatus.Approve or EnumFileStatus.Disapprove)
                {
                    sender.Status = (int)statusToUpdate;
                    await senderIdServices.UpdateAsync(sender);

                    string statusText = statusToUpdate == EnumFileStatus.Approve ? "Approved" : "Disapproved";

                    _ = Task.Run(async () =>
                    {
                        await emailNotificationSendingService.SendTemplateApprovalStatusEmailAsync(sender.UserId, sender.SenderId, "SenderId", statusText);
                     });

                    return Json(new { success = true, message = $"Request {statusText} successfully" });
                }

                return Json(new { success = false, message = "Invalid status update" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        #endregion

        #region Delete SenderIdRequest Method
        /// <summary>
        /// Author :  Rahul
        /// This method will be used for ChangeStatus
        /// </summary>   
        /// <returns> The ChangedStatus</returns>
        public async Task<IActionResult> DeleteAllUserSenderId(int senderUserId)
        {
            string message = string.Empty;
            try
            {
                var result = await senderIdServices.DeleteAsync(senderUserId);
                if (result != 0)
                {
                    //TempData["SuccessMsg"] = "SenderId Request Deleted Successfully !!";
                    return Json(new { success = true, message = "SenderId Request Deleted Successfully !!" });
                }
                else
                {
                    //TempData["ErrorMsg"] = "Error occurred while deleting SenderId Request !!";
                    return Json(new { success = false, message = "Error occurred while deleting SenderId Request !!" });

                }
                //return message;
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
                return Json(new { success = false, message = ex.Message });

            }
            //return message;
        }
        #endregion
    }
}
