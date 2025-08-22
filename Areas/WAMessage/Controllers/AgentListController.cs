using System.Web.WebPages.Html;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.Mapper;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.WhatsAppModels;
using OmniApp.Services.Authentication;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using static Dapper.SqlMapper;

namespace OmniApp.UI.Areas.WAMessage.Controllers
{
    [Authorize]
    [Area("WAMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.WhatsApp)]
    public class AgentListController(IWorkContext workContext, IWAAgentService wAAgentService, IUsersService usersService, IAuthService authService, DataCryptography dataCryptography, IHttpContextAccessor httpContextAccessor, INLogService nLogService) : BaseController
    {
        #region Index View
        /// <summary>
        /// Author: Nisha  
        ///  This Method will be Used for getting AgentConfiguration on page load  
        /// </summary>
        /// <returns>Returns the view with AgentList</returns>
        public IActionResult Index()
        {
            return View();
        }
        #endregion

        #region Grid List
        /// <summary>
        /// Author: Nisha  
        /// This method loads AgentConfiguration records with filters like userid.
        /// </summary>
        /// <param name="page">Current page number</param>
        /// <param name="rows">Rows per page</param>
        /// <param name="agentName">Agent Name</param>
        /// <param name="agentNumber">Agent Number</param>
        /// <returns>Partial view with filtered records</returns>
        [HttpGet]
        public async Task<IActionResult> AgentGridList(int page = 1, int? rows = null, string agentName = "", string agentNumber = "")
        {
            var user = workContext.CurrentUser;
            if (user == null)
            {
                ErrorNotification("User not found.", true);
                return PartialView("_IndexGrid", new List<WAAgentChannelSetting>());
            }
            else
            {
                var searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(agentName))
                    searchKeyValue.Add("AgentName", agentName);

                if (!string.IsNullOrEmpty(agentNumber))
                    searchKeyValue.Add("MobileNumber", agentNumber);

                var whereFilter = new List<DataSourceFilter>
                {
                    new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };

                var request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    SearchKeyValue = searchKeyValue,
                    WhereFilter = whereFilter
                };
                DataSourceResult result = await wAAgentService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                return PartialView("_IndexGrid", result.Data);
            }
        }
        #endregion

        #region AgentList methods

        /// <summary>
        /// Author : Nisha
        /// Get agent Detail By id from Table
        /// </summary>
        /// <param name="agentId"></param>
        /// <returns>Return agent Detail Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetAgent(int agentId)
        {
            WAAgents model = await wAAgentService.GetByIdAsync(agentId);
            return PartialView("_AddOrEditAgent", model);
        }

        /// <summary>
        /// Author: Nisha  
        /// Retrieves Agent details for the specified user.
        /// </summary>
        /// <returns>List of agents</returns>
        [HttpGet]
        public async Task<IActionResult> GetAgentList()
        {
            try
            {
                var agentList = await wAAgentService.GetAgentByUserIdAsync(workContext.CurrentUser.UserId);
                return Json(agentList);
            }
            catch (Exception ex)
            {
                ErrorNotification("Agent not found.", true);
                return StatusCode(500, new { message = "Agent not found." + ex.Message });
            }
        }

        /// <summary>
        /// Author: Nisha  
        /// Adds a new agent or updates an existing agent based on the provided model.
        /// </summary>
        /// <param name="model">The model containing agent details.</param>
        /// <returns>A JSON result containing A success message if the operation is successful; otherwise, an error message.</returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditAgent(WAAgents model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.AgentName) ||
                    string.IsNullOrWhiteSpace(model.Password) ||
                    string.IsNullOrWhiteSpace(model.MobileNumber) ||
                    string.IsNullOrWhiteSpace(model.EmailId))
                {
                    return Json(new { success = false, message = "Error# All fields are required." });
                }

