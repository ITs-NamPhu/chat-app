using ChatApp.Application.DTOs.Conversation;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.InterfacesService;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;

namespace ChatApp.Application.Features
{
    public class ConversationService : IConversationService
    {
        private const int MaxLimit = 50;

        private readonly IConversation _conversationRepository;
        private readonly IUnreadCountCache _unreadCountCache;
        private readonly IUserRepo _userRepository;
        private readonly IConversationMapper _mapper;

        public ConversationService(
            IConversation conversationRepository,
            IUnreadCountCache unreadCountCache,
            IUserRepo userRepository,
            IConversationMapper mapper)
        {
            _conversationRepository = conversationRepository;
            _unreadCountCache = unreadCountCache;
            _userRepository = userRepository;
            _mapper = mapper;
        }

        public async Task<ConversationDTO> GetConversationById(long conversationId, long currentUserId)
        {
            var conversation = await _conversationRepository.GetConversationByIdAsync(conversationId);
            if (conversation == null)
            {
                throw new KeyNotFoundException("Cuộc hội thoại không tồn tại.");
            }

            return _mapper.ToConversationDTO(conversation, currentUserId);
        }

        public async Task<ConversationListItemDTO> GetConversationSummaryAsync(long conversationId, long currentUserId)
        {
            var conversation = await _conversationRepository.GetConversationByIdAsync(conversationId);
            if (conversation == null)
            {
                throw new KeyNotFoundException("Cuộc hội thoại không tồn tại.");
            }

            if (conversation.ConversationMembers == null ||
                !conversation.ConversationMembers.Any(member => member.UserID == currentUserId))
            {
                throw new UnauthorizedAccessException("Người dùng không thuộc về cuộc trò chuyện này.");
            }

            var unreadCounts = await GetUnreadCountsAsync(currentUserId, new[] { conversationId });
            return MapToListItem(conversation, currentUserId, unreadCounts);
        }

        public async Task<ConversationRecentResultDTO> GetRecentConversationsAsync(
            long userId,
            int limit,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId)
        {
            if (cursorUpdatedAt.HasValue != cursorConversationId.HasValue)
            {
                throw new ArgumentException("Cursor không hợp lệ.");
            }

            limit = Math.Clamp(limit, 1, MaxLimit);
            var cursorAtUtc = cursorUpdatedAt.HasValue ? ToUtc(cursorUpdatedAt.Value) : (DateTime?)null;

            // truy vấn danh sách conversation theo userId, cursor và limit
            // lấy dư 1 bản để biết trang sau còn dữ liệu hay không
            var conversations = await _conversationRepository.GetRecentPageAsync(
                userId,
                cursorAtUtc,
                cursorConversationId,
                limit + 1);

            var hasMore = conversations.Count > limit;
            var page = conversations.Take(limit).ToList();

            // lấy số lượng tin nhắn chưa đọc cho từng conversation

            var unreadCounts = await GetUnreadCountsAsync(
                userId,
                page.Select(conversation => conversation.ConversationID).Distinct().ToList());

            var items = page.Select(conversation => MapToListItem(conversation, userId, unreadCounts)).ToList();

            // lấy phần tử cuối cùng của trang để làm cursor cho trang tiếp theo
            var lastItem = hasMore ? page[^1] : null;

            return _mapper.ToRecentResultDTO(items, hasMore, lastItem);
        }

