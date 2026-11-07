# Panic Kitchen — Unity 6 multiplayer cooking game (PTIT)

Unity **6000.1.17f1** · URP · Netcode for GameObjects 2.4.4 + Relay · Backend ASP.NET Core riêng (`_Server/`).

## 📚 Tài liệu tra cứu nhanh — ĐỌC TRƯỚC KHI LÀM VIỆC

Toàn bộ kiến trúc dự án đã được tổng hợp trong [Docs/README.md](Docs/README.md) — vào đó xem mục lục (6 file: kiến trúc, khu _Menu, khu _Project, network, scene/prefab, backend). Khi sửa code, đối chiếu file Docs tương ứng thay vì đọc lại toàn bộ source.

## Bản đồ 30 giây

- **Scenes**: `Bootstrap_Scene` (NetworkManager+boot) → `MainMenu_Scene` (auth/lobby) → `_Project/Scenes/Gameplay.unity`.
- **Code**: `Assets/_Menu` (menu/lobby/auth, Assembly-CSharp) · `Assets/_Project` (gameplay, 9 asmdef `PanicKitchen.*`) · `Assets/_Shared` (helper) · `_Server/` (backend ngoài Unity).
- **Pattern UI**: `XxxView` + `XxxController` + `XxxUIController`; entity network có `XxxNetworkAdapter`.
- **Backend**: Docker `cd _Server && docker compose up -d` → API `http://localhost:5000`; client env trong `Assets/StreamingAssets/client.env`.

## Quy tắc

- Script mới đặt vào module đúng khu (xem assembly graph Docs/01) — không để Assembly-CSharp phình to.
- Sau khi tạo/sửa script C#: chờ Unity compile xong, check console error trước khi dùng class mới.
- Path asset tính từ `Assets/`, dùng `/`.
- **UI Unity**: hạn chế code cho thứ setup được trên scene/prefab; căn chỉnh UI bằng Layout Group / RectTransform, không bằng code runtime. Sau khi sửa prefab, gỡ override cũ trên scene instance.
- Tài liệu Docs là bản đồ định vị nhanh; code là nguồn chân lý — nếu mâu thuẫn thì tin code và cập nhật Docs.
- Git branch chính: `main`; commit tiếng Việt OK, giữ conventional prefix (`feat:`, `fix:`, `wip:`).

## Unity MCP

Server MCP đã cấu hình (`UnityMCP` → `http://127.0.0.1:8080/mcp` trong `~/.claude.json`). Yêu cầu Unity Editor đang mở project. Dùng để: đọc scene hierarchy, gọi menu item, quản lý asset, play/pause, đọc console. Nếu tool MCP không hiện trong phiên → restart session để nạp lại.
