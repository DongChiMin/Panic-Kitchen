# PLAN — Đổi theme sang KayKit Restaurant Bits (Chương 1: thay chủ đề, món ăn, công thức)

> Trạng thái: **ĐÃ THỰC HIỆN** (Phase 0–7, 2026-11-03) trên branch `feat/kaykit-theme`. Chưa playtest 2 người qua Relay.
> Liên quan: [PLAN-gameplay-overhaul.md](PLAN-gameplay-overhaul.md) (Phase C/D/E/F đã làm với asset Overcooked 2 — kế hoạch này **thay lớp visual + data** của các phase đó, không đụng logic).

## 0. Mục tiêu & phạm vi

**Mục tiêu**: bỏ phụ thuộc asset bản quyền Overcooked 2 ở phần **môi trường, station, đồ vật, nguyên liệu, món ăn**; thay bằng KayKit Restaurant Bits (CC0, `Assets/Asset/KayKit_Restaurant_Bits_1.0_FREE`). Đồng thời **đổi chủ đề Chương 1** (World 1 hiện là "Burger Bistro") + bộ nguyên liệu/món/công thức.

**Vẫn dùng Overcooked 2 (tạm, vì KayKit không có)**: nhân vật (15 skin `Chef_*_Visual` + `AC_Overcooked_Chef`), animation, thùng rác, UI sprite/font, audio, VFX, fire mechanic. Đánh dấu rõ là *nợ bản quyền* → xem §9.

**Ngoài phạm vi**: logic gameplay/network (adapter, NetworkList, dispatch), World 2–4, cơ chế mới (chảo/rán, fire).

## 1. Hiện trạng (đã kiểm tra trong code/data)

| Hạng mục | Hiện tại |
|---|---|
| Cấu trúc visual | 23 prefab (13 ingredient, Plate, Pot, 7 station) đều có child **`__AssetPackVisual`** chứa mesh Overcooked → **đổi theme = thay child này**, root (NetworkObject/script/collider) giữ nguyên ✅ |
| World | `World_Burger` (`WorldSO`): env `Env_World_Burger` (chỉ sàn `floor_tiled_blue_01`), `PlatedVisualSet_Burger` (~24 stage), 6 level |
| Level | `Level_Tutorial`, `Level_W1_1…W1_5` (+ `Level_1` ở `Resources/Levels` dùng chung GUID W1-1), `Level_MechanicTest` (debug). Layout sinh từ **lưới ký tự** bằng `World1LevelBuilder` (cell = 1.55) |
| Nguyên liệu (8) | Bun, Cabbage, Carrot, Cheese, Cucumber, Lettuce, Meat, Tomato (Cabbage/Carrot = di sản KayKit+OC lẫn lộn; Cucumber dùng icon tạm) |
| Món (7 `DishSO`) | Plain/Cheese/Cheese-Lettuce Burger, Salad LT, Garden Salad (LTC), `Salad`, `Vegetable Soup` (2 cái sau là đời đầu) |
| Công cụ sẵn | `PanicKitchen/World 1/Build Content` + `Build Levels` (idempotent), `NetworkPrefabRegistration`, `LevelLayoutValidator` — **tái dùng, không viết lại** |
| Material | KayKit: 1 texture atlas `restaurantbits_texture.png`, FBX import `materialImportMode=2` → cần xác nhận shader URP |

## 2. Kết quả đối chiếu KayKit ↔ nhu cầu game

| Nhu cầu | Model KayKit | Ghi chú |
|---|---|---|
| CounterTop | `kitchencounter_straight_A/B`, `kitchentable_A/B` | |
| ChoppingBoard | `kitchencounter_straight_A_decorated` hoặc counter + `cuttingboard` + `knife` | |
| StoveStation | `stove_single_countertop`, `stove_multi_countertop` | lửa dùng VFX OC hiện có (`_fireVisual`) |
| SinkStation | `kitchencounter_sink` | |
| PlateStation (chồng đĩa) | `dishrack_plates`, `plate`, `plate_dirty` (có mesh bẩn thật) | |
| DeliveryCounter | `kitchentable_B_large` + `menu` + (tường) `wall_orderwindow` | |
| IngredientCrate | `crate_lettuce/tomatoes/carrots/onions/potatoes/steak/cheese/buns` (+`crate_ham`) | đủ 8 loại |
| Pot / Plate | `pot_A`, `pot_A_stew`, `pot_large`, `plate`, `lid_*` | |
| Sàn / tường / cửa / cột | `floor_kitchen`, `wall`, `wall_window_*`, `wall_doorway`, `wall_orderwindow`, `door_*`, `pillar_*` | thay env |
| Trang trí | tủ lạnh, lò nướng, hood, giá, lọ, `ketchup`, `mustard`, `papertowel`, `towelrail`, bàn ghế | |
| **TrashCan** | ❌ không có | giữ visual OC (tạm) |
| **Nhân vật / animation** | ❌ | giữ OC |
| Icon UI (nguyên liệu/món) | ❌ chỉ có model | **sinh icon từ model** bằng Editor tool (render ra PNG) |
| Món "plated" ghép sẵn | chỉ `food_burger`, `food_vegetableburger`, `food_stew`, `food_dinner` | các stage trung gian trên đĩa phải **tự ghép** (plate + mesh nguyên liệu) |

