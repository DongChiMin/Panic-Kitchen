# 05 — Scene & Prefab Inventory

> Nguồn: đọc YAML scene/prefab + Unity MCP ngày 2026-10-29. Scene đang mở trong editor có thể khác.
> Mục "NetworkPrefabs list" + "Layout level" cập nhật 2026-10-30 (sau khi tool convert chạy trên Layout_Tutorial).

## Scenes (3 scene trong build)

| Scene | Path | Vai trò |
|---|---|---|
| Bootstrap_Scene | `Assets/_Menu/Scenes/Bootstrap_Scene.unity` | Scene đầu tiên — chứa `Bootstrap` GO (NetworkManager + UnityTransport + BootstrapController), AudioManager (BGM/SFX), GameFlowManager, RoomData, SettingManager, EventSystem |
| MainMenu_Scene | `Assets/_Menu/Scenes/MainMenu_Scene.unity` | Menu chính — 491 GO: MainMenu/Lobby/JoinLobby/LeaderBoard/LobbyInvite (View+Controller+UIController), Auth panels, CharacterSelect, LevelSelect |
| Gameplay | `Assets/_Project/Scenes/Gameplay.unity` | Scene chơi — 323 GO, xem chi tiết dưới |
| SampleScene | `Assets/Scenes/SampleScene.unity` | Template Unity, không dùng |

### Gameplay.unity — nhóm object chính (theo separator comment trong scene)

- `_______________System____________________`: `Gameplay Manager`, `Instance Manager`, `TimerController`, `SettingController`, `PauseController`
- `_______________NetworkManager_________________________`: `NetworkRoleManager` + `NetworkRolePanel`, `ConnectionController`, `NetworkItemSpawner`, `LocalItemSpawner`, `Btn_StartServer/Host/Client`, `Btn_Select Level`, `Btn_ReturnToMenu` (debug buttons)
- `_______________Gameplay_____________________________________________`: `DishManager`, `PotManager`, `PlateManager`, `OrderController`, `ScoreController`, `StoveStation`, `HoldPoint`
- `_______________Environment____________________`: `Plane`, `Main Camera`, `Directional Light`
- `_______________UI_____________________________________________`: `Canvas_HUD` (LevelTimer, LevelOrder, LevelScore, LevelSummary, Stars, Report...), `Canvas_Panel`, `Canvas_Test`

## Prefab inventory (45 prefab, bỏ vendor)

### _Menu — panels & items

| Prefab | Scripts chính |
|---|---|
| `Prefabs/CharacterSelect/CharacterSelectPanel` | CharacterSelectView, CharacterSelectController, LobbyCharacterVisualManager, LobbyCharacterNetworkAdapter |
| `Prefabs/Items/InviteItem` | InviteItemView + InviteItemController |
| `Prefabs/Items/PlayerFrameItem` | PlayerFrameItemView + PlayerFrameItemController |
| `Prefabs/Items/PlayerItem` | PlayerItemView + PlayerItemController |
| `Prefabs/Items/RequestItem` | RequestItemView + RequestItemController |
| `Prefabs/Items/TopItem` | TopItemView + TopItemController |
| `Prefabs/LevelSelect/LevelCard` | LevelCardView |
| `Prefabs/LevelSelect/LevelSelectPanel` | LevelListView + LevelListController + FadeSlideEffect |
| `Prefabs/Panel/Auth/LoginView` | LoginView/LoginController/LoginPanelUIController |
| `Prefabs/Panel/Auth/RegisterView` | RegisterView/RegisterController/RegisterUIController |
| `Prefabs/Panel/Info/AccountPanel` | Account/ChangePassword/DeleteAccount (View+Controller+UIController) |
| `Prefabs/Panel/Info/FriendPanel` | Friend/AddFriend/FriendRequest/FriendTab (View+Controller+UIController), StaggeredPanelEffect |
| `Prefabs/Panel/Info/ProfilePanel` | ProfileView/ProfileController/ProfileUIController |
| `Prefabs/Panel/System/SettingPanel` | SettingPanel/SettingController/SettingUIController |
| `Prefabs/Player/Player` | (network prefab đăng ký — bản menu-side, không script riêng) |

### _Project — UI gameplay

| Prefab | Scripts chính |
|---|---|
| `F1_Gameplay/Gameplay/UI/Prefab/CookGuide` | CookGuide |
| `F1_Gameplay/Gameplay/UI/Prefab/OrderItem` | OrderItem |
| `F1_Gameplay/Gameplay/UI/Script/Report/ReportPanel` | ReportPanelUIView + ReportPanelUIController |
| `F1_Gameplay/Gameplay/UI/Script/Report/SettingPanel` | SettingUIView + SettingUIController |
| `F1_Gameplay/UI/Prefab/LevelIntro` | LevelIntroUIView + LevelIntroUIController |
| `F1_Gameplay/UI/Prefab/PlayerReadyItem` | PlayerReadyItem |
| `F1_Gameplay/NetworkGameplay/Prefab/NetworkObjectPool` | NetworkObjectPool (pool các network object — trung tâm spawn) |

