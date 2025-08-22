using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.IVR.Controllers
{
    [Authorize]
    [Area("IVR")]
    [Route("[area]/[controller]/[action]")]
    public class AgentsController(IVoiceAgentsService agentsService, IDepartmentService departmentService, IWorkContext workContext, IUsersService usersService) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            var user = workContext.CurrentUser;
            var departmentList = await departmentService.GetAllDepartmentsAsync(user.UserId);
            ViewBag.Departments = new SelectList(departmentList, "DepartmentId", "DepartmentName");
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from Agents Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="agentName"></param>
        /// <param name="mobileNumber"></param>
        /// <param name="userName"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return Departments List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> AgentsList(string agentName = "", string mobileNumber = "", string userName = "", int page = 1, int? rows = null)
        {
            var user = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(agentName))
                searchKeyValue.Add("AgentName", agentName);
            if (!string.IsNullOrEmpty(mobileNumber))
                searchKeyValue.Add("MobileNumber", mobileNumber);
            if (!string.IsNullOrEmpty(userName))
                searchKeyValue.Add("UserName", userName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "AgentId", ColumnValue = 0 });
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

            DataSourceResult result = await agentsService.GetListForGrid(request, where);
            //DataSourceResult result = await agentsService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Mayuri
        /// Get AgentDetailByAgentId from Agents Table
        /// </summary>
        /// <param name="agentId"></param>
        /// <returns>Return DepartmentDetail Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetAgent(int agentId)
        {
            VoiceAgents model = await agentsService.GetByIdAsync(agentId);
            var user = workContext.CurrentUser;
            var departmentList = await departmentService.GetAllDepartmentsAsync(user.UserId);
            ViewBag.Departments = new SelectList(departmentList, "DepartmentId", "DepartmentName");
            return PartialView("_AddOrEditAgent", model);
        }
        /// <summary>
        /// This Method Add or Edit Agent
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddUpdateAgent(VoiceAgents model)
        {
            try
            {
                var user = workContext.CurrentUser;
                // parentId for agents limits
                // usersettings tbl required               

                string number = Utility.GetValidIndianFormatIntegratedNumbers(model.MobileNumber);
                if (model.AgentId == 0)
                {
                    if (!await agentsService.IsAgentExistByAgentNameAsync(model.AgentName, model.DepartmentId))
                    {
                        if (!await agentsService.IsMobileNumberExistAsync(number))
                        {
                            if (!await agentsService.IsEmailIdExistAsync(model.EmailId))
                            {
                                VoiceAgents objAgent = new VoiceAgents
                                {
                                    AgentName = model.AgentName,
                                    UserName = user.UserName.Trim(),
                                    EmailId = model.EmailId,
                                    Password = model.Password,
                                    MobileNumber = number,
                                    Status = model.Status,
                                    CreatedDateTime = DateTime.Now,
                                    //DepartmentId = model.DepartmentId,
                                    UserId = user.UserId
                                };
                                await agentsService.AddAsync(objAgent);
                                return Json(new { success = true, message = "Agent Added Successfully." });
                            }
                            else
                            {
                                return Json(new { success = false, message = "EmailId already exists!.." });
                            }
                        }
                        else
                        {
                            return Json(new { success = false, message = "MobileNumber already exists!.." });
                        }
                    }
                    else
                    {
                        return Json(new { success = false, message = "Agent Name already exists!.." });
                    }
                }
                else
                {
                    var objAgent = await agentsService.GetByIdAsync(model.AgentId);
                    if (objAgent != null)
                    {
                        objAgent.AgentName = model.AgentName;
                        objAgent.UserName = model.UserName;
                        objAgent.EmailId = model.EmailId;
                        objAgent.Password = model.Password;
                        objAgent.MobileNumber = number;
                        objAgent.Status = model.Status;
                        objAgent.CreatedDateTime = DateTime.Now;
                        // objAgent.DepartmentId = model.DepartmentId;
                        objAgent.UserId = user.UserId;
                        await agentsService.UpdateAsync(objAgent);
                    }
                    return Json(new { success = true, message = "Agent Updated Successfully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// Delete AgentDetailByAgentId from Agents Table
        /// </summary>
        /// <param name="agentIds"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteSelected(List<int> agentIds)
        {
            string message = "message";
            try
            {
                // Check if no IDs are selected
                if (agentIds == null || !agentIds.Any())
                {
                    return Json(new { success = false, message = "Please select at least one file to delete." });
                }

                int result = 0;
                foreach (var id in agentIds)
                {
                    result = (int)await agentsService.DeleteAsync(id);
                }

                if (result != 0)
                {
                    return Json(new { success = true, message = "Agents Deleted Successfully !!" });
                }
                else
                {
                    return Json(new { success = false, message = "An error occurred while deleting Agents!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });

            }
        }
    }
}

