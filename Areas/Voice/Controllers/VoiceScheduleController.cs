using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.Blazor;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using StackExchange.Profiling.Internal;
using System.Globalization;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    /// <summary>
    /// Schedule Report is used to display Report and Send a Voice automatically at a defined point in time.
    /// </summary>
    ///  [Authorize]
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class VoiceScheduleController(IVoiceScheduleService voiceScheduleService, IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Author :  Priyanka 
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="startDate">startDate from display report</param>
        /// <param name="endDate">endDate to display report</param>
        /// <param name="">filter </param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> VoiceScheduleReportList(int page = 1, int? rows = null, int? voiceCampaignId = null, string startDate = "", string endDate = "")
        {
            int campaignId = voiceCampaignId ?? Convert.ToInt32(TempData["VoiceCampaignId"] ?? 0);
            var user = workContext.CurrentUser;

            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (user != null)
            {
                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };
                if (campaignId != 0)
                {
                    DataSourceFilter dataSourceFilter = new DataSourceFilter
                    {
                        FilterType = FilterType.Equal,
                        Column = "VoiceCampaignId",
                        ColumnValue = campaignId

                    };
                    whereFilter.Add(dataSourceFilter);
                }
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = (rows ?? 10),
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue,
                };
                // Pass the UserId to GetListForGrid method
                DataSourceResult result = await voiceScheduleService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                return PartialView("_IndexGrid", result.Data);
            }
            else
            {
                TempData["ErrorMsg"] = "User Not Found !!";
                return PartialView("_IndexGrid");
            }

        }
        /// <summary>
        /// Author :  Priyanka
        /// Delete ScheduledVoice from ScheduleVoicecampaigns Table by using VoiceCampaignId
        /// </summary>
        /// <param name="VoiceCampaignId"></param>
        /// <param name="UserId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteScheduledVoice(int VoiceCampaignId, int UserId)
        {
            string message = string.Empty;
            if (VoiceCampaignId > 0)
            {
                try
                {
                    bool result = await voiceScheduleService.DeleteScheduleCampaignByIdAsync(VoiceCampaignId, UserId);
                    if (result)
                    {
                        return Json(new { success = true, message = "ScheduledVoice Deleted SuccessFully !!" });
                    }
                    else
                    {
                        return Json(new { success = false, message = "Error Occured while we are deleting ScheduledVoice !!" });
                    }
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "An error occurred: " + ex.Message });
                }
            }
            else
            {
                return Json(new { success = false, message = "Campaign not found !!" });
            }
        }
        /// <summary>
        /// Author :  Priyanka
        /// This Method Schedule a Voice Campaign automatically at a defined point in time.
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> VoiceScheduleCampaign(int VoiceCampaignId, string ScheduleDate, EnumScheduleCampaignStatus Status)
        {
            try
            {
                DateTime parsedDate = DateTime.Now;
                if (!string.IsNullOrEmpty(ScheduleDate))
                {
                    var scheduleCampaign = await voiceScheduleService.GetByIdAsync(VoiceCampaignId);

                    if (DateTime.TryParse(ScheduleDate.Trim(), out parsedDate))
                    {
                        if (parsedDate > DateTime.Now)
                        {
                            scheduleCampaign.Status = 0;
                            scheduleCampaign.Error = "";
                            scheduleCampaign.ScheduleDate = parsedDate;
                            await voiceScheduleService.UpdateAsync(scheduleCampaign);
                            return Json(new { success = true, message = "Schedule updated successfully.." });
                        }
                        else
                        {
                            return Json(new { success = false, message = "ScheduleDate must be after the current date and time. !!" });
                        }
                    }
                    else
                    {
                        return Json(new { success = false, message = "Invalid date format. !!" });
                    }
                }
                else
                {
                    return Json(new { success = false, message = "ScheduleDate can't be blank. !!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred: " + ex.Message });
            }

        }
    }
}
