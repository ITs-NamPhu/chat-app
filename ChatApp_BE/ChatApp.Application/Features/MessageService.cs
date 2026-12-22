using ChatApp.Application.DTOs.Message;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.Share;
using System.Net;

namespace ChatApp.Application.Features
{
    public class MessageService : IMessageService
    {
        private const int MaxLimit = 50;
        private static readonly TimeSpan PresignedUploadExpiry = TimeSpan.FromMinutes(15);

        private readonly IConversation _conversationRepository;
        private readonly IMessageRepo _messageRepository;
        private readonly IMessageMapper _mapper;
        private readonly IChatHub _chatHub;
        private readonly IUnreadCountCache _unreadCountCache;

        private readonly IFileStorageService _fileStoreageService;
        public MessageService(
            IConversation conversationRepository,
            IMessageRepo messageRepository,
            IMessageMapper mapper,
            IChatHub chatHub,
            IUnreadCountCache unreadCountCache,
            IFileStorageService fileStorageService)
        {
            _conversationRepository = conversationRepository;
            _messageRepository = messageRepository;
            _mapper = mapper;
            _chatHub = chatHub;
            _unreadCountCache = unreadCountCache;
            _fileStoreageService = fileStorageService;
        }

        public async Task<MessageDTO> SendMessageAsync(long conversationId, MessageDTO message)
        {
            var content = message.Content?.Trim();
            if (string.IsNullOrEmpty(content))
            {
                throw new ArgumentException("Tin nhắn không được để trống.");
            }

            await EnsureMemberAsync(conversationId, message.SenderId);

            message.ConversationId = conversationId;
            message.Content = content;
            var entity = _mapper.ToMessageEntity(message);
            entity.CreatedAt = DateTime.UtcNow;

            var savedMessage = await _messageRepository.AddMessageAsync(entity);

            var savedDto = _mapper.ToMessageDTO(savedMessage);

            // lấy danh sách user trong conversation (có thể 1 hoặc nhiều) để broadcast
            var receiverIds = await _conversationRepository.getUserofConversation(conversationId);

            // tăng read unread count
            foreach (var receiverId in receiverIds.Where(id => id != message.SenderId))
            {
                await _unreadCountCache.IncrementAsync(receiverId, conversationId);
            }

            // Broadcast qua SignalR
            await _chatHub.SendMessage(receiverIds, savedDto);

            return savedDto;
        }

        public async Task<MessagePageResultDTO> GetMessagesAsync(
            long conversationId,
            long userId,
            int limit,
            DateTime? cursorCreatedAt,
            long? cursorMessageId,
            string direction = "older")
        {
            if (cursorCreatedAt.HasValue != cursorMessageId.HasValue)
            {
                throw new ArgumentException("Cursor không hợp lệ.");
            }

            var isNewer = string.Equals(direction, "newer", StringComparison.OrdinalIgnoreCase);
            if (isNewer && (!cursorCreatedAt.HasValue || !cursorMessageId.HasValue))
            {
                throw new ArgumentException("Cursor không hợp lệ.");
            }

            limit = Math.Clamp(limit, 1, MaxLimit);

            await EnsureMemberAsync(conversationId, userId);

            var cursorAtUtc = cursorCreatedAt.HasValue
                ? ToUtc(cursorCreatedAt.Value)
                : (DateTime?)null;

            // nếu load newer thì cursor phải có,
            // nếu load older thì cursor có thể null (load page đầu tiên)
            var messages = isNewer
                ? await _messageRepository.GetNewerPageAsync(
                    conversationId,
                    cursorAtUtc!.Value,
                    cursorMessageId!.Value,
                    limit + 1)
                : await _messageRepository.GetPageAsync(
                    conversationId,
                    cursorAtUtc,
                    cursorMessageId,
                    limit + 1);

            var hasMore = messages.Count > limit;

            // GetPageAsync/GetNewerPageAsync đều trả về danh sách giảm dần (mới nhất trước).
            // - Load older: lấy `limit` phần tử đầu (mới nhất trong lô cũ) -> cursor là phần tử cuối.
            // - Load newer: lấy `limit` phần tử cuối (gần cursor nhất) để không bỏ sót tin nhắn
            //   nằm giữa cursor và lô mới -> cursor là phần tử đầu (mới nhất đã load).
            var page = isNewer
                ? messages.Skip(Math.Max(0, messages.Count - limit)).ToList()
                : messages.Take(limit).ToList();
            var olderCursor = !isNewer && hasMore ? page[^1] : null;
            var newerCursor = isNewer && hasMore ? page[0] : null;

            return _mapper.ToPageResultDTO(
                page,
                !isNewer && hasMore,
                olderCursor,
                isNewer && hasMore,
                newerCursor);
        }