Mô hình nguyên liệu (raw → chopped → cooked → burnt):

| Nguyên liệu | raw | chopped | cooked | burnt |
|---|---|---|---|---|
| Lettuce | `lettuce` | `lettuce_chopped` | — (không nấu) | — |
| Tomato | `tomato` | `tomato_slices` | — | — |
| Carrot | `carrot` | `carrot_chopped` | `carrot_pieces` (khi nấu trong nồi) | — |
| Onion *(mới)* | `onion` | `onion_chopped` | — | — |
| Potato *(mới)* | `potato` | `potato_chopped` | `potato_mashed` | — |
| Cheese | `cheese` | `cheese_slice` | — | — |
| Bun | `bun` (`bun_bottom`+`bun_top` khi lên đĩa) | — | — | — |
| Meat (đổi tên hiển thị "Beef") | `steak` | `burger_uncooked` (patty) | `burger_cooked` | `burger_trash` |
| Ham *(tuỳ chọn)* | `ham` | — | `ham_cooked` | `ham_trash` |

> ⚠️ Không có `steak_cooked` → burger dùng chuỗi **steak → patty (chopped) → patty chín**; món hầm dùng `steak_pieces` nhưng hiển thị chín bằng `stew` trong nồi.

## 3. Đề xuất chủ đề Chương 1 (cần bạn chọn)

| Phương án | Chủ đề | Menu | Đánh giá |
|---|---|---|---|
| **A (đề xuất)** | **"Farmhouse Bistro" — Quán nhà vườn** (salad · burger · hầm) | Garden Salad, Plain Burger, Cheese Burger, Beef Stew, (Roast Dinner — tuỳ chọn) | Bám đúng bộ model KayKit (có stew/dinner/vegetable), thêm Onion/Potato mới, bỏ Cabbage/Cucumber; dùng đủ cơ chế thái + nồi + đĩa |
| B | "Burger & Fries Diner" | Burger các loại + onion rings + khoai | Ít thay đổi data nhất, nhưng không có "chiên" → khoai/onion ring chỉ thái, hơi nghèo |
| C | "Soup Kitchen" | các món hầm/súp | Chỉ cần Pot, bỏ salad → mất đa dạng |

→ Các phần dưới viết theo **phương án A**; đổi sang B/C chỉ đổi bảng §4–§5.

## 4. Data mới (Chương 1 — Farmhouse Bistro)

### 4.1 Nguyên liệu (`IngredientSO`)

| ID | Hành động so với hiện tại | Thái | Nấu | Ghi chú |
|---|---|---|---|---|
| `lettuce`, `tomato`, `carrot`, `cheese`, `bun` | **giữ ID**, thay prefab + icon | có (bun không) | carrot có | giữ ID → không vỡ DB/SO tham chiếu |
| `meat` | giữ ID, đổi tên "Beef" | có | có | patty chain (§2) |
| `onion`, `potato` | **mới** (+ network prefab raw/chopped, crate variant) | có | potato có | đăng ký NetworkPrefab bằng tool |
| `cabbage`, `cucumber` | **xoá** (SO + 4 prefab + crate), dọn `DefaultNetworkPrefabs` | | | cần grep tham chiếu trước khi xoá |

### 4.2 Món & công thức (`DishSO`; trạng thái: R raw · C chopped · K cooked)

| DishID | Tên | Công thức | Cơ chế | Điểm | Visual hoàn chỉnh |
|---|---|---|---|---|---|
| `salad_garden` | Garden Salad | Lettuce C + Tomato C + Carrot C | thái, không nấu | 100 | tự ghép trên `plate` (không có sẵn) |
| `burger_plain` | Plain Burger | Bun R + Meat K | thái patty + nấu nồi | 110 | `food_burger` biến thể |
| `burger_cheese` | Cheese Burger | Bun R + Meat K + Cheese C | + thái phô mai | 150 | `food_burger` |
| `stew_beef` | Beef Stew | Meat C + Potato C + Carrot C + Onion C (cùng nồi, K) | nấu nồi nhiều nguyên liệu | 200 | `food_stew` / `stew_bowl` |
| `dinner_roast` *(tuỳ chọn)* | Roast Dinner | Ham K + Potato K | cần xác nhận pot chấp nhận ham không-thái (§8-R4) | 180 | `food_dinner` |

