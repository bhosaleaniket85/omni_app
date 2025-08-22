using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NLog.Filters;
using NonFactors.Mvc.Lookup;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.Admin)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class WhiteListSenderIdController(IWhiteListedSenderIdService whiteListedSenderIdService,IDbService dbService,IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="SenderId">SenderId</param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetwhitelistSenderid(int page = 1, int? rows = null, string SenderId = "")
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(SenderId))
                searchKeyValue.Add("SenderId", SenderId);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "WhiteListedSenderId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await whiteListedSenderIdService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Delete data from database table WhiteListedSenderIds by WhiteListedSenderId
        /// </summary>
        /// <param name="WhiteListedSenderId">WhiteListedSenderId</param>  
        /// <returns></returns>
        public async Task<IActionResult> DeleteWhiteListSenderId(int WhiteListedSenderId)
        {
            string message = string.Empty;
            try
            {
                var senderid = whiteListedSenderIdService.DeleteAsync(WhiteListedSenderId).Result;
                message = "Success# WhiteListedSenderId Deleted SuccessFully !!";
                //return message;
                return Json(new { success = true, message = message });
            }
            catch (Exception ex)
            {
                //ErrorNotification("Error#" + ex.Message);
                return Json(new { success = true, message = "Error#" + ex.Message });

            }
            //return message;
        }






        /// <summary>
        /// Author :  Dhiraj
        /// fetch data from database table WhiteListedSenderIds and fill data in model while edit by WhiteListedSenderId
        /// </summary>
        /// <param name="WhiteListedSenderId">WhiteListedSenderId</param>  
        /// <returns>WhiteListedSenderIds model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetWhiteList(int WhiteListedSenderId)
        {
            Viewwhitelistedsenderid model = await whiteListedSenderIdService.GetById(WhiteListedSenderId);
            return PartialView("_AddEditWhiteListSenderId", model);
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Perform Add or edit Action for database table WhiteListedSenderId
        /// </summary>
        /// <param name="IFormCollection form"></param>  
        /// <returns>WhiteListedSenderId model</returns> 
        [HttpPost]
        public async Task<IActionResult> AddOrEditWhiteListSenderId(Viewwhitelistedsenderid model)
       {
            var user = workContext.CurrentUser;
            try
            {
                var userEntity = await whiteListedSenderIdService.GetuseridByNameAsync(model.UserName);
                if (model.SenderId.Trim().Contains(","))
                {
                  
                      List<string> senderIdList = new List<string>();
                      senderIdList = model.SenderId.Trim().Split(',').ToList();
                      foreach (var senderId in senderIdList)
                      {
                        WhiteListedSenderids objwhiteList = new WhiteListedSenderids
                        {
                            SenderId = senderId,
                            UserId = userEntity.UserId,
                        };

                        if (!await whiteListedSenderIdService.CheckWhiteListSenderIdIsExist(senderId.Trim(), userEntity.UserId))
                        {
                            if (senderId.Trim().Length < 3 || senderId.Trim().Length > 7)
                            {
                                //ErrorNotification("SenderId Length Must Be Between 3-7", true);
                                return Json(new { success = false, message = "SenderId Length Must Be Between 3-7" });
                            }
                            else
                            {
                                await whiteListedSenderIdService.AddAsync(objwhiteList);
                            }
                        }
                        else
                        {
                            //ErrorNotification("SenderId already Whitelisted in " + userEntity.UserName, true);
                            return Json(new { success = false, message = "SenderId already Whitelisted in " + userEntity.UserName });

                        }
                    }
                    //SuccessNotification("WhiteListSenderId Added Successfully.", true);
                    return Json(new { success = true, message = "WhiteListSenderId Added Successfully."});

                    //return RedirectToAction("Index");
                    
             }
                else
                {
                    if (model.WhiteListedSenderId == 0)
                    {
                        if (model.SenderId.Length <3 || model.SenderId.Length > 7)
                        {
                            //ErrorNotification("SenderId Length Must Be Between 3-7", true);
                            //return RedirectToAction("Index");
                            return Json(new { success = false, message = "SenderId Length Must Be Between 3-7" });

                        }
                        if (!await whiteListedSenderIdService.CheckWhiteListSenderIdIsExist(model.SenderId.Trim(), userEntity.UserId))
                        {
                            WhiteListedSenderids objwhiteList = new WhiteListedSenderids
                            {
                                SenderId = model.SenderId,
                                UserId = userEntity.UserId,
                            };
                            await whiteListedSenderIdService.AddAsync(objwhiteList);
                            //SuccessNotification("WhiteListSenderId Added Successfully.", true);
                            return Json(new { success = true, message = "WhiteListSenderId Added Successfully." });

                        }
                        else
                        {
                            //ErrorNotification("SenderId already Whitelisted in " + user.UserName, true);
                            return Json(new { success = false, message = "SenderId already Whitelisted in " + user.UserName });
                        }
                    }
                        else
                        {
                        if (model.SenderId.Length < 3 || model.SenderId.Length > 7)
                        {
                            //ErrorNotification("SenderId Length Must Be Between 3-7", true);
                            //return RedirectToAction("Index");
                            return Json(new { success = false, message = "SenderId Length Must Be Between 3-7" });
                        }
                        var objContent = await whiteListedSenderIdService.GetByIdAsync(model.WhiteListedSenderId);
                        if (objContent != null)
                        {
                            if (!await whiteListedSenderIdService.CheckWhiteListSenderIdIsExist(model.SenderId, userEntity.UserId))
                            {
                                objContent.WhiteListedSenderId = model.WhiteListedSenderId;
                                objContent.SenderId = model.SenderId;
                                objContent.UserId = userEntity.UserId;
                                await whiteListedSenderIdService.UpdateAsync(objContent);
                            }
                            else
                            {
                                //ErrorNotification("SenderId already Whitelisted in " + user.UserName, true);
                                //return RedirectToAction("Index");
                                return Json(new { success = false, message = "SenderId already Whitelisted in " + user.UserName });
                            }
                        }
                        //SuccessNotification("WhiteListSenderId  Updated Successfully.", true);
                        //return RedirectToAction("Index");
                        return Json(new { success = true, message = "WhiteListSenderId  Updated Successfully." });
                    }
                }
            }
            catch (Exception ex)
            {
                //ErrorNotification(ex.Message);
                //return Redirect("Index");
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author :  Dhiraj
        /// User AutoComplete
        /// </summary>
        [HttpGet]
        public JsonResult People(LookupFilter filter) //AutComplete
        {
            UserLookup lookup = new UserLookup(dbService , workContext);
            lookup.Filter = filter;
            return Json(lookup.GetData());
        }
    }
}
