# 04 — Luồng Network (Netcode for GameObjects + Relay + Backend SignalR)

> Có **2 hệ network song song**: (1) **Netcode realtime gameplay** (host-authoritative, ClientServer topology, qua Unity Relay) và (2) **Backend HTTP + SignalR** (auth/lobby metadata/friend/notification). Đừng nhầm 2 luồng này.

## 1. NetworkManager setup

**2 bản NetworkManager, cấu hình giống nhau:**
- `Bootstrap_Scene` GO `Bootstrap` — **bản chính thức production** (DontDestroyOnLoad, tồn tại suốt app).
- `Gameplay.unity` GO `_______________NetworkManager_________________________` — bản debug để test thẳng scene Gameplay.

**NetworkConfig:** topology ClientServer · `ConnectionApproval=1` · PlayerPrefab = `_Project/.../Player/Prefab/Player.prefab` (gồm `PlayerInputNetworkAdapter`, `PlayerActionNetworkAdapter`, `PlayerMover`, `PlayerSkin`, `ObjectDetector`, `NetworkTransform`, Rigidbody) · NetworkPrefabsList = `Assets/DefaultNetworkPrefabs.asset` (22 prefab — chi tiết [05](05-scenes-prefabs.md)) · TickRate 30 · EnableSceneManagement=1 · ForceSamePrefabs=1 · RecycleNetworkIds (120s) · SpawnTimeout 10s · LoadSceneTimeOut 120s.

**Connection approval** (`LobbyNetworkManager.ApprovalCheck`): từ chối khi host `_isStarting` hoặc lobby ≥ 4 người; nếu duyệt **`CreatePlayerObject = false`** → không có player object tự động: **lobby không giữ NetworkObject player nào**, server spawn player gameplay thủ công khi vào scene Gameplay (`SpawnGameplayCharactersForClient`).

**Nhiều nhân vật / spawn point**: số nhân vật = `max(số người, LevelSO.requiredPlayers)`; slot i đặt tại `PlayerSpawnPoint` index i trong layout (`LevelLoader.TryGetPlayerSpawn`, mỗi layout có sẵn 4 điểm; thiếu điểm thì xếp hàng quanh tâm). Nhân vật dư chia vòng cho người chơi theo thứ tự lobby (chơi một mình level cần 2 người = sở hữu 2 nhân vật cùng skin). `_spawnedPlayerObjects` là `clientId → List<NetworkObject>`; Retry/Next/Select Level dùng lại nhân vật cũ, thừa thì despawn. Phía client, `LocalCharacterSwitcher` giữ các nhân vật mình sở hữu, Tab đổi nhân vật; `PlayerInputNetworkAdapter.IsControlled` (NetworkVariable owner-write) chặn input của nhân vật không điều khiển và chỉ hiện vòng chân (to hơn khi có nhiều nhân vật) ở nhân vật đang điều khiển.

## 2. Transport + Relay + 3 tầng Authentication

`UnityTransport` (UDP, MaxPayload 6144, ConnectTimeout 1s×60, DisconnectTimeout 30s).

**Relay flow (production, `LobbyManager`):**
1. **Host**: init UGS → `RelayService.CreateAllocationAsync(3)` → `GetJoinCodeAsync` → backend `LobbyApiClient.CreateLobbyAsync(relayJoinCode, 4)` (nhận LobbyCode 6 số) → `LobbyNetworkManager.StartHost(allocation)` (`SetRelayServerData(allocation, "dtls")`). Heartbeat 15s giữ lobby.
2. **Client**: nhập LobbyCode 6 số → backend `JoinLobbyAsync(code)` trả `RelayJoinCode` → `RelayService.JoinAllocationAsync` → `SetRelayServerData(joinAlloc, "dtls")` → `StartClient()`. Timeout 15s.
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

## 4. RPC map (9 RPC, tất cả trong `PanicKitchen.Network.Gameplay`)

