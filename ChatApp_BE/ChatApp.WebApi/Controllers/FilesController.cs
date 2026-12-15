using ChatApp.Application.InterfacesCommon;
using Microsoft.AspNetCore.Mvc;

namespace ChatApp.WebApi.Controllers
{
    [Route("api/v1/files")]
    [ApiController]
    public class FilesController : ControllerBase
    {
        private readonly IFileStorageService _fileStorageService;

        public FilesController(IFileStorageService fileStorageService)
        {
            _fileStorageService = fileStorageService;
        }

        [HttpGet("{*key}")]
        public async Task<IActionResult> GetFile([FromRoute] string key, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return NotFound();
            }

            try
            {
                var (content, contentType) = await _fileStorageService.DownloadAsync(key, ct);
                return File(content, contentType);
            }
            catch (FileNotFoundException)
            {
                return NotFound();
            }
        }
    }
}
