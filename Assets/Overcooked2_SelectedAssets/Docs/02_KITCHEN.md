# 02 — Bếp & trạm (Kitchen)

Vị trí: `00_Shared/Kitchen/` — 70 prefab + model/material/texture đầy đủ.

## Trạm chính (workstation)

| Prefab | Vai trò | Tag Unity |
|---|---|---|
| `workstation_cooker_01` | Nấu (nồi/chảo/rán) | `CookingStation` |
| `workstation_mixer_01` (+ `_airballoon`, `_space`, `mixer_wizard_01`) | Trộn | `CookingStation` |
| `workstation_sink_01_wood/_black/_dark_wood/_old_wood/_space` | Rửa đĩa | — |
| `workstation_plate_station` (+ `_blue`, `_red`, `_slim`, `_unlit`) | Lấy đĩa sạch | `PlateStation` |
| `workstation_plate_return` | Trả đĩa bẩn | `PlateReturn` |
| `workstation_bin_01` | Thùng rác | — |
| `dispenser_crate_01/02/03` | Kệ nguyên liệu (thùng gỗ) | `Crate` |

## Countertop & trang trí

- `countertop_01_chopping_board_*` (gold/neon/old/pink/space/wood) — **bàn chặt** (tag `ChoppingStation` trong level gốc)
- `countertop_01_standard_*` (+ `_corner`) — bàn trống, ghép góc
- `customer_countertop_01_black/_oranges` (+ corner/light) — **bàn phục vụ khách**
- `floor_carpet_purple`, `floor_tiled_blue_01`, `Red Carpet Entrance` — sàn
- `decoration_*` (spice rack, plant, ticket rack, vent, wall light) — trang trí
- `equipment_plate_01` — đĩa thiết bị

## Lưu ý kỹ thuật

- Tag Unity dùng trong game gốc: `CookingStation`, `ChoppingStation`, `PlateStation`, `PlateReturn`, `Table`, `Crate`, `Plate`, `CookingUtensil`, `Player`. **Nên giữ các tag này** trong project đích (Project Settings → Tags) hoặc tự map lại theo tag của bạn.
- Layer của workstation là **layer 11** trong game gốc — khi sang project mới, chỉnh lại layer nếu hệ thống va chạm của bạn dùng layer khác.
- Các prefab đã strip missing script → chỉ còn mesh, collider, tag. Logic nấu/rửa/đưa đĩa bạn tự viết theo interface của mình.
