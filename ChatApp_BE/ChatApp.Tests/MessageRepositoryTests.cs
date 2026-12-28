using ChatApp.Domain.Models;
using ChatApp.Infrastructure.Persistence;
using ChatApp.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Tests;

public class MessageRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ChatDbContext _context;
    private readonly MessageRepository _repository;

    public MessageRepositoryTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseSqlite(_connection)
            .Options;
        _context = new ChatDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new MessageRepository(_context);
    }

    [Fact]
    public async Task AddMessageAsync_updates_conversation_updated_at_and_persists_message()
    {
        var oldTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var user = new User
        {
            Username = "sender",
            PasswordHash = "hash",
            FullName = "Sender",
            Email = "sender@example.com",
            LastSeenAt = oldTime
        };
        var conversation = new Conversation
        {
            RoomName = "Room",
            UpdateAt = oldTime,
            CreatedAt = oldTime
        };
        _context.User.Add(user);
        _context.Conversation.Add(conversation);
        await _context.SaveChangesAsync();

        var createdAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var message = new Message
        {
            ConversationId = conversation.ConversationID,
            SenderId = user.UserID,
            Content = "hi",
            CreatedAt = createdAt
        };

        var saved = await _repository.AddMessageAsync(message);

        Assert.True(saved.MessageID > 0);
        Assert.Equal(1, await _context.Message.CountAsync());

        var reloaded = await _context.Conversation
            .AsNoTracking()
            .SingleAsync(c => c.ConversationID == conversation.ConversationID);
        Assert.Equal(createdAt, reloaded.UpdateAt);
    }

    [Fact]
    public async Task GetPageAsync_first_page_returns_latest_messages_descending()
    {
        var baseTime = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var (conversation, otherConversation, user) = await SeedConversationsAsync(baseTime);

        var messages = new List<Message>
        {
            new() { ConversationId = conversation.ConversationID, SenderId = user.UserID, Content = "oldest", CreatedAt = baseTime.AddMinutes(-3) },
            new() { ConversationId = conversation.ConversationID, SenderId = user.UserID, Content = "newest", CreatedAt = baseTime },
            new() { ConversationId = conversation.ConversationID, SenderId = user.UserID, Content = "middle", CreatedAt = baseTime.AddMinutes(-2) },
            new() { ConversationId = otherConversation.ConversationID, SenderId = user.UserID, Content = "other room", CreatedAt = baseTime.AddMinutes(1) }
        };
        _context.Message.AddRange(messages);
        await _context.SaveChangesAsync();

        var result = await _repository.GetPageAsync(conversation.ConversationID, null, null, 2);

        Assert.Equal(new[] { "newest", "middle" }, result.Select(m => m.Content));
    }

    [Fact]
    public async Task GetPageAsync_uses_compound_cursor_with_message_id_tie_break()
    {
        var tieTime = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var (conversation, _, user) = await SeedConversationsAsync(tieTime);

        var first = new Message
        {
            ConversationId = conversation.ConversationID,
            SenderId = user.UserID,
            Content = "tie-1",
            CreatedAt = tieTime
        };
        var second = new Message
        {
            ConversationId = conversation.ConversationID,
            SenderId = user.UserID,
            Content = "tie-2",
            CreatedAt = tieTime
        };
        var third = new Message
        {
            ConversationId = conversation.ConversationID,
            SenderId = user.UserID,
            Content = "tie-3",
            CreatedAt = tieTime
        };
        var older = new Message
        {
            ConversationId = conversation.ConversationID,
            SenderId = user.UserID,
            Content = "older",
            CreatedAt = tieTime.AddMinutes(-1)
        };

        _context.Message.AddRange(first, second, third, older);
        await _context.SaveChangesAsync();

        var result = await _repository.GetPageAsync(
            conversation.ConversationID,
            tieTime,
            second.MessageID,
            10);

        Assert.Equal(new[] { "tie-1", "older" }, result.Select(m => m.Content));
        Assert.True(first.MessageID < second.MessageID);
        Assert.True(second.MessageID < third.MessageID);
    }

    [Fact]
    public async Task GetPageAsync_does_not_return_messages_from_other_conversations()
    {
        var baseTime = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var (conversation, otherConversation, user) = await SeedConversationsAsync(baseTime);

        _context.Message.AddRange(
            new Message
            {
                ConversationId = conversation.ConversationID,
                SenderId = user.UserID,
                Content = "expected",
                CreatedAt = baseTime
            },
            new Message
            {
                ConversationId = otherConversation.ConversationID,
                SenderId = user.UserID,
                Content = "unexpected",
                CreatedAt = baseTime
            });
        await _context.SaveChangesAsync();

        var result = await _repository.GetPageAsync(
            conversation.ConversationID,
            null,
            null,
            20);

        Assert.Single(result);
        Assert.Equal("expected", result[0].Content);
    }

    private async Task<(Conversation conversation, Conversation otherConversation, User user)>
        SeedConversationsAsync(DateTime createdAt)
    {
        var user = new User
        {
            Username = "sender",
            PasswordHash = "hash",
            FullName = "Sender",
            Email = "sender@example.com",
            LastSeenAt = createdAt
        };
        var conversation = new Conversation
        {
            RoomName = "Room",
            UpdateAt = createdAt,
            CreatedAt = createdAt
        };
        var otherConversation = new Conversation
        {
            RoomName = "Other Room",
            UpdateAt = createdAt,
            CreatedAt = createdAt
        };

        _context.User.Add(user);
        _context.Conversation.AddRange(conversation, otherConversation);
        await _context.SaveChangesAsync();

        return (conversation, otherConversation, user);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task SearchPageAsync_filters_by_keyword_and_conversation_case_insensitively()
    {
        var baseTime = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var (conversation, otherConversation, user) = await SeedConversationsAsync(baseTime);

        _context.Message.AddRange(
            new Message { ConversationId = conversation.ConversationID, SenderId = user.UserID, Content = "Hello world", CreatedAt = baseTime },
            new Message { ConversationId = conversation.ConversationID, SenderId = user.UserID, Content = "heLLo again", CreatedAt = baseTime.AddMinutes(-1) },
            new Message { ConversationId = conversation.ConversationID, SenderId = user.UserID, Content = "nothing", CreatedAt = baseTime.AddMinutes(-2) },
            new Message { ConversationId = otherConversation.ConversationID, SenderId = user.UserID, Content = "Hello other", CreatedAt = baseTime.AddMinutes(1) });
        await _context.SaveChangesAsync();

        var result = await _repository.SearchPageAsync(conversation.ConversationID, "hello", null, null, 10);
        var total = await _repository.CountSearchAsync(conversation.ConversationID, "hello");

        Assert.Equal(2, total);
        Assert.Equal(new[] { "Hello world", "heLLo again" }, result.Select(m => m.Content));
    }

    [Fact]
    public async Task GetAroundAsync_returns_window_around_target()
    {
        var baseTime = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var (conversation, _, user) = await SeedConversationsAsync(baseTime);
        var m1 = new Message { ConversationId = conversation.ConversationID, SenderId = user.UserID, Content = "m1", CreatedAt = baseTime.AddMinutes(-2) };
        var m2 = new Message { ConversationId = conversation.ConversationID, SenderId = user.UserID, Content = "m2", CreatedAt = baseTime.AddMinutes(-1) };
        var m3 = new Message { ConversationId = conversation.ConversationID, SenderId = user.UserID, Content = "m3", CreatedAt = baseTime };
        var m4 = new Message { ConversationId = conversation.ConversationID, SenderId = user.UserID, Content = "m4", CreatedAt = baseTime.AddMinutes(1) };
        _context.Message.AddRange(m1, m2, m3, m4);
        await _context.SaveChangesAsync();

                // olderTake includes target; newerTake is number of newer messages
        var result = await _repository.GetAroundAsync(conversation.ConversationID, m2.CreatedAt, m2.MessageID, olderTake: 2, newerTake: 2);

        Assert.Equal(new[] { "m4", "m3", "m2", "m1" }, result.Select(m => m.Content));
    }

    [Fact]
    public async Task GetByIdsAsync_returns_only_requested_messages_in_conversation()
    {
        var baseTime = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var (conversation, otherConversation, user) = await SeedConversationsAsync(baseTime);
        var first = new Message
        {
            ConversationId = conversation.ConversationID,
            SenderId = user.UserID,
            Content = "in-1",
            MediaUrl = "chat/1/image/a.png",
            CreatedAt = baseTime
        };
        var second = new Message
        {
            ConversationId = conversation.ConversationID,
            SenderId = user.UserID,
            Content = "in-2",
            MediaUrl = "chat/1/image/b.png",
            CreatedAt = baseTime.AddMinutes(-1)
        };
        var notRequested = new Message
        {
            ConversationId = conversation.ConversationID,
            SenderId = user.UserID,
            Content = "not-requested",
            CreatedAt = baseTime.AddMinutes(-2)
        };
        var otherConversationMessage = new Message
        {
            ConversationId = otherConversation.ConversationID,
            SenderId = user.UserID,
            Content = "other",
            MediaUrl = "chat/2/image/c.png",
            CreatedAt = baseTime.AddMinutes(1)
        };
        _context.Message.AddRange(first, second, notRequested, otherConversationMessage);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByIdsAsync(
            conversation.ConversationID,
            new[] { first.MessageID, second.MessageID, otherConversationMessage.MessageID, 999999 });

        Assert.Equal(
            new[] { first.MessageID, second.MessageID }.OrderBy(id => id),
            result.Select(m => m.MessageID).OrderBy(id => id));
        Assert.All(result, m => Assert.Null(m.User));
    }
}


