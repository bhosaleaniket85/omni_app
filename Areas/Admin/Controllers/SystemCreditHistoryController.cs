using Autofac.Core;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NonFactors.Mvc.Lookup;
using OmniApp.Common.Infrastructure;
using OmniApp.Data;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System;
using System.Data;
using Wangkanai.Extensions;
using Users = OmniApp.Data.DBModels.Users;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.Admin)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class SystemCreditHistoryController(ISystemCreditHistoryService systemCreditHistoryService, IUsersService usersService, DapperContext dapperContext, IDbService dbService, IWorkContext workContext) : BaseController
    {        
        public IActionResult Index()
        {
            //Username();
            return View();        
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="UserName">UserName</param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetUserCrditData(int page = 1, int? rows =null, string UserName = "")
        {
            var users = await usersService.GetUserByUserNameAsync(UserName);
            if (users == null)
            {
                return PartialView("_IndexGrid");
            }
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "CreditedByUserId", ColumnValue = users.UserId });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), WhereFilter = whereFilter };
            DataSourceResult result = await systemCreditHistoryService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Username AutoComplete
        /// </summary> 
        [HttpGet]
        public JsonResult People(LookupFilter filter) //AutComplete
        {
            UserLookup lookup = new UserLookup(dbService, workContext);
            lookup.Filter = filter;

            return Json(lookup.GetData());
        }
    }
}


