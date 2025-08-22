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

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]

    public class ManageSoundResourcesController(IResourceFilesService resourceFilesService, IWorkContext workContext,IUsersService usersService, IEmailNotificationSendingService emailSendingService) : BaseController
    {
        ///<summary>
        /// Author :  Priyanka
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            try
            {
                var userNames = await usersService.GetUserNamesAsync();
                ViewBag.UserNames = userNames;
                return View(); 
            }
            catch (Exception ex)
            {
                // Handle exceptions
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
        private string StorageRoot
        {
            get { return "wwwroot/TempSoundFiles"; }
        }

        /// <summary>
        /// Author :  Priyanka 
        /// This Method Get List Using Default grid list method from SoundFileResource Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="SoundFileName">filter </param>
        /// <param name="UserName">filter </param>
        /// <returns>Return SoundFiles List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> SoundFilesList(string SoundFileName = "", string UserName = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(SoundFileName))
                searchKeyValue.Add("SoundFileName", SoundFileName);
            if (!string.IsNullOrEmpty(UserName))
                searchKeyValue.Add("UserName", UserName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "SoundFileResourcesId", ColumnValue = 0 });
            if ((EnumUserRoles)workContext.CurrentUser.RoleId == EnumUserRoles.Admin)
            {
                // Admin: See all data
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = "0" });
            }
            else if ((EnumUserRoles)workContext.CurrentUser.RoleId == EnumUserRoles.Reseller)
            {
                var subUsers = await usersService.GetParentAllChildUserIdsAsync(workContext.CurrentUser.UserId);
                if (subUsers != null && subUsers.Any())
                {
                    whereFilter.Add(new DataSourceFilter {  FilterType = FilterType.In, Column = "UserId", ColumnValue = string.Join(",", subUsers) });
                }
                else
                {
                    // Add no records are shown
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId",  ColumnValue = -1 });
                }
            }
            else
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = workContext.CurrentUser.UserId });
            }
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await resourceFilesService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }
        /// <summary>
        /// Author :  Priyanka 
        /// This Method Approve and DisApprove Sound files Using SourceId and update status of sound file from SoundFileResource Table.
        /// <param name="SourceId"></param>
        /// <param name="StatusToUpdate"></param>
        /// <returns>Return updated status of SoundFile</returns>

        [HttpPost]
        public async Task<IActionResult> FileApproveDisApprove(int SourceId, int UserId, EnumFileStatus StatusToUpdate)
        {
            bool success = false;
            string resultMessage = string.Empty;
            string requestStatusText = string.Empty;

            try
            {
                var soundResource = await resourceFilesService.GetByIdAsync(SourceId);
                if (soundResource == null)
                {
                    resultMessage = "Sound file cannot be found!";
                }
                else if (!await resourceFilesService.IsSoundFileExistsByUserIdAsync(soundResource.SoundFileName, UserId))
                {
                    resultMessage = "Sound file does not exist for the specified user!";
                }
                else
                {
                    switch (StatusToUpdate)
                    {
                        case EnumFileStatus.Pending:
                            resultMessage = "Status update to 'Pending' is not supported.";
                            break;

                        case EnumFileStatus.Approve:
                        case EnumFileStatus.Disapprove:
                            soundResource.Status = (int)StatusToUpdate;
                            await resourceFilesService.UpdateAsync(soundResource);

                            resultMessage = StatusToUpdate == EnumFileStatus.Approve
                                ? "File approved successfully!"
                                : "File disapproved successfully!";

                            requestStatusText = StatusToUpdate == EnumFileStatus.Approve
                                ? "Approved"
                                : "Disapproved";

                            success = true;

                            // Email notification logic
                            var fileUser = await usersService.GetByIdAsync(soundResource.UserId);
                            _ = Task.Run(async () =>
                            {
                                await emailSendingService.SendTemplateApprovalStatusEmailAsync(fileUser.UserId, soundResource.SoundFileName, "Voice File", requestStatusText);
                            });
                            break;

                        default:
                            resultMessage = "Invalid status update!";
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                resultMessage = $"An error occurred while updating the status: {ex.Message}";
            }

            if (success)
                //TempData["SuccessMsg"] = resultMessage;
                return Json(new { success=true, message = resultMessage });
            else
                //TempData["ErrorMsg"] = resultMessage;
                return Json(new { success = false, message = resultMessage });

        }

        /// <summary>
        /// Author :  Priyanka
        /// Delete selected or Delete All records from SoundFileResource Table
        /// </summary>
        /// <param name="ids">SoundFileResourcesIds</param>
        /// <returns></returns>
        [HttpDelete]
        public async Task<IActionResult> DeleteSelected(List<int> ids)
        {
            try
            {
                // Check if no IDs are selected
                if (ids == null || !ids.Any())
                {
                    return Json(new { success = false, message = "Please select at least one file to delete." });
                }

                int result = 0;
                foreach (var id in ids)
                {
                    result = (int)await resourceFilesService.DeleteAsync(id);
                }

                if (result != 0)
                {
                    return Json(new { success = true, message = "Files Deleted Successfully!.." });
                }
                else
                { 
                    return Json(new { success = false, message = "An error occurred while deleting files!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

    }
}
