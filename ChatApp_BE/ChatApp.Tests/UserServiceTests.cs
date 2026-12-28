using ChatApp.Application.DTOs.User;
using ChatApp.Application.Features;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.Mappings;
using ChatApp.Application.Validators;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Moq;

namespace ChatApp.Tests;

public class UserServiceTests
{
    private static readonly UserMapper UserMapper = new();

    private static IValidator<T> ValidValidator<T>()
    {
        var validator = new Mock<IValidator<T>>();
        validator.Setup(v => v.ValidateAsync(It.IsAny<T>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        return validator.Object;
    }

    private static IValidator<T> InvalidValidator<T>()
    {
        var validator = new Mock<IValidator<T>>();
        validator.Setup(v => v.ValidateAsync(It.IsAny<T>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[] { new ValidationFailure("Field", "invalid") }));
        return validator.Object;
    }

    private static UserService CreateService(
        Mock<IUserRepo> repo,
        IValidator<UserUpdateRequestDTO> textValidator,
        IValidator<UserAvatarUpdateRequestDTO> avatarValidator,
        IFileStorageService? storage = null)
    {
        return new UserService(
            repo.Object,
            UserMapper,
            textValidator,
            avatarValidator,
            storage ?? new Mock<IFileStorageService>().Object);
    }

    private static User ExistingUser() => new()
    {
        UserID = 5,
        Username = "oldname",
        FullName = "Old Name",
        Email = "old@example.com",
        AvatarUrl = "avatars/old.png"
    };

    [Fact]
    public async Task UpdateUserAsync_updates_text_fields_and_preserves_avatar()
    {
        var user = ExistingUser();
        var repo = new Mock<IUserRepo>();
        repo.Setup(r => r.GetUserByIdAsync(5)).ReturnsAsync(user);
        var storage = new Mock<IFileStorageService>();
        var service = CreateService(repo, ValidValidator<UserUpdateRequestDTO>(), ValidValidator<UserAvatarUpdateRequestDTO>(), storage.Object);

        var result = await service.UpdateUserAsync(5, new UserUpdateRequestDTO
        {
            Username = "  newname  ",
            FullName = "  New Name  ",
            Email = "  new@example.com  "
        });

        Assert.Equal("newname", user.Username);
        Assert.Equal("New Name", user.FullName);
        Assert.Equal("new@example.com", user.Email);
        Assert.Equal("avatars/old.png", user.AvatarUrl);
        Assert.Equal("newname", result.Username);
        Assert.Equal("New Name", result.FullName);
        Assert.Equal("new@example.com", result.Email);
        Assert.Equal("/api/v1/files/avatars/old.png", result.AvatarUrl);
        repo.Verify(r => r.UpdateUserAsync(user), Times.Once);
        storage.Verify(s => s.SaveAvatarAsync(It.IsAny<IFormFile>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateUserAsync_throws_and_does_not_update_when_validation_fails()
    {
        var repo = new Mock<IUserRepo>();
        var service = CreateService(repo, InvalidValidator<UserUpdateRequestDTO>(), ValidValidator<UserAvatarUpdateRequestDTO>());

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateUserAsync(5, new UserUpdateRequestDTO()));

        repo.Verify(r => r.GetUserByIdAsync(It.IsAny<long>()), Times.Never);
        repo.Verify(r => r.UpdateUserAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task UpdateUserAsync_throws_when_user_not_found()
    {
        var repo = new Mock<IUserRepo>();
        repo.Setup(r => r.GetUserByIdAsync(5)).ReturnsAsync((User?)null);
        var service = CreateService(repo, ValidValidator<UserUpdateRequestDTO>(), ValidValidator<UserAvatarUpdateRequestDTO>());

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateUserAsync(5, new UserUpdateRequestDTO()));

        repo.Verify(r => r.UpdateUserAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task UpdateUserAvatarAsync_saves_avatar_and_updates_only_avatar()
    {
        var user = ExistingUser();
        var repo = new Mock<IUserRepo>();
        repo.Setup(r => r.GetUserByIdAsync(5)).ReturnsAsync(user);
        var file = new FormFile(new MemoryStream(new byte[32]), 0, 32, "Avatar", "new.png");
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.SaveAvatarAsync(file, It.IsAny<CancellationToken>())).ReturnsAsync("avatars/new.png");
        var service = CreateService(repo, ValidValidator<UserUpdateRequestDTO>(), ValidValidator<UserAvatarUpdateRequestDTO>(), storage.Object);

        var result = await service.UpdateUserAvatarAsync(5, new UserAvatarUpdateRequestDTO { Avatar = file });

        Assert.Equal("avatars/new.png", user.AvatarUrl);
        Assert.Equal("oldname", user.Username);
        Assert.Equal("Old Name", user.FullName);
        Assert.Equal("old@example.com", user.Email);
        Assert.Equal("/api/v1/files/avatars/new.png", result.AvatarUrl);
        Assert.Equal("oldname", result.Username);
        storage.Verify(s => s.SaveAvatarAsync(file, It.IsAny<CancellationToken>()), Times.Once);
        repo.Verify(r => r.UpdateUserAsync(user), Times.Once);
    }

    [Fact]
    public async Task UpdateUserAvatarAsync_throws_and_does_not_save_when_validation_fails()
    {
        var repo = new Mock<IUserRepo>();
        var storage = new Mock<IFileStorageService>();
        var service = CreateService(repo, ValidValidator<UserUpdateRequestDTO>(), InvalidValidator<UserAvatarUpdateRequestDTO>(), storage.Object);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateUserAvatarAsync(5, new UserAvatarUpdateRequestDTO()));

        storage.Verify(s => s.SaveAvatarAsync(It.IsAny<IFormFile>(), It.IsAny<CancellationToken>()), Times.Never);
        repo.Verify(r => r.UpdateUserAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task UpdateUserAvatarAsync_throws_when_user_not_found()
    {
        var repo = new Mock<IUserRepo>();
        repo.Setup(r => r.GetUserByIdAsync(5)).ReturnsAsync((User?)null);
        var storage = new Mock<IFileStorageService>();
        var file = new FormFile(new MemoryStream(new byte[8]), 0, 8, "Avatar", "new.png");
        var service = CreateService(repo, ValidValidator<UserUpdateRequestDTO>(), ValidValidator<UserAvatarUpdateRequestDTO>(), storage.Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.UpdateUserAvatarAsync(5, new UserAvatarUpdateRequestDTO { Avatar = file }));

        storage.Verify(s => s.SaveAvatarAsync(It.IsAny<IFormFile>(), It.IsAny<CancellationToken>()), Times.Never);
        repo.Verify(r => r.UpdateUserAsync(It.IsAny<User>()), Times.Never);
    }
}
