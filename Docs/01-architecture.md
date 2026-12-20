# 01 — Kiến trúc tổng thể

> Đọc file này trước khi làm bất kỳ việc gì trong dự án.

## Tổng quan

**Panic Kitchen** — game nấu ăn multiplayer co-op (kiểu Overcooked). Unity 6000.1.17f1, URP (2 quality tier: `Mobile_RPAsset` / `PC_RPAsset`), Input System mới, TextMeshPro, DOTween. Multiplayer bằng **Netcode for GameObjects 2.4.4** + **Unity Relay** (join code). Có **backend riêng** (`_Server/`, ASP.NET Core 9 + PostgreSQL + SignalR + Cloudinary + Firebase Admin) lo auth/friend/lobby/leaderboard/profile.

Version: `0.1.0`, companyName `DefaultCompany` (chưa đổi). 3 scene trong build: Bootstrap → MainMenu → Gameplay.

## Chia khu code

```
Assets/
├── _Menu/          # Bootstrap, auth, main menu, lobby, character select.
│                   # KHÔNG có asmdef riêng → nằm trong Assembly-CSharp
│   ├── Modules/F1_Presentation/   # View/Controller các màn hình menu
│   ├── Modules/F2_Runtime/        # Controller logic mainmenu (auth, lobby...)
│   ├── Modules/F3_Data/           # API clients, DTO, ScriptableObject DB, SignalR client
│   ├── Modules/F4_Core/           # Core menu-side
│   └── Prefabs/, Scenes/          # Bootstrap_Scene.unity, MainMenu_Scene.unity
├── _Project/       # Gameplay và công cụ editor, chia assembly theo module.
│   └── Modules/
│       ├── F1_Gameplay/    # Gameplay, NetworkGameplay, UI, Feel
│       ├── F2_RuntimeEntities/  # Player, Stations, Holdables, ObjectSpawner
│       ├── F3_ItemData/    # PanicKitchen.Item (ScriptableObject item/dish)
│       └── F4_Core/        # PanicKitchen.Core + PanicKitchen.Network.Core
├── _Shared/        # DongChiMin.Shared (extension/helper)
├── _Server/        # (ngoài Assets/) backend ASP.NET Core — xem 06-backend.md
├── Resources/      # ServerNotificationPanel.prefab
└── Scenes/SampleScene.unity   # scene mẫu, không dùng
```

## Assembly dependency graph

`Assets/_Project` có 11 asmdef runtime và 2 asmdef dành cho Editor. `Assets/_Shared` có 1 asmdef runtime. Bảng dưới liệt kê các tham chiếu trực tiếp trong `.asmdef`.

| Assembly | Path | References |
|---|---|---|
| PanicKitchen.Core | `_Project/Modules/F4_Core/Core` | — (layer đáy) |
| DongChiMin.Shared | `_Shared/` | Unity.InputSystem |
| PanicKitchen.Item | `_Project/Modules/F3_ItemData` | Core, Shared |
| PanicKitchen.Network.Core | `_Project/Modules/F4_Core/NetworkCore` | Core, Unity.Netcode.Runtime |
| PanicKitchen.Holdable | `.../Holdables` | Core, **Item** |
| PanicKitchen.Stations | `.../Stations` | Core, **Item** |
| `Player` | `.../Player` | Core, Shared, Unity.InputSystem |
| LabDiner.LocalObjectSpawner | `.../ObjectSpawner` | — |
| PanicKitchen.Feel | `.../F1_Gameplay/Feel` | — |
| PanicKitchen.Gameplay | `.../F1_Gameplay/Gameplay` | Feel, Item, Core, LocalObjectSpawner, Shared, Network.Gameplay, UI, Netcode, TextMeshPro, InputSystem, RenderPipelines.Core.Runtime, DOTween.Modules |
| PanicKitchen.Network.Gameplay | `.../F1_Gameplay/NetworkGameplay` | Feel, Player, Holdable, Stations, Item, Core, Shared, LocalObjectSpawner, Netcode, Collections |
| PanicKitchen.UI | `.../F1_Gameplay/UI` | TextMeshPro, Network.Core, Core, Shared, Item, Network.Gameplay |
| PanicKitchen.Network.Gameplay.Editor | `.../NetworkGameplay/Editor` | Feel, Network.Gameplay, Item, Network.Core, Netcode, LocalObjectSpawner, Stations, Holdable, Core, UnityEngine.UI |
| PanicKitchen.LevelEditor | `.../NetworkGameplay/LevelEditor` | Network.Gameplay, Network.Gameplay.Editor, Item, Netcode |

