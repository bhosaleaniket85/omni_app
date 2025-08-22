using OmniApp.Domain.UserModels;

namespace OmniApp.UI.Models
{
    public static class RoleNames
    {
        public const string Admin = nameof(EnumUserRoles.Admin);
        public const string Reseller = nameof(EnumUserRoles.Reseller);
        public const string User = nameof(EnumUserRoles.User);
        public const string Agent = nameof(EnumUserRoles.Agent);
        public const string Manager = nameof(EnumUserRoles.Manager);

        public const string AdminAndReseller = Admin + "," + Reseller;
        public const string UserAndReseller = User + "," + Reseller;
        public const string All = Admin + "," + Reseller + "," + User + "," + Agent + "," + Manager;
    }
}
