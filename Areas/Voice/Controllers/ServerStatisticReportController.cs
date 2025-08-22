using Microsoft.AspNetCore.Mvc;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.Domain.OutboundModel.StatisticsModels;
using Microsoft.AspNetCore.Authorization;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize(Roles =RoleNames.Admin)]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class ServerStatisticReportController(IVoiceCdrService voiceCdrService, IAsteriskServerService asteriskServerService, IDbService dbService) : BaseController
    {
        ///<summary>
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
        /// This Method Search data By Using UserId between Fromdate and Todate from VoiceSentbox Table and show it in Report.
        /// <param name="model">Model</param>
        /// <returns>Return Statistics report.</returns>
        
        [HttpPost]
        public ActionResult Search(ServerStatisticModel model)
        {
            if (!string.IsNullOrWhiteSpace(model.FromDate) && !string.IsNullOrWhiteSpace(model.ToDate))
            {
                DateTime fromDate = Convert.ToDateTime(model.FromDate).Date;
                DateTime toDate = Convert.ToDateTime(model.ToDate).Date.AddDays(1).AddTicks(-1);
                var statusCount = voiceCdrService.GetServerTotalCount(fromDate, toDate);
                model.deliveryCounts = statusCount.ToList();
                return PartialView("_IndexGrid", model);
            }
            else
            {
                TempData["ErrorMsg"] = "Data Not Found!...Please fill in the all fields.";
                return Json(new { success = false });
            }
        }
    }
}