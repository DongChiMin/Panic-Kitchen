# 04 — Luồng Network (Netcode for GameObjects + Relay + Backend SignalR)

> **Netcode for GameObjects qua Unity Relay** đồng bộ ván chơi theo mô hình ClientServer. Host xử lý tương tác, vật phẩm, đơn và điểm. Máy sở hữu nhân vật điều khiển transform. **Backend HTTP + SignalR** phụ trách tài khoản, thông tin lobby, bạn bè, thông báo và tiến độ.

## 1. NetworkManager setup

**2 bản NetworkManager, cấu hình giống nhau:**
- `Bootstrap_Scene` GO `Bootstrap` — **bản chính thức production** (DontDestroyOnLoad, tồn tại suốt app).
- `Gameplay.unity` GO `_______________NetworkManager_________________________` — bản debug để test thẳng scene Gameplay.

**NetworkConfig:** topology ClientServer · `ConnectionApproval=1` · PlayerPrefab = `_Project/.../Player/Prefab/Player.prefab` (gồm `PlayerInputNetworkAdapter`, `PlayerActionNetworkAdapter`, `PlayerMover`, `PlayerSkin`, `ObjectDetector`, `NetworkTransform`, Rigidbody) · NetworkPrefabsList = `Assets/DefaultNetworkPrefabs.asset` (xem [05](05-scenes-prefabs.md)) · TickRate 30 · EnableSceneManagement=1 · ForceSamePrefabs=1 · RecycleNetworkIds (120s) · SpawnTimeout 10s · LoadSceneTimeOut 120s.

**Connection approval** (`LobbyNetworkManager.ApprovalCheck`): từ chối khi host `_isStarting` hoặc lobby ≥ 4 người; nếu duyệt **`CreatePlayerObject = false`** → không có player object tự động: **lobby không giữ NetworkObject player nào**, server spawn player gameplay thủ công khi vào scene Gameplay (`SpawnGameplayCharactersForClient`).

**Nhiều nhân vật / spawn point**: số nhân vật = `max(số người, LevelSO.requiredPlayers)`; slot i đặt tại `PlayerSpawnPoint` index i trong layout (`LevelLoader.TryGetPlayerSpawn`, mỗi layout có sẵn 4 điểm; thiếu điểm thì xếp hàng quanh tâm). Nhân vật dư chia vòng cho người chơi theo thứ tự lobby (chơi một mình level cần 2 người = sở hữu 2 nhân vật cùng skin). `_spawnedPlayerObjects` là `clientId → List<NetworkObject>`; Retry/Next/Select Level hủy nhân vật cùng scene cũ rồi spawn mới đủ số lượng cho level tiếp theo. Phía client, `LocalCharacterSwitcher` gỡ nhân vật cũ khi despawn và đăng ký lại nhân vật mới, Tab đổi nhân vật; `PlayerInputNetworkAdapter.IsControlled` (NetworkVariable owner-write) chặn input của nhân vật không điều khiển và chỉ hiện vòng chân (to hơn khi có nhiều nhân vật) ở nhân vật đang điều khiển.

## 2. Transport + Relay + 3 tầng Authentication

`UnityTransport` (UDP, MaxPayload 6144, ConnectTimeout 1s×60, DisconnectTimeout 30s).

**Relay flow (production, `LobbyManager`):**
1. **Host**: init UGS → `RelayService.CreateAllocationAsync(3)` → `GetJoinCodeAsync` → backend `LobbyApiClient.CreateLobbyAsync(relayJoinCode, 4)` (nhận LobbyCode 6 số) → `LobbyNetworkManager.StartHost(allocation)` (`SetRelayServerData(allocation, "dtls")`). Heartbeat 15s giữ lobby.
2. **Client**: nhập LobbyCode 6 số hoặc chọn Join bạn bè → `JoinRequestFlow` xin vào qua SignalR. Sau khi host duyệt, người chơi gọi REST join để lấy `RelayJoinCode`. Backend cũng cho phép thành viên hiện có hoặc người được mời hợp lệ gọi REST join. Tiếp theo client gọi `RelayService.JoinAllocationAsync` → `SetRelayServerData(joinAlloc, "dtls")` → `StartClient()`.
   Tạo phòng và vào phòng có hạn chung 15s (`LobbyManager.connectTimeoutSeconds`, gồm UGS + Relay + kết nối Netcode; vào phòng chừa tối thiểu 3s cho bước Netcode). Vào phòng thất bại → `AbortJoinAsync` tắt Netcode và rời lobby trên backend. Client rời phòng ngắt Netcode trước rồi mới gọi backend.
   ⚠️ Đổi scene: NetworkBehaviour đặt **trước** `NetworkObject` trên GameObject KHÔNG nhận `OnNetworkDespawn` → callback của `NetworkManager`/event asset phải gỡ cả trong `OnDestroy`.
