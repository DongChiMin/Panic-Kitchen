# Panic Kitchen — Tài liệu kỹ thuật dự án

> Unity **6000.1.17f1** · URP 17.1.0 · Netcode for GameObjects **2.4.4** · .NET 9 backend

## Mục lục Docs/

| File | Nội dung | Khi nào đọc |
|---|---|---|
| [01-architecture.md](01-architecture.md) | Tổng quan kiến trúc, assembly graph, conventions | Đầu mỗi phiên làm việc trên dự án |
| [02-modules-menu.md](02-modules-menu.md) | Khu `_Menu` (bootstrap, auth, lobby, character select) | Khi sửa menu/lobby/auth/UI menu |
| [03-modules-project.md](03-modules-project.md) | Khu `_Project` (gameplay: player, stations, items, orders) + cảnh báo bug | Khi sửa gameplay |
| [04-network.md](04-network.md) | Luồng network (Netcode + Relay + backend SignalR), RPC map | Khi sửa multiplayer/network |
| [05-scenes-prefabs.md](05-scenes-prefabs.md) | Inventory scene & prefab, NetworkPrefabs list | Khi cần biết object nào nằm ở đâu |
| [06-backend.md](06-backend.md) | Backend `_Server/` (ASP.NET Core, API, SignalR, Docker) | Khi sửa backend hoặc API client |

## Bản đồ nhanh (đọc 30 giây)

- **3 scene trong build**: `Bootstrap_Scene` (NetworkManager + boot) → `MainMenu_Scene` (auth/lobby) → `Gameplay.unity` (chơi).
- **Mã nguồn Unity** gồm `Assets/_Menu` (menu/lobby/auth trong `Assembly-CSharp`), `Assets/_Project` (gameplay và công cụ editor theo module) và `Assets/_Shared` (tiện ích dùng chung trong `DongChiMin.Shared`).
- **Multiplayer**: NGO 2.4.4 qua Unity Relay. Host xử lý tương tác, vật phẩm, đơn và điểm. Máy sở hữu nhân vật xử lý di chuyển cục bộ. Backend riêng `_Server/` (ASP.NET Core + PostgreSQL + SignalR, Docker port 5000) phụ trách tài khoản, bạn bè, lobby, tiến độ và bảng xếp hạng.
- **MVC-like pattern**: `XxxView` + `XxxController` + `XxxUIController`; entity gameplay = thân local + `XxxNetworkAdapter`. Bộ não gameplay: `PlayerInputNetworkAdapter.RequestPickDropServerRpc` (~250 dòng).
- **Kết quả cuối ván** được host tổng hợp khi hết giờ, gồm số đơn, điểm và số sao theo cấu hình level và số người chơi. Client hiển thị màn tổng kết và gửi kết quả của tài khoản lên backend cho các level hợp lệ. Xem [luồng gameplay](03-modules-project.md#1-chu-trình-một-ván) và [backend](06-backend.md#api-endpoints-controllers).
- **MCP Unity**: server `http://127.0.0.1:8080/mcp` (đã cấu hình `UnityMCP` trong `~/.claude.json`); Unity phải đang mở project thì tool mới dùng được.

## Quy tắc làm việc

- Path asset luôn tính từ `Assets/`, dùng `/`.
- Script mới thuộc khu nào thì đặt vào module tương ứng (xem assembly graph ở [01](01-architecture.md)) — tránh làm Assembly-CSharp phình to.
- Sau khi tạo/sửa script: kiểm tra `read_console` (MCP) hoặc chờ compile xong trước khi dùng class mới.
- Tài liệu này là **bản đồ**, không phải sự thật tuyệt đối — code là nguồn chân lý,Docs chỉ để định vị nhanh.