Xoá `Salad`, `Vegetable Soup`, `salad_lt/ltc`, `burger_cheese_lettuce` (và prefab plated tương ứng); cập nhật `DishDatabase`, `IngredientDatabase`, `CookGuide`.

### 4.3 Plated stage (`PlatedVisualSetSO` → đổi thành `PlatedVisualSet_Farmhouse`)

Mỗi stage = prefab local (`Dish` + `LocalPoolableObject`) ghép từ `plate` + mesh nguyên liệu. Cần ~20–25 stage (mọi tập con hợp lệ: bun, bun+meat, bun+meat+cheese, từng rau, salad 2–3 món, các bước stew, dinner). **Sinh tự động bằng Editor tool** (đặt mesh theo slot cố định trên đĩa) rồi chỉnh tay vài cái; `PlatedVisualResolver` giữ nguyên.

### 4.4 Level (tái dùng khung 6 level + MechanicTest)

| Level | Món | Order đồng thời | Gợi ý bố cục (tái dùng lưới hiện có) |
|---|---|---|---|
| Tutorial | Garden Salad, Plain Burger | 1 | giữ lưới Tutorial |
| W1-1 | Garden Salad | 2 | giữ |
| W1-2 | + Plain Burger | 2 | giữ |
| W1-3 | + Cheese Burger | 3 | đảo giữa |
| W1-4 | + Beef Stew | 3 | giữ |
| W1-5 | cả 4–5 món | 4 | giữ |
| MechanicTest | tất cả + Roast Dinner | 3 | thêm crate onion/potato/ham |

Tên chương/level: sửa trong `World1LevelBuilder` (ID giữ nguyên: `w1_1…` để backend `MaxStage` và `Resources/Levels/Level_1` không vỡ). Ký hiệu lưới thêm: `o` Onion, `p` Potato, `s` Steak, `H` Ham (hiện: `l t u b m h`).

## 5. Các phase thực hiện

### Phase 0 — Chuẩn bị (0.5 buổi)
- 0.1 Tạo branch `feat/kaykit-theme` + tag `pre-kaykit` để quay lại được.
- 0.2 **Chốt chủ đề** (§3) và danh sách món (§4.2).
- 0.3 Grep tham chiếu `Cabbage/Cucumber/Salad/VegetableSoup` + GUID asset KayKit trong prefab/scene/SO để biết chỗ cần dọn.
- **Done**: có danh sách tham chiếu cần sửa/xoá.

### Phase 1 — Import & chuẩn hoá KayKit (0.5–1 buổi)
- 1.1 Tạo 1 `Material` URP/Lit `M_KayKit` gán `restaurantbits_texture.png` (Smoothness thấp); remap cho các FBX dùng (hoặc đặt `materialImportMode` + remap). Kiểm nếu FBX đã sinh sẵn material hồng.
- 1.2 **Đo bounds + pivot** các model chính (counter, stove, sink, crate, plate, pot, nguyên liệu) bằng script Editor (qua MCP `execute_code`) → bảng scale: `Cell=1.55` của layout ≈ kích thước 1 counter OC. Quyết định scale chuẩn (vd `Visual.localScale ≈ 0.78` nếu counter KayKit rộng 2 m) để **không phải dời anchor/collider**.
- 1.3 Dựng scene `Sandbox_KayKit` (cạnh `Sandbox_Preview`) xếp lưới model → kiểm màu, scale, pivot.
- **Done**: không pixel hồng, bảng scale/pivot chốt.

### Phase 2 — Station visual (1 buổi)
Với mỗi prefab: tạo child `__KayKitVisual` (scale/offset theo bảng 1.2), tắt `__AssetPackVisual` cũ (xoá ở Phase 7 sau khi playtest).

