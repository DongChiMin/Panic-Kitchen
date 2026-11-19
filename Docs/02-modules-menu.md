# 02 — Khu `Assets/_Menu` (bootstrap · auth · menu · lobby · character select)

> Namespace `PanicKitchen.Menu.*`, **không có asmdef riêng** → nằm trong Assembly-CSharp. **F1_Presentation** chứa View, **F2_Runtime** chứa Controller và UIController, **F3_Data** chứa client API và dữ liệu, **F4_Core** chứa các thành phần nền tảng.

## 1. Luồng khởi động

1. **`Bootstrap_Scene`** (index 0 trong build): object "Bootstrap" gắn `NetworkManager` + `UnityTransport` + `BootstrapController` (DontDestroyOnLoad → **NetworkManager sống suốt app, đi qua mọi scene**). Cùng scene: `GameFlowManager`, `LobbyData` (GO đặt tên cũ "RoomData"), `SettingManager`, `AudioManager` (BGMSource/SFXSource).
2. `BootstrapController.Start()` → init audio → `GameFlowManager.GoToMainMenu()` → load `MainMenu_Scene`.
3. `AutoLoginController.Start()`: `UserSession.LoadSessionFromDisk()` → verify token qua backend (`AccountClient`/`ProfileClient`), refresh nếu hết hạn. OK → mở panel Menu; fail → mở panel Login/Register. ⚠️ Nếu `LobbyManager.HasActiveLobbySession()` (quay về từ Gameplay) thì **không mở panel Menu** — đích đến là lobby ghép trận.

**Vào gameplay**: host gọi `GameFlowManager.GoToGameplay()` = `NetworkManager.SceneManager.LoadScene("Gameplay", Single)` — client bị kéo theo tự động (chi tiết: [04-network.md](04-network.md)).

**Quay về lobby (Return to Room)**: `LevelSummaryButtonController` (host) load `MainMenu_Scene` qua NGO → 2 bên vẫn giữ kết nối. Player gameplay bị đóng băng ngay trên mọi máy rồi server **despawn hẳn** (`LobbyNetworkManager`) — lobby không dùng lại object gameplay, chỉ dựng từ danh sách `LobbyPlayers`. `LobbyNetworkManager.HandleSceneLoaded` thấy `_isStarting` (= vừa ở trong ván) + `LobbyManager.HasActiveLobbySession()` → gọi `LobbyManager.NotifyReturnedToLobby()` (raise lại `EnteredLobby`) → `LobbyUIController` mở lại panel lobby + `LobbyController` dựng lại UI từ `LobbyNetworkManager.LobbyPlayers`. Chủ phòng đã ngắt kết nối thì điều kiện sai → về menu chính như cũ.

⚠️ **Backend phải được mở lại**: `StartGameAsync` đặt lobby sang `Playing`, mà ở trạng thái đó backend từ chối `SetMapAsync` ("Map selection is closed after the game starts."), `SetReadyAsync` và `StartGameAsync` ("Lobby is not pending.") → về lobby thì phải gọi `POST /api/lobbies/{code}/end-game` (host-only, `Playing` → `Pending`, giữ nguyên Ready + SelectedMap). Việc này do `LobbyManager.NotifyReturnedToLobby()` làm; `LobbyController` chờ `WhenBackendLobbyReopenedAsync()` trước khi SetMap/Ready/Start để không đua request. Điểm danh sự hiện diện đưa về `InLobby` nhờ `LobbyController.SetLobbyPresenceAsync` lúc panel lobby OnEnable.

## 2. F4_Core — nền tảng (namespace `PanicKitchen.Menu.Core`)

