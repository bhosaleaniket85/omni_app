using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.WhatsAppModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using System.Text.Json;
using WhatsappBusiness.CloudApi.Messages.Requests;

namespace OmniApp.UI.Areas.WAMessage.Controllers
{
	[Authorize]
	[Area("WAMessage")]
	[Route("[area]/[controller]/[action]")]
	[ProductAccess(EnumProducts.WhatsApp)]
	public class WATemplateController(IWorkContext workContext, IWATemplateService waTemplateService, IWABAChannelService channelService, IWAMediaUploadsService uploadsService, IWebHostEnvironment webHostEnvironment, IConfiguration configuration) : BaseController
	{
		public IActionResult Index(int? page)
		{
			ViewBag.CurrentPage = page ?? 1;
			return View();
		}
		#region GridData
		public virtual async Task<IActionResult> TemplateList(string Name = "", string Status = "", string Category = "", string TemplateType = "", string ModifyDate = "", int page = 1, int? rows = null)
		{
			var userId = workContext.CurrentUser.UserId;

			IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();

			if (!string.IsNullOrEmpty(Name))
				searchKeyValue.Add("Name", Name);
			if (!string.IsNullOrEmpty(Status))
				searchKeyValue.Add("Status", Status);
			if (!string.IsNullOrEmpty(Category))
				searchKeyValue.Add("Category", Category);

			List<DataSourceFilter> whereFilter = new List<DataSourceFilter>
			{
				new DataSourceFilter { FilterType = FilterType.Equal, Column = "UserId", ColumnValue = userId }
			};

			DataSourceRequest request = new DataSourceRequest
			{
				Page = page,
				Rows = rows ?? 10,
				SearchKeyValue = searchKeyValue,
				WhereFilter = whereFilter
			};

			DataSourceResult result = await waTemplateService.GetListForGrid(request);
			ViewBag.TotalRows = result.Total;

			if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
				return PartialView("_IndexGrid", result.Data);

			return PartialView("_IndexGrid", result.Data);
		}
		#endregion

		[HttpGet]
		public IActionResult SetupTemplate()
		{
			return View("_SetupTemplate");
		}

		public IActionResult TemplatePreview()
		{
			return View("_TemplatePreview");
		}
		public IActionResult ButtonComponent(string type)
		{
			if (string.IsNullOrEmpty(type))
				return BadRequest("Invalid type");

			ViewBag.ButtonType = type;
			return PartialView("_ButtonComponent");
		}

		[HttpPost]
		public IActionResult ProcessTemplateSelection([FromBody] WATemplatesModel model)
		{
			if (model.Category > 0 && !string.IsNullOrEmpty(model.TemplateType))
			{
				TempData["SelectedCategory"] = model.Category;
				TempData["SelectedType"] = model.TemplateType;
				return Ok();
			}

			return BadRequest("Invalid category or template type.");
		}

		[HttpGet]
		public async Task<IActionResult> AddEditTemplate(long? id)
		{
			int userId = workContext.CurrentUser.UserId;
			var model = new WATemplatesModel();

			if (id.HasValue)
			{
				var template = await waTemplateService.GetByIdAsync(id.Value);
				if (template != null)
				{
					model = new WATemplatesModel
					{
						WATemplateId = template.WATemplateId,
						WATemplateName = template.WATemplateName,
						WATemplateText = template.WATemplateText,
						LanguageCode = template.LanguageCode,
						Category = template.Category,
						Component = template.Component,
						WABABusinessId = template.WABABusinessId + "-" + template.WABANumber,
						UserId = template.UserId,
						TemplateType = template.TemplateType,
						FlowId = template.FlowId,
						AllowCategoryChange = template.AllowCategoryChange,
						MediaURL = template.MediaURL
					};

					TempData["SelectedCategory"] = template.Category;
					TempData["SelectedType"] = template.TemplateType;
				}
			}
			else
			{
				if (TempData["TemplateModel"] is string jsonModel && !string.IsNullOrEmpty(jsonModel))
				{
					try
					{
						var request = JsonSerializer.Deserialize<WhatsAppTemplateRequest>(jsonModel);
						if (request != null)
						{
							model.WATemplateName = request.Name;
							model.LanguageCode = request.Language;
							model.AllowCategoryChange = request.AllowCategoryChange;
							model.Component = jsonModel;

							if (Enum.TryParse<EnumChannelType>(request.Category, true, out var parsedCategory1))
							{
								model.Category = (int)parsedCategory1;
								model.TemplateType = parsedCategory1 switch
								{
									EnumChannelType.Authentication => "one_time_password",
									EnumChannelType.Utility => "default",
									_ => "default"
								};
							}
							else
							{
								model.Category = 0;
								model.TemplateType = "default";
							}
						}
					}
					catch
					{
						// ignore deserialization error, fallback to TempData or defaults
					}
				}

				if (TempData.Peek("SelectedCategory") is int parsedCategory)
					model.Category = parsedCategory;

				if (TempData.Peek("SelectedType") is string selectedType)
					model.TemplateType = selectedType;
			}

			model.UserId = userId;

			var activeChannels = await channelService.GetActiveChannelsByUserId(userId);
			var distinctWABAs = activeChannels.Select(c => c.WABABusinessId).Distinct().ToList();
			bool isSingleWABA = distinctWABAs.Count == 1;

			ViewBag.HideWABADropdown = isSingleWABA;
			ViewBag.SingleWABAValue = isSingleWABA ? distinctWABAs.First() : null;

			ViewBag.WABABusinessList = activeChannels.Select(c => new SelectListItem
			{
				Value = $"{c.WABABusinessId}-{c.WABANumber}",
				Text = $"W({c.WABABusinessId})-{c.WABANumber}"
			}).ToList();

			ViewBag.LanguageList = new List<SelectListItem>
	{
		new SelectListItem { Text = "Arabic", Value = "ar" },
		new SelectListItem { Text = "Arabic (EGY)", Value = "ar_EG" },
		new SelectListItem { Text = "Arabic (UAE)", Value = "ar_AE" },
		new SelectListItem { Text = "Arabic (LBN)", Value = "ar_LB" },
		new SelectListItem { Text = "Arabic (MAR)", Value = "ar_MA" },
		new SelectListItem { Text = "Arabic (QAT)", Value = "ar_QA" },
		new SelectListItem { Text = "Arabic (SAU)", Value = "ar_SA" },
		new SelectListItem { Text = "English", Value = "en" },
		new SelectListItem { Text = "English (AUS)", Value = "en_AU" },
		new SelectListItem { Text = "English (CAN)", Value = "en_CA" },
		new SelectListItem { Text = "English (GHA)", Value = "en_GH" },
		new SelectListItem { Text = "English (IND)", Value = "en_IN" },
		new SelectListItem { Text = "English (IRL)", Value = "en_IE" },
		new SelectListItem { Text = "English (JAM)", Value = "en_JM" },
		new SelectListItem { Text = "English (MYS)", Value = "en_MY" },
		new SelectListItem { Text = "English (NZL)", Value = "en_NZ" },
		new SelectListItem { Text = "English (QAT)", Value = "en_QA" },
		new SelectListItem { Text = "English (SGP)", Value = "en_SG" },
		new SelectListItem { Text = "English (UK)", Value = "en_GB" },
		new SelectListItem { Text = "English (US)", Value = "en_US" },
		new SelectListItem { Text = "English (UGA)", Value = "en_UG" },
		new SelectListItem { Text = "English (ZAF)", Value = "en_ZA" }
	};

			return View(model);
		}


