using Microsoft.AspNetCore.Mvc;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.RepoInterfaces;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OmniApp.UI.Areas.SMS.Components
{
    /// <summary>
    /// View component responsible for displaying error-wise status information.
    /// </summary>
    /// Author : [Amey]
    public class ErrorWiseStatusViewComponent : ViewComponent
    {
        private readonly IDeliveryStatisticsService _deliveryStatistics;
        private readonly IRCSDeliveryStatisticsService _rcsdeliveryStatistics;

        public ErrorWiseStatusViewComponent(IDeliveryStatisticsService deliveryStatistics, IRCSDeliveryStatisticsService rcsdeliveryStatistics)
        {
            _deliveryStatistics = deliveryStatistics;
            _rcsdeliveryStatistics = rcsdeliveryStatistics;
        }

        /// <summary>
        /// Invokes the view component asynchronously to retrieve error-wise status information.
        /// </summary>
        /// <param name = "fromDate" > The start date for the query.</param>
        /// <param name = "toDate" > The end date for the query.</param>
        /// <param name = "userId" > The ID of the user.</param>
        /// <param name = "deliveryStatus" > The delivery status.</param>
        /// <returns>The view component result.</returns>
        public async Task<IViewComponentResult> InvokeAsync(DateTime fromDate, DateTime toDate, int userId, string deliveryStatus)
        {
            var model = await _deliveryStatistics.GetErrorWiseStatusInfo(fromDate, toDate, userId, deliveryStatus);
            return View("default", model);
        }
        //public async Task<IViewComponentResult> InvokeAsync(DateTime fromDate, DateTime toDate, int userId, string deliveryStatus)
        //{
        //    var model = await _rcsdeliveryStatistics.GetErrorWiseStatusInfo(fromDate, toDate, userId, deliveryStatus);
        //    return View("default", model);
        //}
    }
}
