# Presigned Upload (Image/Video) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hoàn thiện `MessageService.GetPresignUpload` + endpoint `POST api/chat/{conversationId}/presigned-url` cấp presigned PUT URL cho ảnh/video trên S3/MinIO.

**Architecture:** Application layer validate media bằng `MediaValidationRules` rồi gọi `IFileStorageService.CreateUploadPresignedUrl`. Local provider từ chối presign bằng `NotSupportedException` (middleware map 400); S3 provider chọn http/https theo `ServiceURL` để chạy với MinIO local.

**Tech Stack:** .NET 9, ASP.NET Core Web API, AWSSDK.S3, xUnit + Moq.

**Spec:** `docs/superpowers/specs/2026-12-22-presign-upload-design.md`

## Global Constraints

- Chỉ S3/MinIO hỗ trợ presigned upload; Local ném `NotSupportedException` với message có chữ `S3`.
- Ảnh: `image/jpeg` (.jpg), `image/png` (.png), `image/gif` (.gif), `image/webp` (.webp), tối đa `5 * 1024 * 1024` bytes.
- Video: `video/mp4` (.mp4), `video/webm` (.webm), `video/quicktime` (.mov), tối đa `50 * 1024 * 1024` bytes.
- `contentType` trim + lowercase trước khi so khớp; `fileSize <= 0` bị từ chối; extension lấy từ contentType, không lấy từ `fileName`.
- Object key: `chat/{conversationId}/{userId}/{Guid.NewGuid():N}{ext}`.
- Presigned URL hết hạn 15 phút.
- Response: `PresignedUploadResponse { UploadUrl, ObjectKey }`.
- Không đổi schema DB, không implement `ConfirmUpload` thật, không sửa frontend.
- Repo đang có nhiều thay đổi WIP chưa commit: chỉ `git add` đúng các file liệt kê trong từng task.

## Review Focus

1. Dung lượng đúng biên 5MB (ảnh) / 50MB (video) phải được chấp nhận; vượt 1 byte bị từ chối.
2. `contentType` hoa/thường/khoảng trắng được chuẩn hoá; `image/jpg` không hợp lệ (chỉ `image/jpeg`); thiếu/rỗng bị từ chối.
3. `fileSize` bằng 0 hoặc âm bị từ chối trước khi gọi storage.
4. `LocalFileStorageService.DeleteAsync` với key kiểu `../` không được xoá file ngoài `wwwroot`.
5. User không thuộc conversation nhận `UnauthorizedAccessException` và storage không được gọi; key sinh ra chứa đúng conversationId/userId và extension theo content type.

---

### Task 1: Storage providers + middleware + khôi phục build baseline

**Files:**
- Modify: `ChatApp_BE/ChatApp.Infrastructure/Services/LocalFileStorageService.cs`
- Modify: `ChatApp_BE/ChatApp.Infrastructure/Storeage/S3StorageService.cs`
- Modify: `ChatApp_BE/ChatApp.Infrastructure/DependencyInjection.cs` (gán `config.RegionEndpoint` khi có `Region`, kể cả khi đã có `ServiceURL`, để SigV4 có region khi ký với MinIO)
- Modify: `ChatApp_BE/ChatApp.WebApi/Middlewares/GlobalExceptionMiddleware.cs`
- Modify: `ChatApp_BE/ChatApp.Application/Features/MessageService.cs` (chỉ đổi `GetPresignUpload` thành `public` và tạm ném `NotImplementedException`; thêm `ConfirmUpload` tạm ném `NotSupportedException`)
- Modify: `ChatApp_BE/ChatApp.WebApi/Controllers/ChatController.cs` (stub `GetPresignURL` tạm `throw new NotImplementedException();` để compile)
- Modify: `ChatApp_BE/ChatApp.Tests/MessageServiceTests.cs` (truyền mock `IFileStorageService` vào mọi lệnh `new MessageService(...)` và helper `CreateService`)
- Test: `ChatApp_BE/ChatApp.Tests/LocalFileStorageServiceTests.cs` (mới)
- Test: `ChatApp_BE/ChatApp.Tests/S3StorageServiceTests.cs` (mới)
- Test: `ChatApp_BE/ChatApp.Tests/GlobalExceptionMiddlewareTests.cs` (mới)

