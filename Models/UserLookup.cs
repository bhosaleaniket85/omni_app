using Dapper;
using NonFactors.Mvc.Lookup;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.UserModels;

namespace OmniApp.UI.Models
{
    public class UserLookup : ALookup<Users>
    {
        private readonly IDbService _dbservice;
        private readonly IWorkContext _workContext;

        public UserLookup(IDbService dbService,IWorkContext workContext)
        {
            _dbservice = dbService;
            _workContext = workContext;
            FilterCase = LookupFilterCase.Lower;
        }
        /// <summary>
        /// Author :  Aamin
        /// AutoComplete search suggesstion for admin and reseller 
        /// </summary>
        /// <returns></returns>
        public override IQueryable<Users> GetModels()
        {
            int userId = _workContext.CurrentUser.UserId;
            int roleId = _workContext.CurrentUser.RoleId;

            using (var connection = _dbservice.GetConnection())
            {
                string query;
                object parameters = null;

                if (roleId == (int)EnumUserRoles.Admin)
                {
                    // Admin: see all users
                    query = "SELECT * FROM Users";
                }
                else
                {
                    // Reseller: see self + created users
                    query = "SELECT * FROM Users WHERE UserId = @UserId OR ParentId = @UserId";
                    parameters = new { UserId = userId };
                }
                var model = connection.Query<Users>(query, parameters).ToList();
                return model.AsQueryable();
            }
        }
    }
}
