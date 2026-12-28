using ChatApp.Application.DTOs.Conversation;
using ChatApp.Application.DTOs.Message;
using ChatApp.Application.Mappings;
using ChatApp.Domain.Models;

namespace ChatApp.Tests;

public class MapperTests
{
    private static readonly ConversationMapper ConversationMapper = new();
    private static readonly UserMapper UserMapper = new();
    private static readonly MessageMapper MessageMapper = new();

    private static ConversationListItemDTO MapConversation(Conversation conversation, long currentUserId = 1) =>
        ConversationMapper.ToConversationListItemDTO(conversation, currentUserId, new Dictionary<long, int>());

    [Fact]
    public void Maps_core_fields_and_last_message()
    {
        var updatedAt = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var conversation = new Conversation
        {
            ConversationID = 10,
            IsGroup = true,
            UpdateAt = updatedAt,
            ConversationMembers = new List<ConversationMember>
            {
                new() { UserID = 1 },
                new() { UserID = 2 }
            },
            Messages = new List<Message>
            {
                new() { MessageID = 5, SenderId = 2, Content = "old", CreatedAt = updatedAt.AddMinutes(-1) },
                new() { MessageID = 8, SenderId = 1, Content = "new", CreatedAt = updatedAt }
            }
        };

        var dto = MapConversation(conversation);

        Assert.Equal(10, dto.Id);
        Assert.True(dto.IsGroup);
        Assert.Equal(updatedAt, dto.UpdateAt);
        Assert.Equal(new long[] { 1, 2 }, dto.UserIds);
        Assert.NotNull(dto.LastMessage);
        Assert.Equal(8, dto.LastMessage!.Id);
        Assert.Equal(1, dto.LastMessage.SenderId);
        Assert.Equal("new", dto.LastMessage.Content);
        Assert.Equal(updatedAt, dto.LastMessage.CreatedAt);
    }

    [Fact]
    public void Maps_default_user_avatar_when_avatar_is_null()
    {
        var user = new User
        {
            UserID = 1,
            Username = "user",
            FullName = "User One",
            Email = "user@test.local",
            AvatarUrl = null
        };

        var dto = UserMapper.ToUserDTO(user);

        Assert.Equal("/images/default-user-avatar.png", dto.AvatarUrl);
    }

    [Fact]
    public void Handles_null_navigation_collections()
    {
        var conversation = new Conversation
        {
            ConversationMembers = null,
            Messages = null
        };

        var dto = MapConversation(conversation);

        Assert.Empty(dto.UserIds);
        Assert.Null(dto.LastMessage);
    }

    [Fact]
    public void Preserves_null_last_message_content()
    {
        var conversation = new Conversation
        {
            ConversationMembers = new List<ConversationMember>(),
            Messages = new List<Message>
            {
                new() { MessageID = 1, SenderId = 2, Content = null }
            }
        };

        var dto = MapConversation(conversation);

        Assert.Null(dto.LastMessage!.Content);
    }

    [Fact]
    public void Last_message_sender_name_uses_sender_full_name()
    {
        var conversation = new Conversation
        {
            ConversationMembers = new List<ConversationMember>(),
            Messages = new List<Message>
            {
                new()
                {
                    MessageID = 3,
                    SenderId = 7,
                    Content = "hi",
                    CreatedAt = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc),
                    User = new User { UserID = 7, FullName = "Nguyễn Văn A" }
                }
            }
        };

        var dto = MapConversation(conversation);

