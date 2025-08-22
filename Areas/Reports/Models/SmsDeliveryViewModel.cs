using OmniApp.Data.DBModels;

namespace OmniApp.UI.Areas.Reports.Models
{
    public class SmsDeliveryViewModel
    {
        public List<DeliveryStaus> LiveData { get; set; } = new List<DeliveryStaus>();
        public List<DeliveryStaus> ArchiveData { get; set; } = new List<DeliveryStaus>();
    }
    public class HierarchicalSmsDeliveryViewModel
    {
        public string ParentName { get; set; }
        public List<UserDeliveryData> Users { get; set; } = new List<UserDeliveryData>();
    }
    public class ResellerData
    {
        public List<DeliveryStaus> LiveData { get; set; }
        public List<DeliveryStaus> ArchiveData { get; set; }
    }
    public class UserSmsDeliveryViewModel
    {
        public int UserId { get; set; }
        public string UserName { get; set; }
        public List<DeliveryStaus> LiveDLRs { get; set; } = new List<DeliveryStaus>();
        public List<DeliveryStaus> ArchiveDLRs { get; set; } = new List<DeliveryStaus>();
    }


    public class UserDeliveryData
    {
        public string UserName { get; set; }
        public List<DeliveryStaus> LiveDLRs { get; set; } = new List<DeliveryStaus>();
        public List<DeliveryStaus> ArchiveDLRs { get; set; } = new List<DeliveryStaus>();
    }



}
