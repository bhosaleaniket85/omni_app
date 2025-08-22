using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.GroupContactModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.SmsModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.ExportService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using System.Collections.Concurrent;
using System.IO.Compression;

namespace OmniApp.UI.Areas.Client.Controllers
{
    [Authorize]
    [Area("Client")]
    [Route("[area]/[controller]/[action]")]
    public class ExportContactsController(IGroupService groupService, IWorkContext workContext, IContactService contactService, IExportService<ContactViewModel> exportService, IUsersService usersService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            return View();
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from Group Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="GroupName">filter by GroupName</param>
        /// <returns>Return Group List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GroupList(int page = 1, int? rows = null, string GroupName = "")
        {
            var user = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(GroupName))
                searchKeyValue.Add("GroupName", GroupName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            if (user.RoleId != (int)EnumUserRoles.Admin)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });
            }

            //whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = 1 });

            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await groupService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method Export Group In CSV File
        /// </summary>
        /// <param name="groupId"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportCsv(int groupId)
        {
            try
            {
                var contactList = (await contactService.GetAllContactsByGroupId(groupId)).ToList();

                if (contactList == null || !contactList.Any())
                {
                    return Json(new { success = false, message = "No contacts found for the specified group." });
                }

                // Since group and user are same for all contacts in this group, just take first
                var groupName = (await groupService.GetByIdAsync(groupId))?.GroupName ?? "N/A";
                var userId = contactList.First().UserId;
                var userName = await usersService.GetUserNameByUserId(userId) ?? "N/A";

                // Project data
                var contactExportData = contactList.Select(contact => new ContactViewModel
                {
                    CellNumber = contact.CellNumber,
                    EmailId = contact.EmailId,
                    Name = contact.Name,
                    GroupName = groupName,
                    UserName = userName
                }).ToList();

                // Split and export to CSV in batches
                int batchSize = 1000000;
                int fileCount = (contactExportData.Count + batchSize - 1) / batchSize;
                var fileTasks = new List<Task<(byte[], string)>>();

                for (int i = 0; i < fileCount; i++)
                {
                    int currentIndex = i;
                    fileTasks.Add(Task.Run(() =>
                    {
                        var batch = contactExportData.Skip(currentIndex * batchSize).Take(batchSize).ToList();
                        var fileBytes = exportService.ExportToCsv(batch);
                        var fileName = $"Group_{groupId}_Contacts_Part{currentIndex + 1}.CSV";
                        return (fileBytes, fileName);
                    }));
                }

                var fileResults = await Task.WhenAll(fileTasks);

                // Create zip
                using var memoryStream = new MemoryStream();
                using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                {
                    foreach (var (fileBytes, fileName) in fileResults)
                    {
                        var zipEntry = archive.CreateEntry(fileName, CompressionLevel.Fastest);
                        using var zipStream = zipEntry.Open();
                        zipStream.Write(fileBytes, 0, fileBytes.Length);
                    }
                }

                return File(memoryStream.ToArray(), "application/zip", $"Group_{groupId}_Contacts.zip");
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "An error occurred while exporting the contacts." });
            }
        }

    }
}