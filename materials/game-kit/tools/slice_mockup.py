"""Режет эталонный макет уровня (gpt_source/mockup_target.webp) в игровые ассеты.

Макет нарисован в ChatGPT: поле 17x11 клеток, клетка на макете ~70.1 x 65.1 px.
Весь кадр уменьшается так, чтобы клетка стала ровно 32x32, и из него
вырезаются тайлы, фон комнаты, рамка и плашка HUD.

Запуск:
    python slice_mockup.py grid    # сетка с номерами клеток -> ../gpt_source/mockup_grid.png
    python slice_mockup.py         # нарезка -> ../assets
"""
import sys
from collections import Counter
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "gpt_source/mockup_target.webp"
OUT = ROOT / "assets"

CELL = 32
COLS, ROWS = 17, 11
# сетка на макете: левый верхний угол поля и шаг клетки (подобраны по линиям досок)
SRC_X0, SRC_Y0, SRC_STEP_X, SRC_STEP_Y = 104.5, 303.5, 70.1, 65.1
# где поле окажется в уменьшенном кадре
BOARD_X, BOARD_Y = 48, 150
SCENE_W, SCENE_H = 640, 552


def to_src(u, v):
    x = SRC_X0 + (u - BOARD_X) * SRC_STEP_X / CELL
    y = SRC_Y0 + (v - BOARD_Y) * SRC_STEP_Y / CELL
    return x, y


