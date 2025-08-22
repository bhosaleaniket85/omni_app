using OmniApp.Data.DBModels;
using System.ComponentModel.DataAnnotations.Schema;

namespace OmniApp.UI.Areas.Client.Models
{
    public partial class UserProfileViewModel
    {
        [ForeignKey(nameof(UserProfiles))]
        public virtual UserProfile? UserProfiles { get; set; }

        [ForeignKey(nameof(Usersettings))]
        public virtual UserSettings? Usersettings { get; set; }

        [ForeignKey(nameof(SmsUsersettings))]
        public virtual SmsUserSettings? SmsUsersettings { get; set; }

        [ForeignKey(nameof(RCSUserSettings))]
        public virtual RCSUserSettings? RCSUserSettings { get; set; }

        [ForeignKey(nameof(Users))]
        public virtual Users? Users { get; set; }
       
    }

}
