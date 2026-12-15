using ChatApp.Application.DTOs.Auth;
using ChatApp.Application.Features;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.Mappings;
using ChatApp.Application.Share.CustomException;
using ChatApp.Domain.Enums;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using FluentValidation;
using Moq;

namespace ChatApp.Tests;

public class AuthServiceRefreshTokenTests
{
    private readonly Mock<IAuthRepo> _repo = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<IJwtTokenGenerator> _jwt = new();
    private readonly Mock<IValidator<RegisterRequestDTO>> _validator = new();
    private readonly Mock<IRefreshTokenHasher> _hasher = new();
    private readonly Mock<IRefreshTokenSettings> _settings = new();

    private AuthService CreateService()
    {
        _settings.SetupGet(s => s.RefreshTokenLifetime).Returns(TimeSpan.FromDays(7));
        return new AuthService(
            _repo.Object,
            _passwordHasher.Object,
            _jwt.Object,
            _validator.Object,
            _hasher.Object,
            _settings.Object,
            new AuthMapper());
    }

    private static User User(long id = 7) => new()
    {
        UserID = id,
        Username = "user",
        PasswordHash = "password-hash",
        FullName = "User",
        Email = "user@test.local",
        SystemRole = SystemRole.Member,
        VersionToken = 2
    };

    [Fact]
    public async Task Login_persists_token_hash_and_returns_raw_refresh_token()
    {
        var user = User();
        var capturedRaw = string.Empty;
        _repo.Setup(r => r.GetUserAuth("user")).ReturnsAsync(user);
        _passwordHasher.Setup(p => p.VerifyPassword("password", user.PasswordHash)).Returns(true);
        _jwt.Setup(j => j.GenerateToken(user)).Returns("jwt");
        _hasher.Setup(h => h.Hash(It.IsAny<string>()))
            .Callback<string>(raw => capturedRaw = raw)
            .Returns("stored-hash");

        var result = await CreateService().Login(new AuthRequestDTO
        {
            Username = "user",
            Password = "password"
        });

        Assert.Equal("jwt", result.Token);
        Assert.Equal(capturedRaw, result.RefreshToken);
        Assert.Equal(64, capturedRaw.Length);
        Assert.Equal(capturedRaw.ToLowerInvariant(), capturedRaw);
        Assert.Equal("/images/default-user-avatar.png", result.AvatarUrl);

        _repo.Verify(r => r.CreateRefreshTokenAsync(It.Is<RefreshToken>(t =>
            t.UserID == user.UserID
            && t.TokenHash == "stored-hash"
            && !t.IsRevoked
            && t.RevokedAt == null
            && t.ExpiresAt > DateTime.UtcNow.AddDays(6))), Times.Once);
    }

    [Fact]
    public async Task RefreshTokenAsync_throws_when_hash_not_found()
    {
        _hasher.Setup(h => h.Hash("raw")).Returns("unknown-hash");
        _repo.Setup(r => r.GetRefreshTokenByHashAsync("unknown-hash")).ReturnsAsync((RefreshToken?)null);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            CreateService().RefreshTokenAsync(new RefreshTokenRequestDTO { RefreshToken = "raw" }));

