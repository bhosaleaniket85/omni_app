using Microsoft.AspNetCore.Mvc;
using OmniApp.Core.Utilities;
using OmniApp.Domain.RCSModels.APIModels;
using OmniApp.Logging;
using OmniApp.Services.ApiService.RCS;
using System.Text.Json;

namespace OmniApp.UI.ApiControllers.RCS
{
    [ApiExplorerSettings(GroupName = "RCS")]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class RcsMTController : BaseAPIController
    {
        private readonly IRcsAPIMessageProcessorService _rcsAPIMessageProcessorService;
        private readonly IRcsAPIRequestProvider _rcsAPIRequestProvider;
        //private readonly ILog _logger;
        private readonly Serilog.ILogger _logger;

        public RcsMTController(IRcsAPIRequestProvider rcsAPIRequestProvider,
            IRcsAPIMessageProcessorService rcsAPIMessageProcessorService)
        {
            _logger = LoggerFactoryService.GetLogger("RcsMTController", "RcsMTController");
            _rcsAPIMessageProcessorService = rcsAPIMessageProcessorService;
            _rcsAPIRequestProvider = rcsAPIRequestProvider;
            //_logger = new Logger("RcsMTController", "RcsMTController");
        }

        [HttpPost("sendmessage")]
        public async Task<IActionResult> ReceiveMessages()
        {
            string apiRequestUniqueId = UniqueIdProvider.NextUniqueId;
            var traceId = Request.HttpContext.TraceIdentifier;
            using var reader = new StreamReader(Request.Body);
            var rawBody = await reader.ReadToEndAsync();
            _logger.Information($"Time:: {DateTime.Now.ToString("o")}; UniqueId: {apiRequestUniqueId}-{traceId}; RCSRequest: {rawBody}");
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var request = JsonSerializer.Deserialize<RcsAPIRequest>(rawBody, options);
                var apiKey = AuthAPIKey;
                if (string.IsNullOrEmpty(apiKey))
                {
                    var response = new RcsAPIResponse
                    {
                        IsValid = false,
                        StatusCode = 400,
                        Response = request?.Messages?.Select(r => new RCSApiResult
                        {
                            status = "FAILURE",
                            message = "Invalid request",
                            callback_data = r.CallbackData
                        }).ToList()
                    };
                    _logger.Error($"Time:: {DateTime.Now.ToString("o")}; UniqueId: {apiRequestUniqueId}-{traceId}; Response: {response.Response}");
                    return Unauthorized(response.Response);
                }
                //string requestData = JsonHelper.ToJson(request);
                try
                {
                    string error = "";
                    if (_rcsAPIRequestProvider.ValidateRcsRequest(request, out error))
                    {
                        var result = await _rcsAPIRequestProvider.ValidateRcsAPIMessageRequest(apiRequestUniqueId, AuthAPIKey, request, Request);
                        _logger.Information($"Time:: {DateTime.Now.ToString("o")}; UniqueId: {apiRequestUniqueId}-{traceId}; ValidateRcsAPIMessageRequest;");
                        if (result.IsValid)
                        {
                            result = await _rcsAPIMessageProcessorService.OnAPIRequestReceivedAsync(result.RequestData);
                            _logger.Information($"Time:: {DateTime.Now.ToString("o")}; UniqueId: {apiRequestUniqueId}-{traceId}; Success :: StatusCode: {result.StatusCode};");
                            return StatusCode(200, result.Response);
                        }
                        else
                        {
                            _logger.Error($"Time:: {DateTime.Now.ToString("o")}; UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: {result.StatusCode}; Message: {result.Response}");
                            return StatusCode(result.StatusCode, result.Response);
                        }
                    }
                    else
                    {
                        var response = new RcsAPIResponse
                        {
                            IsValid = false,
                            StatusCode = 400,
                            Response = request?.Messages?.Select(r => new RCSApiResult
                            {
                                status = "FAILURE",
                                message = error,
                                callback_data = r.CallbackData
                            }).ToList()
                        };
                        _logger.Error($"Time:: {DateTime.Now.ToString("o")}; UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: 400; Message: {error}");
                        return StatusCode(400, response.Response);
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error($"UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: 500; Message: {ex}");
                    var response = new RcsAPIResponse
                    {
                        IsValid = false,
                        StatusCode = 500,
                        Response = request?.Messages?.Select(r => new RCSApiResult
                        {
                            status = "FAILURE",
                            message = ex.Message,
                            callback_data = r.CallbackData
                        }).ToList()
                    };
                    return StatusCode(500, response.Response);
                }
            }
            catch (JsonException ex)
            {
                _logger.Error($"Time:: {DateTime.Now.ToString("o")}; UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: BadRequest; Message: {ex.Message}");
                return BadRequest(new { error = "Invalid reqeust.", details = ex.Message });
            }
        }

        [HttpPost("ResetRcsUserSettings")]
        public async Task<IActionResult> ResetRcsUserSettings(int userId)
        {
            try
            {
                await _rcsAPIMessageProcessorService.ResetUserSettings(userId);
                return Ok("Success");
            }
            catch (Exception ex)
            {
                return StatusCode(500, "ServerError: " + ex.Message);
            }
        }


        //[HttpPost("sendmessage")]
        //public async Task<IActionResult> ReceiveMessages([FromBody] RcsAPIRequest request)
        //{
        //    var apiKey = AuthAPIKey;
        //    if (string.IsNullOrEmpty(apiKey))
        //        return Unauthorized("Missing or invalid API key");
        //    string apiRequestUniqueId = UniqueIdProvider.NextUniqueId;
        //    string requestData = JsonHelper.ToJson(request);
        //    _logger.Info($"UniqueId: {apiRequestUniqueId}; RCSRequest: {requestData}");
        //    try
        //    {
        //        string error = "";
        //        if (_rcsAPIRequestProvider.ValidateRcsRequest(request, out error))
        //        {
        //            var result = await _rcsAPIRequestProvider.ValidateRcsAPIMessageRequest(apiRequestUniqueId, AuthAPIKey, request, Request);
        //            if (result.IsValid)
        //            {
        //                result = await _rcsAPIMessageProcessorService.OnAPIRequestReceivedAsync(result.RequestData);
        //                return StatusCode(result.Response.StatusCode, result.Response.Message);
        //            }
        //            else
        //            {
        //                return StatusCode(result.Response.StatusCode, result.Response.Message);
        //            }
        //        }
        //        else
        //        {
        //            return StatusCode(400, error);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.Error($"UniqueId: {apiRequestUniqueId}; Error: {ex}");
        //        return StatusCode(500, "ServerError: " + ex.Message);
        //    }
        //}

    }
}
