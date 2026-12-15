
namespace ChatApp.Domain.Models
{
    public class Conversation
    {
        public long ConversationID { get; set; }

        public string? RoomName { get; set; }
        public string? AvatarUrl { get; set; }
        public bool IsGroup { get; set; } = false;

        public DateTime UpdateAt { get; set; } = DateTime.UtcNow;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<ConversationMember>? ConversationMembers { get; set; } = new List<ConversationMember>();
        public ICollection<Message>? Messages { get; set; } = new List<Message>();
    }
}
