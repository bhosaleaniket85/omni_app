using System.Text;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.RCSModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using RazorLight;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class RcsCTAReportsController(IWorkContext _workContext, IRCSCampaignReportService _rcsCampaignreportService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public virtual async Task<IActionResult> GetRcsCTAReport(string Number = "", long CampaignId = 0, int page = 1, int? rows = null, string startDate = "", string endDate = "")
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();

            // ✅ Add number filter if provided
            if (!string.IsNullOrEmpty(Number))
            {
                searchKeyValue.Add("Number", Number);
            }

            // ✅ Always filter by UserId
            whereFilter.Add(new DataSourceFilter
            {
                FilterType = FilterType.Equal,
                Column = "UserId",
                ColumnValue = _workContext.CurrentUser.UserId
            });

            // ✅ Always add CampaignId filter (even if 0)
            whereFilter.Add(new DataSourceFilter
            {
                FilterType = FilterType.Equal,
                Column = "RcsCampaignId",
                ColumnValue = CampaignId
            });

            // ✅ Only apply date filter if CampaignId == 0
            if (CampaignId == 0)
            {
                if (string.IsNullOrEmpty(startDate) || string.IsNullOrEmpty(endDate))
                {
                    var today = DateTime.Today;
                    startDate = today.ToString("yyyy-MM-dd");
                    endDate = today.ToString("yyyy-MM-dd");
                }
                searchKeyValue.Add("DateBetween", $"{startDate}|{endDate}");
            }

            // ✅ Prepare request object
            DataSourceRequest request = new DataSourceRequest
            {
                Page = page,
                Rows = rows ?? 10,
                SearchKeyValue = searchKeyValue,
                WhereFilter = whereFilter
            };

            // ✅ Get data
            DataSourceResult result = await _rcsCampaignreportService.GetRcsCTAResponseListForGrid(request);
            ViewBag.TotalRows = result.Total;

            // ✅ Return partial view
            return PartialView("_RcsCTAResponseIndexGrid", result.Data);
        }

        [HttpGet]
        public async Task<IActionResult> ExportRcsCTAReportCsv(string Number = "", long CampaignId = 0, string startDate = "", string endDate = "")
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();

            if (!string.IsNullOrEmpty(Number))
                searchKeyValue.Add("Number", Number);

            whereFilter.Add(new DataSourceFilter
            {
                FilterType = FilterType.Equal,
                Column = "UserId",
                ColumnValue = _workContext.CurrentUser.UserId
            });

            whereFilter.Add(new DataSourceFilter
            {
                FilterType = FilterType.Equal,
                Column = "RcsCampaignId",
                ColumnValue = CampaignId
            });

            if (CampaignId == 0)
            {
                if (string.IsNullOrEmpty(startDate) || string.IsNullOrEmpty(endDate))
                {
                    var today = DateTime.Today;
                    startDate = today.ToString("yyyy-MM-dd");
                    endDate = today.ToString("yyyy-MM-dd");
                }
                searchKeyValue.Add("DateBetween", $"{startDate}|{endDate}");
            }

            var request = new DataSourceRequest
            {
                Page = 1,
                Rows = int.MaxValue,
                SearchKeyValue = searchKeyValue,
                WhereFilter = whereFilter
            };

            var result = await _rcsCampaignreportService.GetRcsCTAResponseListForGrid(request);

            // ✅ Cast to proper model
            var json = JsonConvert.SerializeObject(result?.Data);
            var dataList = JsonConvert.DeserializeObject<List<RcsUserCTAResponseModel>>(json);



            var csv = new StringBuilder();

            // ✅ Header row
            csv.AppendLine("Received Date,Number,Response Text,PostBack,Template Name,Agent Name");

            // ✅ Data rows
            foreach (var item in dataList)
            {
                csv.AppendLine(
                    $"{(item.ReceiveDateTime != DateTime.MinValue ? item.ReceiveDateTime.ToString("dd MMM yyyy hh:mm tt") : "-")}," +
                    $"{item.Number}," +
                    $"{item.ResponseText}," +
                    $"{item.PostBack}," +
                    $"{item.TemplateName}," +
                    $"{item.AgentName}"
                );
            }

            byte[] buffer = Encoding.UTF8.GetBytes(csv.ToString());
            return File(buffer, "text/csv", $"RcsCTAReport_{CampaignId}.csv");
        }


        [HttpGet]
        public async Task<IActionResult> ExportToCsv(long CampaignId = 0,int page = 1, int? rows = null, string startDate = "", string endDate = "", string Number = "", string ResponseText = "", string PostBack = "", string TemplateName = "", string AgentName = "")
        {
            // 🔹 Prepare searchKeyValue
            var searchKeyValue = new Dictionary<string, string>();

            if (!string.IsNullOrWhiteSpace(Number))
                searchKeyValue.Add("Number", Number);

            if (!string.IsNullOrWhiteSpace(ResponseText))
                searchKeyValue.Add("ResponseText", ResponseText);

            if (!string.IsNullOrWhiteSpace(PostBack))
                searchKeyValue.Add("PostBack", PostBack);

            if (!string.IsNullOrWhiteSpace(TemplateName))
                searchKeyValue.Add("TemplateName", TemplateName);

            if (!string.IsNullOrWhiteSpace(AgentName))
                searchKeyValue.Add("AgentName", AgentName);

            // 🔹 Always filter by UserId
            var whereFilter = new List<DataSourceFilter>
            {
                new DataSourceFilter
                {
                    FilterType = FilterType.Equal,
                    Column = "UserId",
                    ColumnValue = _workContext.CurrentUser.UserId
                },
                new DataSourceFilter
                {
                    FilterType = FilterType.Equal,
                    Column = "RcsCampaignId",
                    ColumnValue = CampaignId
                }
            };
            // 🔹 Apply date only if CampaignId is 0
            if (CampaignId == 0)
            {
                if (string.IsNullOrEmpty(startDate) || string.IsNullOrEmpty(endDate))
                {
                    var today = DateTime.Today;
                    startDate = today.ToString("yyyy-MM-dd");
                    endDate = today.ToString("yyyy-MM-dd");
                }
                searchKeyValue.Add("DateBetween", $"{startDate}|{endDate}");
            }

            // 🔹 Request all data for export (use large page size to get all)
            var request = new DataSourceRequest
            {
                Page = 1,
                Rows = int.MaxValue,
                SearchKeyValue = searchKeyValue,
                WhereFilter = whereFilter
            };

            var result = await _rcsCampaignreportService.GetRcsCTAResponseListForGrid(request);

            var data = result.Data.Cast<RcsUserResponse>().ToList();

            if (data == null || !data.Any())
            {
                return Json(new { success = false, errorMessage = "No data available for export." });
            }

            // 🔹 Generate CSV
            var sb = new StringBuilder();
            sb.AppendLine("ReceiveDateTime,Number,ResponseText,PostBack,TemplateName,AgentName");

            foreach (var item in data)
            {
                sb.AppendLine(
                    $"{(item.ReceiveDateTime != DateTime.MinValue ? item.ReceiveDateTime.ToString("dd MMM yyyy hh:mm tt") : "-")}," +
                    $"{item.Number}," +
                    $"{item.ResponseText}," +
                    $"{item.PostBack}," +
                    $"{item.TemplateName}," +
                    $"{item.AgentName}"
                );
            }

            var fileName = $"RCS_CTA_Report_{DateTime.Now:yyyyMMddHHmmss}.csv";
            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", fileName);
        }

       
    }
}
