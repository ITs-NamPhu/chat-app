using ChatApp.Application.DTOs.User;
using ChatApp.Application.Validators;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using Microsoft.AspNetCore.Http;
using Moq;

namespace ChatApp.Tests;

public class UserValidatorsTests
{
    private static Mock<IUserRepo> Repo(bool usernameTaken = false, bool emailTaken = false)
    {
        var repo = new Mock<IUserRepo>();
        repo.Setup(r => r.ExistsByUsernameAsync(It.IsAny<string>(), It.IsAny<long?>())).ReturnsAsync(usernameTaken);
        repo.Setup(r => r.ExistsByEmailAsync(It.IsAny<string>(), It.IsAny<long?>())).ReturnsAsync(emailTaken);
        repo.Setup(r => r.GetUserByIdAsync(It.IsAny<long>())).ReturnsAsync((User?)null);
        return repo;
    }

    private static UserUpdateRequestDTO ValidTextRequest() => new()
    {
        UserId = 5,
        Username = "newuser",
        FullName = "New User",
        Email = "new@example.com"
    };

    [Fact]
    public async Task Text_update_validator_accepts_valid_request()
    {
        var validator = new UserUpdateRequestValidator(Repo().Object);

        var result = await validator.ValidateAsync(ValidTextRequest());

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Text_update_validator_rejects_duplicate_username_and_email()
    {
        var validator = new UserUpdateRequestValidator(Repo(usernameTaken: true, emailTaken: true).Object);

        var result = await validator.ValidateAsync(ValidTextRequest());

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Username đã tồn tại.");
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Email đã tồn tại.");
    }

    [Fact]
    public async Task Text_update_validator_rejects_empty_or_invalid_fields()
    {
        var validator = new UserUpdateRequestValidator(Repo().Object);

        var result = await validator.ValidateAsync(new UserUpdateRequestDTO
        {
            UserId = 5,
            Username = "",
            FullName = "",
            Email = "not-an-email"
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Username không được để trống.");
        Assert.Contains(result.Errors, e => e.ErrorMessage == "FullName không được để trống.");
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Email không hợp lệ.");
    }

    private static IFormFile File(string name, int length = 16)
    {
        return new FormFile(new MemoryStream(new byte[length]), 0, length, "Avatar", name);
    }

    [Fact]
    public async Task Avatar_update_validator_accepts_supported_extension_and_size()
    {
        var validator = new UserAvatarUpdateRequestValidator();

        var result = await validator.ValidateAsync(new UserAvatarUpdateRequestDTO
        {
            Avatar = File("photo.PNG")
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Avatar_update_validator_rejects_null_file()
    {
        var validator = new UserAvatarUpdateRequestValidator();

        var result = await validator.ValidateAsync(new UserAvatarUpdateRequestDTO
        {
            Avatar = null!
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Avatar không được để trống.");
    }

    [Fact]
    public async Task Avatar_update_validator_rejects_unsupported_extension()
    {
        var validator = new UserAvatarUpdateRequestValidator();

        var result = await validator.ValidateAsync(new UserAvatarUpdateRequestDTO
        {
            Avatar = File("malware.exe")
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Avatar chỉ chấp nhận các định dạng: .jpg, .jpeg, .png, .gif, .webp.");
    }

    [Fact]
    public async Task Avatar_update_validator_rejects_oversized_file()
    {
        var validator = new UserAvatarUpdateRequestValidator();

        var result = await validator.ValidateAsync(new UserAvatarUpdateRequestDTO
        {
            Avatar = File("big.jpg", 5 * 1024 * 1024 + 1)
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Avatar không được vượt quá 5MB.");
    }
}
