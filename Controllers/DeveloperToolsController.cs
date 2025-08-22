using Microsoft.AspNetCore.Mvc;
using OmniApp.Domain.Commons;
using Org.BouncyCastle.Asn1.Ocsp;
using System.Net.Http;
using System.Text.Json;
using System.Text;
using OmniApp.Common.Infrastructure;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;

namespace OmniApp.UI.Controllers
{
    [Authorize]
    public class DeveloperToolsController(IWorkContext workContext, IHttpClientFactory httpClientFactory) : Controller
    {
        /// <summary>
        /// Author :  Aamin
        /// Open Swagger Ui in New Tab for Api Testing
        /// </summary>
        /// <returns></returns>
        public IActionResult Swagger()
        {
            return View();
        }

        #region Generating Swagger.Json file methods
        /// <summary>  
        /// Author :  Aamin
        /// Downloads the Swagger JSON for a specific product or all accessible products.
        /// Redirects to helper methods based on the product parameter.
        /// </summary>
        /// <param name="product">The product identifier (e.g., SMS, Voice, ALL).</param>
        /// <returns>Swagger JSON as a downloadable file or an error message.</returns>
        [HttpGet]
        public async Task<IActionResult> DownloadSwagger(string product)
        {
            if (string.IsNullOrWhiteSpace(product))
                return BadRequest("Product is required");

            var allowed = await workContext.GetAllowedProductIdsAsync();
            var endpoints = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Common", "/swagger/Common/swagger.json" },
                { "SMS", "/swagger/SMS/swagger.json" },
                { "Voice", "/swagger/Voice/swagger.json" },
                { "RCS", "/swagger/RCS/swagger.json" },
                { "CTC", "/swagger/CTC/swagger.json" }
            };

            var client = CreateAuthenticatedClient();

            if (product.Equals("ALL", StringComparison.OrdinalIgnoreCase))
                return await HandleAllProducts(endpoints, allowed, client);

            return await HandleSingleProduct(product, endpoints, allowed, client);
        }

        /// <summary>
        /// Author :  Aamin
        /// Creates an HttpClient that forwards authentication headers (Cookie and Authorization)
        /// from the current HTTP context, allowing secure internal API calls.
        /// </summary>
        /// <returns>Configured HttpClient instance.</returns>
        private HttpClient CreateAuthenticatedClient()
        {
            var client = httpClientFactory.CreateClient();

            if (Request.Headers.TryGetValue("Cookie", out var cookie))
                client.DefaultRequestHeaders.Add("Cookie", cookie.ToString());

            if (Request.Headers.TryGetValue("Authorization", out var auth))
                client.DefaultRequestHeaders.Add("Authorization", auth.ToString());

            return client;
        }

        #region All products Combine JSON File generating
        /// <summary>
        /// Author :  Aamin
        /// Downloads Swagger JSON files for all products the user has access to,
        /// merges them into a single OpenAPI spec with prefixed paths and schema names.
        /// </summary>
        /// <param name="client">Authenticated HttpClient instance.</param>
        /// <param name="endpoints">Base URL of the Swagger endpoint.</param>
        /// <param name="allowed">List of product IDs the user is allowed to access.</param>
        /// <returns>Combined Swagger spec as JSON file or error result.</returns>
        private async Task<IActionResult> HandleAllProducts(Dictionary<string, string> endpoints, IEnumerable<int> allowed, HttpClient client)
        {
            var specs = new List<(string name, JsonDocument spec)>();

            foreach (var (name, path) in endpoints)
            {
                if (!IsProductAccessible(name, allowed)) continue;

                try
                {
                    var url = $"{Request.Scheme}://{Request.Host}{path}";
                    var json = await client.GetStringAsync(url);
                    specs.Add((name, JsonDocument.Parse(json)));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Failed to fetch Swagger for '{name}': {ex.Message}");
                }
            }

            if (!specs.Any())
                return NotFound("No accessible Swagger specs found.");

            var merged = MergeSpecs(specs);
            var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(merged, new JsonSerializerOptions { WriteIndented = true }));

            specs.ForEach(s => s.spec.Dispose());