        Assert.Equal("Nguyễn Văn A", dto.LastMessage!.SenderName);
    }

    [Fact]
    public void Message_dto_sender_name_uses_sender_full_name()
    {
        var message = new Message
        {
            MessageID = 9,
            ConversationId = 1,
            SenderId = 7,
            Content = "hello",
            CreatedAt = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc),
            User = new User { UserID = 7, FullName = "Nguyễn Văn A", AvatarUrl = "/uploads/avatars/a.png" }
        };

        var dto = MessageMapper.ToMessageDTO(message);

        Assert.Equal(9, dto.Id);
        Assert.Equal(1, dto.ConversationId);
        Assert.Equal(7, dto.SenderId);
        Assert.Equal("Nguyễn Văn A", dto.SenderName);
        Assert.Equal("/uploads/avatars/a.png", dto.SenderAvatarUrl);
        Assert.Equal("hello", dto.Content);
        Assert.Equal(message.CreatedAt, dto.Timestamp);
    }

    [Fact]
    public void Message_dto_maps_original_file_name_and_media_key()
    {
        var message = new Message
        {
            MessageID = 10,
            ConversationId = 1,
            SenderId = 2,
            Content = "caption",
            MediaUrl = "chat/10/1/a.jpg",
            OriginalFileName = "photo.jpg"
        };

        var dto = MessageMapper.ToMessageDTO(message);

        Assert.Equal("chat/10/1/a.jpg", dto.MediaUrl);
        Assert.Equal("photo.jpg", dto.OriginalFileName);
    }

    [Fact]
    public void Message_entity_maps_only_fields_that_get_persisted()
    {
        var dto = new MessageDTO
        {
            Id = 99,
            ConversationId = 5,
            SenderId = 7,
            Content = "hi",
            Timestamp = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc)
        };

        var entity = MessageMapper.ToMessageEntity(dto);

        Assert.Equal(0, entity.MessageID);
        Assert.Equal(5, entity.ConversationId);
        Assert.Equal(7, entity.SenderId);
        Assert.Equal("hi", entity.Content);
        Assert.Null(entity.OriginalFileName);
    }

    [Fact]
    public void Conversation_list_item_uses_unread_count_and_resolves_direct_name()
    {
        var conversation = new Conversation
        {
            ConversationID = 4,
            IsGroup = false,
            RoomName = null,
            ConversationMembers = new List<ConversationMember>
            {
                new() { UserID = 1, User = new User { UserID = 1, FullName = "Me" } },
                new() { UserID = 2, User = new User { UserID = 2, FullName = "Other" } }
            },
            Messages = new List<Message>()
        };

        var dto = ConversationMapper.ToConversationListItemDTO(
            conversation,
            1,
            new Dictionary<long, int> { [4] = 6 });

        Assert.Equal("Other", dto.Name);
        Assert.Equal(6, dto.UnreadCount);
    }

    [Fact]
    public void Auth_response_maps_user_and_tokens()
    {
        var user = new User { UserID = 5, FullName = "Người A", AvatarUrl = null };

        var dto = new AuthMapper().ToAuthResponseDTO(user, "jwt-token", "refresh-token");

        Assert.Equal("jwt-token", dto.Token);
        Assert.Equal("refresh-token", dto.RefreshToken);
        Assert.Equal(5, dto.UserId);
        Assert.Equal("Người A", dto.FullName);
        Assert.Equal("/images/default-user-avatar.png", dto.AvatarUrl);
        Assert.Equal(user.SystemRole.ToString(), dto.SystemRole);
    }

    [Fact]
    public void Conversation_dto_maps_members_and_group_name()
    {
        var conversation = new Conversation
        {
            ConversationID = 8,
            IsGroup = true,
            RoomName = "Group A",
            ConversationMembers = new List<ConversationMember>
            {
                new() { UserID = 1 },
                new() { UserID = 2 }
            }
        };

        var dto = ConversationMapper.ToConversationDTO(conversation, 1);

        Assert.Equal(8, dto.Id);
        Assert.Equal("Group A", dto.Name);
        Assert.Equal("/images/default-group-avatar.png", dto.AvatarUrl);
        Assert.Equal(new long[] { 1, 2 }, dto.UserIds);
    }

    [Fact]
    public void Search_items_map_conversation_and_stranger_user()
    {
        var conversation = new Conversation
        {
            ConversationID = 3,
            IsGroup = false,
            ConversationMembers = new List<ConversationMember>
            {
                new() { UserID = 1, User = new User { UserID = 1, FullName = "Me" } },
                new() { UserID = 2, User = new User { UserID = 2, FullName = "Other", AvatarUrl = "/a.png" } }
            }
        };

        var conversationItem = ConversationMapper.ToSearchItemDTO(conversation, 1);
        Assert.Equal(3, conversationItem.ConversationId);
        Assert.Null(conversationItem.UserId);
        Assert.Equal("Other", conversationItem.Name);
        Assert.Equal("/a.png", conversationItem.AvatarUrl);

        var userItem = ConversationMapper.ToSearchItemDTO(
            new User { UserID = 9, FullName = "Stranger", AvatarUrl = null });
        Assert.Equal(9, userItem.UserId);
        Assert.Null(userItem.ConversationId);
        Assert.Equal("Stranger", userItem.Name);
        Assert.Equal("/images/default-user-avatar.png", userItem.AvatarUrl);
        Assert.False(userItem.IsGroup);
    }

    [Fact]
    public void Message_page_result_maps_items_and_cursors()
    {
        var older = new Message
        {
            MessageID = 2,
            CreatedAt = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc)
        };

        var dto = MessageMapper.ToPageResultDTO(new[] { older }, true, older, false, null);

        Assert.Single(dto.Items);
        Assert.Equal(2, dto.Items[0].Id);
        Assert.True(dto.HasMore);
        Assert.Equal(older.CreatedAt.ToString("O"), dto.NextCursorCreatedAt);
        Assert.Equal(2L, dto.NextCursorMessageId);
        Assert.False(dto.HasMoreNewer);
        Assert.Null(dto.NextCursorCreatedAtNewer);
        Assert.Null(dto.NextCursorMessageIdNewer);
    }

    [Fact]
    public void Search_and_around_results_map_metadata()
    {
        var last = new Message
        {
            MessageID = 4,
            CreatedAt = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc)
        };

        var search = MessageMapper.ToSearchPageResultDTO(new[] { last }, true, last, 10);
        Assert.Single(search.Items);
        Assert.True(search.HasMore);
        Assert.Equal(4L, search.NextCursorMessageId);
        Assert.Equal(10, search.Total);

        var around = MessageMapper.ToAroundResultDTO(new[] { last }, true, last, true, last, 4);
        Assert.Single(around.Items);
        Assert.True(around.HasMore);
        Assert.True(around.HasMoreNewer);
        Assert.Equal(4L, around.TargetMessageId);
        Assert.Equal(last.CreatedAt.ToString("O"), around.NextCursorCreatedAt);
        Assert.Equal(last.CreatedAt.ToString("O"), around.NextCursorCreatedAtNewer);
    }

    [Fact]
    public void Recent_and_search_conversation_results_map_cursors()
    {
        var lastConversation = new Conversation
        {
            ConversationID = 12,
            UpdateAt = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc)
        };

        var recent = ConversationMapper.ToRecentResultDTO(
            new List<ConversationListItemDTO>(), true, lastConversation);
        Assert.True(recent.HasMore);
        Assert.Equal(lastConversation.UpdateAt.ToString("O"), recent.NextCursorUpdatedAt);
        Assert.Equal(12L, recent.NextCursorConversationId);

        var conversationSearch = ConversationMapper.ToConversationSearchResultDTO(
            new List<ConversationSearchItemDTO>(), true, lastConversation);
        Assert.Equal(12L, conversationSearch.NextCursorConversationId);
        Assert.Null(conversationSearch.NextCursorUserId);

        var strangerSearch = ConversationMapper.ToStrangerSearchResultDTO(
            new List<ConversationSearchItemDTO>(), true, new User { UserID = 77 });
        Assert.Null(strangerSearch.NextCursorUpdatedAt);
        Assert.Null(strangerSearch.NextCursorConversationId);
        Assert.Equal(77L, strangerSearch.NextCursorUserId);
    }
}
