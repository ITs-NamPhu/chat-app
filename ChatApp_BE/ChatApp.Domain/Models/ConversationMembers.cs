using ChatApp.Domain.Enums;
namespace ChatApp.Domain.Models
{
    public class ConversationMember
    {
        public long ConversationMemberID { get; set; }

        public long ConversationID { get; set; }
        public long UserID { get; set; }

        public ConversationRole ConversationRole { get; set; }

        public DateTime JoinedAt { get; set; }
        public long? LastReadMessageId { get; set; }
        public DateTime? LastReadMessageAt { get; set; }

        public Conversation? Conversation { get; set; }
        public User? User { get; set; }
    }
}
