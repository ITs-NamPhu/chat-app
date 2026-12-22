using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using ChatApp.Infrastructure.Storeage;
using Microsoft.Extensions.Options;
using Moq;
using System.Net;

namespace ChatApp.Tests;

public class S3StorageServiceTests
{
    [Fact]
    public void CreateUploadPresignedUrl_uses_http_when_ServiceURL_is_http()
    {
        var config = new AmazonS3Config
        {
            RegionEndpoint = RegionEndpoint.USEast1,
            ServiceURL = "http://localhost:9000",
            ForcePathStyle = true
        };
        using var client = new AmazonS3Client("key", "secret", config);
        var options = Options.Create(new AwsS3Options
        {
            BucketName = "chatapp",
            ServiceURL = "http://localhost:9000",
            ForcePathStyle = true
        });
        var service = new S3StorageService(client, options);

        var url = service.CreateUploadPresignedUrl("chat/1/2/a.jpg", "image/jpeg", TimeSpan.FromMinutes(15));

        Assert.StartsWith("http://localhost:9000/", url);
        Assert.Contains("/chatapp/chat/1/2/a.jpg", url);
        Assert.Contains("X-Amz-Algorithm=AWS4-HMAC-SHA256", url);
        Assert.True(int.TryParse(QueryValue(url, "X-Amz-Expires"), out var expires), url);
        Assert.InRange(expires, 890, 900);
        Assert.Contains("content-type", QueryValue(url, "X-Amz-SignedHeaders") ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CreateUploadPresignedUrl_uses_https_by_default()
    {
        var config = new AmazonS3Config
        {
            RegionEndpoint = RegionEndpoint.USEast1
        };
        using var client = new AmazonS3Client("key", "secret", config);
        var options = Options.Create(new AwsS3Options
        {
            BucketName = "chatapp",
            Region = "us-east-1"
        });
        var service = new S3StorageService(client, options);

        var url = service.CreateUploadPresignedUrl("chat/1/2/a.jpg", "image/jpeg", TimeSpan.FromMinutes(15));

        Assert.StartsWith("https://", url);
        Assert.Contains("X-Amz-Algorithm=AWS4-HMAC-SHA256", url);
    }

    private static S3StorageService CreateMockStorage(Mock<IAmazonS3> s3, string bucket = "chatapp")
    {
        return new S3StorageService(
            s3.Object,
            Options.Create(new AwsS3Options
            {
                BucketName = bucket,
                ServiceURL = "http://localhost:9000"
            }));
    }

    [Fact]
    public async Task ExistsAsync_returns_true_when_metadata_succeeds()
    {
        var s3 = new Mock<IAmazonS3>();
        s3.Setup(c => c.GetObjectMetadataAsync("chatapp", "temp/a.jpg", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetObjectMetadataResponse());
        var service = CreateMockStorage(s3);

        Assert.True(await service.ExistsAsync("temp/a.jpg"));
    }

    [Fact]
    public async Task ExistsAsync_returns_false_on_NotFound_or_NoSuchKey()
    {
        var s3 = new Mock<IAmazonS3>();
        s3.Setup(c => c.GetObjectMetadataAsync("chatapp", "temp/missing.jpg", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("missing") { StatusCode = HttpStatusCode.NotFound });
        s3.Setup(c => c.GetObjectMetadataAsync("chatapp", "temp/nokey.jpg", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("missing") { StatusCode = HttpStatusCode.BadRequest, ErrorCode = "NoSuchKey" });
        var service = CreateMockStorage(s3);

        Assert.False(await service.ExistsAsync("temp/missing.jpg"));
        Assert.False(await service.ExistsAsync("temp/nokey.jpg"));
    }

    [Fact]
    public async Task GetSizeAsync_returns_metadata_content_length()
    {
        var s3 = new Mock<IAmazonS3>();
        var metadata = new GetObjectMetadataResponse { ContentLength = 1234 };
        s3.Setup(c => c.GetObjectMetadataAsync("chatapp", "temp/a.jpg", It.IsAny<CancellationToken>()))
            .ReturnsAsync(metadata);
        var service = CreateMockStorage(s3);

        Assert.Equal(1234, await service.GetSizeAsync("temp/a.jpg"));
    }

    [Fact]
    public async Task MoveFromTempAsync_copies_then_deletes_and_returns_destination_key()
    {
        var s3 = new Mock<IAmazonS3>();
        CopyObjectRequest? copyRequest = null;
        s3.Setup(c => c.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), It.IsAny<CancellationToken>()))
            .Callback<CopyObjectRequest, CancellationToken>((request, _) => copyRequest = request)
            .ReturnsAsync(new CopyObjectResponse());
        s3.Setup(c => c.DeleteObjectAsync("chatapp", "temp/chat/1/2/a.jpg", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeleteObjectResponse());
        var service = CreateMockStorage(s3);

        var result = await service.MoveFromTempAsync("/temp/chat/1/2/a.jpg", "chat/1/image/");

        Assert.Equal("chat/1/image/a.jpg", result);
        Assert.NotNull(copyRequest);
        Assert.Equal("temp/chat/1/2/a.jpg", copyRequest!.SourceKey);
        Assert.Equal("chatapp", copyRequest.SourceBucket);
        Assert.Equal("chatapp", copyRequest.DestinationBucket);
        Assert.Equal("chat/1/image/a.jpg", copyRequest.DestinationKey);
        s3.Verify(c => c.DeleteObjectAsync("chatapp", "temp/chat/1/2/a.jpg", It.IsAny<CancellationToken>()), Times.Once);
    }

    private static string? QueryValue(string url, string key)
    {
        var query = new Uri(url).Query.TrimStart('?');
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (Uri.UnescapeDataString(parts[0]) == key)
            {
                return parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
            }
        }

        return null;
    }
}
