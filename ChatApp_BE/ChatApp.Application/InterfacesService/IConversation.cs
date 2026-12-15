using ChatApp.Application.DTOs.Conversation;

namespace ChatApp.Application.InterfacesService
{
    public interface IConversationService
    {
        Task<ConversationDTO> GetConversationById(long conversationId, long currentUserId);
        Task<ConversationListItemDTO> GetConversationSummaryAsync(long conversationId, long currentUserId);
        Task<ConversationRecentResultDTO> GetRecentConversationsAsync(
            long userId,
            int limit,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId);

        // Search conversation/stranger. Trả về item gọn (id + name + avatar) + cursor.
        Task<ConversationSearchResultDTO> SearchConversationsAsync(
            long userId,
            string? keyWord,
            bool convName,
            bool fullName,
            bool stranger,
            int limit,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId,
            long? cursorUserId);

        // Tạo hoặc lấy hội thoại 1-1 với người lạ (dùng khi user click kết quả stranger).
        Task<ConversationListItemDTO> CreateOrGetDirectConversationAsync(long currentUserId, long targetUserId);

        // Task<ConversationDTO> CreateConversation(CreateConversationCommand command);
        // Task UpdateConversation(UpdateConversationCommand command);
        // Task DeleteConversation(long conversationId);
    }
}
