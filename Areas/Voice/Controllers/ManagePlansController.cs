using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize(Roles =RoleNames.Admin)]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class ManagePlansController(IPlanDetailService planDetailService) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from PlanDetails Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="planName"></param>
        /// <param name="productId"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return Plans List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> PlansDetailsList(string planName = "", string productId = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(planName))
                searchKeyValue.Add("PlanName", planName);
            if (!string.IsNullOrEmpty(productId))
                searchKeyValue.Add("ProductId", productId);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "PlanId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await planDetailService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Mayuri
        /// Get PlanDetailByPlanId from PlanDetails Table
        /// </summary>
        /// <param name="planId"></param>
        /// <returns></returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetPlanDetails(int planId)
        {
            PlanDetails model = await planDetailService.GetByIdAsync(planId);
            return PartialView("_AddOrEditPlanDetail", model);
        }
        /// <summary>
        /// Author :  Mayuri
        /// This Method Add or Edit PlanDetails
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditPlanDetails(PlanDetails model)
        {
            if (!string.IsNullOrWhiteSpace(model.PlanName))
            {
                try
                {
                    if (model.PlanId == 0)
                    {
                        if (!await planDetailService.IsPlanExistsAsync(model.PlanName.Trim()))
                        {
                            PlanDetails objPlan = new PlanDetails
                            {
                                PlanName = model.PlanName,
                                Status = model.Status,
                                ProductId = model.ProductId,
                                ModifyDate = DateTime.Now,
                                Pulse = model.Pulse,
                                PulseCredit = model.PulseCredit,
                                PlanType = model.PlanType,
                                Validity = model.Validity,
                                Price = model.Price,
                                FreeInboundCredit = model.FreeInboundCredit
                            };
                            var voicePlanData = await planDetailService.AddAsync(objPlan);
                            int PlanId = Convert.ToInt32(voicePlanData);

                            //var asteriskServerList = await asteriskServerService.GetAllActiveAsteriskServersAsync();
                            //if (asteriskServerList != null)
                            //{
                            //    foreach (var item in asteriskServerList)
                            //    {
                            //        PlansInServer newPlan = new PlansInServer
                            //        {
                            //            ServerId = item.AsteriskServerId,
                            //            PlanId = VoicePlanId
                            //        };
                            //        await voicePlanService.AddAsync(newPlan);
                            //    }
                            //}
                            //else
                            //{
                            //    ErrorNotification("There is no Asterisk Servers in database, please enter Asterisk Server details!", true);
                            //    return RedirectToAction("Index");
                            //}
                            return Json(new { success = true, message = "Plan Added Successfully." });
                        }
                        else
                        {
                            return Json(new { success = false, message = "Plan Name Already Exist, Use Diffferent Plan Name!" });
                        }
                    }
                    else
                    {
                        var objPlan = await planDetailService.GetByIdAsync(model.PlanId);
                        if (objPlan != null)
                        {
                            objPlan.PlanName = model.PlanName;
                            objPlan.Status = model.Status;
                            objPlan.ProductId = model.ProductId;
                            objPlan.ModifyDate = DateTime.Now;
                            objPlan.Pulse = model.Pulse;
                            objPlan.PulseCredit = model.PulseCredit;
                            objPlan.PlanType = model.PlanType;
                            objPlan.Validity = model.Validity;
                            objPlan.Price = model.Price;
                            objPlan.FreeInboundCredit = model.FreeInboundCredit;
                            await planDetailService.UpdateAsync(objPlan);
                        }
                        return Json(new { success = true, message = "Plan Updated Successfully." });
                    }
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = ex.Message });
                }
            }
            else
            {
                return Json(new { success = false, message = "PlanName Can't be Blank !!" });
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// Delete PlanDetailByPlanId from PlanDetails Table
        /// </summary>
        /// <param name="planId"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeletePlanDetails(int planId)
        {
            string message = string.Empty;
            try
            {
                //var PlansInServerData = await voicePlanService.GetPlanId(voicePlanId);
                //int PlanId = PlansInServerData.PlanId;

                //var res = await voicePlanService.Delete(PlanId); // deleted from PlansInServer table
                var result = await planDetailService.DeleteAsync(planId); // deleted from VoicePlans table

                if (result != 0)
                {
                    message = "Success#  Plan Details Deleted SuccessFully !!";
                    return Json(new { success = true, message = message });
                }
                else
                {
                    message = "Error# Occured while we are deleting plan !!";
                    return Json(new { success = false, message = message });
                }
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Json(new { success = true, message = message });
            }
        }
    }
}
