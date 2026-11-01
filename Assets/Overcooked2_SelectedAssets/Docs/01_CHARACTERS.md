# 01 — Nhân vật (Characters)

Vị trí: `00_Shared/Characters/`

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `models/characters/chefs/meshes/` | Mesh + Avatar + Controller của chef (file `.asset` mesh Unity) |
| `models/characters/chefs/meshes/materials/` | Material da/quần áo/mũ |
| `models/characters/chefs/meshes/npcs/` | Một số prefab NPC dùng chung mesh chef |
| `prefabs/chef/` | **ChefModelTemplate.prefab** (+ biến thể `_UI`, `_FrontEnd`) — template để ráp skin |
| `animations/characters/` | **FULL animation** (221 clip): idle, walk, run, chop, carry, throw, celebrate, emote… |
| `AnimatorController/`, `Avatar/`, `AnimationClip/` | Controller + Avatar + clip rời (AssetRipper tách) |

## Nhân vật có prefab sẵn (dùng ngay, kéo vào scene là chạy)

| Prefab | Ghi chú |
|---|---|
| `CHR_Chef_01.prefab` | Chef mặc định (người) |
| `CHR_Chef_Robot.prefab` | Robot |
| `CHR_Chef_Miner.prefab` | Thợ mỏ |
| `CHR_Chef_Racoon.prefab` | Gấu mèo |
| `CHR_Chef_UI_01/_Robot/_Miner/_Racoon.prefab` | Bản thu gọn cho UI (portrait/lobby) |
| `CHR_FrontEnd_Chef_01/_Robot/...prefab` | Bản cho menu/frontend |

Mỗi prefab đã gồm: mesh + material + avatar + animator controller (state machine đầy đủ).

## Skin mesh (15 skin đã chọn — cần ráp vào template)

Các skin sau là **bộ mesh+material cùng rig**, không có prefab riêng. Để dùng:
1. Lấy `ChefModelTemplate.prefab` → thay mesh trong SkinnedMeshRenderer bằng mesh của skin.
2. Hoặc viết script swap mesh (đơn giản — cùng skeleton nên animation chạy nguyên).

| Skin | Mesh chính | Skin | Mesh chính |
|---|---|---|---|
| Alien_Green | `Chef_Alien_Green*.asset` | Octopus | `Chef_octopus*.asset` |
| Alien_Pink | `Chef_Alien_Pink*.asset` | Crocodile | `Chef_Crocodile*.asset` |
| Panda | `Chef_Panda*.asset` | Eagle | `Chef_eagle*.asset` |
| Unicorn | `Chef_unicorn*.asset` | Monkey | `Chef_monkey*.asset` |
| Ginger_cat | `Chef_Ginger_cat*.asset` | Mouse | `Chef_mouse*.asset` |
| calico_cat | `Chef_calico_cat*.asset` | | |

> Lưu ý: các prefab CHR ở trên **tham chiếu sẵn ~30 skin mesh** bên trong (danh sách mesh thay thế của hệ thống nhân vật gốc) — vì thế một vài skin phụ (Beard, Buck, Dora, Specs…) cũng được kéo theo. Chúng chỉ là mesh, nhẹ, không ảnh hưởng — bạn có thể xóa thoải mái nếu không dùng.

## Animation

- **221 clip + 40 controller** — đầy đủ trạng thái: `idle`, `walk/run`, `carry`, `chop_*`, `throw`, `pickup/putdown`, `celebrate`, `fail`, emote…
- Rig humanoid chung → animation dùng lại được cho mọi skin.
- Controller chính: `CHR_Chef_01_Avatar.controller` (state machine di chuyển/động tác).
- Khi copy sang project khác: giữ nguyên cặp `.anim` + `.controller` + `Avatar.asset` (link theo GUID, đã tự động đầy đủ).

## Gợi ý dùng cho multiplayer

- Mỗi player instantiate 1 `CHR_Chef_01` (hoặc skin) → giữ **một prefab duy nhất**, phân biệt bằng màu (biến thể UI màu sẵng trong `gui/multiplayer_lobby/hat_*`) hoặc material hat.
- Component điều khiển (movement, pickup) **bạn tự viết** — prefab chỉ còn phần hình ảnh + Animator.
