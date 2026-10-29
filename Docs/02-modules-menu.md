# 02 — Khu `Assets/_Menu` (bootstrap · auth · menu · lobby · character select)

> ~109 script, namespace `PanicKitchen.Menu.*`, **không có asmdef riêng** → nằm trong Assembly-CSharp. MVC-ish 3 lớp: **F1_Presentation** (View) + **F2_Runtime** (Controller + UIController) + **F3_Data** (client API/data) + **F4_Core** (manager nền tảng).

## 1. Luồng khởi động

1. **`Bootstrap_Scene`** (index 0 trong build): object "Bootstrap" gắn `NetworkManager` + `UnityTransport` + `BootstrapController` (DontDestroyOnLoad → **NetworkManager sống suốt app, đi qua mọi scene**). Cùng scene: `GameFlowManager`, `LobbyData` (GO đặt tên cũ "RoomData"), `SettingManager`, `AudioManager` (BGMSource/SFXSource).
2. `BootstrapController.Start()` → init audio → `GameFlowManager.GoToMainMenu()` → load `MainMenu_Scene`.
3. `AutoLoginController.Start()`: `UserSession.LoadSessionFromDisk()` → verify token qua backend (`AccountClient`/`ProfileClient`), refresh nếu hết hạn. OK → mở panel Menu; fail → mở panel Login/Register.

**Vào gameplay**: host gọi `GameFlowManager.GoToGameplay()` = `NetworkManager.SceneManager.LoadScene("Gameplay", Single)` — client bị kéo theo tự động (chi tiết: [04-network.md](04-network.md)).

## 2. F4_Core — nền tảng (namespace `PanicKitchen.Menu.Core`)

| Class | Loại | Trách nhiệm |
|---|---|---|
| `BootstrapController` | MB Singleton | Entry point: init audio → GoToMainMenu |
| `GameFlowManager` | MB Singleton | Điều phối scene (GoToMainMenu/GoToGameplay/Quit), giữ `PlayerData[] availableCharacters` |
| `SettingManager` | MB Singleton | Facade âm lượng → wrap AudioManager |
| `AudioManager` | MB Instance | 2 AudioSource music/sfx, PlayerPrefs, event VolumeChanged |
| `LobbyManager` | MB Singleton | **Trung tâm kết nối lobby**: init UGS + anonymous auth, tạo/join/leave lobby (Relay + REST backend), heartbeat host, events tĩnh EnteredLobby/ExitedLobby |
| `LobbyNetworkManager` (+`PlayerLobbyState`) | MB pseudo-singleton | **Trung tâm Netcode**: StartHost/StartClient qua Relay, connection approval, 8 named messages, spawn player theo slot, restore player khi sang Gameplay |
| `MenuPanelEvent`/`MenuPanelCommand` | SO event + struct | **Hệ điều hướng panel** chính của cả menu (17 asset trong `Shared/MenuEvents/`) |
| `MenuCameraController` | MB Instance | ⚠️ Không được dùng (legacy) |

Điều hướng UI: mỗi panel có 1 asset `MenuPanelEvent` (Menu.asset, Lobby.asset, Login...asset...); `XxxUIController` lắng nghe event → Show/Hide `XxxView` + bật/tắt `XxxController`. Command gồm action/targetUserId/origin/onComplete cho phép chuỗi đóng-mở panel.

## 3. F3_Data — client backend (namespace `PanicKitchen.Menu.Data`)

| Class | Trách nhiệm |
|---|---|
| `ApiConfig` | Toàn bộ endpoint REST + hub URL (từ `EnvLoader` đọc `StreamingAssets/client.env`) |
| `ApiHttpClient` | HTTP chung: Bearer token, tự refresh khi 401 (1 lần), báo lỗi vào ServerNotificationData |
| `UserSession` | Phiên đăng nhập (Access/Refresh/UserId/Username/AvatarUrl), lưu PlayerPrefs "mã hóa" XOR; key riêng cho ParrelSync clone |
| `AuthClient` | Login/Register/GoogleLogin/RefreshToken |
| `GoogleOAuthPC` | OAuth Google PC: mở browser, HttpListener localhost:5200, đổi code → Firebase id_token |
| `AccountClient`, `ProfileClient` | REST account/profile (avatar multipart, change password...) |
| `FriendClient` (+`FriendRequestData`) | REST friend + cache lời mời realtime, badge đếm mới |
| `LeaderboardClient` + `TopPlayerDTO` | GET /api/leaderboard/{count} |
| `LobbyApiClient` | REST /api/lobbies: Create/Join/Leave/Close/Heartbeat/SetMap/Kick |
| `LobbyData`, `LobbyInviteData` | Singleton state lobby local; invite cache sống 10s |
| `PresenceHubClient` | SignalR client `/hubs/presence` (WS + token), dispatch về main thread qua ConcurrentQueue |
| `MenuRealtimeData` | Owner PresenceHubClient, reconnect 10s, chuyển tiếp event presence/friend-request/lobby-invite/notification |
| `ServerNotificationData` | Hàng đợi thông báo + trạng thái lỗi kết nối + auto retry |
| `CharacterDatabaseSO` (+`PlayerData` SO), `LevelDatabaseSO` (+`LevelChapter`) | DB nhân vật / màn chơi (LevelSO thuộc _Project/F3_ItemData) |