`PanicKitchen.Feel` chứa event và cấu hình hiệu ứng. `Network.Gameplay` phát sự kiện, còn `GameFeelDirector` trong `PanicKitchen.Gameplay` phát SFX/VFX cục bộ. Hai assembly Editor chứa công cụ dựng, chỉnh và kiểm tra layout. `PanicKitchen.LevelEditor` dùng ràng buộc `UNITY_EDITOR`.

## Khu `Assets/_Shared` (assembly `DongChiMin.Shared`)

| Nhóm | Class chính | Trách nhiệm |
|---|---|---|
| BaseClass UI | `BasePanel`/`BasePanel<T>` (abstract) | Lớp cơ panel: background CanvasGroup fade (DOTween), raise `UIPanelEvent` khi Show/Hide |
| | `BaseUIEffect` (abstract), `FadeSlideEffect`, `PopScaleEffect`, `StaggeredPanelEffect`, `ClickOutsideDetector` | Hiệu ứng mở/đóng UI (DOTween); click-outside đóng popup |
| | `InputReader` | Input chuột/cảm ứng toàn cục — static event `OnTap`, `OnDrag`, `OnGlobalClick` dùng chung UI + raycast 3D |
| DesignPattern | `Singleton<T>`, `SceneObjectPooling<T>` | MB singleton (tự hủy trùng, tùy chọn DontDestroyOnLoad); object pool khởi tạo dần theo frame |
| Event | `GameEvent<T>` (abstract SO), `UIPanelEvent` | Event channel ScriptableObject — `Register/Unregister(listener, priority)`, Raise |
| Extensions | `JSONExecutor` (static, Newtonsoft + Base64 file I/O), `RaycastTouch`, `SafeAreaHandler` | Helper; raycast 3D vào `IInteractable` (legacy); co giãn theo `Screen.safeArea` |
| File/Save | `PlayerSave`, `PlayerSaveFile`, `SaveManager` | Tiến trình người chơi — **dữ liệu match-3 legacy, chưa dùng cho gameplay kitchen**; auto-save 10s + on quit/pause |
| Interface | `IInteractable` (bản cũ 4 method — gameplay network dùng bản `PanicKitchen.Core.IInteractable` riêng), `IUIPanel` (marker) | |
| Session Data | `CharacterSessionData` (static) — `LocalCharacterIndex`; `GameplaySessionData` + `SessionPlayerInfo` + `GameSessionSnapshot` (static) | **Cầu nối dữ liệu duy nhất lobby → gameplay**: host build snapshot, client nhận qua MSG_SESSION_SNAPSHOT rồi khởi tạo scene Gameplay từ đó |

`DongChiMin.Shared` được tham chiếu từ `Assembly-CSharp` qua `autoReferenced`. Các assembly riêng khai báo tham chiếu tới `_Shared` trong `.asmdef` khi cần. Các manager `_Menu` dùng `Singleton<T>` của `PanicKitchen.Core`.

## Stack ngoài Unity

- **Backend HTTP**: `_Server` — ASP.NET Core 9, EF Core + PostgreSQL (Docker port 5000:8080), SignalR hub `PresenceHub`, Cloudinary (avatar), Firebase Admin (Google OAuth). Chi tiết: [06-backend.md](06-backend.md).
- **Client API**: `Assets/_Menu/Modules/F3_Data/Api/` — `ApiConfig.BaseServerUrl` từ env `SERVER_BASE_URL` (mặc định `http://localhost:5000`), env load từ `Assets/StreamingAssets/client.env`.
- **Unity Gaming Services**: Relay 1.2.0 (join code multiplayer) và Unity Authentication ẩn danh để sử dụng Relay. Luồng Google/Firebase xác thực tài khoản game với backend riêng. Xem [04-network.md](04-network.md).
- **Tools**: MCP For Unity (`com.coplaydev.unity-mcp`) — HTTP MCP server port 8080; ParrelSync (test multiplayer 2 editor); NativeFilePicker.

## Conventions đáng chú ý (quan sát từ code)

- **MVC 3 lớp cho UI**: `XxxView` (MonoBehaviour, hiện UI) + `XxxController` (logic nghiệp vụ) + `XxxUIController` (bắt event UI gọi Controller) — gặp ở cả _Menu và _Project. Prefab panel thường chứa đủ 3 lớp.
- **Network Adapter pattern**: mỗi entity gameplay có class logic local + `XxxNetworkAdapter` (NetworkBehaviour) bọc lại để sync (vd `Plate` + `PlateNetworkAdapter`, `Sink` + `SinkNetworkAdapter` + `SinkNetworkPause`).
- **Naming di sản**: dự án cũ tên **LabDiner** → assembly `LabDiner.LocalObjectSpawner`, namespace cũ có thể còn rải rác; prefab `_Menu/Prefabs/Player/Player.prefab` là bản trùng tên với `_Project/.../Player.prefab` (cả 2 đều đăng ký network prefab).
- **Folder prefix `_`**: `_Menu`, `_Project`, `_Shared` sort lên đầu Project window.

