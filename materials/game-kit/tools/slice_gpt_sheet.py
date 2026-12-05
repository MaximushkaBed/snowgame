"""Режет общий лист спрайтов из ChatGPT на игровые спрайты.

Лист устроен как в промптах: слева сверху Щелкунчик (4x2), справа сверху
мыши (4x2), слева снизу король (4x1), справа снизу предметы (4x3).
Фон — сплошная маджента.

Каждая группа уменьшается с одним масштабом (все кадры персонажа одного
размера). Цвет игрового пикселя берётся самым частым в исходном блоке —
так пиксели остаются чёткими, без размытия.

Запуск: python slice_gpt_sheet.py ../gpt_source/sheet_v3.webp
"""
import sys
from collections import Counter
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "assets"

# границы ячеек на листе 1536x1024 (x-границы столбцов, y-границы строк)
GROUPS = {
    "nut": ([30, 210, 390, 570, 790], [15, 250, 480]),
    "mouse": ([800, 975, 1155, 1335, 1525], [50, 255, 455]),
    "king": ([15, 208, 390, 565, 770], [560, 840]),
    "items": ([835, 1010, 1175, 1345, 1530], [520, 670, 810, 1000]),
}


def is_background(r, g, b):
    return r - g > 80 and b - g > 80


def clear_background(img):
    img = img.convert("RGBA")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, _ = px[x, y]
            if is_background(r, g, b):
                px[x, y] = (0, 0, 0, 0)
    return img


def cells(img, group):
    xs, ys = GROUPS[group]
    out = []
    for r in range(len(ys) - 1):
        for c in range(len(xs) - 1):
            cell = img.crop((xs[c], ys[r], xs[c + 1], ys[r + 1]))
            box = cell.getbbox()
            out.append(cell.crop(box) if box else cell)
    return out


