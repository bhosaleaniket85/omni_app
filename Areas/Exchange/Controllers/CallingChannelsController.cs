using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Exchange.Controllers
{
    [Authorize]
    [Area("Exchange")]
    [Route("[area]/[controller]/[action]")]
    public class CallingChannelsController(ICallingChannelsService callingChannelsService) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from CallingChannels Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="callingChannel"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return CallingChannels List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> CallingChannelsList(string callingChannel = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(callingChannel))
                searchKeyValue.Add("CallingChannel", callingChannel);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "CallingChannelId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await callingChannelsService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Mayuri
        /// Get CallingChannelDetailByCallingChannelId from CallingChannels Table
        /// </summary>
        /// <param name="callingChannelId"></param>
        /// <returns>Return CallingChannelDetail Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetCallingChannel(int callingChannelId)
        {
            CallingChannels model = await callingChannelsService.GetByIdAsync(callingChannelId);
            return PartialView("_AddOrEditCallingChannel", model);
        }
        /// <summary>
        /// This Method Add or Edit CallingChannel
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditCallingChannel(CallingChannels model)
        {
            try
            {
                if (model.CallingChannelId == 0)
                {
                    if (!await callingChannelsService.IsCallingChannelExistsAsync(model.CallingChannel))
                    {
                        CallingChannels objChannel = new CallingChannels
                        {
                            CallingChannel = model.CallingChannel,//for CallingChannel names only letters are allowed (e.g., SIP/tatasip/ )
                            IsDefault = model.IsDefault,
                            Status = model.Status,
                            Remarks = model.Remarks
                        };
                        await callingChannelsService.AddAsync(objChannel);
                        SuccessNotification("Calling Channel Added Successfully.", true);
                        return RedirectToAction("Index");
                    }
                    else
                    {
                        ErrorNotification("CallingChannel already exists!..", true);
                        return RedirectToAction("Index");
                    }
                }
                else
                {
                    var objChannel = await callingChannelsService.GetByIdAsync(model.CallingChannelId);
                    if (objChannel != null)
                    {
                        objChannel.CallingChannel = model.CallingChannel;
                        objChannel.IsDefault = model.IsDefault;
                        objChannel.Status = model.Status;
                        objChannel.Remarks = model.Remarks;
                        await callingChannelsService.UpdateAsync(objChannel);
                    }
                    SuccessNotification("Calling Channel Updated Successfully.", true);
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return Redirect("Index");
            }
        }
        /// <summary>
        /// Author :  Mayuri
        /// Delete CallingChannelDetailByCallingChannelId from CallingChannels Table
        /// </summary>
        /// <param name="callingChannelId"></param>
        /// <returns></returns>
        public async Task<string> DeleteCallingChannel(int callingChannelId)
        {
            string message = string.Empty;
            try
            {
                var result = await callingChannelsService.DeleteAsync(callingChannelId);
                if (result != 0)
                {
                    message = "Success# Calling Channel Deleted SuccessFully !!";
                    SuccessNotification(message, true);
                }
                else
                {
                    message = "Error# Occured while we are deleting Calling Channel !!";
                    SuccessNotification(message, true);
                }
            }
            catch (Exception ex)
            {
                message = ex.Message;
                ErrorNotification("Error#" + message);
            }
            return message;
        }
    }
}
