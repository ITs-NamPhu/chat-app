using ChatApp.Domain.Models;

namespace ChatApp.Domain.InterfacesRepo
{
    public interface IMessageRepo
    {
        Task<Message> AddMessageAsync(Message message);

        Task<List<Message>> GetPageAsync(
            long conversationId,
            DateTime? cursorCreatedAt,
            long? cursorMessageId,
            int take);

        Task<List<Message>> SearchPageAsync(
            long conversationId,
            string keywordLower,
            DateTime? cursorCreatedAt,
            long? cursorMessageId,
            int take);

        Task<int> CountSearchAsync(long conversationId, string keywordLower);

        Task<Message?> GetByIdAsync(long conversationId, long messageId);

        Task<List<Message>> GetByIdsAsync(long conversationId, IEnumerable<long> messageIds);

        Task<List<Message>> GetAroundAsync(
            long conversationId,
            DateTime targetCreatedAt,
            long targetMessageId,
            int olderTake,
            int newerTake);

        Task<List<Message>> GetNewerPageAsync(
            long conversationId,
            DateTime cursorCreatedAt,
            long cursorMessageId,
            int take);
    }
}