        // Hàm search conversation/stranger theo tham số truyền vào.
        // convName = true => search nhóm, fullName = true => search chat 1-1, stranger = true => search người lạ.
        public async Task<ConversationSearchResultDTO> SearchConversationsAsync(
            long userId,
            string? keyWord,
            bool convName,
            bool fullName,
            bool stranger,
            int limit,
            DateTime? cursorUpdatedAt,
            long? cursorConversationId,
            long? cursorUserId)
        {
            if (cursorUpdatedAt.HasValue != cursorConversationId.HasValue)
            {
                throw new ArgumentException("Cursor không hợp lệ.");
            }

            if (cursorUserId.HasValue && !stranger)
            {
                throw new ArgumentException("cursorUserId chỉ dùng khi stranger = true.");
            }

            if (string.IsNullOrWhiteSpace(keyWord.Trim()))
            {
                throw new ArgumentException("keyWord không được để trống.");
            }

            limit = Math.Clamp(limit, 1, MaxLimit);

            var cursorAtUtc = cursorUpdatedAt.HasValue ? ToUtc(cursorUpdatedAt.Value) : (DateTime?)null;
            var normalizedKeyword = keyWord.Trim();

            if (stranger)
            {
                var users = await _conversationRepository.SearchStrangerUsersAsync(
                    userId,
                    normalizedKeyword,
                    cursorUserId,
                    limit + 1);

                var hasMoreUsers = users.Count > limit;
                var userPage = users.Take(limit).ToList();

                var userItems = userPage.Select(user => _mapper.ToSearchItemDTO(user)).ToList();

                var lastUser = hasMoreUsers ? userPage[^1] : null;
                return _mapper.ToStrangerSearchResultDTO(userItems, hasMoreUsers, lastUser);
            }

            List<Conversation> conversations;
            if (convName)
            {
                conversations = await _conversationRepository.SearchGroupConversationsByNameAsync(
                    userId,
                    normalizedKeyword,
                    cursorAtUtc,
                    cursorConversationId,
                    limit + 1);
            }
            else if (fullName)
            {
                conversations = await _conversationRepository.SearchDirectConversationsByFullNameAsync(
                    userId,
                    normalizedKeyword,
                    cursorAtUtc,
                    cursorConversationId,
                    limit + 1);
            }
            else
            {
                throw new ArgumentException("Cần chọn convName, fullName hoặc stranger.");
            }

            var hasMore = conversations.Count > limit;
            var page = conversations.Take(limit).ToList();

            var items = page.Select(conversation => _mapper.ToSearchItemDTO(conversation, userId)).ToList();

            var lastItem = hasMore ? page[^1] : null;
            return _mapper.ToConversationSearchResultDTO(items, hasMore, lastItem);
        }


        /*
        Các method private bên dưới được sử dụng để hỗ trợ các phương thức trên.
        1. GetUnreadCountsAsync: input(userId , list conversationId) 
        -> get unread counts cho từng conversation. Cache miss -> truy vấn db.

        2. MapToListItem: ánh xạ object Conversation -> object ConversationListItemDTO, bao gồm thông tin về cuộc trò chuyện, số lượng tin nhắn chưa đọc, và thông tin về tin nhắn cuối cùng trong cuộc trò chuyện.
        3. ResolveName và ResolveAvatar: get name, avatar cho conversation
        4. ToUtc: Parse DateTime -> UTC, 
        thời điểm xử lý nhất quán
        */
        private async Task<Dictionary<long, int>> GetUnreadCountsAsync(long userId, IReadOnlyCollection<long> conversationIds)
        {
            var result = new Dictionary<long, int>();
            if (conversationIds.Count == 0)
            {
                return result;
            }

            var cached = await _unreadCountCache.GetManyAsync(userId, conversationIds);
            foreach (var entry in cached)
            {
                result[entry.Key] = entry.Value;
            }

            // kiểm tra cache có bị mất unread count cho conversation nào không,
            // => nếu có thì truy vấn database để lấy và cập nhật cache
            var missingIds = conversationIds.Where(id => !cached.ContainsKey(id)).Distinct().ToList();
            if (missingIds.Count == 0)
            {
                return result;
            }


            var computed = await _conversationRepository.CountUnreadByConversationIdsAsync(userId, missingIds);
            var toCache = new Dictionary<long, int>();
            foreach (var id in missingIds)
            {
                var count = computed.GetValueOrDefault(id);
                result[id] = count;
                toCache[id] = count;
            }

            await _unreadCountCache.SetManyAsync(userId, toCache);
            return result;
        }

        private ConversationListItemDTO MapToListItem(
            Conversation conversation,
            long userId,
            IReadOnlyDictionary<long, int> unreadCounts)
        {
            return _mapper.ToConversationListItemDTO(conversation, userId, unreadCounts);
        }

        // Tạo hoặc lấy hội thoại 1-1 với người lạ.
        public async Task<ConversationListItemDTO> CreateOrGetDirectConversationAsync(long currentUserId, long targetUserId)
        {
            if (currentUserId == targetUserId)
            {
                throw new ArgumentException("Không thể tạo hội thoại với chính mình.");
            }

            // Kiểm tra user đích có tồn tại.
            var targetUser = await _userRepository.GetUserByIdAsync(targetUserId);
            if (targetUser == null)
            {
                throw new KeyNotFoundException("Người dùng không tồn tại.");
            }

            // Nếu đã có hội thoại 1-1 thì trả về, chưa có thì tạo mới.
            var existing = await _conversationRepository.GetDirectConversationBetweenUsersAsync(currentUserId, targetUserId);
            var conversation = existing ?? await _conversationRepository.AddDirectConversationAsync(currentUserId, targetUserId);

            var unreadCounts = await GetUnreadCountsAsync(currentUserId, new[] { conversation.ConversationID });
            return MapToListItem(conversation, currentUserId, unreadCounts);
        }

        private static DateTime ToUtc(DateTime value) => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}
