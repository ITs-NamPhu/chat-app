using Microsoft.AspNetCore.Http;

namespace ChatApp.Application.InterfacesCommon
{
    public interface IFileStorageService
    {
        Task<string> SaveAvatarAsync(IFormFile file, CancellationToken ct = default);
        Task<(Stream Content, string ContentType)> DownloadAsync(string key, CancellationToken ct = default);
        string CreateDownloadPresignedUrl(string key, TimeSpan expiresIn);
        string CreateUploadPresignedUrl(string key, string contentType, TimeSpan expiresIn);
        Task<bool> ExistsAsync(string objectKey, CancellationToken ct = default);
        Task<long> GetSizeAsync(string objectKey, CancellationToken ct = default);
        Task<string> MoveFromTempAsync(string tempObjectKey, string destinationFolder, CancellationToken ct = default);
        Task<bool> DeleteAsync(string objectKey, CancellationToken ct = default);
    }
}
