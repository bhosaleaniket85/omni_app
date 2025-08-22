using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Areas.SmppConfig.Models;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.SmppConfig.Controllers
{
    /// <summary>
    /// Author : [Amey]
    /// Controller responsible for managing routing and gateways related to it.
    /// </summary>


    [Authorize(Roles =RoleNames.Admin)]
    [Area("SmppConfig")]
    [Route("[area]/[controller]/[action]")]
    public class TrafficRoutingController(IRoutingService routingService, IWorkContext workContext, ISmppGatewayService gatewayService) : BaseController()
    {

        /// <summary>
        /// Action for displaying the index view.
        /// </summary>
        //GET: /SmppConfig/TrafficRouting/Index
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            var routelist = await routingService.GetAllAsync();
            List<ViewRoutingGatewayModel> routes = new List<ViewRoutingGatewayModel>();
            foreach (var route in routelist)
            {
                ViewRoutingGatewayModel obj = new ViewRoutingGatewayModel();
                obj.RouteId = route.RouteId;
                obj.ConfiguredDate = route.ConfiguredDate;
                obj.RouteName = route.RouteName;
               // obj.RouteType = route.RouteType;
                obj.IsActive = route.IsActive;
                obj.IsDefault = route.IsDefault;

                // Call the method to populate the GatewayViewModel list
                obj.Gatewaylist = await PopulateGatewayList(obj, route.RouteId);
                routes.Add(obj);
            }
            var jsonListItem = JsonConvert.SerializeObject(routes);
            TempData["GatewayList"] = jsonListItem;
            return View(); // routes
        }


        /// <summary>
        /// Populates a list of GatewayViewModel objects based on the provided routeId and routeType,
        /// retrieving gateway information from the routingService.
        /// </summary>
        /// <param name="obj">The ViewRoutingGatewayModel object.</param>
        /// <param name="routeId">The ID of the route.</param>
        /// <param name="routeType">The type of the route.</param>
        /// <returns>Returns a list of GatewayViewModel objects.</returns>
        private async Task<List<GatewayViewModel>> PopulateGatewayList(ViewRoutingGatewayModel obj, int routeId)
        {
            var gatewayNames = await routingService.GetListOfGateways(routeId);
            List<GatewayViewModel> listData = new List<GatewayViewModel>();
            foreach (var item in gatewayNames)
            {
                GatewayViewModel gateObj = new GatewayViewModel();
                gateObj.GatewayId = item.GatewayId;
                gateObj.GatewayName = item.GatewayName;
                //gateObj.GatewayRouteType = item.GatewayRouteType;
                listData.Add(gateObj);
            }
            return listData;
        }


        [HttpGet]
        /// <summary>
        /// Retrieves a paginated list of traffic routing configurations for grid display.
        /// </summary>
        /// <param name="page">The page number for pagination.</param>
        /// <param name="rows">The number of rows per page.</param>
        /// <param name="RouteName">The name of the route for filtering.</param>
        /// <returns>Returns a paginated list of traffic routing configurations.</returns>
        public virtual async Task<IActionResult> RoutingList(Int32? page, Int32? rows, string RouteName = "")
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(RouteName))
                searchKeyValue.Add("RouteName", RouteName);
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.GreaterThen, Column = "RouteId", ColumnValue = 0 });
            // 
            // FilterType = FilterType.Equal, Column = "RouteId", ColumnValue = 1
            DataSourceRequest request = new DataSourceRequest { Page = (page - 1 ?? 0), Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await routingService.GetListForGrid(request);

            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }


        /// <summary>
        /// Handles the addition or modification of a traffic routing configuration.
        /// </summary>
        /// <param name="model">The Routing model.</param>
        /// <returns>Returns a redirect to the Index action.</returns>
        [HttpPost]
        public async Task<IActionResult> AddOrEditRouting(Routing model)
        {
            try
            {
                int routeId = model.RouteId;
                var userId = workContext.CurrentUser.UserId;
                if (routeId == 0)
                {
                    Routing objRoute = new Routing
                    {
                        RouteId = model.RouteId,
                        RouteName = model.RouteName,
                        //RouteType = model.RouteType,
                        IsActive = model.IsActive,
                        IsDefault = model.IsDefault,
                        ConfiguredDate = DateTime.Now,
                        IsBackupRoute = model.IsBackupRoute,
                    };
                    await routingService.AddAsync(objRoute);
                    SuccessNotification("Routing Added Successfully.", true);
                    return RedirectToAction("Index");
                }
                else
                {
                    var objRoute = await routingService.GetByIdAsync(routeId);
                    if (objRoute != null)
                    {
                        objRoute.RouteId = model.RouteId;
                        objRoute.RouteName = model.RouteName;
                        //objRoute.RouteType = model.RouteType;
                        objRoute.IsActive = model.IsActive;
                        objRoute.IsDefault = model.IsDefault;
                        objRoute.ConfiguredDate = DateTime.Now;
                        objRoute.IsBackupRoute = model.IsBackupRoute;

                        await routingService.UpdateAsync(objRoute);
                    }
                    SuccessNotification("Routing Updated Successfully.", true);
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return Redirect("Index");
            }
        }


        /// <summary>
        /// Handles the deletion of a traffic routing configuration.
        /// </summary>
        /// <param name="RouteId">The ID of the route to delete.</param>
        /// <returns>Returns a redirect to the Index action.</returns>
        public async Task<IActionResult> DeleteRouting(int RouteId)
        {
            try
            {
                var route = await routingService.DeleteAsync(RouteId);
                SuccessNotification("Success# Routing Deleted Successfully.", true);
                // return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ErrorNotification("Error#" + ex.Message);
            }
            return RedirectToAction("Index");
        }


        /// <summary>
        /// Retrieves a specific traffic routing configuration for editing.
        /// </summary>
        /// <param name="routeId">The ID of the route to retrieve.</param>
        /// <returns>Returns a partial view for editing the traffic routing configuration.</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetRoutingById(int routeId)
        {
            var model = await routingService.GetByIdAsync(routeId);
            return PartialView("_AddEditRouting", model);
        }


        /// <summary>
        /// Retrieves the gateways associated with a specific traffic routing configuration for editing.
        /// </summary>
        /// <param name="routeId">The ID of the route.</param>
        /// <param name="gatewayIds">The list of gateway IDs.</param>
        /// <returns>Returns a view for adding gateways to the traffic routing configuration.</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetGatewayRouteById(int routeId, List<int> gatewayIds)
        {
            var model = await routingService.GetByIdAsync(routeId);
            var gatewayItems = new List<Gateways>();
            foreach (int gatewayId in gatewayIds)
            {
                var gatewayItem = await gatewayService.GetByIdAsync(gatewayId);
                if (gatewayItem != null)
                {
                    gatewayItems.Add(gatewayItem);
                }
            }

            List<Gateways> activeGateways = await gatewayService.GetActiveGatewaysOnlyAsync();

            TempData["DDLGatewayList"] = activeGateways;
            ViewBag.RouteId = model.RouteId;
            ViewBag.RouteName = model.RouteName;
            //ViewBag.RouteType = model.RouteType;
            //ViewBag.Model = model;
            ViewBag.GatewayItems = gatewayItems;
            return View("_AddGatewaywithRoute", model);
        }


        /// <summary>
        /// Adds a gateway to a specific traffic routing configuration.
        /// </summary>
        /// <param name="routeId">The ID of the route.</param>
        /// <param name="selectedGatewayId">The ID of the selected gateway.</param>
        /// <returns>Returns a JSON result indicating success or failure.</returns>
        [HttpPost]
        public async Task<IActionResult> GatewayToRoute(int routeId, int selectedGatewayId)
        {
            try
            {
                await routingService.AddGatewayToRouteAsync(routeId, selectedGatewayId);
                //SuccessNotification("Success# Gateway added to route successfully.", true);
                return Json(new { success = true, notificationType = "success", message = "Gateway added to route successfully." });
                //return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                return Json(new { success = false, notificationType = "error", message = $"Error: {ex.Message}" });
            }
        }


        /// <summary>
        /// Removes a gateway from a specific traffic routing configuration.
        /// </summary>
        /// <param name="routeId">The ID of the route.</param>
        /// <param name="gatewayId">The ID of the gateway to remove.</param>
        /// <returns>Returns a redirect to the Index action.</returns>
        [HttpPost]
        public IActionResult RemoveGatewayFromRouting(int routeId, int gatewayId)
        {
            try
            {
                routingService.RemoveGatewayFromRouteAsync(routeId, gatewayId);
                SuccessNotification("Gateway removed from routing.",true);
            }
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
            }
            return RedirectToAction("Index");
        }


    }




}




