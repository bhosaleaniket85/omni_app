
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace OmniApp.UI.Areas.Voice.Models
{



    //public class UploadProgressHub : Hub
    //{
    //    private static ConcurrentDictionary<string, int> UploadProgress = new();

    //    public async Task UpdateProgress(string connectionId, int percent)
    //    {
    //        UploadProgress[connectionId] = percent;
    //        await Clients.Client(connectionId).SendAsync("ReceiveProgress", percent);
    //    }

    //}

    public class UploadProgressHub : Hub
    {
        public async Task JoinGroup(string sessionId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, sessionId);
        }

        public async Task LeaveGroup(string sessionId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, sessionId);
        }
        public async Task JoinUploadGroup(string uploadId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, uploadId);
        }

    }


}
