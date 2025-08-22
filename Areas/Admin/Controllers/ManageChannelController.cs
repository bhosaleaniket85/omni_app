using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    /// <summary>
    /// Author : [Amey]
    /// Controller responsible for managing channels.
    /// </summary>

    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class ManageChannelController(IManageChannelService manageChannelService, IWorkContext workContext) : BaseController
    {
        /// <summary>
        /// Default action for managing channels.
        /// </summary>
        // GET: /Admin/ManageChannel/Index
        public IActionResult Index()
        {
            return View();
        }


        /// <summary>
        /// Author : [Amey]
        /// Retrieves a paginated list of channels based on the DataSourceRequest parameters.
        /// </summary>
        /// <param name="Channel">The channel name for filtering.</param>
        /// <param name="page">The page number for pagination.</param>
        /// <param name="rows">The number of rows per page.</param>
        /// <returns>Returns a paginated list of channels.</returns>
        [HttpGet]
        public virtual async Task<IActionResult> ChannelList(string Channel = "", Int32 page = 1, Int32? rows = null)
        {
            var userId = workContext.CurrentUser.UserId;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(Channel))
                searchKeyValue.Add("Channel", Channel);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.GreaterThen, Column = "ChannelId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await manageChannelService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }


        /// <summary>
        /// Author : [Amey]
        /// Handles the addition or modification of a channel.
        /// </summary>
        /// <param name="model">The channel model to add or edit.</param>
        /// <returns>Returns a redirect to the Index action.</returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditChannel(Channels model)
        {
            try
            {
                int channelId = model.ChannelId;
                var userId = workContext.CurrentUser.UserId;
                if (channelId == 0)
                {
                    Channels objChannel = new Channels
                    {
                        ChannelId = model.ChannelId,
                        Channel = model.Channel,
                        Status = model.Status,
                        LastModifyDate = DateTime.Now,
                        Remarks = model.Remarks,
                    };
                    await manageChannelService.AddAsync(objChannel);
                    return Json(new { success = true, message = "Channel Added Successfully." });
                }
                else
                {
                    var objChannel = await manageChannelService.GetByIdAsync(channelId);
                    if (objChannel != null)
                    {
                        objChannel.ChannelId = model.ChannelId;
                        objChannel.Channel = model.Channel;
                        objChannel.Status = model.Status;
                        objChannel.LastModifyDate = DateTime.Now;
                        objChannel.Remarks = model.Remarks;
                        await manageChannelService.UpdateAsync(objChannel);
                    }
                    return Json(new { success = true, message = "Channel Updated Successfully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        /// <summary>
        /// Author : [Amey]
        /// Deletes a channel with the specified channelId.
        /// </summary>
        /// <param name="channelId">The ID of the channel to delete.</param>
        /// <returns>Returns a success message.</returns>
        public async Task<IActionResult> DeleteChannel(int channelId)
        {
            try
            {
                var result = manageChannelService.DeleteAsync(channelId).Result;
                if (result != 0)
                {
                    return Json(new { success = true, message = "Channel Deleted SuccessFully !!" });
                }
                else
                {
                    return Json(new { success = false, message = "Occured while we are deleting Channel !!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });

            }
        }
       

        /// <summary>
        /// Author : [Amey]
        /// Retrieves a specific channel for editing.
        /// </summary>
        /// <param name="channelId">The ID of the channel to retrieve.</param>
        /// <returns>Returns a partial view for editing the channel.</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetChannelById(int channelId)
        {
            var model = await manageChannelService.GetByIdAsync(channelId);
            return PartialView("_AddEditChannel", model);
        }


    }
}
