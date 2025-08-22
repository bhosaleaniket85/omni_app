using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class MoConfigurationController(IKeywordService keywordService, IUsersService usersService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult> Index(int userId)
        {
            //Get user by Session
            //var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            //Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);

            Users user = await usersService.GetByIdAsync(userId);

            List<Channels> GetChannel = await keywordService.GetAllChannelAsync();
            ViewBag.GetChannelList = new SelectList(GetChannel, "ChannelId", "Channel");
            return View();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from Keyword Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <returns>Return Keywords List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> KeywordList(int page = 1, int? rows = null)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            if (userFromSession != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "KeywordId", ColumnValue = 0 });
                if (userFromSession.RoleId != (int)EnumUserRoles.Admin)
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userFromSession.UserId });
                }
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await keywordService.GetListForGrid(request);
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
        /// Get Keyword Detail By KeywordId from Keywords Table
        /// </summary>
        /// <param name="KeywordId"></param>
        /// <returns>Return Keyword Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetKeyword(int KeywordId)
        {
            Keywords model = await keywordService.GetByIdAsync(KeywordId);
            List<Channels> GetChannel = await keywordService.GetAllChannelAsync();
            ViewBag.GetChannelList = new SelectList(GetChannel, "ChannelId", "Channel");
            return PartialView("_AddOrEditKeyword", model);
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Add Keywords Detail in Keywords Table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditKeyword(Keywords model)
        {
            var userFromSessionJson = HttpContext.Session.GetString("SetUser");
            Users userFromSession = JsonConvert.DeserializeObject<Users>(userFromSessionJson);
            try
            {
                if (userFromSession != null)
                {
                    if (await keywordService.IsKeywordExist(model.Keyword, model.ChannelId, model.ParentKeywordId))
                    {
                        return Json(new { error = true, message = "Keyword already exist and configured, Please try another keyword." });
                    }
                    else
                    {
                        model.UserId = userFromSession.UserId;
                        model.StartDate = DateTime.Now;
                        if (model.KeywordId == 0)
                        {
                            await keywordService.AddAsync(model);
                            return Json(new { success = true, message = "Keyword Added Successfully." });
                        }
                        else
                        {
                            await keywordService.UpdateAsync(model);
                            return Json(new { success = true, message = "Keyword Edited Successfully." });
                        }
                    }
                }
                else
                {
                    ErrorNotification("User not found..", true);
                    return Json(new { error = true, message = "User not found.." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = true, message = "Error found.." + ex.Message });
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This method Delete Keyword Detail from Keywords Table
        /// </summary>
        /// <param name="KeywordId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteKeyword(int KeywordId)
        {
            string msg = "";
            try
            {
                if (KeywordId > 0)
                {
                    await keywordService.DeleteAsync(KeywordId);
                    msg = "Keyword Deleted SuccessFully.";
                    return Json(new { success = true, message = msg });
                }
                else
                {
                    msg = "Keyword not found.";
                    return Json(new { success = true, message = msg });
                }
            }
            catch (Exception ex)
            {
                msg = "Error found." + ex;
                return Json(new { error = true, message = msg });
            }
        }
    }
}