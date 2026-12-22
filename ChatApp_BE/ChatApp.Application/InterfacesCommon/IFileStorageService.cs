using Microsoft.AspNetCore.Http;

namespace ChatApp.Application.InterfacesCommon
{
    public interface IFileStorageService
    {
        Task<string> SaveAvatarAsync(IFormFile file, CancellationToken ct = default);
        Task<(Stream Content, string ContentType)> DownloadAsync(string key, CancellationToken ct = default);
        string CreateDownloadPresignedUrl(string key, TimeSpan expiresIn);
        string CreateUploadPresignedUrl(string key, string contentType, TimeSpan expiresIn);
        Task<bool> DeleteAsync(string objectKey, CancellationToken ct = default);
    }
}
