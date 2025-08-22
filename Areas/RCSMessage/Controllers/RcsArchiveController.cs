using Microsoft.AspNetCore.Mvc;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    public class RcsArchiveController : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
