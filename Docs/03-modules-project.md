# 03 — Khu `Assets/_Project` (gameplay: player · stations · items · orders · score)

> Các assembly gameplay nằm trong `Modules/`. Máy sở hữu xử lý di chuyển nhân vật cục bộ. Host xử lý tương tác, vật phẩm, đơn hàng và điểm. Chi tiết network ở [04-network.md](04-network.md).

## 1. Chu trình một ván

1. **Vào scene**. Kết nối Host/Client đã được thiết lập từ lobby. Host dùng NGO để tải `Gameplay` cho cả phòng. `ConnectionController` mở màn intro và tạm dừng gameplay. `NetworkRolePanel` là lối debug để khởi tạo kết nối khi mở trực tiếp scene.
2. **Chờ tải & countdown**. `ConnectionController` theo dõi số máy đã tải xong scene. Client báo qua `ReportSceneLoadedServerRpc`, host tự ghi nhận. Khi đủ, host bấm Start trên `LevelIntroUIController` → `StartLevelServerRpc` → `HandleAllClientReadyClientRpc` → countdown → `OnStartLevelTimer` và tiếp tục gameplay. Ready tại lobby là bước riêng trước khi tải scene.
3. **Cấu hình level** — `LevelSO` có công thức, thời lượng, giới hạn đơn, đĩa bẩn, mốc sao và `levelPrefab`. `GameplayLevelSelection.Prepare/Resolve` chuyển lựa chọn màn từ menu sang gameplay. Với prefab có `LevelRoot`, `LevelLoader` dựng môi trường trên mọi máy từ nhánh `Environment`. Host dùng nhánh `Layout` để spawn station mạng ở các `LevelAnchor` sau `OnLoadEventCompleted`. Xem [04 §7](04-network.md) và [05](05-scenes-prefabs.md).
4. **Spawn đơn** — `OrderManager` (server) mỗi 5s thêm 1 dishID vào NetworkList nếu chưa đủ `LevelSO.MaxConcurrentOrders`; ngoài ra luôn giữ tối thiểu `_minOrdersOnScreen` (2, không vượt max) đơn: giao/hết hạn là bù ngay (không bù khi intro/pause/hết giờ). Client `OnListChanged` → tra `DishDatabaseSO` → UI order (`LevelOrderUIController`/`OrderItem`/`CookGuide` — icon món + hướng dẫn chế biến).
   **Mốc sao theo số người**: `LevelSO.GetStarThresholds(n)` / `CountStars(total, n)` nhân 3 mốc gốc với hệ số (mặc định 1 / 1.5 / 1.9 / 2.2 cho 1–4 người, level ghi đè bằng `overrideStarScaling` + `starScaling`), làm tròn bội 10; `n` = `SessionPlayerCount.Current` = số người THẬT trong session snapshot (chơi một mình level cần 2 người vẫn là 1 → mốc gốc). Dùng ở HUD, server tính sao, màn tổng kết, thẻ level, gói gửi backend.
5. **Chế biến** — `IngredientCrate` spawn nguyên liệu Raw → đặt lên `ChoppingBoard` giữ Interact để thái (xong despawn Raw → spawn Chopped) → bỏ vào `Pot` (nguyên liệu nấu được phải thái trước) → đặt pot lên `StoveStation` nấu (`ProgressNet` neo ServerTime, client nội suy; thêm nguyên liệu giữa chừng → progress ×0.5; xong state `Cooked`). `PotDishDetector` tìm công thức khớp.
6. **Ghép & phục vụ** — `PlateNetworkAdapter` giữ NetworkList nguyên liệu, tự tính `MatchingRecipe`; trút Pot→Plate khi `IsAllIngredientsCooked && MatchingRecipe != null`. Đặt đĩa lên `DeliveryCounter` → `OnPlateDelivered` → `OrderManager` kiểm tra đúng đơn → đúng: xóa đơn + `ScoreManager` cộng `DishSO.BaseScore`; sai: chỉ log (TODO effect).
7. **Vòng đời đĩa** — đĩa giao bị despawn → `PlateStation` respawn đĩa **bẩn** sau 5s → cầm đĩa bẩn bỏ vào `Sink` giữ Interact rửa → `SinkPlateDropper` spawn đĩa **sạch** xếp chồng.
8. **Kết thúc ván** — hết giờ → `LevelTimerUIController` raise `OnLevelTimeOut` → `LevelEndController` (pause cả mạng + cờ static `HasLevelEnded` chặn resume) → **server** `LevelSummaryController.Server_BuildAndBroadcast()` tính số đơn/điểm + **sao đọc từ `LevelSO`** (one/two/threeStarScore) → `ClientRpc` → `LevelSummaryEvent` → UI `LevelSummaryUIController`. 3 nút panel summary do `LevelSummaryButtonController` (host-only, load scene qua NGO): Retry/Next Level = load lại `Gameplay`, **Return to Room = load `MainMenu_Scene` nhưng giữ kết nối → quay về lobby**, đồng thời player gameplay bị server despawn hẳn (xem [02 §1](02-modules-menu.md), [04 §7](04-network.md)).
9. **Pause toàn cục** — `SettingController` (NetworkVariable) → `GamePauseEvent` → `PauseController` set timeScale; 3 bridge `*NetworkPause` lưu/khôi phục trạng thái đang tương tác.

