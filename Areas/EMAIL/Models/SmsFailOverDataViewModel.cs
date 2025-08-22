using OmniApp.Data.DBModels;

namespace OmniApp.UI.Areas.SMS.Models
{
    public class SmsFailOverDataViewModel
    {

        public bool IsOpenSenderId { get; set; }
        public List<SmsSenderIdViewModel> SenderIds { get; set; }
        public IEnumerable<UserTemplates> TemlateData { get; set; }
        public List<Dictionary<string, string>> ExcelFileData { get; set; } = new();
        public List<string> PreferredColumns { get; set; } // Fields you want to map

        public bool IsScheduleSms { get; set; }
        public string ScheduleDate { get; set; }  // e.g. "07/05/2025"
        public string ScheduleTime { get; set; }  // e.g. "10:30 AM"
        public bool RemoveBlacklisted { get; set; }
        public bool SaveAsDraft { get; set; }
        public bool IsFlashSms { get; set; }
        public string Language { get; set; }  // "en" or "unicode"
        public int RouteId { get; set; }

        //test
    }
    public class SmsSenderIdViewModel
    {
        public string SenderId { get; set; }

        public int SenderUserId { get; set; }
        public string Peid { get; set; }
    }
}
