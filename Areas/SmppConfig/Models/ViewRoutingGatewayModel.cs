namespace OmniApp.UI.Areas.SmppConfig.Models
{
    public class ViewRoutingGatewayModel
    {
        public int RouteId { get; set; }
        public string RouteName { get; set; }
        public int RouteType { get; set; }
        public bool IsActive { get; set; }
        public bool IsDefault { get; set; }
        public bool IsOpentTemplateRoute { get; set; }
        public System.DateTime ConfiguredDate { get; set; }
        public Nullable<bool> IsBackupRoute { get; set; }
        public Nullable<int> FailOverRoute { get; set; }
        public Nullable<int> ReFailOverRoute { get; set; }
        public List<GatewayViewModel> Gatewaylist { get; set; } 

    }
}
