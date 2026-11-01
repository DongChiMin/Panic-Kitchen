# 06 — UI: HUD, Menu & Lobby Multiplayer

Vị trí: `00_Shared/UI/` — toàn bộ thư mục `gui/` + prefab UI + animation UI (~2.150 file).

## HUD trong game (`gui/hud/`)

| Asset | Dùng cho |
|---|---|
| `Recipe_Background.png` (+ `_Blue`, `_Red`) | Nền phiếu đơn hàng (2 team = xanh/đỏ) |
| `coin_banner_*`, `coin_icon`, `coin_multiplier_bg` | Banner điểm / đồng xu |
| `respawn_blue/green/red` | Vòng hồi sinh theo màu player |
| `A_Icon_Animated_01` | Icon nút nhấn (controller) |

## Đơn hàng & công thức (`gui/icons/recipes/` — 50 icon)

Icon 50 món ăn — **đã chia theo 4 world** (xem [03_FOOD_WORLDS.md](03_FOOD_WORLDS.md)):
- `01_World_Burger/…/icons/` : burger, salad, burrito, nuggets…
- `02_World_Pizza/…/icons/` : pizza, pasta…
- `03_World_Sushi/…/icons/` : sushi, sashimi, steamed fish…
- `04_World_Dessert/…/icons/` : cake, pancake, dumpling…

Kèm `ui_wildcard_01.png` (icon wildcard) trong UI.

## Lobby multiplayer (`gui/multiplayer_lobby/`)

| Asset | Dùng cho |
|---|---|
| `hat_blue/green/red/yellow/empty/neutral` | Mũ phân biệt 4 player |
| `level_boarder_01/02_(not_)selected` | Khung chọn level trong lobby |
| `control_bg`, `control_Wide_bg`, `content_background` | Nền panel lobby |

## Menu & khác

- `gui/menu/` — chân dung chef cho menu chọn nhân vật (alien, calico cat, croc, eagle, miner, mole, Mouse, octopus…) + material scroll/chalk/colour mask
- `gui/emotes/` — 40 emoticon (giao tiếp multiplayer)
- `gui/tutorial/` — ảnh hướng dẫn
- `gui/levelimagespreview/` — 116 ảnh preview level
- `gui/icons/controlpad/` — 64 icon nút gamepad (Xbox/PS/Switch)
- `gui/icons/loading/` — 329 ảnh loading screen
- `prefabs/gui/` — prefab UI hoàn chỉnh (Credits, ScoreUI, LevelTimerUI, EmoteWheel, KitchenTutorial, gamemodes…)
- `animations/gui/` — animation UI (button pressed, HUD score, timer…)

## Lưu ý

- UI dùng **UnityEngine.UI** (Text/Image/Button) — hoạt động ở mọi Unity, không cần TMP.
- Các prefab UI đã strip script game — còn cấu trúc layout + image + animation. Script điều khiển menu/bạn tự viết.
- Font dùng trong UI: xem [07_AUDIO_FONTS_VFX.md](07_AUDIO_FONTS_VFX.md).
