# k6 performance test — ChatApp API

Script: `k6-chat-api.js`

## Điều kiện trước khi chạy

1. API đang chạy (mặc định `http://localhost:5002`):
   `dotnet run --project ChatApp_BE/ChatApp.WebApi`
2. Redis đang chạy (`docker compose up -d redis`).
3. Tài khoản test đã tồn tại và có ít nhất 1 conversation.
4. Đã cài k6 (`k6 version`).

## Chạy cơ bản

```powershell
k6 run `
  -e TEST_USERNAME=alice `
  -e TEST_PASSWORD=secret `
  ChatApp_BE/loadtest/k6-chat-api.js
```

Không truyền `CONVERSATION_ID` thì script tự lấy conversation đầu tiên từ
`GET /api/conversations/recent`.

## Biến môi trường

| Biến | Mặc định | Ý nghĩa |
|------|----------|---------|
| `BASE_URL` | `http://localhost:5002` | Base URL của API |
| `TEST_USERNAME` | — (bắt buộc) | Username đăng nhập |
| `TEST_PASSWORD` | — (bắt buộc) | Password đăng nhập |
| `CONVERSATION_ID` | tự dò | Conversation dùng để đọc/gửi message |
| `MAX_VUS` | `20` | Số VU cao nhất của `chat_flow` (mặc định bằng `MaxPoolSize`) |
| `AUTH_VUS` | `2` | Số VU login liên tục; `0` để tắt scenario auth |
| `DURATION` | `2m` | Thời gian giữ tải (và thời gian scenario auth) |
| `RAMP_UP` | `30s` | Thời gian tăng tải |
| `RAMP_DOWN` | `30s` | Thời gian giảm tải |
| `SLEEP_SECONDS` | `1` | Think time giữa các vòng lặp |
| `SEND_MESSAGES` | `true` | `false` để tắt ghi message (xem mục read-only bên dưới) |
| `MESSAGE_PREFIX` | `k6 perf` | Tiền tố nội dung message do k6 gửi |

Ví dụ smoke test ngắn, không ghi dữ liệu:

```powershell
k6 run `
  -e TEST_USERNAME=alice `
  -e TEST_PASSWORD=secret `
  -e MAX_VUS=2 `
  -e DURATION=15s `
  -e RAMP_UP=5s `
  -e RAMP_DOWN=5s `
  -e AUTH_VUS=0 `
  -e SLEEP_SECONDS=0 `
  -e SEND_MESSAGES=false `
  ChatApp_BE/loadtest/k6-chat-api.js
```

Ví dụ đẩy tải cao hơn:

```powershell
k6 run `
  -e TEST_USERNAME=alice `
  -e TEST_PASSWORD=secret `
  -e MAX_VUS=100 `
  -e AUTH_VUS=5 `
  -e DURATION=5m `
  ChatApp_BE/loadtest/k6-chat-api.js
```

## Đọc kết quả

- `http_req_duration{name:login}` — p95 login (threshold < 800ms).
- `http_req_duration{name:recent_conversations}` — p95 danh sách hội thoại (< 500ms).
- `http_req_duration{name:get_messages}` — p95 tải message (< 500ms).
- `http_req_duration{name:send_message}` — p95 gửi message (< 800ms).
- `http_req_failed` — tỉ lệ request lỗi (< 1%).
- `checks` — tỉ lệ assertion đúng (> 99%).

k6 in bảng `THRESHOLDS` ở cuối; dòng nào đỏ nghĩa là vượt ngưỡng.

## Dữ liệu test ghi vào DB

Script **không hoàn toàn read-only** nếu vẫn bật các scenario mặc định:

- `SEND_MESSAGES=true` (mặc định) → mỗi vòng lặp ghi 1 message vào conversation,
  nội dung bắt đầu bằng `MESSAGE_PREFIX` (mặc định `k6 perf`).
- `AUTH_VUS>0` (mặc định `2`) → mỗi lần login ghi 1 refresh token vào bảng
  `RefreshToken` (hạn 7 ngày, không tự xoá).
- Redis unread counter có thể thay đổi theo hoạt động đọc/ghi.

Muốn **read-only thật sự**, đặt cả hai:

```powershell
-e SEND_MESSAGES=false -e AUTH_VUS=0
```

Dọn message do k6 tạo (chạy trên DB test, cân nhắc trước):

```sql
DELETE FROM "Message" WHERE "Content" LIKE 'k6 perf %';
```

Refresh token không có cột đánh dấu nguồn, nên chỉ nên chạy auth_flow trên
tài khoản test riêng và dọn theo `UserID`/thời gian nếu cần.

## Giới hạn thời gian chạy và token

Access token có hạn **15 phút** (`Jwt:ExpireMinutes` trong `appsettings.json`).
`setup()` login một lần rồi dùng lại token cho toàn bộ `chat_flow`, nên giữ:

```text
RAMP_UP + DURATION + RAMP_DOWN < 14 phút
```

Chạy soak dài hơn sẽ bắt đầu nhận 401 giữa chừng và kết quả p95/error rate
không còn phản ánh đúng. Với soak dài, chia thành nhiều lần chạy ngắn.

## Quan hệ với connection pool

`MaxPoolSize` mặc định của API là 20 (`Database:Pool` trong `appsettings.json`).
`MAX_VUS` mặc định cũng là 20. Nếu tăng VUs vượt xa số connection trong pool,
request sẽ phải chờ connection và có thể timeout — đó là backpressure thật của
hệ thống, không phải lỗi script. Theo dõi p95 và lỗi timeout trước khi tăng
`MaxPoolSize` hoặc chuyển sang Supabase pooler (port 6543).