		[HttpPost]
		public async Task<IActionResult> SaveTemplate(WATemplatesModel model)
		{
			try
			{
				if (model == null)
				{
					return Json(new { success = false, message = "Template data cannot be null." });
				}

				if (!ModelState.IsValid)
				{
					var errorMessages = ModelState.Values
						.SelectMany(v => v.Errors)
						.Select(e => e.ErrorMessage)
						.ToList();

					return Json(new { success = false, message = string.Join("; ", errorMessages) });
				}

				var user = workContext.CurrentUser;
				if (user == null)
					return Json(new { success = false, message = "User Not Found." });

				if (model.WABABusinessId == "0")
					return Json(new { success = false, message = "Please Select Waba Account" });

				model.UserId = user.UserId;

				var (success, message) = await waTemplateService.SaveTemplateAsync(model);
				if (success)
					return Json(new { success = true, message = "Template saved successfully." });
				else
					return Json(new { success = false, message = message ?? "Failed to save template." });
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[SaveTemplate Error] {ex.Message}");
				return Json(new { success = false, message = "An unexpected error occurred while saving the template." });
			}
		}

		[HttpPost]
		public async Task<IActionResult> RetriveTemplates()
		{
			var userid = workContext.CurrentUser.UserId;
			await waTemplateService.RetriveTemplatesFromMeta(userid);
			return Ok();
		}

		[RequestSizeLimit(152428800)] // 150MB
		[HttpPost]
		public async Task<IActionResult> UploadMedia(IFormFile mediaFile, string username, string originalFileName, string WABABusinessId, [FromServices] IHttpContextAccessor httpContextAccessor)
		{
			var user = workContext.CurrentUser;
			if (mediaFile == null || mediaFile.Length == 0)
			{
				return BadRequest("No file uploaded");
			}

			try
			{
				var savedMedia = await MediaHelperService.SaveMediaFileAsync(
										   mediaFile,
										   ChatMediaType.Template,
										   user.UserName,
										   0,
										   webHostEnvironment,
										   configuration);

				var uploadResult = await uploadsService.UploadMediaAsync(savedMedia.MimeType, savedMedia.PhysicalPath, WABABusinessId, user.UserId, savedMedia.FileBytes.Length, savedMedia.FileName, savedMedia.LiveUrl);

				return Json(new
				{
					status = uploadResult.Success,
					message = uploadResult.Message,
					url = savedMedia.LiveUrl,
					hValue = uploadResult.Hvalue
				});
			}
			catch (Exception ex)
			{
				return Json(new
				{
					success = false,
					message = $"Error uploading file: {ex.Message}"
				});
			}
		}

		[HttpGet]
		public async Task<IActionResult> CheckTemplateName(string name, int category)
		{
			int userId = workContext.CurrentUser.UserId;
			bool exists = await waTemplateService.ExistsAsync(name, category, userId);
			return Json(new { exists });
		}


	}
}
