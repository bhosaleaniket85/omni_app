using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using NonFactors.Mvc.Lookup;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class AutoCompleteController : Controller
    {
        private readonly IDbService _dbService;
        private readonly IWorkContext _workContext;
        public AutoCompleteController(IDbService dbService,IWorkContext workContext)
        {          
            _dbService = dbService;
            _workContext = workContext;

        }
        public IQueryable<Users> Username()
        {
            int userid = _workContext.CurrentUser.UserId;
            using (var connection = _dbService.GetConnection())
            {
                string query = "SELECT * FROM Users where ParentId = " + userid;
                var model = connection.Query<Users>(query).ToList();
                var result = model.AsQueryable();
                return result;
            }
        }
        public IActionResult Index()
        {
            
            return View(Username());
        }


        [HttpGet]
        public new JsonResult People(LookupFilter filter)
        {
            UserLookup lookup = new UserLookup(_dbService, _workContext);
            lookup.Filter = filter;

            return Json(lookup.GetData());
        }
    }
}
