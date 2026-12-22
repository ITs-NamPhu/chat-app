using ChatApp.Application.Share;

namespace ChatApp.Tests;

public class MediaValidationRulesTests
{
    [Theory]
    [InlineData("image/jpeg", 5L * 1024 * 1024, ".jpg")]
    [InlineData(" image/PNG ", 1, ".png")]
    [InlineData("image/gif", 10, ".gif")]
    [InlineData("image/webp", 10, ".webp")]
    [InlineData("video/mp4", 50L * 1024 * 1024, ".mp4")]
    [InlineData("video/webm", 10, ".webm")]
    [InlineData("video/quicktime", 10, ".mov")]
    public void Validate_accepts_supported_types_at_size_limit(string contentType, long fileSize, string expectedExtension)
    {
        var result = MediaValidationRules.Validate(contentType, fileSize);

        Assert.Equal(expectedExtension, result.Extension);
        Assert.Equal(contentType.Trim().ToLowerInvariant(), result.ContentType);
    }

    [Theory]
    [InlineData("application/pdf")]
    [InlineData("image/jpg")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_rejects_unsupported_or_empty_type(string? contentType)
    {
        Assert.Throws<ArgumentException>(() => MediaValidationRules.Validate(contentType, 10));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_rejects_non_positive_size(long fileSize)
    {
        Assert.Throws<ArgumentException>(() => MediaValidationRules.Validate("image/png", fileSize));
    }

    [Theory]
    [InlineData("image/jpeg", 5L * 1024 * 1024 + 1)]
    [InlineData("video/mp4", 50L * 1024 * 1024 + 1)]
    public void Validate_rejects_oversize(string contentType, long fileSize)
    {
        Assert.Throws<ArgumentException>(() => MediaValidationRules.Validate(contentType, fileSize));
    }
}
