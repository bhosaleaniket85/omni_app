using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Data.DBModels;
using OmniApp.UI.Controllers;
using OmniApp.Domain.WhatsAppModels;
using Microsoft.AspNetCore.Authorization;
using OmniApp.Domain.Mapper;

namespace OmniApp.UI.Areas.WAMessage.Controllers
{
    [Authorize]
    [Area("WAMessage")]
    [Route("[area]/[controller]/[action]")]
    public class WAContactController(IWAContactsService WAContactsService, IWorkContext workContext) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Author: Pratibha  
        /// Loads WhatsApp contacts filtered by name or number with pagination.
        /// </summary>
        /// <param name="page">Page number</param>
        /// <param name="rows">Number of rows per page</param>
        /// <param name="name">Name filter</param>
        /// <param name="number">Mobile number filter</param>
        /// <returns>Partial view with contacts</returns>
        [HttpGet]
        public async Task<IActionResult> WhatsappContactsList(int page = 1, int? rows = null, string name = "", string number = "")
        {
            var user = workContext.CurrentUser;
            if (user == null)
            {
                ErrorNotification("User not found.", true);
                return PartialView("_IndexGrid", new List<WAContacts>());
            }
            else
            {
                var searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrWhiteSpace(name))
                    searchKeyValue.Add("Name", name);

                if (!string.IsNullOrWhiteSpace(number))
                    searchKeyValue.Add("CellNumber", number);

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

                DataSourceResult result = await WAContactsService.GetListForGrid(request);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                var data = result.Data as IEnumerable<WAContacts>;
                return PartialView("_IndexGrid", data?.ToList() ?? new List<WAContacts>());
            }
        }
        /// <summary>
        /// Author: Pratibha  
        /// Fetches contact by ID for editing or returns an empty model for new entry.
        /// </summary>
        /// <param name="id">Contact ID</param>
        /// <returns>Partial View with contact data</returns>
        [HttpGet]
        public async Task<IActionResult> GetContact(int id)
        {
            WAContactsModel model;

            if (id == 0)
            {
                model = new WAContactsModel();
            }
            else
            {
                var contact = await WAContactsService.GetByIdAsync(id);

                if (contact == null)
                {
                    model = new WAContactsModel();
                }
                else
                {
                    model = contact.MapTo<WAContacts, WAContactsModel>();
                }
            }
            return PartialView("_AddOrEditContact", model);
        }
        #region Add or Edit Contact
        /// <summary>
        /// Author: Pratibha  
        /// Adds a new WhatsApp contact or updates an existing one based on model's ID.
        /// </summary>
        /// <param name="model">WAContactsModel with contact info</param>
        /// <returns>JSON result indicating success or failure</returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditContact(WAContactsModel model)
        {
            if (!ModelState.IsValid)
            {
                var errorMessage = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));
                return Json(new { success = false, message = errorMessage });
            }
            try
            {
                var entity = model.MapTo<WAContactsModel, WAContacts>();
                entity.UserId = workContext.CurrentUser.UserId;

                if (entity.WAContactId == 0)
                {
                    await WAContactsService.AddAsync(entity);
                    return Json(new { success = true, message = "Contact added successfully." });
                }
                else
                {
                    await WAContactsService.UpdateAsync(entity);
                    return Json(new { success = true, message = "Contact updated successfully." });
                }
            }
            #endregion
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }
        #region Delete Contact
        /// <summary>
        /// Author: Pratibha  
        /// Deletes a WhatsApp contact by ID.
        /// </summary>
        /// <param name="id">Contact ID</param>
        /// <returns>JSON result indicating success or failure</returns>
        [HttpPost]
        public async Task<IActionResult> DeleteContact(int id)
        {
            try
            {
                await WAContactsService.DeleteAsync(id);
                return Json(new { success = true, message = "Contact deleted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Delete failed: {ex.Message}" });
            }
        }
        #endregion

        #region Check Duplicate Contact

        /// <summary>
        /// Author: Pratibha  
        /// Checks if a contact value already exists, excluding a specific ID.
        /// </summary>
        /// <param name="field">Field name to check.</param>
        /// <param name="value">Value to check.</param>
        /// <param name="excludeId">ID to exclude from check.</param>
        /// <returns>JSON result with duplication status.</returns>
        [HttpGet]
        public async Task<IActionResult> IsDuplicateContact(string field, string value, int excludeId)
        {
            if (string.IsNullOrWhiteSpace(field) || string.IsNullOrWhiteSpace(value))
                return Json(new { exists = false });

            bool exists = await WAContactsService.ExistsAsync(field, value, excludeId);
            return Json(new { exists });
        }

        #endregion
    }
}
