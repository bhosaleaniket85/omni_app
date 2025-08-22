using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.IVR.Controllers
{
    [Authorize]
    [Area("IVR")]
    [Route("[area]/[controller]/[action]")]
    public class MSCCodesController(IMSCCodesService mscCodesService) : BaseController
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
        /// This Method Get List Using Default grid list method from MSCCodes Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="series"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return MSCCodes List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> MSCCodesList(string series = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(series))
                searchKeyValue.Add("Series", series);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "MSCCodesId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await mscCodesService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Mayuri
        /// Get MSCCodesDetailByMSCCodesId from MSCCodes Table
        /// </summary>
        /// <param name="mSCCodesId"></param>
        /// <returns>Return MSCCodesDetails Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetMSCCode(int mSCCodesId)
        {
            MSCCodes model = await mscCodesService.GetByIdAsync(mSCCodesId);
            return PartialView("_AddOrEditMSCCode", model);
        }
        /// <summary>
        /// Author :  Mayuri
        /// This Method Add or Edit MSCCode
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddUpdateMSCCodesData(MSCCodes model)
        {
            try
            {
                if (model.MSCCodesId == 0)
                {
                    MSCCodes objMSCCode = new MSCCodes
                    {
                        MSCCodesId = model.MSCCodesId,
                        Series = model.Series,
                        OperatorCode = model.OperatorCode,
                        CircleCode = model.CircleCode,
                        NumberType = model.NumberType
                    };
                    await mscCodesService.AddAsync(objMSCCode);
                    return Json(new { success = true, message = "MSCCode Added Successfully." });
                }
                else
                {
                    var objMSCCode = await mscCodesService.GetByIdAsync(model.MSCCodesId);
                    if (objMSCCode != null)
                    {
                        objMSCCode.Series = model.Series;
                        objMSCCode.OperatorCode = model.OperatorCode;
                        objMSCCode.CircleCode = model.CircleCode;
                        objMSCCode.NumberType = model.NumberType;
                        await mscCodesService.UpdateAsync(objMSCCode);
                    }
                    return Json(new { success = true, message = "MSCCode Updated Successfully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// Delete MSCCodesDetailByMSCCodesId from MSCCodes Table
        /// </summary>
        /// <param name="mSCCodesId"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteMSCCode(int mSCCodesId)
        {
            string message = string.Empty;
            try
            {
                var result = await mscCodesService.DeleteAsync(mSCCodesId);
                if (result != 0)
                {
                    message = "Success# MSCCode Deleted SuccessFully !!";
                    return Json(new { success = true, message = message});

                }
                else
                {
                    message = "Error# Occured while we are deleting MSCCode !!";
                    return Json(new { success = false, message = message });
                }
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Json(new { success = false, message = message});

            }
        }
    }
}