**Bộ não dispatch**: `PlayerInputNetworkAdapter.RequestPickDropServerRpc` — ~250 dòng if-else phân loại mọi cặp item/carrier (pick/thả/ghép/trút/bỏ rác/đặt counter).

## 2. Theo assembly (⭐ trung tâm · 🔑 entry · [S] singleton · 💀 dead code)

### PanicKitchen.Core (`F4_Core/Core` — zero deps)
Interface hệ cầm đồ: `ICarrier` (giữ đồ), `IHoldable` (được cầm), `IDropper` (đưa ra đồ), `IInteractable` (thái/rửa giữ phím), `IChoppable`, `IHighlightable`. Base: `Singleton<T>`, `SceneObjectPooling<T>` (💀), `FaceCamera` (billboard).

### PanicKitchen.Network.Core (`F4_Core/NetworkCore`)
`NetworkRoleManager` [S] 🔑 — wrapper `NetworkManager.Start*()`.

### PanicKitchen.Item (`F3_ItemData` — data SO)
| Class | Trách nhiệm |
|---|---|
| `IngredientSO` (+ enum `PreparationState`) | Nguyên liệu: prefab theo state (raw/chopped/cooked/burnt), canBeChopped/Cooked, thời gian |
| `DishSO` (+ struct `IngredientRequirement`) ⭐ | Công thức: requiredIngredients, BaseScore, CookTime, OrderTimeLimit; matcher `IsContainAny/All/AllCooked` |
| `DishDatabaseSO` (file ⚠️ `DishSO1.cs`) · `IngredientDatabaseSO` · `IngredientCookGuideDatabaseSO` | Tra SO theo ID (NetworkList truyền FixedString32Bytes) |
| `LevelSO` + static `GameplayLevelSelection` ⭐ | Cấu hình level + `levelPrefab` (layout map); `Prepare/Resolve` = kênh truyền level từ _Menu vào Gameplay |
| `Dish` (MonoBehaviour) | Visual món: bật/tắt child theo nguyên liệu hiện có |
| SO events: `ClientListEvent`, `ClientEvent`, `LevelIntroEvent`, `LevelTimerEvent` | Kênh event |

### LabDiner.LocalObjectSpawner (`F2_RuntimeEntities/ObjectSpawner` — tên di sản)
`LocalItemSpawner` [S] ⭐ — pool **cục bộ mỗi máy** (không network), chỉ spawn visual Dish. Cùng `LocalObjectPool`, `LocalPoolableObject`.

### PanicKitchen.Holdable (`F2_RuntimeEntities/Holdables` — thân local)
`IngredientItem`, `Plate` (⚠️ global namespace; đổi màu bẩn/sạch), `Pot`, `PotVisual` (liquid màu trộn trung bình), `IngredientCarrierUI` (dãy slot icon dùng chung Plate/Pot).

### Player (⚠️ asmdef tên `Player`, không prefix) (`F2_RuntimeEntities/Player`)
| Class | Trách nhiệm |
|---|---|
| `PlayerInputHandler` | Đọc Input System: MovementInput + event Interact/PickDrop |
| `PlayerMover` | Máy sở hữu áp dụng hướng di chuyển và dash cục bộ bằng Rigidbody. |
| `PlayerSkin` | Model theo `_characterIndex`, Animator (Idle/Run/Carry/Interaction), vòng chỉ nhân vật đang điều khiển. |
| `ObjectDetector` ⭐ | Dò và highlight vật thể gần nhân vật đang điều khiển. |
| `PlayerAction` | 💀 IHighlightable dư trên prefab |
| `CarrierZone`/`HoldableZone`/`InteractableZone` + bản `2` + 5 file `.Debug.cs` (~700 dòng) | 💀 Hệ trigger đời đầu bị ObjectDetector thay thế |

