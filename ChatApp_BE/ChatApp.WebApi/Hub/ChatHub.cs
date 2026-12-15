using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using ChatApp.Application.DTOs.Message;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.Share;

namespace ChatApp.WebApi.Hubs
{
    [Authorize(Roles = AppRoles.AdminOrMember)]
    public class ChatHub(IHubContext<ChatHub> _hubContext) : Hub, IChatHub
    {
        public async Task SendMessage(IEnumerable<long> receiverIds, MessageDTO message)
        {
            var userIds = receiverIds.Select(id => id.ToString()).ToList();

            await _hubContext.Clients.Users(userIds).SendAsync("ReceiveMessage", message);
        }
    }
}
