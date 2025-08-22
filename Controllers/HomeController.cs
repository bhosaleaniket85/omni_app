using Microsoft.AspNetCore.Mvc;
using OmniApp.UI.Models;
using System.Diagnostics;

namespace OmniApp.UI.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }
         
        public IActionResult Index()
        {
            _logger.LogInformation("The main page has been accessed");
            return View();
        }

        public IActionResult Service_Unavailable()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}