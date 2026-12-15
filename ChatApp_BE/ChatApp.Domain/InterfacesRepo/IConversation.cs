using ChatApp.Domain.Models;

namespace ChatApp.Domain.InterfacesRepo
{
    public interface IConversation
    {
        Task<Conversation> getConversationByUser(long conversationId, long userId);

        Task<List<long>> getUserofConversation(long conversationId);

        Task<Conversation?> GetConversationByIdAsync(long conversationId);

        Task<List<Conversation>> GetRecentPageAsync(
            long userId,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId,
            int take);

        // Tìm nhóm theo tên conversation (IsGroup = true).
        Task<List<Conversation>> SearchGroupConversationsByNameAsync(
            long userId,
            string convName,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId,
            int take);

        // Tìm chat 1-1 theo tên user còn lại (IsGroup = false).
        Task<List<Conversation>> SearchDirectConversationsByFullNameAsync(
            long userId,
            string fullName,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId,
            int take);

        // Tìm người lạ (chưa có phòng chat 1-1 với current user).
        Task<List<User>> SearchStrangerUsersAsync(
            long currentUserId,
            string? keyword,
            long? cursorUserId,
            int take);

        Task<Dictionary<long, int>> CountUnreadByConversationIdsAsync(
            long userId,
            IReadOnlyCollection<long> conversationIds);

        // Tìm hội thoại 1-1 đã tồn tại giữa 2 user.
        Task<Conversation?> GetDirectConversationBetweenUsersAsync(long currentUserId, long targetUserId);

        // Tạo hội thoại 1-1 mới giữa 2 user và trả về conversation đã tạo (kèm members).
        Task<Conversation> AddDirectConversationAsync(long currentUserId, long targetUserId);
    }
}
