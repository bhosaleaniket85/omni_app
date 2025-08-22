using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Domain.Commons;
using OmniApp.Domain.WhatsAppModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Areas.WAMessage.Models;
using System.Text.Json;
using WhatsappBusiness.CloudApi.Messages.Requests;

namespace OmniApp.UI.Areas.WAMessage.Controllers
{

	[Authorize]
	[Area("WAMessage")]
	[Route("[area]/[controller]/[action]")]
	[ProductAccess(EnumProducts.WhatsApp)]
	public class TemplatelibraryController(IWebHostEnvironment _env, IWATemplateService waTemplateService, IWorkContext workContext, Lazy<IWABAChannelService> channelService) : Controller
	{
		public IActionResult Index()
		{
			return View();
		}

		/// <summary>
		/// Author: Zeni  
		/// Retrieves the list of predefined templates for a specified language.
		/// </summary>
		/// <param name="lang">Language code (default is "en").</param>
		/// <returns>A JSON object representing the template library.</returns>
		[HttpGet]
		public IActionResult GetTemplates(string lang = "en")
		{
			var supportedLanguages = new[]
			{ "en","hi","gu","ta","te","kn","ml","mr","bn","pa"};

			lang = supportedLanguages.Contains(lang.ToLower()) ? lang.ToLower() : "en";

			var fileName = $"templatelist.{lang}.json";
			var filePath = Path.Combine(_env.WebRootPath, "projectlibs", "WhatsApp", "TemplateLibrary", fileName);

			if (!System.IO.File.Exists(filePath))
				return NotFound(new { message = $"Template file not found for language '{lang}'." });

			var json = System.IO.File.ReadAllText(filePath);
			var templates = JsonConvert.DeserializeObject<TemplateLibraryModel>(json);

			return Json(templates);
		}

		/// <summary>
		/// Author: Zeni  
		/// Checks whether a template name already exists for the current user.
		/// </summary>
		/// <param name="name">The name of the template to check.</param>
		/// <returns>A JSON object indicating whether the name exists.</returns>
		[HttpGet]
		public async Task<IActionResult> CheckTemplateName(string name, string category)
		{
			try
			{
				int userId = workContext.CurrentUser.UserId;
				if (!Enum.TryParse<EnumChannelType>(category, true, out var parsedCategory))
					return Json(new { success = false, message = "Invalid template category." });
				bool exists = await waTemplateService.ExistsAsync(name, (int)parsedCategory, userId);
				return Json(new { exists });
			}
			catch (Exception ex)
			{
				return StatusCode(500, new { error = "An error occurred while checking the template name." });
			}
		}

		[HttpPost]
		public IActionResult CustomiseTemplate([FromBody] WhatsAppTemplateRequest request)
		{
			if (request == null)
			{
				return Json(new { success = false, message = "Invalid data." });
			}
			TempData["TemplateModel"]= System.Text.Json.JsonSerializer.Serialize(request);
			var redirectUrl = Url.Action("AddEditTemplate", "WATemplate");
			return Json(new { success = true, redirectUrl });
		}


		/// <summary>
		/// Author: Zeni  
		/// Submits a new WhatsApp template for the current user.
		/// </summary>
		/// <param name="model">The template submission model.</param>
		/// <returns>A JSON object indicating success or failure and a message.</returns>
		[HttpPost]
		public async Task<IActionResult> SubmitTemplate([FromBody] WhatsAppTemplateRequest model)
		{
			if (model == null || string.IsNullOrWhiteSpace(model.Name))
				return Json(new { success = false, message = "Invalid template name." });

			if (!Enum.TryParse<EnumChannelType>(model.Category, true, out var parsedCategory))
				return Json(new { success = false, message = "Invalid template category." });

			try
			{
				var user = workContext.CurrentUser;
				if (user == null)
					return Json(new { success = false, message = "User not found." });

				var activeChannels = await channelService.Value.GetActiveChannelsByUserId(user.UserId);
				var defaultChannel = activeChannels.FirstOrDefault(c => c.IsDefault);
				if (defaultChannel == null)
					return Json(new { success = false, message = "No Default Channel Found." });

				var options = new JsonSerializerOptions
				{
					IgnoreNullValues = true,
					WriteIndented = true
				};

				string json = System.Text.Json.JsonSerializer.Serialize(model, options);
				var wATemplates = new WATemplatesModel
				{
					UserId = user.UserId,
					FlowId = 0,
					WATemplateName = model.Name,
					WATemplateText = model.Components?.FirstOrDefault(x => x.Type.Equals("BODY", StringComparison.OrdinalIgnoreCase))?.Text ?? string.Empty,
					Category = (int)parsedCategory,
					Component = json,
					LanguageCode = model.Language,
					AllowCategoryChange = false,
					WABABusinessId = $"{defaultChannel.WABABusinessId}-{defaultChannel.WABANumber}",
				};
				var (success, message) = await waTemplateService.SaveTemplateAsync(wATemplates);
				return Json(new { success, message });
			}
			catch (Exception ex)
			{
				return Json(new { success = false, message = ex.Message });
			}
		}

	}
}
