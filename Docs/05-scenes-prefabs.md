# 05 — Scene & Prefab Inventory

> Nguồn: đọc YAML scene/prefab + Unity MCP ngày 2026-10-29. Scene đang mở trong editor có thể khác.
> Mục "NetworkPrefabs list" + "Layout level" cập nhật 2026-10-30 (sau khi tool convert chạy trên Layout_Tutorial).

## Scenes (3 scene trong build)

| Scene | Path | Vai trò |
|---|---|---|
| Bootstrap_Scene | `Assets/_Menu/Scenes/Bootstrap_Scene.unity` | Scene đầu tiên — chứa `Bootstrap` GO (NetworkManager + UnityTransport + BootstrapController), AudioManager (BGM/SFX), GameFlowManager, RoomData, SettingManager, EventSystem |
| MainMenu_Scene | `Assets/_Menu/Scenes/MainMenu_Scene.unity` | Menu chính, đăng nhập, lobby, chọn nhân vật và màn chơi |
| Gameplay | `Assets/_Project/Scenes/Gameplay.unity` | Scene chơi, nhận cấu hình level và dựng map lúc chạy |
| LevelEditor_Scene | `Assets/_Project/Scenes/LevelEditor_Scene.unity` | Công cụ ngoài build. Mở qua `PanicKitchen/Level Editor/Mở và chạy`. |
| SampleScene | `Assets/Scenes/SampleScene.unity` | Template Unity, không dùng |

### Gameplay.unity — nhóm object chính (theo separator comment trong scene)

- `_______________System____________________`: `Gameplay Manager`, `Instance Manager`, `TimerController`, `SettingController`, `PauseController`
- `_______________NetworkManager_________________________`: `NetworkRoleManager` + `NetworkRolePanel`, `ConnectionController`, `NetworkItemSpawner`, `LocalItemSpawner`, `Btn_StartServer/Host/Client`, `Btn_Select Level`, `Btn_ReturnToMenu` (debug buttons)
- `_______________Gameplay_____________________________________________`: `DishManager`, `PotManager`, `PlateManager`, `OrderController`, `ScoreController`, `StoveStation`, `HoldPoint`
- `_______________Environment____________________`: `Plane`, `Main Camera`, `Directional Light`
- `_______________UI_____________________________________________`: `Canvas_HUD` (LevelTimer, LevelOrder, LevelScore, LevelSummary, Stars, Report...), `Canvas_Panel`, `Canvas_Test`

## Prefab chính theo module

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
| `DeliveryCounter` | DeliveryCounter + DeliveryCounterNetworkAdapter; visual = cửa sổ order + thảm có mũi tên chạy (`ScrollingChevrons`, dựng bởi menu `PanicKitchen/KayKit/Rebuild DeliveryCounter`) |
| `IngredientCrate` | IngredientCrate + IngredientCrateNetworkAdapter |
| `PlateStation` | PlateStation + PlateStationNetworkAdapter + PlateSpawnerNetworkAdapter |
| `SinkStation` | Sink + SinkNetworkAdapter + SinkNetworkPause + SinkPlateDropper + SinkPlateDropperNetworkAdapter |
| `TrashCan` | TrashCan + TrashCanNetworkAdapter (chỉ nhận nguyên liệu; đĩa/nồi/chảo thả vào bị đẩy ra) |

### Khác

| Prefab | Scripts |
|---|---|
| `_Project/F3_ItemData/Data/Dish/Prefab/Salad`, `Vegetable Soup` | Dish + LocalPoolableObject |
| `_Shared/Characters/Prefabs/Chef_<Skin>_Visual` (15 skin) | Visual nhân vật từ `Overcooked2_SelectedAssets` (CHR_Chef_01 + 1 skin, đã lọc còn Body/Head/Hand/Hat; Animator dùng `Animations/Controllers/AC_Overcooked_Chef`). Không script. Mỗi skin có 1 `Data/PlayerData_Chef_<Skin>` (thứ tự trong `CharacterDatabase`); `Player.prefab` (PlayerSkin) giữ 15 visual cùng thứ tự |
| `Assets/Resources/ServerNotificationPanel` | ServerNotificationView/Controller/UIController + PopScaleEffect (load qua Resources) |

## NetworkPrefabs list (`Assets/DefaultNetworkPrefabs.asset`)

Danh sách đăng ký có 52 tham chiếu prefab. Các nhóm chính gồm player, station và biến thể theo layout, nguyên liệu theo trạng thái, nồi, đĩa và network object pool. Danh sách đầy đủ nằm trong `Assets/DefaultNetworkPrefabs.asset`.

> Unity chỉ đồng bộ **position/rotation** khi spawn NetworkObject, **không sync scale**. Vì vậy instance trong layout bị đổi scale/field khác prefab gốc được tool sinh thành prefab variant riêng và đăng ký vào list này (xem §Layout level).

## Layout level (`LevelSO.levelPrefab`)

Prefab màn chơi có `LevelRoot` với hai nhánh `Environment` và `Layout`. `LevelLoader` instantiate prefab trên mọi máy. Client giữ `Environment`, host giữ thêm `Layout` và dùng `LevelAnchor` để spawn station mạng sau khi các máy tải scene xong. Mỗi anchor có `stationPrefab`, `rotationOffset` và có thể đặt `initialItemPrefab`, chẳng hạn nồi đặt sẵn trên bếp. Với prefab cũ thiếu `LevelRoot`, mỗi máy dựng môi trường từ `WorldSO.environmentPrefab`.

Nhóm `Layout/PlayerSpawns` chứa 4 `PlayerSpawnPoint` (index 0–3) để định vị và hướng nhìn nhân vật. Level Editor thêm điểm mặc định khi tạo/lưu. `LevelSO.requiredPlayers` quy định số nhân vật tối thiểu cần spawn. Khi ít người hơn số nhân vật, host phân thêm nhân vật cho người chơi hiện có. HUD hiện `TAB Switch Chef` khi một người sở hữu nhiều nhân vật.

- Tooling: menu `PanicKitchen/Level Layout/` → *Phân tích* (dry-run) · *Convert layout đang chọn* · *Convert tất cả layout trong LevelSO* · *Kiểm tra layout* (validator).
- Code: `_Project/Modules/F1_Gameplay/NetworkGameplay/Editor/` (`LevelAnchorConverter`, `LevelLayoutValidator`, `LevelLayoutMenu`, `NetworkPrefabRegistration`), assembly `PanicKitchen.Network.Gameplay.Editor`.
- Layout nằm trong `F3_ItemData/Data/Level/Prefab/`. Dữ liệu được chọn ở lobby lấy từ `LevelDatabase.asset` của `_Menu`, sau đó theo tham chiếu `LevelSO.levelPrefab`.
- `LevelDatabase.asset` tham chiếu `Level_1` (`Assets/Resources/Levels/Level_1.asset`, ID `w1_1`) và `Level_MechanicTest` (`F3_ItemData/Data/Level/`, ID `mechanic_test`, `isDebug`). `Level_MechanicTest` cũng là `_fallbackLevel`/`_levelData` trong `Gameplay.unity` (dùng khi mở thẳng scene để debug). Màn debug chỉ hiện trong danh sách level khi chạy trong Editor.
- Validator báo lỗi khi: còn NetworkObject trong layout · anchor chưa gán prefab · prefab không phải root / có hash 0 / chưa đăng ký list.

## Lịch sử chuyển theme KayKit (2026-11-03, branch `feat/kaykit-theme`)

> Các ghi chú dưới đây ghi lại đợt chuyển theme. Chapter đầu trong `LevelDatabase.asset` hiện là `WORLD 1  BURGER BISTRO`, với `World_Burger.asset` (`world_burger`). Nguồn asset hiện dùng được ghi trong [CREDITS.md](../CREDITS.md). Kế hoạch gốc nằm ở [PLAN-kaykit-theme-swap.md](PLAN-kaykit-theme-swap.md).

