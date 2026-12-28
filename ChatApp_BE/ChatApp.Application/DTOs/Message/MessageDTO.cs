namespace ChatApp.Application.DTOs.Message
{
    public class MessageDTO
    {
        public long Id { get; set; }
        public long ConversationId { get; set; }
        public long SenderId { get; set; }
        public string? SenderName { get; set; }
        public string? SenderAvatarUrl { get; set; }
        public string? MediaUrl { get; set; }
        public DateTime? MediaUrlExpiresAt { get; set; }
        public string? OriginalFileName { get; set; }
        public string Content { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class MessagePageResultDTO
    {
        public List<MessageDTO> Items { get; set; } = new();
        public string? NextCursorCreatedAt { get; set; }
        public long? NextCursorMessageId { get; set; }
        public bool HasMore { get; set; }
        public string? NextCursorCreatedAtNewer { get; set; }
        public long? NextCursorMessageIdNewer { get; set; }
        public bool HasMoreNewer { get; set; }
    }

    public class MessageSearchPageResultDTO : MessagePageResultDTO
    {
        public int Total { get; set; }
    }

    public class MessageAroundResultDTO : MessagePageResultDTO
    {
        public long TargetMessageId { get; set; }
    }

    public class RequestFileUpload
    {
        public long UserId { get; set; }
        public long RoomId { get; set; }
        public string FileName { get; set; }
        public string ContentType { get; set; }
        public long FileSize { get; set; }
    };

    public class PresignedUploadResponse
    {
        public string UploadUrl { get; set; } = string.Empty;
        public string ObjectKey { get; set; } = string.Empty;
    };

    public class RefreshMediaUrlsRequest
    {
        public List<long> MessageIds { get; set; } = new();
    }

    public class RefreshedMediaUrlDTO
    {
        public long MessageId { get; set; }
        public string MediaUrl { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }

    public class ConfirmAndSendMediaMessageRequest
    {
        public string ObjectKey { get; set; }
        public string OriginalFileName { get; set; }
        public string ContentType { get; set; }
        public long FileSize { get; set; }
        public string MediaType { get; set; }
        public string? Caption { get; set; }
    }
}