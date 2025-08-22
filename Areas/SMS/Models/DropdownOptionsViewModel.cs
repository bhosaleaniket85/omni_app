using Microsoft.AspNetCore.Mvc.Rendering;

namespace OmniApp.UI.Areas.SMS.Models
{
    public partial class DropdownOptionsViewModel
    {
        public IEnumerable<SelectListItem> SenderIdList { get; set; }
        public IEnumerable<SelectListItem> RouteList { get; set; }
    }
}