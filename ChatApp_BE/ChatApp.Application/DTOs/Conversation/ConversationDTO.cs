namespace ChatApp.Application.DTOs.Conversation
{
    public class ConversationDTO
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string AvatarUrl { get; set; } = string.Empty;
        public List<long> UserIds { get; set; } = new();
    }

    public class ConversationListItemDTO
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public bool IsGroup { get; set; }
        public DateTime UpdateAt { get; set; }
        public int UnreadCount { get; set; }
        public List<long> UserIds { get; set; } = new();
        public LastMessageDTO? LastMessage { get; set; }
    }

    public class LastMessageDTO
    {
        public long Id { get; set; }
        public long SenderId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string? Content { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ConversationRecentResultDTO
    {
        public List<ConversationListItemDTO> Items { get; set; } = new();
        public string? NextCursorUpdatedAt { get; set; }
        public long? NextCursorConversationId { get; set; }
        public bool HasMore { get; set; }
    }

    // DTO item gọn cho API search conversation.
    // - group/direct: có ConversationId để FE mở hội thoại.
    // - stranger: có UserId để FE gọi API tạo/lấy hội thoại direct.
    public class ConversationSearchItemDTO
    {
        public long? ConversationId { get; set; }
        public long? UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public bool IsGroup { get; set; }
    }

    // DTO kết quả search conversation, có cursor cho conversation và cursor cho stranger.
    public class ConversationSearchResultDTO
    {
        public List<ConversationSearchItemDTO> Items { get; set; } = new();
        public string? NextCursorUpdatedAt { get; set; }
        public long? NextCursorConversationId { get; set; }
        public long? NextCursorUserId { get; set; }
        public bool HasMore { get; set; }
    }

    // Request tạo/lấy hội thoại 1-1 với người lạ.
    public class CreateDirectConversationRequest
    {
        public long TargetUserId { get; set; }
    }
}
