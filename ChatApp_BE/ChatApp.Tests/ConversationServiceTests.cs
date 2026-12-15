using ChatApp.Application.Features;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.Mappings;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using Moq;

namespace ChatApp.Tests;

public class ConversationServiceTests
{
    private const long UserId = 1;
    private static readonly DateTime BaseTime = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    private static IConversationMapper CreateMapper() => new ConversationMapper();

    // ConversationService cần IUserRepo nhưng các test ở đây không dùng tới.
    private static ConversationService CreateService(
        Mock<IConversation> repo,
        Mock<IUnreadCountCache> cache) =>
        new(repo.Object, cache.Object, new Mock<IUserRepo>().Object, CreateMapper());

    private static Conversation Conv(
        long id,
        DateTime updatedAt,
        bool isGroup = false,
        string? roomName = null,
        string? otherName = "Other",
        string? avatar = null,
        Message? lastMessage = null) => new()
    {
        ConversationID = id,
        IsGroup = isGroup,
        RoomName = roomName,
        AvatarUrl = avatar,
        UpdateAt = updatedAt,
        ConversationMembers = new List<ConversationMember>
        {
            new() { UserID = UserId, User = new User { UserID = UserId, FullName = "Me" } },
            new() { UserID = 2, User = new User { UserID = 2, FullName = otherName ?? "Other", AvatarUrl = avatar } }
        },
        Messages = lastMessage == null ? new List<Message>() : new List<Message> { lastMessage }
    };

    private static (Mock<IConversation> repo, Mock<IUnreadCountCache> cache) CreateMocks(
        IReadOnlyList<Conversation> conversations,
        IDictionary<long, int>? cached = null)
    {
        var repo = new Mock<IConversation>();
        repo.Setup(r => r.GetRecentPageAsync(
                It.IsAny<long>(), It.IsAny<DateTime?>(), It.IsAny<long?>(), It.IsAny<int>()))
            .ReturnsAsync((long _, DateTime? _, long? _, int take) =>
                conversations.Take(take).ToList());
        repo.Setup(r => r.CountUnreadByConversationIdsAsync(It.IsAny<long>(), It.IsAny<IReadOnlyCollection<long>>()))
            .ReturnsAsync((long _, IReadOnlyCollection<long> ids) => ids.ToDictionary(id => id, _ => 2));

        var cache = new Mock<IUnreadCountCache>();
        cache.Setup(c => c.GetManyAsync(It.IsAny<long>(), It.IsAny<IReadOnlyCollection<long>>()))
            .ReturnsAsync(cached == null ? new Dictionary<long, int>() : new Dictionary<long, int>(cached));
        cache.Setup(c => c.SetManyAsync(It.IsAny<long>(), It.IsAny<IReadOnlyDictionary<long, int>>()))
            .Returns(Task.CompletedTask);

        return (repo, cache);
    }

    [Fact]
    public async Task GetConversationById_returns_conversation_with_resolved_avatar()
    {
        var repo = new Mock<IConversation>();
        repo.Setup(r => r.GetConversationByIdAsync(9))
            .ReturnsAsync(Conv(9, BaseTime, isGroup: true, roomName: "Group X"));
        var service = CreateService(repo, new Mock<IUnreadCountCache>());

        var result = await service.GetConversationById(9, UserId);

        Assert.Equal("/images/default-group-avatar.png", result.AvatarUrl);
    }

    [Fact]
    public async Task GetRecentConversationsAsync_returns_first_page_with_next_cursor_and_hasMore()
    {
        var conversations = Enumerable.Range(1, 11)
            .Select(i => Conv(i, BaseTime.AddMinutes(-(i - 1))))
            .ToList();
        var (repo, cache) = CreateMocks(conversations);

        var service = CreateService(repo, cache);
        var result = await service.GetRecentConversationsAsync(UserId, 10, null, null);

        Assert.Equal(10, result.Items.Count);
        Assert.Equal(1, result.Items[0].Id);
        Assert.True(result.HasMore);
        Assert.Equal(BaseTime.AddMinutes(-9).ToString("O"), result.NextCursorUpdatedAt);
        Assert.Equal(10L, result.NextCursorConversationId);
        cache.Verify(c => c.SetManyAsync(UserId, It.IsAny<IReadOnlyDictionary<long, int>>()), Times.Once);
    }

