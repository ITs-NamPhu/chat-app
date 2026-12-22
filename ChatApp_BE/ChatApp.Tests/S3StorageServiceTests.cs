using Amazon;
using Amazon.S3;
using ChatApp.Infrastructure.Storeage;
using Microsoft.Extensions.Options;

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
