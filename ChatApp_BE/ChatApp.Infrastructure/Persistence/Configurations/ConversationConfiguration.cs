using ChatApp.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations
{
    public class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
    {
        public void Configure(EntityTypeBuilder<Conversation> builder)
        {
            builder.HasKey(c => c.ConversationID);

            builder.Property(c => c.RoomName)
                .HasMaxLength(150);

            builder.Property(c => c.AvatarUrl)
                .HasMaxLength(500);

            builder.HasIndex(c => c.UpdateAt);
            builder.HasIndex(c => new { c.UpdateAt, c.ConversationID });
        }
    }
}
