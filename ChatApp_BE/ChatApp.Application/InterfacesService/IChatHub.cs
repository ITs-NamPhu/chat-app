using ChatApp.Application.DTOs.Message;

namespace ChatApp.Application.InterfacesService
{
    public interface IChatHub
    {
        Task SendMessage(IEnumerable<long> receiverIds, MessageDTO message);
    }
}