                if (model.WAAgentId == 0)
                {
                    string EncryptedPassword = dataCryptography.Encrypt(model.Password);
                    model.Password = EncryptedPassword;
                    int userId = workContext.CurrentUser.UserId;
                    if (userId <= 0)
                    {
                        return Json(new { success = false, message = "Error# User not found." });
                    }
                    model.UserId = userId;
                    var agentId = await wAAgentService.AddAsync(model);
                    if (agentId > 0)
                    {
                        nLogService.Info("Add agent " + model.AgentName + " by UserId " + model.UserId, typeof(AgentListController));
                        return Json(new { success = true, message = "Success# Agent added successfully." });
                    }
                    return Json(new { success = false, message = "Error# Failed to add agent." });
                }
                else if (model.WAAgentId > 0)
                {
                    await wAAgentService.UpdateAsync(model);
                    return Json(new { success = true, message = "Agent Edited Successfully." });
                }
                else
                {
                    return Json(new { success = false, message = "An Error occurred while performing operation. Please Try Again." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error# " + ex.Message });
            }
        }

        /// <summary>
        /// Author: Nisha  
        /// This method Deletes an agent by their ID
        /// </summary>
        /// <param name="agentId">The unique identifier of the agent to delete.</param>
        /// <returns>A success message if the operation is successful; otherwise, an error message.</returns>
        [HttpPost]
        public async Task<string> DeleteAgent(int agentId)
        {
            string message = string.Empty;
            try
            {
                var agent = await wAAgentService.DeleteAsync(agentId);
                message = "Success# Agent Deleted SuccessFully";
                return message;
            }
            catch (Exception ex)
            {
                ErrorNotification("Error#" + ex.Message);
                return message;
            }
        }

        /// <summary>
        /// Author: Nisha  
        /// Retrieves the list of WhatsApp channels assigned to a specific agent.
        /// </summary>
        /// <param name="agentId">The unique identifier of the agent.</param>
        /// <returns> That renders the channel list view with agent's channel data. </returns>
        public async Task<IActionResult> GetAgentChannelList(int agentId)
        {
            var channels = (await wAAgentService.GetAgentChannelsByAgentId(agentId))?.ToList() ?? new List<WAAgentChannelSetting>();
            return PartialView("_ChannelList", channels);
        }

        /// <summary>
        /// Author: Nisha  
        /// Retrieves the active WhatsApp channels for the currently logged-in user.
        /// </summary>
        /// <returns> A containing a list of active channels in dropdown format.</returns>
        public async Task<IActionResult> GetActiveChannels()
        {
            var userId = workContext.CurrentUser.UserId;
            var channels = (await wAAgentService.GetActiveChannelList(userId))?.ToList() ?? new List<WABAChannels>();
            var items = channels?.Select(c => new SelectListItem
            {
                //Value = c.WABANumber,
                Value = c.WABAChannelId.ToString(),
                Text = c.WABANumber
            }).ToList();

            items ??= new List<SelectListItem>();
            items.Insert(0, new SelectListItem { Text = "Select Channel", Value = "0" });

            return Json(items);
        }

        /// <summary>
        /// Author: Nisha  
        /// Adds a new channels based on the provided model.
        /// </summary>
        /// <param name="model"></param>
        /// <returns>A JSON result containing A success message if the operation is successful; otherwise, an error message.</returns>
        [HttpPost]
        public async Task<IActionResult> addAgentChannel(WAAgentChannelSetting model)
        {
            try
            {
                if (model.Channel == "0" || model.Channel == null || model.Channel == "NaN")
                {
                    return Json(new { success = false, message = "Error# Channel not found." });
                }

                if (model.WAAgentChannelId == 0)
                {
                    int userId = workContext.CurrentUser.UserId;
                    if (userId <= 0)
                    {
                        return Json(new { success = false, message = "Error# User not found." });
                    }
                    model.CreatedDate = DateTime.Now;
                    model.ModifiedDate = DateTime.Now;
                    model.AutoReplyTemplateId = 1;
                    model.Status = 1;
                    var agentId = await wAAgentService.AddChannelAsync(model);
                    if (agentId > 0)
                    {
                        return Json(new { success = true, message = "Success# Agent added successfully." });
                    }
                    return Json(new { success = false, message = "Error# Failed to add agent." });
                }
                else
                {
                    return Json(new { success = false, message = "An Error occurred while performing operation. Please Try Again." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error# " + ex.Message });
            }
        }

        /// <summary>
        /// Author: Nisha  
        /// This method Deletes an channel by their ID
        /// </summary>
        /// <param name="agentChannelId">The unique identifier of the channel to delete.</param>
        /// <returns>A success message if the operation is successful; otherwise, an error message.</returns>
        [HttpPost]
        public async Task<string> DeleteAgentChannel(int agentChannelId)
        {
            string message = string.Empty;
            try
            {
                var agent = await wAAgentService.DeletedChannelByIdAsync(agentChannelId);
                message = "Success# Agent Deleted SuccessFully";
                return message;
            }
            catch (Exception ex)
            {
                ErrorNotification("Error#" + ex.Message);
                return message;
            }
        }

        /// <summary>
        /// Author: Nisha  
        /// Retrieves the list of WhatsApp attribute assigned to a specific agent.
        /// </summary>
        /// <param name="agentId">The unique identifier of the agent.</param>
        /// <returns> That renders the channel list view with agent's channel data. </returns>
        public async Task<IActionResult> GetAttributeList(int agentId)
        {
            var channels =( await wAAgentService.GetAttributeByAgentId(agentId))?.ToList() ?? new List<AgentAttributes>();
            return PartialView("_AttributeList", channels);
        }

        /// <summary>
        /// Author: Nisha  
        /// Adds a new attribute based on the provided model.
        /// </summary>
        /// <param name="model"></param>
        /// <returns>A JSON result containing A success message if the operation is successful; otherwise, an error message.</returns>
        [HttpPost]
        public async Task<IActionResult> addAttribute(AgentAttributesModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errorMessage = string.Join(" | ", ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage));

                    return Json(new { success = false, message = $"Validation Error: {errorMessage}" });
                }
                var entity = model.MapTo<AgentAttributesModel, AgentAttributes>();
                entity.CreatedOn = DateTime.Now;

                if (entity.AgentAttributeId == 0)
                {
                    await wAAgentService.AddAttributeAsync(entity);
                    return Json(new { success = true, message = "Attribute added successfully." });
                }
                return Json(new { success = false, message = "Error# Failed to add attribute." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        /// <summary>
        /// Author: Nisha  
        /// Updates the status of an agent attribute (e.g., enable or disable).
        /// </summary>
        /// <param name="agentAttributeId">The ID of the agent attribute whose status needs to be updated.</param>
        /// <param name="status">The new status value (true for active, false for inactive).</param>
        /// <returns>A JSON result indicating success or failure of the update operation.</returns>
        [HttpPost]
        public async Task<IActionResult> UpdateAttributeStatus(int agentAttributeId, bool status)
        {
            try
            {
                if (agentAttributeId <= 0)
                    return Json(new { success = false, message = "Invalid agent ID." });

                var agent = await wAAgentService.GetAttributeByAttributeId(agentAttributeId);
                if (agent == null)
                    return Json(new { success = false, message = "Agent not found." });

                agent.Status = status; 
                await wAAgentService.UpdateAttributeAsync(agent);

                nLogService.Info($"Updated AssignAllChats Status for AgentId {agentAttributeId} to {status}", typeof(AgentListController));

                return Json(new { success = true, message = "Status updated successfully." });
            }
            catch (Exception ex)
            {
                nLogService.Error($"Error updating status: {ex.Message}", typeof(AgentListController));
                return Json(new { success = false, message = "Error# " + ex.Message });
            }
        }

        /// <summary>
        /// Author: Nisha  
        /// Deletes an agent attribute based on the provided attribute ID.
        /// </summary>
        /// <param name="agentChannelId">The ID of the agent attribute to be deleted.</param>
        /// <returns>
        /// A string indicating the result of the deletion operation.
        /// Returns "Success# Attribute Deleted SuccessFully" on success; otherwise, returns an error message.
        /// </returns>
        [HttpPost]
        public async Task<string> DeleteAgentAttribute(int agentChannelId)
        {
            string message = string.Empty;
            try
            {
                var agent = await wAAgentService.DeletedAttributeByIdAsync(agentChannelId);
                message = "Success# Attribute Deleted SuccessFully";
                return message;
            }
            catch (Exception ex)
            {
                ErrorNotification("Error#" + ex.Message);
                return message;
            }
        }

        #region On hold by zeni madam
        /// <summary>
        /// Author :  Nisha
        /// This method Login user
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="model"></param>
        /// <param name="returnUrl"></param>
        /// <returns></returns>
        //[HttpPost]
        //public async Task<IActionResult> LoginAsUser(int userId, SignInModel model, string? returnUrl)
        //{
        //    if (userId == 0)
        //    {
        //        return Json(new { returnUrl = "", message = "User not found." }); 
        //    }
        //    else
        //    {
        //        returnUrl = string.IsNullOrEmpty(returnUrl) ? "" : returnUrl;
        //        // Get agent info
        //        WAAgents agent = await wAAgentService.GetAgentInfo(userId);
        //        if (agent == null)
        //        {
        //            return Json(new { returnUrl = "", message = "Agent not found." });
        //        }

        //        // Decrypt password before validation
        //        //string encryptedPassword = dataCryptography.Encrypt(agent.Password);
        //        //agent.Password = encryptedPassword;

        //        // Validate agent credentials
        //        var loginResult = await wAAgentService.ValidateAgents(agent.AgentName, agent.Password, out Users user);
        //        if (loginResult != UserLoginResults.Successful)
        //        {
        //            return Json(new { returnUrl = "", message = $"Invalid login attempt. {loginResult}" });
        //        }

        //        //sign out existing user
        //        await authService.SignOutAsync();
        //        // Sign in the selected agent user
        //        User logingUser = MappingExtensions.MapTo<Users, User>(user);

        //        await authService.SignInAsync(logingUser, model.RememberMe);

        //        //sign in new user (searched user)
        //        await authService.SignInAsync(logingUser, model.RememberMe);
        //        // Set redirect URL
        //        returnUrl = Url.Action("Index", "ProductsHome") ?? "";

        //        // Capture request details
        //        var context = httpContextAccessor?.HttpContext?.Request;
        //        if (context != null)
        //        {
        //            var ipAddress = context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown IP";
        //            var userAgent = context.Headers["User-Agent"].FirstOrDefault() ?? "Unknown User Agent";

        //            var browserInfo = $"User-Agent={userAgent};\n" +
        //                              $"Scheme={context.Scheme};\n" +
        //                              $"Path={context.Path};\n" +
        //                              $"Method={context.Method};\n";

        //            nLogService.Info($"Login As User From {User?.Identity?.Name} | Impersonated UserId: {userId} | IP: {ipAddress} | Browser Info: {browserInfo}",
        //                             typeof(AgentListController));
        //        }
        //        return Json(new { returnUrl = returnUrl, message = "User login successful." });
        //    }
        //}
        #endregion

        #endregion
    }
}