### PanicKitchen.Stations (`F2_RuntimeEntities/Stations` — thân local)
`CounterTop`/`StoveStation`/`DeliveryCounter`/`PlateStation`/`SinkPlateDropper`/`IngredientCrate` (highlight + data) · `Sink` (coroutine rửa + slider) · `TrashCan` (ICarrier — nhận item để despawn) · `ChoppingBoard` (ICarrier+IDropper+IInteractable — logic thái thật).

### PanicKitchen.Network.Gameplay (`F1_Gameplay/NetworkGameplay`) ⭐ — assembly dày nhất, toàn bộ authority
| Class | Trách nhiệm |
|---|---|
| `PlayerInputNetworkAdapter` ⭐⭐ | Mọi ServerRpc input + toàn bộ logic cầm/thả/ghép server-side |
| `PlayerActionNetworkAdapter` (ICarrier+IDropper) | Tay player: giữ `_carryingItem`, parent item dưới player NetworkObject |
| `OrderManager` [S] ⭐ | Spawn đơn (NetworkList), giao đúng/sai, late-joiner replay |
| `ScoreManager` [S] | `NetworkVariable<int>` + event OnScoreChanged |
| `PlateManager`/`PotManager` [S] | Đăng ký + Init các adapter trong scene |
| `TimerManager` [S] | 💀 **rỗng hoàn toàn** (17 dòng) — vẫn nằm trong scene |
| `DishManager` | Prewarm prefab Dish vào LocalItemSpawner theo level |
| `ConnectionController` | Theo dõi tiến độ tải scene và cho host bắt đầu countdown khi đủ người đã tải xong. |
| `PauseController` · `SettingController` | timeScale / đồng bộ setting qua NetworkVariable |
| `NetworkItemSpawner` [S] ⭐ + `NetworkObjectPool`/`NetworkPoolableObject` | Pool + spawn/despawn network item (server-only) |
| `PlateNetworkAdapter` ⭐ | Đĩa: NetworkList nguyên liệu, MatchingRecipe, dirty flag, visual local, nhận pot trút |
| `PotNetworkAdapter` ⭐ + `PotCookLogic` + `PotDishDetector` (file ⚠️ typo `PotDishDectector.cs`) | Nồi: NetworkList, ProgressNet nấu, tìm công thức cooked-only. Progress > 1 = để quá lửa: chín → an toàn `_safeSeconds` → dấu ! `BurnWarningIcon` `_warningSeconds` → **Burnt** (không ra đĩa/không thêm nguyên liệu, đổ thùng rác). `PotVisual.SetHeat` đổi màu mượt; màu chín lấy `IngredientSO.cookedColor`. Tool: `PanicKitchen/Cooking/Setup Burn Warning` |
| `IngredientNetworkAdapter` | Nguyên liệu: `_carrierRef`, coroutine thái + slider |
| `IngredientCrateNetworkAdapter` · `CounterTopNetworkAdapter` · `StoveStationNetworkAdapter` (chỉ nhận Pot; `Invoke("PotCook", 0.1f)` — magic delay) · `ChoppingBoardNetworkAdapter` · `DeliveryCounterNetworkAdapter` [S] · `PlateStationNetworkAdapter` (respawn đĩa bẩn 5s) · `PlateSpawnerNetworkAdapter` · `SinkNetworkAdapter` · `SinkPlateDropperNetworkAdapter` · `TrashCanNetworkAdapter` | Adapter network của từng station |
| `ChoppingBoardNetworkPause`/`PotNetworkPause`/`SinkNetworkPause` | Lưu/khôi phục tương tác khi pause |
| `LevelLoader` + `LevelAnchor` ⭐ | Load layout của `LevelSO.levelPrefab` + spawn station tại anchor (server-only, sau `OnLoadEventCompleted`); `LevelLoader.IsCurrentLevelReady` = map đã sẵn sàng. Level prefab có `LevelRoot` (nhánh `Environment` + `Layout`): mọi máy instantiate prefab, client bỏ nhánh Layout, server giữ để spawn station; prefab cũ (không LevelRoot) vẫn dùng `WorldSO.environmentPrefab`. **Level Editor** (Play Mode, scene `Scenes/LevelEditor_Scene`, menu `PanicKitchen/Level Editor/`, code `NetworkGameplay/LevelEditor/`, asmdef `PanicKitchen.LevelEditor` chỉ build trong Editor) dựng/sửa level prefab + `LevelSO` rồi Lưu ngược vào asset |
| `LevelEndController` + `LevelSummaryController` | Cuối ván: pause toàn mạng, server tính kết quả + sao (theo `LevelSO`) rồi `ClientRpc` → `LevelSummaryEvent` cho UI |
| `LevelSummaryButtonController` | Nút Retry/Next/Return của màn summary (host-only, load scene qua NGO; Return to Room giữ kết nối → về lobby) |
| `LevelChangeController` ⭐ (in-scene NetworkObject) | **Select Level** (host-only, ở màn summary + menu tạm dừng): host `Host_Request(level)` → `ProposeClientRpc` → mỗi client `Respond(accept)` → đủ đồng ý thì `Prepare` + `PrepareLevelClientRpc` + load lại `Gameplay`; 1 client từ chối / quá 20s / host hủy / client rời → `CancelClientRpc`. Cập nhật `GameplaySessionData.Snapshot.MapId` để Next Level tính từ level mới. UI: `LevelChangePanelUI` + `LevelChangeCardUI` (prefab `UI/Prefab/LevelChangePanel`), danh sách level = `_levels` trên controller |
| `WorldSO.ambientPrefab` + `LevelLoader` | Lớp trang trí động (khách ngồi bàn, NPC đi dạo, đèn, `AmbientRushHour`…) instantiate cục bộ mọi máy — độc lập layout; code `Gameplay/Ambient/` |
| Struct `IngredientRequirementNet`, `ProgressNet` | INetworkSerializable |

