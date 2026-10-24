# 🍳 Panic Kitchen - Game Backend Server

Backend Server cho game Unity **Panic Kitchen**, được xây dựng trên nền tảng **ASP.NET Core (.NET 9)**, **Entity Framework Core**, **PostgreSQL**, **SignalR Realtime WebSocket**, tích hợp **Cloudinary** (quản lý Avatar) và **Firebase Admin SDK** (xác thực Google OAuth).

---

## 📑 Mục Lục
1. [Yêu Cầu Hệ Thống & Hướng Dẫn Cài Đặt Docker](#1-yêu-cầu-hệ-thống--hướng-dẫn-cài-đặt-docker)
2. [Cấu Hình Môi Trường (.env & Firebase Key)](#2-cấu-hình-môi-trường-env--firebase-key)
3. [Khởi Động Lần Đầu Với Docker](#3-khởi-động-lần-đầu-với-docker)
4. [Các Lệnh Cập Nhật Docker Khi Thay Đổi Code](#4-các-lệnh-cập-nhật-docker-khi-thay-đổi-code)
5. [Chế Độ Chạy Development Trực Tiếp (Không Qua Docker API)](#5-chế-độ-chạy-development-trực-tiếp-không-qua-docker-api)
6. [Kiểm Tra & Kiểm Thử Hệ Thống](#6-kiểm-tra--kiểm-thử-hệ-thống)
7. [Các Lỗi Thường Gặp & Cách Khắc Phục (Troubleshooting)](#7-các-lỗi-thường-gặp--cách-khắc-phục-troubleshooting)

---

## 1. Yêu Cầu Hệ Thống & Hướng Dẫn Cài Đặt Docker

### Yêu cầu tối thiểu:
* **Docker & Docker Compose** (Khuyên dùng Docker Desktop cho Windows/macOS).
* (Tùy chọn) **.NET 9 SDK** và **EF Core CLI** (nếu muốn debug trực tiếp hoặc chạy migration từ máy host).

---

### Hướng dẫn cài đặt Docker Desktop:

#### 🔹 Dành cho Windows:
1. **Bật tính năng WSL 2 (Windows Subsystem for Linux)**:
   * Mở **PowerShell** bằng quyền Administrator và chạy lệnh:
     ```powershell
     wsl --install
     ```
   * Khởi động lại máy tính nếu được yêu cầu.
2. **Tải và cài đặt Docker Desktop**:
   * Truy cập trang chủ: [https://www.docker.com/products/docker-desktop/](https://www.docker.com/products/docker-desktop/)
   * Tải bản **Docker Desktop for Windows**.
   * Chạy file cài đặt, tại bước lựa chọn, tích chọn **Use WSL 2 instead of Hyper-V (recommended)**.
3. **Kiểm tra**:
   * Mở Docker Desktop và chờ icon cá voi chuyển sang màu xanh (Engine running).
   * Mở Terminal / PowerShell gõ kiểm tra:
     ```bash
     docker --version
     docker compose version
     ```

#### 🔹 Dành cho macOS:
* Tải bản cài đặt Apple Silicon (M1/M2/M3) hoặc Intel chip từ trang chủ Docker. Kéo vào thư mục `Applications` và khởi động.

#### 🔹 Dành cho Linux (Ubuntu/Debian):
```bash
sudo apt-get update
sudo apt-get install -y docker.io docker-compose-plugin
sudo usermod -aG docker $USER
# Đăng xuất và đăng nhập lại để áp dụng quyền docker
```

---

## 2. Cấu Hình Môi Trường (.env & Firebase Key)

Trước khi build và chạy server, team cần chuẩn bị 2 file cấu hình tại thư mục `_Server/`:

### Bước 2.1: Tạo file `.env`
Từ thư mục `_Server/`, copy file mẫu `.env.example` thành `.env`:
* **Trên Windows PowerShell / CMD**:
  ```powershell
  copy .env.example .env
  ```
* **Trên Git Bash / Linux / macOS**:
  ```bash
  cp .env.example .env
  ```

Mở file `.env` vừa tạo và điền các thông số:
```env
# Database Configuration
POSTGRES_USER=panicKichenDB
POSTGRES_PASSWORD=PK012345678
POSTGRES_DB=gamedb
POSTGRES_HOST=postgres
POSTGRES_PORT=5432

# JWT Authentication
JWT_SECRET=daylamasecretjwtchogamepanickitchen01_thay_bang_chuoi_dai_ngau_nhien
JWT_ISSUER=GameBackend
JWT_AUDIENCE=GameClient
JWT_ACCESS_TOKEN_MINUTES=60
JWT_REFRESH_TOKEN_DAYS=7

# Server Secret Key
SERVER_API_KEY=super-secret-key-panic-kitchen

# Firebase Admin SDK
FIREBASE_CREDENTIAL_PATH=/app/serviceAccountKey.json

# Cloudinary (Quản lý Upload Avatar)
CLOUDINARY_CLOUD_NAME=dien_cloud_name_tai_day
CLOUDINARY_API_KEY=dien_api_key_tai_day
CLOUDINARY_API_SECRET=dien_api_secret_tai_day
```
*(Nếu chưa có tài khoản Cloudinary, có thể tạo tài khoản miễn phí tại [cloudinary.com](https://cloudinary.com) để lấy thông tin Cloud Name, API Key, Secret).*

---

### Bước 2.2: Đặt file `serviceAccountKey.json`
* File này dùng cho Firebase Admin SDK để xác thực tài khoản Google.
* Lấy file `serviceAccountKey.json` từ trưởng nhóm hoặc từ Firebase Console dự án và đặt trực tiếp vào thư mục `_Server/` (ngang hàng với `Dockerfile` và `docker-compose.yml`).

---

## 3. Khởi Động Lần Đầu Với Docker

Từ thư mục `_Server/`, mở terminal và chạy lệnh:

### 3.1. Build và bật toàn bộ Container
```bash
docker compose up -d --build
```
> **Giải thích tham số:**
> * `up`: Bật các dịch vụ được định nghĩa trong `docker-compose.yml`.
> * `-d` (detached mode): Chạy ngầm dưới nền, không chiếm cửa sổ terminal.
> * `--build`: Ép Docker build lại image mới nhất từ mã nguồn.

---

### 3.2. Cập nhật Database (EF Core Migrations)
> **Lưu ý:** Build (kể cả `docker compose up -d --build api`) chỉ biên dịch code và tạo/cập nhật image API; lệnh này không áp dụng EF Core migration và không thay đổi schema PostgreSQL. Mỗi khi có migration mới chưa được áp dụng, chạy `dotnet ef database update` một lần từ thư mục `_Server/`. Lệnh chỉ tác động đến database trong connection string của project API. Kiểm tra `ConnectionStrings:DefaultConnection` trong `src/GameBackend.API/appsettings.json` trước khi chạy để chắc chắn đang cập nhật đúng database.

Sau khi container PostgreSQL đã chạy, chạy lệnh migration để khởi tạo các bảng trong Database:

* **Nếu máy có cài sẵn `dotnet ef`**:
  ```bash
  dotnet ef database update --project src/GameBackend.Infrastructure/GameBackend.Infrastructure.csproj --startup-project src/GameBackend.API/GameBackend.API.csproj
  ```
* **Hoặc thực thi trực tiếp bên trong Container API**:
  ```bash
  dotnet ef database update --project src/GameBackend.Infrastructure/GameBackend.Infrastructure.csproj --startup-project src/GameBackend.API/GameBackend.API.csproj
  ```

---

### 3.3. Kiểm tra trạng thái các Container
```bash
docker compose ps
```
Nếu cả 2 container `game_backend_api` và `game_backend_postgres` đều hiển thị `Up` (hoặc `running`) là hệ thống đã hoạt động ổn định!

---

## 4. Các Lệnh Cập Nhật Docker Khi Thay Đổi Code

Trong quá trình làm việc, khi có thành viên trong team pull code mới về hoặc chỉnh sửa code Server, hãy sử dụng các lệnh tương ứng dưới đây:

### 🔄 Cách 1: Cập nhật nhanh API khi sửa code C# (Khuyên dùng)
Database PostgreSQL vẫn giữ nguyên dữ liệu, chỉ build lại và restart service API:
```bash
docker compose up -d --build api
```

---

### 🔄 Cách 2: Khởi động lại toàn bộ hệ thống
```bash
docker compose down
docker compose up -d --build
```

---

### 🔄 Cách 3: Build sạch hoàn toàn (Không dùng Cache)
Sử dụng khi gặp lỗi lạ về cache package hoặc file rác cũ:
```bash
docker compose build --no-cache api
docker compose up -d api
```

---

### 📜 Xem Log thời gian thực để Debug:
* Xem log của API:
  ```bash
  docker compose logs -f api
  ```
* Xem 100 dòng log gần nhất:
  ```bash
  docker compose logs --tail=100 -f api
  ```
*(Bấm `Ctrl + C` để thoát màn hình log).*

---

### 🛑 Các lệnh dừng và dọn dẹp:
* **Tạm dừng hệ thống (Giữ nguyên dữ liệu database)**:
  ```bash
  docker compose down
  ```
* **Dừng và XÓA TOÀN BỘ dữ liệu Database (Reset sạch về trạng thái ban đầu)**:
  ```bash
  docker compose down -v
  ```
  *(Cờ `-v` sẽ xóa Docker Volume `postgres_data`).*

---

## 5. Chế Độ Chạy Development Trực Tiếp (Không Qua Docker API)

Nếu bạn cần viết code, đặt breakpoint, hoặc cần tính năng **Hot Reload** mà không muốn phải rebuild Docker container sau mỗi lần sửa code:

1. **Bật riêng Database PostgreSQL trên Docker**:
   ```bash
   docker compose up -d postgres
   ```
2. **Sửa `POSTGRES_HOST=localhost`** trong file `.env` (vì chạy từ máy host truy cập vào container DB qua port forward).
3. **Chạy API trực tiếp bằng .NET SDK**:
   ```bash
   dotnet run --project src/GameBackend.API
   ```
API sẽ lắng nghe tại `http://localhost:5000` hoặc cổng được cấu hình trong `launchSettings.json`.

---

## 6. Kiểm Tra & Kiểm Thử Hệ Thống

Sau khi khởi động thành công:

| Dịch vụ / Tính năng | Địa chỉ truy cập | Ghi chú |
| :--- | :--- | :--- |
| **Swagger UI (REST API)** | [http://localhost:5000/swagger](http://localhost:5000/swagger) | Giao diện test toàn bộ API trực quan |
| **SignalR Realtime Hub** | `ws://localhost:5000/hubs/presence` | Hub WebSocket quản lý trạng thái online |
| **PostgreSQL Database** | `localhost:5432` (hoặc port trong `.env`) | Dùng DBeaver/pgAdmin kết nối |

### Test nhanh SignalR:
Mở file `test-signalr.html` có sẵn trong thư mục `_Server/` bằng trình duyệt để kiểm tra bắt tay WebSocket và nhận broadcast trạng thái online/offline.

---

## 7. Các Lỗi Thường Gặp & Cách Khắc Phục (Troubleshooting)

### ❌ 1. Lỗi xung đột cổng `5000` hoặc `5432`
* **Triệu chứng**: `Bind for 0.0.0.0:5000 failed: port is already allocated`.
* **Khắc phục**:
  * Kiểm tra ứng dụng nào đang chiếm cổng (ví dụ: máy đã cài sẵn PostgreSQL local đang chạy nền chiếm port 5432).
  * Trong file `.env`, đổi `POSTGRES_PORT=5433` và map lại trong `docker-compose.yml`.

### ❌ 2. Lỗi `serviceAccountKey.json not found`
* **Triệu chứng**: Container API bị văng hoặc restart liên tục do không tìm thấy file Firebase key.
* **Khắc phục**: Đảm bảo file `serviceAccountKey.json` đã được đặt tại thư mục gốc `_Server/`.

### ❌ 3. Docker báo lỗi `WSL 2 installation is incomplete`
* **Khắc phục**: Chạy lệnh `wsl --update` trong PowerShell (Admin), sau đó restart Docker Desktop.

### ❌ 4. Lỗi 401 Unauthorized khi gọi API có yêu cầu đăng nhập
* **Khắc phục**:
  1. Gọi API `POST /api/auth/login` để lấy chuỗi `AccessToken`.
  2. Bấm nút **Authorize** (ổ khóa màu xanh ở góc trên bên phải Swagger UI).
  3. Điền theo định dạng: `Bearer <chuỗi_token_vừa_lấy>` và bấm Authorize.