        _repo.Verify(r => r.RevokeAllActiveRefreshTokensAsync(It.IsAny<long>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task RefreshTokenAsync_throws_on_expired_token_without_revoke_all()
    {
        var stored = new RefreshToken
        {
            RefreshTokenID = 1,
            UserID = 7,
            TokenHash = "hash",
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
        };
        _hasher.Setup(h => h.Hash("raw")).Returns("hash");
        _repo.Setup(r => r.GetRefreshTokenByHashAsync("hash")).ReturnsAsync(stored);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            CreateService().RefreshTokenAsync(new RefreshTokenRequestDTO { RefreshToken = "raw" }));

        _repo.Verify(r => r.RevokeAllActiveRefreshTokensAsync(It.IsAny<long>(), It.IsAny<DateTime>()), Times.Never);
        _repo.Verify(r => r.RotateRefreshTokenAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task RefreshTokenAsync_revokes_all_tokens_on_reuse_attack()
    {
        var stored = new RefreshToken
        {
            RefreshTokenID = 1,
            UserID = 7,
            TokenHash = "hash",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            RevokedAt = DateTime.UtcNow.AddMinutes(-5),
            IsRevoked = true
        };
        _hasher.Setup(h => h.Hash("raw")).Returns("hash");
        _repo.Setup(r => r.GetRefreshTokenByHashAsync("hash")).ReturnsAsync(stored);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            CreateService().RefreshTokenAsync(new RefreshTokenRequestDTO { RefreshToken = "raw" }));

        _repo.Verify(r => r.RevokeAllActiveRefreshTokensAsync(7, It.IsAny<DateTime>()), Times.Once);
        _repo.Verify(r => r.RotateRefreshTokenAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task RefreshTokenAsync_rotates_token_and_signs_new_jwt()
    {
        var user = User();
        var stored = new RefreshToken
        {
            RefreshTokenID = 1,
            UserID = user.UserID,
            TokenHash = "old-hash",
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        };
        var rawTokens = new List<string>();
        var created = new RefreshToken
        {
            RefreshTokenID = 2,
            UserID = user.UserID,
            TokenHash = "new-hash",
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        _hasher.Setup(h => h.Hash(It.IsAny<string>()))
            .Callback<string>(raw => rawTokens.Add(raw))
            .Returns((string _) => rawTokens.Count == 1 ? "old-hash" : "new-hash");
        _repo.Setup(r => r.GetRefreshTokenByHashAsync("old-hash")).ReturnsAsync(stored);
        _repo.Setup(r => r.RotateRefreshTokenAsync(
                1, "new-hash", It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(created);
        _repo.Setup(r => r.GetUserById(user.UserID)).ReturnsAsync(user);
        _jwt.Setup(j => j.GenerateToken(user)).Returns("new-jwt");

        var result = await CreateService().RefreshTokenAsync(new RefreshTokenRequestDTO { RefreshToken = "raw-old" });

        Assert.Equal("new-jwt", result.Token);
        Assert.Equal(2, rawTokens.Count);
        Assert.Equal(rawTokens[1], result.RefreshToken);
        Assert.Equal("/images/default-user-avatar.png", result.AvatarUrl);
        _repo.Verify(r => r.RevokeAllActiveRefreshTokensAsync(It.IsAny<long>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task RefreshTokenAsync_revokes_all_tokens_when_rotation_loses_race()
    {
        var stored = new RefreshToken
        {
            RefreshTokenID = 1,
            UserID = 7,
            TokenHash = "hash",
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        };
        _hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hash");
        _repo.Setup(r => r.GetRefreshTokenByHashAsync("hash")).ReturnsAsync(stored);
        _repo.Setup(r => r.RotateRefreshTokenAsync(
                1, It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync((RefreshToken?)null);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            CreateService().RefreshTokenAsync(new RefreshTokenRequestDTO { RefreshToken = "raw" }));

        _repo.Verify(r => r.RevokeAllActiveRefreshTokensAsync(7, It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task LogoutAsync_revokes_matching_token_and_increments_version_in_repository()
    {
        _hasher.Setup(h => h.Hash("raw")).Returns("hash");
        _repo.Setup(r => r.RevokeRefreshTokenOnLogoutAsync(7, "hash", It.IsAny<DateTime>()))
            .ReturnsAsync(true);

        await CreateService().LogoutAsync(7, "raw");

        _repo.Verify(r => r.RevokeRefreshTokenOnLogoutAsync(7, "hash", It.IsAny<DateTime>()), Times.Once);
        _repo.Verify(r => r.UpdateUser(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task LogoutAsync_throws_when_refresh_token_does_not_belong_to_user()
    {
        _hasher.Setup(h => h.Hash("raw")).Returns("hash");
        _repo.Setup(r => r.RevokeRefreshTokenOnLogoutAsync(7, "hash", It.IsAny<DateTime>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            CreateService().LogoutAsync(7, "raw"));
    }
}