3. **Offline host**: `SetConnectionData("127.0.0.1", 7777)` không Relay — không có caller production.

**3 tầng auth riêng biệt:**
| Tầng | Cơ chế | Dùng cho |
|---|---|---|
| Unity Authentication (anonymous) | `LobbyManager.EnsureUgsAsync` (+ profile riêng cho ParrelSync clone); auto refresh khi Relay trả Unauthorized | **Chỉ để cấp quyền Relay** |
| Backend riêng (chính) | `AuthClient` login/register/Google → `UserSession` giữ Access/Refresh token (Bearer cho mọi request) | Auth người chơi thật |
| Google + Firebase Identity Toolkit (**REST, KHÔNG Firebase Unity SDK**) | `GoogleOAuthPC`: browser OAuth (redirect `localhost:5200`) → Google id_token → POST `identitytoolkit.googleapis.com/v1/accounts:signInWithIdp` đổi Firebase idToken → gửi backend `/api/auth/google` | Đăng nhập Google trên PC |

`Assets/google-services.json` = Firebase project `panickitchengame` (Android `com.doan.panickitchen`) — phục vụ build Android (qua EDM4U); PC flow đọc key từ `Assets/StreamingAssets/client.env` (`GOOGLE_CLIENT_ID`, `GOOGLE_CLIENT_SECRET`, `FIREBASE_API_KEY`). Kèm bản `google-services-desktop.json` trong StreamingAssets.

**Không dùng Unity Lobbies** — lobby custom trên backend riêng (REST + SignalR), chỉ mượn Relay làm transport.

## 3. Named messages lobby (`LobbyNetworkManager` qua CustomMessagingManager)

| ID | Message | Hướng | Ý nghĩa |
|---|---|---|---|
| 1 | `MSG_READY_STATE_CLIENT_TO_SERVER` | C→S | Toggle ready |
| 2 | `MSG_SYNC_PLAYERS_SERVER_TO_CLIENT` | S→all | Broadcast danh sách `PlayerLobbyState` |
| 3 | `MSG_SESSION_SNAPSHOT` | S→từng C | Gửi `GameSessionSnapshot` (version, lobbyCode, mapId, players[]) |
| 4 | `MSG_PLAYER_INFO_CLIENT_TO_SERVER` | C→S | Gửi tên/avatar/userId |
| 5 | `MSG_CHARACTER_SELECT_CLIENT_TO_SERVER` | C→S | Chọn nhân vật |
| 6 | `MSG_SESSION_ACK` | C→S | Xác nhận nhận snapshot (host chờ đủ, timeout 10s) |
| 7 | `MSG_SESSION_CANCEL` | S→all | Hủy phiên start (ai đó disconnect) |
| 8 | `MSG_SELECTED_MAP` | S→all, S→1 | Host chọn map; client mới vào được gửi riêng level hiện tại (`SendSelectedMapTo` trong `OnClientConnected`) |

## 4. RPC map

