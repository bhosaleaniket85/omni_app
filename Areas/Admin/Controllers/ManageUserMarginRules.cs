using Microsoft.AspNetCore.Mvc;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    public class ManageUserMarginRules : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
