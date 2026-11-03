# PLAN — Đại tu Gameplay (Overcooked theme · World · Tutorial · UI · GameFeel)

> Trạng thái: **CHỜ DUYỆT** · Soạn: 2026-11-02 · Branch đề xuất: `Upgrade-Visual` (đang đứng) hoặc tách `feat/gameplay-overhaul`.
> Chưa có thay đổi nào trong project ngoài file này.

## 0. Hiện trạng (kết quả rà soát)

| Hạng mục | Hiện tại |
|---|---|
| Level | Chỉ 1 `LevelSO` = `Tutorial.asset` (120s, 2 món: Salad, Vegetable Soup, 3 nguyên liệu Cabbage/Carrot/Tomato). Layout = `Layout_Tutorial.prefab` (15 `LevelAnchor`, 0 NetworkObject). |
| Cơ chế đã có | Thái (ChoppingBoard), nấu nồi (Stove+Pot), ghép đĩa, giao (DeliveryCounter), đĩa bẩn → Sink → đĩa sạch, thùng rác, order timeout (commit `af334795`). **Chưa có**: mixer, chảo/rán, hấp, cháy (fire), thắng/thua. |
| Kiến trúc level | `LevelSO.levelPrefab` + `LevelLoader` spawn station theo `LevelAnchor` → **đã tách layout/visual khỏi logic** ✅. Đây là điểm tựa chính của kế hoạch. |
| Asset art | Visual hiện tại: KayKit Restaurant Bits (Salad, Pot, Carrot prefab còn tham chiếu KayKit). Có sẵn `Overcooked2_SelectedAssets` (Built-in RP): Kitchen, Food_Base, Utensils, UI, VFX, Audio, Fonts, Mechanics_Fire + 4 world pack (Burger/Pizza/Sushi/Dessert) + `Docs/LEVEL_DESIGN.md` (gợi ý 30 level). Nhân vật đã dùng Overcooked rồi. |
| ⚠️ Rủi ro lớn nhất | Shader Overcooked là **Built-in RP**, project là **URP 17** → material hồng nếu không convert. |
| UI | HUD (Timer/Score/Order/Intro/Summary) đã tách View/Controller, dùng DOTween; style hiện tại generic. |
| Feedback | Còn TODO: effect giao đúng/sai (`OrderManager.cs:108/115`, `LevelOrderUIController.cs:60`), thông báo không đặt được đồ (`PlayerInputNetworkAdapter.cs:353`). |

## 1. Nguyên tắc thiết kế (để tách bạch với logic)

1. **Logic không đổi, visual thay được**: mỗi prefab station/ingredient/dish tách thành *root logic* (script + collider + NetworkObject) và child `Visual` (mesh). Đổi theme = đổi child `Visual`, **không đổi NetworkObject hash**, không đụng adapter.
2. **Theme theo World bằng data**: thêm `WorldSO` (tên, theme prefab môi trường, lighting/skybox, nhạc, danh sách `LevelSO`). `LevelSO` chỉ thêm 1–2 field (ref World, cờ `isDebug`/test) — các manager đọc `LevelSO` như cũ.
3. **Game feel = lớp Presentation chỉ lắng nghe**: asmdef mới `PanicKitchen.Presentation` (VFX/SFX/UI juice) subscribe event có sẵn + vài C# event mới bắn ra từ logic (1 dòng/điểm). Presentation chạy **local từng máy**, không NetworkBehaviour → không ảnh hưởng đồng bộ.
4. Mọi thay đổi layout đi qua tooling sẵn có (`LevelAnchorConverter`, `LevelLayoutValidator`, `NetworkPrefabRegistration`).
5. Làm theo **lát cắt dọc (vertical slice)** trước: Tutorial + World 1 chạy hoàn chỉnh rồi mới nhân rộng sang world khác.

## 2. Các phase

### Phase A — Chuẩn bị & URP (đã kiểm tra material, 2026-11-02)

**Kết quả kiểm tra 520 material trong `Overcooked2_SelectedAssets`** (commit `c258139a re-import asset + fix material` của bạn đã làm phần lớn):

