# 04 — Dụng cụ cầm được (Utensils)

Vị trí: `00_Shared/Utensils/` — 13 prefab + model + animation.

| Prefab | Dùng cho |
|---|---|
| `utensil_pot_01` | Nấu súp/nước — đặt lên `workstation_cooker_01` |
| `utensil_frying_pan_01` | Chiên/rán (meat, egg, pancake…) |
| `utensil_mixer_01` (+ `_space`) | Trộn (dough, batter) — đặt lên `workstation_mixer_01` |
| `utensil_steamer_01` | Hấp (dimsum, fish) |
| `utensil_cake_tin_01` | Nướng bánh |
| `utensil_vacuum_01` | Dọn (cơ chế đặc biệt) |
| `utensil_fire_extinguisher_01` | **Chữa cháy** — dùng với cơ chế Fire |
| `cosmetics/` (Burger, Burrito, FryingPan, Mixer, Pizza) | Biến thể trang trí hình dáng dụng cụ |

## Animation

`animations/utensils/` + `animations/ingredients/` — clip cho thao tác cầm/đặt/nấu (pancake flip, burrito wrap…). Rig animation dùng chung với chef (kèm theo khi copy).

## Gợi ý dùng

- Dụng cụ là **item cầm được** — viết script `Carryable` (giống nguyên liệu), cho phép đặt lên trạm hoặc cầm trên tay.
- Progress nấu: ví dụ `utensil_pot_01` trên cooker → timer → đổi state (soup xong). Mesh đổi theo state (`prefabs/overcooked_legacy/ingredients/cookingprogress/` có vài ví dụ Burger_Patty_Cooking, Pancake_Cooking nếu muốn tham khảo cách làm progress mesh).