def build_scene(img):
    """Уменьшает макет: цвет пикселя = самый частый цвет своего блока (пиксели остаются чёткими)."""
    src = img.load()
    out = Image.new("RGB", (SCENE_W, SCENE_H))
    dst = out.load()
    for v in range(SCENE_H):
        y0, y1 = to_src(0, v)[1], to_src(0, v + 1)[1]
        ys = range(max(0, int(y0)), min(img.height, max(int(y0) + 1, int(y1))))
        for u in range(SCENE_W):
            x0, x1 = to_src(u, 0)[0], to_src(u + 1, 0)[0]
            xs = range(max(0, int(x0)), min(img.width, max(int(x0) + 1, int(x1))))
            colors = Counter()
            for y in ys:
                for x in xs:
                    p = src[x, y]
                    colors[(p[0] // 8 * 8, p[1] // 8 * 8, p[2] // 8 * 8)] += 1
            dst[u, v] = colors.most_common(1)[0][0] if colors else (0, 0, 0)
    return out


def cell_box(c, r, w=1, h=1):
    x, y = BOARD_X + c * CELL, BOARD_Y + r * CELL
    return (x, y, x + w * CELL, y + h * CELL)


def grid_preview(scene):
    big = scene.resize((SCENE_W * 3, SCENE_H * 3), Image.NEAREST)
    d = ImageDraw.Draw(big)
    for c in range(COLS + 1):
        x = (BOARD_X + c * CELL) * 3
        d.line([(x, BOARD_Y * 3), (x, (BOARD_Y + ROWS * CELL) * 3)], fill=(255, 0, 255))
    for r in range(ROWS + 1):
        y = (BOARD_Y + r * CELL) * 3
        d.line([(BOARD_X * 3, y), ((BOARD_X + COLS * CELL) * 3, y)], fill=(255, 0, 255))
    for c in range(COLS):
        for r in range(ROWS):
            d.text(((BOARD_X + c * CELL) * 3 + 3, (BOARD_Y + r * CELL) * 3 + 2), f"{c},{r}", fill=(255, 255, 0))
    return big


def cell(scene, c, r):
    return scene.crop(cell_box(c, r)).convert("RGBA")


# что стоит на клетках макета (поле 17x11, отсчёт с 0) — эти клетки на фоне заменяются полом
BLOCKS = [(c, 1) for c in (3, 4, 5, 6, 10, 11, 12)] + [(12, 2), (12, 3), (2, 4), (3, 4), (4, 4), (12, 4),
          (4, 5), (12, 5), (13, 5), (14, 5), (4, 6), (2, 7), (3, 7), (4, 7), (9, 8), (10, 8), (11, 8), (12, 8),
          (1, 9), (1, 10), (6, 9), (6, 10), (5, 10)]
ICE = [(6, 2), (10, 2), (13, 3), (14, 3), (15, 3), (0, 4), (1, 4)] + [(c, 7) for c in (0, 1, 5, 6, 7, 9, 10, 11, 12, 13, 14, 15, 16)]
ACTORS = [(1, 1), (2, 1), (1, 2), (2, 2), (1, 3), (2, 3), (3, 3), (4, 3),  # Щелкунчик и снежок
          (7, 0), (8, 0), (13, 0), (14, 0), (13, 1), (14, 1), (15, 4), (16, 4), (15, 5), (16, 5),  # мыши
          (12, 6), (13, 6), (12, 7), (13, 7), (14, 7), (13, 8), (14, 8)]  # ком
TREE_CELLS = [(c, r) for c in range(6, 11) for r in range(1, 7)] + [(8, 0)]

# кусок макета (в координатах уменьшенного кадра) для отдельных спрайтов
TREE_RECT = (244, 172, 402, 358)
HUD_H = 56


def is_tree_pixel(p):
    r, g, b = p[:3]
    green = g > r + 12 and g > b
    red = r > 140 and g < 100 and b < 100
    gold = r > 170 and g > 120 and b < 110
    blue = b > r + 50 and b > 110 and g < 120
    return green or red or gold or blue


def cut_object(scene, rect, keep):
    """Вырезает объект с пола: пиксели по цвету, самый большой кусок, обводка и дыры внутри."""
    img = scene.crop(rect).convert("RGBA")
    a = np.asarray(img).copy()
    mask = np.array([[keep(tuple(int(v) for v in p)) for p in row] for row in a])
    mask = ndimage.binary_closing(mask, iterations=2)
    labels, n = ndimage.label(mask)
    if n:
        sizes = ndimage.sum(mask, labels, range(1, n + 1))
        mask = labels == (int(np.argmax(sizes)) + 1)
    dark = a[..., :3].sum(2) < 220
    mask |= ndimage.binary_dilation(mask) & dark  # тёмная обводка по краю
    mask = ndimage.binary_fill_holes(mask)
    a[~mask] = 0
    out = Image.fromarray(a, "RGBA")
    return out.crop(out.getbbox())


def clear_mouse(img, rect):
    """Убирает мышь из норки: светлые и серо-розовые пиксели -> самый тёмный цвет в рамке."""
    px = img.load()
    x0, y0, x1, y1 = rect
    pts = [(x, y) for y in range(y0, y1) for x in range(x0, x1)]
    hole = min((px[x, y] for x, y in pts), key=lambda p: sum(p[:3]))
    for x, y in pts:
        r, g, b = px[x, y][:3]
        grey = abs(r - g) < 30 and abs(g - b) < 35 and r + g + b > 150
        pink = r > 170 and b > 110 and g < r - 30
        if grey or pink:
            px[x, y] = hole


def mirror_tile(src16):
    """Бесшовный тайл 32x32 из кусочка 16x16: четыре копии с отражениями."""
    t = Image.new("RGBA", (32, 32))
    t.paste(src16, (0, 0))
    t.paste(src16.transpose(Image.FLIP_LEFT_RIGHT), (16, 0))
    t.paste(src16.transpose(Image.FLIP_TOP_BOTTOM), (0, 16))
    t.paste(src16.transpose(Image.ROTATE_180), (16, 16))
    return t


def melt(block, height):
    """Подтаявший блок: тот же блок, сжатый по высоте и стоящий на дне клетки."""
    out = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    out.paste(block.resize((32, height), Image.NEAREST), (0, 32 - height))
    return out


def save(img, rel):
    path = OUT / rel
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path)


def slice_all(scene):
    floor = cell(scene, 4, 9)
    floor_alt = cell(scene, 15, 1)
    floor_speck = cell(scene, 14, 9)
    block = cell(scene, 4, 1)
    ice = cell(scene, 14, 3)
    ice_alt = cell(scene, 1, 4)
    snow = mirror_tile(block.crop((6, 4, 22, 20)))

    save(floor, "tiles/floor.png")
    save(floor_alt, "tiles/floor_alt.png")
    save(floor_speck, "tiles/floor_speck.png")
    save(ice, "tiles/ice.png")
    save(ice_alt, "tiles/ice_alt.png")
    save(snow, "tiles/snow.png")
    save(snow.transpose(Image.FLIP_LEFT_RIGHT), "tiles/snow_alt.png")
    save(block, "objects/snow_block_0.png")
    save(melt(block, 22), "objects/snow_block_1.png")
    save(melt(block, 12), "objects/snow_block_2.png")

    # фон комнаты: стены, рамка, пол с нарисованным снегом, без предметов и персонажей
    bg = scene.convert("RGBA").copy()
    variants = [floor, floor_alt, floor_speck]
    for i, (c, r) in enumerate(sorted(set(BLOCKS + ICE + ACTORS + TREE_CELLS))):
        bg.paste(variants[(c * 7 + r * 3) % 3], cell_box(c, r)[:2])
    # тени от блоков и льда, залезшие на соседние клетки, заменяем полом
    bp = bg.load()
    fl = floor.load()
    for y in range(BOARD_Y, BOARD_Y + ROWS * CELL):
        for x in range(BOARD_X, BOARD_X + COLS * CELL):
            r, g, b = bp[x, y][:3]
            if b > r + 30 and r < 150:
                bp[x, y] = fl[(x - BOARD_X) % CELL, (y - BOARD_Y) % CELL]
    # в норках сидят мыши: ставим пустую норку, собранную из левой половины правой норки
    half = scene.crop((568, 104, 587, 150)).convert("RGBA")
    hole = Image.new("RGBA", (38, 46))
    hole.paste(half, (0, 0))
    hole.paste(half.transpose(Image.FLIP_LEFT_RIGHT), (19, 0))
    bg.paste(hole, (287, 104))
    bg.paste(hole, (302, 490))
    clear_mouse(bg, (298, 534, 346, 548))  # хвост под нижней норкой
    room = bg.crop((0, HUD_H, SCENE_W, SCENE_H))
    save(room, "background/room_background.png")

    clean = room.copy()
    for c in range(COLS):
        for r in range(ROWS):
            clean.paste(variants[(c * 7 + r * 3) % 3], (BOARD_X + c * CELL, BOARD_Y - HUD_H + r * CELL))
    save(clean, "background/room_background_no_snow.png")

    # ёлка с подарками — одним объектом 5x6 клеток
    save(cut_object(scene, TREE_RECT, is_tree_pixel), "objects/tree_big.png")

    # плашка HUD: тёмно-синяя полоса во всю ширину без надписей и картинок
    hud = scene.crop((0, 0, SCENE_W, HUD_H)).convert("RGBA")
    navy = Counter(hud.get_flattened_data()).most_common(1)[0][0]
    plate = Image.new("RGBA", hud.size, navy)
    hp = plate.load()
    for x in range(SCENE_W):  # нижняя кромка как на макете
        for y in range(HUD_H - 4, HUD_H):
            hp[x, y] = hud.getpixel((x, y))
    save(plate, "ui/hud_bar.png")

    def icon(rect, size):
        img = scene.crop(rect).convert("RGBA")
        px = img.load()
        for y in range(img.height):
            for x in range(img.width):
                r, g, b, _ = px[x, y]
                if abs(r - navy[0]) + abs(g - navy[1]) + abs(b - navy[2]) < 40:
                    px[x, y] = (0, 0, 0, 0)
        img = img.crop(img.getbbox())
        out = Image.new("RGBA", size, (0, 0, 0, 0))
        out.paste(img, ((size[0] - img.width) // 2, (size[1] - img.height) // 2), img)
        return out

    save(icon((18, 2, 58, 55), (48, 48)), "ui/portrait_nutcracker.png")
    save(icon((236, 2, 290, 55), (48, 48)), "ui/portrait_mouse_king.png")
    save(icon((486, 8, 528, 50), (48, 48)), "ui/icon_snowflake.png")
    print("готово:", OUT)


def compose_check():
    """Собирает кадр из нарезанных файлов по раскладке макета — для сравнения с оригиналом."""
    def load(rel):
        return Image.open(OUT / rel).convert("RGBA")

    def frames(rel, w):
        img = load(rel)
        return [img.crop((i * w, 0, (i + 1) * w, img.height)) for i in range(img.width // w)]

    def put(img, c, r, dx=0, dy=0):
        """Ставит спрайт ногами на клетку (c, r)."""
        x = BOARD_X + c * CELL + (CELL - img.width) // 2 + dx
        y = BOARD_Y + (r + 1) * CELL - img.height + dy
        frame.alpha_composite(img, (x, y))

    frame = Image.new("RGBA", (SCENE_W, SCENE_H))
    frame.alpha_composite(load("background/room_background.png"), (0, HUD_H))
    for c, r in BLOCKS:
        put(load("objects/snow_block_0.png"), c, r)
    for c, r in ICE:
        put(load("tiles/ice.png"), c, r)
    put(load("objects/tree_big.png"), 8, 6, dx=4)
    put(frames("characters/nutcracker_throw_right.png", 64)[1], 1, 3, dx=14)
    put(load("objects/snowball.png"), 4, 3, dx=-14, dy=-6)
    put(load("objects/snowball_rolling.png"), 13, 7)
    put(frames("characters/mouse_down.png", 40)[0], 8, 0, dx=-12)
    put(frames("characters/mouse_left.png", 40)[0], 14, 1, dx=-10)
    put(frames("characters/mouse_left.png", 40)[0], 16, 5, dx=-12)
    frame.alpha_composite(load("ui/hud_bar.png"), (0, 0))
    frame.alpha_composite(load("ui/portrait_nutcracker.png"), (14, 4))
    frame.alpha_composite(load("ui/portrait_mouse_king.png"), (238, 4))
    frame.alpha_composite(load("ui/icon_snowflake.png"), (483, 4))
    d = ImageDraw.Draw(frame)
    d.text((80, 10), "Nutcracker", fill="white"); d.text((100, 30), "180", fill=(240, 190, 60))
    d.text((300, 10), "Mouse King", fill="white"); d.text((330, 30), "90", fill=(240, 190, 60))
    d.text((560, 20), "0:42", fill="white")
    original = Image.open(SRC).convert("RGBA").resize((SCENE_W, SCENE_H), Image.NEAREST)
    both = Image.new("RGBA", (SCENE_W * 2 + 16, SCENE_H), (255, 255, 255, 255))
    both.paste(original, (0, 0))
    both.paste(frame, (SCENE_W + 16, 0))
    both = both.resize((both.width * 2, both.height * 2), Image.NEAREST)
    both.save(OUT / "preview_mockup_vs_assets.png")
    print("сравнение:", OUT / "preview_mockup_vs_assets.png")


if __name__ == "__main__":
    scene = build_scene(Image.open(SRC).convert("RGB"))
    scene.save(ROOT / "gpt_source/mockup_scene_32.png")
    if len(sys.argv) > 1 and sys.argv[1] == "grid":
        grid_preview(scene).save(ROOT / "gpt_source/mockup_grid.png")
        print("сетка:", ROOT / "gpt_source/mockup_grid.png")
    else:
        slice_all(scene)
        compose_check()