| Nhóm | Trạng thái |
|---|---|
| **372/520** material đã dùng `Universal Render Pipeline/Lit` | ✅ gồm toàn bộ Food_Base, Kitchen (trừ 2), Utensils (trừ 1), Characters, 4 world pack. 282 cái có `_BaseMap`, **0 cái mất texture** (không còn kiểu chỉ có `_MainTex`). |
| 42 material URP không có texture (màu phẳng) | ⚠️ cheese_02, rice_01, prep_meat_burger_02, pepperoni_01, pancake_01… — có thể đúng thiết kế (màu phẳng) hoặc mất texture khi convert; **kiểm bằng mắt khi dựng preview**. |
| **125 material VFX** (shader Overcooked tuỳ biến / built-in particle) | ❌ chưa convert, sẽ hồng. 3 shader tìm thấy (`hardparticlealphablended`, `sh_pfx_illumination_01`, `sh_pfx_fakeillumination_01`) là shader Built-in; |
| 20 material UI (warp wipe, Map_Star…), 2 Kitchen (`mat_sk_passglow_01`, `mat_city_orning_glow_01` – shader gốc đã bị strip), 1 Utensils (`BurgerPattyCooking`) | ❌ chưa convert |

→ **Không cần convert hàng loạt.** Việc còn lại nhỏ hơn dự kiến:
- A1. Tạo branch (nếu bạn muốn).
- A2. Dựng scene `Sandbox_Preview` (ngoài Gameplay) xếp thử: station, nguyên liệu raw/chopped, plated, Pot/Plate, Utensils → kiểm 42 material phẳng + 3 material non-URP của Kitchen/Utensils và sửa tay.
- A3. VFX: **không convert 125 material**. Chỉ chọn các particle thật sự dùng (chop, steam, fire, throw, confetti ~10–15 cái) và làm lại bằng `URP/Particles/Unlit` (additive/alpha) tái dùng texture gốc; phần còn lại bỏ qua.
- A4. Material `BurgerPattyCooking` (đổi màu thịt khi chín): chuyển sang URP/Lit và đổi màu bằng `MaterialPropertyBlock` từ code.
- **Done khi**: Preview không có pixel hồng với mọi asset định dùng ở Phase D/E.

### Phase B — Đổi level hiện tại thành Mechanic Test
- B1. Đổi tên `Tutorial.asset` → `Level_MechanicTest` (ID `mechanic_test`), layout `Layout_Tutorial` → `Layout_MechanicTest`. Thêm cờ `isDebug` vào `LevelSO`; `LevelListController` (_Menu) ẩn level debug trừ khi bật Developer mode.
- B2. Mở rộng sandbox: thời gian dài/vô hạn, mọi nguyên liệu + món (cả món mới ở Phase D), spawn đủ station — mục đích test mechanic, không cần đẹp.
- **Done khi**: vào được sandbox qua dev flag, level list người chơi không thấy nó.

### Phase C — Data-driven theme (xương sống tách bạch)
- C1. `WorldSO` + gắn vào `LevelSO`; menu Level Select nhóm theo World (sửa nhẹ `LevelListView/Controller`).
- C2. Tách `Visual` child cho các station/holdable hiện có (ChoppingBoard, CounterTop, Stove, Sink, PlateStation, DeliveryCounter, TrashCan, IngredientCrate, Pot, Plate, Ingredient). Tạo **prefab variant theo world** nếu cần skin khác (VD countertop wood vs neon).
- C3. `WorldEnvironment` prefab mỗi world (sàn, tường, trang trí, ánh sáng) do `LevelLoader` instantiate cùng layout (client cũng cần → xem rủi ro §4: hiện layout chỉ có trên server, môi trường thuần visual phải chạy ở **mọi máy** — cần mở rộng `LevelLoader` hoặc dùng loader local riêng).
- **Done khi**: đổi theme 1 station chỉ bằng thay child, validator xanh.

### Phase D — Nguyên liệu & món ăn theo Overcooked
- D1. Map nguyên liệu (Food_Base): Lettuce, Tomato, Cucumber, Mushroom, Carrot, Bun, Cheese, Meat/Chicken, Dough, Pepperoni, Pasta, Rice, Fish, Seaweed…; mỗi cái cần prefab theo state (raw / chopped / cooked / burnt) → cập nhật `IngredientSO` (+ icon từ `gui/icons/ingredients`).
- D2. Network prefab: nguyên liệu mới = prefab con của `Root_Ingredient`, đăng ký qua `NetworkPrefabRegistration`; thay `Cabbage/Carrot/Tomato` bằng bản Overcooked (giữ ID cũ nếu có thể để không vỡ SO).
- D3. Món ăn: `DishSO` mới cho World 1 (Salad các biến thể, Burger, …) dùng prefab plated Overcooked + icon `gui/icons/recipes`; `Dish` visual dùng stage plated có sẵn thay vì bật/tắt child rời.
- D4. Pot/Plate/Station visual Overcooked (Utensils, Kitchen). Bỏ KayKit khỏi mọi prefab đang dùng → có thể xoá thư mục `Asset/KayKit_*` cuối cùng.
- D3b. **Plating visual theo bộ nguyên liệu** — xem §2.1 bên dưới (đề xuất xếp lớp).
- **Done khi**: Salad + Burger làm/giao được end-to-end với asset Overcooked, không còn KayKit.

