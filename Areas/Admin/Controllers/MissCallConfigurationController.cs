using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class MissCallConfigurationController : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            return View();
        }
    }
}
