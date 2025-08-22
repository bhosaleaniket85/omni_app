using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using Microsoft.AspNetCore.Authorization;
using OmniApp.Domain.Mapper;

namespace OmniApp.UI.Areas.WAMessage.Controllers
{
    [Authorize]
    [Area("WAMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.WhatsApp)]
    public class UnsubscribedNumbersController(IWorkContext workContext, IDbService dbService, IWAUnsubscribedNumbersService unsubscribedNumbersService) : BaseController
    {
        #region Index View
        /// <summary>
        /// Author: Pratibha  
        ///  This Method will be Used for getting UnsubscribedNumbersList on page load  
        /// </summary>
        /// <returns>Returns the view with UnsubscribedNumbersList</returns>
        public IActionResult Index()
        {
            return View();
        }
        #endregion

        #region Grid List
        /// <summary>
        /// Author: Pratibha  
        /// This method loads unsubscribed number records with filters like number and channel number.
        /// </summary>
        /// <param name="page">Current page number</param>
        /// <param name="rows">Rows per page</param>
        /// <param name="number">Mobile number to filter</param>
        /// <param name="ChannelNumber">Channel number to filter</param>
        /// <returns>Partial view with filtered records</returns>
        [HttpGet]
        public async Task<IActionResult> UnsubscribedNumbersList(int page = 1, int? rows = null, string number = "", string WABANumber = "")
        {
            var user = workContext.CurrentUser;
            if (user == null)
            {
                ErrorNotification("User not found.", true);
                return PartialView("_IndexGrid", new List<WAUnsubscribedNumbers>());
            }
            else
            {
                var searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(number))
                    searchKeyValue.Add("Number", number);

                if (!string.IsNullOrEmpty(WABANumber))
                    searchKeyValue.Add("WABANumber", WABANumber);

                var whereFilter = new List<DataSourceFilter>
                {
                    new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };

                var request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    SearchKeyValue = searchKeyValue,
                    WhereFilter = whereFilter
                };

                DataSourceResult result = await unsubscribedNumbersService.GetUnsubscribedNumbersList(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                return PartialView("_IndexGrid", result.Data);
            }
        }
        #endregion
    }
}