## 2.1 Đề xuất: Plating "xếp lớp" theo asset Overcooked

**Phát hiện từ asset**: Overcooked **không** xếp từng lớp tự do. Mỗi bước là một **prefab plated dựng sẵn cho đúng bộ nguyên liệu** (`01_World_Burger/prefabs/plated/`): `Plated_Bun_Cheese`, `Plated_Bun_Lettuce`, `Plated_Bun_Meat_Lettuce`, `Plated_Bun_Meat_Tomato`, `Plated_Meat_Cheese_Lettuce`, `Plated_Meat_Tomato_Lettuce`, `Plated_CheeseBurger`, `Plated_LettuceTomatoBurger`, `Plated_PlaneBurger`, `Plated_Lettuce_Tomato`, `Plated_Tortilla_Chicken`… Tên chỉ có thứ tự cố định theo prefab; trong game gốc việc ghép là **theo tập hợp (không quan trọng thứ tự bỏ vào)** và hệ thống chọn đúng prefab cho tập đó (+ `Composite*.prefab` ở Food_Base cho trường hợp tổng hợp).

→ Nghĩa là **matcher hiện tại (không phụ thuộc thứ tự) là đúng với Overcooked**; cái cần thêm chỉ là lớp *chọn visual*. Hiện `Plate` chỉ hiện `DishPrefab` khi đã khớp **trọn một recipe** (`PlateNetworkAdapter.UpdateDishVisualLocally` → `GetFirstMatchRecipe`) và `Dish` chỉ bật/tắt child theo từng nguyên liệu – không đủ cho các bước trung gian của Overcooked (Bun+Meat chưa thành món vẫn phải có hình).

**Thiết kế đề xuất (không đụng NetworkList/dispatch):**
1. `PlatedVisualSetSO` (data, assembly `PanicKitchen.Item`): danh sách `PlatedStage { List<IngredientRequirement> set; GameObject platedPrefab; }` cho mỗi world/pack. Mỗi `set` là tập (ingredient + state) **không có thứ tự** → so khớp bằng so sánh multiset.
2. `PlatedVisualResolver.Resolve(currentIngredients)` (static, pure — dễ unit test): chọn stage **khớp chính xác**; nếu không có → stage **lớn nhất là tập con** của tay hiện tại (best-fit); nếu không → chỉ đĩa trống + icon `IngredientCarrierUI` như cũ.
3. `PlateNetworkAdapter.UpdateDishVisualLocally`: thay `GetFirstMatchRecipe` + `Dish.RefreshVisual` bằng gọi `PlatedVisualResolver` rồi swap prefab local qua `LocalItemSpawner` (đã là visual local, không network) → **chỉ sửa 1 hàm visual**, `MatchingRecipe`/giao hàng/điểm giữ nguyên. Pot dùng cùng resolver (Utensils: mixer/pot cosmetics).
4. **Hợp lệ hoá recipe vs visual**: `DishSO.requiredIngredients` vẫn là nguồn chân lý logic. Editor validator mới `PlatedStageValidator`: với mỗi `DishSO` phải tồn tại stage khớp trọn (món hoàn chỉnh) và mọi tập con "đường đi hợp lệ" (VD Bun → Bun+Meat → Bun+Meat+Lettuce) có stage hoặc được best-fit; báo thiếu để bạn gán prefab.
5. Burger 1–3 lớp (plain / cheese / lettuce+tomato / cheese+lettuce) đủ phủ bằng ~10 stage từ `plated/` có sẵn → **World 1 không cần sửa matcher**.
6. Phương án thay thế (nếu sau này muốn thứ tự thật): thêm `ordered: bool` vào `DishSO` + so khớp tuần tự; **không đề xuất** vì Overcooked gốc không có và phải đổi `PlateNetworkAdapter`, `DishSO`, `PotDishDetector`.

Tác động mã: +3 file mới (`PlatedVisualSetSO`, `PlatedVisualResolver`, validator), sửa ~30 dòng ở `PlateNetworkAdapter` (+ `PotNetworkAdapter` tương tự). Việc tốn công nhất là **gán ~40–60 prefab plated** vào SO (có thể sinh tự động từ tên prefab bằng Editor tool rồi chỉnh tay).

### Phase E — Dựng World & Level
Đề xuất lát cắt: **Tutorial mới + World 1 (Burger/Salad) 4–5 level**; World 2–4 là phase sau cùng một khung.