def downsample(img, scale):
    """Уменьшает в scale раз: цвет пикселя = самый частый цвет блока."""
    w = max(1, round(img.width * scale))
    h = max(1, round(img.height * scale))
    src = img.load()
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dst = out.load()
    for ty in range(h):
        y0, y1 = int(ty / scale), max(int(ty / scale) + 1, int((ty + 1) / scale))
        for tx in range(w):
            x0, x1 = int(tx / scale), max(int(tx / scale) + 1, int((tx + 1) / scale))
            colors = Counter()
            total = 0
            for y in range(y0, min(y1, img.height)):
                for x in range(x0, min(x1, img.width)):
                    p = src[x, y]
                    total += 1
                    if p[3]:
                        # округляем, чтобы шум сжатия не дробил один цвет на много
                        colors[(p[0] // 8 * 8, p[1] // 8 * 8, p[2] // 8 * 8)] += 1
            if total and sum(colors.values()) * 2 >= total:
                c = colors.most_common(1)[0][0]
                dst[tx, ty] = c + (255,)
    return out


def place(sprite, size):
    """Ставит спрайт в рамку size: по центру, ногами вниз."""
    frame = Image.new("RGBA", size, (0, 0, 0, 0))
    frame.paste(sprite, ((size[0] - sprite.width) // 2, size[1] - sprite.height), sprite)
    return frame


def group_scale(frames, max_w, max_h):
    return min(max_h / max(f.height for f in frames), max_w / max(f.width for f in frames))


def sheet(frames):
    out = Image.new("RGBA", (sum(f.width for f in frames), max(f.height for f in frames)))
    x = 0
    for f in frames:
        out.paste(f, (x, 0)); x += f.width
    return out


def mirror_all(frames):
    return [f.transpose(Image.FLIP_LEFT_RIGHT) for f in frames]


def save(frames, rel):
    path = OUT / rel
    path.parent.mkdir(parents=True, exist_ok=True)
    sheet(frames).save(path)


def copy_code_tiles():
    """Тайлы и часть иконок берём из набора, нарисованного кодом (make_sprites.py)."""
    code = ROOT / "assets_code"
    names = list((code / "tiles").glob("*.png")) + [
        code / "ui" / n for n in ("icon_clock.png", "icon_snowflake.png", "icon_star.png")]
    for p in names:
        dst = OUT / p.relative_to(code)
        dst.parent.mkdir(parents=True, exist_ok=True)
        dst.write_bytes(p.read_bytes())


def main(src):
    copy_code_tiles()
    img = clear_background(Image.open(src))

    # Щелкунчик: 48x64 (как на макете — выше клетки), бросок шире — рамка 64x64
    nut = cells(img, "nut")
    s = group_scale(nut[:7], 46, 62)
    nut = [downsample(f, s) for f in nut]
    walk = [place(f, (48, 64)) for f in nut[:7]]
    throw = [place(nut[6], (64, 64)), place(nut[7], (64, 64))]
    save(walk[0:2], "characters/nutcracker_down.png")
    save(walk[2:4], "characters/nutcracker_up.png")
    save(walk[4:6], "characters/nutcracker_right.png")
    save(mirror_all(walk[4:6]), "characters/nutcracker_left.png")
    save(throw, "characters/nutcracker_throw_right.png")
    save(mirror_all(throw), "characters/nutcracker_throw_left.png")

    # мыши: 40x40 (на макете мышь чуть больше клетки)
    mice = cells(img, "mouse")
    s = group_scale(mice, 40, 38)
    mice = [place(downsample(f, s), (40, 40)) for f in mice]
    save(mice[0:2], "characters/mouse_right.png")
    save(mirror_all(mice[0:2]), "characters/mouse_left.png")
    save(mice[2:4], "characters/mouse_down.png")
    save(mice[4:6], "characters/torch_mouse_right.png")
    save(mirror_all(mice[4:6]), "characters/torch_mouse_left.png")
    save(mice[6:8], "characters/torch_mouse_down.png")

    # король: 64x64
    king = cells(img, "king")
    s = group_scale(king, 63, 63)
    king = [place(downsample(f, s), (64, 64)) for f in king]
    save(king[0:2], "characters/mouse_king_down.png")
    save(king[2:4], "characters/mouse_king_right.png")
    save(mirror_all(king[2:4]), "characters/mouse_king_left.png")
    old = OUT / "characters/mouse_king.png"
    if old.exists():
        old.unlink()

    # предметы: каждый со своим масштабом под свою рамку
    items = cells(img, "items")
    plan = [
        ("objects/gift_red.png", 26, (32, 32)), ("objects/gift_green.png", 26, (32, 32)),
        ("objects/gift_blue.png", 26, (32, 32)), ("objects/snowball.png", 18, (32, 32)),
        ("objects/snowball_rolling.png", 42, (48, 48)), ("objects/snow_block_0.png", 30, (32, 32)),
        ("objects/snow_block_1.png", 26, (32, 32)), ("objects/snow_block_2.png", 16, (32, 32)),
        ("objects/terricon.png", 30, (32, 32)), ("objects/tree.png", 92, (64, 96)),
        ("objects/mouse_hole_arch.png", 30, (32, 32)), ("ui/icon_crown.png", 24, (32, 32)),
    ]
    for f, (rel, target_h, size) in zip(items, plan):
        s = min(target_h / f.height, (size[0] - 2) / f.width)
        sprite = downsample(f, s)
        frame = place(sprite, size)
        if rel.endswith("snowball.png") or rel.startswith("ui/"):
            frame = Image.new("RGBA", size, (0, 0, 0, 0))
            frame.paste(sprite, ((size[0] - sprite.width) // 2, (size[1] - sprite.height) // 2), sprite)
        save([frame], rel)

    # портреты для HUD — головы из кадров «вниз»
    head = walk[0].crop((8, 12, 40, 44)).resize((32, 32), Image.NEAREST)
    head.save(OUT / "ui/portrait_nutcracker.png")
    khead = king[0].crop((8, 0, 56, 48)).resize((32, 32), Image.NEAREST)
    khead.save(OUT / "ui/portrait_mouse_king.png")
    print("готово:", OUT)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else ROOT / "gpt_source/sheet_v3.webp")
