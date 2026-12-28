using ChatApp.Application.DTOs.Message;
using ChatApp.Application.Features;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.Mappings;
using ChatApp.Application.Share;
using ChatApp.Domain.Enums;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using Moq;

namespace ChatApp.Tests;

public class MessageServiceTests
{
    private static IMessageMapper CreateMapper() => new MessageMapper();

    private static MessageService CreateService(
        Mock<IConversation> conversationRepository,
        Mock<IMessageRepo> messageRepository,
        Mock<IFileStorageService>? storage = null)
    {
        var chatHub = new Mock<IChatHub>();
        var unreadCache = new Mock<IUnreadCountCache>();
        storage ??= new Mock<IFileStorageService>();
        return new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            chatHub.Object,
            unreadCache.Object,
            storage.Object);
    }

    private static Mock<IConversation> CreateConversationRepository(
        long conversationId = 10,
        long userId = 1,
        bool isMember = true)
    {
        var repository = new Mock<IConversation>();
        repository
            .Setup(r => r.getConversationByUser(conversationId, userId))
            .ReturnsAsync(isMember ? new Conversation { ConversationID = conversationId } : null!);
        return repository;
    }

    private static List<Message> CreateMessages(int count, DateTime newestAt)
    {
        return Enumerable.Range(0, count)
            .Select(index => new Message
            {
                MessageID = 1000 - index,
                ConversationId = 10,
                SenderId = 2,
                Content = $"message-{index}",
                CreatedAt = newestAt.AddMinutes(-index)
            })
            .ToList();
    }

    private static ConfirmAndSendMediaMessageRequest ValidMediaRequest() => new()
    {
        ObjectKey = "temp/chat/10/1/abc.jpg",
        OriginalFileName = "photo.jpg",
        ContentType = "image/jpeg",
        FileSize = 1024,
        MediaType = "Image",
        Caption = "  hi  "
    };

    private static Mock<IConversation> CreateMediaConversationRepository()
    {
        var repository = CreateConversationRepository(10, 1, true);
        repository.Setup(r => r.getUserofConversation(10)).ReturnsAsync(new List<long> { 1, 2, 3 });
        return repository;
    }

    private static void CompleteCreatedMessage(Message message)
    {
        message.MessageID = 77;
        message.CreatedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        message.User = new User { UserID = 1, FullName = "Nguyễn Văn A" };
    }

    [Fact]
    public async Task ConfirmUpload_persists_media_message_and_uses_shared_broadcast_flow()
    {
        var conversationRepository = CreateMediaConversationRepository();
        Message? capturedEntity = null;
        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.AddMessageAsync(It.IsAny<Message>())).ReturnsAsync((Message message) =>
        {
            capturedEntity = message;
            CompleteCreatedMessage(message);
            return message;
        });

        MessageDTO? broadcasted = null;
        IReadOnlyCollection<long>? receiverIds = null;
        var chatHub = new Mock<IChatHub>();
        chatHub.Setup(h => h.SendMessage(It.IsAny<IEnumerable<long>>(), It.IsAny<MessageDTO>()))
            .Callback<IEnumerable<long>, MessageDTO>((ids, dto) => { receiverIds = ids.ToList(); broadcasted = dto; })
            .Returns(Task.CompletedTask);

        var unreadCache = new Mock<IUnreadCountCache>();
        unreadCache.Setup(c => c.IncrementAsync(It.IsAny<long>(), It.IsAny<long>())).Returns(Task.CompletedTask);

        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.ExistsAsync("temp/chat/10/1/abc.jpg", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        storage.Setup(s => s.GetSizeAsync("temp/chat/10/1/abc.jpg", It.IsAny<CancellationToken>())).ReturnsAsync(1024);
        storage.Setup(s => s.MoveFromTempAsync("temp/chat/10/1/abc.jpg", "chat/10/image", It.IsAny<CancellationToken>()))
            .ReturnsAsync("chat/10/image/abc.jpg");
        storage.Setup(s => s.CreateDownloadPresignedUrl("chat/10/image/abc.jpg", It.IsAny<TimeSpan>()))
            .Returns("https://s3/view");

        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            chatHub.Object,
            unreadCache.Object,
            storage.Object);

        var result = await service.ConfirmUpload(1, 10, ValidMediaRequest());

        Assert.NotNull(capturedEntity);
        Assert.Equal(10, capturedEntity!.ConversationId);
        Assert.Equal(1, capturedEntity.SenderId);
        Assert.Equal("hi", capturedEntity.Content);
        Assert.Equal(MessageType.Image, capturedEntity.MessageType);
        Assert.Equal("chat/10/image/abc.jpg", capturedEntity.MediaUrl);
        Assert.Equal("photo.jpg", capturedEntity.OriginalFileName);

        storage.Verify(
            s => s.MoveFromTempAsync("temp/chat/10/1/abc.jpg", "chat/10/image", It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Equal(new long[] { 1, 2, 3 }, receiverIds);
        Assert.NotNull(broadcasted);
        Assert.Equal(77, broadcasted!.Id);
        Assert.Equal("hi", broadcasted.Content);
        Assert.Equal("https://s3/view", broadcasted.MediaUrl);
        Assert.Equal("photo.jpg", broadcasted.OriginalFileName);
        Assert.Equal(77, result.Id);
        Assert.Equal("https://s3/view", result.MediaUrl);
        Assert.Equal("photo.jpg", result.OriginalFileName);
        unreadCache.Verify(c => c.IncrementAsync(1, 10), Times.Never);
        unreadCache.Verify(c => c.IncrementAsync(2, 10), Times.Once);
        unreadCache.Verify(c => c.IncrementAsync(3, 10), Times.Once);
    }

    [Fact]
    public async Task ConfirmUpload_rejects_non_member_before_storage()
    {
        var conversationRepository = CreateConversationRepository(10, 1, false);
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.ConfirmUpload(1, 10, ValidMediaRequest()));

        storage.Verify(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        storage.Verify(s => s.GetSizeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        storage.Verify(s => s.MoveFromTempAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        storage.Verify(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmUpload_rejects_forged_object_key()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        var wrongOwner = ValidMediaRequest();
        wrongOwner.ObjectKey = "temp/chat/10/2/abc.jpg";
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, wrongOwner));

        var traversal = ValidMediaRequest();
        traversal.ObjectKey = "temp/chat/10/1/../2/abc.jpg";
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, traversal));

        var leadingSlash = ValidMediaRequest();
        leadingSlash.ObjectKey = "/temp/chat/10/1/abc.jpg";
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, leadingSlash));

        storage.Verify(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmUpload_rejects_media_type_content_type_mismatch()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        var fileWithImage = ValidMediaRequest();
        fileWithImage.MediaType = "File";
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, fileWithImage));

        var videoWithImage = ValidMediaRequest();
        videoWithImage.MediaType = "Video";
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, videoWithImage));

        storage.Verify(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmUpload_rejects_object_key_extension_mismatch()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        var request = ValidMediaRequest();
        request.ObjectKey = "temp/chat/10/1/abc.png";
        request.ContentType = "image/jpeg";
        request.MediaType = "Image";

        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, request));

        storage.Verify(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmUpload_rejects_numeric_media_type()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        var request = ValidMediaRequest();
        request.MediaType = "1";

        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, request));

        storage.Verify(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmUpload_rejects_nested_or_empty_file_name_in_object_key()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        var nested = ValidMediaRequest();
        nested.ObjectKey = "temp/chat/10/1/sub/abc.jpg";
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, nested));

        var noName = ValidMediaRequest();
        noName.ObjectKey = "temp/chat/10/1/.jpg";
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, noName));

        storage.Verify(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmUpload_accepts_lowercase_media_type()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.AddMessageAsync(It.IsAny<Message>())).ReturnsAsync((Message message) =>
        {
            CompleteCreatedMessage(message);
            return message;
        });
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.ExistsAsync("temp/chat/10/1/abc.jpg", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        storage.Setup(s => s.GetSizeAsync("temp/chat/10/1/abc.jpg", It.IsAny<CancellationToken>())).ReturnsAsync(1024);
        storage.Setup(s => s.MoveFromTempAsync("temp/chat/10/1/abc.jpg", "chat/10/image", It.IsAny<CancellationToken>()))
            .ReturnsAsync("chat/10/image/abc.jpg");
        storage.Setup(s => s.CreateDownloadPresignedUrl("chat/10/image/abc.jpg", It.IsAny<TimeSpan>()))
            .Returns("https://s3/view");
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);
        var request = ValidMediaRequest();
        request.MediaType = "image";

        var result = await service.ConfirmUpload(1, 10, request);

        Assert.Equal("https://s3/view", result.MediaUrl);
        messageRepository.Verify(r => r.AddMessageAsync(It.IsAny<Message>()), Times.Once);
    }

    [Fact]
    public async Task ConfirmUpload_throws_when_temp_file_missing()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.ConfirmUpload(1, 10, ValidMediaRequest()));

        storage.Verify(s => s.MoveFromTempAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        messageRepository.Verify(r => r.AddMessageAsync(It.IsAny<Message>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmUpload_deletes_temp_when_actual_size_is_zero()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        storage.Setup(s => s.GetSizeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(0);
        storage.Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ConfirmUpload(1, 10, ValidMediaRequest()));

        storage.Verify(s => s.DeleteAsync("temp/chat/10/1/abc.jpg", It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(s => s.MoveFromTempAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        messageRepository.Verify(r => r.AddMessageAsync(It.IsAny<Message>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmUpload_deletes_temp_when_actual_size_exceeds_limit()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        storage.Setup(s => s.GetSizeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MediaValidationRules.MaxImageBytes + 1);
        storage.Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ConfirmUpload(1, 10, ValidMediaRequest()));

        storage.Verify(s => s.DeleteAsync("temp/chat/10/1/abc.jpg", It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(s => s.MoveFromTempAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        messageRepository.Verify(r => r.AddMessageAsync(It.IsAny<Message>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmUpload_rejects_invalid_or_text_media_type()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        var textRequest = ValidMediaRequest();
        textRequest.MediaType = "Text";
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, textRequest));

        var unknownRequest = ValidMediaRequest();
        unknownRequest.MediaType = "unknown";
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, unknownRequest));

        var systemRequest = ValidMediaRequest();
        systemRequest.MediaType = "System";
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, systemRequest));

        storage.Verify(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmUpload_rejects_overlong_original_file_name()
    {
        var conversationRepository = CreateMediaConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);

        var request = ValidMediaRequest();
        request.OriginalFileName = new string('a', 256);

        await Assert.ThrowsAsync<ArgumentException>(() => service.ConfirmUpload(1, 10, request));

        storage.Verify(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendMessageAsync_broadcasts_saved_message_to_all_conversation_members()
    {
        var conversationRepository = new Mock<IConversation>();
        conversationRepository.Setup(r => r.getConversationByUser(10, 1)).ReturnsAsync(new Conversation { ConversationID = 10 });
        conversationRepository.Setup(r => r.getUserofConversation(10)).ReturnsAsync(new List<long> { 1, 2, 3 });

        var createdAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.AddMessageAsync(It.IsAny<Message>())).ReturnsAsync((Message message) =>
        {
            message.MessageID = 99;
            message.CreatedAt = createdAt;
            return message;
        });

        MessageDTO? broadcasted = null;
        IReadOnlyCollection<long>? receiverIds = null;
        var chatHub = new Mock<IChatHub>();
        chatHub.Setup(h => h.SendMessage(It.IsAny<IEnumerable<long>>(), It.IsAny<MessageDTO>()))
            .Callback<IEnumerable<long>, MessageDTO>((ids, dto) => { receiverIds = ids.ToList(); broadcasted = dto; })
            .Returns(Task.CompletedTask);

        var unreadCache = new Mock<IUnreadCountCache>();
        unreadCache.Setup(c => c.IncrementAsync(It.IsAny<long>(), It.IsAny<long>())).Returns(Task.CompletedTask);

        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(conversationRepository.Object, messageRepository.Object, CreateMapper(), chatHub.Object, unreadCache.Object, storage.Object);
        var result = await service.SendMessageAsync(10, new MessageDTO { ConversationId = 10, SenderId = 1, Content = "  hello  " });

        Assert.Equal(new long[] { 1, 2, 3 }, receiverIds);
        Assert.NotNull(broadcasted);
        Assert.Equal(99, broadcasted!.Id);
        Assert.Equal("hello", broadcasted.Content);
        Assert.Equal(createdAt, broadcasted.Timestamp);
        Assert.Equal(99, result.Id);
    }

    [Fact]
    public async Task SendMessageAsync_increments_unread_cache_for_receivers_except_sender()
    {
        var conversationRepository = new Mock<IConversation>();
        conversationRepository.Setup(r => r.getConversationByUser(10, 1)).ReturnsAsync(new Conversation { ConversationID = 10 });
        conversationRepository.Setup(r => r.getUserofConversation(10)).ReturnsAsync(new List<long> { 1, 2, 3 });

        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.AddMessageAsync(It.IsAny<Message>())).ReturnsAsync((Message message) =>
        {
            message.MessageID = 42;
            message.CreatedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            return message;
        });

        var chatHub = new Mock<IChatHub>();
        chatHub.Setup(h => h.SendMessage(It.IsAny<IEnumerable<long>>(), It.IsAny<MessageDTO>())).Returns(Task.CompletedTask);
        var unreadCache = new Mock<IUnreadCountCache>();
        unreadCache.Setup(c => c.IncrementAsync(It.IsAny<long>(), It.IsAny<long>())).Returns(Task.CompletedTask);

        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(conversationRepository.Object, messageRepository.Object, CreateMapper(), chatHub.Object, unreadCache.Object, storage.Object);
        await service.SendMessageAsync(10, new MessageDTO { ConversationId = 10, SenderId = 1, Content = "hi" });

        unreadCache.Verify(c => c.IncrementAsync(1, 10), Times.Never);
        unreadCache.Verify(c => c.IncrementAsync(2, 10), Times.Once);
        unreadCache.Verify(c => c.IncrementAsync(3, 10), Times.Once);
    }

    [Fact]
    public async Task SendMessageAsync_returns_sender_name_from_sender_full_name()
    {
        var conversationRepository = new Mock<IConversation>();
        conversationRepository.Setup(r => r.getConversationByUser(10, 7)).ReturnsAsync(new Conversation { ConversationID = 10 });
        conversationRepository.Setup(r => r.getUserofConversation(10)).ReturnsAsync(new List<long> { 7 });

        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.AddMessageAsync(It.IsAny<Message>())).ReturnsAsync((Message message) =>
        {
            message.MessageID = 12;
            message.CreatedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            message.User = new User { UserID = 7, FullName = "Trần B" };
            return message;
        });

        var chatHub = new Mock<IChatHub>();
        chatHub.Setup(h => h.SendMessage(It.IsAny<IEnumerable<long>>(), It.IsAny<MessageDTO>())).Returns(Task.CompletedTask);
        var unreadCache = new Mock<IUnreadCountCache>();

        var storage = new Mock<IFileStorageService>();
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            chatHub.Object,
            unreadCache.Object,
            storage.Object);

        var result = await service.SendMessageAsync(10, new MessageDTO { ConversationId = 10, SenderId = 7, Content = "hi" });

        Assert.Equal("Trần B", result.SenderName);
    }

    [Fact]
    public async Task GetMessagesAsync_returns_latest_page_with_next_cursor()
    {
        var newestAt = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var messages = CreateMessages(21, newestAt);
        var conversationRepository = CreateConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.GetPageAsync(10, null, null, 21)).ReturnsAsync(messages);

        var service = CreateService(conversationRepository, messageRepository);
        var result = await service.GetMessagesAsync(10, 1, 20, null, null);

        Assert.Equal(20, result.Items.Count);
        Assert.Equal(1000, result.Items[0].Id);
        Assert.True(result.HasMore);
        Assert.Equal(messages[19].CreatedAt.ToString("O"), result.NextCursorCreatedAt);
        Assert.Equal(messages[19].MessageID, result.NextCursorMessageId);
        messageRepository.Verify(r => r.GetPageAsync(10, null, null, 21), Times.Once);
    }

    [Fact]
    public async Task GetMessagesAsync_newer_direction_uses_newer_repo_and_cursor()
    {
        var cursorAt = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);
        var newestAt = new DateTime(2026, 12, 3, 9, 30, 0, DateTimeKind.Utc);
        var messages = new List<Message>
        {
            new() { MessageID = 20, ConversationId = 10, SenderId = 2, Content = "newest", CreatedAt = newestAt.AddMinutes(1) },
            new() { MessageID = 11, ConversationId = 10, SenderId = 2, Content = "edge", CreatedAt = newestAt }
        };
        var conversationRepository = CreateConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.GetNewerPageAsync(10, cursorAt, 10, 2)).ReturnsAsync(messages);

        var service = CreateService(conversationRepository, messageRepository);
        var result = await service.GetMessagesAsync(10, 1, 1, cursorAt, 10, "newer");

        // Lô newer phải trả về tin nhắn gần cursor nhất (id 11), không phải tin mới nhất (id 20);
        // tin 20 là phần tử "peek" dùng để báo còn tin mới hơn ở lần load kế tiếp.
        Assert.Single(result.Items);
        Assert.Equal(11, result.Items[0].Id);
        Assert.True(result.HasMoreNewer);
        Assert.False(result.HasMore);
        Assert.Equal(newestAt.ToString("O"), result.NextCursorCreatedAtNewer);
        Assert.Equal(11, result.NextCursorMessageIdNewer);
        messageRepository.Verify(r => r.GetNewerPageAsync(10, cursorAt, 10, 2), Times.Once);
        messageRepository.Verify(r => r.GetPageAsync(It.IsAny<long>(), It.IsAny<DateTime?>(), It.IsAny<long?>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetMessagesAsync_rejects_cursor_with_only_one_component()
    {
        var conversationRepository = CreateConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var service = CreateService(conversationRepository, messageRepository);
        var cursorAt = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetMessagesAsync(10, 1, 20, cursorAt, null));
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetMessagesAsync(10, 1, 20, null, 500));
        messageRepository.Verify(r => r.GetPageAsync(It.IsAny<long>(), It.IsAny<DateTime?>(), It.IsAny<long?>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task SearchMessagesAsync_returns_matches_with_total_and_cursor()
    {
        var conversationRepository = CreateConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var newestAt = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var messages = CreateMessages(3, newestAt);
        messageRepository.Setup(r => r.SearchPageAsync(10, "hello", null, null, 21)).ReturnsAsync(messages);
        messageRepository.Setup(r => r.CountSearchAsync(10, "hello")).ReturnsAsync(42);

        var service = CreateService(conversationRepository, messageRepository);
        var result = await service.SearchMessagesAsync(10, 1, "  HeLLo  ", 20, null, null);

        Assert.Equal(3, result.Items.Count);
        Assert.Equal(42, result.Total);
        Assert.False(result.HasMore);
        messageRepository.Verify(r => r.SearchPageAsync(10, "hello", null, null, 21), Times.Once);
    }

    [Fact]
    public async Task SearchMessagesAsync_rejects_short_keyword()
    {
        var conversationRepository = CreateConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        var service = CreateService(conversationRepository, messageRepository);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SearchMessagesAsync(10, 1, "a", 20, null, null));
        messageRepository.Verify(r => r.SearchPageAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<DateTime?>(), It.IsAny<long?>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetMessagesAroundAsync_returns_window_and_target()
    {
        var conversationRepository = CreateConversationRepository();
        var target = new Message { MessageID = 50, ConversationId = 10, SenderId = 2, Content = "target", CreatedAt = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc) };
        var around = new List<Message>
        {
            new() { MessageID = 51, ConversationId = 10, SenderId = 2, Content = "newer", CreatedAt = target.CreatedAt.AddMinutes(1) },
            target,
            new() { MessageID = 49, ConversationId = 10, SenderId = 2, Content = "older", CreatedAt = target.CreatedAt.AddMinutes(-1) }
        };

        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.GetByIdAsync(10, 50)).ReturnsAsync(target);
        messageRepository.Setup(r => r.GetAroundAsync(10, target.CreatedAt, 50, 11, 10)).ReturnsAsync(around);

        var service = CreateService(conversationRepository, messageRepository);
        var result = await service.GetMessagesAroundAsync(10, 1, 50, 20);

        Assert.Equal(50, result.TargetMessageId);
        Assert.Equal(3, result.Items.Count);
        Assert.False(result.HasMore);
        Assert.False(result.HasMoreNewer);
        messageRepository.Verify(r => r.GetPageAsync(It.IsAny<long>(), It.IsAny<DateTime?>(), It.IsAny<long?>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetMessagesAroundAsync_overfetch_sets_has_more_flags()
    {
        var conversationRepository = CreateConversationRepository();
        var target = new Message { MessageID = 50, ConversationId = 10, SenderId = 2, Content = "target", CreatedAt = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc) };
        var around = new List<Message>
        {
            new() { MessageID = 53, ConversationId = 10, SenderId = 2, Content = "n2", CreatedAt = target.CreatedAt.AddMinutes(3) },
            new() { MessageID = 52, ConversationId = 10, SenderId = 2, Content = "n1", CreatedAt = target.CreatedAt.AddMinutes(2) },
            new() { MessageID = 51, ConversationId = 10, SenderId = 2, Content = "n0", CreatedAt = target.CreatedAt.AddMinutes(1) },
            target,
            new() { MessageID = 49, ConversationId = 10, SenderId = 2, Content = "o0", CreatedAt = target.CreatedAt.AddMinutes(-1) },
            new() { MessageID = 48, ConversationId = 10, SenderId = 2, Content = "o1", CreatedAt = target.CreatedAt.AddMinutes(-2) },
            new() { MessageID = 47, ConversationId = 10, SenderId = 2, Content = "o2", CreatedAt = target.CreatedAt.AddMinutes(-3) },
            new() { MessageID = 46, ConversationId = 10, SenderId = 2, Content = "o3", CreatedAt = target.CreatedAt.AddMinutes(-4) }
        };
        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.GetByIdAsync(10, 50)).ReturnsAsync(target);
        messageRepository.Setup(r => r.GetAroundAsync(10, target.CreatedAt, 50, 4, 3)).ReturnsAsync(around);
        var service = CreateService(conversationRepository, messageRepository);

        var result = await service.GetMessagesAroundAsync(10, 1, 50, 6);

        Assert.True(result.HasMoreNewer);
        Assert.True(result.HasMore);
        Assert.Equal(6, result.Items.Count);
        Assert.Equal(52, result.Items[0].Id);
        Assert.Equal(47, result.Items[^1].Id);
        Assert.Equal(52, result.NextCursorMessageIdNewer);
        Assert.Equal(47, result.NextCursorMessageId);
    }

    [Fact]
    public async Task GetMessagesAroundAsync_throws_when_message_missing()
    {
        var conversationRepository = CreateConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.GetByIdAsync(10, 999)).ReturnsAsync((Message?)null);
        var service = CreateService(conversationRepository, messageRepository);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetMessagesAroundAsync(10, 1, 999, 20));
    }

    [Fact]
    public async Task GetPresignUpload_returns_url_and_key_for_image()
    {
        var conversationRepository = CreateConversationRepository(10, 1, true);
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        string? capturedKey = null;
        string? capturedContentType = null;
        TimeSpan? capturedExpiry = null;
        storage.Setup(s => s.CreateUploadPresignedUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()))
            .Callback<string, string, TimeSpan>((key, contentType, expiry) =>
            {
                capturedKey = key;
                capturedContentType = contentType;
                capturedExpiry = expiry;
            })
            .Returns("https://s3.example/upload");

        var service = CreateService(conversationRepository, messageRepository, storage);
        var result = await service.GetPresignUpload(1, 10, "photo.JPG", "IMAGE/JPEG", 1024);

        Assert.Equal("https://s3.example/upload", result.UploadUrl);
        Assert.Matches(@"^temp/chat/10/1/[0-9a-f]{32}\.jpg$", result.ObjectKey);
        Assert.Equal(result.ObjectKey, capturedKey);
        Assert.Equal("image/jpeg", capturedContentType);
        Assert.Equal(TimeSpan.FromMinutes(15), capturedExpiry);
    }

    [Fact]
    public async Task GetPresignUpload_returns_key_for_video_at_size_limit()
    {
        var conversationRepository = CreateConversationRepository(10, 1, true);
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.CreateUploadPresignedUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()))
            .Returns("https://s3.example/video");

        var service = CreateService(conversationRepository, new Mock<IMessageRepo>(), storage);
        var result = await service.GetPresignUpload(1, 10, "clip.bin", "video/mp4", 50L * 1024 * 1024);

        Assert.EndsWith(".mp4", result.ObjectKey);
        storage.Verify(
            s => s.CreateUploadPresignedUrl(result.ObjectKey, "video/mp4", TimeSpan.FromMinutes(15)),
            Times.Once);
    }

    [Fact]
    public async Task GetPresignUpload_returns_key_for_document_and_code_files()
    {
        var conversationRepository = CreateConversationRepository(10, 1, true);
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.CreateUploadPresignedUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()))
            .Returns("https://s3.example/upload");
        var service = CreateService(conversationRepository, new Mock<IMessageRepo>(), storage);

        var pdf = await service.GetPresignUpload(1, 10, "report.pdf", "application/pdf", 1024);
        var cs = await service.GetPresignUpload(1, 10, "Program.cs", "text/x-csharp", 1024);

        Assert.Matches(@"^temp/chat/10/1/[0-9a-f]{32}\.pdf$", pdf.ObjectKey);
        Assert.Matches(@"^temp/chat/10/1/[0-9a-f]{32}\.cs$", cs.ObjectKey);
        storage.Verify(
            s => s.CreateUploadPresignedUrl(cs.ObjectKey, "text/x-csharp", TimeSpan.FromMinutes(15)),
            Times.Once);
    }

    [Fact]
    public async Task ConfirmUpload_persists_file_message_for_document()
    {
        var conversationRepository = CreateMediaConversationRepository();
        Message? capturedEntity = null;
        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.AddMessageAsync(It.IsAny<Message>())).ReturnsAsync((Message message) =>
        {
            capturedEntity = message;
            CompleteCreatedMessage(message);
            return message;
        });
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.ExistsAsync("temp/chat/10/1/abc.pdf", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        storage.Setup(s => s.GetSizeAsync("temp/chat/10/1/abc.pdf", It.IsAny<CancellationToken>())).ReturnsAsync(1024);
        storage.Setup(s => s.MoveFromTempAsync("temp/chat/10/1/abc.pdf", "chat/10/file", It.IsAny<CancellationToken>()))
            .ReturnsAsync("chat/10/file/abc.pdf");
        storage.Setup(s => s.CreateDownloadPresignedUrl("chat/10/file/abc.pdf", It.IsAny<TimeSpan>()))
            .Returns("https://s3/view-file");
        var service = new MessageService(
            conversationRepository.Object,
            messageRepository.Object,
            CreateMapper(),
            new Mock<IChatHub>().Object,
            new Mock<IUnreadCountCache>().Object,
            storage.Object);
        var request = new ConfirmAndSendMediaMessageRequest
        {
            ObjectKey = "temp/chat/10/1/abc.pdf",
            OriginalFileName = "bao-cao.pdf",
            ContentType = "application/pdf",
            FileSize = 1024,
            MediaType = "File",
            Caption = null
        };

        var result = await service.ConfirmUpload(1, 10, request);

        Assert.NotNull(capturedEntity);
        Assert.Equal(MessageType.File, capturedEntity!.MessageType);
        Assert.Equal("chat/10/file/abc.pdf", capturedEntity.MediaUrl);
        Assert.Equal("bao-cao.pdf", capturedEntity.OriginalFileName);
        Assert.Equal("https://s3/view-file", result.MediaUrl);
        storage.Verify(
            s => s.MoveFromTempAsync("temp/chat/10/1/abc.pdf", "chat/10/file", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetPresignUpload_rejects_invalid_type_size_and_never_calls_storage()
    {
        var conversationRepository = CreateConversationRepository(10, 1, true);
        var storage = new Mock<IFileStorageService>();
        var service = CreateService(conversationRepository, new Mock<IMessageRepo>(), storage);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetPresignUpload(1, 10, "a.zip", "application/zip", 10));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetPresignUpload(1, 10, "a.png", "image/png", 5L * 1024 * 1024 + 1));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetPresignUpload(1, 10, "a.png", "image/png", 0));

        storage.Verify(
            s => s.CreateUploadPresignedUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()),
            Times.Never);
    }

    [Fact]
    public async Task GetPresignUpload_throws_Unauthorized_when_not_member()
    {
        var conversationRepository = CreateConversationRepository(10, 1, false);
        var storage = new Mock<IFileStorageService>();
        var service = CreateService(conversationRepository, new Mock<IMessageRepo>(), storage);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GetPresignUpload(1, 10, "a.jpg", "image/jpeg", 1024));

        storage.Verify(
            s => s.CreateUploadPresignedUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()),
            Times.Never);
    }

    [Fact]
    public async Task GetPresignUpload_propagates_local_provider_NotSupportedException()
    {
        var conversationRepository = CreateConversationRepository(10, 1, true);
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.CreateUploadPresignedUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()))
            .Throws(new NotSupportedException("Presigned chỉ hỗ trợ S3"));
        var service = CreateService(conversationRepository, new Mock<IMessageRepo>(), storage);

        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            service.GetPresignUpload(1, 10, "a.jpg", "image/jpeg", 1024));

        Assert.Contains("S3", ex.Message);
    }

    [Fact]
    public async Task RefreshMediaUrls_re_signs_media_messages_and_skips_non_media()
    {
        var conversationRepository = CreateConversationRepository(10, 1, true);
        var messageRepository = new Mock<IMessageRepo>();
        messageRepository
            .Setup(r => r.GetByIdsAsync(10, It.IsAny<IEnumerable<long>>()))
            .ReturnsAsync(new List<Message>
            {
                new() { MessageID = 5, ConversationId = 10, SenderId = 2, Content = "a", MediaUrl = "chat/10/image/a.png" },
                new() { MessageID = 6, ConversationId = 10, SenderId = 2, Content = "b", MediaUrl = null },
                new() { MessageID = 7, ConversationId = 10, SenderId = 2, Content = "c", MediaUrl = "chat/10/video/b.mp4" }
            });
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.CreateDownloadPresignedUrl("chat/10/image/a.png", TimeSpan.FromMinutes(15)))
            .Returns("https://s3/a?sign=1");
        storage.Setup(s => s.CreateDownloadPresignedUrl("chat/10/video/b.mp4", TimeSpan.FromMinutes(15)))
            .Returns("https://s3/b?sign=2");
        var service = CreateService(conversationRepository, messageRepository, storage);

        var before = DateTime.UtcNow.AddMinutes(15);
        var result = await service.RefreshMediaUrlsAsync(1, 10, new long[] { 5, 6, 7, 5 });
        var after = DateTime.UtcNow.AddMinutes(15);

        Assert.Equal(new long[] { 5, 7 }, result.Select(item => item.MessageId));
        Assert.Equal("https://s3/a?sign=1", result[0].MediaUrl);
        Assert.Equal("https://s3/b?sign=2", result[1].MediaUrl);
        Assert.All(result, item =>
        {
            Assert.True(item.ExpiresAt >= before.AddSeconds(-2));
            Assert.True(item.ExpiresAt <= after.AddSeconds(2));
        });
        messageRepository.Verify(
            r => r.GetByIdsAsync(10, It.Is<IEnumerable<long>>(ids => ids.OrderBy(id => id).SequenceEqual(new long[] { 5, 6, 7 }))),
            Times.Once);
        storage.Verify(
            s => s.CreateDownloadPresignedUrl(It.IsAny<string>(), It.IsAny<TimeSpan>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task RefreshMediaUrls_throws_Unauthorized_when_not_member_and_never_queries_repo_or_storage()
    {
        var conversationRepository = CreateConversationRepository(10, 1, false);
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = CreateService(conversationRepository, messageRepository, storage);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.RefreshMediaUrlsAsync(1, 10, new long[] { 5 }));

        messageRepository.Verify(r => r.GetByIdsAsync(It.IsAny<long>(), It.IsAny<IEnumerable<long>>()), Times.Never);
        storage.Verify(s => s.CreateDownloadPresignedUrl(It.IsAny<string>(), It.IsAny<TimeSpan>()), Times.Never);
    }

    [Fact]
    public async Task RefreshMediaUrls_rejects_more_than_100_ids()
    {
        var conversationRepository = CreateConversationRepository(10, 1, true);
        var messageRepository = new Mock<IMessageRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = CreateService(conversationRepository, messageRepository, storage);

        var ids = Enumerable.Range(1, 101).Select(i => (long)i);

        await Assert.ThrowsAsync<ArgumentException>(() => service.RefreshMediaUrlsAsync(1, 10, ids));
        messageRepository.Verify(r => r.GetByIdsAsync(It.IsAny<long>(), It.IsAny<IEnumerable<long>>()), Times.Never);
    }

    [Fact]
    public async Task RefreshMediaUrls_empty_ids_returns_empty_without_touching_repo()
    {
        var conversationRepository = CreateConversationRepository(10, 1, true);
        var messageRepository = new Mock<IMessageRepo>();
        var service = CreateService(conversationRepository, messageRepository);

        var result = await service.RefreshMediaUrlsAsync(1, 10, Array.Empty<long>());

        Assert.Empty(result);
        messageRepository.Verify(r => r.GetByIdsAsync(It.IsAny<long>(), It.IsAny<IEnumerable<long>>()), Times.Never);
    }

    [Fact]
    public async Task GetMessages_sets_media_url_expiry_for_media_messages()
    {
        var newestAt = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var mediaMessage = new Message
        {
            MessageID = 21,
            ConversationId = 10,
            SenderId = 2,
            Content = "photo",
            MediaUrl = "chat/10/image/a.png",
            CreatedAt = newestAt
        };
        var conversationRepository = CreateConversationRepository();
        var messageRepository = new Mock<IMessageRepo>();
        messageRepository.Setup(r => r.GetPageAsync(10, null, null, 21)).ReturnsAsync(new List<Message> { mediaMessage });
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.CreateDownloadPresignedUrl("chat/10/image/a.png", TimeSpan.FromMinutes(15)))
            .Returns("https://s3/a?sign=1");
        var service = CreateService(conversationRepository, messageRepository, storage);

        var before = DateTime.UtcNow.AddMinutes(15);
        var result = await service.GetMessagesAsync(10, 1, 20, null, null);
        var after = DateTime.UtcNow.AddMinutes(15);

        var item = Assert.Single(result.Items);
        Assert.Equal("https://s3/a?sign=1", item.MediaUrl);
        Assert.NotNull(item.MediaUrlExpiresAt);
        Assert.True(item.MediaUrlExpiresAt >= before.AddSeconds(-2));
        Assert.True(item.MediaUrlExpiresAt <= after.AddSeconds(2));
    }
}
