# Panic Kitchen — Tài liệu dự án (cho AI tra cứu nhanh)

> Unity **6000.1.17f1** · URP 17.1.0 · Netcode for GameObjects **2.4.4** · .NET 9 backend · Cập nhật: 2026-10-29

## Mục lục Docs/

| File | Nội dung | Khi nào đọc |
|---|---|---|
| [01-architecture.md](Docs/01-architecture.md) | Tổng quan kiến trúc, assembly graph, conventions | Đầu mỗi phiên làm việc trên dự án |
| [02-modules-menu.md](Docs/02-modules-menu.md) | Khu `_Menu` (bootstrap, auth, lobby, character select) | Khi sửa menu/lobby/auth/UI menu |
| [03-modules-project.md](Docs/03-modules-project.md) | Khu `_Project` (gameplay: player, stations, items, orders) + cảnh báo bug | Khi sửa gameplay |
| [04-network.md](Docs/04-network.md) | Luồng network (Netcode + Relay + backend SignalR), RPC map | Khi sửa multiplayer/network |
| [05-scenes-prefabs.md](Docs/05-scenes-prefabs.md) | Inventory scene & prefab, NetworkPrefabs list | Khi cần biết object nào nằm ở đâu |
| [06-backend.md](Docs/06-backend.md) | Backend `_Server/` (ASP.NET Core, API, SignalR, Docker) | Khi sửa backend hoặc API client |

## Bản đồ nhanh (đọc 30 giây)

- **3 scene trong build**: `Bootstrap_Scene` (NetworkManager + boot) → `MainMenu_Scene` (auth/lobby) → `Gameplay.unity` (chơi).
- **Code chia 2 khu**: `Assets/_Menu` (109 script, menu/lobby/auth — không asmdef riêng, Assembly-CSharp) + `Assets/_Project` (113 script, gameplay — 10 assembly `PanicKitchen.*`/`Player`/`LabDiner.*`), cộng `Assets/_Shared` (21 script, `DongChiMin.Shared`).
- **Multiplayer**: NGO 2.4.4 host-authoritative qua Unity Relay; **backend riêng** `_Server/` (ASP.NET Core + PostgreSQL + SignalR, Docker port 5000) cho auth/friend/lobby/leaderboard.
- **MVC-like pattern**: `XxxView` + `XxxController` + `XxxUIController`; entity gameplay = thân local + `XxxNetworkAdapter`. Bộ não gameplay: `PlayerInputNetworkAdapter.RequestPickDropServerRpc` (~250 dòng).
- **⚠️ Chưa hoàn chỉnh**: logic thắng/thua chưa tồn tại (event hết giờ không listener, UI kết quả chưa gắn script) — xem Docs/03 §1.8.
- **MCP Unity**: server `http://127.0.0.1:8080/mcp` (đã cấu hình `UnityMCP` trong `~/.claude.json`); Unity phải đang mở project thì tool mới dùng được.

## Quy tắc làm việc

- Path asset luôn tính từ `Assets/`, dùng `/`.
- Script mới thuộc khu nào thì đặt vào module tương ứng (xem assembly graph ở [01](Docs/01-architecture.md)) — tránh làm Assembly-CSharp phình to.
- Sau khi tạo/sửa script: kiểm tra `read_console` (MCP) hoặc chờ compile xong trước khi dùng class mới.
- Tài liệu này là **bản đồ**, không phải sự thật tuyệt đối — code là nguồn chân lý,Docs chỉ để định vị nhanh.