| Class | Method | Hướng | Chức năng |
|---|---|---|---|
| `PlayerInputNetworkAdapter` | `SubmitMovementServerRpc(Vector3)` | Owner→S | Gửi khi đổi hướng để đồng bộ animation và xử lý ngắt tương tác trên server |
| | `RequestInteractServerRpc()` | Owner→S | Phím Interact: server gọi `Server_StartInteract` (thái/rửa) |
| | `RequestPickDropServerRpc()` | Owner→S | Server xử lý nhặt, thả, ghép nguyên liệu, trút nồi, bỏ rác và đặt lên quầy |
| | `RequestDashServerRpc()` / `RequestThrowServerRpc()` | Owner→S | Báo dash cho server hoặc yêu cầu server ném nguyên liệu |
| | `TeleportOwnerClientRpc()` | S→Owner | Đặt lại vị trí nhân vật trên máy có quyền ghi transform |
| | `PlayThrowClientRpc()` | S→all | Phát animation ném |
| `ConnectionController` | `ReportSceneLoadedServerRpc()` | C→S | Client báo đã tải scene Gameplay |
| | `StartLevelServerRpc()` | Host→S | Host mở countdown khi mọi client đang kết nối đã tải xong |
| | `HandleAllClientReadyClientRpc()` | S→all | Phát `LevelIntroEvent` countdown vào level |
| `OrderManager` | `DeliverCorrectOrderClientRPC(dishId)` / `DeliverWrongOrderClientRPC()` / `ExpireOrderClientRPC(dishId)` | S→all | Thông báo giao đúng, giao sai hoặc hết hạn cho UI và hiệu ứng |
| `SettingController` | `RequestOpenServerRpc()` / `RequestCloseServerRpc()` (`RequireOwnership=false`) | Any→S | Mở/đóng setting → set NetworkVariable `_isSettingPanelOpen`; **raise pause/resume event trong callback OnValueChanged** để mọi máy cùng nhận (fix bug cũ) |
| | `PlayerLeftClientRpc()` | S→all | Hiện thông báo khi người chơi rời ván |
| `LevelChangeController` | `ProposeClientRpc()` / `RespondServerRpc()` / `CancelClientRpc()` / `PrepareLevelClientRpc()` | Hai chiều | Đề xuất đổi level, nhận phản hồi, hủy hoặc chuẩn bị level mới |
| `LevelSummaryController` | `BroadcastResultClientRpc()` | S→all | Phát kết quả cuối ván |
| `LevelSummaryButtonController` | `PrepareLevelClientRpc()` | S→all | Chuẩn bị level trước khi host tải lại Gameplay |
| `CheatController` (`PanicKitchen.Gameplay`) | `SkipTimeClientRpc()` | S→all | Tua đồng hồ trong Editor hoặc Development Build |

**Pattern `Server_Xxx`**: method tiền tố `Server_` (`Server_CarryItem`, `Server_DropItem`, `Server_StartInteract`, `Server_StartCooking`...) = "internal server API" — chỉ hợp lệ chạy trên server, gọi trực tiếp trong chuỗi sau khi ServerRpc đến, **không phải RPC**.

## 5. NetworkVariable / NetworkList

