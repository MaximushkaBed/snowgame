"""Превращает картинку из ChatGPT в игровой пиксельный спрайт.

ChatGPT рисует «под пиксель», но в большом размере и с неровной сеткой.
Скрипт убирает однотонный фон, режет лист на кадры, уменьшает каждый кадр
до игрового размера без сглаживания, сокращает палитру и обводит контур.

Примеры:
  python import_gpt_sprite.py nut.png --grid 4x2 --size 32x48 --out ../assets/characters/nutcracker_gpt.png
  python import_gpt_sprite.py mouse.png --grid 2x1 --size 32x32 --out ../assets/characters/mouse_gpt.png
  python import_gpt_sprite.py tile.png --size 32x32 --keep-bg --out ../assets/tiles/floor_gpt.png
"""
import argparse
from pathlib import Path

from PIL import Image

OUTLINE = (26, 28, 44, 255)


def remove_background(img, tolerance):
    """Цвет фона берём из углов картинки и делаем его прозрачным."""
    img = img.convert("RGBA")
    w, h = img.size
    corners = [img.getpixel(p)[:3] for p in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1))]
    bg = tuple(sum(c[i] for c in corners) // 4 for i in range(3))
    pixels = img.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = pixels[x, y]
            if abs(r - bg[0]) + abs(g - bg[1]) + abs(b - bg[2]) <= tolerance:
                pixels[x, y] = (0, 0, 0, 0)
    return img


def fit_frame(frame, size, keep_bg):
    """Обрезает пустые края и вписывает кадр в size, ногами вниз по центру."""
    tw, th = size
    if not keep_bg:
        box = frame.getbbox()
        if box is None:
            return Image.new("RGBA", size, (0, 0, 0, 0))
        frame = frame.crop(box)
    scale = min(tw / frame.width, th / frame.height)
    nw, nh = max(1, round(frame.width * scale)), max(1, round(frame.height * scale))
    # BOX усредняет цвет внутри будущего пикселя, затем альфа делается резкой
    small = frame.resize((nw, nh), Image.BOX)
    alpha = small.getchannel("A").point(lambda a: 255 if a >= 128 else 0)
    small.putalpha(alpha)
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    out.paste(small, ((tw - nw) // 2, th - nh), small)
    return out


def reduce_palette(img, colors):
    alpha = img.getchannel("A")
    rgb = img.convert("RGB").quantize(colors=colors, method=Image.Quantize.MEDIANCUT).convert("RGBA")
    rgb.putalpha(alpha)
    return rgb


def add_outline(img):
    w, h = img.size
    src = img.copy().load()
    out = img.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3]:
                    out[x, y] = OUTLINE
                    break
    return img


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("--grid", default="1x1", help="кадров по горизонтали x по вертикали, например 4x2")
    ap.add_argument("--size", default="32x32", help="размер одного кадра в игре")
    ap.add_argument("--out", required=True)
    ap.add_argument("--colors", type=int, default=24, help="сколько цветов оставить")
    ap.add_argument("--tolerance", type=int, default=60, help="насколько похожий на фон цвет удалять")
    ap.add_argument("--keep-bg", action="store_true", help="для тайлов: фон не удалять")
    ap.add_argument("--no-outline", action="store_true")
    args = ap.parse_args()

    cols, rows = map(int, args.grid.lower().split("x"))
    size = tuple(map(int, args.size.lower().split("x")))
    img = Image.open(args.src).convert("RGBA")
    if not args.keep_bg:
        img = remove_background(img, args.tolerance)

    cw, ch = img.width / cols, img.height / rows
    frames = []
    for r in range(rows):
        for c in range(cols):
            cell = img.crop((round(c * cw), round(r * ch), round((c + 1) * cw), round((r + 1) * ch)))
            frame = reduce_palette(fit_frame(cell, size, args.keep_bg), args.colors)
            if not (args.keep_bg or args.no_outline):
                frame = add_outline(frame)
            frames.append(frame)

    sheet = Image.new("RGBA", (size[0] * cols, size[1] * rows), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.paste(f, ((i % cols) * size[0], (i // cols) * size[1]))
    out = Path(args.out)
    out.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(out)
    sheet.resize((sheet.width * 4, sheet.height * 4), Image.NEAREST).save(out.with_name(out.stem + "_preview.png"))
    print(f"{len(frames)} кадров -> {out}")


if __name__ == "__main__":
    main()
