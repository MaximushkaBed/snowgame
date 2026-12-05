"""Собирает превью из того, что лежит в assets: лист всех спрайтов и макет уровня.

Запуск: python preview_assets.py
"""
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent / "assets"
T = 32


def load(rel):
    return Image.open(ROOT / rel).convert("RGBA")


def frame(rel, i=0, w=None, h=None):
    img = load(rel)
    h = h or img.height
    w = w or (h if img.width >= 2 * h else img.width)
    return img.crop((i * w, 0, (i + 1) * w, h))


def all_sprites():
    files = sorted(p for p in ROOT.rglob("*.png") if not p.name.startswith("preview"))
    font = ImageFont.load_default()
    cols, cw, rh, pad = 4, 230, 160, 12
    rows = math.ceil(len(files) / cols)
    out = Image.new("RGBA", (cols * cw + pad, rows * rh + pad), (30, 34, 56, 255))
    d = ImageDraw.Draw(out)
    for i, p in enumerate(files):
        img = Image.open(p).convert("RGBA")
        x, y = (i % cols) * cw + pad, (i // cols) * rh + pad
        k = min(3, (rh - 24) / img.height, (cw - 20) / img.width)
        big = img.resize((max(1, int(img.width * k)), max(1, int(img.height * k))), Image.NEAREST)
        out.alpha_composite(big, (x, y))
        d.text((x, y + big.height + 4), f"{p.parent.name}/{p.stem}", fill=(230, 230, 240), font=font)
    out.save(ROOT / "preview_all_sprites.png")


def level():
    lvl = [
        "WWWHWWWWWWHWWW",
        "W..SS....SS..W",
        "W.BB.......B.W",
        "W.........IIIW",
        "WSS........B.W",
        "W.III...BBB..W",
        "W..B...S.....W",
        "WS.......M..SW",
        "WWWWWWHWWWWWWW",
    ]
    tiles = {k: load(f"tiles/{k}.png") for k in ("floor", "floor_alt", "snow", "ice", "wall", "mouse_hole")}
    cv = Image.new("RGBA", (len(lvl[0]) * T, len(lvl) * T), (0, 0, 0, 255))
    for y, row in enumerate(lvl):
        for x, ch in enumerate(row):
            base = {"W": "wall", "H": "mouse_hole", "I": "ice", "S": "snow"}.get(
                ch, "floor_alt" if (x + y) % 3 == 0 else "floor")
            cv.alpha_composite(tiles[base], (x * T, y * T))
            if ch == "B":
                cv.alpha_composite(load("objects/snow_block_0.png"), (x * T, y * T))
            if ch == "M":
                cv.alpha_composite(load("objects/terricon.png"), (x * T, y * T))
    cv.alpha_composite(load("objects/tree.png"), (6 * T, 1 * T - 8))
    for gx, g in ((5, "gift_red"), (6, "gift_blue"), (7, "gift_red"), (8, "gift_green")):
        cv.alpha_composite(load(f"objects/{g}.png"), (gx * T, 4 * T))
    cv.alpha_composite(frame("characters/nutcracker_throw_right.png", 1, 48, 48), (2 * T, 7 * T - 16))
    cv.alpha_composite(frame("characters/mouse_left.png", 0, 32, 32), (4 * T + 8, 7 * T))
    cv.alpha_composite(frame("characters/torch_mouse_left.png", 0, 32, 32), (11 * T, 1 * T))
    cv.alpha_composite(frame("characters/mouse_down.png", 0, 32, 32), (3 * T, 1 * T))
    cv.alpha_composite(load("objects/snowball_rolling.png"), (11 * T, 3 * T))
    cv.alpha_composite(frame("characters/mouse_left.png", 1, 32, 32), (12 * T, 5 * T))
    cv.alpha_composite(frame("characters/mouse_left.png", 0, 32, 32), (9 * T, 6 * T))
    cv.alpha_composite(frame("characters/mouse_king_down.png", 0, 48, 48), (9 * T, 1 * T - 4))
    cv.alpha_composite(frame("characters/nutcracker_down.png", 0, 32, 48), (1 * T, 3 * T - 16))
    cv.resize((cv.width * 2, cv.height * 2), Image.NEAREST).save(ROOT / "preview_level_mockup.png")


if __name__ == "__main__":
    all_sprites()
    level()
    print("превью готовы")
