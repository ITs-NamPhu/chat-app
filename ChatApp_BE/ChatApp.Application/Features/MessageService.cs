using ChatApp.Application.DTOs.Message;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.Share;
using ChatApp.Domain.Enums;
using System.Net;

namespace ChatApp.Application.Features
{
    public class MessageService : IMessageService
    {
        private const int MaxLimit = 50;
        private const int MaxMediaUrlRefreshBatch = 100;
        private static readonly TimeSpan PresignedUploadExpiry = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan MediaUrlExpiry = TimeSpan.FromMinutes(15);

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
            entity.MessageType = MessageType.Text;
            entity.CreatedAt = DateTime.UtcNow;

            return await FinalizeAndBroadcastAsync(conversationId, message.SenderId, entity);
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

            var result = _mapper.ToPageResultDTO(
                page,
                !isNewer && hasMore,
                olderCursor,
                isNewer && hasMore,
                newerCursor);
            ResolveMediaUrls(result.Items);
            return result;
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

            var result = _mapper.ToSearchPageResultDTO(page, hasMore, lastItem, total);
            ResolveMediaUrls(result.Items);
            return result;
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

            var result = _mapper.ToAroundResultDTO(
                window,
                hasMoreOlder,
                oldest,
                hasMoreNewer,
                newest,
                target.MessageID);
            ResolveMediaUrls(result.Items);
            return result;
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
            var objectKey = $"temp/chat/{conversationId}/{userId}/{Guid.NewGuid():N}{ext}";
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

        public async Task<MessageDTO> ConfirmUpload(
            long userId,
            long conversationId,
            ConfirmAndSendMediaMessageRequest request
        )
        {
            await EnsureMemberAsync(conversationId, userId);

            if (string.IsNullOrWhiteSpace(request.ObjectKey))
            {
                throw new ArgumentException("ObjectKey không được để trống.");
            }

            var expectedPrefix = $"temp/chat/{conversationId}/{userId}/";
            if (!request.ObjectKey.StartsWith(expectedPrefix, StringComparison.Ordinal)
                || request.ObjectKey.Contains("..")
                || request.ObjectKey.Length <= expectedPrefix.Length)
            {
                throw new ArgumentException("ObjectKey không hợp lệ hoặc không thuộc quyền sở hữu.");
            }

            var originalFileName = (request.OriginalFileName ?? string.Empty).Trim();
            if (originalFileName.Length > 255)
            {
                throw new ArgumentException("Tên file vượt quá độ dài cho phép.");
            }

            if (!TryParseMediaType(request.MediaType, out var mediaType))
            {
                throw new ArgumentException("Loại media không hợp lệ.");
            }

            var (normalizedContentType, normalizedExtension) =
                MediaValidationRules.Validate(request.ContentType, request.FileSize);
            var expectedMediaType = normalizedContentType.StartsWith("image/", StringComparison.Ordinal)
                ? MessageType.Image
                : normalizedContentType.StartsWith("video/", StringComparison.Ordinal)
                    ? MessageType.Video
                    : MessageType.File;
            if (mediaType != expectedMediaType)
            {
                throw new ArgumentException("Loại media không khớp với Content-Type.");
            }

            var fileName = request.ObjectKey[expectedPrefix.Length..];
            if (fileName.Contains('/')
                || fileName.Length <= normalizedExtension.Length
                || !fileName.EndsWith(normalizedExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Phần mở rộng của ObjectKey không khớp với Content-Type.");
            }

            if (!await _fileStoreageService.ExistsAsync(request.ObjectKey))
            {
                throw new KeyNotFoundException("File chưa tồn tại trên storage, vui lòng upload lại.");
            }

            var actualSize = await _fileStoreageService.GetSizeAsync(request.ObjectKey);
            try
            {
                MediaValidationRules.Validate(request.ContentType, actualSize);
            }
            catch (ArgumentException)
            {
                await _fileStoreageService.DeleteAsync(request.ObjectKey);
                throw;
            }

            var destinationFolder = $"chat/{conversationId}/{mediaType.ToString().ToLowerInvariant()}";
            var finalKey = await _fileStoreageService.MoveFromTempAsync(request.ObjectKey, destinationFolder);

            var entity = new Message
            {
                ConversationId = conversationId,
                SenderId = userId,
                Content = string.IsNullOrWhiteSpace(request.Caption) ? null : request.Caption.Trim(),
                MessageType = mediaType,
                MediaUrl = finalKey,
                OriginalFileName = originalFileName,
                CreatedAt = DateTime.UtcNow
            };

            return await FinalizeAndBroadcastAsync(conversationId, userId, entity);
        }

        public async Task<List<RefreshedMediaUrlDTO>> RefreshMediaUrlsAsync(
            long userId,
            long conversationId,
            IEnumerable<long>? messageIds)
        {
            await EnsureMemberAsync(conversationId, userId);

            var ids = (messageIds ?? Enumerable.Empty<long>())
                .Where(id => id > 0)
                .Distinct()
                .ToList();
            if (ids.Count == 0)
            {
                return new List<RefreshedMediaUrlDTO>();
            }

            if (ids.Count > MaxMediaUrlRefreshBatch)
            {
                throw new ArgumentException($"Tối đa {MaxMediaUrlRefreshBatch} tin nhắn mỗi lần làm mới URL.");
            }

            var messages = await _messageRepository.GetByIdsAsync(conversationId, ids);
            var expiresAt = DateTime.UtcNow.Add(MediaUrlExpiry);

            return messages
                .Where(message => !string.IsNullOrWhiteSpace(message.MediaUrl))
                .Select(message => new RefreshedMediaUrlDTO
                {
                    MessageId = message.MessageID,
                    MediaUrl = _fileStoreageService.CreateDownloadPresignedUrl(message.MediaUrl!, MediaUrlExpiry),
                    ExpiresAt = expiresAt
                })
                .ToList();
        }

        private async Task<MessageDTO> FinalizeAndBroadcastAsync(long conversationId, long senderId, Message entity)
        {
            var savedMessage = await _messageRepository.AddMessageAsync(entity);

            var savedDto = _mapper.ToMessageDTO(savedMessage);
            ResolveMediaUrls(new[] { savedDto });

            // lấy danh sách user trong conversation (có thể 1 hoặc nhiều) để broadcast
            var receiverIds = await _conversationRepository.getUserofConversation(conversationId);

            // tăng read unread count
            foreach (var receiverId in receiverIds.Where(id => id != senderId))
            {
                await _unreadCountCache.IncrementAsync(receiverId, conversationId);
            }

            // Broadcast qua SignalR
            await _chatHub.SendMessage(receiverIds, savedDto);

            return savedDto;
        }

        private static bool TryParseMediaType(string? value, out MessageType mediaType)
        {
            switch (value?.Trim().ToLowerInvariant())
            {
                case "image":
                    mediaType = MessageType.Image;
                    return true;
                case "video":
                    mediaType = MessageType.Video;
                    return true;
                case "file":
                    mediaType = MessageType.File;
                    return true;
                default:
                    mediaType = MessageType.Text;
                    return false;
            }
        }

        private void ResolveMediaUrls(IEnumerable<MessageDTO> messages)
        {
            var expiresAt = DateTime.UtcNow.Add(MediaUrlExpiry);
            foreach (var dto in messages)
            {
                if (!string.IsNullOrWhiteSpace(dto.MediaUrl))
                {
                    dto.MediaUrl = _fileStoreageService.CreateDownloadPresignedUrl(dto.MediaUrl!, MediaUrlExpiry);
                    dto.MediaUrlExpiresAt = expiresAt;
                }
            }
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


