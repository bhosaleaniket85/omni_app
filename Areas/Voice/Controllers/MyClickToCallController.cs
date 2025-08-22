using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class MyClickToCallController(IIVRCampaignService iVRCampaignService, ICTCUserCampaignService cTCUserCampaignService, IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public virtual async Task<IActionResult> MyClickToCallList(int page = 1, int? rows = null, string CTCUserCampaignId = "")
        {
            var currentuser = workContext.CurrentUser;
            if (currentuser != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(CTCUserCampaignId))
                    searchKeyValue.Add("CTCUserCampaignId", CTCUserCampaignId);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                //if ((EnumUserRoles)currentuser.RoleId == EnumUserRoles.Admin)
                //{
                //    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = "0" });
                //}
                //else 
                if ((EnumUserRoles)currentuser.RoleId == EnumUserRoles.Reseller)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = $"(ParentId = {currentuser.UserId} OR UserId = {currentuser.UserId})" });
                }
                else if ((EnumUserRoles)currentuser.RoleId == EnumUserRoles.User)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = currentuser.UserId });
                }

                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await iVRCampaignService.GetC2CCampaignInfoListForGrid(request);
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
                return PartialView("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteMyCTCCampaign(int cTCUserCampaignId)
        {
            try
            {
                var result = await iVRCampaignService.DeleteCTCCamapigndata(cTCUserCampaignId);
                if (result != 0)
                {
                    TempData["SuccessMsg"] = "MyCTCCampaign Deleted Successfully.";
                    return Json(new { success = true, message = "MyCTCCampaign deleted successfully." });
                }
                else
                {
                    TempData["ErrorMsg"] = "Error occurred while deleting!";
                    return Json(new { success = false, message = "Deletion failed." });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = ex.Message;
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetCTCCampaignData(int cTCUserCampaignId)
        {
            Viewctcusercampaign campaign = await cTCUserCampaignService.GetCtcUserCampaignById(cTCUserCampaignId);

            if (campaign == null)
                return NotFound();

            return Json(campaign);
        }
        public async Task<IActionResult> EditMyCTCCampaign(Viewctcusercampaign model)
        {
            var user = workContext.CurrentUser;

            if (model.CTCUserCampaignId > 0)
            {
                var ctcUserCampaign = await cTCUserCampaignService.GetByIdAsync(model.CTCUserCampaignId);
                if (ctcUserCampaign != null)
                {
                    ctcUserCampaign.CampaignName = model.CampaignName;
                    ctcUserCampaign.Status = model.Status;
                    ctcUserCampaign.PriNumberId = model.PriNumberId;
                    ctcUserCampaign.UserId = model.UserId;
                    ctcUserCampaign.IsNotificationEnable = model.IsNotificationEnable;
                    ctcUserCampaign.IsWebHookEnable = model.IsWebHookEnable;
                    ctcUserCampaign.WebHookUrl = model.WebHookUrl;
                    ctcUserCampaign.NotifyOnCallStatus = model.NotifyOnCallStatus;
                    ctcUserCampaign.CTCAutoReplyApi = model.CTCAutoReplyApi;
                    ctcUserCampaign.CTCAutoReplyMessage = model.CTCAutoReplyMessage;
                    ctcUserCampaign.NotifyOnCallStatus = model.NotifyOnCallStatus;
                    ctcUserCampaign.AgentAllowed = model.AgentAllowed;

                    await cTCUserCampaignService.Updatedata(ctcUserCampaign);
                    return Json(new { success = true, message = "MyCTC Campaign updated successfully." });
                }
                else
                {
                    return Json(new { success = false, message = "MyCTC Campaign not found." });
                }
            }
            else
            {
                var newCampaign = new CtcUserCampaign
                {
                    CampaignName = model.CampaignName,
                    UserId = user.UserId,
                    Status = model.Status,
                    PriNumberId = model.PriNumberId,
                    IsNotificationEnable = model.IsNotificationEnable,
                    CTCAutoReplyApi = model.CTCAutoReplyApi,
                    CTCAutoReplyMessage = model.CTCAutoReplyMessage,
                    IsWebHookEnable = model.IsWebHookEnable,
                    WebHookUrl = model.WebHookUrl,
                    NotifyOnCallStatus = model.NotifyOnCallStatus,
                    AgentAllowed = model.AgentAllowed,
                    IsSoftDeleted = false
                };

                await cTCUserCampaignService.AddAsync(newCampaign);
                return Json(new { success = true, message = "MyCTC Campaign created successfully." });
            }
        }

    }

}