| Prefab (giữ root) | Visual KayKit |
|---|---|
| CounterTop (+ `_isSpawn_HoldPoint`) | `kitchencounter_straight_A` |
| ChoppingBoard | counter + `cuttingboard` + `knife` |
| StoveStation | `stove_single_countertop` (+ lửa OC) |
| SinkStation (+ `SinkPlateDropper`) | `kitchencounter_sink` + `dishrack_plates` cho chồng đĩa sạch |
| PlateStation | `dishrack` / `dishrack_plates` |
| DeliveryCounter (+ `_scale`) | `kitchentable_B_large` + `menu` |
| IngredientCrate (+ 8 variant) | `crate_*` theo loại (mesh khác nhau, không còn chỉ đổi icon) |
| TrashCan | **giữ OC** (đánh dấu nợ) |
- **Done**: mỗi station nhìn đúng trong `Layout_MechanicTest`, highlight/collider/`FaceCamera` không lệch.

### Phase 3 — Vật cầm: Plate, Pot, Ingredient (1–1.5 buổi)
- 3.1 `Plate`: mesh `plate` / `plate_dirty` (Plate script hiện đổi **màu** bẩn/sạch → đổi sang **swap mesh** hoặc giữ màu + decal; sửa nhỏ trong `Plate.cs`).
- 3.2 `Pot`: `pot_A` (+ `lid_A`); `PotVisual` (liquid màu trộn) — chọn giữ liquid hay swap `pot_A_stew` khi chín. Sửa nhỏ `PotVisual.cs`.
- 3.3 Ingredient: thay visual theo bảng §2 cho 5 giữ-ID; mở rộng `World1ContentBuilder` → `Chapter1ContentBuilder` sinh prefab `Onion/Potato(+Chopped)` clone từ prefab hiện có, đăng ký NetworkPrefab; xoá Cabbage/Cucumber.
- 3.4 Tool sinh `PlatedVisualSet_Farmhouse` (§4.3) + `PlatedStageValidator` (nếu chưa có theo PLAN cũ).
- **Done**: nhặt → thái → nấu → lên đĩa hiện đúng stage cho mọi nguyên liệu; đĩa bẩn/sạch đúng.

### Phase 4 — Data (0.5–1 buổi)
- 4.1 Cập nhật/ tạo `IngredientSO` ×(8→8: −2 +2), `DishSO` ×4–5, `CookGuide`, `IngredientDatabase`, `DishDatabase`.
- 4.2 `WorldSO`: đổi ID `world_burger` → `world_farmhouse`, tên, `environmentPrefab`, `platedVisualSet`; đổi tên file asset (giữ GUID bằng rename trong Unity).
- 4.3 Sửa `World1LevelBuilder`: danh sách món, ký hiệu lưới mới, tên level; chạy `Build Content` → `Build Levels`; `LevelLayoutValidator` phải xanh; `LevelDatabase` chương mới ("WORLD 1 · FARMHOUSE BISTRO").
- **Done**: 6 level + MechanicTest load đúng recipe mới, validator xanh.

### Phase 5 — Môi trường (1 buổi)
- 5.1 `Env_World_Farmhouse.prefab` thay `Env_World_Burger`: `floor_kitchen` (lát theo lưới), tường `wall` / `wall_window_*` / `wall_orderwindow` (sau quầy giao) / `pillar_*`, cửa, trang trí (tủ lạnh, hood, giá, lọ…) **ngoài vùng đi lại**. `LevelLoader` đã instantiate env cục bộ mọi máy → không đổi code.
- 5.2 Sinh env bằng tool (đã có phần sàn trong `World1LevelBuilder`) mở rộng thêm tường theo kích thước lưới từng level.
- 5.3 Chỉnh ánh sáng/skybox/camera cho palette KayKit (màu cam/xanh ngọc) — không đổi code.
- **Done**: mỗi level có môi trường kín, camera không thấy "hư không".

### Phase 6 — Icon & UI (0.5 buổi)
- 6.1 Editor tool `IconBaker`: render model KayKit (nền trong suốt, góc nghiêng cố định) → PNG sprite cho 8 nguyên liệu + 4–5 món + thumbnail 6 level; gán vào SO.
- 6.2 Sửa text cứng còn sót (nếu có) "Burger/..." ở `LevelIntro`; kiểm `CookGuide`, `OrderItem`, `IngredientCarrierUI`.
- **Done**: HUD/order/cook guide hiển thị đúng món & icon mới.

### Phase 7 — Dọn dẹp, kiểm thử, tài liệu (1 buổi)
- 7.1 Chơi thử Host + Client (Editor + 1 build): 1 món mỗi loại end-to-end, đĩa bẩn → rửa → sạch, order timeout, tutorial 7 bước.
- 7.2 Xoá `__AssetPackVisual` cũ và các asset OC **không còn tham chiếu** (kitchen, utensils, food_base, 4 world pack…). **Giữ**: Characters, UI, Fonts, Audio, VFX, Mechanics_Fire, trash can. Kiểm build size.
- 7.3 Cập nhật `Docs/03`, `Docs/05`, `Docs/README`, `PLAN-gameplay-overhaul.md` (đánh dấu superseded), memory `panic-kitchen-docs`.
- 7.4 Thêm `Credits`: "KayKit Restaurant Bits by Kay Lousberg (CC0)" (không bắt buộc nhưng nên).
- **Done**: không còn tham chiếu OC visual ngoài danh sách giữ; docs khớp code.

