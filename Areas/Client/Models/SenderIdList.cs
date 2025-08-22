using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Data.DBModels;

namespace OmniApp.UI.Areas.Client.Models
{


    //public class TemplateViewModel
    //{
    //    public MyTemplate MyTemplate { get; set; }
    //    public SenderIds SenderIdList { get; set; }
    //}

    public class SenderIdList
    {
        public int UserId { get; set; }
        public string SenderId { get; set; }
        public IEnumerable<SelectListItem> Senderlist { get; set; }
        public string Text { get; internal set; }
        public string Value { get; internal set; }
    }
}
