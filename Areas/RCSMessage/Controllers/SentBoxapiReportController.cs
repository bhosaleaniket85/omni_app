using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using System.Text;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Authorize]
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class SentBoxapiReportController(IWorkContext workContext, IDbService dbService, IRCSSentboxapiReportService rCSSentboxapiReportService) : BaseController
    {
        public IActionResult ReportIndex()
        {
            return View();
        }

        public IActionResult Index() 
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> SentboxList(int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            var user = workContext.CurrentUser;
            var messageType = HttpContext.Request.Query["MessageType"].ToString();
            var templateName = HttpContext.Request.Query["TemplateName"].ToString();
            var agentName = HttpContext.Request.Query["AgentName"].ToString();
            var maskId = HttpContext.Request.Query["MaskId"].ToString();
            var number = HttpContext.Request.Query["Number"].ToString();
            var referenceId = HttpContext.Request.Query["ReferenceID"].ToString();

            // Store the campaignName value sent to the searchkeyvalue
            HttpContext.Session.SetString("MessageType", messageType);
            HttpContext.Session.SetString("TemplateName", templateName);
            HttpContext.Session.SetString("AgentName", agentName);
            HttpContext.Session.SetString("MaskId", maskId);
            HttpContext.Session.SetString("Number", number);
            HttpContext.Session.SetString("ReferenceID", referenceId);
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (user != null)
            {
                TempData["MessageType"] = messageType;
                TempData["TemplateName"] = templateName;
                TempData["AgentName"] = agentName;
                TempData["MaskId"] = maskId;
                TempData["Number"] = number;
                TempData["ReferenceID"] = referenceId;
                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    searchKeyValue.Add("DateBetween", startDate + "|" + endDate);
              
                if (!string.IsNullOrEmpty(messageType))
                {
                    searchKeyValue.Add("MessageType", messageType);
                }
                if (!string.IsNullOrEmpty(templateName))
                {
                    searchKeyValue.Add("TemplateName", templateName);
                }
                if (!string.IsNullOrEmpty(agentName))
                {
                    searchKeyValue.Add("AgentName", agentName);
                }
                if (!string.IsNullOrEmpty(maskId))
                {
                    searchKeyValue.Add("MaskId", maskId);
                }
                if (!string.IsNullOrEmpty(number))
                {
                    searchKeyValue.Add("Number", number);
                }
                if (!string.IsNullOrEmpty(referenceId))
                {
                    searchKeyValue.Add("ReferenceID", referenceId);
                }
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
                {
                   new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId }
                };
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = (rows ?? 10),
                    WhereFilter = whereFilter,
                    SearchKeyValue = searchKeyValue,
                };
                DataSourceResult result = await rCSSentboxapiReportService.GetListForGrid(request);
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
                return PartialView("_IndexGrid");
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetMessagePayload([FromQuery] long uniqueId) 
        {
            try
            {
                var payloadData = await rCSSentboxapiReportService.GetMessagePayloadJsonAsync(uniqueId);

                if (payloadData != null)
                {
                    return Json(payloadData);
                }
                else
                {
                    return NotFound("Payload not found.");
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error retrieving payload.");
            }
        }
      
        [HttpGet]
        public async Task<IActionResult> ExportToCsv(
     int page = 1,
     int? rows = null,
     string startDate = "",
     string endDate = "",
     string Number = "",
     string MaskId = "",
     string DeliveryStatus = "",
     string MessageType = "",
     string Interface = "")
        {
            // Prepare search filters
            var searchFilters = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                searchFilters.Add("DateBetween", $"{startDate}|{endDate}");

            if (!string.IsNullOrWhiteSpace(Number))
                searchFilters.Add("Number", Number);

            if (!string.IsNullOrWhiteSpace(MaskId))
                searchFilters.Add("MaskId", MaskId);

            if (!string.IsNullOrWhiteSpace(DeliveryStatus))
                searchFilters.Add("DeliveryStatus", DeliveryStatus);

            if (!string.IsNullOrWhiteSpace(MessageType))
                searchFilters.Add("MessageType", MessageType);

            if (!string.IsNullOrWhiteSpace(Interface))
                searchFilters.Add("Interface", Interface);

            // Fetch data using filters
            var data = await rCSSentboxapiReportService.GetAllFilteredData(searchFilters);

            // Build CSV
            var sb = new StringBuilder();
            sb.AppendLine("ReceivedDate,Number,TemplateName,MessageType,AgentName,MaskId,ReferenceID,DeliveryStatus,DeliveryDate,ReadDate,Interface,Cost,CountryCode");

            foreach (var item in data)
            {
                sb.AppendLine(
                    $"{(item.DeliveryDate != DateTime.MinValue ? item.DeliveryDate?.ToString("dd MMM yyyy hh:mm tt") : "-")}," +

                    //$"{item.ReceivedDate != DateTime.MinValue ? item.ReceivedDate.ToString("dd MMM yyyy hh:mm tt") : " - ")}," +
                    $"{item.Number}," +
                    $"{item.TemplateName}," +
                    $"{item.MessageType}," +
                    $"{item.AgentName}," +
                    $"{item.MaskId}," +
                    $"{item.ReferenceID}," +
                    $"{item.DeliveryStatus}," +
                    $"{(item.DeliveryDate != DateTime.MinValue ? item.DeliveryDate?.ToString("dd MMM yyyy hh:mm tt") : "-")}," +
                    $"{(item.ReadDate != DateTime.MinValue ? item.ReadDate?.ToString("dd MMM yyyy hh:mm tt") : "-")}," +
                    $"{Enum.GetName(typeof(EnumInterfaceType), item.Interface)}," +
                    $"{item.Cost}," +
                    $"{item.CountryCode}"
                );
            }

            var fileName = $"RCS_Sentbox_Report_{DateTime.Now:yyyyMMddHHmmss}.csv";
            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", fileName);
        }

    }

}