## Lệnh/Docker nhanh

```bash
# Backend
cd _Server && docker compose up -d     # API: http://localhost:5000, PostgreSQL ở port riêng (xem docker-compose.yml)
# Chạy trực tiếp không docker: xem README trong _Server/
```

## Audio (SFX / UI / ambience)

- **Gameplay SFX**: `GameFeelEvents.Raise(FeelEvent…)` → `GameFeelDirector` phát theo `Resources/GameFeelConfig.asset` (dựng bằng `PanicKitchen/Game Feel/Build Config`, bảng cue trong `GameFeelConfigBuilder`). `FeelCue.spatial` = 3D theo trạm; âm cảnh `ambienceClips` lặp suốt màn. Event mới: `TrashItem` (ClientRpc từ `TrashCanNetworkAdapter`), `PlayerSpawn`, `Dash`, `LevelPassed`.
- **UI SFX**: `UiSfxEvents.Play(UiSfx)` (assembly Feel) → `UiSfxPlayer` (_Menu/F4_Core/Audio, tự dựng lúc chạy, đọc `Resources/UiSfxLibrary.asset`). Toast Success/Error tự có âm; `UiButtonSound` tự gắn vào mọi Button (chọn Click/Back/ConfirmImportant theo tên + chữ nút; scene Gameplay chỉ nút Leave/Return/Start có tiếng).
- **Mixer**: `Assets/_Shared/Audio/PanicKitchenMain.mixer` (Music / SFX / UI / Ambience). Dựng lại tất cả: menu `PanicKitchen/Audio/Build All`.
- Clip ngoài OC2 nằm ở `Assets/_Shared/Audio/UI/`. Một số `.wav` Overcooked (item_pickup/putdown, UI_Button_Drop, UIPop_03) đã vá header RIFF (size = 0) để Unity import được.
- Chưa có: nhạc nền (menu/lobby/màn chơi/tổng kết — chờ chọn thêm), `WorldSO.music` chưa được ai phát; nhạc gấp mới chỉ tăng pitch `AudioManager.musicSource` khi `LevelEnding`.

## Cheat Panel (chỉ Editor + Development Build)

- **Phím tắt**: `` ` `` (Backquote, dưới Esc) mở/đóng; không mở khi đang gõ vào ô input. Panel đen alpha thấp, kéo bằng thanh tiêu đề, canvas sortingOrder 32000. Release build không tạo panel (code bọc `#if UNITY_EDITOR || DEVELOPMENT_BUILD`).
- **Đăng ký**: `DongChiMin.Shared.Cheats.CheatRegistry.GetOrCreateTab("Tên", order).AddButton/AddToggle/AddLabel(...)` (`_Shared/Cheats/`). Module nào cũng đăng ký được trong `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`; `IsEnabled` để làm mờ nút.
- **UI**: assembly `PanicKitchen.Cheats` (`_Project/Modules/F1_Gameplay/Cheats/`): `CheatPanelBootstrap` (canvas + phím tắt), `CheatPanelView` (dựng tab/nút từ registry), `CheatPanelDrag`; prefab `Resources/CheatPanel` dựng bởi menu `PanicKitchen/Cheats/Build Panel Prefab` (Editor asmdef riêng).
- **Tab Gameplay** (`GameplayCheatTab`): điểm ±, thêm/hoàn thành order, ±30s, kết thúc level, chặt nhanh x5, chạy nhanh x1.5, bỏ cooldown dash — đi qua `CheatController` (host-only, ClientRpc đồng bộ hệ số `GameplayCheatModifiers` tới mọi máy; reset khi despawn).
- **Tab System** (`_Menu/Modules/F4_Core/Cheat/SystemCheatTab.cs`): mở khóa mọi level (`DebugUnlockState`, dùng chung với nút UNLOCK ALL) và xóa dữ liệu cá nhân (`PersonalDataReset`, hỏi `ConfirmData.Ask`; giữ token, cài đặt, kết quả chưa gửi). Thêm key per-user mới → thêm vào `PersonalDataReset.KeyPrefixes`.