    [Fact]
    public async Task GetRecentConversationsAsync_uses_cached_unread_and_counts_only_missing_ids()
    {
        var conversations = new List<Conversation>
        {
            Conv(5, BaseTime),
            Conv(4, BaseTime.AddMinutes(-1))
        };
        var (repo, cache) = CreateMocks(conversations, new Dictionary<long, int> { [5] = 7 });

        var service = CreateService(repo, cache);
        var result = await service.GetRecentConversationsAsync(UserId, 10, null, null);

        Assert.Equal(7, result.Items[0].UnreadCount);
        Assert.Equal(2, result.Items[1].UnreadCount);
        repo.Verify(
            r => r.CountUnreadByConversationIdsAsync(
                UserId,
                It.Is<IReadOnlyCollection<long>>(ids => ids.Count == 1 && ids.Contains(4L))),
            Times.Once);
    }

    [Fact]
    public async Task GetRecentConversationsAsync_rejects_cursor_with_only_one_component()
    {
        var (repo, cache) = CreateMocks(Array.Empty<Conversation>());
        var service = CreateService(repo, cache);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetRecentConversationsAsync(UserId, 10, BaseTime, null));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetRecentConversationsAsync(UserId, 10, null, 10));
    }

    [Fact]
    public async Task GetRecentConversationsAsync_forwards_full_cursor_to_repository()
    {
        var (repo, cache) = CreateMocks(Array.Empty<Conversation>());
        var service = CreateService(repo, cache);

        await service.GetRecentConversationsAsync(UserId, 10, BaseTime, 10);

        repo.Verify(r => r.GetRecentPageAsync(UserId, BaseTime, 10, 11), Times.Once);
    }

    [Fact]
    public async Task GetRecentConversationsAsync_clamps_limit_before_fetching()
    {
        var (repo, cache) = CreateMocks(Array.Empty<Conversation>());
        var service = CreateService(repo, cache);

        await service.GetRecentConversationsAsync(UserId, 0, null, null);
        await service.GetRecentConversationsAsync(UserId, 100, null, null);

        repo.Verify(r => r.GetRecentPageAsync(UserId, null, null, 2), Times.Once);
        repo.Verify(r => r.GetRecentPageAsync(UserId, null, null, 51), Times.Once);
    }

    [Fact]
    public async Task GetRecentConversationsAsync_resolves_one_to_one_display_name_from_other_member()
    {
        var conversation = Conv(9, BaseTime, otherName: "Người B", avatar: "/avatars/b.png");
        var (repo, cache) = CreateMocks(new[] { conversation });
        var service = CreateService(repo, cache);

        var result = await service.GetRecentConversationsAsync(UserId, 10, null, null);

        Assert.Equal("Người B", result.Items[0].Name);
        Assert.Equal("/avatars/b.png", result.Items[0].AvatarUrl);
        Assert.False(result.Items[0].IsGroup);
    }

    [Fact]
    public async Task GetRecentConversationsAsync_uses_room_name_for_group()
    {
        var conversation = Conv(9, BaseTime, isGroup: true, roomName: "Group X", avatar: "/avatars/g.png");
        var (repo, cache) = CreateMocks(new[] { conversation });
        var service = CreateService(repo, cache);

        var result = await service.GetRecentConversationsAsync(UserId, 10, null, null);

        Assert.Equal("Group X", result.Items[0].Name);
        Assert.Equal("/avatars/g.png", result.Items[0].AvatarUrl);
    }

    [Fact]
    public async Task GetRecentConversationsAsync_uses_default_user_avatar_when_other_member_avatar_is_null()
    {
        var conversation = Conv(9, BaseTime);
        var (repo, cache) = CreateMocks(new[] { conversation });
        var service = CreateService(repo, cache);

        var result = await service.GetRecentConversationsAsync(UserId, 10, null, null);

        Assert.Equal("/images/default-user-avatar.png", result.Items[0].AvatarUrl);
    }

    [Fact]
    public async Task GetRecentConversationsAsync_uses_default_group_avatar_when_group_avatar_is_null()
    {
        var conversation = Conv(9, BaseTime, isGroup: true, roomName: "Group X");
        var (repo, cache) = CreateMocks(new[] { conversation });
        var service = CreateService(repo, cache);

        var result = await service.GetRecentConversationsAsync(UserId, 10, null, null);

        Assert.Equal("/images/default-group-avatar.png", result.Items[0].AvatarUrl);
    }

    [Fact]
    public async Task GetRecentConversationsAsync_maps_last_message()
    {
        var message = new Message
        {
            MessageID = 33,
            SenderId = 2,
            Content = "hello",
            CreatedAt = BaseTime,
            User = new User { UserID = 2, FullName = "Người gửi" }
        };
        var (repo, cache) = CreateMocks(new[] { Conv(1, BaseTime, lastMessage: message) });
        var service = CreateService(repo, cache);

        var result = await service.GetRecentConversationsAsync(UserId, 10, null, null);
        var last = result.Items[0].LastMessage;

        Assert.NotNull(last);
        Assert.Equal(33, last!.Id);
        Assert.Equal(2, last.SenderId);
        Assert.Equal("Người gửi", last.SenderName);
        Assert.Equal("hello", last.Content);
        Assert.Equal(BaseTime, last.CreatedAt);
    }

    private static (Mock<IConversation> repo, Mock<IUnreadCountCache> cache) CreateSummaryMocks(
        Conversation? conversation,
        IDictionary<long, int>? cached = null)
    {
        var repo = new Mock<IConversation>();
        repo.Setup(r => r.GetConversationByIdAsync(It.IsAny<long>())).ReturnsAsync(conversation);

        var cache = new Mock<IUnreadCountCache>();
        cache.Setup(c => c.GetManyAsync(It.IsAny<long>(), It.IsAny<IReadOnlyCollection<long>>()))
            .ReturnsAsync(cached == null ? new Dictionary<long, int>() : new Dictionary<long, int>(cached));
        repo.Setup(r => r.CountUnreadByConversationIdsAsync(It.IsAny<long>(), It.IsAny<IReadOnlyCollection<long>>()))
            .ReturnsAsync((long _, IReadOnlyCollection<long> ids) => ids.ToDictionary(id => id, _ => 0));

        return (repo, cache);
    }

    [Fact]
    public async Task GetConversationSummaryAsync_resolves_one_to_one_name_avatar_and_unread()
    {
        var (repo, cache) = CreateSummaryMocks(
            Conv(9, BaseTime, otherName: "Người B", avatar: "/avatars/b.png"),
            new Dictionary<long, int> { [9] = 5 });
        var service = CreateService(repo, cache);

        var result = await service.GetConversationSummaryAsync(9, UserId);

        Assert.Equal(9, result.Id);
        Assert.Equal("Người B", result.Name);
        Assert.Equal("/avatars/b.png", result.AvatarUrl);
        Assert.False(result.IsGroup);
        Assert.Equal(5, result.UnreadCount);
        cache.Verify(c => c.GetManyAsync(UserId, It.Is<IReadOnlyCollection<long>>(ids => ids.Contains(9))), Times.Once);
    }

    [Fact]
    public async Task GetConversationSummaryAsync_uses_room_name_and_default_group_avatar()
    {
        var (repo, cache) = CreateSummaryMocks(Conv(9, BaseTime, isGroup: true, roomName: "Group X"));
        var service = CreateService(repo, cache);

        var result = await service.GetConversationSummaryAsync(9, UserId);

        Assert.Equal("Group X", result.Name);
        Assert.Equal("/images/default-group-avatar.png", result.AvatarUrl);
        Assert.True(result.IsGroup);
    }

    [Fact]
    public async Task GetConversationSummaryAsync_uses_default_user_avatar_when_other_member_avatar_is_null()
    {
        var (repo, cache) = CreateSummaryMocks(Conv(9, BaseTime));
        var service = CreateService(repo, cache);

        var result = await service.GetConversationSummaryAsync(9, UserId);

        Assert.Equal("/images/default-user-avatar.png", result.AvatarUrl);
    }

    [Fact]
    public async Task GetConversationSummaryAsync_throws_when_user_is_not_a_member()
    {
        var (repo, cache) = CreateSummaryMocks(Conv(9, BaseTime));
        var service = CreateService(repo, cache);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.GetConversationSummaryAsync(9, 77));
    }

    [Fact]
    public async Task GetConversationSummaryAsync_throws_when_conversation_is_missing()
    {
        var (repo, cache) = CreateSummaryMocks(null);
        var service = CreateService(repo, cache);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.GetConversationSummaryAsync(9, UserId));
    }
}