| Level | Layout | Nội dung |
|---|---|---|
| Tutorial (dựng lại) | Đảo giữa, nhỏ | Chia bước có hướng dẫn: ① di chuyển ② lấy nguyên liệu & cầm/thả ③ thái ④ ghép đĩa ⑤ giao ⑥ rửa đĩa ⑦ nấu (nồi). Mũi tên/prompt UI theo bước, mỗi bước đạt mới mở bước kế. Order tự sinh có kiểm soát. |
| W1-1 | Đảo giữa | Salad, không nấu |
| W1-2 | Đảo giữa | Burger + bếp + sink |
| W1-3 | Chữ L | 2 món, dispenser thứ 2 |
| W1-4 | Chữ L | + thùng rác, đường dài |
| W1-5 | Chữ U | 3 món, phối hợp 2 người |

(Theo `Overcooked2_SelectedAssets/Docs/LEVEL_DESIGN.md`.) Mỗi level = 1 `LevelSO` + 1 layout prefab convert bằng tool + validator.
- Tutorial cần module mới tách riêng `TutorialDirector` (đọc state qua event, **không sửa** adapter): chỉ quan sát "player đã nhặt / thái / giao…".
- **Done khi**: chơi hết Tutorial → W1-1…W1-5 với 2 người qua Relay không lỗi.

### Phase F — Cải thiện UI
- F1. Re-skin HUD theo UI Overcooked (sprite, font từ `00_Shared/UI` + `Fonts`): timer, score + sao, order ticket (icon món + thanh thời gian + shake khi sắp hết), summary (sao animation).
- F2. Floating text/icon: điểm cộng khi giao, "Wrong order", "Cần đĩa" (`NeedsPlateFloatingUI`), progress bar thái/rửa/nấu đồng bộ style.
- F3. Intro/Ready & countdown "3-2-1-GO", Pause menu.
- F4. Tutorial prompt UI (cho Phase E).
- Giữ View/Controller pattern; TMP vs UnityEngine.UI: asset gốc dùng UI cũ → chuyển sprite sang TMP của project.

### Phase G — Game Feel & Effect (module `PanicKitchen.Presentation`)
| Nhóm | Hạng mục |
|---|---|
| Station | Chop: particle vụn + SFX + rung nhẹ board; Pot: hơi nước/bong bóng, cảnh báo sắp cháy; Sink: bọt nước; Stove: lửa/khói (dùng `_fireVisual` + `PFX_Fire_Station`) |
| Item | Pop-in khi spawn, squash khi đặt xuống, `PFX_throw_01`/bụi khi chạy |
| Order | Hiệu ứng đúng (confetti, +điểm bay), sai (đỏ + rung + buzzer) — hoàn thành các TODO, order sắp hết hạn nhấp nháy, timeout shake |
| Player | Dust khi chạy, anim carry/interact đã có → thêm footstep SFX, camera follow mượt/zoom nhẹ |
| Highlight | Cải thiện outline station đang chọn (đã có highlight) |
| Audio | `AudioManager` (có sẵn ở Bootstrap) gắn SFX/nhạc theo world từ `00_Shared/Audio`; mixer group |
| Level | Hết giờ "Time's up", camera pan, summary |
- Cách tích hợp: thêm event C# (`OnItemChopped`, `OnOrderDelivered(correct)`, `OnCookStateChanged`, …) tại điểm hiện có; Presentation subscribe. Thay đổi trong logic ≈ 10–15 dòng tổng.

### Phase H — Hoàn thiện & tài liệu
- H1. Dọn: xoá KayKit, dead code đã liệt kê Docs/03 §6 (tuỳ chọn), asset không dùng.
- H2. Playtest multiplayer (Host + Client), kiểm tra profiler/build size (Overcooked 5.500 file — chỉ giữ cái dùng khi build).
- H3. Cập nhật `Docs/03`, `Docs/05` + README.

## 3. Cần bạn quyết định trước khi làm

1. **Phạm vi lần này**: Phase A→G cho *Tutorial + World 1* (đề xuất) hay làm đủ 4 world ngay? Các world sau (Pizza cần mixer/nướng, Sushi cần rice/steamer, Dessert cần mixer/lò) **đòi cơ chế mới** → nên tách đợt.
2. **Plating xếp lớp**: duyệt §2.1 (matcher giữ không thứ tự + `PlatedVisualSetSO`/`Resolver` chọn prefab plated theo bộ nguyên liệu)?
3. **Cơ chế mới**: thêm *fire hazard* (có sẵn asset `Mechanics_Fire`) trong đợt này không? Đề xuất: **không**, để sau.
4. ~~Hướng URP~~ — **đã chốt**: material gameplay đã ở `URP/Lit`; chỉ còn VFX/UI/3 material lẻ (xem Phase A).
5. **Môi trường world** (sàn/tường/trang trí) phải hiện cho client: chấp nhận mở rộng `LevelLoader` để mọi máy instantiate phần visual (đề xuất) — hiện chỉ server load layout.
6. **Level Select**: hiện ẩn/hiện level debug bằng cờ dev (đề xuất) hay xoá khỏi build hẳn?
7. Branch: tiếp tục trên `Upgrade-Visual` hay tách `feat/gameplay-overhaul`?

