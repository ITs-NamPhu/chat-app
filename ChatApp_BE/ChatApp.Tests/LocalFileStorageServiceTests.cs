using ChatApp.Infrastructure.Services;
using Microsoft.AspNetCore.Hosting;
using Moq;

namespace ChatApp.Tests;

public class LocalFileStorageServiceTests
{
    private static IWebHostEnvironment Env(string webRoot)
    {
        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(e => e.WebRootPath).Returns(webRoot);
        env.SetupGet(e => e.ContentRootPath).Returns(webRoot);
        return env.Object;
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "chatapp-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void CreateUploadPresignedUrl_throws_NotSupportedException_mentioning_S3()
    {
        var service = new LocalFileStorageService(Env(Path.GetTempPath()));

        var ex = Assert.Throws<NotSupportedException>(() =>
            service.CreateUploadPresignedUrl("chat/1/2/a.jpg", "image/jpeg", TimeSpan.FromMinutes(15)));

        Assert.Contains("S3", ex.Message);
    }

    [Fact]
    public void CreateDownloadPresignedUrl_throws_NotSupportedException_mentioning_S3()
    {
        var service = new LocalFileStorageService(Env(Path.GetTempPath()));

        var ex = Assert.Throws<NotSupportedException>(() =>
            service.CreateDownloadPresignedUrl("chat/1/2/a.jpg", TimeSpan.FromMinutes(15)));

        Assert.Contains("S3", ex.Message);
    }

    [Fact]
    public async Task ExistsAsync_throws_NotSupportedException_mentioning_S3()
    {
        var service = new LocalFileStorageService(Env(Path.GetTempPath()));

        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            service.ExistsAsync("temp/chat/1/2/a.jpg"));

        Assert.Contains("S3", ex.Message);
    }

    [Fact]
    public async Task GetSizeAsync_throws_NotSupportedException_mentioning_S3()
    {
        var service = new LocalFileStorageService(Env(Path.GetTempPath()));

        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            service.GetSizeAsync("temp/chat/1/2/a.jpg"));

        Assert.Contains("S3", ex.Message);
    }

    [Fact]
    public async Task MoveFromTempAsync_throws_NotSupportedException_mentioning_S3()
    {
        var service = new LocalFileStorageService(Env(Path.GetTempPath()));

        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            service.MoveFromTempAsync("temp/chat/1/2/a.jpg", "chat/1/image"));

        Assert.Contains("S3", ex.Message);
    }

    [Fact]
    public async Task DeleteAsync_removes_file_inside_webroot_and_returns_true()
    {
        var root = CreateTempDir();
        try
        {
            var folder = Path.Combine(root, "uploads");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "a.txt");
            await File.WriteAllTextAsync(file, "x");

            var service = new LocalFileStorageService(Env(root));
            var deleted = await service.DeleteAsync("/uploads/a.txt");

            Assert.True(deleted);
            Assert.False(File.Exists(file));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task DeleteAsync_rejects_path_traversal_and_keeps_outside_file()
    {
        var root = CreateTempDir();
        var outsideName = "outside-" + Guid.NewGuid().ToString("N") + ".txt";
        var outside = Path.Combine(Path.GetDirectoryName(root)!, outsideName);
        await File.WriteAllTextAsync(outside, "x");
        try
        {
            var service = new LocalFileStorageService(Env(root));
            var deleted = await service.DeleteAsync($"../{outsideName}");

            Assert.False(deleted);
            Assert.True(File.Exists(outside));
        }
        finally
        {
            if (File.Exists(outside)) File.Delete(outside);
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task DeleteAsync_returns_false_when_file_missing_or_key_empty()
    {
        var root = CreateTempDir();
        try
        {
            var service = new LocalFileStorageService(Env(root));

            Assert.False(await service.DeleteAsync("uploads/none.txt"));
            Assert.False(await service.DeleteAsync("  "));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task DeleteAsync_returns_false_for_malformed_key()
    {
        var root = CreateTempDir();
        try
        {
            var service = new LocalFileStorageService(Env(root));

            Assert.False(await service.DeleteAsync("bad\0key"));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task DeleteAsync_rejects_absolute_and_backslash_traversal_keys()
    {
        var root = CreateTempDir();
        var outsideName = "outside-" + Guid.NewGuid().ToString("N") + ".txt";
        var outside = Path.Combine(Path.GetDirectoryName(root)!, outsideName);
        await File.WriteAllTextAsync(outside, "x");
        try
        {
            var service = new LocalFileStorageService(Env(root));

            Assert.False(await service.DeleteAsync($"..\\{outsideName}"));
            Assert.False(await service.DeleteAsync(outside));
            Assert.True(File.Exists(outside));
        }
        finally
        {
            if (File.Exists(outside)) File.Delete(outside);
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task DeleteAsync_does_not_delete_case_variant_sibling_directory_on_linux()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        var baseDir = CreateTempDir();
        var webRoot = Path.Combine(baseDir, "wwwroot");
        var sibling = Path.Combine(baseDir, "WWWROOT");
        Directory.CreateDirectory(webRoot);
        Directory.CreateDirectory(sibling);
        var file = Path.Combine(sibling, "secret.txt");
        await File.WriteAllTextAsync(file, "x");
        try
        {
            var service = new LocalFileStorageService(Env(webRoot));

            Assert.False(await service.DeleteAsync("../WWWROOT/secret.txt"));
            Assert.True(File.Exists(file));
        }
        finally
        {
            Directory.Delete(baseDir, true);
        }
    }
}