### _Project — Holdables (đồ cầm)

| Prefab | Scripts chính |
|---|---|
| `Ingredient/Prefab/{Cabbage,Carrot,Tomato}` | IngredientItem, IngredientNetworkAdapter, NetworkPoolableObject, FaceCamera |
| `Ingredient/Prefab/{Cabbage,Carrot,Tomato}_Chopped` | (như trên — bản đã cắt) |
| `Ingredient/Prefab/Root/Root_Ingredient` | (prefab gốc cho ingredient) |
| `Plate/Prefab/Plate` | Plate, PlateNetworkAdapter, IngredientCarrierUI, FaceCamera |
| `Pot/Prefab/Pot` | Pot, PotCookLogic, PotVisual, PotDishDectector, PotNetworkAdapter, PotNetworkPause, IngredientCarrierUI |
| `Holdables/UI/Prefab/IngredientPlaceholderUI` | (UI placeholder, không script) |

### _Project — Stations (bếp)

| Prefab | Scripts chính |
|---|---|
| `ChoppingBoard` | ChoppingBoard + ChoppingBoardNetworkAdapter + ChoppingBoardNetworkPause |
| `CounterTop` | CounterTop + CounterTopNetworkAdapter |
| `DeliveryCounter` | DeliveryCounter + DeliveryCounterNetworkAdapter |
| `IngredientCrate` | IngredientCrate + IngredientCrateNetworkAdapter |
| `PlateStation` | PlateStation + PlateStationNetworkAdapter + PlateSpawnerNetworkAdapter |
| `SinkStation` | Sink + SinkNetworkAdapter + SinkNetworkPause + SinkPlateDropper + SinkPlateDropperNetworkAdapter |
| `TrashCan` | TrashCan + TrashCanNetworkAdapter |

### Khác

| Prefab | Scripts |
|---|---|
| `_Project/F3_ItemData/Data/Dish/Prefab/Salad`, `Vegetable Soup` | Dish + LocalPoolableObject |
| `_Shared/Characters/Prefabs/Chef_<Skin>_Visual` (15 skin) | Visual nhân vật từ `Overcooked2_SelectedAssets` (CHR_Chef_01 + 1 skin, đã lọc còn Body/Head/Hand/Hat; Animator dùng `Animations/Controllers/AC_Overcooked_Chef`). Không script. Mỗi skin có 1 `Data/PlayerData_Chef_<Skin>` (thứ tự trong `CharacterDatabase`); `Player.prefab` (PlayerSkin) giữ 15 visual cùng thứ tự |
| `Assets/Resources/ServerNotificationPanel` | ServerNotificationView/Controller/UIController + PopScaleEffect (load qua Resources) |

## NetworkPrefabs list (`Assets/DefaultNetworkPrefabs.asset`)

22 prefab đăng ký (thứ tự trong file):

1. `_Project/.../Player/Prefab/Player` ← player thật
2. `Cabbage`, 3. `CounterTop`, 4. `IngredientCrate`, 5. `Tomato`
6. `ChoppingBoard`, 7. `TrashCan`, 8. `NetworkObjectPool`
9. `Cabbage_Chopped`, 10. `Tomato_Chopped`, 11. `Carrot`, 12. `Carrot_Chopped`
13. `Root_Ingredient`, 14. `Plate`, 15. `PlateStation`
16. `DeliveryCounter`, 17. `_Menu/Prefabs/Player/Player` (bản menu-side), 18. `Pot`
19. `SinkStation`, 20. `StoveStation`
21. `DeliveryCounter_scale` ← **variant do tool convert sinh** (scale của instance trong layout)
22. `CounterTop_isSpawn_HoldPoint` ← **variant do tool convert sinh** (`_isSpawn` + HoldPoint)

> Unity chỉ đồng bộ **position/rotation** khi spawn NetworkObject, **không sync scale**. Vì vậy instance trong layout bị đổi scale/field khác prefab gốc được tool sinh thành prefab variant riêng và đăng ký vào list này (xem §Layout level).

## Layout level (`LevelSO.levelPrefab`)

