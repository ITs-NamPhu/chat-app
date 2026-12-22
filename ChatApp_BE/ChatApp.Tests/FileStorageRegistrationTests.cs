using ChatApp.Application.InterfacesCommon;
using ChatApp.Infrastructure;
using ChatApp.Infrastructure.Services;
using ChatApp.Infrastructure.Storeage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;

namespace ChatApp.Tests;

public class FileStorageRegistrationTests
{
    private static IConfiguration Config(string? provider = null, string? bucketName = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] =
                "Host=localhost;Port=5432;Database=chat_test;Username=test;Password=test",
            ["AwsS3:Region"] = "us-east-1"
        };
        if (provider != null) values["Storage:Provider"] = provider;
        if (bucketName != null) values["AwsS3:BucketName"] = bucketName;

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    private static IHostEnvironment Env(string environmentName)
    {
        var env = new Mock<IHostEnvironment>();
        env.SetupGet(e => e.EnvironmentName).Returns(environmentName);
        return env.Object;
    }

    private static IWebHostEnvironment WebEnv(string environmentName)
    {
        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(e => e.EnvironmentName).Returns(environmentName);
        env.SetupGet(e => e.WebRootPath).Returns(Path.GetTempPath());
        env.SetupGet(e => e.ContentRootPath).Returns(Path.GetTempPath());
        return env.Object;
    }

    private static ServiceDescriptor StorageDescriptor(IServiceCollection services) =>
        services.Single(d => d.ServiceType == typeof(IFileStorageService));

    [Fact]
    public void Development_without_override_uses_local_storage()
    {
        var services = new ServiceCollection();

        services.AddFileStorage(Config(), Env(Environments.Development));

        var descriptor = StorageDescriptor(services);
        Assert.Equal(typeof(LocalFileStorageService), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void Non_development_without_override_uses_s3_storage()
    {
        var services = new ServiceCollection();

        services.AddFileStorage(Config(bucketName: "chatapp"), Env(Environments.Production));

        Assert.Equal(typeof(S3StorageService), StorageDescriptor(services).ImplementationType);
    }

    [Theory]
    [InlineData("Development", "S3", typeof(S3StorageService))]
    [InlineData("Production", "Local", typeof(LocalFileStorageService))]
    [InlineData("Production", "s3", typeof(S3StorageService))]
    [InlineData("Development", " local ", typeof(LocalFileStorageService))]
    public void Explicit_provider_overrides_environment(string envName, string provider, Type expected)
    {
        var services = new ServiceCollection();

        services.AddFileStorage(Config(provider, "chatapp"), Env(envName));

        Assert.Equal(expected, StorageDescriptor(services).ImplementationType);
    }

    [Fact]
    public void Invalid_provider_throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddFileStorage(
                Config(provider: "Minio"),
                Env(Environments.Development)));

        Assert.Contains("Storage:Provider", ex.Message);
    }

    [Fact]
    public void S3_with_bucket_name_resolves_options()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFileStorage(Config(provider: "S3", bucketName: "chatapp"), Env(Environments.Production));

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<AwsS3Options>>().Value;

        Assert.Equal("chatapp", options.BucketName);
    }

    [Fact]
    public void S3_without_bucket_name_fails_options_validation()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFileStorage(Config(provider: "S3"), Env(Environments.Production));

        using var provider = services.BuildServiceProvider();
        var ex = Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<AwsS3Options>>().Value);

        Assert.Contains("AwsS3:BucketName", ex.Message);
    }

    [Fact]
    public async Task S3_missing_bucket_fails_at_host_start()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Storage:Provider"] = "S3"
        });
        builder.Services.AddFileStorage(builder.Configuration, builder.Environment);

        using var host = builder.Build();
        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains("AwsS3:BucketName", ex.Message);
    }

    [Fact]
    public void AddInfrastructure_and_AddFileStorage_register_storage_once()
    {
        var configuration = Config(provider: "Local");
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        services.AddFileStorage(configuration, Env(Environments.Development));

        Assert.Single(services, d => d.ServiceType == typeof(IFileStorageService));
        Assert.Equal(typeof(LocalFileStorageService), StorageDescriptor(services).ImplementationType);
    }

    [Theory]
    [InlineData("Local", typeof(LocalFileStorageService))]
    [InlineData("S3", typeof(S3StorageService))]
    public void AddInfrastructure_and_AddFileStorage_resolve_storage(string provider, Type expected)
    {
        var configuration = Config(provider: provider, bucketName: "chatapp");
        var services = new ServiceCollection();
        services.AddLogging();
        var webEnv = WebEnv(Environments.Development);
        services.AddSingleton<IWebHostEnvironment>(webEnv);
        services.AddSingleton<IHostEnvironment>(webEnv);
        services.AddInfrastructure(configuration);
        services.AddFileStorage(configuration, webEnv);

        using var serviceProvider = services.BuildServiceProvider();

        Assert.IsType(expected, serviceProvider.GetRequiredService<IFileStorageService>());
    }

    [Fact]
    public void S3_provider_from_DI_signs_presigned_upload_with_sigv4_and_http_for_minio()
    {
        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] =
                "Host=localhost;Port=5432;Database=chat_test;Username=test;Password=test",
            ["Storage:Provider"] = "S3",
            ["AwsS3:BucketName"] = "chatapp",
            ["AwsS3:Region"] = "us-east-1",
            ["AwsS3:ServiceURL"] = "http://localhost:9000",
            ["AwsS3:AccessKey"] = "minioadmin",
            ["AwsS3:SecretKey"] = "minioadmin",
            ["AwsS3:ForcePathStyle"] = "true"
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        var webEnv = WebEnv(Environments.Development);
        services.AddSingleton<IWebHostEnvironment>(webEnv);
        services.AddSingleton<IHostEnvironment>(webEnv);
        services.AddInfrastructure(configuration);
        services.AddFileStorage(configuration, webEnv);
        using var serviceProvider = services.BuildServiceProvider();
        var storage = serviceProvider.GetRequiredService<IFileStorageService>();

        var url = storage.CreateUploadPresignedUrl("chat/1/2/a.jpg", "image/jpeg", TimeSpan.FromMinutes(15));

        Assert.StartsWith("http://localhost:9000/", url);
        Assert.Contains("X-Amz-Algorithm=AWS4-HMAC-SHA256", url);
        Assert.True(int.TryParse(QueryValue(url, "X-Amz-Expires"), out var expires), url);
        Assert.InRange(expires, 890, 900);
        Assert.Contains("content-type", QueryValue(url, "X-Amz-SignedHeaders") ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("us-east-1", QueryValue(url, "X-Amz-Credential") ?? string.Empty);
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
