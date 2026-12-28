using ChatApp.Application.InterfacesCommon;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace ChatApp.Infrastructure.Services
{
    public class LocalFileStorageService : IFileStorageService
    {
        private const string AvatarFolder = "uploads/avatars";
        private const string PresignedUrlNotSupportedMessage =
            "Presigned URL chỉ hỗ trợ khi dùng S3/MinIO. Đặt Storage:Provider=S3 để sử dụng.";
        private readonly IWebHostEnvironment _environment;

        public LocalFileStorageService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        // lưu avatar cho local
        public async Task<string> SaveAvatarAsync(IFormFile file, CancellationToken ct = default)
        {
            var webRoot = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

            var folderPath = Path.Combine(webRoot, AvatarFolder.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(folderPath);

            var extension = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(folderPath, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream, ct);

            return $"/{AvatarFolder}/{fileName}";
        }

        public Task<(Stream Content, string ContentType)> DownloadAsync(string key, CancellationToken ct = default)
        {
            var webRoot = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

            var relative = key.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(webRoot, relative));
            var webRootFull = Path.GetFullPath(webRoot);

            if (!fullPath.StartsWith(webRootFull, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
            {
                throw new FileNotFoundException("File not found.", key);
            }

            Stream content = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var contentType = GetContentType(fullPath);
            return Task.FromResult((content, contentType));
        }

        public string CreateDownloadPresignedUrl(string key, TimeSpan expiresIn)
        {
            throw new NotSupportedException(PresignedUrlNotSupportedMessage);
        }

        public string CreateUploadPresignedUrl(string key, string contentType, TimeSpan expiresIn)
        {
            throw new NotSupportedException(PresignedUrlNotSupportedMessage);
        }

        public Task<bool> ExistsAsync(string objectKey, CancellationToken ct = default)
        {
            return Task.FromException<bool>(new NotSupportedException(PresignedUrlNotSupportedMessage));
        }

        public Task<long> GetSizeAsync(string objectKey, CancellationToken ct = default)
        {
            return Task.FromException<long>(new NotSupportedException(PresignedUrlNotSupportedMessage));
        }

        public Task<string> MoveFromTempAsync(string tempObjectKey, string destinationFolder, CancellationToken ct = default)
        {
            return Task.FromException<string>(new NotSupportedException(PresignedUrlNotSupportedMessage));
        }

        public Task<bool> DeleteAsync(string objectKey, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(objectKey) || !TryResolveWithinWebRoot(objectKey, out var fullPath))
            {
                return Task.FromResult(false);
            }

            if (!File.Exists(fullPath))
            {
                return Task.FromResult(false);
            }

            File.Delete(fullPath);
            return Task.FromResult(true);
        }

        private bool TryResolveWithinWebRoot(string objectKey, out string fullPath)
        {
            fullPath = string.Empty;
            try
            {
                var webRoot = _environment.WebRootPath
                    ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
                var webRootFull = Path.GetFullPath(webRoot);
                var relative = objectKey
                    .TrimStart('/', '\\')
                    .Replace('/', Path.DirectorySeparatorChar)
                    .Replace('\\', Path.DirectorySeparatorChar);
                var candidate = Path.GetFullPath(Path.Combine(webRootFull, relative));
                var relativeToRoot = Path.GetRelativePath(webRootFull, candidate);

                if (relativeToRoot == "."
                    || relativeToRoot == ".."
                    || relativeToRoot.StartsWith(".." + Path.DirectorySeparatorChar)
                    || Path.IsPathRooted(relativeToRoot))
                {
                    return false;
                }

                fullPath = candidate;
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return false;
            }
        }

        private static string GetContentType(string path)
        {
            return Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };
        }
    }
}
