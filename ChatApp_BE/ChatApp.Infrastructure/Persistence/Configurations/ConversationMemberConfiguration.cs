using ChatApp.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations
{
    public class ConversationMemberConfiguration : IEntityTypeConfiguration<ConversationMember>
    {
        public void Configure(EntityTypeBuilder<ConversationMember> builder)
        {
            builder.HasKey(cm => cm.ConversationMemberID);

            builder.HasOne(cm => cm.Conversation)
                .WithMany(c => c.ConversationMembers)
                .HasForeignKey(cm => cm.ConversationID)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(cm => cm.User)
                .WithMany(u => u.ConversationMembers)
                .HasForeignKey(cm => cm.UserID)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Property(cm => cm.ConversationRole)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.HasIndex(cm => new { cm.ConversationID, cm.UserID }).IsUnique();

            builder.HasIndex(cm => new { cm.UserID, cm.ConversationID });
        }
    }
}
