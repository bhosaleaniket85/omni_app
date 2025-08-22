using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class SMPPClientController(IWorkContext workContext, IRoutingService routingService, ISmppClientService smppClientService, ISenderIdService senderIdServices) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return PartialView();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from SmppClients Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="">filter </param>
        /// <returns>Return SmppClients List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> SMPPClientList(int page = 1, int? rows = null, string SmppClientId = "")
        {
            var user = workContext.CurrentUser;
            if (user != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(SmppClientId))
                    searchKeyValue.Add("SmppClientId", SmppClientId);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "SmppClientId", ColumnValue = 0 });

                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await smppClientService.GetListForGrid(request);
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

        /// <summary>
        /// Author :  Nisha
        /// Get SmppClients Detail By senderUserId from SmppClients Table
        /// </summary>
        /// <param name="senderUserId"></param>
        /// <returns>Return SmppClients Detail Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetSMPPClientList(int senderUserId)
        {
            SenderIds model = await senderIdServices.GetByIdAsync(senderUserId);
            return PartialView("_AddOrEditSMPPClient", model);
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Add SmppClients Detail in SmppClients Table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditSMPPClient(SmppClients model)
        {
            try
            {
                var user = workContext.CurrentUser;
                model.UserId = user.UserId;
                if (user.RoleId == (int)EnumUserRoles.Admin)
                {
                    model.Status = (int)SenderIdTemplateStatusType.Approved;
                }
                if (model.SmppClientId == 0)
                {
                    await smppClientService.AddAsync(model);
                    SuccessNotification("SMPP Client Added Successfully.", true);
                    return PartialView("Index");
                }
                else
                {
                    await smppClientService.UpdateAsync(model);
                    SuccessNotification("SMPP Client Edited Successfully.", true);
                    return PartialView("Index");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return PartialView("Index");
            }
            return View();
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Delete SmppClients Detail from SmppClients Table
        /// </summary>
        /// <param name="smppClientId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteSMPPClient(int smppClientId)
        {
            // int userId = (int)HttpContext.Session.GetInt32("UserId");
            try
            {
                if (smppClientId == 0)
                {
                    ErrorNotification("SmppClientI not found.", true);
                }
                else
                {
                    await smppClientService.DeleteAsync(smppClientId);
                    SuccessNotification("WhiteList Number Deleted Successfully.", true);
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message, true);
                return RedirectToAction("Index");
            }
        }
    }
}
