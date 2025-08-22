using Microsoft.AspNetCore.Mvc;
using OmniApp.Core.Utilities;
using OmniApp.Logging;
using OmniApp.Services.SMSServices.Webhook;
using System.Text.Json;

namespace OmniApp.UI.ApiControllers.SMS
{
    [ApiExplorerSettings(GroupName = "SMS")]
    //[Route("api/[controller]")]
    [ApiController]
    public class SmsWebhookController : ControllerBase
    {
        private readonly Serilog.ILogger _logger;
        private readonly ISmsWebhookQueueService _smsWebhookQueueService;
        public SmsWebhookController(ISmsWebhookQueueService smsWebhookQueueService)
        {
            _logger = LoggerFactoryService.GetLogger("SmsWebhookController", "SmsWebhookController");
            _smsWebhookQueueService = smsWebhookQueueService;
        }

        [Route("~/api/v1/sms/webhook")]
        [HttpPost()]
        [HttpGet()]
        public async Task<IActionResult> SmsWebhook()
        {
            using var reader = new StreamReader(Request.Body);
            var rawBody = await reader.ReadToEndAsync();
            string apiRequestUniqueId = UniqueIdProvider.NextUniqueId;
            _logger.Information($"UniqueId: {apiRequestUniqueId}; SmsWebhook: {rawBody}");
            try
            {
                try
                {
                    _smsWebhookQueueService.AddToWebhookQueue(rawBody);
                    return Ok("success");
                }
                catch (Exception ex)
                {
                    _logger.Information($"UniqueId: {apiRequestUniqueId}; StatusCode: 500; Message: {ex}");
                    return StatusCode(500, "ServerError: " + ex.Message);
                }
            }
            catch (JsonException ex)
            {
                _logger.Information($"UniqueId: {apiRequestUniqueId}; StatusCode: BadRequest; Message: {ex.Message}");
                return BadRequest(new { error = "Invalid Webhook.", details = ex.Message });
            }
        }
    }
}
