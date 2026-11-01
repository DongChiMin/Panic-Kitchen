# LEVEL_DESIGN — Ghi chú thiết kế level (tham khảo từ 68 level gốc Overcooked 2)

> Bạn không lấy scene mẫu — file này ghi lại **nguyên tắc thiết kế level** đúc kết từ việc phân tích 68 level gốc
> (bảng số liệu chi tiết: [level-analysis.md](level-analysis.md), ảnh chụp thật: [level-reference/screenshots/](level-reference/screenshots/)).
> Áp dụng cho kế hoạch **3 world × 10 level** (mở rộng được thành 4 world × 10 level).

---

## 1. Bộ "khối Lego" của một level

Mỗi level gốc được ghép từ đúng các thành phần sau (đếm được từ scene):

| Thành phần | Prefab trong bundle | Số lượng điển hình/level |
|---|---|---|
| Bàn chặt | `countertop_01_chopping_board_*` | 1–2 |
| Bàn nấu | `workstation_cooker_01` | 1–3 |
| Bàn trộn | `workstation_mixer_01` | 0–1 |
| Bồn rửa | `workstation_sink_01_*` | 1 |
| Trạm đĩa / trả đĩa | `workstation_plate_station` + `workstation_plate_return` | 1 + 1 |
| Kệ nguyên liệu | `dispenser_crate_01/02/03` | 1–4 |
| Bàn phục vụ khách | `customer_countertop_01_*` | 1–2 |
| Thùng rác | `workstation_bin_01` | 0–1 |
| Player spawn | (tag `Player`) | 2–4 |
| Tường/sàn/theme dressing | `00_Shared/Kitchen/floor_*` + model theme | — |

**Trung bình level gốc**: 1 cooker + 1 chopping + 1 sink + 1 plate station + 1 plate return + 1 customer counter.
Level đầu (s_sushi_1_1) thậm chí **không có cooker** — chỉ chặt + trả đĩa (tutorial).

## 2. Quy luật tiến độ độ khó (rút ra từ 7 thế giới gốc)

| Giai đoạn | Level | Đặc điểm |
|---|---|---|
| Làm quen | 1–2 | 1 món, 1 luồng việc: lấy nguyên liệu → sơ chế → plated → phục vụ. Không cooker |
| Thêm bước nấu | 3–4 | Có cooker/sink — thêm luồng rửa đĩa, nấu có timer |
| Nhiều luồng song song | 5–7 | 2–3 món đồng thời, 2 dispenser, cần phối hợp 2 player |
| Ép thời gian | 8–9 | Order dồn dập, quãng đường đi dài (bàn khuất, nhiều góc) |
| Đỉnh điểm | 10 | Tổng hợp: 3–4 món + cơ chế đặc biệt (fire) + layout chia đôi |

Thứ tự world gốc (Sushi → Wizard → Balloon → City → Mine → Rapids → Space) tăng dần độ khó bằng:
- tăng số dispenser/nguyên liệu,
- tăng số bước plated (sushi 1 lớp → burger 3 lớp → pizza nhiều topping),
- thêm mechanic (fire, moving platform — **bạn chỉ dùng fire**),
- layout bếp chia đôi (2 đảo bếp, cầu nối, quầy quanh co).

## 3. Bố cục layout phổ biến (xem ảnh trong `level-reference/screenshots/`)

1. **Đảo giữa** (hình chữ nhật/quây): mọi trạm quanh một khối giữa — hợp level 1–5, 2 player.
2. **Chữ U / chữ L**: bàn khách ở đáy U, trạm ở 2 nhánh — ép di chuyển nhiều hơn.
3. **Hai đảo song song** (s_sushi_5_1, mine_5_3): chia team mỗi bên một nửa luồng — hợp 4 player/versus.
4. **Vòng xoay / đường dài** (rapids, balloon): bếp dọc theo đường đi, thêm hazard di chuyển.

Yếu tố tăng độ khó **không cần code mới**:
- Đặt dispenser **xa** bàn chặt/nấu (tăng quãng đường).
- Đặt sink **giữa** đường đi (gây tắc nghẽn).
- Dùng `customer_countertop` ở **hai đầu** bếp (phải chia người phục vụ).
- Rào chắn bằng model tường/`m_city_wall_*` (có sẵn trong model theme nếu bạn lấy sau).

