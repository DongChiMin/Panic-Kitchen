# 06 — Backend Server (`_Server/`)

> Nguồn: đọc code/config ngày 2026-10-29. Backend độc lập với Unity — chạy Docker riêng.

## Stack

- **ASP.NET Core (.NET 9)**, Clean Architecture 4 project:
  - `GameBackend.API` — controllers, `Program.cs`, `Hubs/PresenceHub.cs`
  - `GameBackend.Application` — use cases/services
  - `GameBackend.Domain` — entity
  - `GameBackend.Infrastructure` — EF Core,外部 services
- **PostgreSQL 15** (Docker `postgres:15-alpine`), **EF Core**
- **SignalR** realtime WebSocket (`PresenceHub`)
- **Cloudinary** — avatar storage
- **Firebase Admin SDK** — verify Google OAuth token (file `serviceAccountKey.json`)
- Docker: API map `5000:8080` + PostgreSQL port riêng (chi tiết `docker-compose.yml`)

## API Endpoints (Controllers)

| Controller | Chức năng |
|---|---|
| `AuthController` | Login/register (Google OAuth + Firebase verify), token |
| `AccountController` | Đổi mật khẩu, xoá tài khoản |
| `FriendController` | Friend request/list, realtime qua SignalR: `ReceiveFriendRequest` (tới người nhận), `FriendRequestAccepted` (tới người đã gửi, khi Accept hoặc tự chấp nhận do hai bên cùng gửi) |
| `LobbyController` | Tạo/tham gia lobby, mời bạn (SignalR); `POST {code}/end-game` mở lại lobby (`Playing`→`Pending`) khi Return to Room |
| `LeaderboardController` | BXH top player |
| `ProfileController` | Hồ sơ, avatar (Cloudinary) |
| `GameController` | `POST /api/game/result` ghi kết quả ván, `GET /api/game/progress` đọc tiến độ người chơi |
| `PresenceHub` (SignalR) | Online status, friend notification, lobby invite realtime |

## Phía Unity gọi backend

Client code: `Assets/_Menu/Modules/F3_Data/` (assembly của _Menu = Assembly-CSharp):

- `Api/ApiConfig.cs` — `BaseServerUrl = EnvLoader.Get("SERVER_BASE_URL", "http://localhost:5000")`
- `Api/ApiHttpClient.cs` — HTTP client chung
- `Auth/AuthClient.cs`, `Auth/UserSession.cs`, `Auth/GoogleOAuthPC.cs` (Google OAuth PC flow + Firebase)
- `Friend/FriendClient.cs`, `LeaderBoard/LeaderboardClient.cs`, `Lobby/LobbyApiClient.cs` + `LobbyData.cs`, `LobbyInviteData.cs`
- `Network/PresenceHubClient.cs`, `Network/MenuRealtimeData.cs` — SignalR client
- `Notification/ServerNotificationData.cs` + `Assets/Resources/ServerNotificationPanel.prefab` (thông báo từ server push qua SignalR)
- `Enviroment/EnvLoader.cs` — load `Assets/StreamingAssets/client.env` (chứa `SERVER_BASE_URL`, keys...)
- `Character/CharacterDatabaseSO.cs`, `Level/LevelDatabaseSO.cs` — ScriptableObject DB

File env: `Assets/StreamingAssets/client.env`, `google-services-desktop.json` (Firebase desktop), `Assets/google-services.json` (Firebase Android).

## Vận hành

```bash
cd _Server
docker compose up -d          # chạy API + PostgreSQL
docker compose up --build     # rebuild sau khi sửa code
```

- Chi tiết cài đặt/migration/troubleshooting: `_Server/README.md` (viết kỹ, tiếng Việt).
- Test SignalR nhanh: mở `_Server/test-signalr.html`.
- Chạy không Docker (dev trực tiếp): xem mục 5 README backend (cần .NET 9 SDK + EF CLI).

## Cập nhật 2026-11-19 (fix playtest 3 người)

- `GET /api/friend/search`: tối đa 20 kết quả (`SearchLimit`), **loại bạn bè + chính mình ngay trong SQL**, có từ khoá thì đọc stream và dừng khi đủ (không nạp cả bảng Users). Người lạ trả `Status = "Hidden"`, `CurrentRoomId = null`. `GET /api/profile/{id}` của người lạ cũng trả `Status = "Hidden"`.
- **Lấy lại mật khẩu** (từ nhánh `server_be`, `AccountRecoveryController`): `POST /api/auth/password-recovery/request-otp` `{Email}` → OTP 8 ký tự chữ+số gửi qua email (hạn 5 phút, 60s mới gửi lại → 429, email không tồn tại vẫn trả 200); `verify-otp` `{Email, Otp}` → `resetToken` (5 phút, 5 lần sai là huỷ); `reset-password` `{Email, ResetToken, NewPassword, ConfirmPassword}` (8–72 ký tự) → đổi mật khẩu, đổi `CurrentLoginSessionId`, thu hồi refresh token. Rate limit policy `account-recovery`. SMTP qua env `SMTP_HOST/PORT/SECURITY/USERNAME/PASSWORD/FROM_EMAIL/FROM_NAME` (mẫu `_Server/.env.smtp.example`); thiếu cấu hình → 503. Nhánh này còn mang theo: đăng nhập 1 phiên/tài khoản, xoá tài khoản có hạn chờ + `POST /api/account/restore`, khôi phục lobby (`POST /api/lobbies/{code}/confirm-recovery`).
- Khởi động server tự tính lại `User.TotalStars` = tổng sao tốt nhất mỗi stage (idempotent) để leaderboard khớp danh sách level.
