using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.ExportService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.SMS.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.SMS)]
    public class PauseCampaignsController : BaseController
    {
        private readonly IExportService<SentBoxModel> exportService;
        private readonly ISmsCampaignService smsCampaignService;
        private readonly IWorkContext workContext;

        public PauseCampaignsController(IExportService<SentBoxModel> exportService, ISmsCampaignService smsCampaignService, IWorkContext workContext)
          : base()
        {
            this.exportService = exportService;
            this.smsCampaignService = smsCampaignService;
            this.workContext = workContext;
        }
        public IActionResult Index()
        {
            if (Request.Headers["X-Requested-With"] == "PushedXMLHttpRequest")
            {
                // Return partial view for AJAX requests (without layout)
                ViewData["Layout"] = null;
                return View();
            }
            return View();
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Default grid list method return list of data to mvc grid
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="UserName">UserName</param>
        /// <param name="startDate">startDate</param>
        /// <param name="endDate">endDate</param>
        /// <returns>Grid list of records</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetCampaign(int page = 1, int? rows = null, string UserName = "", string startDate = "", string endDate = "")
        {
            var currentUser = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(UserName))
                searchKeyValue.Add("UserName", UserName);
            if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                searchKeyValue.Add("DateBetween", startDate + "|" + endDate);


            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Admin)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });//admin
            }
            else if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Reseller)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "ParentId", ColumnValue = currentUser.UserId });
            }
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "SmsCampaignId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await smsCampaignService.GetPaushedCampaignListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Dhiraj
        /// fetch data from database view viewsentbox on click of i button action and bind data in table and show status wise graph
        /// </summary>
        /// <param name="SmsCampaignId">SmsCampaignId</param>  
        /// <returns>DeliveryStatusinfo model</returns>
        [HttpGet]
        public async Task<string> GetDeliveryStatusCount(int SmsCampaignId)
        {
            var list = smsCampaignService.GetById(SmsCampaignId);
            var jsonSelectListItem = JsonConvert.SerializeObject(list);
            return jsonSelectListItem;
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Export data in csv on click of download action button
        /// </summary>
        /// <param name="SmsCampaignId"></param>  
        /// <param name="Fromdate"></param>  
        /// <param name="Todate"></param>  
        /// <returns>Csv File</returns> 
        [HttpGet]
        public async Task<IActionResult> ExportCsv(int SmsCampaignId, string Fromdate = "", string Todate = "")
        {
            List<SmsSentBox> SmsCampaigndatalist = smsCampaignService.GetData(SmsCampaignId, Fromdate, Todate).Result.ToList();
            var list = SmsCampaigndatalist.Select(c =>
                                    new SentBoxModel
                                    {
                                        ReceivedDate = c.ReceivedDate,
                                        SenderId = c.SenderId,
                                        Number = c.Number,
                                        DeliveryStatus = c.DeliveryStatus,
                                        SmsType = Enum.GetName(typeof(EnumChannelType), c.SmsType),
                                        DeliveryDate = c.DeliveryDate,
                                        Interface = Enum.GetName(typeof(EnumInterfaceType), c.Interface),
                                        MaskId = c.MaskId,
                                        DataCoding = c.DataCoding == "0" ? "Normal" : "Unicode",
                                        Circle = c.Circle,
                                        Message = c.Message,
                                    }).ToList();

            if (list != null && list.Any())
            {
                var fileBytes = exportService.ExportToCsv(list);
                return File(fileBytes,
                           "application/csv", $"SmsCampaign_{SmsCampaignId}_Campaign.CSV");
            }
            else
            {
                return Content("No data found");
            }
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Change campaign status eg: start and stop campaign or update campaignstatus in database table or viewcampaign
        /// </summary>
        /// <param name="SmsCampaignId"></param>  
        /// <param name="actionId"></param>  
        [HttpGet]
        public void CampaignStatusAction(int SmsCampaignId, int actionId)
        {
            smsCampaignService.UpdateCampaignStatus(SmsCampaignId, actionId);
        }

        /// <summary>
        /// Author :  Dhiraj
        /// Repush Campaign 
        /// </summary>
        /// <param name="UserId"></param>  
        /// <param name="SmsCampaignId"></param>  
        /// <param name="status"></param>  
        /// <param name="routeId"></param>  
        [HttpGet]
        public async void RepushCampaign(int UserId, int smscampaignid, string status, int routeId)
        {

            //var user = await pushedCampaignService.GetuseridByNameAsync(username);
            await smsCampaignService.RepushCampign(UserId, smscampaignid, status, routeId);
        }

        //public async Task<List<RouteData>> GetDataBySmsCampaignId(string UserName)
        //{
        //    List<RouteData> lst = new List<RouteData>();
        //    List<StatusData> statusData = new List<StatusData>();
        //    var user = await pushedCampaignService.GetuseridByNameAsync(UserName);
        //    var userRouting =  await pushedCampaignService.GetUserRouting(user.UserId);
        //    if (userRouting != null)
        //    {
        //        lst.Add(new RouteData
        //        {
        //            RouteName = userRouting.RouteName,
        //            RouteId = userRouting.RouteId
        //        });
        //    }
        //    return lst;
        //}

        /// <summary>
        /// Author :  Dhiraj
        /// Fill Route Or Delivery Status DropDown 
        /// </summary>
        /// <param name="UserId"></param>  
        /// <param name="smsCampaignId"></param>  
        public async Task<List<RoutueDeliveryStatusData>> GetDataBySmsCampaignId(int UserId, int smsCampaignId)
        {
            List<RouteData> routeDataList = new List<RouteData>();
            List<RoutueDeliveryStatusData> statusData = new List<RoutueDeliveryStatusData>();

            //var user = await pushedCampaignService.GetuseridByNameAsync(UserName);
            var deliverystatus = await smsCampaignService.GetDeliveryStatus(smsCampaignId);
            var jsonSelectDeliveryStatusList = JsonConvert.SerializeObject(deliverystatus);

            //foreach (var status in deliverystatus)
            //{
            //    lst.Add(new RouteData
            //    {
            //        DeliveryStatus = status.DeliveryStatus
            //    });
            //}

            var userRouting = await smsCampaignService.GetUserRouting(UserId);

            foreach (var route in userRouting)
            {
                routeDataList.Add(new RouteData
                {
                    RouteName = route.RouteName,
                    RouteId = route.RouteId,
                });
            }
            statusData.Add(new RoutueDeliveryStatusData { RouteDatas = routeDataList, DeliveryStatus = jsonSelectDeliveryStatusList });


            return statusData;
        }

        [HttpGet]
        public async Task<IActionResult> GetDeliveryStatusPartial(int smsCampaignId)
        {
            var result = await smsCampaignService.GetDeliveryStatus(smsCampaignId);

            return PartialView("_DeliveryStatusDetails", result);
        }

        /// <summary>
        /// Author : Aamin
        /// It will update voice call statistics data by randomly
        /// </summary>
        /// <param name="limit"></param>
        /// <param name="fromStatus"></param>
        /// <param name="toStatus"></param>
        /// <param name="userName"></param>
        /// <param name="CampaignId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult> UpdateCustomCampaign(int limit, string fromStatus, string toStatus, string CampaignId, int userId)
        {
            try
            {

                if (limit <= 0)
                {
                    return Json(new { success = false, message = "Please enter a valid numeric limit." });
                }

                if (string.IsNullOrWhiteSpace(fromStatus) || string.IsNullOrWhiteSpace(toStatus) ||
                    fromStatus == "0" || toStatus == "0")
                {
                    return Json(new { success = false, message = "Please select both From and To status." });
                }

                if (fromStatus == toStatus)
                {
                    return Json(new { success = false, message = "From and To status cannot be the same." });
                }

                if (!long.TryParse(CampaignId, out long campaignId) || campaignId <= 0)
                {
                    return Json(new { success = false, message = "No campaign found." });
                }

                var (affectedRows, message) = await smsCampaignService.UpdateCampaignDeliveryStatusAsync(limit, campaignId, userId, fromStatus, toStatus);

                // Return success response
                if (affectedRows > 0)
                {
                    return Json(new { success = true, message, affectedRows });

                }
                else
                {
                    return Json(new { success = false, message, affectedRows });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        public class RouteData
        {
            public int RouteId { get; set; }
            public string? RouteName { get; set; }

        }
        public class StatusData
        {
            public int StatusCount { get; set; }
            public string DeliveryStatus { get; set; }
        }

        public class RoutueDeliveryStatusData
        {
            public List<RouteData> RouteDatas { get; set; }
            public string DeliveryStatus { get; set; }

        }
    }
}


