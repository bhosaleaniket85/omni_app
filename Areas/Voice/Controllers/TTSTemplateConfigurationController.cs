using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class TTSTemplateConfigurationController(ITTSTemplateService ttsTemplateService, IResourceFilesService resourceFilesService, IWorkContext workContext) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> Index(string EncryptId)
        {
            int templateId = 0;
            int userId = 0;
            if (!string.IsNullOrWhiteSpace(EncryptId))
            {
                //var user = workContext.CurrentUser;
                var templateDetails = ttsTemplateService.GetDataByEncryptId(EncryptId).Result;
                templateId = templateDetails.TemplateId;
                userId = templateDetails.UserId;
                TempData["TemplateId"] = templateId;
                TempData.Keep();

                List<string> selectedParameterList = templateDetails.ParameterName.Split(',').ToList();
                ViewBag.ParameterName = new SelectList(selectedParameterList);

                //var soundFileResourcesList = await resourceFilesService.GetApprovedFileList(user.UserId);
                var soundFileResourcesList = await resourceFilesService.GetApprovedFileList(userId);
                ViewBag.VoiceFiles = new SelectList(soundFileResourcesList, "SoundFileName", "SoundFileName");
                return View();
            }
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from TTSTemplateConfiguration Table and Bind in MVC Gridview
        /// </summary>      
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return Templates List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> TemplateConfigurationList(int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "TemplateConfigId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };

            if (TempData["TemplateId"] != null)
            {
                int templateId = (int)TempData["TemplateId"];
                TempData.Keep();
                string where = $"TemplateId = {templateId}";
                DataSourceResult result = await ttsTemplateService.GetTemplateConfigListForGrid(request, where);
                ViewBag.TotalRows = result.Total;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_TemplateConfigGrid", result.Data);
                }
                return PartialView("_TemplateConfigGrid", result.Data);
            }
            return PartialView("_TemplateConfigGrid");
        }

        /// <summary>
        /// Author :  Mayuri
        /// Get TemplateConfigDetailsBytemplateConfigId from TTSTemplateConfiguration Table
        /// </summary>
        /// <param name="templateConfigId"></param>
        /// <returns>Return TemplateDetails Model</returns>
        [HttpGet]       
        public async Task<IActionResult> GetConfigTemplate(int templateConfigId)
        {
            TTSTemplateConfiguration model = await ttsTemplateService.GetTemplateConfigById(templateConfigId);
           // var user = workContext.CurrentUser;

            if (model != null)
            {
                var templateDetails = await ttsTemplateService.GetByIdAsync(model.TemplateId);
                int userId = 0;
                userId = templateDetails.UserId;

                if (templateDetails != null)
                {
                    List<string> selectedParameterList = templateDetails.ParameterName.Split(',').ToList();
                    ViewBag.ParameterName = new SelectList(selectedParameterList);
                    //var soundFileResourcesList = await resourceFilesService.GetApprovedFileList(user.UserId);
                    var soundFileResourcesList = await resourceFilesService.GetApprovedFileList(userId);
                    ViewBag.VoiceFiles = new SelectList(soundFileResourcesList, "SoundFileName", "SoundFileName");
                }
            }
            return PartialView("_AddOrEditTemplateConfig", model);
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Add Update template data
        /// </summary>
        /// <param name="modelData"></param>
        /// <returns></returns>   
        [HttpPost]
        public async Task<IActionResult> AddUpdateTemplateConfig(TTSTemplateConfiguration modelData)
        {
            try
            {
                int templateId = Convert.ToInt32(TempData["TemplateId"]);
                if (modelData != null)
                {
                    var attributes = new Dictionary<string, string>();
                    switch (modelData.AsteriskVariable)
                    {
                        case "File":
                            string aliasName = await resourceFilesService.GetFileAliasNameByFileName(modelData.ParameterData);
                            string fileToPlay = aliasName.Remove(aliasName.Length - 4);
                            attributes.Add(modelData.ParameterVariable, fileToPlay);
                            break;
                        case "SayDigit":
                            attributes.Add("IsayD" + modelData.ParameterVariable.Substring(1), modelData.ParameterData);
                            break;
                        case "CustomTTS":
                            attributes.Add("IsTTSV" + modelData.ParameterVariable.Substring(1), modelData.ParameterData);
                            break;
                        case "SayNumber":
                            attributes.Add("IsSayN" + modelData.ParameterVariable.Substring(1), modelData.ParameterData);
                            attributes.Add("IsayD" + modelData.ParameterVariable.Substring(1), "false");
                            break;
                        default:
                            break;
                    }

                    string templateJson = JsonConvert.SerializeObject(attributes);


                    if (modelData.TemplateConfigId == 0)
                    {
                        if (!await ttsTemplateService.GetTemplateConfigByParameterName(modelData.ParameterVariable, templateId))
                        {
                            TTSTemplateConfiguration configuration = new TTSTemplateConfiguration
                            {
                                AsteriskVariable = modelData.AsteriskVariable,
                                ParameterVariable = modelData.ParameterVariable,
                                ParameterData = modelData.ParameterData,
                                TemplateId = templateId,
                                TemplateJson = templateJson
                            };
                            await ttsTemplateService.AddAsync(configuration);
                            TempData["SuccessMsg"] = "Template Configuration Added Successfully..";
                        }
                        else
                        {
                            TempData["ErrorMsg"] = "ParameterVariable already exists!..";
                        }
                    }
                    else
                    {
                        var existingConfig = await ttsTemplateService.GetTemplateConfigById(modelData.TemplateConfigId);
                        if (existingConfig != null)
                        {
                            //existingConfig.AsteriskVariable = modelData.AsteriskVariable;
                            existingConfig.AsteriskVariable = existingConfig.AsteriskVariable;
                            //existingConfig.ParameterVariable = modelData.ParameterVariable;
                            existingConfig.ParameterVariable = existingConfig.ParameterVariable;
                            existingConfig.ParameterData = modelData.ParameterData;
                            existingConfig.TemplateJson = templateJson;
                            existingConfig.TemplateId = templateId;
                            await ttsTemplateService.UpdateTemplateConfig(existingConfig);
                            TempData["SuccessMsg"] = "Template Configuration Updated Successfully..";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMsg"] = "An error occurred: " + ex.Message;
            }
            return Json(new { success = true });
        }

        /// <summary>
        /// Author :  Mayuri
        /// Delete TemplateDetailsByTemplateConfigId from TTSTemplateConfiguration Table
        /// </summary>
        /// <param name="templateConfigId"></param>
        /// <returns></returns>
        public async Task<string> DeleteTemplate(int templateConfigId)
        {
            string message = string.Empty;
            try
            {
                await ttsTemplateService.DeleteTemplateConfiguration(templateConfigId);
            }
            catch (Exception ex)
            {
                message = ex.Message;
                ErrorNotification("Error#" + message);
            }
            return message;
        }
    }
}
