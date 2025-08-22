using OmniApp.Data.DBModels;
using OmniApp.UI.Controllers;
using OmniApp.Domain.WhatsAppModels;
using Microsoft.AspNetCore.Authorization;
using OmniApp.Domain.Mapper;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using Microsoft.AspNetCore.Mvc.Rendering; // Required for SelectListItem
using Dapper;
using OmniApp.Services.RepoServices;
using OmniApp.Domain.WhatsAppModels.WAChatBotModel;
using static OmniApp.Domain.WhatsAppModels.WAChatBotModel.BotEnums;
using OmniApp.Core.Utilities;


namespace OmniApp.UI.Areas.WAMessage.Controllers
{
 
    [Authorize]
    [Area("WAMessage")]
    [Route("[area]/[controller]/[action]")]
    public class WAChatbotFlowController(IWAChatbotFlowsService flowService,IWAChatBotNodeFlowService nodeflowService, IWorkContext workContext, IDbService dbService) : BaseController
    {
        #region  Landing page (Index View)
        /// <summary>
        /// Author: Maimun  
        /// Load chatbot flow list view
        /// </summary>
        public IActionResult Index() => View();

        #endregion  Landing page (Index View)

        # region List of Flows for Grid with Filters
        /// <summary>
        /// Author: Maimun   
        /// Return filtered/paginated flow list for grid.
        /// </summary>
        /// <param name="page">Current page number</param>
        /// <param name="rows">Rows per page</param>
        /// <param name="message">Message text to filter</param>
        /// <returns>Partial view with filtered records</returns>

        [HttpGet]
        public async Task<IActionResult> ChatBotList(int page = 1, int? rows = null, string name = "", string number = "")
        {
            var user = workContext.CurrentUser;
            if (user == null)
                return PartialView("_IndexGrid", new List<WAChatbotFlowModels>());

            var filters = new List<DataSourceFilter>
            {
                new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
            };

            var search = new Dictionary<string, string>();
            if (!string.IsNullOrWhiteSpace(name)) search.Add("BotName", name);
            if (!string.IsNullOrWhiteSpace(number)) search.Add("WABANumber", number);

            var request = new DataSourceRequest
            {
                Page = page,
                Rows = rows ?? 10,
                WhereFilter = filters,
                SearchKeyValue = search
            };

            var result = await flowService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;

            var data = result.Data.Cast<WAChatbotFlows>()
                .Select(f => f.MapTo<WAChatbotFlows, WAChatbotFlowModels>())
                .ToList();

            return PartialView("_IndexGrid", data);
        }

        #endregion List of Flows for Grid with Filters

        #region Load Flow by ID for Add or Edit Modal Partial
        /// <summary>
        /// Author: Maimun  
        /// - Loads chatbot flow data for Add/Edit modal.
        /// - If ID is 0, returns an empty model for creating a new flow.
        /// - If ID is provided, fetches existing flow for editing.
        /// </summary>
        /// <param name="id">Flow ID (0 = new flow, >0 = edit existing)</param>
        /// <returns>Partial view with WAChatbotFlowModels data</returns>
        [HttpGet]
        public async Task<IActionResult> GetFlow(int id)
        {
            var userId = workContext.CurrentUser.UserId;
            var db = dbService.GetWhatsappConnection();

            // Get all channels for the user
            var channels = await db.GetListAsync<WABAChannels>($"WHERE UserId = {userId}");

            var channelOptions = channels.Select(c => new SelectListItem
            {
                Text = c.WABANumber,
                Value = c.WABANumber // only WABANumber in the value
            }).ToList();

            


            WAChatbotFlowModels model;

            if (id == 0)
            {
                // For new flow
                model = new WAChatbotFlowModels
                {
                    WABANumberOptions = channelOptions
                };
            }
            else
            {
                // For editing existing flow
                var entity = await flowService.GetByIdAsync(id);

                model = entity == null ? new WAChatbotFlowModels() :
                         entity.MapTo<WAChatbotFlows, WAChatbotFlowModels>();

                model.WABANumberOptions = channelOptions;

                var selectedChannel = channels.FirstOrDefault(c => c.WABAChannelId == model.WABAChannelId);
                model.WABANumber = selectedChannel?.WABANumber;
                model.WABAChannelId = selectedChannel?.WABAChannelId ?? 0; // Add this line to ensure it's not null

            }

            return PartialView("_AddOrEditFlow", model);
        }

        #endregion Load Flow by ID for Add or Edit Modal Partial

        #region  Add or Update Flow (BotName, WABANumber, etc.)
        /// <summary>
        /// Author: Maimun  
        /// Adds a new chatbot flow or updates an existing one based on the submitted model.
        /// - Validates the selected WABA number and maps it to WABAChannelId.
        /// - Inserts a new flow if WAChatbotFlowId is 0.
        /// - Updates existing flow otherwise.
        /// </summary>
        /// <param name="model">WAChatbotFlowModels containing bot name, WABANumber, status, etc.</param>
        /// <returns>JSON result indicating success or failure with a message</returns>
     