**Interfaces:**
- Produces: `LocalFileStorageService.CreateDownloadPresignedUrl(string key, TimeSpan expiresIn)` và `CreateUploadPresignedUrl(string key, string contentType, TimeSpan expiresIn)` ném `NotSupportedException`; `LocalFileStorageService.DeleteAsync(string objectKey, CancellationToken ct = default)` trả `false` nếu key rỗng/không tồn tại/ra ngoài `wwwroot`, `true` nếu xoá thành công.
- Produces: `S3StorageService` dùng `Protocol.HTTP` khi `_options.ServiceURL` bắt đầu bằng `http://` (không phân biệt hoa thường), ngược lại `Protocol.HTTPS`.
- Produces: `GlobalExceptionMiddleware` trả status 400, body `ApiResponse` với `ec = 400`, `em = exception.Message` cho `NotSupportedException`.
- Produces: `MessageService.ConfirmUpload(...)` public, ném `NotSupportedException`.

- [ ] **Step 1: Viết test cho Local storage, S3 scheme và middleware**

`LocalFileStorageServiceTests`:
- `CreateUploadPresignedUrl_throws_NotSupportedException_mentioning_S3`: assert `NotSupportedException`, message chứa `"S3"`.
- `DeleteAsync_removes_file_inside_webroot_and_returns_true`: tạo temp webroot + file `uploads/a.txt`, gọi `DeleteAsync("/uploads/a.txt")` → `true`, file không còn.
- `DeleteAsync_rejects_path_traversal_and_keeps_outside_file`: tạo file ngoài webroot, gọi `DeleteAsync("../outside.txt")` → `false`, file ngoài vẫn tồn tại.
- `DeleteAsync_returns_false_when_file_missing_or_key_empty`: key `"uploads/none.txt"` và `"  "` → `false`.

```csharp
// LocalFileStorageServiceTests.cs — khung chính
private static IWebHostEnvironment Env(string webRoot)
{
    var env = new Mock<IWebHostEnvironment>();
    env.SetupGet(e => e.WebRootPath).Returns(webRoot);
    env.SetupGet(e => e.ContentRootPath).Returns(webRoot);
    return env.Object;
}

[Fact]
public void CreateUploadPresignedUrl_throws_NotSupportedException_mentioning_S3()
{
    var service = new LocalFileStorageService(Env(Path.GetTempPath()));
    var ex = Assert.Throws<NotSupportedException>(() =>
        service.CreateUploadPresignedUrl("chat/1/2/a.jpg", "image/jpeg", TimeSpan.FromMinutes(15)));
    Assert.Contains("S3", ex.Message);
}
```

`S3StorageServiceTests`:
- `CreateUploadPresignedUrl_uses_http_when_ServiceURL_is_http`: tạo `AmazonS3Client("key","secret", new AmazonS3Config { ServiceURL="http://localhost:9000", ForcePathStyle=true })`, options `BucketName="chatapp"`, `ServiceURL="http://localhost:9000"`, `ForcePathStyle=true`; gọi `CreateUploadPresignedUrl("chat/1/2/a.jpg","image/jpeg",TimeSpan.FromMinutes(15))`; assert `url.StartsWith("http://localhost:9000/")` và chứa `"/chatapp/chat/1/2/a.jpg"`.
- `CreateUploadPresignedUrl_uses_https_by_default`: ServiceURL rỗng, Region `"us-east-1"` → assert `url.StartsWith("https://")`.

`GlobalExceptionMiddlewareTests`:
- `InvokeAsync_maps_NotSupportedException_to_400_with_message`: next ném `new NotSupportedException("Presigned chỉ hỗ trợ S3")`, context `DefaultHttpContext` với `Response.Body = new MemoryStream()`; sau `InvokeAsync`, assert `StatusCode == 400`, đọc body chứa `"Presigned chỉ hỗ trợ S3"` và `"400"`.

- [ ] **Step 2: Chạy test để thấy fail**

