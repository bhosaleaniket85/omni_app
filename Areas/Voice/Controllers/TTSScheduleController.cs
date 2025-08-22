using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class TTSScheduleController(ITTSScheduleService tTSScheduleService, IWorkContext workContext) : BaseController
    {/// <summary>
     /// Author :Rahul
     /// </summary>
     /// <returns></returns>
        public IActionResult Index()
        {
            return View();
        }


        [HttpGet]
        public virtual async Task<IActionResult> TTSScheduleReportList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            int ttsCampaignId = Convert.ToInt32(TempData["TtsCampaignId"]);
            var user = workContext.CurrentUser;

            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (user != null)
            {
                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 }
                };
                if (ttsCampaignId != 0)
                {
                    DataSourceFilter dataSourceFilter = new DataSourceFilter
                    {
                        FilterType = FilterType.Equal,
                        Column = "TtsCampaignId",
                        ColumnValue = ttsCampaignId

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
                DataSourceResult result = await tTSScheduleService.GetListForGrid(request);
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


        [HttpPost]
        public async Task<IActionResult> DeleteScheduledTTS(int TtsCampaignId, int UserId)
        {
            string message = string.Empty;
            if (TtsCampaignId > 0)
            {
                try
                {
                    bool result = await tTSScheduleService.DeleteScheduleCampaignByIdAsync(TtsCampaignId, UserId);
                    if (result)
                    {
                        return Json(new { success = true, message = "ScheduledTTS Deleted SuccessFully !!" });
                    }
                    else
                    {
                        return Json(new { success = false, message = "Error Occured while we are deleting ScheduledTTS !!" });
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

        [HttpPost]
        public async Task<IActionResult> TTSScheduleCampaign(int TtsCampaignId, string ScheduleDate, EnumScheduleCampaignStatus Status)
        {
            try
            {
                DateTime parsedDate = DateTime.Now;
                if (!string.IsNullOrEmpty(ScheduleDate))
                {
                    var scheduleCampaign = await tTSScheduleService.GetByIdAsync(TtsCampaignId);

                    if (DateTime.TryParse(ScheduleDate.Trim(), out parsedDate))
                    {
                        if (parsedDate > DateTime.Now)
                        {
                            scheduleCampaign.Status = 0;
                            scheduleCampaign.Error = "";
                            scheduleCampaign.ScheduleDate = parsedDate;
                            await tTSScheduleService.UpdateAsync(scheduleCampaign);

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
