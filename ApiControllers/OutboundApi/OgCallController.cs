using MailChimp.Net.Core;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Domain.ApiModels;
using OmniApp.Domain.Commons;
using OmniApp.Services.ApiService.OgCall;
using Org.BouncyCastle.Asn1.Ocsp;

namespace OmniApp.UI.ApiControllers.OutboundApi
{
    [ApiExplorerSettings(GroupName = "Voice")]
    [ApiController]
    [Route("api/[controller]")]
    public class OgCallController : ControllerBase
    {
        private readonly IOGCallService _callService;

        /// <summary>
        /// Initializes a new instance of the <see cref="OgCallController"/> class.
        /// </summary>
        /// <param name="callService">The call service responsible for handling outbound call operations.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="callService"/> is null.</exception>
        public OgCallController(IOGCallService callService)
        {
            _callService = callService;
        }

        /// <summary>
        /// Author : Roshni
        /// Initiates a call based on the provided request parameters.
        /// </summary>
        /// <param name="request">The call request containing details like API key, number, caller ID, plan ID, media file ID, bot flow ID, and scheduling time.</param>
        /// <returns>
        /// Returns an <see cref="IActionResult"/> containing a <see cref="CallResponse"/>:
        /// - 200 OK: If the call is successfully processed.
        /// - 400 Bad Request: If the request is invalid.
        /// </returns>
        /// <remarks>
        /// Supports both GET and POST requests.  
        /// Handles exceptions and returns an appropriate error response.
        /// </remarks>
        [HttpGet("MakeCall")]
        [HttpPost("MakeCall")]
        [ProducesResponseType(typeof(CallResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(CallResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> MakeCall([FromBody] OGCallRequest request)
        {
            var response = new CallResponse { ErrorCode = "-5", JobId = "-", StatusMessage = "Model is invalid" };

            if (request == null)
            {
                return BadRequest(response);
            }

            try
            {
                response = await _callService.MakeCall(
                    request.ApiKey,
                    request.Number,
                    request.CallerId,
                    request.PlanId,
                    request.MediaFileId,
                    request.BotFlowId,
                    request.IsDTMFFile,
                    request.SchedTime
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

        /// <summary>
        /// Author : Roshni
        /// Handles media file uploads by validating the request and saving the file.
        /// </summary>
        /// <param name="request">The media upload request containing the API key and media URL.</param>
        /// <returns>
        /// Returns an <see cref="IActionResult"/> containing a <see cref="MediaResponse"/>:
        /// - 200 OK: If the media file is successfully uploaded.
        /// - 400 Bad Request: If the request is invalid or no file is uploaded.
        /// </returns>
        /// <remarks>
        /// Supports both GET and POST requests.  
        /// Handles exceptions and returns an appropriate error response.
        /// </remarks>
        [HttpGet("MediaUpload")]
        [HttpPost("MediaUpload")]
        [ProducesResponseType(typeof(MediaResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(MediaResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> MediaUpload([FromBody] MediaUploadRequest request)
        {
            var response = new MediaResponse { ErrorCode = "-5", FileId = "-", MessageStatus = "Model is invalid" };

            if (!string.IsNullOrEmpty(request.mediaUrl))
            {
                return BadRequest(new MediaResponse { ErrorCode = "2", MessageStatus = "Failed: No file uploaded." });
            }

            try
            {
                response = await _callService.MediaUpload(request.ApiKey,request.mediaUrl);
            }
            catch (Exception ex)
            {
                response = new MediaResponse
                {
                    ErrorCode = "5",
                    MessageStatus = "Failed:ServerError#" + ex.Message,
                };
            }
            return Ok(response);
        }
    }
}
