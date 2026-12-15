using ChatApp.Application.DTOs.Auth;
using ChatApp.Application.Features;
using ChatApp.Application.Mappings;
using ChatApp.Application.Share.CustomException;
using ChatApp.Application.Validators;
using ChatApp.Domain.Enums;
using ChatApp.Domain.Models;
using ChatApp.Infrastructure.Persistence;
using ChatApp.Infrastructure.Repositories;
using ChatApp.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ChatApp.Tests;

public class RefreshTokenConcurrencyTests : IDisposable
{
    private readonly string _databasePath;
    private readonly ChatDbContext _context1;
    private readonly ChatDbContext _context2;
    private readonly Sha256RefreshTokenHasher _hasher = new();

    public RefreshTokenConcurrencyTests()
    {
        _databasePath = Path.Combine(Path.GetTempPath(), $"chatapp-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseSqlite($"Data Source={_databasePath}")
            .Options;

        _context1 = new ChatDbContext(options);
        _context2 = new ChatDbContext(options);
        _context1.Database.EnsureCreated();

        var user = new User
        {
            UserID = 11,
            Username = "bob",
            PasswordHash = "hash",
            FullName = "Bob",
            Email = "bob@test.local",
            SystemRole = SystemRole.Member,
            VersionToken = 0,
            LastSeenAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _context1.User.Add(user);
        _context1.RefreshToken.Add(new RefreshToken
        {
            UserID = user.UserID,
            TokenHash = _hasher.Hash("raw-old"),
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        });
        _context1.SaveChanges();
    }

    [Fact]
    public async Task Second_rotation_of_the_same_token_is_rejected_and_triggers_revoke_all()
    {
        var now = DateTime.UtcNow;
        var old = await _context1.RefreshToken.AsNoTracking().SingleAsync();
        var repo1 = new AuthRepository(_context1);
        var repo2 = new AuthRepository(_context2);

        var first = await repo1.RotateRefreshTokenAsync(
            old.RefreshTokenID, _hasher.Hash("raw-new1"), now.AddDays(7), now);
        var second = await repo2.RotateRefreshTokenAsync(
            old.RefreshTokenID, _hasher.Hash("raw-new2"), now.AddDays(7), now);

        Assert.NotNull(first);
        Assert.Null(second);

        var stored = await _context2.RefreshToken.AsNoTracking().ToListAsync();
        Assert.Equal(2, stored.Count);
        Assert.DoesNotContain(stored, t => t.TokenHash == _hasher.Hash("raw-new2"));

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "TestOnlyJwtKey_NotARealSecret_2026_ChangeMe",
                ["Jwt:Issuer"] = "ChatAppApi",
                ["Jwt:Audience"] = "ChatAppClient",
                ["Jwt:ExpireMinutes"] = "15"
            })
            .Build();
        var service = new AuthService(
            repo2,
            new PasswordHasher(),
            new JwtTokenGenerator(config),
            new RegisterRequestValidator(),
            _hasher,
            new RefreshTokenSettings(config),
            new AuthMapper());

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.RefreshTokenAsync(new RefreshTokenRequestDTO { RefreshToken = "raw-old" }));

        Assert.All(await _context2.RefreshToken.AsNoTracking().ToListAsync(),
            token => Assert.True(token.IsRevoked));
    }

    public void Dispose()
    {
        _context1.Dispose();
        _context2.Dispose();
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            var path = _databasePath + suffix;
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
