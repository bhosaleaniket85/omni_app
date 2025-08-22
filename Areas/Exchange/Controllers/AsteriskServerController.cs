using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Exchange.Controllers
{
    [Authorize(Roles = RoleNames.Admin)]
    [Area("Exchange")]
    [Route("[area]/[controller]/[action]")]
    public class AsteriskServerController(IAsteriskServerService asteriskServerService) : BaseController
    {
        /// <summary>
        /// Author :  Priyanka
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Author :  Priyanka 
        /// This Method Get List Using Default grid list method from AsteriskServer Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="">filter </param>
        /// <returns>Return AsteriskServer List</returns>
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        [HttpGet]
        public async Task<IActionResult> ManageAsteriskServerList(int page = 1, string? ServerName = "", int? rows = null, int? ServerIpAddress = 0, int? CallerIdPrefix = 0)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(ServerName))
                searchKeyValue.Add("ServerName", ServerName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.GreaterThen, Column = "AsteriskServerId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await asteriskServerService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }

            return PartialView("_IndexGrid", result.Data);
        }
        /// <summary>
        /// Author :  Priyanka
        /// Get AsteriskServerDetailByAsteriskServerlId from AsteriskServer Table
        /// </summary>
        /// <param name="AsteriskServerId"></param>
        /// <returns>Return AsteriskServerDetail Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetAsteriskServer(int AsteriskServerId)
        {
            AsteriskServers model = await asteriskServerService.GetByIdAsync(AsteriskServerId);
            return PartialView("_AddEditAsteriskServer", model);
        }
        /// <summary>
        /// Author :  Priyanka
        /// This Method Add or Edit AsteriskServer
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditAsteriskServer(AsteriskServers model)
        {
            try
            {
                if (model.AsteriskServerId > 0)
                {
                    var asteriskServer = await asteriskServerService.GetByIdAsync(model.AsteriskServerId);
                    if (asteriskServer != null)
                    {
                        asteriskServer.ServerName = model.ServerName;
                        asteriskServer.ServerIpAddress = model.ServerIpAddress;
                        asteriskServer.Status = model.Status;
                        asteriskServer.ServerUserName = model.ServerUserName;
                        asteriskServer.ServerPassword = model.ServerPassword; // Update password here
                        asteriskServer.ServerPort = model.ServerPort;
                        asteriskServer.CallerIdPrefix = model.CallerIdPrefix;
                        asteriskServer.CallingChannel = model.CallingChannel;
                        asteriskServer.TotalDID = model.TotalDID;
                        asteriskServer.SSHKey = model.SSHKey;
                        asteriskServer.ServerApiUrl = model.ServerApiUrl;
                        asteriskServer.Remarks = model.Remarks;

                        await asteriskServerService.UpdateAsync(asteriskServer);
                        return Json(new { success = true, message = "Asterisk Server has been updated successfully." });
                    }
                }
                else
                {
                    if (!await asteriskServerService.IsCallingChannelExistsAsync(model.CallingChannel))
                    {
                        AsteriskServers asteriskServer = new AsteriskServers
                        {
                            ServerName = model.ServerName,
                            ServerIpAddress = model.ServerIpAddress,
                            Status = model.Status,
                            ServerUserName = model.ServerUserName,
                            ServerPassword = model.ServerPassword,
                            ServerPort = model.ServerPort,
                            CallerIdPrefix = model.CallerIdPrefix,
                            CallingChannel = model.CallingChannel,
                            TotalDID = model.TotalDID,
                            SSHKey = model.SSHKey,
                            ServerApiUrl = model.ServerApiUrl,
                            Remarks = model.Remarks,
                        };
                        await asteriskServerService.AddAsync(asteriskServer);
                        return Json(new { success = true, message = "Asterisk Server has been saved successfully." });
                    }
                    else
                    {
                        return Json(new { success = false, message = "CallingChannel already exists!.." });
                    }
                }
                return Json(new { success = false, message = "Model validation failed." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author :  Priyanka
        /// Delete AsteriskServerDetailByAsteriskServerlId from AsteriskServer Table
        /// </summary>
        /// <param name="AsteriskServerId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteAsteriskServer(int AsteriskServerId)
        {
            string message = string.Empty;
            try
            {
                var result = await asteriskServerService.DeleteAsync(AsteriskServerId);
                if (result != 0)
                {
                    message = "Success# AsteriskServer Deleted SuccessFully !!";
                    return Json(new { success = true, message = message });
                }
                else
                {
                    message = "Error# Occured while we are deleting AsteriskServer !!";
                    return Json(new { success = false, message = message });
                }
            }
            catch (Exception ex)
            {
                message = ex.ToString();
                return Json(new { success = false, message = "Error#" + message });
            }
        }
    }
}
