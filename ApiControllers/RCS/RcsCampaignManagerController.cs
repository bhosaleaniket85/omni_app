using Akka.Actor;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using OmniApp.Domain.Hubs;
using OmniApp.Logging;
using OmniApp.Services.SaveMessage.RCS.AkkaActros;

namespace OmniApp.UI.ApiControllers.RCS
{
    [ApiExplorerSettings(GroupName = "RCS")]
    [Route("api/[controller]")]
    [ApiController]
    public class RcsCampaignManagerController : ControllerBase
    {
        private readonly ILog _logger;
        private readonly ActorSystem _actorSystem;
        private readonly IHubContext<RcsCampaignProgressHub> _hubContext;
        public RcsCampaignManagerController(IHubContext<RcsCampaignProgressHub> hubContext,ActorSystem actorSystem)
        {
            _logger = new Logger(typeof(RcsCampaignManagerController), "RcsCampaignManagerController");
            _hubContext = hubContext;   
            _actorSystem = actorSystem;
        }

        [HttpPost("ExecuteCampaignActor")]
        public async Task ExecuteCampaignActor(Int64 rcsCampaignId, int rcsTemplateId, int userId)
        {
            _logger.Info($"Execute Campaign Actor: rcsCampaignId: {rcsCampaignId}; rcsTemplateId:{rcsTemplateId}; userId:{userId}");
            var supervisor = _actorSystem.ActorOf(Props.Create(() =>
                       new RcsCampaignDispatcherActor(rcsCampaignId, _hubContext)), "rcscampaign-Api-" + rcsCampaignId);
            supervisor.Tell(new StartCampaign(rcsTemplateId, userId));
            await _hubContext.Clients.Group($"user_{userId}")
                .SendAsync("ReceiveCampaignStatus", new { Status = "Completed", Message = "Campaign Completed" });
            _logger.Info($"Execute Campaign Actor: rcsCampaignId: {rcsCampaignId}; rcsTemplateId:{rcsTemplateId}; userId:{userId}: Campaign Completed");
        }
    }
}
