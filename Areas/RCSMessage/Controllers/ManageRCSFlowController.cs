using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Authorize]
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class ManageRCSFlowController(IRCSFlowService rCSFlowService, IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
        #region Grid Data
        /// <summary>
        /// Author :  kinjal
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="FlowName">filter FlowName</param>
        /// <returns>Grid list of records</returns>

        [HttpGet]
        public virtual async Task<IActionResult> RCSFlowList(string FlowName = "", Int32 page = 1, Int32? rows = null)
        {
            var userId = workContext.CurrentUser.UserId;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(FlowName))
                searchKeyValue.Add("FlowName", FlowName);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await rCSFlowService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }
        #endregion

        #region Add/Edit/Delete
        /// <summary>
        /// Author :  kinjal
        /// This Method Add / Edit RCSFlows
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditRCSFlow(RCSFlows model)
        {
            try
            {
                int rCSFlowId = model.RCSFlowId;
                var userId = workContext.CurrentUser.UserId;
                if (rCSFlowId == 0)
                {
                    RCSFlows objFlow = new RCSFlows
                    {
                        FlowName = model.FlowName,
                        UserId = userId,
                        Status = model.Status
                    };
                    await rCSFlowService.AddAsync(objFlow);
                    return Json(new { success = true, message = "RCS Flow Added Successfully." });
                }
                else
                {
                    var objFlow = await rCSFlowService.GetByIdAsync(rCSFlowId);
                    if (objFlow != null)
                    {
                        objFlow.FlowName = model.FlowName;
                        objFlow.Status = model.Status;
                        objFlow.UserId = model.UserId;
                        await rCSFlowService.UpdateAsync(objFlow);
                    }
                    return Json(new { success = true, message = "RCS Flow Updated Successfully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        /// <summary>
        /// Author :  kinjal
        /// Delete RCSFlows from Database by flowId 
        /// </summary>
        /// <param name="flowId"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteFlow(int flowId)
        {
            try
            {
                var flow = rCSFlowService.DeleteAsync(flowId).Result;
                return Json(new {success=true,message = "Flow Deleted SuccessFully !!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author :  kinjal
        /// Get RCSFlows details by flowId 
        /// </summary>
        /// <param name="flowId"></param>
        /// <returns></returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetRCsFlow(int flowId)
        {
            var model = await rCSFlowService.GetByIdAsync(flowId);
            return PartialView("_AddEditRCSFlow", model);
        }
        #endregion
    }
}
