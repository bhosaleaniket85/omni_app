using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class TTSTemplateController(ITTSTemplateService ttsTemplateService, IWorkContext workContext, IUsersService usersService) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            var usersList = await usersService.GetAllUsersList();
            ViewBag.UsersList = new SelectList(usersList, "UserId", "UserName");
            //var user = workContext.CurrentUser;
            //var usersList = await usersService.GetUsersList(user.UserId, user.RoleId);
            //ViewBag.UsersList = new SelectList(usersList, "UserId", "UserName");

            // List of all possible parameters
            var allParameters = new List<string> { "F1", "V1", "F2", "V2", "F3", "V3", "F4", "V4", "F5", "V5", "F6", "V6", "F7", "V7", "F8", "V8", "F9", "V9", "F10", "V10", "FTNX" };
            ViewBag.AllParameters = allParameters;
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from TTSTemplate Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="templateName"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return Templates List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> TemplateList(string userId = "", string templateName = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            var user = workContext.CurrentUser;

            if (!string.IsNullOrEmpty(userId))
                searchKeyValue.Add("UserId", userId);
            if (!string.IsNullOrEmpty(templateName))
                searchKeyValue.Add("TemplateName", templateName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "TemplateId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };          

            DataSourceResult result = await ttsTemplateService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Mayuri
        /// Get TemplateDetailsByTemplateId from TTSTemplate Table
        /// </summary>
        /// <param name="templateId"></param>
        /// <returns>Return TemplateDetails Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetTemplate(int templateId)
        {
            TTSTemplate model = await ttsTemplateService.GetByIdAsync(templateId);
            var usersList = await usersService.GetAllUsersList();
            ViewBag.UsersList = new SelectList(usersList, "UserId", "UserName");
            // List of all possible parameters
            var allParameters = new List<string> { "F1", "V1", "F2", "V2", "F3", "V3", "F4", "V4", "F5", "V5", "F6", "V6", "F7", "V7", "F8", "V8", "F9", "V9", "F10", "V10", "FTNX" };
            ViewBag.AllParameters = allParameters;
            return PartialView("_AddOrEditTemplate", model);
        }
       
        /// <summary>
        /// Author :  Mayuri
        /// This Method Add or Edit Template
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddUpdateTemplateData(TTSTemplate model, IFormCollection form)
        {
            try
            {
                string message = string.Empty;
                var user = workContext.CurrentUser;
                // here parameterName is get from IFormCollection form
                string parameterName = string.IsNullOrEmpty(form["ParameterName"]) ? string.Empty : form["ParameterName"].ToString();

                if (!string.IsNullOrWhiteSpace(model.TemplateName))
                {
                    if (!string.IsNullOrWhiteSpace(parameterName))
                    {
                        if (model.TemplateId == 0)
                        {
                            // var templateIdHasher = new Core.SequrityControllers.PasswordHasher();
                            //string templateId = templateIdHasher.HashPassword(template.TemplateName);
                            string templateId = model.TemplateName;

                            TTSTemplate objTemplate = new TTSTemplate
                            {
                                TemplateName = model.TemplateName,
                                IsActive = model.IsActive,
                                RetryCount = model.RetryCount,
                                Language = model.Language,
                                //ParameterName = model.ParameterName,
                                ParameterName = parameterName,
                                UserId = model.UserId,
                                CreatedDateTime = DateTime.Now,
                                //EncryptId = model.TemplateName   // TemplateName for encryption
                                EncryptId = templateId
                            };
                            await ttsTemplateService.AddAsync(objTemplate);
                            SuccessNotification("Template Added Successfully.", true);
                            return RedirectToAction("Index");
                        }
                        else
                        {
                            var objTemplate = await ttsTemplateService.GetByIdAsync(model.TemplateId);
                            if (objTemplate != null)
                            {
                                objTemplate.TemplateName = model.TemplateName;
                                objTemplate.IsActive = model.IsActive;
                                objTemplate.RetryCount = model.RetryCount;
                                objTemplate.Language = model.Language;
                                //objTemplate.ParameterName = model.ParameterName;
                                objTemplate.ParameterName = parameterName;
                                objTemplate.UserId = model.UserId;
                                objTemplate.CreatedDateTime = DateTime.Now;
                                await ttsTemplateService.UpdateAsync(objTemplate);
                            }
                            SuccessNotification("Template Updated Successfully.", true);
                            return RedirectToAction("Index");
                        }
                    }
                    else
                    {
                        message = "Error# ParameterName Cannot be Blank !!";
                        SuccessNotification(message, true);
                    }
                }
                else
                {
                    message = "Error# TemplateName Cannot be Blank !!";
                    SuccessNotification(message, true);
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// Delete TemplateDetailsBytemplateId from TTSTemplate Table
        /// </summary>
        /// <param name="templateId"></param>
        /// <returns></returns>
        public async Task<string> DeleteTemplate(int templateId)
        {
            string message = string.Empty;
            try
            {
                // Delete from TTSTemplateConfiguration table
                var templateConfigData = await ttsTemplateService.GetTemplateConfigDetailsByTemplateId(templateId);
                if (templateConfigData != null)
                {
                    //var res = await ttsTemplateService.Delete(templateConfigData.TemplateId);
                    int id = 100;
                    var res = await ttsTemplateService.Delete(id);
                    if (res == 0)
                    {
                        return "Error# Occurred while deleting Configuration Data !!";
                    }
                }

                // Delete from TTSTemplate table
                var result = await ttsTemplateService.DeleteAsync(templateId);
                if (result != 0)
                {
                    return "Success# Template Deleted Successfully.";
                }
                else
                {
                    return "Error# Template Not Found !!";
                }
            }
            catch (Exception ex)
            {
                return "Error# " + ex.Message;
            }
        }
    }
}


