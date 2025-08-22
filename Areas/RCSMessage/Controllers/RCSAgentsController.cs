using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.RCSModels;
using OmniApp.Domain.UserModels;
using OmniApp.Services.EmailService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Authorize]
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class RCSAgentsController(IRCSAgentService rCSAgentService, IWorkContext workContext, IHttpContextAccessor httpContextAccessor,IUsersService usersService,IEmailNotificationSendingService emailNotificationSendingService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public virtual async Task<IActionResult> RCSAgentList(string RCSAgentName = "", Int32 page = 1, Int32? rows = null)
        {
            var userId = workContext.CurrentUser.UserId;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(RCSAgentName))
                searchKeyValue.Add("RCSAgentName", RCSAgentName);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId });
            DataSourceRequest request = new DataSourceRequest { Page =page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await rCSAgentService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }


        #region User Wise GridData
        [Authorize(Roles = RoleNames.AdminAndReseller)]
        public ActionResult UserAgentIndex()
        {
            return View();
        }
        [Authorize(Roles = RoleNames.AdminAndReseller)]
        [HttpGet]
        public virtual async Task<IActionResult> AllUserAgentList(string RCSAgentName = "", string UserName = "", string AgentStatus="", int page = 1, int? rows = null)
        {
            var currentUser = workContext.CurrentUser;
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(RCSAgentName))
                searchKeyValue.Add("RCSAgentName", RCSAgentName);
            if (!string.IsNullOrEmpty(UserName))
                searchKeyValue.Add("UserName", UserName);
            if (!string.IsNullOrEmpty(AgentStatus))
                searchKeyValue.Add("AgentStatus", AgentStatus);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Admin)
            {
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });//admin
            }
            else if ((EnumUserRoles)currentUser.RoleId == EnumUserRoles.Reseller)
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
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await rCSAgentService.GetAllListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_UserIndexGrid", result.Data);
            }
            return PartialView("_UserIndexGrid", result.Data);
        }

        #endregion

        [HttpPost]
        public async Task<IActionResult> UploadImage([FromForm] IFormFile file, [FromForm] string inputName)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return Json(new { success = false, message = "No file uploaded" });

                string fileType, prefix;

                if (inputName == "AgentLogo")
                {
                    fileType = "AgentLogo";
                    prefix = "Logo_";
                }
                else if (inputName == "AgentImage")
                {
                    fileType = "AgentImage";
                    prefix = "Image_";
                }
                else
                {
                    return Json(new { success = false, message = "Invalid input name." });
                }

                string baseFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "RCSMediaLib", fileType);
                if (!Directory.Exists(baseFolder))
                    Directory.CreateDirectory(baseFolder);

                string fileExt = Path.GetExtension(file.FileName);
                string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 5);
                string newFileName = $"{prefix}{uniqueId}{fileExt}";
                string fullPath = Path.Combine(baseFolder, newFileName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                string relativePath = $"/RCSMediaLib/{fileType}/{newFileName}";
                string domainUrl = $"{httpContextAccessor.HttpContext.Request.Scheme}://{httpContextAccessor.HttpContext.Request.Host}";
                string filePath = $"{domainUrl}{relativePath.Replace("\\", "/")}";

                // Store the final file path in ViewBag
                ViewBag.UploadedFilePath = filePath;

                return Json(new
                {
                    success = true,
                    fileName = newFileName,
                    relativePath,
                    filePath
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        [HttpPost]
        public async Task<IActionResult> AddOrEditRCSAgent(RCSAgentModel model)
        {
            try
            {
                int rCSAgentId = model.RCSAgentId;
                var userId = workContext.CurrentUser.UserId;
                if (rCSAgentId == 0)
                {
                    var existingAgent = await rCSAgentService.GetByAgentNameAndUserIdAsync(model.AgentName.Trim(), userId);
                    if (existingAgent != null)
                    {
                        return Json(new { success = false, message = "Agent Name already exists. Please choose a different name." });
                    }

                    if (workContext.CurrentUser.UserRole == EnumUserRoles.Admin)
                    {
                        var existingAgentId = await rCSAgentService.GetByAgentIdAndUserIdAsync(model.AgentID.Trim(), userId);
                        if (existingAgentId != null)
                        {
                            return Json(new { success = false, message = "AgentID already exists. Please choose a different AgentID." });
                        }
                    }

                    RCSAgents objAgent = new RCSAgents
                    {
                        AgentName = model.AgentName,
                        AgentDisplayName = model.AgentDisplayName,
                        UserId = userId,
                        AgentKey = model.AgentKey,
                        AgentID = model.AgentID,
                        RCSProviderId = model.RCSProviderId,
                        AgentDescription = model.AgentDescription,
                        AgentImage = model.AgentImage,
                        AgentLogo = model.AgentLogo, // Now contains the correct path
                        BrandColor = model.BrandColor,
                        AgentUseCase = model.AgentUseCase,
                        BillingCategory = model.BillingCategory,
                        PhoneNumber = model.PhoneNumber,
                        EmailAddress = model.EmailAddress,
                        Website = model.Website,
                        Message = model.Message,
                        PrivacyPolicyURL = model.PrivacyPolicyURL,
                        ObtinURL = model.ObtinURL,
                        RcsCuttingLimit = model.RcsCuttingLimit,
                        RcsCuttingPercentage = model.RcsCuttingPercentage,
                        RcsCuttingOnAPI = model.RcsCuttingOnAPI,
                        UserWebhookType = model.UserWebhookType,
                        RCSWebhookURL = model.RCSWebhookURL,
                        TCURL = model.TCURL,
                        AggregatorName = model.AggregatorName,
                        POCName = model.POCName,
                        POCMailId = model.POCMailId,
                        Status = (int)EnumAgentStatus.Pending,
                        LastModifyDate = DateTime.Now,
                    };
                    await rCSAgentService.AddAsync(objAgent);
                    //SuccessNotification("RCS Agent Added Successfully.", true);
                    //return RedirectToAction("Index");
                    _ = Task.Run(async () =>
                    {
                        await emailNotificationSendingService.SendTemplateCreatedNotificationEmailAsync(objAgent.UserId, objAgent.AgentName,"RCS Agent");
                    });
                    //SuccessNotification("RCS Agent Added Successfully.", true);
                    //return RedirectToAction("Index");
                    return Json(new { success = true, message = "RCS Agent Added Successfully." });

                }
                else
                {
                    var objAgent = await rCSAgentService.GetByIdAsync(rCSAgentId);
                    if (objAgent != null)
                    {
                        objAgent.AgentName = model.AgentName;
                        objAgent.AgentDisplayName = model.AgentDisplayName;
                        objAgent.AgentKey = model.AgentKey;
                        objAgent.AgentID = model.AgentID;
                        objAgent.RCSProviderId = model.RCSProviderId;
                        objAgent.AgentDescription = model.AgentDescription;
                        objAgent.AgentImage = model.AgentImage;
                        objAgent.AgentLogo = model.AgentLogo; // Now contains the correct path
                        objAgent.BrandColor = model.BrandColor;
                        objAgent.AgentUseCase = model.AgentUseCase;
                        objAgent.BillingCategory = model.BillingCategory;
                        objAgent.PhoneNumber = model.PhoneNumber;
                        objAgent.Status = model.Status;
                        objAgent.UserId = model.UserId;
                        objAgent.EmailAddress = model.EmailAddress;
                        objAgent.Website = model.Website;
                        objAgent.Message = model.Message;
                        objAgent.PrivacyPolicyURL = model.PrivacyPolicyURL;
                        objAgent.ObtinURL = model.ObtinURL;
                        objAgent.RcsCuttingLimit = model.RcsCuttingLimit;
                        objAgent.RcsCuttingPercentage = model.RcsCuttingPercentage;
                        objAgent.RcsCuttingOnAPI = model.RcsCuttingOnAPI;
                        objAgent.UserWebhookType = model.UserWebhookType;
                        objAgent.RCSWebhookURL = model.RCSWebhookURL;
                        objAgent.TCURL = model.TCURL;
                        objAgent.AggregatorName = model.AggregatorName;
                        objAgent.POCName = model.POCName;
                        objAgent.POCMailId = model.POCMailId;
                        objAgent.LastModifyDate = DateTime.Now;
                        await rCSAgentService.UpdateAsync(objAgent);

                    }
                    //SuccessNotification("RCS Agent Updated Successfully.", true);
                    //return RedirectToAction("Index");
                    _ = Task.Run(async () =>
                    {
                        if (workContext.CurrentUser.RoleId == (int)EnumUserRoles.Admin)
                        {
                            string agentStatus = ((EnumAgentStatus)objAgent.Status).ToString();
                            await emailNotificationSendingService.SendTemplateApprovalStatusEmailAsync(objAgent.UserId, objAgent.AgentName, "RCS Agent", agentStatus);
                        }
                        else
                        {
                            await emailNotificationSendingService.SendTemplateCreatedNotificationEmailAsync(objAgent.UserId, objAgent.AgentName, "RCS Agent");
                        }
                    });
                    //SuccessNotification("RCS Agent Updated Successfully.", true);
                    //return RedirectToAction("Index");
                    return Json(new { success = true, message = "RCS Agent Updated Successfully." });
                }
            }
            catch (Exception ex)
            {
                //return Json(new { success = false, message = ex.Message });
                ErrorNotification(ex.Message);
                return RedirectToAction("Index");
            }
        }
       
        [HttpPost]
        public async Task<string> DeleteAgent(int agentId)
        {
            string message = string.Empty;
            try
            {
                var agent = rCSAgentService.UpdateStatusDeletedAsync(agentId);
                message = "Success# Agent Deleted SuccessFully !!";
                return message;
            }
            catch (Exception ex)
            {
                ErrorNotification("Error#" + ex.Message);
                return message;
            }
        }
        [HttpGet]
        public virtual async Task<IActionResult> GetRCsAgent(int rcsAgentId)
        {
            var dbModel = await rCSAgentService.GetByIdAsync(rcsAgentId);

            // Manually map to ViewModel
            var model = new RCSAgentModel
            {
                AgentName = dbModel.AgentName,
                AgentDisplayName = dbModel.AgentDisplayName,
                UserId = dbModel.UserId,
                RCSProviderId = dbModel.RCSProviderId,
                AgentKey = dbModel.AgentKey,
                AgentID = dbModel.AgentID,
                AgentDescription = dbModel.AgentDescription,
                AgentImage = dbModel.AgentImage,
                AgentLogo = dbModel.AgentLogo, // Now contains the correct path
                BrandColor = dbModel.BrandColor,
                AgentUseCase = dbModel.AgentUseCase,
                BillingCategory = dbModel.BillingCategory,
                PhoneNumber = dbModel.PhoneNumber,
                EmailAddress = dbModel.EmailAddress,
                Website = dbModel.Website,
                Message = dbModel.Message,
                PrivacyPolicyURL = dbModel.PrivacyPolicyURL,
                ObtinURL = dbModel.ObtinURL,
                RcsCuttingLimit = dbModel.RcsCuttingLimit,
                RcsCuttingPercentage = dbModel.RcsCuttingPercentage,
                RcsCuttingOnAPI = dbModel.RcsCuttingOnAPI,
                UserWebhookType = dbModel.UserWebhookType,
                RCSWebhookURL = dbModel.RCSWebhookURL,
                TCURL = dbModel.TCURL,
                AggregatorName = dbModel.AggregatorName,
                POCName = dbModel.POCName,
                POCMailId = dbModel.POCMailId,
                Status = dbModel.Status,
                LastModifyDate = DateTime.Now,
            };

            return PartialView("_AddEditRCSAgent", model);
        }
       
        [HttpGet]
        public async Task<JsonResult> CheckAgentNameExists(string name, int userId, string agentId)
        {
            var agentByNameAndUserId = await rCSAgentService.GetByAgentNameAndUserIdAsync(name, userId);

            var agentById = await rCSAgentService.GetByAgentIdAndUserIdAsync(agentId, userId); // Assuming rCSAgentService has GetByAgentId

            bool exists = (agentByNameAndUserId != null) || (agentById != null);

            return Json(new { exists = exists });
        }

        [HttpGet]
        public virtual async Task<IActionResult> GetDownloadRCsAgent(int rcsAgentId)
        {
            var dbModel = await rCSAgentService.GetByIdAsync(rcsAgentId);

            var userName = await usersService.GetUserNameByUserId(dbModel.UserId);

            // Manually map to ViewModel
            var model = new RCSAgentModel
            {
                AgentName = dbModel.AgentName,
                AgentDisplayName = dbModel.AgentDisplayName,
                UserId = dbModel.UserId,
                UserName = userName,
                RCSProviderId = dbModel.RCSProviderId,
                RCSProviderName = Enum.GetName(typeof(EnumRcsProviders), dbModel.RCSProviderId),
                AgentKey = dbModel.AgentKey,
                AgentID = dbModel.AgentID,
                AgentDescription = dbModel.AgentDescription,
                AgentImage = dbModel.AgentImage,
                AgentLogo = dbModel.AgentLogo, // Now contains the correct path
                BrandColor = dbModel.BrandColor,
                AgentUseCase = dbModel.AgentUseCase,
                AgentUseCaseName = Enum.GetName(typeof(EnumRCSAccountType), dbModel.AgentUseCase),
                BillingCategory = dbModel.BillingCategory,
                BillingCategoryName = Enum.GetName(typeof(EnumBillingCategory), dbModel.BillingCategory),
                PhoneNumber = dbModel.PhoneNumber,
                EmailAddress = dbModel.EmailAddress,
                Website = dbModel.Website,
                Message = dbModel.Message,
                PrivacyPolicyURL = dbModel.PrivacyPolicyURL,
                ObtinURL = dbModel.ObtinURL,
                RcsCuttingLimit = dbModel.RcsCuttingLimit,
                RcsCuttingPercentage = dbModel.RcsCuttingPercentage,
                RcsCuttingOnAPI = dbModel.RcsCuttingOnAPI,
                UserWebhookType = dbModel.UserWebhookType,
                UserWebhookTypeName = Enum.GetName(typeof(EnumUserWebhookType), dbModel.UserWebhookType),
                RCSWebhookURL = dbModel.RCSWebhookURL,
                TCURL = dbModel.TCURL,
                AggregatorName = dbModel.AggregatorName,
                POCName = dbModel.POCName,
                POCMailId = dbModel.POCMailId,
                Status = dbModel.Status,
                StatusName = Enum.GetName(typeof(EnumAgentStatus), dbModel.Status),

                LastModifyDate = DateTime.Now,
            };

            return PartialView("_DownloadAgentDetails", model);
        }
    }
}