**Editor-only** (`Editor/`, assembly `PanicKitchen.Network.Gameplay.Editor`): `LevelAnchorConverter` (layout → LevelAnchor + prefab variant), `LevelLayoutValidator`, `LevelLayoutMenu` (menu `PanicKitchen/Level Layout/`), `NetworkPrefabRegistration`.

### PanicKitchen.Gameplay (`F1_Gameplay/Gameplay` — UI)
`LevelTimerUIController` ⭐ (neo ServerTime, pause-aware — dồn `_accumulatedTime`) + `LevelTimerUIView` (DOTween, `SetUpdate(true)` chạy khi pause) · `LevelScoreController/View` · `LevelOrderUIController/View` + `OrderItem` + `CookGuide` · `LevelIntroUIController/View` + `PlayerReadyItem` (⚠️ namespace PanicKitchen.UI) · `SettingUI*` · `ReportPanel*` (placeholder hardcode "PLayer1"). ⚠️ Thư mục `GameController/` **trống** — không có class GameController nào (xem §3).

### PanicKitchen.UI (`F1_Gameplay/UI`)
`NetworkRoleController` 🔑 entry-point scene (nút Host/Client/Server) · `NetworkRolePanel` (3 button).

## 3. Điều phối gameplay

`PlayerInputNetworkAdapter` xử lý hành động, `OrderManager` và `ScoreManager` quản lý đơn và điểm, `ConnectionController` và `LevelIntroUIController` phụ trách sẵn sàng và mở ván, `SettingController` và `PauseController` điều phối tạm dừng. Khi hết giờ, `LevelEndController` nhận `OnLevelTimeOut` và dừng ván. `LevelSummaryController` tổng hợp số đơn, điểm và sao trên host, rồi gửi kết quả đến các client để hiển thị. `GameResultReporter` của khu `_Menu` gửi kết quả của tài khoản đã đăng nhập lên backend nếu level có ID và không phải level debug.

## 4. Thực thể runtime

- **Player prefab** (`NetworkConfig.PlayerPrefab`, `_Project/.../Player/Prefab/Player.prefab`). Owner đọc input, chạy `PlayerMover` cục bộ và đồng bộ transform theo owner authority. `SubmitMovementServerRpc` gửi khi hướng thay đổi để server cập nhật animation đồng bộ và xử lý ngắt tương tác. `LobbyNetworkManager` spawn nhân vật trong Gameplay và despawn khi về lobby. Khi một người sở hữu nhiều nhân vật, `LocalCharacterSwitcher` đổi nhân vật nhận input bằng Tab.
- **2 hệ pool song song**: `NetworkItemSpawner` (server, network thật) và `LocalItemSpawner` (máy cục bộ, chỉ visual Dish).
- **Pattern adapter**: thân local (Stations/Holdable) + NetworkAdapter (Network.Gameplay). Điểm khớp công thức: sort recipes theo số nguyên liệu giảm dần rồi `IsContainAny` lấy match đầu.

## 5. Cảnh báo khi sửa code (bug tiềm ẩn đã phát hiện)

