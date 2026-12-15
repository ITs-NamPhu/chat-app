using ChatApp.Application.DTOs.Message;
using ChatApp.Domain.Models;

namespace ChatApp.Application.InterfacesCommon
{
    // Map thủ công giữa Message entity và các DTO mà MessageService trả về.
    public interface IMessageMapper
    {
        Message ToMessageEntity(MessageDTO dto);

        MessageDTO ToMessageDTO(Message message);

        List<MessageDTO> ToMessageDTOs(IEnumerable<Message> messages);

        MessagePageResultDTO ToPageResultDTO(
            IEnumerable<Message> messages,
            bool hasMoreOlder,
            Message? olderCursor,
            bool hasMoreNewer,
            Message? newerCursor);

        MessageSearchPageResultDTO ToSearchPageResultDTO(
            IEnumerable<Message> messages,
            bool hasMore,
            Message? lastItem,
            int total);

        MessageAroundResultDTO ToAroundResultDTO(
            IEnumerable<Message> messages,
            bool hasMoreOlder,
            Message? oldest,
            bool hasMoreNewer,
            Message? newest,
            long targetMessageId);
    }
}
