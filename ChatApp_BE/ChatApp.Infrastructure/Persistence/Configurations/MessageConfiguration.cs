using ChatApp.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations
{
    public class MessageConfiguration : IEntityTypeConfiguration<Message>
    {
        public void Configure(EntityTypeBuilder<Message> builder)
        {
            builder.HasKey(m => m.MessageID);

            builder.Property(m => m.Content)
                .HasMaxLength(4000);

            builder.Property(m => m.MediaUrl)
                .HasMaxLength(500);

            builder.Property(m => m.OriginalFileName)
                .HasMaxLength(255);

            builder.Property(m => m.MessageType)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.HasOne(m => m.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(m => m.User)
                .WithMany(u => u.Messages)
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(m => new { m.ConversationId, m.CreatedAt });
            builder.HasIndex(m => new { m.ConversationId, m.MessageID });
        }
    }
}
