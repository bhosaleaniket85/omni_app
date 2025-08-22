using Microsoft.AspNetCore.Mvc;
using OmniApp.Data.DBModels;

namespace OmniApp.UI.Models
{
    public class UserAccessResult
    {
        public bool Success { get; set; }
        public Users User { get; set; }
        public string ErrorMessage { get; set; }
        public IActionResult RedirectResult { get; set; }
    }
}