| Class | Method | Hướng | Chức năng |
|---|---|---|---|
| `PlayerInputNetworkAdapter` | `SubmitMovementServerRpc(Vector3)` | Owner→S | Hướng di chuyển mỗi frame; server chạy vật lý trong FixedUpdate |
| | `RequestInteractServerRpc()` | Owner→S | Phím Interact: server gọi `Server_StartInteract` (thái/rửa) |
| | `RequestPickDropServerRpc()` | Owner→S | **Trung tâm logic bưng bê** (~250 dòng, 100% server): pick/thả/ghép nguyên liệu vào Plate/Pot, trút Pot→Plate, bỏ rác, đặt Counter |
| `ConnectionController` | `SetReadyServerRpc()` (`RequireOwnership=false`) | C→S | Báo ready màn intro |
| | `HandleAllClientReadyClientRpc()` | S→all | Phát `LevelIntroEvent` countdown vào level |
| `OrderManager` | `DeliverCorrectOrderClientRPC(dishId)` | S→all | Giao đúng món → UI effect + `ScoreManager` cộng điểm (server) |
| | `DeliverWrongOrderClientRPC()` | S→all | Giao sai món → UI effect |
| `SettingController` | `RequestOpenServerRpc()` / `RequestCloseServerRpc()` (`RequireOwnership=false`) | Any→S | Mở/đóng setting → set NetworkVariable `_isSettingPanelOpen`; **raise pause/resume event trong callback OnValueChanged** để mọi máy cùng nhận (fix bug cũ) |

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
| | `_carryingItemsNet` (Server) | Nguyên liệu trong nồi; nấu xong server ghi state `Cooked` |
| | `_carrierRef` (Owner) | Ai cầm nồi |
| `SinkNetworkAdapter` | `_dirtyPlatesCount` (Server) | Số đĩa bẩn cạnh bồn + vòng rửa tự động |
| | `_isInteracting` (Server) | Có player đang rửa |
| `OrderManager` | `_currentOrdersNet: NetworkList<FixedString32Bytes>` (Server) | Danh sách DishID đơn hàng — UI + spawn listen list này; late-joiner replay qua `RefreshLateJoiner` |
| `ScoreManager` | `_currentScore` (Server) | Điểm tổng |
| `ConnectionController` | `_clientIds` / `_readyClientIds: NetworkList<ulong>` (Server) | Client đã connect / đã ready màn intro |
| `SettingController` | `_isSettingPanelOpen` (Server) | Setting mở = pause mọi máy |

Struct network tự viết: `ProgressNet`, `IngredientRequirementNet` (`INetworkSerializable`, `FixedString32Bytes`). `LevelTimerUIController` cũng neo `ServerTime` như Pot — server chỉ phát mốc StartTime/TotalTime một lần.

## 6. Spawn & ownership

**Ai spawn gì (toàn bộ server-only):**

| Đối tượng | Ai spawn | Cách |
|---|---|---|
| Player | Server (`LobbyNetworkManager.SpawnGameplayPlayerForClient`) | Spawn **trong scene Gameplay**, ngay sau `OnLoadEventCompleted` của scene đó: Instantiate `NetworkConfig.PlayerPrefab` tại vị trí trống (`FindClearGameplaySpawn`) → `SpawnWithOwnership(clientId)`. Player gameplay và lobby **tách biệt hoàn toàn**: lobby chỉ có danh sách `LobbyPlayers` + model local (`LobbyCharacterVisualManager`), không có NetworkObject nào; về `MainMenu_Scene` thì server `DespawnAllPlayers` (destroy) — Retry/Next Level thì object sống sót qua DDOL nên chỉ đặt lại vị trí, không spawn thêm |
| Stations của level | Server (`LevelLoader` + `LevelAnchor`) | Instantiate `LevelSO.levelPrefab` (layout = visual tĩnh + các `LevelAnchor`) → mỗi anchor `SpawnManager.InstantiateAndSpawn(stationPrefab)` từ **prefab gốc đã đăng ký**. Spawn **sau `OnLoadEventCompleted`** (§7), không đặt sẵn trong scene |
| Stations còn lại (StoveStation, HoldPoint, `NetworkItemSpawner`...) | Đặt sẵn trong scene Gameplay (in-scene NetworkObjects, ownership Server) | Không thuộc layout — vẫn nằm trong `Gameplay.unity` |
| Ingredient/Plate/Pot runtime | Server qua `NetworkItemSpawner` + `NetworkObjectPool` | Pool prefab (`RegisterPrefab`) → `Get()` dequeue + `Spawn(true)`; despawn = `Despawn(false)` rồi trả queue (không destroy) |
| Dish visual (món trên đĩa/nồi) | **Local từng máy** (`LocalItemSpawner`) | Không qua mạng — client tự spawn visual từ NetworkList đồng bộ |

Điểm spawn cụ thể: `IngredientCrateNetworkAdapter.GetItemToDrop` (raw), `ChoppingBoardNetworkAdapter.OnChopCompleted` (despawn raw → spawn Chopped), `PlateSpawnerNetworkAdapter`/`RespawnPlateAfterDelay` (đĩa), `SinkPlateDropperNetworkAdapter.HandleWashCompleted` (đĩa sạch), `DeliveryCounterNetworkAdapter.Server_CarryItem` (despawn khi giao).

**Ownership & cầm đồ:**
- Player object: ownership = client đó. `NetworkTransform` tự đồng bộ (client prediction mặc định NGO).
- Item/Station/Pot/Plate: server-spawn, **KHÔNG đổi ownership khi cầm** — server là authority toàn bộ.
- "Đang được ai cầm" = `_carrierRef` (NetworkObjectReference); có carrier → tắt Rigidbody.isKinematic + Collider.
- Vị trí trên tay: `PlayerActionNetworkAdapter.Server_CarryItem` **parent item vào NetworkObject của player** (không phải child thường — để Netcode replicate đúng parenting) rồi offset tới hold point.

## 7. Scene management + Pause