Run: `dotnet test ChatApp_BE/ChatApp_BE.sln --filter "FullyQualifiedName~LocalFileStorageServiceTests|FullyQualifiedName~S3StorageServiceTests|FullyQualifiedName~GlobalExceptionMiddlewareTests"`
Expected: FAIL do thiếu method/compile lỗi interface.

- [ ] **Step 3: Implement baseline + 3 thay đổi storage/middleware**

- `LocalFileStorageService`: thêm `CreateDownloadPresignedUrl` và `CreateUploadPresignedUrl` cùng ném `new NotSupportedException("Presigned URL chỉ hỗ trợ khi dùng S3/MinIO. Đặt Storage:Provider=S3 để sử dụng.")`; `DeleteAsync` resolve path dưới `WebRootPath ?? ContentRootPath/wwwroot`, chỉ xoá khi `fullPath` nằm trong webroot (so sánh với dấu phân cách thư mục), key rỗng hoặc file không tồn tại trả `false`.
- `S3StorageService`: thêm private `Protocol ResolveProtocol()` và dùng `Protocol = ResolveProtocol()` trong cả `CreateDownloadPresignedUrl` và `CreateUploadPresignedUrl`.
- `DependencyInjection`: nếu `!string.IsNullOrWhiteSpace(s3Options.Region)` thì luôn gán `config.RegionEndpoint = RegionEndpoint.GetBySystemName(s3Options.Region)` (kể cả khi `ServiceURL` đã được set), sau đó mới override `config.ServiceURL` nếu có.
- `GlobalExceptionMiddleware`: nhánh `else if (exception is NotSupportedException)` → `statusCode = 400`, `errorCode = 400`, `errorMessage = exception.Message`.
- `MessageService`: đổi `GetPresignUpload` thành `public` và tạm `throw new NotImplementedException();`; thêm `public Task<bool> ConfirmUpload(Guid RoomId, string ObjectKey, string OriginalFileName, string ContentType, long FileSize, IMessageService.MessageMediaType MediaType, string? Caption = null) => throw new NotSupportedException("Chưa hỗ trợ xác nhận upload.");`.
- `ChatController.GetPresignURL`: tạm `throw new NotImplementedException();`.
- `MessageServiceTests`: thêm `var storage = new Mock<IFileStorageService>();` và truyền `storage.Object` vào mọi constructor `MessageService` (kể cả helper `CreateService`).

- [ ] **Step 4: Chạy test pass + build toàn solution**

Run: `dotnet build ChatApp_BE/ChatApp_BE.sln --nologo`
Expected: Build succeeded, 0 errors.
Run: `dotnet test ChatApp_BE/ChatApp_BE.sln --filter "FullyQualifiedName~LocalFileStorageServiceTests|FullyQualifiedName~S3StorageServiceTests|FullyQualifiedName~GlobalExceptionMiddlewareTests|FullyQualifiedName~MessageServiceTests"`
Expected: PASS toàn bộ.

- [ ] **Step 5: Commit**

```bash
git add ChatApp_BE/ChatApp.Infrastructure/Services/LocalFileStorageService.cs ChatApp_BE/ChatApp.Infrastructure/Storeage/S3StorageService.cs ChatApp_BE/ChatApp.Infrastructure/DependencyInjection.cs ChatApp_BE/ChatApp.WebApi/Middlewares/GlobalExceptionMiddleware.cs ChatApp_BE/ChatApp.Application/Features/MessageService.cs ChatApp_BE/ChatApp.WebApi/Controllers/ChatController.cs ChatApp_BE/ChatApp.Tests/MessageServiceTests.cs ChatApp_BE/ChatApp.Tests/LocalFileStorageServiceTests.cs ChatApp_BE/ChatApp.Tests/S3StorageServiceTests.cs ChatApp_BE/ChatApp.Tests/GlobalExceptionMiddlewareTests.cs
git commit -m "feat: support S3 presign scheme and reject local presign"
```

---

### Task 2: MediaValidationRules + MessageService.GetPresignUpload

**Files:**
- Create: `ChatApp_BE/ChatApp.Application/Share/MediaValidationRules.cs`
- Modify: `ChatApp_BE/ChatApp.Application/Features/MessageService.cs`
- Modify: `ChatApp_BE/ChatApp.Application/DTOs/Message/MessageDTO.cs` (khởi tạo mặc định `string.Empty` cho `UploadUrl`, `ObjectKey`)
- Test: `ChatApp_BE/ChatApp.Tests/MediaValidationRulesTests.cs` (mới)
- Test: `ChatApp_BE/ChatApp.Tests/MessageServiceTests.cs`

