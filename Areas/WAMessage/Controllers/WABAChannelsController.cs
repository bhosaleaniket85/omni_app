using KarixMeta.CloudApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using System.Text.Json;
using System.Threading;
using WhatsappBusiness.CloudAPI.Response;
namespace OmniApp.UI.Areas.WAMessage.Controllers
{
	[Authorize]
	[Area("WAMessage")]
	[Route("[area]/[controller]/[action]")]
	[ProductAccess(EnumProducts.WhatsApp)]
	public class WABAChannelsController(IWorkContext workContext, IWABAChannelService channelService, Lazy<IKarixMetaOnbordingManager> onbordingManager, IWAUserSettingsService wAUserSettings) : BaseController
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
		public async Task<IActionResult> WABAChannelsList(int page = 1, int? rows = null)
		{
			var user = workContext.CurrentUser;
			if (user == null)
			{
				ErrorNotification("User not found.", true);
				return PartialView("_IndexGrid", Enumerable.Empty<WABAChannels>());
			}
			else
			{
				var searchKeyValue = new Dictionary<string, string>();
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

				DataSourceResult result = await channelService.GetListForGrid(request);
				ViewBag.TotalRows = result.Total;
				if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
				{
					return PartialView("_IndexGrid", result.Data);
				}
				return PartialView("_IndexGrid", result.Data);
			}
		}
		#endregion

		#region Quality Rating
		/// <summary>
		/// Author: Zeni  
		/// Checks the connection status of the current user's WhatsApp Business API phone numbers on Meta.
		/// Retrieves quality rating and verification status for each phone number.
		/// </summary>
		/// <returns>
		/// A list of status messages for each connected phone number. 
		/// Returns an error message if the user is unauthorized or if any exception occurs.
		/// </returns>
		public async Task<List<string>> IsPhoneConnectedOnMeta()
		{
			List<string> results = new List<string>();
			try
			{
				var user = workContext.CurrentUser;
				if (user == null)
				{
					results.Add("Failed:Unauthorized Access.");
					return results;
				}
				results = await channelService.IsPhoneConnectedOnMeta(user.UserId);
			}
			catch (Exception ex)
			{
				results.Add("Failed: " + ex.Message);
			}
			return results;
		}
		#endregion

		#region Update Webhook
		[HttpPost]
		public async Task<IActionResult> UpdateWebhookUrl(int wABAChannelId, string webhookUrl)
		{
			var wABAChannels = await channelService.GetByIdAsync(wABAChannelId);
			if (wABAChannels != null)
			{
				wABAChannels.WebhookUrl = webhookUrl;
				await channelService.UpdateAsync(wABAChannels);
				return Ok();
			}
			return NotFound();
		}
		#endregion

		#region Onbording

		[HttpPost]
		public async Task<IActionResult> SubmitFacebookData()
		{
			using var reader = new StreamReader(Request.Body);
			var body = await reader.ReadToEndAsync();
			var json = JsonSerializer.Deserialize<Dictionary<string, string>>(body);
			var code = json.GetValueOrDefault("accessToken");
			var facebookData = json.GetValueOrDefault("facebookData");
			string uniqueId = DateTime.Now.Ticks.ToString();
			var user = workContext.CurrentUser;

			if (user == null)
			{
				return Json(new { success = false, message = "User context not found." });
			}

			if (!string.IsNullOrEmpty(code))
			{
				var manager = onbordingManager.Value;
				// Step 1: Exchange code for long-lived access token
				var longLivedToken = await manager.GetOnbordClientAccessTokenByCode(code);
				if (string.IsNullOrEmpty(longLivedToken))
					return Json(new { success = false, message = "Failed to retrieve long-lived token from Facebook." });

				// Step 2: Get WABA ID
				var (isSuccess, wabaId) = await manager.GetOnbordClientWABAId(longLivedToken);
				if (!isSuccess || string.IsNullOrEmpty(wabaId))
					return Json(new { success = false, message = "Could not fetch WABA ID from Facebook token." });

				// Step 3: Get WABA Details (including phone numbers)
				var wabaDetails = await manager.GetOnbordClientWABAInfo(longLivedToken, wabaId);
				var phoneData = wabaDetails?.PhoneNumbers?.Data?.FirstOrDefault();
				if (phoneData == null)
					return Json(new { success = false, message = "No phone numbers found in WABA." });

				// Step 4: Normalize number
				var wabachannel = phoneData.DisplayPhoneNumber?.Replace("+", "").Replace(" ", "").Replace("-", "");
				if (string.IsNullOrWhiteSpace(wabachannel))
					return Json(new { success = false, message = "Invalid phone number format." });

				// Step 5: Check for duplication
				var existingChannel = await channelService.GetActiveChannelByWABANumber(wabachannel, user.UserId);
				if (existingChannel != null)
					return Json(new { success = false, message = $"Number {wabachannel} is already onboarded." });

				// Step 6: Save WABA Channel
				var newChannel = new WABAChannels
				{
					UserId = user.UserId,
					WABANumber = wabachannel,
					FBAccessToken = longLivedToken,
					SecurityKey = longLivedToken,
					PhoneNumberId = phoneData.Id,
					WABABusinessId = wabaId,
					ConfigureDate = DateTime.UtcNow,
					Remarks = phoneData.VerifiedName,
					CreatedBy = user.UserId,
					CreatedDate = DateTime.UtcNow,
					Status = phoneData.CodeVerificationStatus == "VERIFIED" ? 1 : 0,
					IsDefault = false,
					TPS = 50,
					BSPProviderId = BSPProvider.Karix
				};

				var id = await channelService.AddAsync(newChannel);
				var usersetting = await wAUserSettings.GetUserSettings(user.UserId);
				// Step 7: Create Karix Account (if not exists)
				if (string.IsNullOrEmpty(usersetting.SecurityKey))
				{
					var accountResp = await manager.CreateAccountAsync(user.UserName, user.MobileNumber, "anish@smppsmshub.in");
					if (!string.IsNullOrWhiteSpace(accountResp?.ApiKey))
					{
						usersetting.SecurityKey = accountResp.ApiKey;
						await wAUserSettings.UpdateAsync(usersetting); 
					}
				}
				var channel = await channelService.GetByIdAsync(id);
				channel.SecurityKey = usersetting.SecurityKey;
				await channelService.UpdateAsync(channel);

				// Step 8: Allocate resources
				var allocateResp = await manager.AllocateResourceAsync(
					user.UserName,
					wabaId,
					wabachannel,
					wabachannel,
					phoneData.VerifiedName
				);

				if (allocateResp?.Status?.Equals("SUCCESS", StringComparison.OrdinalIgnoreCase) == true)
				{
					try
					{
						await manager.OnbordClientSetRegistrtionPin(phoneData.Id, "123456");
						await Task.Delay(2000);
						await manager.OnbordClientVerifyAndRegisterNumber(phoneData.Id, "123456");
						return Json(new { success = true, message = "WABA onboarding and configuration successful." });
					}
					catch (Exception ex)
					{
					}
				}
				else
				{
					return Json(new
					{
						success = false,
						message = $"Resource allocation failed: {allocateResp?.Reason ?? "Unknown error"}"
					});
				}

			}
			return Json(new { success = true, message = "Data received successfully." });
		}
		#endregion
	}
}
