# 05 — Cơ chế Cháy (Fire)

Vị trí: `00_Shared/Mechanics_Fire/` — 5 prefab + VFX đi kèm.

| Prefab | Vai trò |
|---|---|
| `FireHazard.prefab` | **Đám cháy** trên trạm bếp (mesh lửa + collider). Bản thường (cam/đỏ) |
| `FireHazard_Green.prefab` | Đám cháy biến thể xanh (màn phép thuật) |
| `FireProjectile.prefab` | **Đạn lửa** bắn lan sang trạm bên cạnh |
| `FireProjectile_Green.prefab` | Đạn lửa xanh |
| `HazardSpawner.prefab` | **Spawner** sinh ra fire (hoặc hazard khác) theo thời gian/vị trí |

## Cách hoạt động trong game gốc (đã phân tích từ asset)

1. `HazardSpawner` đặt trong level, cấu hình thời điểm sinh hazard.
2. Sau thời gian nấu quá lâu (quên nồi trên bếp) → `FireHazard` xuất hiện tại trạm.
3. Fire lan: `FireProjectile` bắn sang workstation lân cận → tạo `FireHazard` mới.
4. Người chơi dùng `utensil_fire_extinguisher_01` (xem [04_UTENSILS.md](04_UTENSILS.md)) dập lửa.

## Gợi ý tự viết logic

```
FireHazard:  OnTrigger(player có extinguisher) → dập (animation/VFX biến mất)
             Timer lan lửa → Instantiate FireProjectile hướng trạm gần nhất
FireProjectile: bay tới trạm → Instantiate FireHazard tại đó
HazardSpawner: mảng { thời điểm, vị trí } → spawn FireHazard
```

- VFX lửa có sẵn trong `00_Shared/VFX/` (panfire, fire mesh particle) — kéo vào FireHazard là có hiệu ứng.
- Level gốc dùng fire rất hiếm (chỉ 2/68 level) — **phù hợp làm mechanic tăng độ khó ở level 7–10** mỗi world.

## Phân bố trong level gốc

| Level có fire | Ghi chú |
|---|---|
| `Dynamic_Stages/s_dynamic_stage_02` | Fire + moving platform |
| `Dynamic_Stages/s_dynamic_stage_04` | Fire + boss |

→ Xem thêm [LEVEL_DESIGN.md](LEVEL_DESIGN.md) cách rải độ khó.
