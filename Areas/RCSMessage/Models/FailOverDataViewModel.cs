using MailChimp.Net.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Data.DBModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OmniApp.UI.Areas.RCSMessage.Models
{
    public class FailOverDataViewModel
    {
        public bool IsOpenSenderId { get; set; }
        public List<SenderIdViewModel> SenderIds { get; set; }
        public IEnumerable<UserTemplates> TemlateData { get; set; }
        public List<Dictionary<string, string>> ExcelFileData { get; set; } = new();
        public List<string> PreferredColumns { get; set; } // Fields you want to map

    }
    public class SenderIdViewModel
    {
        public string SenderId { get; set; }
        public int SenderUserId { get; set; }
        public string Peid { get; set; }
    }

}
