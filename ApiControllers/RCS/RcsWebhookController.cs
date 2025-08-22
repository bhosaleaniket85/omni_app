using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Core.Utilities;
using OmniApp.Domain.RCSModels.WebhookModels;
using OmniApp.Logging;
using OmniApp.Services.RCSServices.Webhook;
using System.Text.Json;

namespace OmniApp.UI.ApiControllers.RCS
{
    [ApiExplorerSettings(GroupName = "RCS")]
    //[Route("api/v1/rcs")]
    [ApiController]
    public class RcsWebhookController : ControllerBase
    {
        private readonly Serilog.ILogger _logger;
        //private readonly ILog _logger;
        private readonly IRcsWebhookRouterService _rcsWebhookRouterService;

        public RcsWebhookController(IRcsWebhookRouterService rcsWebhookRouterService)
        {
            _logger = LoggerFactoryService.GetLogger("RcsWebhookController", "RcsWebhookController");
            //_logger = new Logger("RcsWebhookController", "RcsWebhookController");
            _rcsWebhookRouterService = rcsWebhookRouterService;
        }

        // public async Task<IActionResult> RCSWebhook([FromBody] JsonElement rawBody)
        // {

        [Route("~/api/v1/rcs/webhook")]
        [HttpPost()]
        [HttpGet()]
        public async Task<IActionResult> RcsWebhook()
        {
            long start = Environment.TickCount64;
            var traceId = Request.HttpContext.TraceIdentifier;
            string apiRequestUniqueId = UniqueIdProvider.NextUniqueId;
            try
            {
                using var reader = new StreamReader(Request.Body);
                var rawBody = await reader.ReadToEndAsync();
                //string json = rawBody.GetRawText();
                _logger.Information($"UniqueId: {apiRequestUniqueId}-{traceId}; RCSWebhook: {rawBody}");

                if (string.IsNullOrWhiteSpace(rawBody))
                {
                    _logger.Error($"UniqueId: {apiRequestUniqueId}-{traceId}; Message: Empty body");
                    return BadRequest("Empty body");
                }
                try
                {
                    //var options = new JsonSerializerOptions
                    //{
                    //    PropertyNameCaseInsensitive = true
                    //};
                    RcsWebhookWrapperData webhookRequestData = new RcsWebhookWrapperData { DateTimeReceived = DateTime.Now, HexUniqueId = apiRequestUniqueId, RawBody = rawBody };
                    try
                    {
                        webhookRequestData.RcsWebhookWrapper = JsonHelper.FromJson<RcsWebhookWrapper>(rawBody.ToString());

                        TimeZoneInfo indiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
                        // Handle SendTime
                        if (webhookRequestData?.RcsWebhookWrapper?.Entity?.sendTime != null)
                        {
                            if (webhookRequestData.RcsWebhookWrapper.Entity.sendTime.ToString().EndsWith("Z", StringComparison.OrdinalIgnoreCase))
                            {
                                // Parse as UTC
                                var parsedUtc = DateTimeOffset.Parse(webhookRequestData.RcsWebhookWrapper.Entity.sendTime.ToString(), null, System.Globalization.DateTimeStyles.RoundtripKind);
                                // Convert to IST
                                DateTime istSendTime = TimeZoneInfo.ConvertTimeFromUtc(parsedUtc.UtcDateTime, indiaTimeZone);
                                webhookRequestData.RcsWebhookWrapper.Entity.SendDateTime = istSendTime;
                            }
                            //var parsed = DateTimeOffset.Parse(webhookRequestData.RcsWebhookWrapper.Entity.SendTime.ToString());
                            //if (parsed.Offset == TimeSpan.Zero) // Means UTC (offset is 00:00)
                            //{
                            //    DateTime utcSendTime = parsed.UtcDateTime;
                            //    DateTime istSendTime = TimeZoneInfo.ConvertTimeFromUtc(utcSendTime, indiaTimeZone);
                            //    webhookRequestData.RcsWebhookWrapper.Entity.SendTime = istSendTime;
                            //}
                        }
                        // Handle OrgMsgSendTime
                        if (webhookRequestData?.RcsWebhookWrapper?.MetaData?.orgMsgSendTime != null)
                        {

                            if (webhookRequestData.RcsWebhookWrapper.MetaData.orgMsgSendTime.ToString().EndsWith("Z", StringComparison.OrdinalIgnoreCase))
                            {
                                // Parse as UTC
                                var parsedUtc = DateTimeOffset.Parse(webhookRequestData?.RcsWebhookWrapper?.MetaData?.orgMsgSendTime.ToString(), null, System.Globalization.DateTimeStyles.RoundtripKind);
                                // Convert to IST
                                DateTime istSendTime = TimeZoneInfo.ConvertTimeFromUtc(parsedUtc.UtcDateTime, indiaTimeZone);
                                webhookRequestData.RcsWebhookWrapper.MetaData.SendDateTime = istSendTime;
                            }

                            //var parsedOrg = DateTimeOffset.Parse(webhookRequestData.RcsWebhookWrapper.MetaData.orgMsgSendTime.ToString());
                            //if (parsedOrg.Offset == TimeSpan.Zero) // UTC
                            //{
                            //    DateTime utcOrgTime = parsedOrg.UtcDateTime;
                            //    DateTime istOrgTime = TimeZoneInfo.ConvertTimeFromUtc(utcOrgTime, indiaTimeZone);
                            //    webhookRequestData.RcsWebhookWrapper.MetaData.SendDateTime = istOrgTime;
                            //    if (istOrgTime > DateTime.Now)
                            //    {
                            //        webhookRequestData.RcsWebhookWrapper.MetaData.SendDateTime = DateTime.Now;
                            //    }
                            //}
                        }
                        var agentId = "";
                        if (!string.IsNullOrEmpty(webhookRequestData.RcsWebhookWrapper.BotId))
                        {
                            agentId = webhookRequestData.RcsWebhookWrapper.BotId;
                        }
                        await _rcsWebhookRouterService.ProcessUserEvents(agentId, webhookRequestData);
                        long elapsedMs = Environment.TickCount64 - start;
                        _logger.Information($"UniqueId: {apiRequestUniqueId}-{traceId}; success. TimeTakne: {elapsedMs.ToString()} ");
                        Request.Headers["X-Server-Process-Ms"] = elapsedMs.ToString();
                        Request.Headers["Connection"] = "close";   // <— force close after 200
                        //_rcsWebhookQueueService.AddToWebhookQueue(rawBody);
                        //_logger.Information($"UniqueId: {apiRequestUniqueId}-{traceId}; success");
                        return Ok("success");
                    }
                    catch (Exception ex)
                    {
                        _logger.Information($"UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: 500; Message: {ex}");
                        return StatusCode(500, "ServerError: " + ex.Message);
                    }
                }
                catch (JsonException ex)
                {
                    _logger.Information($"UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: BadRequest; Message: {ex.Message}");
                    return BadRequest(new { error = "Invalid Webhook.", details = ex.Message });
                }
            }
            catch (IOException ex) when (ex.InnerException is ConnectionResetException)
            {
                _logger.Error($"UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: ConnectionResetException/IOException; Message: {ex.Message}");
                return BadRequest("Client disconnected.");
            }
            catch (Exception ex)
            {
                _logger.Error($"UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: BadRequest; Message: {ex.Message}");
                return StatusCode(500);
            }
        }
    }
}
