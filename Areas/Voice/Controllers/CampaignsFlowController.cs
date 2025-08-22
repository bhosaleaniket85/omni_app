using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using Org.BouncyCastle.Asn1.Cmp;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class CampaignsFlowController(ICampaignFlowService voiceCampaignFlowService, ICampaignNodeFlowService campaignNodeFlowService, IWorkContext workContext) : BaseController
    {
        /// <summary>
        /// Author :  Roshni
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Author :  Roshni
        /// This Method Get List Using Default grid list method from VoiceCampaignFlows Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="VoiceCampaignName"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns></returns>
        [HttpGet]
        public virtual async Task<IActionResult> CampaignFlowList(string VoiceCampaignName = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            var user = workContext.CurrentUser;
            if (!string.IsNullOrEmpty(VoiceCampaignName))
                searchKeyValue.Add("CampaignFlowName", VoiceCampaignName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "CampaignFlowId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            string where = "";
            where = $"UserId = {user.UserId}";

            DataSourceResult result = await voiceCampaignFlowService.GetListForGrid(request, where);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }
        /// <summary>
        /// Author :  Roshni
        /// Get VoiceCampaignFlowId from VoiceCampaignFlows Table
        /// </summary>
        /// <param name="VoiceCampaignFlowId"></param>
        /// <returns></returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetCampaignFlow(int CampaignFlowId)
        {
            CampaignsFlow model = await voiceCampaignFlowService.GetByIdAsync(CampaignFlowId);
            return PartialView("_AddOrEditCampaignFlow", model);
        }
        /// <summary>
        /// Author :  Roshni
        /// This Method Add or Edit VoiceCampaignFlows
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditCampaignFlow(CampaignsFlow model)
        {
            if (!string.IsNullOrWhiteSpace(model.CampaignFlowName))
            {
                try
                {
                    var user = workContext.CurrentUser;
                    if (model.CampaignFlowId == 0)
                    {
                        if (!await voiceCampaignFlowService.IsVoiceCampaignFlowExistsAsync(model.CampaignFlowName.Trim()))
                        {
                            CampaignsFlow objCampaignFlow = new CampaignsFlow
                            {
                                CampaignFlowName = model.CampaignFlowName.Trim(),
                                Status = model.Status,
                                CampaignFlowType = model.CampaignFlowType,
                                UserId = user.UserId,
                                CreatedOn = DateTime.Now,
                                ModifiedOn = DateTime.Now,
                                CampaignToken = UniqueIntGuid.HexUniqueId,
                                TriggerCondition = 0,
                                FlowData = ""
                            };
                            await voiceCampaignFlowService.AddAsync(objCampaignFlow);
                            return Json(new { success = true, message = "VoiceCampaignFlow Added Successfully." });
                        }
                        else
                        {
                            return Json(new { success = false, message = "Campaign FlowName Already Exist, Use Diffferent CampaignName!" });
                        }
                    }
                    else
                    {
                        var campaignFlows = await voiceCampaignFlowService.GetByIdAsync(model.CampaignFlowId);
                        if (campaignFlows != null)
                        {
                            campaignFlows.CampaignFlowName = model.CampaignFlowName.Trim();
                            campaignFlows.Status = model.Status;
                            campaignFlows.ModifiedOn = DateTime.Now;
                            await voiceCampaignFlowService.UpdateAsync(campaignFlows);
                        }
                        else
                        {
                            return Json(new { success = false, message = "Campaign FlowName Already Exist, Use Diffferent CampaignName!" });
                        }
                        return Json(new { success = true, message = "CampaignFlow Updated Successfully." });
                    }
                }
                catch (Exception ex)
                {
                    ErrorNotification(ex.Message);
                    return Redirect("Index");
                }
            }
            else
            {
                ErrorNotification("CampaignName Can't be Blank !!", true);
                return RedirectToAction("Index");
            }
        }
        /// <summary>
        /// Author :  Roshni
        /// Delete VoiceCampaignFlowId from VoiceCampaignFlows Table
        /// </summary>
        /// <param name="VoiceCampaignFlowId"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteCampaignFlow(int VoiceCampaignFlowId)
        {
            try
            {
                var nodesResult = await campaignNodeFlowService.DeleteCampaignNodeFlowsbyBotIdAsync(VoiceCampaignFlowId, workContext.CurrentUser.UserId);
                var result = await voiceCampaignFlowService.DeleteAsync(VoiceCampaignFlowId); // deleted from VoicePlans table

                if (result != 0)
                {
                    return Json(new { success = true, message = "CampaignFlow Deleted SuccessFully !!" });
                }
                else
                {
                    return Json(new { success = false, message = "Occured while we are deleting CampaignFlow !!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
