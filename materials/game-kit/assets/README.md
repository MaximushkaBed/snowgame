# Спрайты «Щелкунчик: Снежная оборона»

Пиксель-арт, клетка игры 32×32 px, поле 17×11 клеток. Эталон картинки — макет
`gpt_source/mockup_target.webp`: фон комнаты, пол, снег, лёд, блоки, ёлка и HUD вырезаны прямо
из него (`tools/slice_mockup.py`), поэтому в игре выглядит 1 в 1. Персонажи (кадры ходьбы во все
стороны) — из листа ChatGPT `gpt_source/sheet_v3.webp` (`tools/slice_gpt_sheet.py`), ростом
подогнаны под макет.

Сравнение «макет / собрано из файлов»: `preview_mockup_vs_assets.png`.
Все спрайты: `preview_all_sprites.png`.

## Что есть

| Папка | Файлы | Размер кадра, кадры |
| --- | --- | --- |
| background | room_background | 640×496: стены, мебель, камин, норки, рамка, пол с нарисованным снегом. Ставится под поле: левый верхний угол поля — пиксель (48, 94) |
| background | room_background_no_snow | то же, но поле — чистый пол (если снег на полу будет тайлами) |
| characters | nutcracker_down / up / left / right | 48×64, 2 кадра ходьбы |
| characters | nutcracker_throw_left / right | 64×64, 2 кадра: замах и бросок |
| characters | mouse_down / left / right | 40×40, 2 кадра |
| characters | torch_mouse_down / left / right | 40×40, 2 кадра, мышь-факельщик |
| characters | mouse_king_down / left / right | 64×64, 2 кадра, несёт украденный подарок |
| objects | tree_big | ёлка с подарками как на макете, ~5×6 клеток, Pivot = Bottom |
| objects | tree | маленькая ёлка 64×96 (запасная) |
| objects | gift_red / green / blue | 32×32 |
| objects | snowball | 32×32, снежок |
| objects | snowball_rolling | 48×48, большой ком (больше клетки, как на макете) |
| objects | snow_block_0 / 1 / 2 | 32×32: блок целый, подтаял, почти растаял |
| objects | terricon, mouse_hole_arch | 32×32 |
| tiles | floor, floor_alt, floor_speck | 32×32, доски пола (3 варианта, чередовать) |
| tiles | ice, ice_alt | 32×32, лёд |
| tiles | snow, snow_alt | 32×32, снег на полу (собирается) |
| tiles | wall, mouse_hole | 32×32, запасные стены из старого набора |
| ui | hud_bar | 640×56, тёмно-синяя плашка счёта без надписей |
| ui | portrait_nutcracker, portrait_mouse_king, icon_snowflake | 48×48, как в HUD макета |
| ui | icon_clock, icon_crown, icon_star | 32×32 |

Надписи HUD («Nutcracker 180», «0:42») — текстом TextMeshPro, не картинкой. Похожий шрифт на
макете — пиксельный жирный (например, Press Start 2P или Pixelify Sans, обе под лицензией OFL —
указать в README проекта).

## Импорт в Unity

1. Скопировать папки в `Assets/_Project/Sprites/`.
2. Выделить все PNG → Inspector:
   - Texture Type: Sprite (2D and UI)
   - Pixels Per Unit: **32**
   - Filter Mode: **Point (no filter)**
   - Compression: **None**
3. Многокадровые файлы: Sprite Mode = Multiple → Sprite Editor → Slice → Grid By Cell Size
   по таблице выше (48×64, 64×64, 40×40).
4. Всё, что больше клетки (Щелкунчик, мыши, король, ком, ёлка): Pivot = Bottom, чтобы стояли на своей клетке.
5. Тайлы: Window → 2D → Tile Palette → перетащить папку `tiles` в новую палитру.
6. Камера: Pixel Perfect Camera, Assets PPU = 32, Reference Resolution **640×552** (весь кадр макета с HUD).

## Как пересобрать

```
cd tools
python make_sprites.py                                  # запасной набор и тайлы -> assets_code
python slice_gpt_sheet.py ../gpt_source/sheet_v3.webp   # персонажи из ChatGPT -> assets
python slice_mockup.py                                  # фон, тайлы, ёлка, HUD из макета -> assets (запускать последним)
python preview_assets.py                                # превью
```

`python slice_mockup.py grid` рисует сетку с номерами клеток поверх макета — по ней видно,
какие клетки берутся за тайлы и где на макете стоят блоки и лёд.

## Лицензия

Нарисовано командой с помощью ИИ (ChatGPT и скрипты в `tools/`), использование ИИ в дизайне
разрешено ТЗ. Чужих ассетов в этом наборе нет.
