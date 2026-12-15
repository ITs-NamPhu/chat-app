using ChatApp.Application.DTOs.Auth;
using ChatApp.Application.Features;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.Mappings;
using ChatApp.Application.Share.CustomException;
using ChatApp.Application.Validators;
using ChatApp.Infrastructure.Persistence;
using ChatApp.Infrastructure.Repositories;
using ChatApp.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ChatApp.Tests;

public class RefreshTokenFlowIntegrationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ChatDbContext _context;
    private readonly AuthService _service;

    public RefreshTokenFlowIntegrationTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseSqlite(_connection)
            .Options;
        _context = new ChatDbContext(options);
        _context.Database.EnsureCreated();

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "TestOnlyJwtKey_NotARealSecret_2026_ChangeMe",
                ["Jwt:Issuer"] = "ChatAppApi",
                ["Jwt:Audience"] = "ChatAppClient",
                ["Jwt:ExpireMinutes"] = "15",
                ["Jwt:RefreshTokenExpireDays"] = "7"
            })
            .Build();

        var repo = new AuthRepository(_context);
        _service = new AuthService(
            repo,
            new PasswordHasher(),
            new JwtTokenGenerator(config),
            new RegisterRequestValidator(),
            new Sha256RefreshTokenHasher(),
            new RefreshTokenSettings(config),
            new AuthMapper());
    }

    [Fact]
    public async Task Login_refresh_reuse_detection_and_logout_work_together()
    {
        await _service.RegisterAsync(new RegisterRequestDTO
        {
            Username = "alice",
            Password = "secret1",
            FullName = "Alice",
            Email = "alice@test.local"
        });

        var login = await _service.Login(new AuthRequestDTO
        {
            Username = "alice",
            Password = "secret1"
        });
        Assert.NotNull(login.RefreshToken);
        Assert.NotNull(login.Token);
        Assert.Single(await _context.RefreshToken.AsNoTracking().ToListAsync());

        var rotated = await _service.RefreshTokenAsync(new RefreshTokenRequestDTO
        {
            RefreshToken = login.RefreshToken
        });
        Assert.NotEqual(login.RefreshToken, rotated.RefreshToken);
        Assert.False(string.IsNullOrEmpty(rotated.Token));

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.RefreshTokenAsync(new RefreshTokenRequestDTO
            {
                RefreshToken = login.RefreshToken
            }));

        Assert.All(await _context.RefreshToken.AsNoTracking().ToListAsync(),
            token => Assert.True(token.IsRevoked));

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.RefreshTokenAsync(new RefreshTokenRequestDTO
            {
                RefreshToken = rotated.RefreshToken
            }));

        var secondLogin = await _service.Login(new AuthRequestDTO
        {
            Username = "alice",
            Password = "secret1"
        });
        await _service.LogoutAsync(login.UserId, secondLogin.RefreshToken!);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.RefreshTokenAsync(new RefreshTokenRequestDTO
            {
                RefreshToken = secondLogin.RefreshToken
            }));
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
