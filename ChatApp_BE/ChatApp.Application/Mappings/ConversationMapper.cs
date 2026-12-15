using ChatApp.Application.DTOs.Conversation;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.Share;
using ChatApp.Domain.Models;

namespace ChatApp.Application.Mappings
{
    // Map thủ công Conversation -> ConversationListItemDTO, không dùng thư viện hỗ trợ.
    public class ConversationMapper : IConversationMapper
    {
        public LastMessageDTO? ToLastMessageDTO(Message? message)
        {
            if (message == null)
            {
                return null;
            }

            return new LastMessageDTO
            {
                Id = message.MessageID,
                SenderId = message.SenderId,
                // SenderName lấy từ FullName của user gửi (query phải include navigation User).
                SenderName = message.User?.FullName ?? string.Empty,
                Content = message.Content,
                CreatedAt = message.CreatedAt
            };
        }

        public ConversationListItemDTO ToConversationListItemDTO(
            Conversation conversation,
            long currentUserId,
            IReadOnlyDictionary<long, int> unreadCounts)
        {
            var lastMessageEntity = conversation.Messages?
                .OrderByDescending(message => message.MessageID)
                .FirstOrDefault();

            return new ConversationListItemDTO
            {
                Id = conversation.ConversationID,
                Name = ResolveName(conversation, currentUserId),
                AvatarUrl = ResolveAvatar(conversation, currentUserId),
                IsGroup = conversation.IsGroup,
                UpdateAt = conversation.UpdateAt,
                UnreadCount = unreadCounts.GetValueOrDefault(conversation.ConversationID),
                UserIds = conversation.ConversationMembers?
                    .Select(member => member.UserID)
                    .ToList() ?? new List<long>(),
                LastMessage = ToLastMessageDTO(lastMessageEntity)
            };
        }

        public ConversationDTO ToConversationDTO(Conversation conversation, long currentUserId)
        {
            return new ConversationDTO
            {
                Id = conversation.ConversationID,
                Name = conversation.RoomName ?? string.Empty,
                AvatarUrl = ResolveAvatar(conversation, currentUserId),
                UserIds = conversation.ConversationMembers?
                    .Select(member => member.UserID)
                    .ToList() ?? new List<long>()
            };
        }

        public ConversationSearchItemDTO ToSearchItemDTO(Conversation conversation, long currentUserId)
        {
            return new ConversationSearchItemDTO
            {
                ConversationId = conversation.ConversationID,
                Name = ResolveName(conversation, currentUserId),
                AvatarUrl = ResolveAvatar(conversation, currentUserId),
                IsGroup = conversation.IsGroup
            };
        }

        public ConversationSearchItemDTO ToSearchItemDTO(User user)
        {
            return new ConversationSearchItemDTO
            {
                UserId = user.UserID,
                Name = user.FullName ?? string.Empty,
                AvatarUrl = UserAvatarHelper.GetUserAvatarUrl(user.AvatarUrl),
                IsGroup = false
            };
        }

        public ConversationRecentResultDTO ToRecentResultDTO(
            IEnumerable<ConversationListItemDTO> items,
            bool hasMore,
            Conversation? lastItem)
        {
            return new ConversationRecentResultDTO
            {
                Items = items.ToList(),
                HasMore = hasMore,
                NextCursorUpdatedAt = lastItem?.UpdateAt.ToString("O"),
                NextCursorConversationId = lastItem?.ConversationID
            };
        }

        public ConversationSearchResultDTO ToConversationSearchResultDTO(
            IEnumerable<ConversationSearchItemDTO> items,
            bool hasMore,
            Conversation? lastItem)
        {
            return new ConversationSearchResultDTO
            {
                Items = items.ToList(),
                HasMore = hasMore,
                NextCursorUpdatedAt = lastItem?.UpdateAt.ToString("O"),
                NextCursorConversationId = lastItem?.ConversationID,
                NextCursorUserId = null
            };
        }

        public ConversationSearchResultDTO ToStrangerSearchResultDTO(
            IEnumerable<ConversationSearchItemDTO> items,
            bool hasMore,
            User? lastUser)
        {
            return new ConversationSearchResultDTO
            {
                Items = items.ToList(),
                HasMore = hasMore,
                NextCursorUpdatedAt = null,
                NextCursorConversationId = null,
                NextCursorUserId = lastUser?.UserID
            };
        }

        private static string ResolveName(Conversation conversation, long userId)
        {
            if (conversation.IsGroup)
            {
                return conversation.RoomName ?? string.Empty;
            }

            var otherMember = conversation.ConversationMembers?
                .FirstOrDefault(member => member.UserID != userId);
            return otherMember?.User?.FullName ?? conversation.RoomName ?? string.Empty;
        }

        private static string ResolveAvatar(Conversation conversation, long userId)
        {
            if (conversation.IsGroup)
            {
                return UserAvatarHelper.GetGroupAvatarUrl(conversation.AvatarUrl);
            }

            var otherMember = conversation.ConversationMembers?
                .FirstOrDefault(member => member.UserID != userId);

            return UserAvatarHelper.GetUserAvatarUrl(otherMember?.User?.AvatarUrl ?? conversation.AvatarUrl);
        }
    }
}