| Class | Biến (perm) | Ý nghĩa |
|---|---|---|
| `PlayerInputNetworkAdapter` | `_playerColor` (Server) | Màu player (host đỏ/client xanh — debug) |
| | `_characterIndex` (Server) | Nhân vật chọn (đồng bộ từ lobby) |
| | `_isCarrying` (Server) | Đang cầm đồ (đổi animation) |
| | `_movementSpeed` (Server) | Tốc độ chuẩn hóa cho animator remote |
| | `_isInteracting` (Server) | Đang tương tác station |
| `IngredientNetworkAdapter` | `_carrierRef` (Owner) | Ai cầm nguyên liệu → bật/tắt physics+collider |
| | `_isChopping` (Owner) | Đang bị thái — client tự chạy progress bar |
| `PlateNetworkAdapter` | `_isDirty` (Server) | Đĩa bẩn (visual + logic sink) |
| | `_carryingItemsNet: NetworkList<IngredientRequirementNet>` (Server) | Nguyên liệu trên đĩa — client tự suy `MatchingRecipe` + spawn visual local |
| | `_carrierRef` (Owner) | Ai cầm đĩa |
| `Pot/PotNetworkAdapter` | `_cookingProgress: NetworkVariable<ProgressNet>` (Server) | Struct `{IsStarted, StartTime, TotalTime, Progress}` **neo theo `NetworkManager.ServerTime.Time`** — client nội suy, không gửi mỗi frame; thêm nguyên liệu giữa chừng → progress ×0.5 |
| | `_carryingItemsNet` (Server) | Nguyên liệu trong nồi và trạng thái của từng món. Khi đạt ngưỡng, server ghi `Cooked` hoặc `Burnt`. Mỗi máy cập nhật hiệu ứng nấu từ danh sách nguyên liệu và tiến trình đã đồng bộ. |
| | `_carrierRef` (Owner) | Ai cầm nồi |
| `SinkNetworkAdapter` | `_dirtyPlatesCount` (Server) | Số đĩa bẩn cạnh bồn + vòng rửa tự động |
| | `_isInteracting` (Server) | Có player đang rửa |
| `OrderManager` | `_currentOrdersNet: NetworkList<FixedString32Bytes>` (Server) | Danh sách DishID đơn hàng — UI + spawn listen list này; late-joiner replay qua `RefreshLateJoiner` |
| `ScoreManager` | `_currentScore` (Server) | Điểm tổng |
| `ConnectionController` | `_clientIds` / `_readyClientIds: NetworkList<ulong>`, `_expectedPlayers` (Server) | Danh sách client đã tải xong và số client cần chờ trước countdown |
| `SettingController` | `_isSettingPanelOpen` (Server) | Setting mở = pause mọi máy |

`ProgressNet` và `IngredientRequirementNet` triển khai `INetworkSerializable`. `LevelTimerUIController` lấy thời lượng từ `LevelSO`. Sau `HandleAllClientReadyClientRpc` và countdown cục bộ, từng máy lưu mốc bắt đầu từ `NetworkManager.ServerTime.Time` để tự tính thời gian còn lại. Mốc bắt đầu của đồng hồ trận là biến cục bộ. Mốc bắt đầu nấu do Host ghi vào `_cookingProgress` để đồng bộ qua mạng.

## 6. Spawn & ownership

**Ai spawn gì (toàn bộ server-only):**

| Đối tượng | Ai spawn | Cách |
|---|---|---|
| Player | Server (`LobbyNetworkManager.SpawnGameplayCharactersForClient`) | Sau `OnLoadEventCompleted` và khi layout sẵn sàng, spawn tại `PlayerSpawnPoint` (dự phòng quanh tâm map) và gán ownership theo client, với `destroyWithScene: true`. Retry/Next/Select Level hủy player cũ cùng scene và spawn player mới theo số lượng level; đồ cầm, tương tác, dash và animation khởi tạo lại. Skin lấy từ session snapshot. Về menu, lobby dựng model cục bộ từ `LobbyPlayers`. |
| Stations của level | Server (`LevelLoader` + `LevelAnchor`) | Instantiate `LevelSO.levelPrefab` (layout = visual tĩnh + các `LevelAnchor`) → mỗi anchor `SpawnManager.InstantiateAndSpawn(stationPrefab)` từ **prefab gốc đã đăng ký**. Spawn **sau `OnLoadEventCompleted`** (§7), không đặt sẵn trong scene |
| Stations còn lại (StoveStation, HoldPoint, `NetworkItemSpawner`...) | Đặt sẵn trong scene Gameplay (in-scene NetworkObjects, ownership Server) | Không thuộc layout — vẫn nằm trong `Gameplay.unity` |
| Ingredient/Plate/Pot runtime | Server qua `NetworkItemSpawner` + `NetworkObjectPool` | Pool prefab (`RegisterPrefab`) → `Get()` dequeue + `Spawn(true)`; despawn = `Despawn(false)` rồi trả queue (không destroy) |
| Dish visual (món trên đĩa/nồi) | **Local từng máy** (`LocalItemSpawner`) | Không qua mạng — client tự spawn visual từ NetworkList đồng bộ |

Điểm spawn cụ thể: `IngredientCrateNetworkAdapter.GetItemToDrop` (raw), `ChoppingBoardNetworkAdapter.OnChopCompleted` (despawn raw → spawn Chopped), `PlateSpawnerNetworkAdapter`/`RespawnPlateAfterDelay` (đĩa), `SinkPlateDropperNetworkAdapter.HandleWashCompleted` (đĩa sạch), `DeliveryCounterNetworkAdapter.Server_CarryItem` (despawn khi giao).

