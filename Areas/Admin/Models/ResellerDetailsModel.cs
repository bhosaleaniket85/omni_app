using OmniApp.Data.DBModels;

namespace OmniApp.UI.Areas.Admin.Models
{
    public class ResellerDetailsModel
    {
        public Resellers Reseller { get; set; }
        public ResellerInfo ResellerInfo { get; set; }
        public ResellerNotification ResellerNotify { get; set; }
    }
}
