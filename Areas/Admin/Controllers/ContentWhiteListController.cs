using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NonFactors.Mvc.Lookup;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class ContentWhiteListController(IContentWhiteListService contentWhiteListService, IWorkContext workContext, IDbService dbService) : BaseController
    {
        [HttpGet]
        // GET: Index
        public async Task<ActionResult> Index()
        {
            return View();
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="Text">Text</param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetwhitelistContent(int page = 1, int? rows = null, string Text = "")
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(Text))
                searchKeyValue.Add("Text", Text);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "WhiteListedContentId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue };
            DataSourceResult result = await contentWhiteListService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Delete data from database table WhiteListedContents by WhiteListedContentId
        /// </summary>
        /// <param name="WhiteListedContentId">WhiteListedContentId</param>  
        /// <returns></returns>
        public async Task<IActionResult> DeleteWhiteListContent(int WhiteListedContentId)
        {
            string message = string.Empty;
            try
            {
                var content = contentWhiteListService.DeleteAsync(WhiteListedContentId).Result;
                message = "Success# WhiteListedContent Deleted SuccessFully !!";
                return Json(new {success=true,message=message});
            }
            catch (Exception ex)
            {
                //ErrorNotification("Error#" + ex.Message);
                return Json(new {success=false,message= "Error#" + ex.Message });
            }
        }

        /// <summary>
        /// Author :  Dhiraj
        /// fetch data from database table WhiteListedContents and fill data in model while edit by WhiteListedContentId
        /// </summary>
        /// <param name="WhiteListedContentId">WhiteListedContentId</param>  
        /// <returns>WhiteListedContents model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetWhiteList(int WhiteListedContentId)
        {
            Viewwhitelistedcontents model = await contentWhiteListService.GetById(WhiteListedContentId);
            return PartialView("_AddEditWhiteListContent", model);
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Perform Add or edit Action for database table WhiteListedContents
        /// </summary>
        /// <param name="IFormCollection form"></param>  
        /// <returns>WhiteListedContents model</returns> 
        [HttpPost]
        public async Task<IActionResult> AddOrEditWhiteListContent(Viewwhitelistedcontents model)
        {
            try
            {
                var userEntity = await contentWhiteListService.GetuseridByNameAsync(model.UserName);
                if (model.WhiteListedContentId == 0)
                {
                    if (!await contentWhiteListService.IsContentExistsAsync(model.Text, userEntity.UserId))
                    {
                        WhiteListedContents objwhiteList = new WhiteListedContents
                        {
                            Text = model.Text,
                            UserId = userEntity.UserId,
                            Status = 1,
                            ModifyDate = DateTime.Now,
                            ApprovedOn = DateTime.Now,
                        };
                        await contentWhiteListService.AddAsync(objwhiteList);
                        //SuccessNotification("WhiteListcontent Added Successfully.", true);
                        return Json(new { success = true, message = "WhiteListcontent Added Successfully." });
                        //return RedirectToAction("Index");
                    }
                    else
                    {
                        //ErrorNotification("Content already exists!..", true);
                        //return RedirectToAction("Index");
                        return Json(new { success = false, message = "Content already exists!.." });
                    }

                }
                else
                {
                    var objContent = await contentWhiteListService.GetByIdAsync(model.WhiteListedContentId);
                    if (objContent != null)
                    {
                        if (!await contentWhiteListService.IsContentExistsAsync(model.Text, userEntity.UserId))
                        {
                            objContent.WhiteListedContentId = model.WhiteListedContentId;
                            objContent.Text = model.Text;
                            objContent.UserId = userEntity.UserId;
                            await contentWhiteListService.UpdateAsync(objContent);
                        }
                        else
                        {
                            //ErrorNotification("Content already exists!..", true);
                            //return RedirectToAction("Index");
                            return Json(new { success = false, message = "Content already exists!.." });
                        }
                    }
                    //SuccessNotification("WhiteListcontent  Updated Successfully.", true);
                    return Json(new { success = true, message = "WhiteListcontent  Updated Successfully." });

                    //return RedirectToAction("Index");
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
        /// User Autocomplete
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
