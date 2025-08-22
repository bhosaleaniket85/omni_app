using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.IVR.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("IVR")]
    [Route("[area]/[controller]/[action]")]

    public class CampaignInfoController(IWorkContext workContext, IDbService dbService , IIVRCampaignService iVRCampaignService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Author :Rahul
        /// It will be used for getting Camapignlist
        /// </summary>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> CampaignInfoList(int page = 1, int? rows = null)
        {
            var user = workContext.CurrentUser;
            var campaignName = HttpContext.Request.Query["CampaignName"].ToString();
            var channelNumber = HttpContext.Request.Query["ChannelNumber"].ToString();
            var userName = HttpContext.Request.Query["UserName"].ToString();
            HttpContext.Session.SetString("campaignName", campaignName);
            HttpContext.Session.SetString("channelNumber", channelNumber);
            HttpContext.Session.SetString("userName", userName);
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (user != null)
            {
                TempData["CampaignName"] = campaignName;
                TempData["ChannelNumber"] = channelNumber;
                TempData["userName"] = userName;
                if (!string.IsNullOrEmpty(campaignName))
                {
                    searchKeyValue.Add("CampaignName", campaignName);
                }  
                if (!string.IsNullOrEmpty(channelNumber))
                {
                    searchKeyValue.Add("ChannelNumber", channelNumber);
                }
                if (!string.IsNullOrEmpty(userName))
                {
                    searchKeyValue.Add("UserName", userName);
                }
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = (rows ?? 10),
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue,
                };

                DataSourceResult result = await iVRCampaignService.GetCampaignInfoListForGrid(request);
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
        /// This method will be used to change status
        /// </summary>
        /// <param name="campaignId"></param>
        /// <param name="statusToUpdate"></param>
        /// <returns></returns>
        [HttpPost]

        public async Task<IActionResult> ChangeStatus(int campaignId, EnumVoiceCampaignStatus statusToUpdate)
        {
            string message = string.Empty;
            try
            {
                var existingCampaignId = await iVRCampaignService.GetStatusById(campaignId);
                if (existingCampaignId != null)
                {
                    switch (statusToUpdate)
                    {
                        case EnumVoiceCampaignStatus.Blocked:
                            //existingCampaignId.Status = (int)EnumCampaignStatus.Running;
                            //await iVRCDRReportService.UpdateStatus(existingCampaignId);
                            break;

                        case EnumVoiceCampaignStatus.Running:
                            existingCampaignId.Status = (int)EnumVoiceCampaignStatus.Running;
                            await iVRCampaignService.UpdateStatus(existingCampaignId);
                            message = "Campaign started successfully.";
                            break;

                        case EnumVoiceCampaignStatus.Stopped:
                            existingCampaignId.Status = (int)EnumVoiceCampaignStatus.Stopped;
                            await iVRCampaignService.UpdateStatus(existingCampaignId);
                            message = "Campaign stopped successfully.";
                            break;

                        default:
                            message = "Invalid status update.";
                            return Json(new { success = false, message });
                    }
                }
                else
                {
                    message = "Error occurred while changing request.";
                    return Json(new { success = false, message });
                }

                return Json(new { success = true, message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


    }
}