        public async Task<MessageSearchPageResultDTO> SearchMessagesAsync(
            long conversationId,
            long userId,
            string keyword,
            int limit,
            DateTime? cursorCreatedAt,
            long? cursorMessageId)
        {
            if (cursorCreatedAt.HasValue != cursorMessageId.HasValue)
            {
                throw new ArgumentException("Cursor không hợp lệ.");
            }

            var normalized = (keyword ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized.Length < 2)
            {
                throw new ArgumentException("Từ khóa tìm kiếm phải có ít nhất 2 ký tự.");
            }

            limit = Math.Clamp(limit, 1, MaxLimit);
            await EnsureMemberAsync(conversationId, userId);

            var cursorAtUtc = cursorCreatedAt.HasValue
                ? ToUtc(cursorCreatedAt.Value)
                : (DateTime?)null;

            var messages = await _messageRepository.SearchPageAsync(
                conversationId,
                normalized,
                cursorAtUtc,
                cursorMessageId,
                limit + 1);

            var hasMore = messages.Count > limit;
            var page = messages.Take(limit).ToList();
            var lastItem = hasMore ? page[^1] : null;
            var total = await _messageRepository.CountSearchAsync(conversationId, normalized);

            return _mapper.ToSearchPageResultDTO(page, hasMore, lastItem, total);
        }

        public async Task<MessageAroundResultDTO> GetMessagesAroundAsync(
            long conversationId,
            long userId,
            long messageId,
            int limit)
        {
            limit = Math.Clamp(limit, 1, MaxLimit);
            await EnsureMemberAsync(conversationId, userId);

            var target = await _messageRepository.GetByIdAsync(conversationId, messageId);
            if (target == null)
            {
                throw new KeyNotFoundException("Không tìm thấy tin nhắn.");
            }

            var before = limit / 2;
            var after = Math.Max(limit - before - 1, 0);

            // overfetch +1 mỗi phía để suy ra hasMore, tránh query probe/refetch
            var around = await _messageRepository.GetAroundAsync(
                conversationId,
                target.CreatedAt,
                target.MessageID,
                before + 1,
                after + 1);

            var targetIndex = around.FindIndex(m => m.MessageID == target.MessageID);
            if (targetIndex < 0)
            {
                around = new List<Message> { target };
                targetIndex = 0;
            }


            var newerSide = around.Take(targetIndex).ToList();
            var olderSide = around.Skip(targetIndex + 1).ToList();

            var hasMoreNewer = newerSide.Count > after;
            var hasMoreOlder = olderSide.Count > before;

            var keptNewer = hasMoreNewer
                ? newerSide.Skip(newerSide.Count - after).ToList()
                : newerSide;
            var keptOlder = olderSide.Take(before).ToList();

            var window = new List<Message>();
            window.AddRange(keptNewer);
            window.Add(around[targetIndex]);
            window.AddRange(keptOlder);

            var newest = window.FirstOrDefault();
            var oldest = window.LastOrDefault();

            return _mapper.ToAroundResultDTO(
                window,
                hasMoreOlder,
                oldest,
                hasMoreNewer,
                newest,
                target.MessageID);
        }

        public async Task<PresignedUploadResponse> GetPresignUpload(
            long userId,
            long conversationId,
            string fileName,
            string contentType,
            long fileSize
        )
        {
            await EnsureMemberAsync(conversationId, userId);

            var (normalizedType, ext) = MediaValidationRules.Validate(contentType, fileSize);
            var objectKey = $"chat/{conversationId}/{userId}/{Guid.NewGuid():N}{ext}";
            var uploadUrl = _fileStoreageService.CreateUploadPresignedUrl(
                objectKey,
                normalizedType,
                PresignedUploadExpiry);

            return new PresignedUploadResponse
            {
                UploadUrl = uploadUrl,
                ObjectKey = objectKey
            };
        }

        public Task<bool> ConfirmUpload(
            Guid RoomId,
            string ObjectKey,
            string OriginalFileName,
            string ContentType,
            long FileSize,
            IMessageService.MessageMediaType MediaType,
            string? Caption = null
        )
        {
            throw new NotSupportedException("Chưa hỗ trợ xác nhận upload.");
        }
        // đưa vào share 2 func dưới
        private async Task EnsureMemberAsync(long conversationId, long userId)
        {
            var conversation = await _conversationRepository.getConversationByUser(conversationId, userId);
            if (conversation == null)
            {
                throw new UnauthorizedAccessException("Người dùng không thuộc về cuộc trò chuyện này.");
            }
        }

        private static DateTime ToUtc(DateTime value) => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}


