using ChatApp.Domain.Enums;
namespace ChatApp.Domain.Models
{
    public class Message
    {
        public long MessageID { get; set; }

        public long ConversationId { get; set; }
        public long SenderId { get; set; }

        public string? Content { get; set; }
        public MessageType MessageType { get; set; } = MessageType.Text;
        public string? MediaUrl { get; set; }
        public string? OriginalFileName { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Conversation? Conversation { get; set; }
        public User? User { get; set; }

    }
}
