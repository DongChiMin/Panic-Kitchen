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
| `GameController` | `POST /api/game/result` ghi kết quả ván (server tự tính sao, mở khóa theo `level-catalog.json`; chống ghi trùng bằng `ResultId`; level lạ trả 422), `GET /api/game/progress` đọc tiến độ người chơi. Đổi level/mốc sao/thứ tự: chạy menu Unity `Panic Kitchen/Export Level Catalog` rồi build lại container API |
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