**Interfaces:**
- Consumes: `IFileStorageService.CreateUploadPresignedUrl(string key, string contentType, TimeSpan expiresIn)`; `EnsureMemberAsync(long conversationId, long userId)`.
- Produces: `ChatApp.Application.Share.MediaValidationRules.Validate(string? contentType, long fileSize)` → `(string ContentType, string Extension)`.
- Produces: `MessageService.GetPresignUpload(long userId, long conversationId, string fileName, string contentType, long fileSize)` async trả `PresignedUploadResponse`.

- [ ] **Step 1: Viết test fail cho validation và service**

`MediaValidationRulesTests`:
- `[Theory]` các cặp hợp lệ: `("image/jpeg", 5*1024*1024, ".jpg")`, `(" image/PNG ", 1, ".png")`, `("image/gif", 10, ".gif")`, `("image/webp", 10, ".webp")`, `("video/mp4", 50*1024*1024, ".mp4")`, `("video/webm", 10, ".webm")`, `("video/quicktime", 10, ".mov")` → `Validate` trả `Extension` đúng và `ContentType` lowercase/trim.
- `Validate_rejects_unsupported_or_empty_type`: `"application/pdf"`, `"image/jpg"`, `""`, `null` → `ArgumentException`.
- `Validate_rejects_non_positive_size`: `fileSize = 0` và `-1` → `ArgumentException`.
- `Validate_rejects_oversize`: `("image/jpeg", 5*1024*1024 + 1)` và `("video/mp4", 50*1024*1024 + 1)` → `ArgumentException`.

`MessageServiceTests` (thêm helper tạo service có mock storage):
- `GetPresignUpload_returns_url_and_key_for_image`: member conv 10/user 1; storage mock `CreateUploadPresignedUrl` trả `"https://s3.example/upload"`; gọi `GetPresignUpload(1, 10, "photo.JPG", "IMAGE/JPEG", 1024)`; assert `UploadUrl == "https://s3.example/upload"`, `ObjectKey` khớp `^chat/10/1/[0-9a-f]{32}\.jpg$`; verify storage nhận đúng key, `"image/jpeg"`, `TimeSpan.FromMinutes(15)`.
- `GetPresignUpload_returns_key_for_video_at_size_limit`: `video/mp4`, `50L * 1024 * 1024`, filename `"clip.bin"`; assert key kết thúc `.mp4` và verify storage gọi với `"video/mp4"`.
- `GetPresignUpload_rejects_invalid_type_size_and_never_calls_storage`: `application/pdf` với size 10; `image/png` size `5L*1024*1024 + 1`; size 0 → `ArgumentException`; verify `CreateUploadPresignedUrl` `Times.Never`.
- `GetPresignUpload_throws_Unauthorized_when_not_member`: repo trả `null!`; assert `UnauthorizedAccessException`; storage never.
- `GetPresignUpload_propagates_local_provider_NotSupportedException`: storage mock ném `NotSupportedException("... S3 ...")`; assert exception nổi lên.

- [ ] **Step 2: Chạy test để thấy fail**

Run: `dotnet test ChatApp_BE/ChatApp_BE.sln --filter "FullyQualifiedName~MediaValidationRulesTests|FullyQualifiedName~MessageServiceTests"`
Expected: FAIL (thiếu `MediaValidationRules`, `GetPresignUpload` chưa implement).

- [ ] **Step 3: Implement `MediaValidationRules` và `GetPresignUpload`**

