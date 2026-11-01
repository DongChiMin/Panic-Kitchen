# Overcooked2_SelectedAssets — Bộ asset đã chọn cho game multiplayer nấu ăn

> Bộ asset được tổng hợp từ project Overcooked 2 (bản trích xuất AssetRipper), **chọn lọc + làm sạch** để dùng ngay trong project Unity khác.
> Chỉ dùng cho **đồ án học tập — không thương mại** (asset gốc thuộc bản quyền Team17 / Ghost Town Games).

---

## Cách dùng (copy sang project khác)

1. **Copy toàn bộ thư mục `Overcooked2_SelectedAssets/`** (kèm các file `.meta` — KHÔNG được bỏ `.meta`, nếu không link mesh/material/texture sẽ gãy).
2. Dán vào `Assets/` của project đích. Mở Unity — asset tự import, link nội bộ giữ nguyên (nhờ GUID trong `.meta`).
3. **Lưu ý phiên bản Unity**: asset gốc build bằng Unity 2017.4. Đã kiểm tra import OK ở Unity 2022/6000 (Built-in RP). Nếu project dùng **URP/HDRP** thì material sẽ bị hồng → cần convert shader (xem `Docs/07_AUDIO_FONTS_VFX.md`).

## Cấu trúc thư mục

```
Overcooked2_SelectedAssets/
├── 00_Shared/                  ← asset dùng chung cho mọi world
│   ├── Characters/             15 nhân vật + FULL animation + avatar/controller
│   ├── Kitchen/                trạm bếp + countertop + sàn + trang trí bếp
│   ├── Food_Base/              nguyên liệu + plated nền + icon nguyên liệu
│   ├── Utensils/               dụng cụ cầm được (pot, pan, mixer, steamer…)
│   ├── Mechanics_Fire/         cơ chế cháy (fire hazard + projectile + spawner)
│   ├── UI/                     toàn bộ UI: HUD, menu, lobby multiplayer, emote…
│   ├── Audio/                  toàn bộ âm thanh (nhạc + SFX, .ogg/.wav)
│   ├── Fonts/                  toàn bộ font
│   └── VFX/                    toàn bộ particle/VFX
├── 01_World_Burger/            recipe burger/salad/burrito/nuggets + icon + model
├── 02_World_Pizza/             recipe pizza & pasta + icon + model
├── 03_World_Sushi/             recipe sushi & hải sản + icon + model
├── 04_World_Dessert/           recipe bánh & dimsum + icon + model
└── Docs/                       tài liệu + ảnh chụp level gốc tham khảo
    └── level-reference/screenshots/
```

Chi tiết từng phần → đọc file MD trong `Docs/`.

## Tình trạng kỹ thuật (đã xử lý khi tổng hợp)

| Hạng mục | Trạng thái |
|---|---|
| Missing script (MonoBehaviour game code) | ✅ **Đã strip toàn bộ** — 2.080 block MonoBehaviour mất script đã gỡ khỏi 435 prefab/controller. Prefab chỉ còn mesh/renderer/animator/UI |
| Script game / netcode | ❌ Không có (không trích xuất được) — bạn tự viết, đúng trọng tâm đồ án |
| Link mesh/material/texture/anim | ✅ Nguyên vẹn — 5.991 file + `.meta` di chuyển cùng nhau, GUID giữ nguyên |
| Self-contained | ✅ Đã kiểm tra: mọi tham chiếu trong folder đều resolve bên trong folder (ngoài 8 ref script bên trong `.anim` — vô hại, Unity tự bỏ qua) |
| TextMeshPro | Không dùng — UI dùng `UnityEngine.UI` (Text/Image/Button) → hoạt động ở mọi Unity |
| Shader | Shader gốc Overcooked (built-in RP). Hoạt động ở Unity 2022/6000 Built-in RP |

## Docs

| File | Nội dung |
|---|---|
| [Docs/01_CHARACTERS.md](Docs/01_CHARACTERS.md) | 15 nhân vật, cách dùng prefab/skin |
| [Docs/02_KITCHEN.md](Docs/02_KITCHEN.md) | Trạm bếp, countertop, tag Unity |
| [Docs/03_FOOD_WORLDS.md](Docs/03_FOOD_WORLDS.md) | Recipe 4 world + nguyên liệu + cách dựng |
| [Docs/04_UTENSILS.md](Docs/04_UTENSILS.md) | Dụng cụ cầm được |
| [Docs/05_FIRE_MECHANIC.md](Docs/05_FIRE_MECHANIC.md) | Cơ chế cháy |
| [Docs/06_UI_LOBBY.md](Docs/06_UI_LOBBY.md) | UI HUD/menu/lobby multiplayer |
| [Docs/07_AUDIO_FONTS_VFX.md](Docs/07_AUDIO_FONTS_VFX.md) | Âm thanh, font, VFX |
| [Docs/LEVEL_DESIGN.md](Docs/LEVEL_DESIGN.md) | **Ghi chú thiết kế level** (phân tích level gốc + gợi ý 30 level cho 3 world) |
| [Docs/level-analysis.md](Docs/level-analysis.md) | Bảng thống kê trạm/tag từng level gốc |
