using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Areas.Client.Models;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.Client.Controllers
{
    [Authorize]
    [Area("SMS")]
    [Route("[area]/[controller]/[action]")]
    public class MyRouteController(IWorkContext workContext, IUsersService usersService) : BaseController
    {
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            var userId = workContext.CurrentUser.UserId;
            var user = await usersService.GetUserRouteId(userId);
            int routeId = user.RouteId;
            var routelist = await usersService.GetUserRouting(userId);
            List<ViewUserRoutingModel> routes = new List<ViewUserRoutingModel>();
            foreach (var route in routelist)
            {
                ViewUserRoutingModel obj = new ViewUserRoutingModel();
                obj.RouteId = route.RouteId;
                obj.RouteName = route.RouteName;
                obj.IsDefault = route.RouteId == routeId ? true : false;
                routes.Add(obj);
            }
            return View(routes);
        }
        [HttpPost]
        public async Task<IActionResult> MakeItDefault(int routeId)
        {
            try
            {
                var userId = workContext.CurrentUser.UserId;
                var existingUser = await usersService.GetByIdAsync(userId);
                if (existingUser != null)
                {
                    existingUser.RouteId = routeId;
                    await usersService.UpdateAsync(existingUser);
                    SuccessNotification($"Default Route Updated Successfully", true);
                }
                else
                {
                    ErrorNotification("Route ID not found.", true);
                }
            }
            catch (Exception ex)
            {
                ErrorNotification($"Error: {ex.Message}", true);
                return View("Error");
            }

            return RedirectToAction("Index");
        }
    }
}