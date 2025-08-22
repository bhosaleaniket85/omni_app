using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Areas.SmppConfig.Models;
using SkiaSharp;
using OmniApp.Domain.Mapper;
using OmniApp.Services.LoggerService;

namespace OmniApp.UI.Areas.SmppConfig.Controllers
{
    [Authorize]
    [Area("SmppConfig")]
    [Route("[area]/[controller]/[action]")]
    public class GatewayErrorCodesController(ISmppErrorCodeService smppErrorCodeService, IWorkContext workContext, ISmppGatewayService smppGatewayService, INLogService nLogService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            List<Gateways> GetActiveGatewaysOnly = await smppGatewayService.GetActiveGatewaysOnlyAsync();
            ViewBag.GatewayList = new SelectList(GetActiveGatewaysOnly, "GatewayId", "GatewayName");
            return View();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from Viewsmpperrorcodewithgateway and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="GatewayId">filter by GatewayId</param>
        /// <param name="ErrorCode">filter by ErrorCode</param>
        /// <param name="CodeStatus">filter by CodeStatus</param>
        /// <returns>Return SmppErrorCode List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> ErrorCodeList(int page, int? rows = null, string GatewayId = "", string ErrorCode = "", string CodeStatus = "")
        {
            var user = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(GatewayId))
                searchKeyValue.Add("GatewayId", GatewayId);
            if (!string.IsNullOrEmpty(ErrorCode))
                searchKeyValue.Add("ErrorCode", ErrorCode);
            if (!string.IsNullOrEmpty(CodeStatus))
                searchKeyValue.Add("CodeStatus", CodeStatus);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            //whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "GatewayId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await smppErrorCodeService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Nisha
        /// Get SmppErrorCode List By SmppErrorCodeId from Viewsmpperrorcodewithgateway
        /// </summary>
        /// <param name="smppErrorCodeId">r</param>
        /// <returns>Return SmppErrorCode List Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetErrorCodes(int smppErrorCodeId)
        {
            Viewsmpperrorcodewithgateway model = await smppErrorCodeService.GetBySmppErrorCodeId(smppErrorCodeId);
            List<Gateways> GetActiveGatewaysOnly = await smppGatewayService.GetActiveGatewaysOnlyAsync();
            ViewBag.GatewayList = new SelectList(GetActiveGatewaysOnly, "GatewayId", "GatewayName");
            return PartialView("_AddEditErrorCode", model);
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method Add or Edit SmppErrorCode
        /// </summary>
        /// <param name="viewModel"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditErrorCodes(Viewsmpperrorcodewithgateway viewModel)
        {
            try
            {
                SmppErrorCodes model = new SmppErrorCodes
                {
                    GatewayId = viewModel.GatewayId,
                    ErrorCode = viewModel.ErrorCode,
                    CodeStatus = viewModel.CodeStatus,
                    IsActive = viewModel.IsActive,
                    RollbackCreditToUser = viewModel.RollbackCreditToUser
                };
                if (viewModel.SmppErrorCodeId == 0)
                {
                    await smppErrorCodeService.AddAsync(model);
                    nLogService.Info("Add error code with GatewayId " + viewModel.GatewayId + " and error code " + viewModel.ErrorCode, typeof(GatewayErrorCodesController));
                    //SuccessNotification("Error Code Added Successfully.", true);
                    return Json(new { success = true, message = "Error Code Added Successfully." });
                }
                else
                {
                    model.SmppErrorCodeId = viewModel.SmppErrorCodeId;
                    await smppErrorCodeService.UpdateAsync(model);
                    //SuccessNotification("Error Code Edited Successfully.", true);
                    return Json(new { success = true, message = "Error Code Edited Successfully." });
                }
                viewModel = MappingExtensions.MapTo<SmppErrorCodes, Viewsmpperrorcodewithgateway>(model);
                //return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                //ErrorNotification(ex.Message);
                return Json(new { success = false, message = ex.Message });
                //return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// Delete SmppErrorCode Detail By smppErrorCodeId from SmppErrorCode Table
        /// </summary>
        /// <param name="smppErrorCodeId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteErrorCodes(int smppErrorCodeId)
        {
            try
            {
                if (smppErrorCodeId == 0)
                {
                    //TempData["ErrorMsg"] = "Error Code not found.";
                    return Json("Error Code not found.");
                }
                else
                {
                    SmppErrorCodes smppErrorCodes = await smppErrorCodeService.GetByIdAsync(smppErrorCodeId);
                    await smppErrorCodeService.DeleteAsync(smppErrorCodeId);
                    nLogService.Info("Delete error code with GatewayId " + smppErrorCodes.GatewayId + " and error code " + smppErrorCodes.ErrorCode, typeof(GatewayErrorCodesController));
                    //TempData["SuccessMsg"] = "Error Code Deleted SuccessFully !!";
                    return Json("Error Code Deleted SuccessFully !!");
                }
            }
            catch (Exception ex)
            {
                //TempData["ErrorMsg"] = "Error found." + ex;
                return Json(new { success = false, message = "Error found." + ex.Message });
                return RedirectToAction("Index");
            }
        }
    }
}