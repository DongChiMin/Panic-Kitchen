# Game Backend

Backend Server cho game Unity sử dụng Netcode for GameObjects (NGO) Dedicated Server.

## Kiến trúc

* **Backend**: Xử lý dữ liệu persistent (Authentication, Friends, Progress, High Score).
* **Game Server**: NGO Dedicated Server xử lý gameplay realtime.
* **Client**: Unity Client gọi ASP.NET Core để login/nhận JWT, sau đó kết nối với NGO Dedicated Server bằng JWT. NGO Server sau trận đấu sẽ gọi ASP.NET Core để lưu kết quả.

```text
Unity Client
  ↓ (Login/Register, Get Profile)
ASP.NET Core (REST API)
  ↓
PostgreSQL (Persistent Data)
```

```text
Unity Client
  ↕ (Gameplay, Realtime)
NGO Dedicated Server
  ↕ (Server-to-Server Auth: Submit Score, Update Progress)
ASP.NET Core (REST API)
```

**Lưu ý**: Backend KHÔNG tham gia realtime gameplay. Không gửi player position, HP, attack, etc. qua API này.

## Yêu cầu

* Docker & Docker Compose
* .NET 9 SDK (Nếu chạy local không qua Docker)

## Hướng dẫn Setup

1. **Clone repository**:
   ```bash
   git clone <repo-url>
   ```

2. **Cấu hình Environment Variables**:
   Copy `.env.example` thành `.env` ở thư mục `_Server`:
   ```bash
   cp .env.example .env
   ```
   
3. **Cập nhật `.env`**:
   - Điền thông tin PostgreSQL configuration.
   - Điền Google OAuth credentials (`GOOGLE_CLIENT_ID`, `GOOGLE_CLIENT_SECRET`).

4. **Chạy Docker Compose**:
   Từ thư mục `_Server`, chạy:
   ```bash
   docker-compose up -d
   ```
   Lệnh này sẽ start cả PostgreSQL và Backend API.

5. **Chạy EF Core Migrations**:
   *(Nếu API chạy từ Docker có thể cần bash vào hoặc config auto-migration. Mặc định có thể chạy migration bằng dotnet CLI ở local để apply vào db trong docker)*:
   ```bash
   dotnet ef database update -p src/GameBackend.Infrastructure -s src/GameBackend.API
   ```

6. **Mở Swagger**:
   Truy cập `http://localhost:5000/swagger` để xem API documentation.

## Kiểm thử API

Bạn có thể test trực tiếp trên Swagger:
1. **Test Register**: `POST /api/auth/register`
2. **Test Email Login**: `POST /api/auth/login` (Lấy Access Token)
3. **Test Google Login**: `POST /api/auth/google`
4. **Test Profile**: `GET /api/users/me` (Cần Authorize bằng Bearer token)
5. **Test Friends**: Các endpoint trong `/api/friends`
6. **Test Progress**: Các endpoint trong `/api/progress`
7. **Test High Score**: Các endpoint trong `/api/scores`

## Cấu trúc Project

Project áp dụng Clean Architecture:
* `GameBackend.Domain`: Chứa Entities (User, Friend, FriendRequest, UserProgress, StageScore, RefreshToken).
* `GameBackend.Application`: DTOs, Interfaces, Logic (Không phụ thuộc vào Database).
* `GameBackend.Infrastructure`: EF Core DbContext, Migrations, Repositories implementations.
* `GameBackend.API`: Controllers, Swagger, DI Setup, Middleware (Exception handling).