| Class | Loại | Trách nhiệm |
|---|---|---|
| `BootstrapController` | MB Singleton | Entry point: init audio → GoToMainMenu |
| `GameFlowManager` | MB Singleton | Điều phối scene (GoToMainMenu/GoToGameplay/Quit), giữ `PlayerData[] availableCharacters` |
| `SettingManager` | MB Singleton | Facade âm lượng → wrap AudioManager |
| `AudioManager` | MB Instance | 2 AudioSource music/sfx, PlayerPrefs, event VolumeChanged |
| `LobbyManager` | MB Singleton | **Trung tâm kết nối lobby**: init UGS + anonymous auth, tạo/join/leave lobby (Relay + REST backend), heartbeat host, events tĩnh EnteredLobby/ExitedLobby; helper tĩnh `HasActiveLobbySession()` (còn phòng + Netcode đang chạy), `NotifyReturnedToLobby()` (raise lại `EnteredLobby` khi Return to Room, đồng thời gọi `end-game` nếu là host) và `WhenBackendLobbyReopenedAsync()` (chờ request đó xong trước khi SetMap/Start/Ready) |
| `LobbyNetworkManager` (+`PlayerLobbyState`) | MB pseudo-singleton | **Trung tâm Netcode**: StartHost/StartClient qua Relay, connection approval, 8 named messages, danh sách `LobbyPlayers`; spawn player gameplay khi vào Gameplay (sau `OnLoadEventCompleted`) và despawn khi về lobby |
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
| `AvatarCache` (`F3_Data/Player/`) | Cache sprite theo URL, nhớ URL theo userId và gộp các lượt tải cùng URL. Menu, profile, lobby và các item dùng chung cache. `EditProfileController` đưa ảnh vừa cập nhật vào cache. |
| `FriendClient` (+`FriendRequestData`) | REST friend + cache lời mời realtime, badge đếm mới; "bạn mới" (`AddNewFriend` từ `FriendRequestAccepted` → toast ở `MenuRealtimeData`; `SyncNewFriendsAsync` so với tập `FR_KnownFriends_{userId}` trong PlayerPrefs để bắt lúc offline; `MarkFriendsViewed` khi đóng panel Friend) — chấm đỏ nút Friend menu + `Badge` trên tab Friend List (`FriendPanelView.friendListBadge`) |
| `LeaderboardClient` + `TopPlayerDTO` | GET /api/leaderboard/{count} |
| `LobbyApiClient` | REST /api/lobbies: Create/Join/Leave/Close/Heartbeat/SetMap/Kick/EndGame (EndGame = mở lại lobby Playing→Pending sau ván) |
| `LobbyData`, `LobbyInviteData` | Singleton state lobby local; invite cache sống 10s |
| `PresenceHubClient` | SignalR client `/hubs/presence` (WS + token), dispatch về main thread qua ConcurrentQueue |
| `MenuRealtimeData` | Owner PresenceHubClient, reconnect 10s, chuyển tiếp event presence/friend-request/lobby-invite/notification |
| `ServerNotificationData` | Hàng đợi thông báo + trạng thái lỗi kết nối + auto retry |
| `CharacterDatabaseSO` (+`PlayerData` SO), `LevelDatabaseSO` (+`LevelChapter`) | DB nhân vật / màn chơi (LevelSO thuộc _Project/F3_ItemData) |
| `GameResultClient`, `LevelProgressData` | Gửi kết quả và đọc tiến độ từ API. `GameResultReporter` ở `F2_Runtime/Shared/` nhận kết quả do gameplay phát và cập nhật dữ liệu tiến độ sau khi gửi thành công. |

## 4. F2_Runtime — Controller (namespace `PanicKitchen.Menu.Runtime`)

**Lobby**: `LobbyController` (điều phối chính: Ready/Start/SelectLevel/Invite, pipeline vào game) · `CharacterSelectController` (prev/next → CharacterSessionData + SendCharacterSelect) · `LobbyCharacterVisualManager` (model 3D tại 4 spawn point, cache theo slot+charIndex) · `LobbyCharacterNetworkAdapter` (bridge player-list → event) · `LevelListController` (chọn màn theo chapter, unlock theo MaxStage) · `PlayerFrameItemController` (slot: avatar/kick) · `LobbyInviteController` (mời bạn).

