using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using NonFactors.Mvc.Lookup;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Areas.Reports.Models;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Text;

namespace OmniApp.UI.Areas.Reports.Controllers
{
    [Authorize]
    [Area("Reports")]
    [Route("[area]/[controller]/[action]")]
    public class ManageResellerDlrController(IWorkContext workContext, IDbService dbService, IManageResellerDlrService manageResellerDlrService, IArchiveService archiveService, IUsersService usersService) : BaseController
    {
        /// <summary>
        /// Author:Rahul
        /// </summary>
        /// <returns></returns>
        public async Task<ActionResult> Index()
        {
            var list = archiveService.GetMonthYearOfArchive();
            var jsonSelectListItem = JsonConvert.SerializeObject(list);
            TempData["ArchiveTableName"] = jsonSelectListItem;
            return View();
        }
        /// <summary>
        /// Author:Rahul
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> SearchLList(string userName = "", string FromDate = "", string ToDate = "", string ddlMonthYear = "", int SMSType = 1, int page = 1, int? rows = null)
        {
            try
            {
                var user = await usersService.GetUserByUserNameAsync(userName);
                if (user == null) return BadRequest("User not found.");

                var userHierarchy = await manageResellerDlrService.GetParentHierarchyTreeAsync(user.UserId);
                var userList = userHierarchy.ToList();

                if (!userList.Any(u => u.UserId == user.UserId))
                {
                    userList.Add(new ViewUserInfo { UserId = user.UserId, UserName = user.UserName, ParentId = user.ParentId });
                }

                if (!DateTime.TryParse(FromDate, out DateTime fromDate)) return BadRequest("Invalid FromDate format.");
                if (!DateTime.TryParse(ToDate, out DateTime toDate)) return BadRequest("Invalid ToDate format.");

                string archiveTableName = string.IsNullOrEmpty(ddlMonthYear) ? "DefaultArchiveTable" : ddlMonthYear;
                DataSourceRequest request = new DataSourceRequest
                {
                    Page = page,
                    Rows = rows ?? 10,
                    SearchKeyValue = new Dictionary<string, string>
            {
                { "DateBetween", $"{FromDate}|{ToDate}" }
            }
                };

                var liveDataTasks = new List<Task<KeyValuePair<int, dynamic>>>();
                var archiveDataTasks = new List<Task<KeyValuePair<int, dynamic>>>();

                foreach (var item in userList)
                {
                    liveDataTasks.Add(manageResellerDlrService.GetListForGrid(request, item.UserId, fromDate, toDate, archiveTableName, SMSType)
                        .ContinueWith(t => new KeyValuePair<int, dynamic>(item.UserId, t.Result.Item1)));
                    archiveDataTasks.Add(manageResellerDlrService.GetListForGrid(request, item.UserId, fromDate, toDate, archiveTableName, SMSType)
                        .ContinueWith(t => new KeyValuePair<int, dynamic>(item.UserId, t.Result.Item2)));
                }

                var liveDataResults = await Task.WhenAll(liveDataTasks);
                var archiveDataResults = await Task.WhenAll(archiveDataTasks);

                var liveDataDict = liveDataResults.ToDictionary(x => x.Key, x => x.Value);
                var archiveDataDict = archiveDataResults.ToDictionary(x => x.Key, x => x.Value);

                var groupedData = userList
                    .GroupBy(u => u.ParentId)
                    .Select(group =>
                    {
                        var parentUser = userList.FirstOrDefault(x => x.UserId == group.Key);
                        return new HierarchicalSmsDeliveryViewModel
                        {
                            ParentName = parentUser?.UserName ?? "Root",
                            Users = group.Select(u =>
                            {
                                var liveData = liveDataDict.ContainsKey(u.UserId) ? liveDataDict[u.UserId] : null;
                                var archiveData = archiveDataDict.ContainsKey(u.UserId) ? archiveDataDict[u.UserId] : null;

                                return new UserDeliveryData
                                {
                                    UserName = $"{parentUser?.UserName} --> {u.UserName}",
                                    LiveDLRs = liveData?.Data is IEnumerable<dynamic> liveDataList && liveDataList != null
                                        ? liveDataList.Where(d => d.UserId == u.UserId)
                                            .Select(d => new DeliveryStaus
                                            {
                                                UserName = d.UserName,
                                                DeliveryStatus = d.DeliveryStatus,
                                                DeliverCount = d.DeliverCount,
                                                ErrorCode = d.ErrorCode
                                            })
                                            .ToList()
                                        : new List<DeliveryStaus>(),
                                    ArchiveDLRs = archiveData?.Data is IEnumerable<dynamic> archiveDataList && archiveDataList != null
                                        ? archiveDataList.Where(d => d.UserId == u.UserId)
                                            .Select(d => new DeliveryStaus
                                            {
                                                UserName = d.UserName,
                                                DeliveryStatus = d.DeliveryStatus,
                                                DeliverCount = d.DeliverCount,
                                                ErrorCode = d.ErrorCode
                                            })
                                            .ToList()
                                        : new List<DeliveryStaus>()
                                };
                            }).ToList()
                        };
                    })
                    .ToList();

                return PartialView("_IndexGrid", groupedData);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


    }
}
