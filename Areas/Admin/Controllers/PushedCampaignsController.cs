using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class PushedCampaignsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
