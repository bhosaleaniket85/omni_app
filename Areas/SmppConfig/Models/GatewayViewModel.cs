using OmniApp.Data.DBModels;
using System.ComponentModel.DataAnnotations.Schema;

namespace OmniApp.UI.Areas.SmppConfig.Models
{
    public partial class GatewayViewModel
    {
        //[ForeignKey(nameof(SmppErrorCodes))]
        //public virtual SmppErrorCodes SmppErrorCode { get; set; }
        //[ForeignKey(nameof(Gateways))]
        //public virtual Gateways Gateway { get; set; }

        public int GatewayId { get; set; }
        public string GatewayName { get; set; }
        public int GatewayRouteType { get; set;}
    }
}