**Mainmenu**: `MainMenuController` (menu chính, tạo lobby) · `JoinLobbyController` (nhập mã 6 số) · `JoinRequestFlow` (gửi yêu cầu vào phòng qua SignalR và gọi REST join sau khi host duyệt) · `AutoLoginController` · `Login/RegisterController` · `LeaderBoardController` · `SettingController` · `PlayController` (⚠️ dead code). Xem [luồng kết nối](04-network.md#2-transport--relay--3-tầng-authentication) và các trường hợp duyệt ở [05-scenes-prefabs.md](05-scenes-prefabs.md).

**Friend** (3 tab): `FriendController` (máy trạng thái tab) · `AddFriendController` · `RequestController`.

**Profile**: `ProfileController` (own vs other qua targetUserId, upload avatar NativeFilePicker) · `AccountController` · `ChangePasswordController` · `DeleteAccountController` (gõ "DeleteAccount" xác nhận) · `ProfilePanelController` (⚠️ dead code).

**Notification**: `ServerNotificationController` (**tự tạo canvas overlay persistent** từ Resources qua `RuntimeInitializeOnLoadMethod`, xử lý kick/host-disconnect → về MainMenu) · `InviteController`.

**Items**: `PlayerItemController` (Info/JoinLobby/AddFriend/UnFriend/Invite, cooldown 15s) · `InviteItemController` (accept/reject + progress bar) · `RequestItemController` · `TopItemController`. Nút mời ẩn với người đã ở cùng lobby: `LobbyNetworkManager.IsMember(userId)` (danh sách lobby thật, không chỉ `CurrentRoomId` từ server) — áp dụng cho `PlayerItemView` (Friend/Invite mode, refresh khi `OnPlayerListChanged`), `ProfileController.UpdateInviteButton` (thêm điều kiện Online/InLobby), `InviteItemView` (ẩn Accept khi lời mời vào chính phòng mình / người xin vào đã ở trong phòng).

## 5. F1_Presentation — View (namespace `PanicKitchen.Menu.Presentation`)

View chỉ chứa `[SerializeField]` + getter + `Set...()`. Chính: `LobbyView` (lớn nhất — 4 PlayerSlotUI, tự tạo LevelCard preview runtime, avatar async có cache), `CharacterSelectView`, `LevelListView`, `LevelCardView`, `LoginView`, `RegisterView`, `JoinLobbyView`, `FriendView`... ⚠️ Dead: `PauseView`, `ScoreView`, `HUDView`, `MapView`, `PlayView`.

## 6. Điểm đáng chú ý (khi sửa code khu này)

- **Heartbeat lobby chạy 2 nơi song song**: `LobbyManager.HostHeartbeatRoutine` + `LobbyController.HeartbeatRoutine` — cả 2 gọi `LobbyApiClient.HeartbeatAsync` mỗi 15s → **gấp đôi request**. Nên xoá 1 nơi.
- ~10 class `*UIController` là khuôn giống nhau — ứng viên base class chung.
- 4 chỗ tự viết JSON builder riêng (LobbyApiClient/FriendClient/ProfileClient/AuthClient) thay vì 1 helper chung.
- **Bảo mật**: `UserSession.SecretKey = "PanicKitchen_SuperSecret_2026"` hard-code (XOR — chỉ che mắt).
- **Editor-only fallback**: `CharacterSelectController`, `LobbyCharacterVisualManager`, `LobbyController.EnsureLevelDatabase` dùng `UnityEditor.AssetDatabase` trong `#if UNITY_EDITOR` → **build sẽ null** nếu thiếu serialize reference.
- Typos: thư mục `Enviroment`, `IF_Comfirm`/`BTN_Comfirm`, `PonitRequire`, GO "RoomData" thực ra là `LobbyData`.
- `PlayerData` (SO nhân vật) ≠ player profile DTO — dễ nhầm.
- Namespace base lẫn lộn: manager _Menu kế thừa `Singleton<T>` của `PanicKitchen.Core` (_Project/F4_Core) + dùng `DongChiMin.Shared` (_Shared) → _Menu phụ thuộc code của _Project dù không có asmdef tách.

## Cập nhật 2026-11-19

- `UserSession.ProfileChanged` (event) bắn khi `UpdateUsername/UpdateAvatarUrl` đổi giá trị → `MainMenuController` vẽ lại header, `LobbyController` gửi lại `SendLocalPlayerInfo()` để host broadcast tên mới.
- `LobbyController.PickAutoLevel` bỏ qua "level chơi gần nhất" nếu chính mình chưa mở khoá (vừa chơi ké phòng bạn).
- Thẻ level (`LevelCard.prefab`): `LockedOverlay` nằm **dưới** nhóm `Stars` → level khoá vẫn thấy số sao đã đạt.
- Login: nút "Forgot password?" (`LoginView.btn_forgotPassword`, cùng hàng nút Register) mở `ForgotPasswordPanel` — con của `LoginView.prefab`, mặc định tắt, component `ForgotPasswordPopup` (`F2_Runtime/Mainmenu/Auth/ForgotPassword/`) giữ tham chiếu serialized tới input/nút; `LoginController.forgotPasswordPopup` trỏ tới panel này. Luồng 3 bước theo API `server_be`: Send code (request-otp) → nhập mã 8 ký tự + mật khẩu mới + nhập lại → Reset (verify-otp lấy resetToken rồi reset-password; token được giữ lại nếu bước đặt mật khẩu lỗi).
- Tab Add Friend không còn refresh theo presence; ẩn trạng thái người chưa kết bạn (`PlayerItemView`, `ProfileView.SetOnlineStatus` với "Hidden").
