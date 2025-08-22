using Autofac;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Domain.UserModels;

namespace OmniApp.UI.Controllers
{
    [AutoValidateAntiforgeryToken]
    [Authorize(Roles = "Admin")]
    public class AdminBaseController : BaseController
    {

        private readonly User _currentUser; // Preloaded user
        private readonly List<string> _currentUserRoles;



        public AdminBaseController()
        {
            _currentUser = new User();  
        }


       
        public string GetUrl()
        {
            return "";
        }
    }
}
