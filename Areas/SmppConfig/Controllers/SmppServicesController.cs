using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OmniApp.UI.Areas.SmppConfig.Controllers
{
    /// <summary>
    /// in here linux and windows supports background services so all services start stop will go here 
    /// we will create background services not windows services as linux supprots background servies 
    /// linux windows and mac all supports same its just like console apps.
    /// </summary>
    [Authorize]
    [Area("SmppConfig")]
    [Route("[area]/[controller]/[action]")]
    public class SmppServicesController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
