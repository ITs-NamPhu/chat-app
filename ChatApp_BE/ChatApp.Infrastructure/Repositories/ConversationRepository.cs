using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using ChatApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Infrastructure.Repositories
{
    public class ConversationRepository : IConversation
    {
        private readonly ChatDbContext _context;

        public ConversationRepository(ChatDbContext context)
        {
            _context = context;
        }

        public async Task<Conversation> getConversationByUser(long conversationId, long userId)
        {
            return await _context.ConversationMember
                .Where(cm => cm.ConversationID == conversationId && cm.UserID == userId)
                .Select(cm => cm.Conversation)
                .FirstOrDefaultAsync();
        }

        public async Task<List<long>> getUserofConversation(long conversationId)
        {

            return await _context.ConversationMember
                .Where(cm => cm.ConversationID == conversationId)
                .Select(cm => cm.UserID)
                .ToListAsync();
        }

        public async Task<Conversation?> GetConversationByIdAsync(long conversationId)
        {
            return await _context.Conversation
                .AsNoTracking()
                .Include(c => c.ConversationMembers!)
                    .ThenInclude(cm => cm.User)
                .Include(c => c.Messages!.OrderByDescending(m => m.MessageID).Take(1))
                    .ThenInclude(m => m.User)
                .FirstOrDefaultAsync(c => c.ConversationID == conversationId);
        }

        public async Task<List<Conversation>> GetRecentPageAsync(
            long userId,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId,
            int take)
        {
            var query = _context.Conversation
                .AsNoTracking()
                .Where(c => c.ConversationMembers!.Any(cm => cm.UserID == userId));

            if (cursorUpdatedAt.HasValue && cursorConversationId.HasValue)
            {
                var cursorAt = cursorUpdatedAt.Value;
                var cursorId = cursorConversationId.Value;
                query = query.Where(c =>
                    c.UpdateAt < cursorAt ||
                    (c.UpdateAt == cursorAt && c.ConversationID < cursorId));
            }

            return await query
                .Include(c => c.ConversationMembers!)
                    .ThenInclude(cm => cm.User)
                .Include(c => c.Messages!.OrderByDescending(m => m.MessageID).Take(1))
                    .ThenInclude(m => m.User)
                .OrderByDescending(c => c.UpdateAt)
                .ThenByDescending(c => c.ConversationID)
                .Take(take)
                .ToListAsync();
        }

        // Hàm 1: tìm nhóm theo tên (IsGroup = true).
        public async Task<List<Conversation>> SearchGroupConversationsByNameAsync(
            long userId,
            string convName,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId,
            int take)
        {
            // Đồng bộ search theo lower để khớp trigram index lower(...).
            var keyword = convName.Trim().ToLower();

            var query = _context.Conversation
                .AsNoTracking()
                .Where(c => c.ConversationMembers!.Any(cm => cm.UserID == userId))
                .Where(c => c.IsGroup && c.RoomName != null && c.RoomName.ToLower().Contains(keyword));

            query = ApplyConversationCursor(query, cursorUpdatedAt, cursorConversationId);

            return await IncludeConversationList(query)
                .Take(take)
                .ToListAsync();
        }

        // Hàm 2: tìm chat 1-1 theo tên user còn lại (IsGroup = false).
        public async Task<List<Conversation>> SearchDirectConversationsByFullNameAsync(
            long userId,
            string fullName,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId,
            int take)
        {
            // Đồng bộ search theo lower để khớp trigram index lower(...).
            var keyword = fullName.Trim().ToLower();

            var query = _context.Conversation
                .AsNoTracking()
                .Where(c => c.ConversationMembers!.Any(cm => cm.UserID == userId))
                .Where(c =>
                    !c.IsGroup &&
                    c.ConversationMembers!.Any(cm =>
                        cm.UserID != userId &&
                        cm.User != null &&
                        cm.User.FullName.ToLower().Contains(keyword)));

            // Áp dụng cursor phân trang (giống recent).
            query = ApplyConversationCursor(query, cursorUpdatedAt, cursorConversationId);

            return await IncludeConversationList(query)
                .Take(take)
                .ToListAsync();
        }

        // Hàm 3: tìm người lạ (chưa có phòng chat 1-1 với currentUserId).
        public async Task<List<User>> SearchStrangerUsersAsync(
            long currentUserId,
            string? keyword,
            long? cursorUserId,
            int take)
        {
            // ID các user đã từng có phòng chat 1-1 với currentUserId.
            var existingDirectPeerIds = _context.Conversation
                .AsNoTracking()
                .Where(c => !c.IsGroup && c.ConversationMembers!.Any(cm => cm.UserID == currentUserId))
                .SelectMany(c => c.ConversationMembers!
                    .Where(cm => cm.UserID != currentUserId)
                    .Select(cm => cm.UserID));

            var userQuery = _context.User
                .AsNoTracking()
                .Where(u => u.UserID != currentUserId && !existingDirectPeerIds.Contains(u.UserID));

            // Đồng bộ search theo lower để khớp trigram index lower(...).
            var keywordLower = (keyword ?? string.Empty).Trim().ToLower();
            userQuery = userQuery.Where(u => u.FullName.ToLower().Contains(keywordLower));

            if (cursorUserId.HasValue)
            {
                userQuery = userQuery.Where(u => u.UserID < cursorUserId.Value);
            }

            return await userQuery
                .OrderByDescending(u => u.UserID)
                .Take(take)
                .ToListAsync();
        }

        public async Task<Dictionary<long, int>> CountUnreadByConversationIdsAsync(
            long userId,
            IReadOnlyCollection<long> conversationIds)
        {
            var rows = await _context.ConversationMember
                .AsNoTracking()
                .Where(cm => cm.UserID == userId && conversationIds.Contains(cm.ConversationID))
                .Select(cm => new
                {
                    cm.ConversationID,
                    Unread = cm.Conversation!.Messages!.Count(m =>
                        (cm.LastReadMessageId == null || m.MessageID > cm.LastReadMessageId) &&
                        m.SenderId != userId)
                })
                .ToListAsync();

            var unreadByConversation = rows.ToDictionary(row => row.ConversationID, row => row.Unread);
            return conversationIds
                .Distinct()
                .ToDictionary(id => id, id => unreadByConversation.GetValueOrDefault(id));
        }

        // Tìm hội thoại 1-1 đã tồn tại giữa 2 user (nếu có).
        public async Task<Conversation?> GetDirectConversationBetweenUsersAsync(long currentUserId, long targetUserId)
        {
            return await _context.Conversation
                .Include(c => c.ConversationMembers!)
                    .ThenInclude(cm => cm.User)
                .Include(c => c.Messages!.OrderByDescending(m => m.MessageID).Take(1))
                    .ThenInclude(m => m.User)
                .FirstOrDefaultAsync(c =>
                    !c.IsGroup &&
                    c.ConversationMembers!.Any(cm => cm.UserID == currentUserId) &&
                    c.ConversationMembers!.Any(cm => cm.UserID == targetUserId));
        }

        // Tạo hội thoại 1-1 mới giữa 2 user.
        public async Task<Conversation> AddDirectConversationAsync(long currentUserId, long targetUserId)
        {
            var conversation = new Conversation
            {
                IsGroup = false,
                CreatedAt = DateTime.UtcNow,
                UpdateAt = DateTime.UtcNow,
                ConversationMembers = new List<ConversationMember>
                {
                    new ConversationMember
                    {
                        UserID = currentUserId,
                        ConversationRole = ChatApp.Domain.Enums.ConversationRole.Member,
                        JoinedAt = DateTime.UtcNow
                    },
                    new ConversationMember
                    {
                        UserID = targetUserId,
                        ConversationRole = ChatApp.Domain.Enums.ConversationRole.Member,
                        JoinedAt = DateTime.UtcNow
                    }
                }
            };

            _context.Conversation.Add(conversation);
            await _context.SaveChangesAsync();

            // Load lại để có thông tin User cho việc map avatar/name.
            var created = await _context.Conversation
                .AsNoTracking()
                .Include(c => c.ConversationMembers!)
                    .ThenInclude(cm => cm.User)
                .Include(c => c.Messages!.OrderByDescending(m => m.MessageID).Take(1))
                    .ThenInclude(m => m.User)
                .FirstAsync(c => c.ConversationID == conversation.ConversationID);

            return created;
        }

        // Hàm dùng chung: áp dụng cursor cho query conversation.
        private static IQueryable<Conversation> ApplyConversationCursor(
            IQueryable<Conversation> query,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId)
        {
            if (cursorUpdatedAt.HasValue && cursorConversationId.HasValue)
            {
                var cursorAt = cursorUpdatedAt.Value;
                var cursorId = cursorConversationId.Value;
                query = query.Where(c =>
                    c.UpdateAt < cursorAt ||
                    (c.UpdateAt == cursorAt && c.ConversationID < cursorId));
            }

            return query;
        }

        // Hàm dùng chung: include dữ liệu cần thiết để map name/avatar.
        private static IQueryable<Conversation> IncludeConversationList(IQueryable<Conversation> query)
        {
            return query
                .Include(c => c.ConversationMembers!)
                    .ThenInclude(cm => cm.User)
                .Include(c => c.Messages!.OrderByDescending(m => m.MessageID).Take(1))
                    .ThenInclude(m => m.User)
                .OrderByDescending(c => c.UpdateAt)
                .ThenByDescending(c => c.ConversationID);
        }
    }
}
