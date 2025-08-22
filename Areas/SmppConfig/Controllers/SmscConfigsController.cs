using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.SmppConfig.Controllers
{
    /// <summary>
    /// Author :  Zeni
    /// Smsc is equal to smpp servers
    /// </summary>
    [Authorize(Roles =RoleNames.Admin)]
    [Area("SmppConfig")]
    [Route("[area]/[controller]/[action]")]
    public class SmscConfigsController(ISmppServersService smppServersService) : BaseController
    {
        public async Task<ActionResult> Index()
        {
            return View();
        }
        #region Grid Data
        /// <summary>
        ///  Author :  Zeni
        /// Default grid list method return list of data to mvc grid
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="ServerIP">filter ServerIP</param>
        /// <param name="SmppServerPort">filter data for SmppServerPort</param>
        /// <returns>Grid list of records</returns>
        /// </summary>
        [HttpGet]
        public virtual async Task<IActionResult> ServerList(string ServerIP = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(ServerIP))
                searchKeyValue.Add("ServerIP", ServerIP);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "SmppServerId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await smppServersService.GetListForGrid(request);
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
        /// Author :  Zeni
        /// Delete SmppServer from Database by smppServerId 
        /// </summary>
        /// <param name="smppServerId"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteServer(int smppServerId)
        {
            string message = string.Empty;
            try
            {
                var result = smppServersService.DeleteAsync(smppServerId).Result;
                if (result != 0)
                {
                    //TempData["SuccessMsg"] = "Server Deleted SuccessFully !!";
                    return Json(new { success = true, message = "Server Deleted SuccessFully !!" });
                }
                else
                {
                    //TempData["ErrorMsg"] = "Occured while we are deleting Server !!";
                    return Json(new { success = true, message = "Occured while we are deleting Server !!" });
                }
            }
            catch (Exception ex)
            {
                //TempData["ErrorMsg"] = ex.Message;
                return Json(new { success = true, message = ex.Message });
            }
        }
        /// <summary>
        /// Author :  Zeni
        /// Get SmppServer details by smppServerId 
        /// </summary>
        /// <param name="smppServerId"></param>
        /// <returns></returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetServer(int smppServerId)
        {
            SmppServers model = await smppServersService.GetByIdAsync(smppServerId);
            return PartialView("_AddEditServer", model);
        }

        /// <summary>
        /// Author :  Zeni
        /// This Method Add / Edit SmppServers
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditServer(SmppServers model)
        {
            try
            {
                bool recordExists = false;
                if (model.SmppServerId == 0)
                {
                    var list = smppServersService.GetAllAsync().Result;
                    SmppServers objServer = new SmppServers
                    {
                        ServerIP = model.ServerIP,
                        SmppServerPort = model.SmppServerPort,
                        IsActive = model.IsActive
                    };

                    Parallel.ForEach<SmppServers>(list, (item, state) =>
                    {
                        if (item.ServerIP == objServer.ServerIP && item.SmppServerPort == objServer.SmppServerPort)
                        {
                            recordExists = true;
                            state.Stop();
                        }
                    });
                    if (recordExists)
                    {
                        //WarningNotification("Server Exist with same IP and Port", true);
                        return Json(new { success = false, message = "Server Exist with same IP and Port" });
                        //return RedirectToAction("Index");
                    }
                    else
                    {
                        await smppServersService.AddAsync(objServer);
                        //SuccessNotification("Server Added Successfully.", true);
                        //return RedirectToAction("Index");
                        return Json(new { success = true, message = "Server Added Successfully." });

                    }
                }
                else
                {
                    var objServer = await smppServersService.GetByIdAsync(model.SmppServerId);
                    if (objServer != null)
                    {
                        objServer.ServerIP = model.ServerIP;
                        objServer.SmppServerPort = model.SmppServerPort;
                        objServer.IsActive = model.IsActive;
                        await smppServersService.UpdateAsync(objServer);
                    }
                    //SuccessNotification("Server Updated Successfully.", true);
                    //return RedirectToAction("Index");
                    return Json(new { success = true, message = "Server Updated Successfully." });
                }
            }
            catch (Exception ex)
            {
                //ErrorNotification(ex.Message);
                //return Redirect("Index");
                return Json(new { success = true, message = ex.Message});

            }
        }
        #endregion
    }
}