- **Visual**: mỗi prefab station/holdable có child `__KayKitVisual` (mesh KayKit, material `Asset/KayKit…/Materials/M_KayKit.mat` copy từ material nhúng của FBX + bật Emission cho highlight). Quầy/crate kéo XZ cho vừa ô lưới (1.5 m), chiều cao = `ItemScale` 0.6 để khớp `HoldPoint`; đồ cầm/đĩa/nồi scale đều 0.6. Child `__AssetPackVisual` (Overcooked) đã xoá, trừ TrashCan.
- **Plate**: `_cleanVisual`/`_dirtyVisual` (mesh `plate`/`plate_dirty`) — `SetDirty/SetClean` bật/tắt; nếu để trống vẫn đổi material như cũ.
- **Pot**: súp = cylinder dẹt (`Liquid`) nhuộm màu bằng `_BaseColor` (PotVisual không đổi).
- **Nguyên liệu (8)**: lettuce, tomato, carrot, onion, potato, cheese, bun, meat (patty chain: steak → patty → patty chín). Đã bỏ Cabbage/Cucumber.
- **Món (4)**: `burger_plain`, `burger_cheese`, `salad_garden`, `stew_beef`. Plated stage (28) sinh tự động từ mọi tập con công thức → `PlatedVisualSet_Farmhouse`.
- **World**: `World_Farmhouse` (ID `world_farmhouse`, đổi tên từ `World_Burger`, GUID giữ nguyên). Env `Env_World_Farmhouse` (sàn `floor_kitchen`, tường, cột, tủ lạnh).
- **Level**: Tutorial (salad), W1-1 sashimi cá/tôm · W1-2 sushi cá · W1-3 sashimi tôm + sushi dưa chuột · W1-4 sushi cá/dưa chuột · W1-5 pasta sốt cà chua · W1-6 salad + sushi (W1-3…6 bật đĩa bẩn), MechanicTest (debug). Mỗi level một kiểu bếp (chữ L, đảo, hai bếp nhỏ, hành lang…). Thumbnail render từ layout (`Data/IconKK/Thumb_*.png`). Nguồn sự thật = `KitchenLevelBuilder.Tutorial/World1`.
- **Tool Editor** (`NetworkGameplay/Editor`, menu `PanicKitchen/KayKit/` + `PanicKitchen/World 1/`): `KayKitVisualSwapper` (Swap Station + Holdable Visuals) · `KayKitEnvironmentBuilder` (env kiểu cũ cho layout không LevelRoot) · **`KitchenLevelBuilder`** (Build Tutorial Level · World 1/Build Levels — mỗi level một `LevelDef`: lưới 11×7 bước 1.5 khít, món, thời gian, sao, đĩa bẩn → `Layout` (anchor, bếp `S` có sẵn nồi) + `Environment` (bếp kín, tường cutaway, tủ lạnh/lò ở ô trống hàng sau, phòng ăn sau cửa sổ giao món, hiên, sân sau, vỉa hè/đường; nhóm `Blockers` = BoxCollider layer Default) + LevelSO + thumbnail + đồng bộ `LevelDatabase` lobby) · **`World1MenuBuilder`** (World 1/Build Menu Content — nguyên liệu Fish/Prawn/Rice/Seaweed/Pasta: SO + prefab Raw/Chopped (copy khuôn Tomato, visual OC2) + crate + NetworkPrefabs; món `sashimi_fish`, `sashimi_prawn`, `sushi_fish`, `sushi_cucumber`, `pasta_tomato`: DishSO + icon render `Data/Dish/Icon/` + prefab plated cho mọi tập con trong `PlatedVisualSet_Burger`) · `World1LevelBuilder` (chỉ còn bảng ký hiệu lưới + tra station prefab; crate mới `f` Fish, `w` Prawn, `i` Rice, `n` Seaweed, `a` Pasta). Tất cả idempotent; chạy Build Menu Content trước Build Levels.
- **Vẫn dùng Overcooked 2 (nợ bản quyền)**: nhân vật + animation, TrashCan, audio, VFX, `Mechanics_Fire`. Asset OC không còn tham chiếu (4 world pack, phần lớn Food_Base/Utensils/Kitchen) đã xoá.
- **Credit**: KayKit Restaurant Bits © Kay Lousberg (www.kaylousberg.com), CC0.

