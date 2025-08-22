using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Services.RepoInterfaces;

namespace OmniApp.UI.Components
{
    public class ProductNotificationViewComponent(IManageAlertsService manageAlertsService, IWorkContext workContext) : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync()
        {
            int userid = workContext.CurrentUser.UserId;
            var model = manageAlertsService.GetList(userid).Result;
            return View("defaultTest", model);

        }

    }
}
