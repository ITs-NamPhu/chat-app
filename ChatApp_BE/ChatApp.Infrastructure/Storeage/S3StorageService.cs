using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using ChatApp.Application.InterfacesCommon;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace ChatApp.Infrastructure.Storeage
{
    public class S3StorageService : IFileStorageService
    {
        private readonly IAmazonS3 _s3Client;
        private readonly AwsS3Options _options;

        static S3StorageService()
        {
            AWSConfigsS3.UseSignatureVersion4 = true;
        }

        public S3StorageService(IAmazonS3 s3Client, IOptions<AwsS3Options> options)
        {
            _s3Client = s3Client;
            _options = options.Value;
        }

        public async Task<string> SaveAvatarAsync(IFormFile file, CancellationToken ct = default)
        {
            var extension = Path.GetExtension(file.FileName);
            var objectKey = $"avatars/{Guid.NewGuid():N}{extension}";

            await using var stream = file.OpenReadStream();
            await UploadAsync(objectKey, stream, string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType, ct);

            return objectKey;
        }

        public async Task UploadAsync(string key, Stream content, string contentType, CancellationToken ct = default)
        {
            var request = new PutObjectRequest
            {
                BucketName = _options.BucketName,
                Key = key,
                InputStream = content,
                ContentType = contentType
            };

            await _s3Client.PutObjectAsync(request, ct);
        }


        // (get file) không có time
        public async Task<(Stream Content, string ContentType)> DownloadAsync(string key, CancellationToken ct = default)
        {
            try
            {
                var response = await _s3Client.GetObjectAsync(new GetObjectRequest
                {
                    BucketName = _options.BucketName,
                    Key = key
                }, ct);

                return (response.ResponseStream, response.Headers.ContentType ?? "application/octet-stream");
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound || string.Equals(ex.ErrorCode, "NoSuchKey", StringComparison.OrdinalIgnoreCase))
            {
                throw new FileNotFoundException("File not found.", key, ex);
            }
        }

        // Presigned URL cho client tải file (GET) có thời hạn
        public string CreateDownloadPresignedUrl(string key, TimeSpan expiresIn)
        {
            var request = new GetPreSignedUrlRequest
            {
                BucketName = _options.BucketName,
                Key = key,
                Expires = DateTime.UtcNow.Add(expiresIn),
                Protocol = ResolveProtocol(),
                Verb = HttpVerb.GET
            };

            return _s3Client.GetPreSignedURL(request);
        }

        // Presigned URL cho client upload trực tiếp lớn S3 (PUT)
        public string CreateUploadPresignedUrl(string key, string contentType, TimeSpan expiresIn)
        {
            var request = new GetPreSignedUrlRequest
            {
                BucketName = _options.BucketName,
                Key = key,
                Expires = DateTime.UtcNow.Add(expiresIn),
                Protocol = ResolveProtocol(),
                Verb = HttpVerb.PUT,
                ContentType = contentType
            };

            return _s3Client.GetPreSignedURL(request);
        }

        private Protocol ResolveProtocol()
        {
            return _options.ServiceURL.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                ? Protocol.HTTP
                : Protocol.HTTPS;
        }
        public async Task<bool> ExistsAsync(string objectKey, CancellationToken ct = default)
        {
            try
            {
                await _s3Client.GetObjectMetadataAsync(_options.BucketName, objectKey.TrimStart('/'), ct);
                return true;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound
                || string.Equals(ex.ErrorCode, "NoSuchKey", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        public async Task<long> GetSizeAsync(string objectKey, CancellationToken ct = default)
        {
            var meta = await _s3Client.GetObjectMetadataAsync(_options.BucketName, objectKey.TrimStart('/'), ct);
            return meta.ContentLength;
        }

        public async Task<string> MoveFromTempAsync(
            string tempObjectKey,
            string destinationFolder,
            CancellationToken ct = default)
        {
            var cleanTempKey = tempObjectKey.TrimStart('/');
            var fileName = Path.GetFileName(cleanTempKey);
            var destKey = $"{destinationFolder.Trim('/')}/{fileName}";

            await _s3Client.CopyObjectAsync(new CopyObjectRequest
            {
                SourceBucket = _options.BucketName,
                SourceKey = cleanTempKey,
                DestinationBucket = _options.BucketName,
                DestinationKey = destKey
            }, ct);

            await _s3Client.DeleteObjectAsync(_options.BucketName, cleanTempKey, ct);
            return destKey;
        }

        public async Task<bool> DeleteAsync(string objectKey, CancellationToken ct = default)
        {
            await _s3Client.DeleteObjectAsync(_options.BucketName, objectKey.TrimStart('/'), ct);
            return true;
        }

    }
}