## UI theme (2026-11-04)
- UI đã đổi sang **Farm Game UI – Starter 2D** (`Assets/maanetorn/Farm Game UI - Simple 2D UI`, asmdef `FGUIStarter`): nút `button_<màu>_default/pressed_2`, panel/panel_inner/panel_title, slider; Button dùng SpriteSwap (pressed).
- Font mặc định: `Assets/Resources/UI/FarmUI_Lilita SDF.asset` (Lilita One, atlas Dynamic, fallback LiberationSans cho tiếng Việt). TMP Settings default + `HudFeedback`/`TutorialDirector` đã trỏ font này; `OC_Header/OC_Body SDF` không còn được tham chiếu.
- Thay hàng loạt bằng script đổi GUID (builtin UISprite/Background → panel, nút Kenney/OC → nút Farm). Icon glyph Kenney, icon ingredient OC giữ nguyên.
- Palette UI: panel kem `panel_2`, panel con `panel_inner_2` (tint #F7D499), chữ nâu `#5C3A1C` (trắng trên nút red/green/blue/purple), lỗi đỏ. Nút có sprite pressed (Button Transition = SpriteSwap).
- Level select (`LevelSelectPanel`/`LevelCard`) đã dựng lại bằng Farm UI: `FarmBg`, `FarmGridBg`, `FarmTitleBanner` (tạo tự động), thẻ level = panel kem + nhãn vàng, sao dùng sprite Kenney star.
- Chữ trên nút/banner: trắng + viền nâu (material `Assets/Resources/UI/FarmUI_Lilita Outline.mat`, theo demo scene của pack); chữ trên panel kem: nâu, material thường. Panel con `panel_inner_2` giữ màu đào gốc (không tint). Ô slot xám/thanh tối → `panel_inner_2`.

## UI layout rebuild (2026-11-04, đợt 2)
- Toàn bộ layout đã dựng lại theo Farm UI: modal = panel kem + **banner nâu liền mép trên** (`FarmBanner`, chữ trắng viền nâu, nút X đỏ nằm trong banner); thẻ con = `panel_inner_2`; nút = sprite Farm theo màu (green=xác nhận, red=thoát/huỷ, yellow=phụ, blue=thông tin).
- Màn đã dựng: Login/Register, MainMenu (profile card + 4 icon button + Create/Join), JoinLobby, Lobby (LOBBY/LEVEL card, frame người chơi, character select), InvitePanel, Friend drawer, LeaderBoard, Profile, Account, Setting, ServerNotification, Loading, LevelSelect, HUD (score/timer/order/Settings/Report), LevelIntro, Summary, Pause, Report; item: PlayerFrameItem/PlayerItem/RequestItem/InviteItem/TopItem/FriendWidget/OrderItem.
- **Placeholder trắng** (chờ asset): avatar người chơi (PlayerFrameItem/Profile/Item rows/TOP1-3 podium), thumbnail level (`S_level_BG` + preview trong LevelInfo), icon "+" mời người chơi, icon món/nguyên liệu trong OrderItem/CookGuide, banner/logo menu chính.
- Lưu ý khi sửa UI trong scene bằng script editor: với prefab instance phải gọi `PrefabUtility.RecordPrefabInstancePropertyModifications` nếu không override sẽ không được lưu.
- Icon UI: `Assets/Sprites/Icons/KenneyGameIcons/` (Kenney Game Icons, CC0, bản trắng 2x — tint bằng màu Image: nâu trên nút vàng/xám, trắng trên nút đỏ/xanh). Mapping: friend=multiplayer, addFriend=singleplayer, request=import, search=zoom, setting=gear, leaderboard=trophy, exit=exitRight, logout=return, join lobby=exit, invite=share2, accept=checkmark, reject/kick/close=cross.
- Avatar mặc định: `Resources/UI/DefaultAvatar.png` + `AvatarDefaults` (F3_Data/Player); mọi chỗ không có avatar/tải lỗi đều hiện sprite này. `PlayerFrameItemView` gán avatar vào child `FarmAvatar` (không phải nền thẻ). Avatar tải qua `AvatarCache` (F3_Data/Player): cache sprite theo URL + URL theo userId cho cả phiên, gộp lượt tải trùng; mọi nơi (`ItemAvatarLoader`, `PlayerFrameItemController`, `MainMenuController`, `ProfileController`) gán ngay nếu đã có nên mở/tắt panel không nháy ảnh mặc định; sprite thuộc cache, nơi dùng không Destroy. Đổi avatar: `EditProfileController` `Put` ảnh vừa chọn vào URL mới.
- Avatar bo góc mượt (không viền): Image avatar dùng material `Assets/_Menu/Art/Materials/M_UI_RoundedAvatar.mat` (shader `PanicKitchen/UI/RoundedImage` ở `_Menu/Art/Shaders/UI_RoundedImage.shader`, SDF khử răng cưa, `_Radius` 0.22 theo UV, có hỗ trợ stencil/RectMask2D) — không dùng `Mask` stencil vì bị răng cưa. Shader bo theo UV 0..1 nên chỉ dùng cho sprite đứng riêng (avatar tải về, DefaultAvatar), không dùng sprite trong atlas. Cấu trúc: `AvatarBorder` (giữ vị trí/kích thước/LayoutElement cũ, Image tắt) → `AvatarMask` (Image + Mask đều tắt, để sẵn nếu cần viền) → `Avatar` (stretch, type Simple, vẫn là object script tham chiếu). Áp cho InviteItem, RequestItem, PlayerItem, TopItem, PlayerFrameItem (`FarmAvatar`), ProfilePanel (`AvatarFrame` + EditProfile `Avatar`), LeaderBoardPanel (3 podium; các con TOP/Icon/PlayerName chuyển ra `AvatarBorder` để không bị mask cắt). Thẻ profile menu chính: `Btn_Profile/AvatarMask/PlayerAvt`. Muốn có viền lại thì bật Image của `AvatarBorder` và đặt offset cho `AvatarMask`.
- `ProfilePanel` bố cục lại: trái `PrivateGroup` 380x328 (avatar 180 giữa, `PlayerName` căn giữa ellipsis, `Status` dưới tên — chỉ hiện khi xem người khác); phải `ProcessGroup` 720x328 gồm `AboutLabel` "ABOUT ME" + `AboutBox` (nền kem, chứa `PlayerDesc` — đã chuyển từ `ViewMode` sang) và `Label` "STATS" + `Info` (HorizontalLayoutGroup) 3 ô `Tile_MaxLv/TotalPlayed/TotalStar` = icon (trophy / mũi tên xanh / sao) + số lớn (text cũ, script chỉ ghi số) + `Caption` tĩnh. `ProfileController` ghi `MaxStage/TotalPlayed/TotalStars` dạng số thuần.
- Chữ không còn viền: material `FarmUI_Lilita Outline.mat` đã tắt outline (giữ lại để khỏi phải sửa prefab).

### Account / Change Password / Leaderboard (cập nhật UI Farm)
- `AccountPanel.prefab`: `ChangePasswordPanel` và `ComfirmDeletePanel` được chuyển lên làm con trực tiếp của root (sibling cuối) để lớp nền đen mờ (Image 0.65 alpha, kích thước 6000) phủ cả panel Account. Thẻ nội dung là `Panel` con (720px, banner nâu + nút X đỏ 64px, nút Change xanh / Confirm đỏ). Nút copy UserID dùng chữ "COPY" (nút vàng 110x48) vì bộ icon Kenney không có icon copy.
- `LeaderBoardPanel.prefab` + `TopItem.prefab`: dựng lại layout (cột podium trái, bảng phải có header RANK/PLAYER/STARS/LEVEL, strip "My rank" dưới). `TopItem` có `LayoutElement` cao 92, Content dùng VLG control width/height. Podium có thêm TMP `PlayerName` (gán trong `LeaderBoardController.RefreshPodium`).

### Toast dùng chung
- `ToastData` (`_Shared/Script/Notification`, namespace `DongChiMin.Shared`): `ToastData.Show/Success/Error("...")` — gọi được từ mọi assembly. `ToastController` (F2_Runtime/Mainmenu/Notification) tạo overlay xuyên scene từ `Resources/ToastPanel.prefab` và đẩy cho `ToastView` (F1_Presentation/MainMenu). Đang dùng: copy UserID, copy mã lobby, gửi/hủy/chấp nhận/từ chối kết bạn.

### Friend panel (tab + request)
- `FriendPanelView.Select` đổi sprite/spriteState giữa tab active (vàng, cao hơn) và inactive (vàng nhạt `Assets/_Menu/Art/UI/button_yellow_light_{default,pressed}.png` — bản `button_yellow_*_2` pha trắng 42%, cùng border 9-slice; trước là xám trông như bị disable); chữ + icon tab màu nâu, tab chưa chọn nhạt đi theo `inactiveLabelAlpha` (0.7, trừ `Badge`). `SettingPanel` (`inactiveTabSkin` + `inactiveLabelAlpha`) dùng cùng sprite vàng nhạt và chữ nhạt; tab đè lên mép card nội dung. Tab Request ẩn search (`FriendWidgetView.SetSearchVisible`).
- Tab Request chỉ hiện Pending; Accepted/Rejected chỉ hiện tới khi đóng panel (`FriendRequestData.IsResolvedThisView`).
- AddFriend: `PlayerItem` có `Btn_AddFriend` (+) / `Pending` + `Btn_CancelRequest`. Relationship mới `RequestSent`; bị từ chối => server trả lại `Stranger` => hiện lại nút +. Profile người khác: nút đổi ADD FRIEND / CANCEL REQUEST / UNFRIEND.
- Backend: thêm `DELETE /api/friend/request/{targetUserId}` và `Relationship = "RequestSent"` ở `/friend/search` + `/profile/{id}` — cần rebuild Docker server.
- `FriendWidget.prefab`: thêm `ContentCard` (nền peach) bao cả `SearchGroup` và `Scroll View`; Request tab ẩn search qua `FriendWidgetView.SetSearchVisible`. Đã xóa override cũ của widget trong `FriendPanel.prefab` / scene.

### Setting (3 tab: Audio / Graphics / Gameplay)
- `SettingPanel` (view) + `SettingController` + `SettingManager` (Bootstrap). Audio: Master, Music, SFX, Mute all (`AudioManager.MasterGain` áp lên mọi nguồn). Graphics: FPS limit (30/60/120/Unlimited, ép VSync tắt), Fullscreen/Windowed, Resolution (`OptionSelectorView` = nút trái/phải + nhãn). Gameplay: Screen shake (`GameFeelEvents.ScreenShakeProvider`). Lưu PlayerPrefs khi bấm SAVE, Back = revert. Hit-stop chưa tồn tại trong game nên chưa có mục tương ứng.
- Effect mới: `SlideEffect` (_Shared/.../UIEffect) trượt panel từ cạnh màn hình, dùng cho FriendPanel (từ phải).

### Lobby (rà soát UI)
- Căn chân nhân vật: `LobbyCharacterVisualManager.AlignFeetToSpawnPoint` chỉ tính bounds renderer đang bật và không ép `localBounds` skinned mesh (trước đây làm nhân vật bị nâng lên/bay).
- `PlayerFrameItem.prefab`: thêm `StatusBadge` (HOST/READY/WAITING, màu cấu hình trên `PlayerFrameItemView`), nút Kick có chữ X. `LobbyView.UpdateSlot` truyền `isReady`.
- `Btn_Copy` (LobbyID) dùng style như Account: nút vàng chữ COPY, đặt ngay sau mã.
- `LevelListPanel`: `background` có CanvasGroup gán vào `_backgroundCanvas` (nền mờ 0.6); `Panel` scale 0.8 (trong `LevelSelectPanel.prefab`). `LevelInfoGroup`/`ButtonGroup` scale 0.8, `LobbyInfoGroup` 0.85 (trên scene).
- `InvitePanel`: FriendPanel nhúng không còn `SlideEffect` (effect do InvitePanel quản); `View` kéo sát tab bằng offset.
- `LevelCard.prefab`: dựng lại bằng VerticalLayoutGroup — `Thumbnail` 16:9 (AspectRatioFitter), `Label_Lv` tên level (autosize 14–30, wrap, ellipsis), `Stars`; `BG`/`LockedOverlay`/`SelectedFrame` ignoreLayout. `LevelCardView` tìm thumbnail theo tên `Thumbnail`. HUD LEVEL ở lobby dùng cùng card (500x410, `LobbyView.EnsureSelectedLevelCard`); client thấy chữ "Host is choosing the level..." thay nút.
- `LevelSelectPanel.prefab`: Panel 1040x880 (không scale); mũi tên chapter nằm cạnh tiêu đề, Confirm ở dưới.
- `PlayerFrameItem.prefab`: `Btn_PlayerInfo` dùng VerticalLayoutGroup (avatar / tên / trạng thái); `PlayerFrameItemView.avatarImage` gán đúng `FarmAvatar` (trước đây rơi về ảnh nền thẻ nên sprite avatar đè lên nền).
- Sao level: `LevelCardView.Bind(..., earnedStars = 0)` — sao chưa đạt dùng `unearnedStarSprite` (kenney Grey/star); chưa có dữ liệu tiến độ theo level nên hiện luôn xám. HUD lobby dùng variant `LevelCard_Large.prefab` (tên/sao to hơn). `LevelSelectPanel` Panel 1040x840.
- Popup xác nhận dùng chung: `ConfirmData.Ask(title, message, onConfirm, confirmLabel)` (`_Shared/Script/Notification`) → `ConfirmController` (F2_Runtime/Mainmenu/Notification, overlay xuyên scene từ `Resources/ConfirmPanel.prefab`) → `ConfirmView`. Đang dùng cho nút Kick (`PlayerFrameItemController.KickRequest`).
- `PlayerFrameItem`: nút Kick ở góc phải trên; người chơi Ready có nền thẻ xanh + dấu tick xanh (`readyMark`, `readyCardColor`).
- `PlayerFrameItem` (cập nhật): bỏ nút X Kick và dấu tick Ready. Host bấm avatar người khác => `ActionMenu` (overlay tối) hiện 2 nút INFO / KICK (`PlayerFrameItemView.ToggleMenu`, `CanKick`); bấm nền menu để đóng. Người không phải host hoặc bấm chính mình => mở thẳng profile. KICK vẫn qua `ConfirmData`.
- `LevelSelectPanel` (cập nhật): bỏ phân trang chapter bằng mũi tên (ẩn `Btn_Back/Next`), thay bằng ScrollView dọc: Content (VLG + ContentSizeFitter) gồm `ChapterTitle` ("WORLD n", đặt từ `LevelListController.Refresh`), `LevelGrid` 4 cột x 12 card (card dư hiện LOCKED để test cuộn), `WorldTitle_2` và `ComingSoon` (tĩnh). `LevelListView.levelCards` = 12 card; controller chỉ bind chapter đang chọn vào grid.
- **Select Level (cuộn dọc theo chương)**: `LevelSelectPanel.prefab` có `ScrollView/Viewport/Content` (VerticalLayoutGroup + ContentSizeFitter). Mỗi chương là một `ChapterSection.prefab` (`LevelChapterView`: Title, Grid 4 cột, ComingSoon) do `LevelListView.EnsureSections` tạo từ `LevelDatabase`; card tạo từ `LevelCard.prefab` qua `LevelChapterView.EnsureCards`. Chương không có level => chữ COMING SOON. Đã bỏ nút chuyển chương/phân trang (`LevelListController` bind toàn bộ chương một lần).
- `LevelDatabase.asset`: chương World 1 gồm Tutorial, W1-1…W1-6 và MechanicTest; chương "WORLD 2" giữ danh sách rỗng để hiện COMING SOON. Các asset `Level_Locked_XX` vẫn nằm trên disk nhưng không lên UI; MechanicTest và nút UNLOCK ALL chỉ hiện trong Unity Editor. Confirm truyền `LevelSO.ID` để preview lobby và gameplay tìm đúng level. Mở khóa bình thường lấy `MaxStage` từ profile; backend tăng `MaxStage` khi màn đang mở cao nhất đạt ít nhất 1 sao, rồi mở tiếp qua mọi màn kế đã có sao từ trước (Tutorial không tính). Nút Next Level ở màn tổng kết chỉ hiện khi ván vừa chơi đạt ít nhất 1 sao.
- Select Level (cập nhật): quay lại dạng **một chương mỗi lần** có nút chuyển chương (`LevelListView.ShowChapter`, `previousChapterButton`/`nextChapterButton`/`chapterTitle` — cần dựng lại trong prefab). Host vào lobby tự mở panel chọn level (`LobbyController.OnEnable` → `Invoke(OnOpenSelectLevelClicked, 0.3s)`).
- **Select Level (bố cục "danh sách + chi tiết")**: cả `LevelSelectPanel` và `LevelSelectPanel_InGame` — trái là lưới 3 cột thẻ `LevelCard_Compact` (variant của `LevelCard`, ẩn điểm mốc sao; `ChapterSection` Grid 3 cột 184x184), phải là `DetailPanel` (nền cùng sprite/độ bo với `FarmGridBg`) gồm `DetailCard` (`LevelCard_Large`, `BindPreview`: ảnh bố cục màn lớn + mốc sao theo số người trong phòng), `InfoText` (thời gian, số người, đĩa bẩn, số đơn cùng lúc) và `RecipeRow` (icon `DishIcon` của `availableRecipes`, tạo từ `RecipeIcon.prefab`) — điền bởi `LevelListView.SetDetail` từ `LevelListController.Refresh`. Panel 1200x980: hàng chương (mũi tên Back/Next luôn hiện, tắt tương tác ở chương đầu/cuối) ở y=350, hai cột 620 + 480 cùng cao 670, chân trang gồm DEBUG (mép trái) và CONFIRM (đúng bề ngang khung chi tiết). Mở khóa **chỉ theo `MaxStage`** (sao ở level còn khóa vẫn lưu nhưng không mở và không hiện). `Btn_UnlockAllDebug` (gán vào `LevelListView.debugUnlockButton`, chỉ hiện khi `Debug.isDebugBuild`) là nút **bật/tắt**: bật = mở mọi level và hiện level `isDebug` (Mechanic Test), bấm lại = khóa lại theo `MaxStage` (nhãn đổi UNLOCK ALL ↔ RE-LOCK; level đang chọn chỉ mở nhờ debug thì quay về level đang áp dụng). Mặc định Mechanic Test ẩn.
- **LevelSelectPanel layout (cập nhật)**: `Panel` 1200x980 căn giữa (y=0), dựng bằng Layout Group: `Body` (VLG) > `Columns` (HLG) gồm `Left` (ChapterNav + ListFrame dạng grid 3 cột thẻ `LevelCard_Compact`) và `Right` (DetailPanel + `Btn_Confirm`, đáy trùng đáy list). Hàng icon món (`RecipeRow`) căn giữa, không có nhãn. `Btn_UnlockAllDebug` là nút icon con bọ (`Art/UI/Icon_Bug.png`) cạnh `Btn_Close`, đổi màu khi đang mở hết; Btn_Back/Next luôn hiện, chương đầu/cuối thì tắt interactable (ColorTint mờ).
- Sao level chưa đạt: ẩn `StarClear`, chỉ còn bóng sao tối (`StarOutline`); 3 sao cùng kích thước. Thanh trượt dọc chuẩn hoá (rộng 12, bo `pixelsPerUnitMultiplier` 12, `AutoHideAndExpandViewport`, spacing 6) cho FriendWidget/FriendPanel/Leaderboard/Select Level; Select Level có thêm Scrollbar.
- Style không outline: thanh trượt (Scrollbar) và Slider setting dùng `panel_inner_2` phẳng (track nâu nhạt alpha 0.16, handle cam, fill xanh) thay cho `slider_background_2`/button vàng có viền; viền chọn level (`SelectedFrame` Outline) giảm còn 3px. Card level: padding dưới 20, điểm sao cách sao ~8px.
- Logout có xác nhận: `MainMenuController.OnLogoutClicked` và `AccountController.OnLogoutClicked` gọi `ConfirmData.Ask("LOG OUT", ...)` trước khi `UserSession.ClearSession()`.
- Auth: `AuthFeedback` (F2_Runtime/Mainmenu/Auth) — regex email, `MinPasswordLength = 6` (khớp ChangePassword), màu thông báo (đỏ lỗi / nâu info / xanh thành công) và `Friendly(Exception)` đổi lỗi server/mạng thành câu dễ hiểu. Register kiểm tra: email trống → sai định dạng → mật khẩu trống → < 6 ký tự → xác nhận trống → không khớp. RegisterView prefab cao 745.
- Profile: mô tả trống hiện `ProfileView.DefaultDescription` (mờ). Panel 1180x590 (nhóm Private/Process cao 330). Edit UX: EDIT → (SAVE xanh + CANCEL xám), giới hạn tên 2-20 / mô tả 80 ký tự có bộ đếm, lỗi inline (`txt_editError`), trạng thái SAVING..., toast khi lưu, Back khi có thay đổi chưa lưu → `ConfirmData` "DISCARD CHANGES?"; CANCEL nạp lại dữ liệu gốc.
- **Edit Profile là panel riêng** (thay edit inline): `EditProfilePanel` là con của `ProfilePanel.prefab` (`EditProfileView` + `EditProfileController`; `EditProfileUIController` nằm ở root ProfilePanel, nghe `EditProfilePanelEvent`). `ProfileController` chỉ còn mở panel (nút EDIT) và cung cấp `CurrentProfile`/`CurrentAvatar`. Lưu xong: toast + đóng panel + `LoadProfileAsync()`. Đóng khi có thay đổi → `ConfirmData` "DISCARD CHANGES?".
- Thông báo lỗi dùng toast: `AuthFeedback.ShowError/ShowSuccess` (Login/Register) và ChangePassword gọi `ToastData`; nhãn trong panel auth chỉ còn trạng thái đang xử lý ("Logging in...").
- Bỏ các dòng thông báo trong panel (Login/Register `ErrorText`, ChangePassword `Message`, Join `Message`): lỗi/thành công đều qua `ToastData` (`AuthFeedback.ShowError/ShowSuccess(string)`). `ToastView` giữ lâu hơn cho câu dài: `holdSeconds + ký tự * secondsPerCharacter` (tối đa `maxHoldSeconds` = 6s); toast rộng 720, chữ tự co 20–34 và xuống dòng.
- Nút Exit ở main menu: hỏi xác nhận "QUIT GAME" rồi thoát (Editor: dừng Play mode; build: `Application.Quit`).
- `LoadingPanel` (Canvas_Shared) giờ là card nhỏ 460x150 giữa màn hình trên nền tối 45% (trước là cream toàn màn hình).
- `PlayerItem`: avatar 68, `Info` (tên + trạng thái, VerticalLayoutGroup, tên tự co) và `ButtonGroup`/`RelationshipGroup` là HorizontalLayoutGroup căn phải (nút ẩn/hiện thì các nút còn lại tự dồn sang phải). Icon: Join = `Joinlobby_Icon`, Invite = `invite_Icon` (Assets/Asset/Icons, màu nâu đậm); `InviteItem` Accept = `checkmark`.
- `ServerNotificationPanel`: bỏ `TitleText` trùng (chỉ giữ `Label_Title` do `ServerNotificationView.title` dùng) để tiêu đề không chồng nhau.
- **Thông báo lời mời vào phòng** (`Canvas_Shared/InviteToastView`): góc trên phải, cột `Stack` (VerticalLayoutGroup) tối đa 3 thẻ `InviteItem` (mới nhất ở trên), phần dư gom vào `MoreBadge` "+N more invites". `InviteController` diff danh sách (giữ thẻ cũ, chỉ thêm/bớt; thẻ ra khỏi danh sách `PlayOut` mờ dần + co chiều cao), xử lý hết hạn tập trung ở `Update` (kể cả thẻ bị ẩn). Thanh `TimeBar` co theo scale X (xanh → đỏ khi còn ≤ 1/3). Phòng đầy: hiện FULL và ẩn nút Accept. `LobbyInviteData.AddRealtime` thay lời mời cũ cùng người gửi + cùng phòng; chỉ bù độ trễ theo `CreatedAt` khi nạp lại invite cũ (tránh lệch đồng hồ). Lifetime 10s do server quyết định (`LobbyInviteService.InviteLifetime`).
- **Xin vào phòng (host xác nhận)**: không còn vào thẳng bằng mã phòng / nút Join bạn bè. `JoinRequestFlow.RequestAsync` (F2_Runtime/Mainmenu/Menu/JoinLobby) gọi hub `RequestJoinLobby` → server (`JoinRequestService`, RAM, 15s) gửi `ReceiveJoinRequest` (dùng chung `LobbyInviteDto`, `IsJoinRequest = true`) cho host → hiện trong cùng cột thẻ lời mời (chip "WANTS IN"; Accept/Decline → hub `RespondJoinRequest`). Host đồng ý → server ghi approval 30s và gửi `JoinRequestResolved` → người xin vào mới gọi REST join (`SwitchLobbyAsync`). `LobbyController.Join` chặn nếu không có approval, lời mời hợp lệ hoặc đã là thành viên (`IJoinRequestService.CanJoinAsync`). Từ chối / hết giờ (17s) / lỗi → toast cho người xin vào. Người xin offline: hub gửi `JoinRequestCancelled` cho host (gỡ thẻ), Accept bị từ chối với lý do "That player is no longer online.". Cần rebuild Docker (`docker compose up -d --build api`).
- **Loading**: `LoadingPanel` (card nhỏ, tạo/join phòng) và `LoadingFullPanel` (toàn màn hình, bắt đầu level) nằm trong `Canvas_Loading` riêng (sorting 500). Hai `LoadingUIController` (cùng trên `Canvas_Shared`) nghe event `Loading` / `LoadingFull`; khi mở loading thì tắt (`Canvas.enabled=false`) mọi canvas root khác trừ canvas loading và canvas `Persistent*` (toast/confirm), đóng hết loading thì bật lại. `LobbyUIController.loadingFullPanelEvent` dùng cho `GameplayStartRequested/Cancelled`.
- Thẻ **xin vào phòng** (`InviteItem`): không còn chip mã phòng + số lượng; thay bằng dòng `RequestText` "wants to join your room" (đỏ "Your room is full" khi phòng đầy, ẩn Accept).
- **Slot chờ người chơi vào**: host Accept một yêu cầu xin vào → `LobbyInviteData.OnJoinRequestAccepted` → `LobbyController` ghi nhận theo UserId (18s) và `LobbyView.SetPendingJoins(n)` đặt `PlayerFrameItemView.SetJoining(true)` cho n slot trống đầu tiên (overlay `JoiningOverlay`: spinner + "Joining...", chặn click nút +). Gỡ khi đúng người đó vào phòng; hết 18s mà chưa vào thì gỡ và toast lỗi cho host.
- **Hiệu ứng loading**: mở loading → các canvas khác mờ dần (CanvasGroup, 0.22s) rồi tắt, đóng loading → bật lại và hiện dần; nền loading fade in/out, card nhỏ có `PopScaleEffect`.
- **Loading khi quay về menu**. Canvas xuyên scene dùng chung cho `Returning to lobby…`, `Leaving game…`, `Leaving lobby…` và `Checking session…`. Panel đích mở xong mới bắt đầu fade. Login, Register và Join Room báo tiến độ tại nút. Leaderboard hiện trạng thái tải, trống hoặc lỗi trong danh sách.

### HUD lobby (PC) & stack lời mời
- Lề HUD 32px: `LobbyInfoGroup` góc trái-trên (scale 0.8), `LevelInfoGroup` góc phải-trên (0.72), `ButtonGroup` góc phải-dưới (0.72), `CharacterSelectPanel` giữa-dưới (scale 0.75, y=24).
- **Thông tin level ở HUD lobby**: `LevelInfoGroup` cao 970; `LevelInfo/LevelDetails` (nền bo + `LevelDetailInfoView`) nằm dưới thẻ level, hiện TIME / PLAYERS / PLATES / ORDERS + icon món (`LobbyView.levelDetails`, bind trong `SetLevelInfo`). `LevelDetailInfoView` dùng chung với `DetailPanel` của `LevelSelectPanel`.
- `Canvas_Shared/InviteToastView` (lời mời + xin vào phòng) neo **trên-giữa, nằm giữa HUD Lobby và HUD Level** (anchor top-center, x=243, y=-32), `Stack` VLG `UpperCenter` (xếp từ trên xuống) → không đè HUD nào.

### Menu chính: logo + thẻ người chơi
- `Canvas_MainMenu/Menu_View/View/Logo` (top-center, 640x320, y=-168) + `LogoIdleEffect` (chỉ nảy vào khi View bật; `breatheAmount`/`wobbleAngle` = 0). Logo là chữ TMP `LogoText/Text_PANIC` (cam gradient) + `Text_KITCHEN` (kem gradient), font `FarmUI_Lilita SDF` của UI, material `Assets/_Menu/Art/Materials/FarmUI_Lilita Logo.mat` (viền + underlay nâu). Bóng đổ mềm: `LogoText/Shadow_PANIC` + `Shadow_KITCHEN` (bản sao chữ, đặt trước chữ chính trong hierarchy, lệch (+24,-30), màu nâu α0.6, material `FarmUI_Lilita LogoShadow.mat` = face dilate + softness, tắt underlay); đổi nội dung chữ thì sửa cả bản bóng. Image logo ảnh cũ (`PanicKitchen_Logo.png`) vẫn còn trên `Logo` nhưng đã tắt.
- `View/ProfileGroup` thu gọn 400x108 (avatar 84, tên 30, email 18, NoWrap + Ellipsis), nền kem `panel_2`, khung avatar `button_yellow_default_2`, tên nâu (0.36,0.22,0.11), email cùng màu α0.75; `Btn_Logout` trong thẻ đã tắt (Logout nằm ở panel Account).
- `ProfilePanel.prefab` → `EditProfilePanel/.../Btn_Cancel`: sprite đỏ `button_red_default_2` (pressed `button_red_pressed_2`).
- `MenuChef` (gốc scene, đã chuyển ra khỏi `Menu_View/View`; `MenuChefShowcase`, `chopOnly`, `showWhileActive` = `Menu_View/View` + `JoinLobbyPanel/Panel` — chef hiện khi menu chính hoặc panel Join đang mở) hiện chef đã chọn tại `MenuChefSpot` (gốc scene, (1, 0.46, -16.1), quay +z) — đứng **sau đảo bếp**, mặt hướng về thớt, thỉnh thoảng (3–6s) chạy animation Chop 2.2s. Mỗi vòng Chopping đi qua `chopHitFraction` (0.97 — đo từ clip: tay bổ xuống ở cuối vòng) → `ChopImpactEvents.Raise(thớt)` + vụn `PFX_TomatoChop`; các món trong `IslandProps` có `ChopReactiveProp` nảy + lắc theo khoảng cách tới thớt (bán kính 4, giảm theo bình phương; cà chua thái trên thớt nảy mạnh, thớt chỉ rung). Không gắn Animation Event vì clip dùng chung với gameplay. Vào lobby: chef local đi từ `MenuChefSpot` về ô (`LobbyCharacterVisualManager._menuChefSpot`). Rời lobby: `LobbyCharacterVisualManager` ghi vị trí chef local lúc `ExitedLobby`, `MenuChefShowcase.OnEnable` cho chef đi bộ từ đó về bàn (`TryConsumeReturnPosition`, `LobbyChefWalker`) rồi mới chặt tiếp.

### Môi trường menu + lobby (`Environment`, gốc scene)
- Dựng từ KayKit Restaurant Bits (CC0), mọi mảnh scale **1.5** (lưới: sàn/tường 6 đơn vị, quầy 3x3, cao 1.5). Phòng kín x -9..27, z -21..9.5 (kéo dài về trước để đường bay camera luôn ở trong phòng, có `Wall_Front` + `FloorFront`), đặt trên bãi cỏ `Outside/Lawn` (1500x1500) + sương mù tuyến tính 45..170 (RenderSettings) để chân trời không lộ nền xám.
- `Shell`: sàn caro + `Shell/Walls` — tường **liền mạch** dựng bằng khối (không dùng mảnh tường KayKit vì khung viền của mỗi mảnh tạo vết nối; không còn pillar). Mỗi tường cao 9 (sàn 0.46 → trần 9.46), dày 0.75: dải xanh (0..2.85) / rãnh lõm (2.85..3.15) / kem tới trần. Dùng chung material `restaurant` của KayKit, mesh cube UV cố định vào ô màu trên atlas: `Assets/_Menu/Art/Meshes/RoomWall_{Teal,Groove,Beige,Frame}.asset`. Lỗ cửa sổ ±1.5 × y 1.5..4.5 và cửa sau ±2.0 × y 0..6 (cánh `BackDoor/Door` scale theo lỗ, cao hơn chef) có khung xám. Tường sau z=-21: cửa sổ x=-6, 6, 24, cửa sau x=18; trái x=-9: cửa sổ z=-12, -6, 3; phải x=27: cửa sổ z=-18, -6, 3. (UV lấy từ `wall_window_open.obj`: xanh (0.343,0.612), kem (0.593,0.607), rãnh (0.343,0.594), khung (0.421,0.94).) `Shell/Upper`: trần `M_Room_Ceiling` + 5 dầm gỗ `M_Room_Wood` — che bầu trời, **có đổ bóng** (nắng chỉ lọt qua cửa sổ). Ánh sáng trong nhà: mặt trời 1.3 màu ấm, ambient Trilight ấm (sky 0.78/0.75/0.70, equator 0.64/0.60/0.54, ground 0.40/0.36/0.31), `Ambience/RoomLight_Kitchen`/`RoomLight_Back` (point y 8.6, intensity 30, ấm). `Kitchen` (x -9..12): dưới cửa sổ trái là quầy + giá chén, bếp + chụp hút (nâng +1.2 để lộ nồi), bồn + tủ treo (nâng +1.2), lò, tủ lạnh dựa tường trái, đảo bếp giữa = 2 `kitchentable_A_large` trơn + `IslandProps` (1 thớt + cà chua thái, rau củ, tô, hũ, đĩa), bàn ăn góc trước. `BackDoor` (x 12..27): `Door` mở sẵn, thùng rau, bàn nghỉ.
- `Outside/Scenery`: cây/đá/bụi/nhà/mây chép từ kho Overcooked2Asset vào `Assets/_Menu/Art/External/OC2` (giữ GUID, material đổi sang URP Lit, đã gỡ script thiếu). Hàng cây sau tường bếp + hàng xa, nhà phố ở z≈-52, cây hai bên, vườn sau cửa (ghế dài, đèn lồng, cây anh đào), mây có `SlowDrift` (trôi + nhấp nhô).
- `Decor`: 3 poster do Codex vẽ (`Assets/_Menu/Art/Posters/Poster_{Burger,Chef,Veggies}.png`, material `M_Poster_*`, khung gỗ + Quad) ở tường sau x=13.7 / tường phải z=-12 / tường trái z=-9, tranh bông cải `m_city_picture_01` ở tường trái z=-1.5, (bọc trong object cha căn giữa theo bounds vì pivot gốc của mesh OC2 bị lệch) + 3 đèn thả `Pendant_*` tự ghép: dây (Cylinder, `M_Room_Cord`) + chụp là `lid_large` KayKit + bóng phát sáng (`M_Room_Bulb`, emission) + Point light ấm — trên đảo bếp, bàn ăn, bàn nghỉ; mỗi đèn có `PendantSway` (đung đưa ±2.5° quanh điểm treo ở trần, lệch pha ngẫu nhiên).
- `Ambience`: `BoilingPot` tại tâm nồi hầm của bếp (-2.2, 2.92, -19.88): nắp `lid_A` ×1.2 + `PotLidRattle` nảy lách cách, `CookSteam` = prefab gameplay `_Project/.../Feel/VFX/PFX_CookSteam.prefab` đặt như trong `Pot.prefab` (localRot 270,0,0 — phun thẳng lên; màu trắng α0.45), phóng ×1.8 và 9 hạt/s để nhìn rõ từ góc menu. `SizzlingPan` chỉ còn giọt dầu bắn (không steam). `StoveGlow` (Point light + `LightFlicker`), `BackYard_Light` ngoài cửa sau.
- `Anchors`: `CamAnchor_Menu` (7, 5.6, -3.5) nhìn chéo vào góc bếp trái-sau (-6, 2.8, -18); `CamAnchor_Lobby` (17.6, 7.8, 2.2) nhìn hàng 4 ô + cửa sau qua điểm (17.2, 4.2, -12) — cao, điểm nhìn cao hơn đầu chef nên hàng chef nằm thấp trong khung (ít sàn trống), biển tên rơi giữa panel LOBBY và LEVEL; `_nameplateScale` = 0.0072; FOV camera 52. `JoinWalkFrom` (-1, -9.5): ngoài mép phải khung hình lobby (phía bếp), đường đi tới các ô né bàn đảo (đã bỏ `Entrance_Outside/Inside`).
- `MenuCameraController` (Main Camera): `LobbyManager.EnteredLobby` → **bay theo Bezier** sang `CamAnchor_Lobby` (2.2s, nhấc `arcHeight` + lùi `arcPullBack` ở giữa đường; hướng nhìn nội suy theo điểm nhìn cách `focusDistance`, đi trước vị trí một chút), `ExitedLobby` → bay về góc menu; còn phiên lobby lúc load scene (quay về từ màn chơi) thì đứng sẵn góc lobby. Đứng yên thì trôi nhẹ (sway).
- 4 ô (`Players/Player…`) ở z=-11, x = 23.4, 19.8, 16.2, 12.6 (dàn đều cách 3.6, không chừa lối giữa nữa), scale 2.3 (= cỡ chef menu).
- Lobby **không tự mở bảng chọn level** nữa: host vào lobby mà chưa có level → `LobbyController.AutoSelectLevel` chọn theo `LastPlayedLevelData` (PlayerPrefs theo UserId, ghi khi Start ván và khi có kết quả cuối ván): level gần nhất chưa có sao → chọn lại; đã qua → level kế tiếp đã mở khoá (theo `MaxStage` profile); chưa chơi gì → level đầu tiên chưa có sao. Level tự chọn cũng được `SetMapAsync` lên backend (client join đọc từ phản hồi Join). Nhãn nút phía client: có level → "Level chosen by host", chưa có → "Host is choosing the level..." (`LobbyView.SelectLabelText`).
- Thẻ level (`LevelCard`/`LevelCard_Large` + `LevelCardView`): thẻ đang chọn = `SelectedFrame` viền cam nằm **sau** thẻ (offset ±6, first sibling), nền giữ trắng; thẻ chưa mở khoá hiện `LockedOverlay` "LOCKED" (α0.92), màu disabled của nút không trong suốt. `BindPreview` (thẻ LEVEL ở lobby) đặt lại `CrossFadeColor(white)` — trước đây thẻ giữ màu disabled đã fade từ trạng thái "NO LEVEL SELECTED" nên trông mờ cho tới khi Confirm lại.
- Nhân vật đã chọn không bị reset khi tạo/vào phòng: `LobbyNetworkManager.OnClientConnected` thêm host kèm nhân vật/tên/avatar của mình (callback này chạy trước đoạn thêm host trong StartHost); `LobbyCharacterNetworkAdapter` coi lựa chọn trên máy là chuẩn — danh sách lệch thì gửi lại `SendCharacterSelect`, không ghi đè; `LobbyCharacterVisualManager` hiện chef của mình theo `CharacterSessionData`. Khói đổi nhân vật đặt `startDelay` = 0 (prefab gốc trễ 0.1s).
- Chef ở menu không còn phản ứng click (đã bỏ nhảy xoay và collider của `MenuChefSpot`).
- `LobbyChefWalker` chạy state `Running` khi đi; `ShowCharacterAtSlot` không ép về Idle khi chef đang đi (danh sách người chơi cập nhật liên tục).
- `LobbyCharacterVisualManager` bám `LobbyManager.EnteredLobby/ExitedLobby` (đăng ký ở Awake; lần bật đầu sau khi đã vào lobby thì tự gọi lại) — trước khi vào lobby chỉ đặt chef vào ô, không chạy hiệu ứng vào cửa.
- `LobbyCharacterVisualManager` + `LobbyChefWalker`: ô mới có người → chef local (vừa vào lobby) đi từ `MenuChefSpot` về ô; người có trong danh sách đầu tiên chứa mình (`_populatingInitial`, không còn cửa sổ thời gian) đứng sẵn — client thấy host đứng sẵn ở ô 1; người vào sau đi bộ từ `_joinWalkFrom` (ngoài khung hình) về ô, không khói. Đổi nhân vật: thay model ngay, không hiệu ứng — nếu model cũ đang đi bộ thì model mới đi tiếp từ chỗ đó (người mới vào được host thêm với nhân vật 0 rồi client mới gửi lựa chọn thật, trước đây bước này làm họ hiện thẳng ở ô); danh sách cập nhật giữa lúc đi không giật model về ô; theo dõi chủ ô (`_slotOwner`, chef mình = `LocalOwnerKey`): ô đổi chủ thì cất model người cũ, người đó đi tiếp từ chỗ cũ sang ô mới (dồn ô khi có người rời); ai không còn trong danh sách → khói `PFX_Respawn_Puff` tại chỗ họ đứng. Rời phòng (`ExitedLobby`) → `ResetSlots()` xoá trạng thái ô (không khói); `HandleEnteredLobby` chỉ cho đi ô có chủ `LocalOwnerKey` (không dùng `GetLocalPlayerSlot`, vốn trả 0 khi danh sách rỗng/cũ → lần vào phòng thứ hai host bị "đi từ bàn"). Client đã kết nối không dựng ô 0 tạm khi chưa có danh sách từ host (trước đây chef mình đứng ô 0 rồi bị host chiếm, host "đi từ bàn ra"). Chef quay mặt về `_faceTarget` (= CamAnchor_Lobby).

### Vị trí 3D của nhân vật lobby (quan trọng)
- Object `Players` (4 spawn point) giờ nằm ở **gốc scene** MainMenu_Scene, scale 1 (các ô con scale 2.3) — KHÔNG còn là con của `Canvas_Lobby`. Trước đây nằm dưới canvas Overlay nên vị trí/kích thước world phụ thuộc độ phân giải cửa sổ (chỉ đúng ở 1920x1080) → cửa sổ nhỏ hơn (vd host 1058x551) bị lệch khỏi camera, mất model.
- Vì không còn nằm dưới View, `LobbyCharacterVisualManager` tự bật `Players` khi enable và tắt khi disable.

### Nhận diện người chơi trong lobby
- `LobbySlotColors` (`_Shared/Characters/Script/Data`): slot 0 xanh dương, 1 vàng, 2 đỏ, 3 xanh lá — dùng cho vòng chân nhân vật 3D (hiện cho cả 4 người). PlayerFrame không có viền màu.
- Vòng chân dùng chung `DongChiMin.Shared.FootRing` (lobby: `LobbyCharacterVisualManager.CreateOrUpdateIndicator`; gameplay: `PlayerSkin.SetIndicatorColor`): LineRenderer nằm phẳng (`LineAlignment.TransformZ`, xoay 90°) + đĩa `Fill` cùng màu mờ (Sprites/Default + MaterialPropertyBlock). Lobby: r 0.5 / dày 0.11 / đĩa α0.22 (trong ô scale 2.3); gameplay: r 0.6 / 0.13 / α0.25, nhấn (nhân vật đang điều khiển khi một người cầm nhiều nhân vật): 0.72 / 0.18 / α0.35. `PanicKitchen.Player.asmdef` đã tham chiếu `DongChiMin.Shared`.
- Bảng tên trên đầu nhân vật: `Prefabs/CharacterSelect/LobbyNameplate.prefab` (canvas World Space, `LobbyNameplate`: chỉ hiện tên, người chơi local hiện "You" màu cam, billboard theo Camera.main). `LobbyCharacterVisualManager` tạo mỗi slot một bảng và đặt làm **con của model nhân vật** (reparent khi đổi nhân vật); vị trí = đỉnh bounds renderer + `_nameplateGap` (world, cố định), fallback `_fallbackHeadHeight` nếu bounds bất thường; `_nameplateScale` là scale world của canvas. Chỉ làm được vì `Players` đã ra khỏi Canvas_Lobby (canvas World Space lồng trong canvas Overlay sẽ bị render như UI).

### Nút Start & chú thích (host)
- `Btn_Start` bị disable (sprite xám `button_gray_default_2`) khi còn người chơi chưa ready hoặc chưa chọn level. `ButtonGroup/Hint_Start` ("Waiting for all players to be ready") hiện phía trên nút khi host còn người chưa ready (`LobbyView.startHint`, `UpdateButtons(..., waitingForReady)`).

### Điều hướng bằng phím Esc
- Menu: component `EscapeCloseButton` (`_Shared/Script/BaseClass`) gắn lên nút đóng của panel → Esc sẽ `onClick.Invoke()` nút đó. Chọn nút `priority` cao nhất (popup = 10, ConfirmPanel Btn_Cancel = 20, dự phòng = 0: thoát game ở main menu, `Btn_OutLobby` ở lobby, nút Back ở Login/Register), cùng priority thì nút hiện sau cùng. Panel mới muốn hỗ trợ Esc chỉ cần gắn component này lên nút đóng.
- `Btn_OutLobby` giờ hỏi xác nhận (`ConfirmData.Ask`) trước khi rời lobby.
- Gameplay: `SettingUIController` (Gameplay/UI/Script/Pause) nghe Esc → mở menu tạm dừng (`SettingPanelRequestOpen`), bấm lại để tiếp tục; bỏ qua khi `LevelEndController.HasLevelEnded`.

### HUD & panel gameplay (Gameplay.unity)
- `Canvas_HUD`: LevelScore 340x96 (top-center), LevelTimer 380x112 (top-right), hàng nút `Setting/Button` (vàng) + `Report/Btn_Report` (xám) rộng 182x60, đặt ngay dưới timer, tổng rộng khớp timer (182+16+182).
- `SettingPanel.prefab` thu còn 640x360 (chỉ có Resume); `ReportPanel.prefab` 760x380, đã bỏ TMP title trùng. Report vẫn là prototype (`ReportButtonUI` hard-code "PLayer1", panel chưa có nội dung).

### Cheat / debug (Gameplay.unity)
- `Canvas_HUD/Cheat`: nút `Btn_Cheat` (góc trái-dưới) + `CheatPanel` (+100/+1000 Score, Spawn Order, Skip 30s, End Level). `CheatPanelUI` chỉ hiện nút khi `CheatController.IsAvailable` = host/server **và** `Debug.isDebugBuild` (Editor / Development Build); build release ẩn và bỏ qua lệnh.
- `CheatController` (NetworkBehaviour, gắn cùng object `LevelEndController`): gọi `ScoreManager.Server_AddScore`, `OrderManager.Server_SpawnOrder`, `SkipTimeClientRpc` → `LevelTimerUIController.Cheat_SkipTime` trên mọi máy (End Level = tua 100000s để luồng hết giờ → summary chạy bình thường).
- Panel cheat không gắn Esc (Esc ở gameplay đang mở menu tạm dừng).

### HUD gameplay v2 (kem sáng + viền nâu)
- Style chung: `panel_2` (kem) + `UI.Outline` nâu (3px) cho LevelScore, LevelTimer, nút Setting, OrderItem; chữ nâu `(0.36,0.22,0.11)`.
- Bố cục: trên-trái `LevelScore` (coin `deco_coin` + điểm + thanh tiến độ với 3 sao `deco_graystar` → `deco_shiningstar`), hàng dưới là `LevelOrder`; trên-phải `LevelTimer` + nút Setting dạng icon bánh răng (`settingIcon_brown.png`). Nút `Report` đã ẩn (`Canvas_HUD/Report` inactive) vì chức năng chưa hoàn thiện.
- `LevelScoreView.SetThresholds` đặt vị trí sao trên thanh theo mốc/mốc cao nhất; `LevelScoreController` đọc mốc từ `LevelSO` qua `GameplayLevelSelection.Resolve`. `LevelTimerUIController` cũng dùng `Resolve` (trước đây dùng thẳng `_levelData` của scene).
- `OrderItem.prefab`: thẻ ngang [ảnh món 88][CookGuide 60 …], thanh thời gian ở đáy; `CookGuide.prefab` ô vuông 60 với dụng cụ nấu là badge góc dưới phải.

### HUD gameplay: cảnh báo hết giờ + gợi ý phím
- `LevelTimerUIView`: chạm mốc `_urgentThreshold` (30s) → đỏ + nhịp tim + beep (`FeelEvent.TimerTick`) + rung `_pulseRoot` (`_shakeStrength`); 10s cuối beep + rung mỗi giây. `_normalColor` đặt nâu (không còn trắng).
- `Canvas_HUD/ControlHints`: panel kem viền nâu giữa-dưới, 1 dòng TMP (WASD/E/Space/Shift/F/Esc). Phím lấy từ `PlayerInputActions.inputactions`; đổi binding thì sửa text.
- `FaceCamera` (canvas World Space trên Pot/Pan/Plate/Sink/Ingredient và biển tên gameplay) chạy sau `HeldItemFollower`, để góc của vật đang cầm không ghi đè góc billboard trong cùng frame. Component tìm lại `Camera.main` khi camera cũ bị tắt hoặc bị hủy.
- `PlayerNameplate` trong prefab Player gameplay hiển thị tên từ `GameplaySessionData.Snapshot` theo OwnerClientId. Tên của người chơi cục bộ có màu cam, còn chế độ debug không có snapshot dùng tên dự phòng.

### Gameplay HUD v3: đơn dọc, Pause mới, rời game
- `Canvas_HUD/LevelOrder/Layout Group`: VerticalLayoutGroup (scale 0.8) dưới panel điểm, mép trái. `OrderItem`: vào bằng cách xòe ngang từ trái; hết hạn → nhuộm đỏ + rung ~1s rồi thu lại (`_expiredTint`).
- Slider (timer, tiến độ điểm, thẻ đơn): Image `pixelsPerUnitMultiplier = 9` vì sprite `slider_fill_2/background_2` border rất lớn → fill không còn mảnh.
- `Report/SettingPanel.prefab` (Pause): 3 nút Resume / Settings / Return to Lobby (VLG; nút cuối chỉ host thấy, client chỉ rời phòng được ở màn tổng kết). Esc: mở Pause ở `SettingUIController`; đóng bằng `EscapeCloseButton` (priority 5) trên Resume.
- `Canvas_Panel/MenuSettingPanel`: instance prefab `_Menu/Prefabs/Panel/System/SettingPanel` dùng lại nguyên panel của menu. `Btn_Settings` có `MenuPanelOpenButton` (raise event `MenuEvents/Setting`); Back có `EscapeCloseButton` priority 10.
- Rời game: Leave → `ConfirmData.Ask` → `GameSessionExit.Leave()` (Shared) → `GameplayExitBridge` (_Menu) = `LobbyManager.LeaveLobbyAsync` + `timeScale=1` + load `MainMenu_Scene`.
  - Host rời: đóng lobby + Netcode shutdown → client nhận ServerNotification "Disconnected from Host" và về menu.
  - Client rời: server (`SettingController` NetworkBehaviour) phát ClientRpc → toast "<tên> left the game" cho người còn lại; đồng thời nhả pause (tránh cả phòng kẹt pause nếu người đó đang mở Pause).

### Sửa lỗi + chỉnh HUD (v4)
- **HUD chết khi vào lại trận sau lúc rời giữa chừng**: `LevelScoreController`/`LevelOrderUIController` đăng ký event trong `OnEnable`, nhưng `ScoreManager/OrderManager.Instance` có thể chưa có (thứ tự Awake không cố định) → NRE, HUD không nhận điểm/đơn. Nay thử đăng ký ở `OnEnable` rồi `Start`. `PlayerInputHandler.OnEnable` tự tạo `inputActions` nếu Awake chưa chạy.
- **Esc nhiều lần rồi Resume chỉ mất nền**: `PopScaleEffect.Show` DOKill tween Hide làm cờ `_isHiding` kẹt true → Hide lần sau return sớm. Nay Show/OnDisable reset cờ.
- Fill thanh (timer/điểm/thẻ đơn): dùng sprite phẳng built-in `UISprite` (không viền), màu sáng (timer xanh lá, điểm vàng; thẻ đơn do `OrderItem`).
- Cheat: nút + panel dùng panel_2 kem + `Outline` nâu, chữ nâu (giống nút Setting).
- `ControlHints` chuyển vào `SettingPanel` (Pause) prefab, con của `Background`: chữ trắng nổi trên nền đen mờ, chỉ hiện khi pause (bỏ khỏi `Canvas_HUD`).

## HUD v5 (timer icon, summary đếm số, fill ẩn khi 0)

- `SliderFillAutoHide` (`_Shared/Script/BaseClass`): ẩn Fill khi Slider = min. Gắn trên slider timer, slider điểm (`LevelScore/ProgressSlider`) và `OrderItem.prefab/Slider`. Slider world-space (chop/cook) chưa gắn.
- `LevelTimerUIView`: bỏ scale/rung cả panel; thêm `_icon` (`LevelTimer/Content/Icon`, sprite `timer_icon`) lắc theo giai đoạn: bình thường (±6°, chậm) → ≤30s (±14°, nhanh, đỏ) → ≤10s (±22°, rất nhanh + phình). Hết giờ: punch scale icon. Text vẫn nhảy mỗi giây.
- `LevelSummaryUIView`: các dòng điểm và Total đếm từ 0 lên (`_countDuration`), rồi mới burst. Title lấy tên level qua `GameplayLevelSelection.Resolve`. `Btn_ReturnToMenu` đổi sprite sang `button_red_default_2`.