            return File(bytes, "application/json", "OmniApi.swagger.json");
        }


        /// <summary>
        /// Aamin : Author
        /// Merges multiple Swagger/OpenAPI specs into a single document.
        /// Adds product name prefixes to paths, schema names, and tags to avoid conflicts.
        /// </summary>
        /// <param name="specs">Dictionary of product name and its corresponding Swagger JObject.</param>
        /// <returns>Merged Swagger spec as JObject.</returns>
        private object MergeSpecs(List<(string name, JsonDocument spec)> specs)
        {
            var baseSpec = JsonSerializer.Deserialize<Dictionary<string, object>>(specs[0].spec.RootElement.GetRawText());

            baseSpec["info"] = new Dictionary<string, object>
            {
                ["title"] = "Omni API Documentation",
                ["version"] = "1.0.0",
                ["description"] = "Combined API documentation for: " + string.Join(", ", specs.Select(s => s.name))
            };

            var (paths, schemas, tags) = (new Dictionary<string, object>(),
                                          new Dictionary<string, object>(),
                                          new List<object>());

            foreach (var (name, doc) in specs)
            {
                var prefix = name.ToLowerInvariant();

                // Merge paths
                if (doc.RootElement.TryGetProperty("paths", out var pathsElement))
                {
                    foreach (var path in pathsElement.EnumerateObject())
                    {
                        var newPath = name.Equals("Common", StringComparison.OrdinalIgnoreCase)
                            ? path.Name : $"/{prefix}{path.Name}";

                        var pathData = JsonSerializer.Deserialize<Dictionary<string, object>>(
                            UpdateSchemaRefs(path.Value.GetRawText(), name));

                        UpdateTags(pathData, name);
                        paths[newPath] = pathData;
                    }
                }

                // Merge schemas
                if (doc.RootElement.TryGetProperty("components", out var components) &&
                    components.TryGetProperty("schemas", out var schemasElement))
                {
                    foreach (var schema in schemasElement.EnumerateObject())
                    {
                        schemas[$"{name}_{schema.Name}"] = JsonSerializer.Deserialize<object>(
                            UpdateSchemaRefs(schema.Value.GetRawText(), name));
                    }
                }

                // Add tags
                tags.Add(new Dictionary<string, object>
                {
                    ["name"] = name,
                    ["description"] = $"{name} API endpoints"
                });
            }

            baseSpec["paths"] = paths;
            baseSpec["components"] = new Dictionary<string, object> { ["schemas"] = schemas };
            baseSpec["tags"] = tags;

            return baseSpec;
        }
        #endregion

        #region Single Products JSON File generating
        /// <summary>
        /// Author : Aamin
        /// Downloads and returns the Swagger JSON for a single specified product
        /// if the user has access to it.
        /// </summary>
        /// <param name="client">Authenticated HttpClient instance.</param>
        /// <param name="endpoints">Base URL of the Swagger endpoint.</param>
        /// <param name="product">Product name to download (e.g., SMS, Voice).</param>
        /// <param name="allowed">List of product IDs the user can access.</param>
        /// <returns>Swagger JSON file or error result.</returns>
        private async Task<IActionResult> HandleSingleProduct(string product, Dictionary<string, string> endpoints, IEnumerable<int> allowed, HttpClient client)
        {
            if (!endpoints.TryGetValue(product, out var path))
                return BadRequest("Invalid product");

            if (!IsProductAccessible(product, allowed))
                return Forbid("Access denied to this API");

            var url = $"{Request.Scheme}://{Request.Host}{path}";
            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
                return NotFound("Swagger JSON not found");

            var bytes = await response.Content.ReadAsByteArrayAsync();
            return File(bytes, "application/json", $"{product}.swagger.json");
        }

        #endregion

        #region Private Methods
        private bool IsProductAccessible(string name, IEnumerable<int> allowed)
        {
            return name.Equals("Common", StringComparison.OrdinalIgnoreCase) || (TryParseProduct(name, out var productEnum) && allowed.Contains((int)productEnum));
        }

        /// <summary>
        /// Author : Aamin
        /// It will parse a string product name into its corresponding EnumProducts value.
        /// </summary>
        /// <param name="name">Product name</param>
        /// <param name="product">EnumProducts value</param>
        /// <returns>True if parsing was successful, otherwise false.</returns>
        private bool TryParseProduct(string name, out EnumProducts product)
        {
            var mapping = new Dictionary<string, EnumProducts>(StringComparer.OrdinalIgnoreCase)
            {
                { "SMS", EnumProducts.SMS },
                { "Voice", EnumProducts.Voice },
                { "RCS", EnumProducts.RCSMessage },
                { "CTC", EnumProducts.ClickToCall }
            };
            return mapping.TryGetValue(name, out product);
        }


        /// <summary>
        /// Author : Aamin
        /// Appends the product name as a tag to each path/method in a Swagger document,
        /// so that endpoints are clearly labeled in the merged spec.
        /// </summary>
        /// <param name="pathObject">Swagger spec as JObject.</param>
        /// <param name="serviceName">Name of the product (used as tag).</param>
        private void UpdateTags(Dictionary<string, object> pathObject, string serviceName)
        {
            foreach (var method in pathObject.Keys.ToList())
            {
                if (pathObject[method] is JsonElement methodElement)
                {
                    var methodDict = JsonSerializer.Deserialize<Dictionary<string, object>>(methodElement.GetRawText());
                    methodDict["tags"] = methodDict.ContainsKey("tags") && methodDict["tags"] is JsonElement tagsElement
                        ? JsonSerializer.Deserialize<List<string>>(tagsElement.GetRawText()).Select(tag => $"{serviceName} - {tag}").ToList()
                        : new List<string> { serviceName };
                    pathObject[method] = methodDict;
                }
            }
        }

        /// <summary>
        /// Author : Aamin 
        /// Updates all $ref paths in the Swagger spec to include product name prefixes,
        /// preventing schema name collisions across products.
        /// </summary>
        /// <param name="json">JToken to recursively scan for $ref fields.</param>
        /// <param name="namePrefix">Product name prefix to apply.</param>
        private string UpdateSchemaRefs(string json, string namePrefix) =>
            Regex.Replace(json, @"""#/components/schemas/([^""]+)""", $"\"#/components/schemas/{namePrefix}_$1\"", RegexOptions.IgnoreCase);

        #endregion

        #endregion
    }
}
