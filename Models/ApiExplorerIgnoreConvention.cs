using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc;

namespace OmniApp.UI.Models
{
    public class ApiExplorerIgnoreConvention : IControllerModelConvention
    {

        /// <summary>
        /// Author : Aamin 
        /// It will used to identify Api Controller and MVC Controller for swagger
        /// </summary>
        /// <param name="controller"></param>
        /// <returns></returns>
        public void Apply(ControllerModel controller)
        {
            // Skip controllers that explicitly set ApiExplorer visibility
            if (controller.ApiExplorer.IsVisible.HasValue)
                return;

            // If controller inherits from Controller (MVC) but not marked with [ApiController]
            if (controller.ControllerType.IsAssignableTo(typeof(Controller)) &&
                !controller.Attributes.Any(a => a.GetType() == typeof(ApiControllerAttribute)))
            {
                // Hide from API explorer
                controller.ApiExplorer.IsVisible = false;
            }
        }
    }
}
