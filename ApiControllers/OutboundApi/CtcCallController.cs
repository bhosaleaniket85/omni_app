using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Domain.ApiModels;
using OmniApp.Domain.Commons;
using OmniApp.Services.ApiService.OgCall;

namespace OmniApp.UI.ApiControllers.OutboundApi
{
    [ApiExplorerSettings(GroupName = "CTC")]
    [Route("api/[controller]")]
    [ApiController]
    public class CtcCallController : ControllerBase
    {
        private readonly ICtcCallService _callService;
        public CtcCallController(ICtcCallService callService)
        {
            _callService = callService;
        }

        [HttpGet("MakeCtcCall")]
        [HttpPost("MakeCtcCall")]
        [ProducesResponseType(typeof(CallResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(CallResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> MakeCall([FromBody] CTCCallRequest request)
        {
            var response = new CallResponse { ErrorCode = "-5", JobId = "-", StatusMessage = "Model is invalid" };

            if (request == null)
            {
                return BadRequest(response);
            }

            try
            {
                response = await _callService.MakeCtcCallAsync(
                    request.ApiKey,
                    request.ReceiverNumber,
                    request.AgentNumber,
                    request.IsCallRecording
                );
            }
            catch (Exception ex)
            {
                response = new CallResponse
                {
                    ErrorCode = "5",
                    StatusMessage = "Failed:ServerError#" + ex.Message,
                };
            }

            return Ok(response);
        }
        [HttpGet("MakeBulkCtcCall")]
        [HttpPost("MakeBulkCtcCall")]
        [ProducesResponseType(typeof(CallResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(CallResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> MakeBulkCtcCallAsync([FromForm] BulkCTCCallRequest request)
        {
            var response = new CallResponse { ErrorCode = "-5", JobId = "-", StatusMessage = "Model is invalid" };

            if (request == null)
            {
                return BadRequest(response);
            }

            try
            {
                response = await _callService.MakeBulkCtcCallAsync(
                     request.ApiKey,
                     request.AgentNumber,
                     request.ReceiverNumberFile,
                     request.IsCallRecording,
                     request.CallDelay
                );
            }
            catch (Exception ex)
            {
                response = new CallResponse
                {
                    ErrorCode = "5",
                    StatusMessage = "Failed:ServerError#" + ex.Message,
                };
            }
            return Ok(response);
        }
    }
}
