using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using ChatApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Infrastructure.Repositories
{
    public class MessageRepository : IMessageRepo
    {
        private readonly ChatDbContext _context;

        public MessageRepository(ChatDbContext context)
        {
            _context = context;
        }

        public async Task<Message> AddMessageAsync(Message message)
        {
            _context.Message.Add(message);

            var conversation = await _context.Conversation.FindAsync(message.ConversationId);
            if (conversation != null)
            {
                conversation.UpdateAt = message.CreatedAt;
            }

            await _context.SaveChangesAsync();

            // Gán navigation User để response trả về SenderName (FullName).
            message.User = await _context.User.FindAsync(message.SenderId);
            return message;
        }

        public async Task<List<Message>> GetPageAsync(
            long conversationId,
            DateTime? cursorCreatedAt,
            long? cursorMessageId,
            int take)
        {
            var query = _context.Message
                .AsNoTracking()
                .Include(m => m.User)
                .Where(m => m.ConversationId == conversationId);

            if (cursorCreatedAt.HasValue && cursorMessageId.HasValue)
            {
                var cursorAt = cursorCreatedAt.Value;
                var cursorId = cursorMessageId.Value;

                query = query.Where(m =>
                    m.CreatedAt < cursorAt ||
                    (m.CreatedAt == cursorAt && m.MessageID < cursorId));
            }

            return await query
                .OrderByDescending(m => m.CreatedAt)
                .ThenByDescending(m => m.MessageID)
                .Take(take)
                .ToListAsync();
        }

        public async Task<List<Message>> SearchPageAsync(
            long conversationId,
            string keywordLower,
            DateTime? cursorCreatedAt,
            long? cursorMessageId,
            int take)
        {
            IQueryable<Message> query = BuildSearchQuery(conversationId, keywordLower)
                .Include(m => m.User);

            if (cursorCreatedAt.HasValue && cursorMessageId.HasValue)
            {
                var cursorAt = cursorCreatedAt.Value;
                var cursorId = cursorMessageId.Value;

                query = query.Where(m =>
                    m.CreatedAt < cursorAt ||
                    (m.CreatedAt == cursorAt && m.MessageID < cursorId));
            }

            return await query
                .OrderByDescending(m => m.CreatedAt)
                .ThenByDescending(m => m.MessageID)
                .Take(take)
                .ToListAsync();
        }

        public async Task<int> CountSearchAsync(long conversationId, string keywordLower)
        {
            return await BuildSearchQuery(conversationId, keywordLower).CountAsync();
        }

        public async Task<Message?> GetByIdAsync(long conversationId, long messageId)
        {
            return await _context.Message
                .AsNoTracking()
                .Include(m => m.User)
                .FirstOrDefaultAsync(m => m.ConversationId == conversationId && m.MessageID == messageId);
        }

        public async Task<List<Message>> GetByIdsAsync(long conversationId, IEnumerable<long> messageIds)
        {
            var ids = messageIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                return new List<Message>();
            }

            return await _context.Message
                .AsNoTracking()
                .Where(m => m.ConversationId == conversationId && ids.Contains(m.MessageID))
                .ToListAsync();
        }

        public async Task<List<Message>> GetAroundAsync(
            long conversationId,
            DateTime targetCreatedAt,
            long targetMessageId,
            int olderTake,
            int newerTake)
        {
            var baseQuery = _context.Message
                .AsNoTracking()
                .Include(m => m.User)
                .Where(m => m.ConversationId == conversationId);

            var newer = await baseQuery
                .Where(m =>
                    m.CreatedAt > targetCreatedAt ||
                    (m.CreatedAt == targetCreatedAt && m.MessageID > targetMessageId))
                .OrderBy(m => m.CreatedAt)
                .ThenBy(m => m.MessageID)
                .Take(newerTake)
                .ToListAsync();

            var targetAndOlder = await baseQuery
                .Where(m =>
                    m.CreatedAt < targetCreatedAt ||
                    (m.CreatedAt == targetCreatedAt && m.MessageID <= targetMessageId))
                .OrderByDescending(m => m.CreatedAt)
                .ThenByDescending(m => m.MessageID)
                .Take(olderTake)
                .ToListAsync();

            newer.Reverse();
            newer.AddRange(targetAndOlder);
            return newer;
        }

        public async Task<List<Message>> GetNewerPageAsync(
            long conversationId,
            DateTime cursorCreatedAt,
            long cursorMessageId,
            int take)
        {
            var newer = await _context.Message
                .AsNoTracking()
                .Include(m => m.User)
                .Where(m => m.ConversationId == conversationId &&
                    (m.CreatedAt > cursorCreatedAt ||
                    (m.CreatedAt == cursorCreatedAt && m.MessageID > cursorMessageId)))
                .OrderBy(m => m.CreatedAt)
                .ThenBy(m => m.MessageID)
                .Take(take)
                .ToListAsync();

            newer.Reverse();
            return newer;
        }

        private IQueryable<Message> BuildSearchQuery(long conversationId, string keywordLower)
        {
            return _context.Message
                .AsNoTracking()
                .Where(m => m.ConversationId == conversationId
                    && m.Content != null
                    && m.Content.ToLower().Contains(keywordLower));
        }
    }
}
