
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using System.Text.RegularExpressions;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class CountryController(IWorkContext workContext, INLogService nLogService, ICountryService countryService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Author :  Nisha
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="CountryName">CountryName</param>
        /// <param name="CountryCode">CountryCode</param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> CountryList(int page = 1, int? rows = null, string CountryName = "", string CountryCode = "")
        {

            var user = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(CountryName))
                searchKeyValue.Add("CountryName", CountryName);
            if (!string.IsNullOrEmpty(CountryCode))
                searchKeyValue.Add("CountryCode", CountryCode);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            //whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
            //DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue };
            DataSourceResult result = await countryService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Nisha
        /// Get Country Detail By Id from Table
        /// </summary>
        /// <param name="countryId"></param>
        /// <returns>Return model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetCountry(int countryId)
        {
            Countries model = await countryService.GetByIdAsync(countryId);
            return PartialView("_AddOrEditCountry", model);
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method check the countryName is already exist in table
        /// </summary>
        /// <param name="countryName"></param>
        /// <returns>Return bool value</returns>
        [HttpGet]
        public async Task<IActionResult> CheckCountryAvailability(string countryName)
        {
            if (countryName == null)
            {
                return Json(false);
            }
            bool isTaken = await countryService.IsCountryNameTaken(countryName);
            return Json(isTaken);
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method Add or Edit country
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditCountry(Countries model)
        {
            try
            {
                var user = workContext.CurrentUser;
                if (model.CountryId == 0)
                {
                    await countryService.AddAsync(model);
                     nLogService.Info("Country " + model.CountryName + " Added by " + user.UserName + " user.", typeof(CountryController));
                    SuccessNotification("Country Added Successfully.", true);
                }
                else
                {
                    await countryService.UpdateAsync(model);
                     nLogService.Info("CountryId " + model.CountryId + "and CountryName" + model.CountryName + " Updated by " + user.UserName + " user on " + DateTime.Now, typeof(CountryController));
                    SuccessNotification("Country Edited Successfully.", true);
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// Delete Country Detail By countryId from Table
        /// </summary>
        /// <param name="countryId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteCountry(int countryId)
        {
            try
            {
                if (countryId == 0)
                {
                    ErrorNotification("Country not found.", true);
                    return Json(new { });
                }
                else
                {
                    long deletedId = 0;
                    deletedId = await countryService.DeleteAsync(countryId);
                     nLogService.Info("Country Id " + deletedId + " deleted by User " + workContext.CurrentUser.UserName + "on " + DateTime.Now, typeof(CountryController));
                    SuccessNotification("Country Deleted SuccessFully.", true);
                    return Json(new { });
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return Json(new { });
            }
        }
    }
}
