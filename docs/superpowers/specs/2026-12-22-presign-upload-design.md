# Presigned upload cho ảnh/video — Design

## Intent

Hoàn thiện `MessageService.GetPresignUpload` để cấp presigned PUT URL cho client upload trực tiếp ảnh/video lên S3/MinIO, sau đó dùng `objectKey` trả về để gắn vào tin nhắn.

## Goals

- User phải là thành viên của conversation mới được cấp URL.
- Validate loại file và kích thước trước khi ký URL.
- Trả `{ uploadUrl, objectKey }` để client `PUT` file kèm đúng `Content-Type`.

## Non-goals

- Không hỗ trợ presigned upload cho `LocalFileStorageService`.
- Không làm `ConfirmUpload`, lưu media vào DB, thêm field media vào `Message`/`MessageDTO`.
- Không tích hợp frontend, không dọn file rác quá hạn.

## Known limitation

Presigned PUT chỉ ký URL theo `contentType` và không ràng buộc `Content-Length` thực tế khi client upload, nên `fileSize` chỉ là kiểm tra phía request. Khi implement `ConfirmUpload` phải `HeadObject` kiểm tra `ContentLength`/`ContentType` thật, từ chối và xoá object nếu lệch, đồng thời cấu hình lifecycle rule cho object rác.

## Decisions (đã chốt)

- **Chỉ S3/MinIO**: nếu provider là Local, `CreateUploadPresignedUrl` ném `NotSupportedException` với thông báo rõ; middleware map thành HTTP 400 kèm message. Dev bật MinIO bằng `Storage__Provider=S3`.
- **Validate**:
  - Ảnh: `image/jpeg`, `image/png`, `image/gif`, `image/webp`, tối đa 5MB.
  - Video: `video/mp4`, `video/webm`, `video/quicktime`, tối đa 50MB.
  - `contentType` được trim + lowercase trước khi so khớp; `fileSize` phải > 0; vượt giới hạn hoặc sai loại → `ArgumentException` (HTTP 400).
  - Extension lấy từ `contentType`, không tin extension trong `fileName`.
- **Object key**: `chat/{conversationId}/{userId}/{guid:N}{ext}`.
- **URL hết hạn**: 15 phút.
- **Response**: `PresignedUploadResponse { UploadUrl, ObjectKey }` (khởi tạo bằng object initializer, không cần constructor mới).

## Thay đổi chính

- `ChatApp.Application/Share/MediaValidationRules.cs` (mới): whitelist content type → extension, giới hạn dung lượng, hàm validate.
- `MessageService.GetPresignUpload`: `public async`, `await EnsureMemberAsync`, validate, sinh key, gọi `CreateUploadPresignedUrl(key, contentType, ttl)`, trả response.
- `MessageService.ConfirmUpload`: giữ trong interface nhưng tạm ném `NotSupportedException` để solution build được; làm thật ở task sau.
- `LocalFileStorageService`: implement 3 method mới của `IFileStorageService` — presign ném `NotSupportedException`, `DeleteAsync` xoá file trong `wwwroot` (chặn path traversal).
- `S3StorageService.CreateUploadPresignedUrl`: chọn scheme theo `ServiceURL` (http/https) nếu có, mặc định HTTPS — để MinIO local (`http://localhost:9000`) hoạt động.
- `GlobalExceptionMiddleware`: map `NotSupportedException` → 400 với message của exception.
- `ChatController`: thay stub bằng `POST api/chat/{conversationId:long}/presigned-url`, nhận body `RequestFileUpload` (bỏ qua `UserId`/`RoomId` trong body), lấy `userId` từ token, trả `Success(result)`.
- Tests: cập nhật helper `MessageServiceTests` (thêm mock `IFileStorageService`), thêm test cho ảnh/video hợp lệ, sai type, quá size, không phải thành viên, Local ném lỗi; test controller lấy userId từ token.

## Verification

- `dotnet build ChatApp_BE/ChatApp_BE.sln`
- `dotnet test ChatApp_BE/ChatApp_BE.sln`