## 4. F2_Runtime — Controller (namespace `PanicKitchen.Menu.Runtime`)

**Lobby**: `LobbyController` (điều phối chính: Ready/Start/SelectLevel/Invite, pipeline vào game) · `CharacterSelectController` (prev/next → CharacterSessionData + SendCharacterSelect) · `LobbyCharacterVisualManager` (model 3D tại 4 spawn point, cache theo slot+charIndex) · `LobbyCharacterNetworkAdapter` (bridge player-list → event) · `LevelListController` (chọn màn theo chapter, unlock theo MaxStage) · `PlayerFrameItemController` (slot: avatar/kick) · `LobbyInviteController` (mời bạn).

**Mainmenu**: `MainMenuController` (menu chính, tạo lobby) · `JoinLobbyController` (nhập mã 6 số) · `AutoLoginController` · `Login/RegisterController` · `LeaderBoardController` · `SettingController` · `PlayController` (⚠️ dead code).

**Friend** (3 tab): `FriendController` (máy trạng thái tab) · `AddFriendController` · `RequestController`.

**Profile**: `ProfileController` (own vs other qua targetUserId, upload avatar NativeFilePicker) · `AccountController` · `ChangePasswordController` · `DeleteAccountController` (gõ "DeleteAccount" xác nhận) · `ProfilePanelController` (⚠️ dead code).

**Notification**: `ServerNotificationController` (**tự tạo canvas overlay persistent** từ Resources qua `RuntimeInitializeOnLoadMethod`, xử lý kick/host-disconnect → về MainMenu) · `InviteController`.

**Items**: `PlayerItemController` (Info/JoinLobby/AddFriend/UnFriend/Invite, cooldown 15s) · `InviteItemController` (accept/reject + progress bar) · `RequestItemController` · `TopItemController`.

## 5. F1_Presentation — View (namespace `PanicKitchen.Menu.Presentation`)

View chỉ chứa `[SerializeField]` + getter + `Set...()`. Chính: `LobbyView` (lớn nhất — 4 PlayerSlotUI, tự tạo LevelCard preview runtime, avatar async có cache), `CharacterSelectView`, `LevelListView`, `LevelCardView`, `LoginView`, `RegisterView`, `JoinLobbyView`, `FriendView`... ⚠️ Dead: `PauseView`, `ScoreView`, `HUDView`, `MapView`, `PlayView`.

## 6. Điểm đáng chú ý (khi sửa code khu này)

- **Heartbeat lobby chạy 2 nơi song song**: `LobbyManager.HostHeartbeatRoutine` + `LobbyController.HeartbeatRoutine` — cả 2 gọi `LobbyApiClient.HeartbeatAsync` mỗi 15s → **gấp đôi request**. Nên xoá 1 nơi.
- ~10 class `*UIController` là khuôn giống nhau — ứng viên base class chung.
- 4 chỗ tự viết JSON builder riêng (LobbyApiClient/FriendClient/ProfileClient/AuthClient) thay vì 1 helper chung.
- Avatar download + Sprite.Create lặp 4 nơi; chỉ LobbyView có cache.
- **Bảo mật**: `UserSession.SecretKey = "PanicKitchen_SuperSecret_2026"` hard-code (XOR — chỉ che mắt).
- **Editor-only fallback**: `CharacterSelectController`, `LobbyCharacterVisualManager`, `LobbyController.EnsureLevelDatabase` dùng `UnityEditor.AssetDatabase` trong `#if UNITY_EDITOR` → **build sẽ null** nếu thiếu serialize reference.
- Typos: thư mục `Enviroment`, `IF_Comfirm`/`BTN_Comfirm`, `PonitRequire`, GO "RoomData" thực ra là `LobbyData`.
- `PlayerData` (SO nhân vật) ≠ player profile DTO — dễ nhầm.
- Namespace base lẫn lộn: manager _Menu kế thừa `Singleton<T>` của `PanicKitchen.Core` (_Project/F4_Core) + dùng `DongChiMin.Shared` (_Shared) → _Menu phụ thuộc code của _Project dù không có asmdef tách.
