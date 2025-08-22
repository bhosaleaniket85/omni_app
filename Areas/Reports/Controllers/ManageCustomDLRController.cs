using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.Commons;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using static OmniApp.Domain.Commons.EnumHelper;

namespace OmniApp.UI.Areas.Reports.Controllers
{
    [Authorize(Roles = RoleNames.Admin)]
    [Area("Reports")]
    [Route("[area]/[controller]/[action]")]
    public class ManageCustomDLRController(IWorkContext workContext,IDeliveryStatisticsService deliveryStatisticsService) : BaseController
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

        [HttpPost]
        public async Task<IActionResult> UpdateDLR(IFormCollection form)
        {
            var user = workContext.CurrentUser;
            string fromDate = GetValueFromForm(form, "FromDate");
            string toDate = GetValueFromForm(form, "ToDate");
            string fromStatus = GetValueFromForm(form, "FromStatus");
            string toStatus = GetValueFromForm(form, "ToStatus");
            string rowUpdate = GetValueFromForm(form, "RowToUpdate");
            int rowToUpdate = Convert.ToInt32(rowUpdate);
            if (user.RoleId == (int)EnumUserRoles.Admin)
            {
                DateTime FromDate = DateTime.Now;
                DateTime ToDate = DateTime.Now;
                DateTime.TryParse(fromDate, out FromDate);
                DateTime.TryParse(toDate, out ToDate);
                fromDate = EnumHelper.GetSqlDateTime(FromDate, DatConvertFormat.BeginingOfDay);
                toDate = EnumHelper.GetSqlDateTime(ToDate, DatConvertFormat.EndOfDay);
                //bool status = false;
                bool status = await deliveryStatisticsService.ManageCustomDLR(fromDate, toDate, fromStatus, toStatus, rowToUpdate);
                if (status == true)
                {
                    SuccessNotification(rowUpdate + " number of row updated successfully.", true);
                }
                else
                {
                    ErrorNotification("0(Zero) row affected.", true);
                }
            }
            return RedirectToAction("Index");
        }
    }
}