Mỗi phase kết thúc: compile sạch (`read_console` không error), 1 commit (`feat:`/`update:`).

## 6. Ước lượng

| Phase | Công |
|---|---|
| 0 Chuẩn bị | 0.5 |
| 1 Import/scale | 0.5–1 |
| 2 Station | 1 |
| 3 Vật cầm + plated | 1–1.5 |
| 4 Data | 0.5–1 |
| 5 Môi trường | 1 |
| 6 Icon/UI | 0.5 |
| 7 Dọn/test/docs | 1 |
| **Tổng** | **~6–7.5 buổi làm việc** |

## 7. Phần thiếu & cách xử lý

| Thiếu | Xử lý trước mắt | Xử lý lâu dài |
|---|---|---|
| Nhân vật + animation | Giữ OC (15 skin + controller) | KayKit Adventurers/Skeletons (CC0, cùng style, có anim) — cần retarget animator (Idle/Run/Carry/Interaction) |
| TrashCan | Giữ OC | Dựng từ primitive/`crate` + nắp, hoặc asset CC0 (Kenney/Quaternius) |
| UI, font, audio, VFX | Giữ OC | Thay dần (Kenney UI, audio CC0…) nếu cần phát hành |
| Icon | Bake từ model | — |

## 8. Rủi ro & mở

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| R1 | **Lệch phong cách**: nhân vật/UI OC (bóng loáng) + KayKit (mềm, chunky) | Giảm Smoothness material nhân vật hoặc chuyển sang KayKit Adventurers sớm; playtest hình ảnh ở Phase 5 |
| R2 | Scale/pivot khác → lệch anchor, collider, `HoldPoint` | Phase 1.2 đo trước; bọc `__KayKitVisual` có scale, chỉnh trên child không đụng root |
| R3 | Xoá Cabbage/Cucumber vỡ reference/NetworkPrefab hash | Grep ở Phase 0; xoá sau cùng; validator + `NetworkPrefabRegistration` |
| R4 | `Roast Dinner`/`Ham`: pot yêu cầu nguyên liệu **đã thái**, ham không có model chopped | Kiểm `PotCookLogic`/`IngredientSO.canBeChopped`; nếu không hỗ trợ → bỏ món này (ngoài phạm vi sửa logic) |
| R5 | Patty chain (steak→patty→cooked) khiến người chơi khó hiểu | CookGuide + icon rõ; hoặc để `chopped` dùng `steak_pieces` và chỉ `cooked` dùng patty |
| R6 | Plated stage ghép tay lệch/chồng mesh | Tool đặt slot cố định + validator; chỉnh tay ngoại lệ |
| R7 | Material KayKit import ra shader sai (hồng) | Phase 1.1 kiểm sớm |
| R8 | Môi trường mới thiếu client (chỉ server thấy) | Đã xử lý (`LevelLoader` instantiate env mọi máy) — kiểm lại khi Host+Client |

## 9. Cần bạn quyết định

1. **Chủ đề** A / B / C (§3)? — đề xuất **A**.
2. **Roast Dinner** (Ham) có làm không? — đề xuất **để tuỳ chọn, quyết sau Phase 3** (phụ thuộc R4).
3. **Nhân vật**: giữ OC đợt này (đề xuất) hay đổi KayKit Adventurers luôn (+1–1.5 buổi)?
4. **TrashCan**: giữ OC tạm (đề xuất) hay tự dựng từ KayKit?
5. **Xoá asset OC khỏi repo** ở Phase 7 (phần không dùng), hay giữ trong repo nhưng loại khỏi build?
6. **Branch**: `feat/kaykit-theme` (đề xuất) hay tiếp tục `Upgrade-Visual`?
7. Đổi theme **toàn game** (đề xuất — chỉ có World 1 đang chạy) hay theo từng World (cần tách prefab variant theo world, tốn thêm công)?

## 10. Việc tôi sẽ KHÔNG làm nếu chưa được duyệt
- Không chạy tool sinh asset, không sửa/ghi `Gameplay.unity`, prefab, SO, `DefaultNetworkPrefabs.asset`.
- Không xoá asset Overcooked nào.
