using Microsoft.AspNetCore.SignalR;

namespace OmniApp.UI.Models
{
    public class TTSDashboardHub : Hub
    {
        //public async Task SendUpdate(string message)
        //{
        //    await Clients.All.SendAsync("ReceiveDashboardUpdate", message);
        //}
        public async Task SendUpdate(string ttsDashboard)
        {
            await Clients.All.SendAsync("ReceiveDashboardUpdate", ttsDashboard);
        }
        public override Task OnConnectedAsync()
        {
            // You could add user to a group if needed
            return base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception exception)
        {
            return base.OnDisconnectedAsync(exception);
        }
    }
}