## 4. Rủi ro

| Rủi ro | Giảm thiểu |
|---|---|
| Material hồng / lệch visual do Built-in→URP | Phase A đầu tiên, preview scene riêng |
| Đổi nguyên liệu vỡ NetworkPrefab hash / SO reference | Giữ prefab root, chỉ thay child; đăng ký qua tool; chạy validator |
| Layout visual chỉ ở server (client không thấy môi trường) | Phase C3 – loader local cho phần visual |
| Mesh Overcooked pivot/scale khác KayKit → lệch anchor/collider | Chuẩn hoá bằng wrapper `Visual`, chỉnh collider trên root |
| Dung lượng build do asset Overcooked | Chỉ tham chiếu asset dùng, bỏ phần không dùng khỏi build |
| Pause/timeScale ảnh hưởng particle/UI tween | Dùng unscaled time cho UI; particle theo gameplay dừng khi pause |

## 5. Thứ tự thực hiện đề xuất & ước lượng thô

A (URP) → B (MechanicTest) → C (theme infra) → D (food/dish) → G-lite (feedback đúng/sai) → E (Tutorial + W1) → F (UI) → G (còn lại) → H.
Mỗi phase kết thúc: compile sạch, `read_console` không error, chơi thử Host+Client, 1 commit (`feat:` / `update:`).

## 6. Thông tin tôi sẽ cần/kiểm tra khi bắt tay làm
- Unity Editor đang mở project (MCP) — hiện editor đang mở `Bootstrap_Scene`.
- Không tự chuyển/ghi `Gameplay.unity` cho tới khi bạn duyệt.

---

## 7. Tiến độ (cập nhật 2026-11-02)

Đã duyệt toàn bộ đề xuất (phạm vi Tutorial + World 1, plating §2.1, không fire, mở rộng `LevelLoader` cho môi trường, cờ debug, tiếp tục trên `Upgrade-Visual`).

- [x] **Phase A** — Scene `Assets/_Project/Scenes/Sandbox_Preview.unity` (lưới Kitchen/Ingredients/Plated/Utensils, ~114 prefab): mesh gameplay render đúng, không hồng. Đã chuyển 36 material VFX/glow/legacy particle sang `URP/Particles/Unlit` (alpha/additive giữ blend gốc). Còn lại: `BurgerPattyCooking` dùng shader `Custom/TransitionTexture` (chạy được, chưa cần vì raw/cooked là prefab riêng); các particle prefab (steam, glow) sẽ chỉnh khi làm Phase G; 42 material "màu phẳng" trông ổn trong preview.
- [x] **Phase B1** — `Tutorial.asset` → `Level_MechanicTest.asset` (ID `mechanic_test`, 600s, `isDebug = true`); `Layout_Tutorial` → `Layout_MechanicTest` (GUID giữ nguyên nên scene/DB/`Level_1` không vỡ). `LevelSO.isDebug` mới; `LevelListController` ẩn level debug ngoài Editor/Development Build. Compile sạch (chỉ warning cũ).
- [ ] B2 — mở rộng sandbox với nguyên liệu/món mới (chờ Phase D).
- [ ] Phase C, D, E, F, G, H.
- ⚠️ `Resources/Levels/Level_1.asset` hiện vẫn dùng chung layout MechanicTest → sẽ thay bằng Tutorial mới ở Phase E.

### Cập nhật Phase C+D (2026-11-02, lần 2)

