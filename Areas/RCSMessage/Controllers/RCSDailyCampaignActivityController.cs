using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Domain.Commons;

namespace OmniApp.UI.Areas.RCSMessage.Controllers
{
    [Area("RCSMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.RCSMessage)]
    public class RCSDailyCampaignActivityController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