- `MediaValidationRules`: constants `MaxImageBytes`, `MaxVideoBytes`; bảng content type → `(extension, isVideo)` đúng Global Constraints; `Validate` chuẩn hoá, reject empty/unsupported/size <= 0/oversize bằng `ArgumentException` tiếng Việt, trả tuple.
- `MessageService`: thêm `private static readonly TimeSpan PresignedUploadExpiry = TimeSpan.FromMinutes(15);`; implement `GetPresignUpload` theo thứ tự: `await EnsureMemberAsync(conversationId, userId);` → `var (normalizedType, ext) = MediaValidationRules.Validate(contentType, fileSize);` → `objectKey = $"chat/{conversationId}/{userId}/{Guid.NewGuid():N}{ext}"` → gọi `_fileStoreageService.CreateUploadPresignedUrl(objectKey, normalizedType, PresignedUploadExpiry)` → trả `new PresignedUploadResponse { UploadUrl = url, ObjectKey = objectKey }`.
- `PresignedUploadResponse`: `UploadUrl` và `ObjectKey` khởi tạo `= string.Empty;`.

- [ ] **Step 4: Chạy test pass**

Run: `dotnet test ChatApp_BE/ChatApp_BE.sln --filter "FullyQualifiedName~MediaValidationRulesTests|FullyQualifiedName~MessageServiceTests"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add ChatApp_BE/ChatApp.Application/Share/MediaValidationRules.cs ChatApp_BE/ChatApp.Application/Features/MessageService.cs ChatApp_BE/ChatApp.Application/DTOs/Message/MessageDTO.cs ChatApp_BE/ChatApp.Tests/MediaValidationRulesTests.cs ChatApp_BE/ChatApp.Tests/MessageServiceTests.cs
git commit -m "feat: implement presigned upload validation and URL generation"
```

---

### Task 3: ChatController endpoint

**Files:**
- Modify: `ChatApp_BE/ChatApp.WebApi/Controllers/ChatController.cs`
- Test: `ChatApp_BE/ChatApp.Tests/ChatControllerTests.cs`

**Interfaces:**
- Consumes: `IMessageService.GetPresignUpload(long userId, long conversationId, string fileName, string contentType, long fileSize)`.
- Produces: `POST api/chat/{conversationId:long}/presigned-url` nhận `RequestFileUpload` body, trả `OkObjectResult` chứa `ApiResponse<PresignedUploadResponse>`.

- [ ] **Step 1: Viết test fail cho controller**

`ChatControllerTests`:
- `GetPresignURL_uses_token_user_and_route_conversation`: mock `IMessageService` trả `new PresignedUploadResponse { UploadUrl="u", ObjectKey="k" }`; set claim `NameIdentifier = "42"`; gọi `controller.GetPresignURL(7, new RequestFileUpload { UserId = 999, RoomId = 1, FileName = "a.jpg", ContentType = "image/jpeg", FileSize = 1024 })`; assert `OkObjectResult`; `Verify(s => s.GetPresignUpload(42, 7, "a.jpg", "image/jpeg", 1024), Times.Once)`; `Assert.Equal("u", ((ApiResponse<PresignedUploadResponse>)ok.Value!).Dt!.UploadUrl)` (using `ChatApp.Application.Common`).

- [ ] **Step 2: Chạy test để thấy fail**

Run: `dotnet test ChatApp_BE/ChatApp_BE.sln --filter "FullyQualifiedName~ChatControllerTests"`
Expected: FAIL (endpoint còn `NotImplementedException`).

- [ ] **Step 3: Implement endpoint**

Thay stub bằng:

```csharp
[HttpPost("{conversationId:long}/presigned-url")]
public async Task<IActionResult> GetPresignURL(
    [FromRoute] long conversationId,
    [FromBody] RequestFileUpload request)
{
    long userId = GetUserIdFromToken();
    var result = await _messageService.GetPresignUpload(
        userId,
        conversationId,
        request.FileName,
        request.ContentType,
        request.FileSize);
    return Success(result);
}
```

- [ ] **Step 4: Chạy toàn bộ build + test**

Run: `dotnet build ChatApp_BE/ChatApp_BE.sln --nologo`
Expected: Build succeeded, 0 errors.
Run: `dotnet test ChatApp_BE/ChatApp_BE.sln`
Expected: PASS toàn bộ.

- [ ] **Step 5: Commit**

```bash
git add ChatApp_BE/ChatApp.WebApi/Controllers/ChatController.cs ChatApp_BE/ChatApp.Tests/ChatControllerTests.cs
git commit -m "feat: add presigned upload endpoint for chat media"
```