**Đã làm**
- `WorldSO` (`F3_ItemData/SO/WorldSO.cs`): theme world (environmentPrefab, music, `platedVisualSet`, danh sách level). `LevelSO.world` mới.
- `PlatedVisualSetSO` + `PlatedVisualResolver` (`F3_ItemData/SO/PlatedVisualSetSO.cs`): chọn prefab plated theo **tập** nguyên liệu (exact → tập con lớn nhất → null). Đã test resolver (bun+meat → Burger_Plain; +lettuce → Bun_Meat_Lettuce; +cheese → Burger_CheeseLettuce; thứ tự bỏ vào không ảnh hưởng).
- `PlateNetworkAdapter`: nếu `LevelSO.world.platedVisualSet != null` → `UpdatePlatedStageVisual()` (visual local, không network); nếu null → đường cũ `Dish.RefreshVisual` giữ nguyên. `DishManager` prewarm các stage prefab.
- Tool **`PanicKitchen/World 1/Build Content`** (`NetworkGameplay/Editor/World1ContentBuilder.cs`, idempotent): sinh 5 `IngredientSO` (Lettuce, Cucumber, Bun, Meat, Cheese) + 9 prefab network (raw/chopped, clone từ `Tomato.prefab`, `_itemState` đúng) + 5 crate variant `IngredientCrate_*` + 24 wrapper plated (`Data/Dish/Plated/`) + `PlatedVisualSet_Burger` + 5 `DishSO` (`Dish_*`) + `World_Burger`. Tất cả prefab network đã đăng ký `DefaultNetworkPrefabs` (39 prefab, 0 hash trùng).
- `Level_MechanicTest`: gắn `World_Burger`, 5 recipe mới, `Layout_MechanicTest` thêm 5 anchor crate mới (20 anchor, validator OK).
- Phát hiện: Tomato/Cabbage/Plate/Pot/Stations **đã dùng visual Overcooked** (`__AssetPackVisual`) → C2 không cần refactor thêm; quy ước `__AssetPackVisual` giữ làm chuẩn.

**Còn lại / lưu ý**
- Chưa chơi thử thật (Host+Client) — cần chạy Gameplay trong Editor.
- `Cucumber` đang dùng icon `Wildcard_Icon` (pack không có icon cucumber) — cần icon riêng.
- `mat_prep_meat_burger_02` mất texture (hiện xanh nhạt): đã tránh bằng `m_ingredients_meat_burger_01`; vài material "màu phẳng" khác nên kiểm khi dùng.
- Floor trong `Layout_MechanicTest` mất mesh (`Floor` MeshFilter null) → sàn hiện đến từ scene; sẽ thay bằng `environmentPrefab` ở Phase E/C3.
- Dọn ở Phase H: KayKit còn ở `Carrot(_Chopped)`, `Salad.prefab`, child `pot_A` (inactive) của Pot; `Level_1` còn dùng recipe cũ (Cabbage/Carrot).

### Cập nhật Phase E (2026-11-02, lần 3)

**Đã làm**
- `LevelLoader`: instantiate `WorldSO.environmentPrefab` **cục bộ ở mọi máy** (host + client) lúc `OnNetworkSpawn`, move vào scene Gameplay, destroy lúc despawn (visual only, không NetworkObject). Đã kiểm tra trong Play: env spawn đúng (`Env_World_Burger`, 143 renderer).
- Tool **`PanicKitchen/World 1/Build Levels`** (`NetworkGameplay/Editor/World1LevelBuilder.cs`, idempotent): sinh layout từ **lưới ký tự** (ký hiệu trong header file; tâm map = gốc toạ độ để player spawn), `Env_World_Burger.prefab` (sàn `floor_tiled_blue_01`), 6 `LevelSO`, gắn `WorldSO.levels`, ghi lại `LevelDatabase` chương "WORLD 1  BURGER BISTRO" (6 level + `Level_MechanicTest` debug). Muốn sửa map → đổi chuỗi lưới trong file rồi chạy lại.
- Level: `Level_Tutorial` (salad + burger, 1 order, 300s) · `Level_1` (= W1-1, tái dùng asset `Resources/Levels/Level_1` để giữ GUID/lobby mặc định "Level 1") · `Level_W1_2…5`. Độ khó: số món 2→5, order đồng thời 2→4, bố cục vòng có đảo giữa (W1-3/4/5), crate xa bếp. Validator layout: 7 layout OK.
- `LevelSO.isTutorial` + **`TutorialDirector`** (`F1_Gameplay/Gameplay/Tutorial/`, assembly `PanicKitchen.Gameplay`; đã gắn vào group System của `Gameplay.unity`): 7 bước (di chuyển → nhặt → thái → ghép đĩa → giao → rửa đĩa → nấu), chỉ POLL trạng thái đã sync (item đang cầm, state nguyên liệu, `ScoreManager`, `PlateNetworkAdapter.IsDirty`, `PotNetworkAdapter.IsAllIngredientsCooked`) — không sửa logic gameplay; UI prompt tạo runtime (TMP). Tự tắt khi level không phải tutorial.
- **Smoke test trong Play** (Host trong Editor): 31 NetworkObject station spawn, không lỗi; thêm Bun + Cheese_Chopped vào đĩa → `Plated_Bun_Cheese` hiện đúng (plating resolver hoạt động end-to-end).