**Ownership & cầm đồ:**
- Player object có ownership và quyền ghi `NetworkTransform` ở client điều khiển. Owner chạy `PlayerMover` cục bộ, sau đó các máy nhận transform đã đồng bộ. Host giữ quyền xử lý tương tác, vật phẩm, đơn hàng và điểm.
- Item/Station/Pot/Plate: server-spawn, **KHÔNG đổi ownership khi cầm** — server là authority toàn bộ.
- "Đang được ai cầm" = `_carrierRef` (NetworkObjectReference); có carrier → tắt Rigidbody.isKinematic + Collider.
- Vị trí trên tay: `PlayerActionNetworkAdapter.Server_CarryItem` **parent item vào NetworkObject của player** (không phải child thường — để Netcode replicate đúng parenting) rồi offset tới hold point.

## 7. Scene management + Pause

- Host: `GameFlowManager.GoToGameplay()` → `NetworkManager.SceneManager.LoadScene("Gameplay", Single)` — client tự bị kéo. Offline: `SceneManager.LoadScene` thường.
- **Thứ tự spawn station (quan trọng)**: `LevelLoader` là in-scene object nên `OnNetworkSpawn` chạy ngay khi scene **của host** load xong — lúc đó client còn đang async load scene. Vì vậy station chỉ được spawn sau `NetworkSceneManager.OnLoadEventCompleted` (mọi client đã load xong). Spawn sớm → client instantiate station vào scene cũ (MainMenu) rồi scene đó bị unload → `[Invalid Destroy] ... on a non-host client` + `MissingReferenceException`. Cờ `LevelLoader.IsCurrentLevelReady` cho biết map đã sẵn sàng (code cần collider station phải chờ cờ này).
- Vào game = handshake 3 bước: `PrepareGameSessionAsync` (snapshot + chờ ACK đủ, timeout 10s) → `SetMapAsync` + SignalR `StartLobbyGameAsync` → Netcode scene load. Fail → broadcast `MSG_SESSION_CANCEL`.
- Khi Gameplay load xong: server spawn player gameplay cho từng người trong lobby. `HandleSceneLoaded` **không spawn ngay** (client có thể còn đang load) — handler `OnLoadEventCompleted` được gắn sẵn từ `PrepareGameSessionAsync`/`ArmGameplayPlayerSpawn`, chờ thêm 1 frame + cờ `LevelLoader.IsCurrentLevelReady` rồi mới spawn để có collider station mà chọn vị trí trống (`FindClearGameplaySpawn`). `PlayerInputNetworkAdapter.OnNetworkSpawn` tự bật skin/mover (scene đang là Gameplay) và server ghi `_characterIndex` từ `GameplaySessionData.Snapshot`.
- **Chỉ hiện level khi đã dựng xong**: `GameplayLoadingScreen` là canvas xuyên scene, che kín ngay khi NGO bắt đầu tải Gameplay. `ConnectionController.Loading` chờ map, đủ nhân vật và mọi đăng ký pool/đồ đặt sẵn hoàn tất qua 2 frame ổn định, rồi gửi danh sách `NetworkObjectId` của scene cho từng máy. Mỗi máy kiểm tra đã nhận đủ object, chờ thêm 1 frame cập nhật skin/camera rồi gửi ACK. Khi tất cả máy còn kết nối đã ACK, host đồng bộ `_presentationReady`; loading fade bằng unscaled time và intro mới xuất hiện. Nút Start và input gameplay bị chặn trong lúc chuẩn bị. Luồng này dùng chung cho lần vào đầu, Retry, Next và Select Level.
- Nếu sau 45 giây level vẫn chưa sẵn sàng, màn loading hiện lựa chọn thoát. Host của một lobby có thể đưa cả phòng về lobby. Client hoặc host chơi thử cục bộ có thể rời game về menu. Level vẫn hiện bình thường nếu tải xong trước khi người chơi chọn thoát.
- Khi host chọn Return to Lobby, sự kiện tải scene NGO hiện `Returning to lobby…` trên từng máy. Loading fade khi lobby đã mở. Trong lúc backend mở lại phòng, khu vực nút Start của host hiện `Reopening lobby…`.
- Spawn nhân vật dùng `yield return null` và `Physics.SyncTransforms`, không chờ `WaitForFixedUpdate`: intro đã đặt `Time.timeScale = 0`, nên chờ physics sẽ làm loading bị kẹt tới khi bấm Start.
- **Pause toàn mạng**: `SettingController` (NetworkVariable) → `GamePauseEvent` → `PauseController` set `Time.timeScale=0` mọi máy; các bridge `PotNetworkPause`, `ChoppingBoardNetworkPause`, `SinkNetworkPause` lưu/khôi phục trạng thái nấu/thái/rửa khi pause/resume.
- **Return to Room** (Level Summary): host `LoadScene("MainMenu_Scene", Single)` — **không shutdown**, 2 bên vẫn connected. Mọi máy ẩn/đóng băng player gameplay còn sót ngay khi scene load xong (`FreezeGameplayPlayersLocally`), server `DespawnAllPlayers` khi `OnLoadEventCompleted` của `MainMenu_Scene`. `LobbyNetworkManager.HandleSceneLoaded` reset `_isStarting` rồi nếu `LobbyManager.HasActiveLobbySession()` thì raise lại `EnteredLobby` (defer 1 frame) để mở lại UI lobby; `AutoLoginController` bỏ qua việc mở menu chính trong trường hợp này. Lobby dựng lại từ danh sách `LobbyPlayers` sẵn có (trạng thái Ready giữ nguyên → có thể start ván mới ngay, player gameplay spawn mới từ đầu). Kèm theo, host gọi `POST /api/lobbies/{code}/end-game` (`LobbyApiClient.EndGameAsync` qua `LobbyManager.NotifyReturnedToLobby`) để backend đưa lobby từ `Playing` về `Pending` — không có bước này thì ván thứ 2 bị từ chối với "Map selection is closed after the game starts." (`SetMapAsync` chỉ chạy khi `Pending`); `LobbyController` chờ `LobbyManager.WhenBackendLobbyReopenedAsync()` trước khi SetMap/SetReady/Start.

