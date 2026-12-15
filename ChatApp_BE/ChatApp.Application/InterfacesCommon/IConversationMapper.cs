using ChatApp.Application.DTOs.Conversation;
using ChatApp.Domain.Models;

namespace ChatApp.Application.InterfacesCommon
{
    // Map thủ công giữa Conversation/Message/User entity và các DTO mà ConversationService trả về.
    public interface IConversationMapper
    {
        ConversationDTO ToConversationDTO(Conversation conversation, long currentUserId);

        ConversationListItemDTO ToConversationListItemDTO(
            Conversation conversation,
            long currentUserId,
            IReadOnlyDictionary<long, int> unreadCounts);

        LastMessageDTO? ToLastMessageDTO(Message? message);

        ConversationSearchItemDTO ToSearchItemDTO(Conversation conversation, long currentUserId);

        ConversationSearchItemDTO ToSearchItemDTO(User user);

        ConversationRecentResultDTO ToRecentResultDTO(
            IEnumerable<ConversationListItemDTO> items,
            bool hasMore,
            Conversation? lastItem);

        ConversationSearchResultDTO ToConversationSearchResultDTO(
            IEnumerable<ConversationSearchItemDTO> items,
            bool hasMore,
            Conversation? lastItem);

        ConversationSearchResultDTO ToStrangerSearchResultDTO(
            IEnumerable<ConversationSearchItemDTO> items,
            bool hasMore,
            User? lastUser);
    }
}
