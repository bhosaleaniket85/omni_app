using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.IVR.Controllers
{
    [Authorize]
    [Area("IVR")]
    [Route("[area]/[controller]/[action]")]
    public class RemarksController(IRemarksService remarksService, IWorkContext workContext) : BaseController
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
        /// This Method Get List Using Default grid list method from Remarks Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="remarkName"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return CallingChannels List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> RemarksList(string userId = "", string remarkName = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(userId))
                searchKeyValue.Add("UserId", userId);
            if (!string.IsNullOrEmpty(remarkName))
                searchKeyValue.Add("RemarkName", remarkName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "RemarkId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await remarksService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Mayuri
        /// Get RemarksDetailByRemarkId from Remarks Table
        /// </summary>
        /// <param name="remarkId"></param>
        /// <returns>Return RemarkDetails Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetRemark(int remarkId)
        {
            Remarks model = await remarksService.GetByIdAsync(remarkId);
            return PartialView("_AddOrEditRemark", model);
        }
        /// <summary>
        /// Author :  Mayuri
        /// This Method Add or Edit Remark
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddUpdateRemarksData(Remarks model)
        {
            try
            {
                var user = workContext.CurrentUser;
                if (model.RemarkId == 0)
                {
                    if (!await remarksService.IsRemarkNameExistByUserId(model.RemarkName, user.UserId))
                    {
                        Remarks objRemark = new Remarks
                        {
                            UserId = user.UserId,
                            ProductId = model.ProductId,
                            RemarkName = model.RemarkName,
                            RemarkDate = DateTime.Now,
                            Status = model.Status
                        };
                        await remarksService.AddAsync(objRemark);
                        return Json(new { success = true, message = "Remark Added Successfully." });
                    }
                    else
                    {
                        return Json(new { success = false, message = "RemarkName already exists!.." });
                    }
                }
                else
                {
                    var objRemark = await remarksService.GetByIdAsync(model.RemarkId);
                    if (objRemark != null)
                    {
                        objRemark.UserId = user.UserId;
                        objRemark.ProductId = model.ProductId;
                        objRemark.RemarkName = model.RemarkName;
                        objRemark.RemarkDate = DateTime.Now;
                        objRemark.Status = model.Status;
                        await remarksService.UpdateAsync(objRemark);
                    }
                    return Json(new { success = true, message = "Remark Updated Successfully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// Delete RemarkDetailsByRemarkId from Remarks Table
        /// </summary>
        /// <param name="remarkId"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteRemark(int remarkId)
        {
            try
            {               
                var result = await remarksService.DeleteAsync(remarkId);
                if (result != 0)
                {
                    return Json(new { success = true, message = "Remark Deleted SuccessFully !!" });
                }
                else
                {
                    return Json(new { success = false, message = "Error# Occured while we are deleting Remark !! " });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message ="Error# "+ ex.Message });
            }
        }
    }
}
