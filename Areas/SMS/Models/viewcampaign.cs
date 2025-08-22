namespace OmniApp.UI.Areas.SMS.Models
{
    public class viewcampaign
    {
        public long SmsCampaignId { get; set; }
        public string CampaignName { get; set; }
        public string Message { get; set; }
        public string SenderId { get; set; }
        public System.DateTime CampaignDate { get; set; }
        public int UserId { get; set; }
        public decimal CreditUsed { get; set; }
        public decimal CreditBeforeCampaign { get; set; }
        public int Interface { get; set; }
        public int SmsChannel { get; set; }
        public int CampaignStatus { get; set; }
        public string DataCoding { get; set; }
        public Nullable<bool> IsTinyCampaign { get; set; }
    }
}