Server instantiate layout khi vào Gameplay, nhưng **layout không chứa NetworkObject nào** — chỉ visual tĩnh + `LevelAnchor`. Mỗi anchor giữ `stationPrefab` (+ `rotationOffset`, + `initialItemPrefab` tùy chọn — vật phẩm đặt sẵn lên station khi bắt đầu, hiện dùng cho Pot trên StoveStation ở `Layout_Tutorial`); `LevelLoader` spawn station từ prefab gốc tại vị trí anchor. `StoveStation` mặc định tắt lửa (`_fireVisual`), chỉ bật khi nồi trên bếp đang nấu.

- Tooling: menu `PanicKitchen/Level Layout/` → *Phân tích* (dry-run) · *Convert layout đang chọn* · *Convert tất cả layout trong LevelSO* · *Kiểm tra layout* (validator).
- Code: `_Project/Modules/F1_Gameplay/NetworkGameplay/Editor/` (`LevelAnchorConverter`, `LevelLayoutValidator`, `LevelLayoutMenu`, `NetworkPrefabRegistration`), assembly `PanicKitchen.Network.Gameplay.Editor`.
- Layout hiện có: `F3_ItemData/Data/Level/Prefab/Layout_Tutorial.prefab` — 15 anchor, 0 NetworkObject.
- Validator báo lỗi khi: còn NetworkObject trong layout · anchor chưa gán prefab · prefab không phải root / có hash 0 / chưa đăng ký list.
- Lưu ý: client **không** instantiate layout → visual tĩnh đặt trong layout chỉ tồn tại trên server.

## Theme KayKit — Chương 1 "Farmhouse Bistro" (cập nhật 2026-11-03, branch `feat/kaykit-theme`)

> Thay toàn bộ visual station/vật cầm/môi trường/món ăn từ Overcooked 2 sang **KayKit Restaurant Bits (CC0)** tại `Assets/Asset/KayKit_Restaurant_Bits_1.0_FREE`. Kế hoạch chi tiết: [PLAN-kaykit-theme-swap.md](PLAN-kaykit-theme-swap.md). Logic gameplay/network **không đổi** (chỉ `Plate.cs` thêm 2 field tùy chọn).

- **Visual**: mỗi prefab station/holdable có child `__KayKitVisual` (mesh KayKit, material `Asset/KayKit…/Materials/M_KayKit.mat` copy từ material nhúng của FBX + bật Emission cho highlight). Quầy/crate kéo XZ cho vừa ô lưới (1.5 m), chiều cao = `ItemScale` 0.6 để khớp `HoldPoint`; đồ cầm/đĩa/nồi scale đều 0.6. Child `__AssetPackVisual` (Overcooked) đã xoá, trừ TrashCan.
- **Plate**: `_cleanVisual`/`_dirtyVisual` (mesh `plate`/`plate_dirty`) — `SetDirty/SetClean` bật/tắt; nếu để trống vẫn đổi material như cũ.
- **Pot**: súp = cylinder dẹt (`Liquid`) nhuộm màu bằng `_BaseColor` (PotVisual không đổi).
- **Nguyên liệu (8)**: lettuce, tomato, carrot, onion, potato, cheese, bun, meat (patty chain: steak → patty → patty chín). Đã bỏ Cabbage/Cucumber.
- **Món (4)**: `burger_plain`, `burger_cheese`, `salad_garden`, `stew_beef`. Plated stage (28) sinh tự động từ mọi tập con công thức → `PlatedVisualSet_Farmhouse`.
- **World**: `World_Farmhouse` (ID `world_farmhouse`, đổi tên từ `World_Burger`, GUID giữ nguyên). Env `Env_World_Farmhouse` (sàn `floor_kitchen`, tường, cột, tủ lạnh).
- **Level**: Tutorial, W1-1…W1-5, MechanicTest (debug). Thumbnail bake từ layout (`Data/IconKK/Thumb_*.png`).
- **Tool Editor** (`NetworkGameplay/Editor`, menu `PanicKitchen/KayKit/`): `KayKitVisualSwapper` (Swap Station + Holdable Visuals) · `KayKitContentBuilder` (Build Content: SO, prefab, stage, icon) · `KayKitEnvironmentBuilder` (Build Environment) · `World1LevelBuilder` (World 1/Build Levels, ký hiệu lưới thêm `r` Carrot, `o` Onion, `p` Potato). Tất cả idempotent.
- **Vẫn dùng Overcooked 2 (nợ bản quyền)**: nhân vật + animation, TrashCan, UI sprite/font, audio, VFX, `Mechanics_Fire`. Asset OC không còn tham chiếu (4 world pack, phần lớn Food_Base/Utensils/Kitchen) đã xoá.
- **Credit**: KayKit Restaurant Bits © Kay Lousberg (www.kaylousberg.com), CC0.
