using ChatApp.Domain.Models;
using ChatApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Tests;

public class RefreshTokenModelTests
{
    [Fact]
    public void RefreshToken_has_security_fields()
    {
        Assert.NotNull(typeof(RefreshToken).GetProperty("TokenHash"));
        Assert.NotNull(typeof(RefreshToken).GetProperty("RevokedAt"));
        Assert.NotNull(typeof(RefreshToken).GetProperty("ReplacedByTokenId"));
        Assert.Null(typeof(RefreshToken).GetProperty("Token"));
    }

    [Fact]
    public void RefreshToken_configuration_has_unique_64_char_hash()
    {
        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        using var db = new ChatDbContext(options);

        var entity = db.Model.FindEntityType(typeof(RefreshToken))!;
        var hash = entity.FindProperty("TokenHash");
        Assert.NotNull(hash);
        Assert.Equal(64, hash!.GetMaxLength());

        var index = entity.GetIndexes()
            .SingleOrDefault(i => i.Properties.Any(p => p.Name == "TokenHash"));
        Assert.NotNull(index);
        Assert.True(index!.IsUnique);
    }
}
