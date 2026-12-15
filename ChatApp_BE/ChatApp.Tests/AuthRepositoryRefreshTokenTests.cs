using ChatApp.Domain.Enums;
using ChatApp.Domain.Models;
using ChatApp.Infrastructure.Persistence;
using ChatApp.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Tests;

public class AuthRepositoryRefreshTokenTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ChatDbContext _context;
    private readonly AuthRepository _repository;

    public AuthRepositoryRefreshTokenTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new ChatDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new AuthRepository(_context);
    }

    [Fact]
    public async Task CreateRefreshTokenAsync_persists_hash_for_lookup()
    {
        var user = SeedUser(1);
        await _repository.CreateRefreshTokenAsync(new RefreshToken
        {
            UserID = user.UserID,
            TokenHash = "hash-a",
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        });

        var found = await _repository.GetRefreshTokenByHashAsync("hash-a");

        Assert.NotNull(found);
        Assert.Equal(user.UserID, found!.UserID);
        Assert.Null(await _repository.GetRefreshTokenByHashAsync("missing"));
    }

    [Fact]
    public async Task RotateRefreshTokenAsync_inserts_new_token_and_revokes_old()
    {
        var user = SeedUser(2);
        var old = SeedToken(user.UserID, "old-hash", DateTime.UtcNow.AddDays(1));
        var now = DateTime.UtcNow;

        var created = await _repository.RotateRefreshTokenAsync(
            old.RefreshTokenID, "new-hash", now.AddDays(7), now);

        Assert.NotNull(created);
        Assert.Equal("new-hash", created!.TokenHash);

        var storedOld = await _context.RefreshToken.AsNoTracking()
            .SingleAsync(t => t.RefreshTokenID == old.RefreshTokenID);
        Assert.Equal(now, storedOld.RevokedAt);
        Assert.True(storedOld.IsRevoked);
        Assert.Equal(created.RefreshTokenID, storedOld.ReplacedByTokenId);
    }

    [Fact]
    public async Task RotateRefreshTokenAsync_returns_null_when_old_token_already_revoked()
    {
        var user = SeedUser(3);
        var old = SeedToken(user.UserID, "old-hash", DateTime.UtcNow.AddDays(1));
        var now = DateTime.UtcNow;
        old.RevokedAt = now.AddMinutes(-1);
        old.IsRevoked = true;
        await _context.SaveChangesAsync();

        var created = await _repository.RotateRefreshTokenAsync(
            old.RefreshTokenID, "new-hash", now.AddDays(7), now);

        Assert.Null(created);
        Assert.Equal(1, await _context.RefreshToken.CountAsync());
    }

    [Fact]
    public async Task RevokeAllActiveRefreshTokensAsync_revokes_only_active_tokens_of_the_user()
    {
        var user = SeedUser(4);
        var otherUser = SeedUser(5);
        var active = SeedToken(user.UserID, "active", DateTime.UtcNow.AddDays(1));
        var revoked = SeedToken(user.UserID, "revoked", DateTime.UtcNow.AddDays(1));
        var originalRevokedAt = DateTime.UtcNow.AddMinutes(-10);
        revoked.RevokedAt = originalRevokedAt;
        revoked.IsRevoked = true;
        var other = SeedToken(otherUser.UserID, "other", DateTime.UtcNow.AddDays(1));
        await _context.SaveChangesAsync();

        var now = DateTime.UtcNow;
        await _repository.RevokeAllActiveRefreshTokensAsync(user.UserID, now);

        var stored = await _context.RefreshToken.AsNoTracking().ToListAsync();
        Assert.True(stored.Single(t => t.RefreshTokenID == active.RefreshTokenID).IsRevoked);
        Assert.Equal(now, stored.Single(t => t.RefreshTokenID == active.RefreshTokenID).RevokedAt);
        Assert.Equal(originalRevokedAt, stored.Single(t => t.RefreshTokenID == revoked.RefreshTokenID).RevokedAt);
        Assert.False(stored.Single(t => t.RefreshTokenID == other.RefreshTokenID).IsRevoked);
    }

    [Fact]
    public async Task RevokeRefreshTokenOnLogoutAsync_revokes_matching_token_and_increments_version()
    {
        var user = SeedUser(6);
        user.VersionToken = 3;
        var token = SeedToken(user.UserID, "logout-hash", DateTime.UtcNow.AddDays(1));
        await _context.SaveChangesAsync();
        var now = DateTime.UtcNow;

        var result = await _repository.RevokeRefreshTokenOnLogoutAsync(user.UserID, "logout-hash", now);

        Assert.True(result);
        var storedUser = await _context.User.AsNoTracking().SingleAsync(u => u.UserID == user.UserID);
        Assert.Equal(4, storedUser.VersionToken);
        var storedToken = await _context.RefreshToken.AsNoTracking()
            .SingleAsync(t => t.RefreshTokenID == token.RefreshTokenID);
        Assert.True(storedToken.IsRevoked);
        Assert.Equal(now, storedToken.RevokedAt);
        Assert.False(await _repository.RevokeRefreshTokenOnLogoutAsync(user.UserID, "wrong-hash", now));
        Assert.False(await _repository.RevokeRefreshTokenOnLogoutAsync(999, "logout-hash", now));
        Assert.Equal(4, (await _context.User.AsNoTracking().SingleAsync(u => u.UserID == user.UserID)).VersionToken);
    }

    private User SeedUser(long id)
    {
        var user = new User
        {
            UserID = id,
            Username = $"user{id}",
            PasswordHash = "hash",
            FullName = $"User {id}",
            Email = $"user{id}@test.local",
            SystemRole = SystemRole.Member,
            VersionToken = 0,
            LastSeenAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _context.User.Add(user);
        _context.SaveChanges();
        return user;
    }

    private RefreshToken SeedToken(long userId, string hash, DateTime expiresAt)
    {
        var token = new RefreshToken
        {
            UserID = userId,
            TokenHash = hash,
            ExpiresAt = expiresAt
        };
        _context.RefreshToken.Add(token);
        _context.SaveChanges();
        return token;
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