        [HttpPost]
        public async Task<IActionResult> AddOrEditFlow(WAChatbotFlowModels model)
        {
            if (!ModelState.IsValid)
            {
                var errorMessage = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));
                return Json(new { success = false, message = errorMessage });
            }

            try
            {
                var userId = workContext.CurrentUser.UserId;

                // Get user's WhatsApp Business channels
                var channels = await flowService.GetChannelsByUserIdAsync(userId);
                var wabano = model.WABANumber?.Trim();
                var selectedChannel = channels.FirstOrDefault(c =>
                    c.WABANumber.Trim().Equals(wabano, StringComparison.OrdinalIgnoreCase));

                if (selectedChannel == null)
                    return Json(new { success = false, message = "Invalid channel number selected." });

                model.WABAChannelId = selectedChannel.WABAChannelId;

                WAChatbotFlows entity;

                if (model.WAChatbotFlowId == 0)
                {
                    entity = new WAChatbotFlows
                    {
                        BotName = model.BotName,
                        WABANumber = model.WABANumber,
                        WABAChannelId = model.WABAChannelId,
                        Status = model.Status,
                        UserId = userId,
                        CreatedOn = DateTime.Now,
                        ModifiedOn = DateTime.Now,
                        BotToken = UniqueIntGuid.HexUniqueId,
                        TriggerKeywords = "",
                        TriggerCondition = 0,
                        FlowJsonData = ""
                    };

                    await flowService.AddAsync(entity);
                    return Json(new { success = true, message = "Flow added successfully." });
                }

                else
                {
                    // Update existing flow
                    var existing = await flowService.GetByIdAsync(model.WAChatbotFlowId);
                    if (existing == null)
                        return Json(new { success = false, message = "Flow not found for update." });

                    existing.BotName = model.BotName;
                    existing.WABANumber = model.WABANumber;
                    existing.WABAChannelId = model.WABAChannelId;
                    existing.Status = model.Status;
                    existing.ModifiedOn = DateTime.Now;
                    existing.UserId = userId;

                    await flowService.UpdateAsync(existing);
                    return Json(new { success = true, message = "Flow updated successfully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        #endregion  Add or Update Flow (BotName, WABANumber, etc.)

        #region Delete Flow by ID
        /// <summary>
        /// Author: Maimun  
        /// Deletes a chatbot flow based on the provided ID.
        /// Calls the flow service to remove the record from the database.
        /// </summary>
        /// <param name="id">The ID of the chatbot flow to delete</param>
        /// <returns>JSON result indicating success or failure with a message</returns>

        [HttpPost]
        public async Task<IActionResult> DeleteFlow(int id)
        {
            try
            {
                int userId = workContext.CurrentUser.UserId; // Or UserRepository.GetSiteUserId
                var result = await flowService.DeleteFlowAndNodesAsync(id, userId);
                if (result)
                    return Json(new { success = true, message = "Flow deleted successfully." });
                else
                    return Json(new { success = false, message = "Flow not found or already deleted." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Delete failed: {ex.Message}" });
            }
        }

        #endregion Delete Flow by ID

        #region Check Duplicate Flow BotName
        /// <summary>
        /// Author: Maimun  
        /// Checks whether a chatbot flow already exists with the given field and value, excluding the specified ID.
        /// Typically used for validating unique BotName during add/edit operations.
        /// </summary>
        /// <param name="field">The field name to check (e.g., "BotName")</param>
        /// <param name="value">The value to check for duplication</param>
        /// <param name="excludeId">The ID to exclude from the check (useful when editing)</param>
        /// <returns>JSON result indicating whether the value exists</returns>
        [HttpGet]
        public async Task<IActionResult> IsDuplicateFlow(string field, string value, int excludeId)
        {
            if (string.IsNullOrWhiteSpace(field) || string.IsNullOrWhiteSpace(value))
                return Json(new { exists = false });

            var exists = await flowService.ExistsAsync(field, value, excludeId);
            return Json(new { exists });
        }


        #endregion Check Duplicate Flow BotName

        #region Toggle Flow Status (Active/Inactive)
        /// <summary>
        /// Author: Maimun  
        /// Updates the status (active/inactive) of a chatbot flow by its ID.
        /// Typically triggered by a toggle switch in the UI.
        /// </summary>
        /// <param name="id">The ID of the chatbot flow to update</param>
        /// <param name="status">The new status value (1 = active, 0 = inactive)</param>
        /// <returns>JSON result indicating success or failure with an optional message</returns>
        [HttpPost]
        public async Task<JsonResult> UpdateFlowStatus(int id, int status)
        {
            try
            {
                var flow = await flowService.GetByIdAsync(id);
                if (flow == null)
                    return Json(new { success = false, message = "Flow not found." });

                flow.Status = status;
                await flowService.UpdateAsync(flow);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        #endregion Toggle Flow Status (Active/Inactive)
       

    }
}

