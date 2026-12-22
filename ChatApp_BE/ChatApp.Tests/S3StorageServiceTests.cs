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
    }
}
