using Microsoft.AspNetCore.Http;

namespace ChatApp.Application.InterfacesCommon
{
    public interface IFileStorageService
    {
        Task<string> SaveAvatarAsync(IFormFile file, CancellationToken ct = default);
        Task<(Stream Content, string ContentType)> DownloadAsync(string key, CancellationToken ct = default);
    }
}
