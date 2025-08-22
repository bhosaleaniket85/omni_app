using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using Wangkanai.Extensions;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    /// <summary>
    /// Author : [Amey]
    /// Controller for managing user routes in the Admin area, such as retrieving routing information and user details.
    /// </summary>
    [Authorize(Roles = RoleNames.Admin)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class ManageUserRouteController(IWorkContext workContext, IRoutingService routingService,IUsersService usersService) : BaseController
    {
        /// <summary>
        /// Retrieves the current user's ID, fetches the active routing information from the routing service, 
        /// and passes it to the view as a SelectList.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = workContext.CurrentUser.UserId;
            //bool isActive = true;
            //var GetActiveGatewaysOnly = await gatewaService.GetActiveGatewaysOnly(isActive);
            var GetActiveRoutingsOnly = await routingService.GetActiveRouting();
            ViewBag.RoutingList = new SelectList(GetActiveRoutingsOnly, "RouteId", "RouteName");
            return View();
        }


        /// <summary>
        /// Retrieves a list of usernames based on the specified route information for display in a grid.
        /// </summary>
        /// <param name="page">The page number for pagination.</param>
        /// <param name="rows">The number of rows per page.</param>
        /// <param name="RouteId">The ID of the route to filter by.</param>
        /// <param name="RouteName">The name of the route to filter by.</param>
        /// <returns> The list of usernames based on the route information.</returns>
        [HttpGet]
        public virtual async Task<ActionResult> UsernameByRouteList(int page = 1, int? rows = null, string RouteId = "", string RouteName = "")
        {
            var user = workContext.CurrentUser;
            if (user != null)
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(RouteId))
                    searchKeyValue.Add("RouteId", RouteId);
                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
                whereFilter.Add(new DataSourceFilter { FilterType = FilterType.Equal, Column = "RouteId", ColumnValue = RouteId });
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                DataSourceResult result = await routingService.GetListForGrid_2(request);
                ViewBag.TotalRows = result.Total;
                ViewBag.RouteId = RouteId;
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }
                return PartialView("_IndexGrid", result.Data);
            }
            else
            {
                ErrorNotification("User Not Found", true);
                return PartialView("_IndexGrid");
            }
        }

        /// <summary>
        /// Retrieves the available routing options for a user based on their username.
        /// </summary>
        /// <param name="userName">The username of the user.</param>
        /// <returns>A partial view with the available routing options for the user.</returns>//ChangeRoutingByUsername
        [HttpGet]
        public async Task<IActionResult> AllocateRoutesByUsername(string userName)
        {
            var userdetails = await usersService.GetUserIdByName(userName);
            {
                ViewBag.UserName = userName;
            };
            if (userdetails != null)
            {
                var userId = userdetails.UserId;
                var userRouting = await routingService.GetUserRouting(userId);
                List<int> userRouteIdList = userRouting.Select(r => r.RouteId).ToList();
                var activeRoutings = await routingService.GetActiveRouting();
                
               // ViewBag.RoutingList = activeRoutings
                // Filter out routes that are already assigned to the user
                var availableRoutes = activeRoutings
                    .Where(r => !userRouteIdList.Contains(r.RouteId)) // Not assigned to user
                    .Select(r => new SelectListItem
                    {
                        Value = r.RouteId.ToString(),
                        Text = r.RouteName
                    })
                    .ToList();

                ViewBag.RoutingList = availableRoutes;
                ViewBag.Username = userName;

                var model = new ViewUserRouteByUserName();
                return PartialView("_AddChangeRoute", model);
            }
            else
            {
                ErrorNotification("User Not Found");
                return PartialView("_AddChangeRoute", new ViewUserRouteByUserName());
            }
        }

        /// <summary>
        /// Removes a single route from a user.
        /// </summary>
        /// <param name="routeId">The ID of the route to be removed.</param>
        /// <param name="username">The username of the user from whom the route is to be removed.</param>
        [HttpPost]
        public async Task<IActionResult> SingleRouteRemoval(int routeId, string username)
        {
            var user = await usersService.GetUserIdByName(username);
            if (user != null)
            {
                await routingService.RemoveUserFromRoute(routeId, user.UserId);
                SuccessNotification("Route removed from user.");
                return RedirectToAction("Index");
            }
            else 
            {
                ErrorNotification("User Not Found");
            }
                ErrorNotification("Failed to remove route from user");
                return RedirectToAction("Index"); 
        }

        /// <summary>
        /// Add or edit routings for a user.
        /// </summary>
        /// <param name="selectedRouteId">The ID of the route to be assigned.</param>
        /// <param name="username">The username of the user.</param>
        /// <returns>Returns a redirect to the index action of the ManageUserRoute controller.</returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditRoutings( int selectedRouteId,string username)
        {
            try
            {
                var userdetails = await usersService.GetUserIdByName(username);
                var userId = userdetails.UserId;
                var userRouting = await routingService.GetUserRouting(userId);

                // Check if the selected route is already assigned to the user
                if (userRouting.Any(r => r.RouteId == selectedRouteId))
                {
                    //ErrorNotification("Route is already assigned to the user.");
                    //return RedirectToAction("Index");
                    return Json(new { success = false, message = "Route is already assigned to the user." });
                }

                await routingService.AssignRouteToUser(userId, selectedRouteId);

                //SuccessNotification("Route assigned successfully.", true);
                //return RedirectToAction("Index","ManageUserRoute");
                return Json(new { success = true, message = "Route assigned successfully." });
            }
            catch (Exception ex)
            {
                //ErrorNotification(ex.Message);
                //return RedirectToAction("Index");
                return Json(new { success = false, message = ex.Message });

            }
        }


        /// <summary>
        /// Deletes multiple routes for selected users.
        /// </summary>
        /// <param name="userIds">The list of user IDs whose routes are to be deleted.</param>
        /// <param name="routeId">The ID of the route to be deleted.</param>
        [HttpDelete]
        public async Task<IActionResult> DeleteSelected(List<int> userIds, int routeId)
        {
            string message;
            try
            {
                int result = await routingService.DeleteRoutesForUsers(userIds, routeId);
                if (result > 0)
                {
                    //TempData["SuccessMsg"] = "Route Deleted Successfully!!";
                    message = "Route deleted successfully.";
                    return Json(new { success = true, message = message });
                }
                else
                {
                    //TempData["ErrorMsg"] = "No routes were deleted. Please check the provided user IDs and route ID.";
                    message = "No routes were deleted. Please check the provided user IDs and route ID.";
                    return Json(new { success = false, message = message });
                }
            }
            catch (Exception ex)
            {
                //TempData["ErrorMsg"] = ex.Message;
                message = $"An error occurred: {ex.Message}";
                return Json(new { success = false, message = message });

            }
            //return message;
        }

    }
}
