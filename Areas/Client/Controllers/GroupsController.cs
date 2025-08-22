using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.GroupContactModels;
using OmniApp.Domain.Mapper;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Client.Controllers
{
    [Authorize]
    [Area("Client")]
    [Route("[area]/[controller]/[action]")]
    public class GroupsController(IGroupService groupService, IWorkContext workContext, IContactService contactService, INLogService nLogService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult> Index(string groupId = null)
        {
            var user = workContext.CurrentUser;
            int gid = Convert.ToInt32(groupId);
            return View();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from Group Table and Bind in MVC GridView
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="GroupName">filter by GroupName</param>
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
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        //[HttpGet]
        //public virtual async Task<IActionResult> GroupList(int page = 1, int? rows = null, string GroupName = "", string OptinGroupName = "")
        //{
        //    var user = workContext.CurrentUser;
        //    IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
        //    if (!string.IsNullOrEmpty(GroupName))
        //        searchKeyValue.Add("GroupName", GroupName);
        //    if (!string.IsNullOrEmpty(OptinGroupName))
        //        searchKeyValue.Add("OptinGroupName", OptinGroupName);

        //    List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
        //    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });

        //    DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
        //    DataSourceResult result = await groupService.GetListForGrid(request);
        //    ViewBag.TotalRows = result.Total;
        //    if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        //    {
        //        return PartialView("_IndexGrid", result.Data);
        //    }
        //    return PartialView("_IndexGrid", result.Data);
        //}

        /// <summary>
        /// Author :  Nisha
        /// Get Group Detail By GroupId from Group Table
        /// </summary>
        /// <param name="GroupId"></param>
        /// <returns>Return Group Detail Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetGroup(int GroupId)
        {
            Groups model = await groupService.GetByIdAsync(GroupId);
            GroupViewModel groupViewModel = MappingExtensions.MapTo<Groups, GroupViewModel>(model);
            return PartialView("_AddEditGroup", model);
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method check the GroupName is already exist in table
        /// </summary>
        /// <param name="groupName"></param>
        /// <returns>Return bool value</returns>
        public async Task<IActionResult> CheckGroupNameAvailability(string groupName)
        {
            if (groupName == null)
            {
                return Json(false);
            }
            var userId = workContext.CurrentUser.UserId;
            bool isTaken = await groupService.IsGroupNameTaken(groupName,userId);
            return Json(isTaken);
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method Add or Edit Group
        /// </summary>
        /// <param name="groupViewModel"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditGroup(GroupViewModel groupViewModel)
        {
            try
            {
                var user = workContext.CurrentUser;
                Groups groupModel = new Groups
                {
                    UserId = user.UserId,
                    IsActive = true,
                    GroupId = groupViewModel.GroupId,
                    GroupName = groupViewModel.GroupName
                    //IsOptinGroup = groupViewModel.IsOptinGroup
                };
                //if (groupViewModel.IsOptinGroup == true && string.IsNullOrWhiteSpace(groupViewModel.OptinGroupName))
                //{
                //    ErrorNotification("Please enter Optin Group Name.", true);
                //    return RedirectToAction("Index");
                ////}
                //else if (groupViewModel.IsOptinGroup == true && groupViewModel.OptinGroupName != null)
                //{
                //    groupModel.OptinGroupName = groupViewModel.IsOptinGroup.Equals(true) ? groupViewModel.OptinGroupName.Trim() : string.Empty;
                //}
                //else
                //{
                //    groupModel.OptinGroupName = groupViewModel.IsOptinGroup.Equals(false) ? string.Empty : null;
                //}
                if (groupViewModel.GroupId == 0)
                {
                    await groupService.AddAsync(groupModel);
                    nLogService.Info("Add group " + groupModel.GroupName + " by UserId " + user.UserId, typeof(GroupsController));
                    return Json(new { success = true, message = "Group Added Successfully." });
                }
                else if (groupViewModel.GroupId > 0)
                {
                    var contactlist = await contactService.GetAllContactsByGroupId(groupViewModel.GroupId);
                    groupModel.TotalContacts = contactlist.Count;
                    await groupService.UpdateAsync(groupModel);
                    return Json(new { success = true, message = "Group Edited Successfully." });
                }
                else
                {
                    groupViewModel = MappingExtensions.MapTo<Groups, GroupViewModel>(groupModel);
                    return Json(new { success = false, message = "An Error occurred while performing operation. Please Try Again." });
                }

            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });

            }
        }

        /// <summary>
        /// Author :  Nisha
        /// Delete Group Detail By groupId from Group Table
        /// </summary>
        /// <param name="groupId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteGroup(int groupId)
        {
            try
            {
                if (groupId == 0)
                {
                    return Json(new { success = false, message = "Group not found." });
                }
                else
                {
                    var contactList = await contactService.GetAllContactsByGroupId(groupId);
                    if (contactList != null)
                    {
                        await contactService.DeleteByGroupIdAsync(groupId);
                        foreach (var contact in contactList)
                        {
                            nLogService.Info("Delete contatcs which is related by GroupId " + groupId + " and Contact number " + contact, typeof(GroupsController));
                        }
                    }
                    Groups groups = await groupService.GetByIdAsync(groupId);
                    await groupService.DeleteAsync(groupId);
                    nLogService.Info("Delete group " + groups.GroupName + " by UserId " + groups.UserId, typeof(GroupsController));
                    return Json(new { success = true, message = "Group Deleted SuccessFully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error found." + ex });
            }
        }
    }
}