- Host: `GameFlowManager.GoToGameplay()` → `NetworkManager.SceneManager.LoadScene("Gameplay", Single)` — client tự bị kéo. Offline: `SceneManager.LoadScene` thường.
- **Thứ tự spawn station (quan trọng)**: `LevelLoader` là in-scene object nên `OnNetworkSpawn` chạy ngay khi scene **của host** load xong — lúc đó client còn đang async load scene. Vì vậy station chỉ được spawn sau `NetworkSceneManager.OnLoadEventCompleted` (mọi client đã load xong). Spawn sớm → client instantiate station vào scene cũ (MainMenu) rồi scene đó bị unload → `[Invalid Destroy] ... on a non-host client` + `MissingReferenceException`. Cờ `LevelLoader.IsCurrentLevelReady` cho biết map đã sẵn sàng (code cần collider station phải chờ cờ này).
- Vào game = handshake 3 bước: `PrepareGameSessionAsync` (snapshot + chờ ACK đủ, timeout 10s) → `SetMapAsync` + SignalR `StartLobbyGameAsync` → Netcode scene load. Fail → broadcast `MSG_SESSION_CANCEL`.
- Khi Gameplay load xong: server spawn player gameplay cho từng người trong lobby. `HandleSceneLoaded` **không spawn ngay** (client có thể còn đang load) — handler `OnLoadEventCompleted` được gắn sẵn từ `PrepareGameSessionAsync`/`ArmGameplayPlayerSpawn`, chờ thêm 1 frame + cờ `LevelLoader.IsCurrentLevelReady` rồi mới spawn để có collider station mà chọn vị trí trống (`FindClearGameplaySpawn`). `PlayerInputNetworkAdapter.OnNetworkSpawn` tự bật skin/mover (scene đang là Gameplay) và server ghi `_characterIndex` từ `GameplaySessionData.Snapshot`.
- **Pause toàn mạng**: `SettingController` (NetworkVariable) → `GamePauseEvent` → `PauseController` set `Time.timeScale=0` mọi máy; các bridge `PotNetworkPause`, `ChoppingBoardNetworkPause`, `SinkNetworkPause` lưu/khôi phục trạng thái nấu/thái/rửa khi pause/resume.
- **Return to Room** (Level Summary): host `LoadScene("MainMenu_Scene", Single)` — **không shutdown**, 2 bên vẫn connected. Mọi máy ẩn/đóng băng player gameplay còn sót ngay khi scene load xong (`FreezeGameplayPlayersLocally`), server `DespawnAllPlayers` khi `OnLoadEventCompleted` của `MainMenu_Scene`. `LobbyNetworkManager.HandleSceneLoaded` reset `_isStarting` rồi nếu `LobbyManager.HasActiveLobbySession()` thì raise lại `EnteredLobby` (defer 1 frame) để mở lại UI lobby; `AutoLoginController` bỏ qua việc mở menu chính trong trường hợp này. Lobby dựng lại từ danh sách `LobbyPlayers` sẵn có (trạng thái Ready giữ nguyên → có thể start ván mới ngay, player gameplay spawn mới từ đầu). Kèm theo, host gọi `POST /api/lobbies/{code}/end-game` (`LobbyApiClient.EndGameAsync` qua `LobbyManager.NotifyReturnedToLobby`) để backend đưa lobby từ `Playing` về `Pending` — không có bước này thì ván thứ 2 bị từ chối với "Map selection is closed after the game starts." (`SetMapAsync` chỉ chạy khi `Pending`); `LobbyController` chờ `LobbyManager.WhenBackendLobbyReopenedAsync()` trước khi SetMap/SetReady/Start.

## 8. Debug

`NetworkRolePanel` (Btn_StartHost/Client/Server) → `NetworkRoleController` → `NetworkRoleManager` — wrapper `NetworkManager.Singleton.Start*()`, test local 127.0.0.1:7777 không qua Relay (bypass menu).

## 9. Điểm cần chú ý

- `LobbyManager` (479 dòng) + `LobbyNetworkManager` (955 dòng) chồng lấn chức năng (cả 2 set ConnectionApproval) — đọc kỹ cả 2 trước khi sửa.
- Lobby code (backend, 6 số) ≠ Relay join code (UGS) — `LobbyData` giữ cả hai.
- Heartbeat lobby chạy 2 nơi (`LobbyManager` + `LobbyController`) → gửi gấp đôi mỗi 15s.
- `StoveStation` có **cả hai**: prefab đăng ký trong NetworkPrefabs list (dùng qua `LevelAnchor`) và object đặt sẵn trong `Gameplay.unity` (bản debug của scene).
- `TimerManager` là shell rỗng (placeholder); `DishManager` local-only.
- File cấu hình network: `Assets/DefaultNetworkPrefabs.asset`, `Assets/StreamingAssets/client.env`, `Assets/google-services.json`, `Packages/manifest.json`.

## Cập nhật 2026-11-19

- `LobbyNetworkManager.HandleSceneLoaded(MainMenu_Scene)` đặt `Time.timeScale = 1` trên **mọi máy**: hết level cả phòng bị pause nhưng chỉ host raise resume trước khi đổi scene → client mang timeScale 0 về lobby (chef đứng im ở chỗ bàn menu, không animation/khói).
- Trước khi host load scene từ Gameplay: `GameplayCarryCleanup.Server_ReleaseAllCarriedItems()` (xem 03).
