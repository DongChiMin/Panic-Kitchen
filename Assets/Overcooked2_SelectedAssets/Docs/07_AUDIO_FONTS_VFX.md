# 07 — Âm thanh, Font & VFX

## Âm thanh — `00_Shared/Audio/` (560 file, .ogg/.wav — dùng ngay)

### Nhạc (30 track, `audio/overcooked2/music/`)

| Nhóm | Track |
|---|---|
| Menu | `Frontend`, `Lobby`, `MapScreen`, `Credits`, `RoundResults` |
| Theo thế giới | `CityLiving` (City), `Spellbound` (Wizard), `Up&Away` (Balloon), `TheMine` (Mine), `DownTheRiver` (Rapids), `OuterSpace` (Space), `TheNeonCity`, `TheOnionRoom`, `TheWalkingBread` |
| Dynamic/Boss | `Dynamic_Stage_01–04` (nhiều phase), `Dynamic_Level_04_Boss_Music_Pt1/Pt2`, `Dynamic_Stage_04_Intro` |
| Cutscene | `Cutscene_Dynamic_Intro/Success/Fail`, `Cutscene_Tutorial_Intro/Outro` |

→ Gợi ý map nhạc theo 4 world recipe pack: Burger→`CityLiving`, Pizza→`TheNeonCity`, Sushi→`DownTheRiver`, Dessert→`Spellbound` (hoặc tự chọn).

### SFX (530 file)

- `audio/overcooked2/effects/` (285): theo theme — sushi, mine, space, rapids, hotairballoon, throneroom, wizardschool, dynamicstage01–04, tutorial, roundresults, VO…
- `audio/overcooked_legacy/effects/` (234): **addingredient, item_pickup, item_putdown, steps** (rất hợp cho gameplay nấu ăn), rathit, apocalypse, worldmap, ambience, VO…
- `audio/overcooked_legacy/Main.mixer` — audio mixer setup (tham khảo routing)

## Font — `00_Shared/Fonts/` (43 file — dùng ngay)

- **FiraSans** đầy đủ 20 weight (Thin→Ultra, có italic) — font UI chính, license OFL
- `Body_Font.ttf`, `Header_Font.otf` — font body/header game gốc
- `KomikaAxis.ttf`, `Landsdowne.ttf`, `NaughtySquirrel2.otf` — font tiêu đề vui nhộn
- `NotoSansCJKsc-Regular.otf`, `NotoSansThai-Regular-Adjusted.ttf` — CJK/Thai

## VFX — `00_Shared/VFX/` (615 file)

- **101 prefab particle**: `PFX_` steam, fire (panfire), portal, godray, run puff, wind, swirl, teleport, fall, wake, water splash, switch-players puff…
- 148 material + texture VFX (TGA/PNG), mesh particle riêng
- `standard assets/effects/` — flare, projector (Unity standard)

## ⚠️ Shader (quan trọng khi đổi Unity version)

Shader trong bundle là **shader gốc Overcooked (Built-in Render Pipeline)**:
- Ở **Unity 2022/6000 Built-in RP**: hoạt động bình thường.
- Ở **URP/HDRP**: material bị **hồng** → cần:
  1. Window → Render Pipeline → URP Converter → convert material,
  2. hoặc thay shader `Overcooked/*` → `Universal Render Pipeline/Lit` (mất hiệu ứng scroll/gloss đặc trưng nhưng chấp nhận được cho đồ án).
