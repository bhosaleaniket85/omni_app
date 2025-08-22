using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using StackExchange.Profiling.Internal;
using System.Globalization;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    /// <summary>
    /// Schedule Report is used to display Report and Send a message automatically at a defined point in time.
    /// </summary>
    ///  [Authorize]
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class ScheduleCampaignController(IScheduleCampaignService scheduleCampaignService, IWorkContext workContext) : BaseController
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
        /// <param name="">filter </param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> ScheduleReportList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            int scheduleSmsCampaignsId = Convert.ToInt32(TempData["ScheduleSmsCampaignsId"]);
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
                if (scheduleSmsCampaignsId != 0)
                {
                    DataSourceFilter dataSourceFilter = new DataSourceFilter
                    {
                        FilterType = FilterType.Equal,
                        Column = "ScheduleSmsCampaignsId",
                        ColumnValue = scheduleSmsCampaignsId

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
                DataSourceResult result = await scheduleCampaignService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                return PartialView("_IndexGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("_IndexGrid");
            }
        }
        /// <summary>
        /// Author :  Priyanka
        /// Delete ScheduledSms from Schedulesmscampaigns Table
        /// </summary>
        /// <param name="ScheduleSmsCampaignsId"></param>
        /// <returns></returns>

        [HttpPost]
        public async Task<IActionResult> DeleteScheduledSms(int ScheduleSmsCampaignsId)
        {
            string message = string.Empty;
            if (ScheduleSmsCampaignsId > 0)
            {
                try
                {
                    long result = await scheduleCampaignService.DeleteAsync(ScheduleSmsCampaignsId);
                    if (result != 0)
                    {
                        //TempData["SuccessMsg"] = "ScheduledSMS Deleted SuccessFully !!";
                        return Json(new { success = true, message = "ScheduledSMS Deleted SuccessFully !!" });
                    }
                    else
                    {
                        //TempData["ErrorMsg"] = "Error Occured while we are deleting ScheduledSMS !!";
                        return Json(new { success = false, message = "Error Occured while we are deleting ScheduledSMS !!" });
                    }

                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "An error occurred: " + ex.Message });
                    //TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
                }
            }
            else
            {
                return Json(new { success = false, message = "Campaign not found !!" });
                //TempData["ErrorMsg"] = "Campaign not found !!"; 
            }
            //return message;
        }
        /// <summary>
        /// Author :  Priyanka
        /// This Method Schedule a Sms Campaign automatically at a defined point in time.
        /// </summary>
        /// <param name="ScheduleSmsCampaignsId"></param>
        /// <param name="ScheduleDate"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> ScheduleSmsCampaign(int ScheduleSmsCampaignsId, string ScheduleDate)
        {
            string message = string.Empty;
            try
            {
                DateTime parsedDate = DateTime.Now;
                if (!string.IsNullOrEmpty(ScheduleDate))
                {
                    var scheduleCampaign = await scheduleCampaignService.GetByIdAsync(ScheduleSmsCampaignsId);

                    if (DateTime.TryParse(ScheduleDate.Trim(), out parsedDate))
                    {
                        if (parsedDate > DateTime.Now)
                        {
                            scheduleCampaign.CampaignStatus = 0;
                            scheduleCampaign.Error = "";
                            scheduleCampaign.ScheduleDate = parsedDate;
                            await scheduleCampaignService.UpdateAsync(scheduleCampaign);
                            //TempData["SuccessMsg"] = "Schedule updated successfully..\"!!";
                            return Json(new { success = true, message = "Schedule updated successfully..\"!!" });
                        }
                        else
                        {
                            //TempData["ErrorMsg"] = "ScheduleDate must be after the current date and time. !!";
                            return Json(new { success = false, message = "ScheduleDate must be after the current date and time. !!" });
                        }
                    }
                    else
                    {
                        //TempData["ErrorMsg"] = "Invalid date format. !!";
                        return Json(new { success = false, message = "Invalid date format. !!" });
                    }
                }
                else
                {
                    //TempData["ErrorMsg"] = "ScheduleDate can't be blank. !!";
                    return Json(new { success = false, message = "ScheduleDate can't be blank. !!" });
                }

            }
            catch (Exception ex)
            {
                //TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
                return Json(new { success = false, message = "An error occurred: " + ex.Message });
            }
            //return Json(new { success = true });

        }


    }
}