**Chưa kiểm / lưu ý**
- Chưa chạy qua flow thật Bootstrap → Menu → Lobby → Gameplay với 2 người (cần backend Docker + Relay); `TutorialDirector` mới chỉ kiểm tự-tắt, chưa kiểm từng bước khi chơi.
- Level Select hiển thị "LEVEL {unlockOrder}" nên Tutorial và Level 1 cùng nhãn "LEVEL 1" → sửa ở Phase F (UI).
- Thumbnail 6 level đang dùng chung ảnh cũ. Layout chưa có tường/trang trí (chỉ sàn); Delivery counter hiển thị lùi ra sau hàng quầy (do mesh offset).
- Số hạng mục mở khoá: `unlockOrder` Tutorial=1, W1-1=1, W1-2=2 … W1-5=5 (khớp `MaxStage` từ backend).

### Cập nhật Phase F (2026-11-02, lần 4)

**Đã làm (UI, theo asset `Overcooked2_SelectedAssets/00_Shared/UI` + font)**
- Font: `Assets/Resources/UI/OC_Header SDF` + `OC_Body SDF` (TMP dynamic từ `Header_Font.otf` / `Body_Font.ttf`, preload ASCII).
- HUD scene `Gameplay.unity`: Timer (`timer_banner_bg`, slider khớp dải trắng, fill xanh→đỏ khi gấp), Score (`coin_banner_bg` + `coin_icon`, nhảy số khi tăng), Order ticket (`OrderItem.prefab`: giấy `Top_Recipe_Background`, fill đổi màu xanh→vàng→đỏ), `CookGuide.prefab` trong suốt.
- `LevelIntro.prefab`: panel `t_ui_dialog_large_01_d`, nút `t_ui_main_menu_button_02_d`, font OC; **`LevelIntroInfoBinder`** (mới) điền title (`World • Level`) + mô tả món từ `LevelSO` thay cho text cứng "Burger / Combien…".
- Summary: panel + 3 sao `ScoreSummary_Star` + nút theo asset OC, **bố cục dọn lại** (trước đó text/sao/nút nằm lệch nhau).
- Code mới: `HudFeedback` (static, tự tạo canvas overlay: chữ bay, rung, flash — không sửa scene), `OrderItem` (pop-in, đổi màu fill, nhịp tim khi sắp hết hạn, animation rời đi giao đúng / hết hạn), `LevelOrderUIController` (hoàn thành TODO effect: +điểm bay, flash vàng khi đúng; "Wrong order!" + rung + flash đỏ khi sai; flash đỏ khi hết hạn), `LevelScoreView` (punch khi điểm tăng).
- Icon **Cucumber** tự render từ prefab OC (`Data/Ingredient/Icon/Cucumber_Icon.png`), builder không ghi đè nữa.
- Kiểm bằng Play (Host trong Editor): HUD, intro, summary, chữ bay và flash đều hiển thị đúng; không lỗi console.

**Chưa làm / lưu ý**
- Nút `Settings` / `Report` trên HUD vẫn là nút Unity mặc định (Report đang là placeholder); panel Setting/Pause chưa re-skin.
- Intro có một ô trắng (PlayerReadyItem) chưa có avatar/skin.
- Countdown 3-2-1 dùng animation sẵn có (đã đổi font/màu); chưa thêm "GO!".
- Level Select (menu) chưa re-skin (thuộc `_Menu`, ngoài phạm vi gameplay UI).
- Ghi chú sửa: Level Select **đã** phân biệt nhãn qua `levelName` ("Tutorial", "Level 1"…), mục "cùng nhãn LEVEL 1" ở Phase E là nhầm.

### Cập nhật Phase G (2026-11-03, lần 5)

**Kiến trúc (tách khỏi logic)**
- Assembly mới **`PanicKitchen.Feel`** (`F1_Gameplay/Feel/`, không phụ thuộc gì): `GameFeelEvents.Raise(FeelEvent, pos, sourceId)` (cầu nối một chiều logic → presentation), `GameFeelConfigSO`, `SfxVolumeProvider`. Logic chỉ thêm **1 dòng Raise** tại điểm đã có: `IngredientNetworkAdapter` (thái bắt đầu/dừng, nhặt/đặt), `SinkNetworkAdapter` (rửa bắt đầu/dừng, rửa xong đĩa), `PotNetworkAdapter` (nấu bắt đầu/dừng, nấu xong), `StoveStationNetworkAdapter` (lửa), `PlateNetworkAdapter` (nhặt/đặt), `LevelTimerUIView` (bíp 10s cuối), `LevelIntroUIView` (đếm ngược/GO), `LevelSummaryUIView` (sao). `AudioManager` gán `SfxVolumeProvider` để SFX gameplay theo thanh SFX người chơi.
- **`GameFeelDirector`** (`Gameplay/Feel/`, assembly `PanicKitchen.Gameplay`): tự tạo khi vào scene `Gameplay` (không sửa scene), chạy cục bộ từng máy; lắng nghe hub + `OrderManager` (đơn mới/đúng/sai/hết hạn); pool 12 AudioSource; cue lặp (thái, rửa, sizzle nồi) ghép Start/Stop theo `sourceId` + giới hạn an toàn; bước chân + bụi chạy theo vị trí player; rung camera nhẹ khi sai/hết hạn đơn.
- Tool **`PanicKitchen/Game Feel/Build Config`** sinh `Assets/Resources/GameFeelConfig.asset` (17 cue + bước chân) từ asset Overcooked (SFX: KnifeChop, Washing1, WashedPlate, PanSizzle, ServiceBell, LevelGo, RoundResults_Star…; VFX: PFX_chop_01, PFX_Delivery, PFX_Cursing, PFX_Respawn_Puff, PFX_RunningPuff). Chỉnh bảng cue trong file rồi chạy lại.

