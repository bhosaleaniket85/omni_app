namespace OmniApp.UI.Areas.Admin.Models
{
    public class DLTUploadViewModel
    {
        public string TemplateName { get; set; }
        public string Template { get; set; }
        public string DLTTemplateId { get; set; }
        public string TelemarketerId { get; set; }
        public string SenderId { get; set; }
        public string Purpose { get; set; }
        public string EntityId { get; set; }
        public string TemplateType { get; set; }
        public string TemplateMode { get; set; }
        public int DefaultGatewayId { get; set; }
        public int  UserId { get; set; }
        public bool IsOverride { get; set; }
    }
}