## 4. Thiết kế 30 level cho 3 world (gợi ý sẵn)

Mỗi ô = [số món order đồng thời] / [cơ chế dùng]. M = mixer, F = fire, x = dispenser.

### World 1 — Burger/Salad (10 level)

| Lv | Layout | Order | Thành phần đặc biệt |
|---|---|---|---|
| 1 | Đảo giữa | 1 món (salad) | chỉ chopping + plate |
| 2 | Đảo giữa | 1 món (burger) | + cooker, + sink |
| 3 | Chữ L | 2 món | + dispenser thứ 2 |
| 4 | Chữ L | 2 món | + bin, đường đi dài hơn |
| 5 | Đảo giữa | 2 món | nuggets&chips (2 luồng rán) |
| 6 | Chữ U | 3 món | cần 2 player phối hợp |
| 7 | Chữ U | 3 món | burrito (plated nhiều lớp) |
| 8 | Hai đảo | 3 món | chia team phục vụ 2 quầy |
| 9 | Hai đảo | 4 món | order nhanh hơn |
| 10 | Vòng dài | 4 món | **+ Fire** lần đầu |

### World 2 — Pizza/Pasta (10 level)

| Lv | Layout | Order | Đặc biệt |
|---|---|---|---|
| 1 | Đảo giữa | 1 món pasta | pasta = 2 bước nấu |
| 2 | Đảo giữa | 2 món | + M (mixer cho dough) |
| 3 | Chữ L | 2 món pizza | pizza = dough + topping + nướng |
| 4 | Chữ U | 2 món | 2 loại pasta song song |
| 5 | Chữ U | 3 món | M bắt buộc |
| 6 | Hai đảo | 3 món | đường đi dài |
| 7 | Vòng | 3 món | + Fire |
| 8 | Hai đảo | 4 món | 4 player |
| 9 | Vòng dài | 4 món | order chồng |
| 10 | Tổng hợp | 4 món | + Fire định kỳ (HazardSpawner) |

### World 3 — Sushi/Dessert (10 level)

| Lv | Layout | Order | Đặc biệt |
|---|---|---|---|
| 1 | Đảo giữa | 1 sushi | plated nhiều lớp (rice→seaweed→fish) |
| 2 | Đảo giữa | 2 món | + steamer (dimsum) |
| 3 | Chữ L | 2 món | sashimi (không nấu, chỉ chặt) |
| 4 | Chữ U | 2 món + 1 bánh | trộn M cho cake/pancake |
| 5 | Chữ U | 3 món | 3 luồng: hấp / chiên / nướng |
| 6 | Hai đảo | 3 món | phối hợp 4 player |
| 7 | Vòng | 3 món | + Fire |
| 8 | Hai đảo | 4 món | sushi + dessert song song |
| 9 | Vòng dài | 4 món | timer ngắn |
| 10 | Tổng hợp | 4 món | + Fire + layout phức tạp nhất |

## 5. Cấu hình order gợi ý (nếu tự viết hệ thống recipe)

```
Mỗi level:
  - recipePool: 1–4 công thức (lấy từ world pack)
  - orderInterval: 25–45s (giảm dần theo level)
  - orderTimeout: 60–120s
  - targetScore: 200–800 điểm
  - fireEnabled: false (Lv 1–9), true (Lv 10) → tăng dần ở world sau
```

## 6. Ghi chú từ ảnh chụp thật (`level-reference/screenshots/`)

51 ảnh `Capture_s_*.png` chụp **toàn bộ level gốc** — dùng để nghiên cứu layout:
- `Capture_s_sushi_1_1` → level tutorial: bếp tối giản, 1 chopping, 1 plate return.
- `Capture_s_mine_5_3`, `Capture_s_city_h*` → bếp nhiều tầng, nhiều đảo.
- `Capture_s_balloon_*` → bếp trên khinh khí cầu (đảo hẹp, đường đi một chiều).
- `Capture_MovingPlatform*` → platform di chuyển (không dùng trong đồ án — chỉ xem cách chia bếp).

---

*Tổng hợp từ phân tích scene + screenshot Overcooked 2 — chỉ dùng cho đồ án học tập.*