Khi tải `MainMenu_Scene`, `LobbyNetworkManager.HandleSceneLoaded` đặt `Time.timeScale = 1f` trên **từng máy**, trước khi mở lại lobby. Sự kiện resume trong nút Return to Lobby chỉ chạy cục bộ trên host; nếu chỉ dựa vào sự kiện này, client vẫn giữ pause từ màn tổng kết, khiến chef local kẹt ở bàn menu trong lúc đi về ô lobby, animation và khói đứng yên.

## 8. Debug

`NetworkRolePanel` (Btn_StartHost/Client/Server) → `NetworkRoleController` → `NetworkRoleManager` — wrapper `NetworkManager.Singleton.Start*()`, test local 127.0.0.1:7777 không qua Relay (bypass menu).

## 9. Điểm cần chú ý

- `LobbyManager` (479 dòng) + `LobbyNetworkManager` (955 dòng) chồng lấn chức năng (cả 2 set ConnectionApproval) — đọc kỹ cả 2 trước khi sửa.
- Lobby code (backend, 6 số) ≠ Relay join code (UGS) — `LobbyData` giữ cả hai.
- Heartbeat lobby chạy 2 nơi (`LobbyManager` + `LobbyController`) → gửi gấp đôi mỗi 15s.
- `StoveStation` có **cả hai**: prefab đăng ký trong NetworkPrefabs list (dùng qua `LevelAnchor`) và object đặt sẵn trong `Gameplay.unity` (bản debug của scene).
- `TimerManager` là shell rỗng (placeholder); `DishManager` local-only.
- File cấu hình network: `Assets/DefaultNetworkPrefabs.asset`, `Assets/StreamingAssets/client.env`, `Assets/google-services.json`, `Packages/manifest.json`.
