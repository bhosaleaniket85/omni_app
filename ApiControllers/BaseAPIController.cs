using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Org.BouncyCastle.Asn1.Ocsp;
using System.Linq;

namespace OmniApp.UI.ApiControllers
{
    [ApiExplorerSettings(IgnoreApi = true)]
    [ApiController]
    public class BaseAPIController : ControllerBase
    {

        //// <summary>
        /// Extracts the API key from the Authorization header (Bearer scheme).
        /// </summary>
        public string AuthAPIKey
        {
            get
            {
                try
                {
                    if (Request.Headers.TryGetValue("Authorization", out var authHeader))
                    {
                        var value = authHeader.FirstOrDefault();
                        if (!string.IsNullOrWhiteSpace(value) && value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                        {
                            return value.Substring("Bearer ".Length).Trim();
                        }
                    }
                }
                catch
                {
                    // log if necessary
                }

                return string.Empty;
            }
        }

    }
}
