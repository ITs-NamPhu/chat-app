using ChatApp.Application.DTOs.Message;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.Share;
using ChatApp.Domain.Models;

namespace ChatApp.Application.Mappings
{
    public class MessageMapper : IMessageMapper
    {
        public Message ToMessageEntity(MessageDTO dto)
        {
            return new Message
            {
                ConversationId = dto.ConversationId,
                SenderId = dto.SenderId,
                Content = dto.Content
            };
        }

        public MessageDTO ToMessageDTO(Message message)
        {
            return new MessageDTO
            {
                Id = message.MessageID,
                ConversationId = message.ConversationId,
                SenderId = message.SenderId,
                SenderName = message.User?.FullName,
                SenderAvatarUrl = UserAvatarHelper.GetUserAvatarUrl(message.User?.AvatarUrl),
                MediaUrl = message.MediaUrl,
                OriginalFileName = message.OriginalFileName,
                Content = message.Content ?? string.Empty,
                Timestamp = message.CreatedAt
            };
        }

        public List<MessageDTO> ToMessageDTOs(IEnumerable<Message> messages)
        {
            return messages.Select(ToMessageDTO).ToList();
        }

        public MessagePageResultDTO ToPageResultDTO(
            IEnumerable<Message> messages,
            bool hasMoreOlder,
            Message? olderCursor,
            bool hasMoreNewer,
            Message? newerCursor)
        {
            return new MessagePageResultDTO
            {
                Items = ToMessageDTOs(messages),
                HasMore = hasMoreOlder,
                NextCursorCreatedAt = olderCursor?.CreatedAt.ToString("O"),
                NextCursorMessageId = olderCursor?.MessageID,
                HasMoreNewer = hasMoreNewer,
                NextCursorCreatedAtNewer = newerCursor?.CreatedAt.ToString("O"),
                NextCursorMessageIdNewer = newerCursor?.MessageID
            };
        }

        public MessageSearchPageResultDTO ToSearchPageResultDTO(
            IEnumerable<Message> messages,
            bool hasMore,
            Message? lastItem,
            int total)
        {
            return new MessageSearchPageResultDTO
            {
                Items = ToMessageDTOs(messages),
                HasMore = hasMore,
                NextCursorCreatedAt = lastItem?.CreatedAt.ToString("O"),
                NextCursorMessageId = lastItem?.MessageID,
                Total = total
            };
        }

        public MessageAroundResultDTO ToAroundResultDTO(
            IEnumerable<Message> messages,
            bool hasMoreOlder,
            Message? oldest,
            bool hasMoreNewer,
            Message? newest,
            long targetMessageId)
        {
            return new MessageAroundResultDTO
            {
                Items = ToMessageDTOs(messages),
                HasMore = hasMoreOlder,
                NextCursorCreatedAt = oldest?.CreatedAt.ToString("O"),
                NextCursorMessageId = oldest?.MessageID,
                HasMoreNewer = hasMoreNewer,
                NextCursorCreatedAtNewer = newest?.CreatedAt.ToString("O"),
                NextCursorMessageIdNewer = newest?.MessageID,
                TargetMessageId = targetMessageId
            };
        }
    }
}