- `PlayerActionNetworkAdapter`: `public Transform Transform => Transform;` — **tự tham chiếu → StackOverflow nếu gọi** (chưa ai gọi nên chưa nổ).
- `Plate.cs`: `IsPickedUp => throw new NotImplementedException()` — nổ nếu gọi.
- `DishSO.IsContainAny`: list rỗng log "Returning false" nhưng **return true** — log mâu thuẫn code.
- `NetworkItemSpawner.Server_SpawnItem` trả **null** khi prefab chưa đăng ký (async 1 frame) — caller dễ nhận null.
- `Sink.WashPlate` chồng coroutine nếu gọi liên tiếp (đoạn StopCoroutine bị comment).
- `_playerColor` NetworkVariable + `OnSkinChanged` rỗng — dữ liệu mạng chết.
- Nhiều NetworkVariable khai perm `Owner` nhưng ghi qua `Server_*` — chỉ đúng vì server spawn/own; **vỡ nếu đổi ownership**.
- Singleton lẫn liều: có nơi `Destroy(gameObject)`, có nơi `Destroy(this)`.
- TODO (6): `PlayerInputNetworkAdapter.cs:353` (thông báo không đặt được đồ), `OrderManager.cs:108/115` (effect đúng/sai), `OrderItem.cs:25/28` (time limit + pooling CookGuide), `LevelOrderUIController.cs:60` (effect sai).

## 6. Dọn dẹp đề xuất (nếu có dịp)

1. Tách if-else 250 dòng `RequestPickDropServerRpc` thành strategy từng cặp item/carrier.
2. Convert nốt các layout level còn lại sang `LevelAnchor` rồi tắt `LevelLoader._allowLegacyLayoutObjects` (xem [05 §Layout level](05-scenes-prefabs.md)).
3. Xoá ~12 file dead code (5 Zone + 5 Debug + TimerManager + SceneObjectPooling + PlayerAction).
4. Thống nhất naming: `LabDiner.LocalObjectSpawner` → PanicKitchen, `DishSO1.cs` → `DishDatabaseSO.cs`, `PotDishDectector` → Detector, asmdef `Player` → `PanicKitchen.Player`.
5. Di chuyển `SettingPanel.prefab`/`ReportPanel.prefab` ra khỏi thư mục `Script/`.

## Cập nhật 2026-11-19 (fix playtest 3 người)

- `HeldItemFollower` (trên Ingredient/Plate/Pot/Pan): ngoài bám HoldPoint trên tay player, còn ép đồ nằm trên station 1 ô (CounterTop, Stove, IngredientCrate, ChoppingBoard) về đúng pose server tính (`localPosition = holdPoint.localPosition`, rotation identity) → client không còn thấy đồ lệch tâm.
- `FaceCamera` có `[DefaultExecutionOrder(1000)]` — phải chạy sau `HeldItemFollower` (100), nếu không UI trên đĩa/nồi ở client bị xoay lệch.
- `StationTopCatcher`: thêm `OnTriggerEnter` + quét `OverlapBox` mỗi 0.25s ở server (Rigidbody ngủ không sinh `OnTriggerStay` → đồ ném bị kẹt). Trigger mặt trên các station nâng lên `size.y 0.8, center.y 1.0`. Rigidbody nguyên liệu dùng `Continuous Speculative`.
- `GameplayCarryCleanup.Server_ReleaseAllCarriedItems()` — server gọi trước mọi lần load scene từ Gameplay (Retry/Next/Select Level/Return) để thả + thu hồi đồ đang cầm (nhân vật được tái sử dụng nên đồ con đi theo).
- `LevelSummaryButtonController`: Next Level lấy danh sách từ `LevelChangeController.Levels` (sắp theo unlockOrder, bỏ debug, bỏ level chưa có `levelPrefab`), xác định level hiện tại bằng `GameplayLevelSelection.Resolve`, cập nhật `Snapshot.MapId`. `_levelOrder` chỉ còn là dự phòng (trước đây chỉ có 2 level nên nút bị khoá).
- `LevelLoadingCover`: object `LevelLoadingCover` (canvas overlay, sortingOrder 900) đặt sẵn trong `Gameplay.unity` — che tới khi nhân vật của mình spawn (timeout 20s); mở thẳng scene để debug thì tự tắt.
- `PlayerNameTag`: child `NameTag` của `Player.prefab` (canvas world-space y=2.35 + FaceCamera, font FarmUI_Lilita Outline) — tên chủ nhân vật từ `GameplaySessionData.Snapshot`, tên mình màu vàng.
- `LobbyNetworkManager.SpawnGameplayPlayersWhenLevelReady` dùng `Physics.SyncTransforms()` thay `WaitForFixedUpdate`: intro pause (timeScale 0) ngay frame sau khi load nên FixedUpdate không chạy → trước đây nhân vật chỉ spawn sau countdown.
- `NetworkDebugOverlay` (Editor/Dev Build, F3 bật/tắt, F4 vị trí đồ trên station): role, clientId, RTT, timeScale, level, nhân vật & đồ đang cầm.
