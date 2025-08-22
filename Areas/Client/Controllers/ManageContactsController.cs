using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Razor.Language;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.GroupContactModels;
using OmniApp.Domain.Mapper;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using StackExchange.Profiling.Internal;
using System.Text.RegularExpressions;
using Wangkanai.Extensions;
using static Dapper.SqlMapper;
using static OmniApp.Domain.MvcGridData.DataSourceFilter;

namespace OmniApp.UI.Areas.Client.Controllers
{
    [Authorize]
    [Area("Client")]
    [Route("[area]/[controller]/[action]")]
    public class ManageContactsController(IContactService contactService, IWorkContext workContext, IGroupService groupService, INLogService nLogService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult> Index(string groupId = null)
        {
            try
            {
                var user = workContext.CurrentUser;
                int gid = Convert.ToInt32(groupId);
                var contactListByGroupId = await contactService.GetAllContactsByGroupId(gid);
                TempData["GroupId"] = gid;
                Groups groups = await groupService.GetByIdAsync(gid);
                HttpContext.Session.SetString("SetGroupId", JsonConvert.SerializeObject(groups));
                //ViewBag.SelectedContactId = contactListByGroupId;
                return View();
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred." + ex, true);
                return View();
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// Get Contact List By ContactId from Contact Table
        /// </summary>
        /// <param name="ContactId">r</param>
        /// <returns>Return Contact List Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetContacts(int ContactId)
        {
            Contacts model = await contactService.GetByIdAsync(ContactId);
            ContactViewModel contactViewModel = MappingExtensions.MapTo<Contacts, ContactViewModel>(model);
            return PartialView("_EditContacts", contactViewModel);
        }

        /// <summary>
        /// Author :  Nisha 
        /// This Method Get List Using Default grid list method from Contact Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="page">page number</param>
        /// <param name="rows">no of row records to display</param>
        /// <param name="CellNumber">filter by CellNumber</param>
        /// <param name="EmailId">filter by EmailId</param>
        /// <param name="Name">filter by Name</param>
        /// <returns>Return Contact List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> ContactList(int page = 1, int? rows = null, string CellNumber = "", string EmailId = "", string Name = "")
        {
            string group = HttpContext.Session.GetString("SetGroupId");
            Groups groups = JsonConvert.DeserializeObject<Groups>(group);
            //int? groupId = TempData["GroupId"] as int?;
            //if(!groupid.HasValue)
            if (groups.GroupId <= 0)
            {
                return RedirectToAction("Index", "Groups", new { groupId = groups.GroupId });
            }
            var user = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(CellNumber))
                searchKeyValue.Add("CellNumber", CellNumber);
            if (!string.IsNullOrEmpty(EmailId))
                searchKeyValue.Add("EmailId", EmailId);
            if (!string.IsNullOrEmpty(Name))
                searchKeyValue.Add("Name", Name);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "GroupId", ColumnValue = groups.GroupId });
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = user.UserId });

            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await contactService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method Edit Contact
        /// </summary>
        /// <param name="contactViewModel"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> EditContacts(ContactViewModel contactViewModel)
        {
            try
            {
                if (contactViewModel.ContactId > 0)
                {
                    if (contactViewModel.CellNumber != null)
                    {
                        if (contactViewModel.Name != null)
                        {
                            if (contactViewModel.EmailId != null)
                            {
                                Contacts contactModel = await contactService.GetByIdAsync(contactViewModel.ContactId);
                                contactModel.Name = contactViewModel.Name;
                                contactModel.EmailId = contactViewModel.EmailId;
                                contactModel.CellNumber = contactViewModel.CellNumber;

                                await contactService.UpdateAsync(contactModel);
                                contactViewModel = MappingExtensions.MapTo<Contacts, ContactViewModel>(contactModel);
                                //SuccessNotification("Contact Edited Successfully.", true);
                                //return RedirectToAction("Index", new { groupId = contactViewModel.GroupId });
                                return Json(new { success = true, message = "Contact Edited Successfully." });
                            }
                            else
                            {
                                //ErrorNotification("Please enter Email Id.", true);
                                //return RedirectToAction("Index", "Groups", new { area = "Client" });
                                return Json(new { success = false, message = "Please enter Email Id." });
                            }
                        }
                        else
                        {
                            //ErrorNotification("Please enter Name.", true);
                            //return RedirectToAction("Index", "Groups", new { area = "Client" });
                            return Json(new { success = false, message = "Please enter Name." });
                        }
                    }
                    else
                    {
                        //ErrorNotification("Please enter Mobile Number.", true);
                        //return RedirectToAction("Index", "Groups", new { area = "Client" });
                        return Json(new { success = false, message = "Please enter Mobile Number." });
                    }
                }
                else
                {
                    //ErrorNotification("Contacts not found.", true);
                    //return RedirectToAction("Index", "Groups", new { area = "Client" });
                    return Json(new { success = false, message = "Contacts not found." });
                }
            }
            catch (Exception ex)
            {
                //ErrorNotification(ex.Message);
                //return RedirectToAction("Index", "Groups", new { area = "Client" });
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// Delete Contact Detail By contactId from Contact Table
        /// </summary>
        /// <param name="contactId"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteContacts(int contactId)
        {
            string getGroup = HttpContext.Session.GetString("SetGroupId");
            Groups groups = JsonConvert.DeserializeObject<Groups>(getGroup);
            try
            {
                if (contactId == 0)
                {
                    TempData["ErrorMsg"] = "Group not found.";
                    return Json(new { });
                }
                else
                {
                    var contactList = await contactService.GetByIdAsync(contactId);
                    var group = await groupService.UpdateCountByGroupId(contactList.GroupId, OperationEnum.Delete, 1);
                    await contactService.DeleteAsync(contactId);
                    nLogService.Info("Delete Contacts with Group " + groups.GroupName + " and Contact number " + contactList.CellNumber, typeof(ManageContactsController));

                    await groupService.UpdateAsync(group);
                    TempData["SuccessMsg"] = "Contact Deleted SuccessFully.";
                    return Json(new { groupId = groups.GroupId });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "Error found." + ex;
                return Json(new { });
            }
        }

        /// <summary>
        /// Author :  Aamin
        /// Delete Manage Contacts by contactid from contacts Table
        /// </summary>
        /// <param name="numbers"></param>
        /// <returns></returns>     
        [HttpPost]
        public async Task<IActionResult> DeleteSelected(string numbers)
        {
            string message = "message";

            if (string.IsNullOrWhiteSpace(numbers))
            {
                return Json(new { success = false, message = "Please select at least one Number to delete." });
            }

            try
            {
                // Parse comma-separated string to int[]
                int[] numberArray = numbers
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(n => int.TryParse(n, out int id) ? id : -1)
                    .Where(id => id != -1)
                    .ToArray();

                if (numberArray.Length == 0)
                {
                    return Json(new { success = false, message = "Invalid number format." });
                }

                var results = await contactService.DeleteMultipleAsync(numberArray);

                if (results.All(result => result != 0))
                {
                    return Json(new { success = true, message = "Numbers Deleted Successfully !!" });

                }
                else
                {
                    return Json(new { success = false, message = "An error occurred while deleting Numbers !!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Unexpected error: " + ex.Message });
            }
        }

    }
}