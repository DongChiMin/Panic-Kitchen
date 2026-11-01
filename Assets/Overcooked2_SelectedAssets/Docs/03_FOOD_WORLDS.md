# 03 — Nguyên liệu, món ăn & 4 World

## Food_Base (dùng chung) — `00_Shared/Food_Base/`

**Nguyên liệu thô** (`prefabs/ingredients/` + `models/ingredients/`): Bun, Cheese, Chicken, Chocolate (+ sliced), Cucumber, Dough, Egg, Flour, Lettuce, Meat, Mushroom, Pasta, Pepperoni, Potato, Prawn (raw/fried/sliced/diced), Rice (raw/boiled), Seaweed, Tomato, Tortilla (raw/wrapped), Fish…

**Trạng thái sơ chế**: `ChoppedTomato/Lettuce/Mushroom/Cucumber/PastaTomato`, `prep_chicken/dough/fish/mushroom/pancake/pepperoni/tomato`.

**Plated nền** (đĩa + 1 nguyên liệu — dùng chung mọi world): `Plated_Cheese`, `plated_tomato_*`, `plated_meat_*`, `plated_mushroom_*`, `Plated_Fish`, `plated_prawn_01`, `Plated_Rice`, v.v.

**Icon nguyên liệu** (`gui/icons/ingredients/`): 23 icon (Bun, Carrot, Cheese, Chicken, Chocolate, Dough, Egg, Fish, Flour, Honeycomb, Lettuce, Meat, Mozzarella, Mushroom, Pasta, Pepperoni, Potato, Prawn, Rice, Seaweed…).

**Icon bước nấu** (`data/recipedata/.../icons/`): Blender, Pot, Steamer, FryingPan, Grill, Mixer, CakeTin, DeepFatFryer, OvenPot.

## 4 World recipe pack

Mỗi world chứa: prefab món hoàn chỉnh (`prefabs/meals/`), các bước plated của món đó, và icon món (`gui/icons/recipes/`). Nguyên liệu thô vẫn ở Food_Base (dùng chung).

### 01_World_Burger — Burger, Salad, Burrito, Nuggets & Chips (136 file)

| Món (recipe prefabs) | Icon |
|---|---|
| Plain Burger, Cheese Burger, Cheese+Lettuce Burger, Lettuce+Tomato Burger | plainburger, cheeseburger, cheeseburgerlettuce, cheeseburgerlettucetomato |
| Salad: Lettuce+Tomato, Lettuce+Tomato+Cucumber, Lettuce, Carrot salad | lettucesalad, lettucetomatosalad, lettucetomatocucumbersalad, carrot_salad |
| Chicken Nuggets, Nuggets & Chips, Chips | chicken_nuggets, chicken_nuggets_chips, chips |
| Burrito: Chicken, Meat, Mushroom | chickenburrito, meatburrito, mushroomburrito |

Kèm: plated bun/cheese/meat/tomato/lettuce combos, tortilla wrapped, model burger/nuggets/chips/burrito.

### 02_World_Pizza — Pizza & Pasta (110 file)

| Món | Icon |
|---|---|
| Pizza: Cheese+Tomato, Chicken, Pepperoni | cheeseandtomatopizza, chickenpizza, pepperonipizza |
| Pizza Base (trung gian) | — |
| Pasta: Maranara, Meat, Mushroom, Tomato, Seafood | maranara_pasta, meat_pasta, mushroom_pasta, tomato_pasta, pastaseafood |

Kèm: plated dough (pizza raw/cooked stages), plated pasta, model pizza/pasta.

### 03_World_Sushi — Sushi & Hải sản (49 file)

| Món | Icon |
|---|---|
| Sushi 01–04 (Cucumber Sushi, Fish Sushi, Fish Sashimi, Fish+Cucumber Sushi, Prawn Sashimi) | CucumberSushi, FishSushi, FishSushimi, FishandCucumberSushi, PrawnSushimi |
| Steamed Fish | SteamedFish |

Kèm: plated seaweed/rice/fish combos, model sushi.

### 04_World_Dessert — Bánh & Dimsum (65 file)

| Món | Icon |
|---|---|
| Cake: Plain, Chocolate, Carrot | plain_cake, chocolate_cake, CarrotCake |
| Pancake: Plain, Chocolate, Mushroom | plain_pancake, chocolate_pancake, mushroom_pancake |
| Dimsum: Meat Dumpling, Prawn Dumpling, Carrot Dumpling | meat_dumpling, prawn_dumpling, carrot_dumpling |

## Gợi ý bố trí 10 level/world

- **Level 1–3**: 1 loại nguyên liệu, 1 món — chỉ burger/salad đơn giản.
- **Level 4–6**: 2 món đồng thời, thêm bước sơ chế (chopped).
- **Level 7–9**: 3 món, kết hợp plated phức tạp (ví dụ burger = bun + meat + cheese + lettuce).
- **Level 10**: tổng hợp — 4 món, nhiều order đồng thời.

Chi tiết thiết kế level → xem [LEVEL_DESIGN.md](LEVEL_DESIGN.md).
