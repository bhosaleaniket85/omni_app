using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.WhatsAppModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.WAMessage.Controllers
{
	[Authorize]
	[Area("WAMessage")]
	[Route("[area]/[controller]/[action]")]
	[ProductAccess(EnumProducts.WhatsApp)]
	public class WAQRCodesController(IWorkContext workContext, IWAQRCodesService wAQRCodesService,Lazy<IWABAChannelService> channelService) : BaseController
	{
		public IActionResult Index()
		{
			return View();
		}

		#region Grid List
		/// <summary>
		/// Author: Zeni  
		/// This method loads QRCodes records with filters like message.
		/// </summary>
		/// <param name="page">Current page number</param>
		/// <param name="rows">Rows per page</param>
		/// <param name="message">Message text to filter</param>
		/// <returns>Partial view with filtered records</returns>
		[HttpGet]
		public async Task<IActionResult> QRCodeList(int page = 1, int? rows = null, string message = "")
		{
			var user = workContext.CurrentUser;
			if (user == null)
			{
				ErrorNotification("User not found.", true);
				return PartialView("_IndexGrid", new List<WAQRCodes>());
			}
			else
			{
				var searchKeyValue = new Dictionary<string, string>();

				if (!string.IsNullOrEmpty(message))
					searchKeyValue.Add("message", message);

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

				DataSourceResult result = await wAQRCodesService.GetListForGrid(request);
				ViewBag.TotalRows = result.Total;
				if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
				{
					return PartialView("_IndexGrid", result.Data);
				}
				return PartialView("_IndexGrid", result.Data);
			}
		}
		#endregion

		/// <summary>
		/// Author: Zeni  
		/// Fetches QR Code by ID for editing or returns an empty model for new entry.
		/// </summary>
		/// <param name="id">QRCode ID</param>
		/// <returns>Partial View with QRCode data</returns>
		[HttpGet]
		public async Task<IActionResult> GetQRCode(int id)
		{
			var userId = workContext.CurrentUser.UserId;
			var channels = await channelService.Value.GetActiveChannelsByUserId(userId);
			ViewBag.Channels = channels.Select(channel => new
			{
				Value = channel.WABANumber,
				Text = channel.WABANumber
			}).ToList();

			WAQRCodeModel model;

			if (id == 0)
			{
				model = new WAQRCodeModel();
			}
			else
			{
				var qrCode = await wAQRCodesService.GetByIdAsync(id);
				model = qrCode == null ? new WAQRCodeModel() : new WAQRCodeModel
				{
					Code = qrCode.Code,
					ShortLink = qrCode.ShortLink,
					MessageText = qrCode.MessageText,
					ImageLink = qrCode.ImageLink,
					Type = qrCode.Type,
					WABANumber = qrCode.WABANumber,
					WAQRCodeId = id
				};
			}
			return PartialView("_AddOrEditQRCode", model);
		}

		#region Add or Edit QR Code
		/// <summary>
		/// Author: Zeni  
		/// Adds a new QR Code or updates an existing one based on model's ID.
		/// </summary>
		/// <param name="model">WAQRCodeModel with contact info</param>
		/// <returns>JSON result indicating success or failure</returns>
		[HttpPost]
		public async Task<IActionResult> AddOrEditQRCode(WAQRCodeModel model)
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
				var channel = await channelService.Value.GetActiveChannelByWABANumber(model.WABANumber, model.UserId);
				if (channel is null)
					return Json(new { success = false, message = "Channel not found." });

				model.UserId = workContext.CurrentUser.UserId;
				var entity = new WAQRCodes
				{
					WAQRCodeId = model.WAQRCodeId,
					UserId = model.UserId,
					WABANumber = model.WABANumber,
					MessageText = model.MessageText,
					Type = model.Type,
					CreatedDate = model.CreatedDate,
					Code = model.Code,
					ImageLink = model.ImageLink,
					ShortLink = model.ShortLink
				};

				var (success, message) = await wAQRCodesService.CreateOrUpdateViaMetaAsync(entity);
				return Json(new { success, message });
			}
			catch (Exception ex)
			{
				return Json(new { success = false, message = $"Error: {ex.Message}" });
			}
		}

		#endregion

		#region Delete QRCode
		/// <summary>
		/// Author: Zeni  
		/// Deletes a QR Code by ID.
		/// </summary>
		/// <param name="id">QRCode ID</param>
		/// <returns>JSON result indicating success or failure</returns>
		[HttpPost]
		public async Task<IActionResult> DeleteQRCode(int id)
		{
			try
			{
				var (success, message) = await wAQRCodesService.DeleteQRCode(id);
				return Json(new { success, message });
			}
			catch (Exception ex)
			{
				return Json(new { success = false, message = ex.Message });
			}
		}
		#endregion
	}
}
