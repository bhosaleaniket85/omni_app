using MailChimp.Net.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.EmailTemplateModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.OutboundModels.TtsModels;
using OmniApp.Domain.RCSModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using RazorLight;
using System.ComponentModel;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class CreateTTSTemplateController(ITTSTemplatesService tTSTemplatesService, IWorkContext workContext,IUsersService usersService, IEmailNotificationSendingService emailSendingService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
        #region GridData
        /// <summary>
        /// Author : Roshni
        /// Retrieves a list of templates based on optional filter criteria such as TemplateName and Status.
        /// Applies default filtering to exclude templates with Status = 0.
        /// Supports pagination and AJAX partial rendering for grid updates.
        /// </summary>
        /// <param name="TemplateName">Optional template name to filter the results.</param>
        /// <param name="Status">Optional status value to filter the templates.</param>
        /// <param name="page">The page number for pagination (default is 1).</param>
        /// <param name="rows">Optional number of rows per page (default is 10 if not specified).</param>
        /// <returns>
        /// A <see cref="Task{IActionResult}"/> that renders a partial view "_IndexGrid" with the filtered list of templates.
        /// Returns the result as a partial view for AJAX requests.
        /// </returns>
        public virtual async Task<IActionResult> TemplateList(string TemplateName = "", string Status = "", int page = 1, int? rows = null)
        {
            var currentuser = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(TemplateName))
                searchKeyValue.Add("TemplateName", TemplateName);
            if (!string.IsNullOrEmpty(Status))
                searchKeyValue.Add("Status", Status);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            if ((EnumUserRoles)currentuser.RoleId == EnumUserRoles.Admin)
            {
                // Admin: See all data
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = "0" });
            }
            else if((EnumUserRoles)currentuser.RoleId == EnumUserRoles.Reseller)
            {
                var subUsers = await usersService.GetParentAllChildUserIdsAsync(workContext.CurrentUser.UserId);
                if (subUsers != null && subUsers.Any())
                {
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.In, Column = "UserId", ColumnValue = string.Join(",", subUsers) });
                }
                else
                {
                    // Add no records are shown
                    whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = -1 });
                }

            }
            else {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = currentuser.UserId });
            }
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await tTSTemplatesService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }
        #endregion

        /// <summary>
        /// Author : Roshni
        /// Adds a new TTS template or updates an existing one based on the provided model.
        /// Serializes the full model into a JSON string to store as a component of the template.
        /// Handles creation and update logic based on the presence of a TtsTemplateId.
        /// </summary>
        /// <param name="model">The <see cref="TtsTemplateModel"/> containing template data sent from the client.</param>
        /// <returns>
        /// A JSON result indicating success or failure, and a redirect URL if the operation was successful.
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> AddUpdateTemplateData([FromBody] TtsTemplateModel model)
        {
            try
            {
                string components = JsonConvert.SerializeObject(model);
                if (model.TtsTemplateId == 0)
                {
                    TTSTemplates objTemplate = new TTSTemplates
                    {
                        TemplateName = model.TemplateName,
                        TemplateText = model.TemplateText,
                        TemplateType = model.TemplateType,
                        CreatedDateTime = DateTime.Now,
                        Component = components,
                        UserId = workContext.CurrentUser.UserId,
                        Status = (int)EnumTemplateStatus.Pending,
                        DtmfRetryCount = model.RetryCount,
                        Language = model.Language,
                        IsDTMF = model.IsDTMF,
                        ThankYouFile = model.ThankYouFile,
                    };
                    await tTSTemplatesService.AddAsync(objTemplate);
                    _ = Task.Run(async () =>
                    {
                        await emailSendingService.SendTemplateCreatedNotificationEmailAsync(objTemplate.UserId, objTemplate.TemplateName, "TTS Template");
                    });
                }
                else
                {
                    var objTemplate = await tTSTemplatesService.GetByIdAsync(model.TtsTemplateId);
                    if (objTemplate != null)
                    {
                        objTemplate.TemplateName = model.TemplateName;
                        objTemplate.TemplateText = model.TemplateText;
                        objTemplate.TemplateType = model.TemplateType;
                        objTemplate.Component = components;
                        objTemplate.UserId = workContext.CurrentUser.UserId;
                        objTemplate.Status = model.Status;
                        objTemplate.DtmfRetryCount = model.RetryCount;
                        objTemplate.Language = model.Language;
                        objTemplate.IsDTMF = model.IsDTMF;
                        objTemplate.ThankYouFile = model.ThankYouFile;
                        await tTSTemplatesService.UpdateAsync(objTemplate);
                        _ = Task.Run(async () =>
                        {
                            await emailSendingService.SendTemplateCreatedNotificationEmailAsync(objTemplate.UserId, objTemplate.TemplateName,"TTS Template");
                        });
                    }
                }
                string redirectUrl = Url.Action("Index", "CreateTTSTemplate", new { Areas = "Voice" });
                return Json(new { success = true, redirectUrl = redirectUrl });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Exception " + ex.ToString() });
            }
        }
        /// <summary>
        /// Author : Roshni
        /// Loads the template data for editing if a valid template ID is provided; otherwise, returns an empty model for creating a new template.
        /// Deserializes the stored component JSON into a TtsTemplateModel to pre-fill the form fields.
        /// </summary>
        /// <param name="ttsTemplateId">The ID of the TTS template to edit. If 0, a new template is assumed.</param>
        /// <returns>
        /// A view populated with an existing template's data if found, or an empty model for adding a new one.
        /// Redirects to Index with an error message if the template is not found.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> AddEditTemplate(int ttsTemplateId)
        {
            TtsTemplateModel model = new TtsTemplateModel();

            int templateId = 0;
            int.TryParse(ttsTemplateId.ToString(), out templateId);
            if (ttsTemplateId > 0)
            {
                var templates = await tTSTemplatesService.GetByIdAsync(templateId);
                if (templates == null)
                {
                    TempData["ErrorMessage"] = "Template not found.";
                    return RedirectToAction("Index");
                }
                var component = JsonConvert.DeserializeObject<TtsTemplateModel>(templates.Component);
                // var blocks = JsonConvert.DeserializeObject<List<Block>>(component?.Blocks);
                model = new TtsTemplateModel
                {
                    TtsTemplateId = templates.TtsTemplateId,
                    TemplateName = templates.TemplateName,
                    TemplateText = templates.TemplateText,
                    TemplateType = templates.TemplateType,
                    CreatedDateTime = templates.CreatedDateTime,
                    Component = templates.Component,
                    Blocks = component?.Blocks,
                    UserId = templates.UserId,
                    Status = templates.Status,
                    RetryCount = templates.DtmfRetryCount,
                    Language = templates.Language,
                    IsDTMF = templates.IsDTMF,
                    ThankYouFile = templates.ThankYouFile
                };
            }
            return View(model);
        }
        /// <summary>
        /// Author : Roshni
        /// Updates the status of a TTS template based on the provided template ID and desired status.
        /// </summary>
        /// <param name="ttsTemplateId">The ID of the TTS template to update.</param>
        /// <param name="statusToUpdate">The new status to apply, from the EnumFileStatus enum.</param>
        /// <returns>
        /// A JSON result indicating success or failure, with a corresponding message.
        /// Returns a failure if the template is not found, the status is invalid, or an exception occurs.
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> ChangeStatus(int ttsTemplateId, EnumTemplateStatus statusToUpdate)
        {
            bool success = false;
            string resultMessage = string.Empty;
            string requestStatusText = string.Empty;

            try
            {
                var template = await tTSTemplatesService.GetByIdAsync(ttsTemplateId);

                if (template == null)
                {
                    resultMessage = "Template not found.";
                }
                else if (!Enum.IsDefined(typeof(EnumTemplateStatus), statusToUpdate))
                {
                    resultMessage = "Invalid status value.";
                }
                else if (statusToUpdate == EnumTemplateStatus.Pending)
                {
                    resultMessage = "No change applied for 'Pending' status.";
                }
                else
                {
                    // Update status
                    template.Status = (int)statusToUpdate;
                    await tTSTemplatesService.UpdateAsync(template);

                    success = true;
                    resultMessage = statusToUpdate == EnumTemplateStatus.Approve
                        ? "Template approved successfully."
                        : "Template disapproved successfully.";

                    requestStatusText = statusToUpdate == EnumTemplateStatus.Approve ? "Approved" : "Disapproved";

                    // Email logic
                    _ = Task.Run(async () =>
                    {
                        await emailSendingService.SendTemplateApprovalStatusEmailAsync(template.UserId, template.TemplateName, "TTS Template", requestStatusText);
                    });
                }
            }
            catch (Exception ex)
            {
                resultMessage = $"Exception: {ex.Message}";
            }

            return Json(new { success, message = resultMessage });
        }


        /// <summary>
        /// Author : Roshni
        /// Deletes a TTS template by its ID.
        /// Returns a JSON response indicating success or failure.
        /// </summary>
        /// <param name="ttsTemplateId">The ID of the template to be deleted.</param>
        /// <returns>
        /// A JSON result with a success flag and a message indicating the outcome of the deletion operation.
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> DeleteTtsTemplate(int ttsTemplateId)
        {
            int templateId = 0;
            int.TryParse(ttsTemplateId.ToString(), out templateId);
            try
            {
                var result = await tTSTemplatesService.DeleteAsync(templateId);
                if (result != 0)
                {
                    return Json(new { success = true, message = "Template deleted successfully." });
                }
                else
                {
                    return Json(new { success = false, message = "Template not found or already deleted." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.ToString() });
            }
        }
    }
}
