using Microsoft.AspNetCore.Mvc;

namespace OmniApp.UI.Controllers
{
    public class DailyConsumptionController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