**Đã kiểm trong Play (Host trong Editor)**: director tự tạo; đổi `_isChopping` thật của một nguyên liệu → director bắt cue lặp; 5 VFX prefab render đúng (không hồng); không lỗi console.

**Chưa làm / lưu ý**
- 2 file `.wav` `Item_PickUp_*`/`Item_PutDown_*` của pack **không import được** (Unity báo DefaultAsset) → dùng tạm `AddIngredient_01..05`. Cần re-export wav nếu muốn đúng âm gốc.
- Chưa có: âm/hiệu ứng thùng rác (`TrashCanNetworkAdapter` chỉ chạy server, cần thêm đồng bộ client), bong bóng rửa, squash/pop khi đặt đồ, nhạc nền theo world (pack không có nhạc phù hợp), âm thanh/VFX khi cháy nồi.
- SFX chưa nghe thử bằng tai (chỉ xác nhận cue được kích hoạt); cần chỉnh volume/khoảng lặp theo cảm giác thật.

### Cập nhật sau Phase G (2026-11-03)
- **Camera**: `GameplayCameraRig` (`Gameplay/Feel/`) — rig cha của Main Camera trong `Gameplay.unity` (`CameraRig`, nằm trong group Environment). Góc cao hơn (pos `(0,15.5,-9.2)`, pitch 58°, FOV 45 — trước là `(0,10,-10)`, 45°, FOV 60), **idle** bằng Perlin noise (trôi vị trí ≤0.35, nghiêng ≤0.5°, tốc độ 0.22, dùng unscaled time nên vẫn "sống" khi pause) + hơi bám trọng tâm người chơi (12%, tối đa 1.6). Rung camera của `GameFeelDirector` chạy trên camera con nên không đụng rig. Tham số chỉnh ngay trên component.
- **Sửa lỗi giao hàng "wrong order"**: `PlateNetworkAdapter.GetFirstMatchRecipe` ưu tiên khớp đúng+đủ (`IsContainAll`) trước, rồi mới `IsContainAny`; `OrderManager.HandlePlateDelivered` dự phòng tìm đơn khớp trọn đĩa. Nguyên nhân: công thức lồng nhau (Salad LT ⊂ Garden Salad, Plain ⊂ Cheese ⊂ Cheese Lettuce Burger).
- **Collider thừa** trên visual của Lettuce/Cucumber (đẩy người chơi khi cầm) đã xoá; builder xoá collider con từ nay.
- **Icon** Tomato/Cabbage/Carrot đổi từ hình tròn giữ chỗ sang icon Overcooked.
- **Counter**: `CounterTop.prefab` gốc có `_isSpawn = true` nên **mọi** bàn đều sinh đĩa lúc vào level → đã đặt `false` cho prefab gốc; `CounterTop_isSpawn_HoldPoint` override `true` (layout MechanicTest vẫn giữ các bàn có đĩa). Đĩa chỉ đến từ PlateStation trong level mới.
- **Sàn** `Env_World_Burger` nâng 2 cm để hết z-fighting với `Plane` của scene (trước đó hiện các mảng xám).
- **Camera (chỉnh lần 2)**: giảm idle cho đỡ chóng mặt — lệch vị trí ≤ `(0.12, 0.06, 0.08)`, nghiêng ≤ `(0.12°, 0.18°, 0.08°)`, tốc độ 0.15, bám người chơi 8%. Idle và bám theo dùng `Time.deltaTime` (pha tích luỹ) nên **đứng yên khi pause** (`timeScale = 0`) và resume không bị nhảy. Giá trị cũng đã ghi vào component trong `Gameplay.unity`.
