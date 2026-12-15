using ChatApp.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Persistence.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.HasKey(u => u.UserID);

            builder.Property(u => u.Username)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(100);

            // Ràng buộc Unique để tránh trùng lặp tài khoản
            builder.HasIndex(u => u.Username)
            .IncludeProperties(u => new { u.PasswordHash, u.FullName, u.VersionToken, u.SystemRole, u.UserID })
            .IsUnique();
            builder.HasIndex(u => u.Email).IsUnique();
        }
    }
}
