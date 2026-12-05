"""Пиксельный набор спрайтов для «Щелкунчик: Снежная оборона».

Всё рисуется в родном разрешении: клетка 32x32, король 48x48, ёлка 64x96.
Персонажи собираются из фигур, контур и блики добавляются автоматически.
Запуск: python make_sprites.py
"""
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

# Запасной набор, нарисованный кодом. Тайлы и иконки отсюда копируются в assets
# скриптом slice_gpt_sheet.py; персонажи и предметы в assets — из ChatGPT.
ROOT = Path(__file__).resolve().parent.parent / "assets_code"
PREVIEW = 3

OUT = (26, 28, 44)          # контур персонажей
C = {
    "hat": (40, 44, 66), "hat_hi": (76, 84, 120),
    "gold": (255, 205, 96), "gold_dk": (196, 132, 40), "gold_hi": (255, 240, 170),
    "red": (196, 52, 64), "red_dk": (128, 30, 48), "red_hi": (232, 96, 96),
    "blue": (56, 88, 196), "blue_dk": (34, 50, 120),
    "skin": (246, 200, 162), "skin_dk": (220, 160, 124), "cheek": (236, 128, 128),
    "white": (246, 246, 250), "white_dk": (196, 206, 224),
    "boot": (36, 36, 48), "boot_hi": (90, 92, 110),
    "fur": (150, 160, 176), "fur_dk": (100, 110, 132), "fur_hi": (196, 204, 216),
    "pink": (240, 160, 180), "pink_dk": (200, 110, 136),
    "eye": (20, 20, 30), "eye_red": (220, 40, 40),
    "wood": (150, 92, 58), "wood_dk": (110, 64, 40), "wood_hi": (178, 118, 76),
    "wood_seam": (78, 46, 30),
    "snow": (244, 248, 255), "snow_sh": (204, 218, 240), "snow_sh2": (170, 190, 222),
    "ice": (120, 196, 240), "ice_dk": (80, 156, 214), "ice_hi": (196, 236, 252),
    "wall": (44, 58, 104), "wall_dk": (30, 40, 76), "wall_hi": (62, 80, 136),
    "green": (52, 150, 84), "green_dk": (30, 100, 64), "green_hi": (96, 192, 110),
    "flame": (255, 140, 60), "flame_hi": (255, 232, 120),
    "coal": (40, 40, 46), "coal_hi": (92, 92, 104),
}


# ---------- инструменты ----------
def canvas(w=32, h=32):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def px(d, pts, col):
    for p in pts:
        d.point(p, fill=C[col] if isinstance(col, str) else col)


def outline(img, col=OUT):
    """Обводит непрозрачные пиксели контуром в 1 px снаружи."""
    w, h = img.size
    src = img.copy()
    a = src.load()
    out = img.load()
    for y in range(h):
        for x in range(w):
            if a[x, y][3] == 0:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and a[nx, ny][3] > 0:
                        out[x, y] = col + (255,)
                        break
    return img


def mirror(img):
    return img.transpose(Image.FLIP_LEFT_RIGHT)


def shift(img, dx=0, dy=0):
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.paste(img, (dx, dy), img)
    return out


# ---------- Щелкунчик (32x48: стоит на клетке, голова заходит на клетку выше) ----------
NW, NH = 32, 48


def nut_hat(d, x0, side=False):
    d.ellipse([x0 + 4, 0, x0 + 8, 4], fill=C["red"])               # султан
    px(d, [(x0 + 5, 1)], "red_hi")
    d.rectangle([x0, 3, x0 + 11, 13], fill=C["hat"])
    d.line([x0 + 1, 4, x0 + 1, 12], fill=C["hat_hi"])
    d.line([x0, 3, x0 + 11, 3], fill=C["gold"])
    if side:
        d.rectangle([x0 + 7, 5, x0 + 10, 10], fill=C["gold"]); px(d, [(x0 + 8, 6)], "gold_hi")
        d.rectangle([x0 + 9, 12, x0 + 14, 13], fill=C["boot"])     # козырёк
    else:
        d.rectangle([x0 + 3, 5, x0 + 8, 10], fill=C["gold"])       # кокарда
        d.rectangle([x0 + 4, 6, x0 + 7, 9], fill=C["gold_dk"])
        px(d, [(x0 + 4, 6), (x0 + 5, 6)], "gold_hi")
        d.rectangle([x0 - 1, 12, x0 + 12, 13], fill=C["boot"])     # козырёк
    d.line([x0, 11, x0 + 11, 11], fill=C["gold"])


def nut_face_front(d):
    d.rectangle([10, 14, 21, 23], fill=C["skin"])
    d.line([21, 14, 21, 21], fill=C["skin_dk"])
    d.line([11, 15, 13, 15], fill=C["hat"]); d.line([18, 15, 20, 15], fill=C["hat"])   # брови
    d.rectangle([12, 16, 13, 18], fill=C["eye"]); d.rectangle([18, 16, 19, 18], fill=C["eye"])
    px(d, [(12, 16), (18, 16)], (255, 255, 255))
    d.rectangle([11, 19, 12, 19], fill=C["cheek"]); d.rectangle([19, 19, 20, 19], fill=C["cheek"])
    d.rectangle([15, 17, 16, 19], fill=C["skin_dk"])                # нос
    d.rectangle([11, 20, 20, 21], fill=C["white"])                  # усы
    px(d, [(10, 21), (21, 21)], "white")
    d.rectangle([10, 22, 21, 27], fill=C["white"])                  # борода
    d.line([11, 27, 20, 27], fill=C["white_dk"]); d.line([10, 26, 10, 26], fill=C["white_dk"])
    d.rectangle([13, 22, 18, 23], fill=C["red_dk"])                 # рот-щелкун
    d.line([14, 22, 17, 22], fill=C["white"])                       # зубы


def nut_face_back(d):
    d.rectangle([10, 14, 21, 23], fill=C["hat"])
    d.line([11, 15, 11, 22], fill=C["hat_hi"])
    d.rectangle([12, 22, 19, 24], fill=C["white"])                  # кончик косички-бороды не виден, воротник


def nut_face_right(d):
    d.rectangle([12, 14, 22, 23], fill=C["skin"])
    d.rectangle([11, 14, 14, 22], fill=C["hat"])                    # волосы
    d.line([18, 15, 20, 15], fill=C["hat"])
    d.rectangle([19, 16, 20, 18], fill=C["eye"]); px(d, [(19, 16)], (255, 255, 255))
    d.rectangle([17, 19, 18, 19], fill=C["cheek"])
    d.rectangle([23, 17, 23, 19], fill=C["skin_dk"])                # нос
    d.rectangle([17, 20, 23, 21], fill=C["white"])
    d.rectangle([14, 22, 22, 27], fill=C["white"])
    d.line([15, 27, 22, 27], fill=C["white_dk"])
    d.rectangle([19, 22, 22, 23], fill=C["red_dk"])


def nut_body_front(d, back=False):
    d.rectangle([8, 24, 23, 36], fill=C["red"])
    d.rectangle([21, 24, 23, 36], fill=C["red_dk"])
    d.line([8, 24, 8, 35], fill=C["red_hi"])
    d.polygon([(8, 36), (11, 36), (11, 39), (8, 38)], fill=C["red_dk"])     # фалды
    d.polygon([(20, 36), (23, 36), (23, 38), (20, 39)], fill=C["red_dk"])
    d.rectangle([8, 33, 23, 34], fill=C["white"])                   # ремень
    d.rectangle([14, 33, 17, 34], fill=C["gold"])
    if not back:
        d.rectangle([12, 24, 19, 25], fill=C["gold_dk"])            # воротник
        for i in range(10):                                          # перевязь
            d.rectangle([9 + i * 1.3, 25 + i * 0.8, 10 + i * 1.3, 26 + i * 0.8], fill=C["white"])
        for y in (27, 30):
            px(d, [(13, y), (18, y)], "gold")
            px(d, [(13, y + 1), (18, y + 1)], "gold_dk")
    for x0 in (4, 21):                                               # эполеты с бахромой
        d.rectangle([x0, 23, x0 + 6, 25], fill=C["gold"])
        d.line([x0, 23, x0 + 6, 23], fill=C["gold_hi"])
        px(d, [(x0, 26), (x0 + 2, 26), (x0 + 4, 26), (x0 + 6, 26)], "gold_dk")
    d.rectangle([4, 27, 7, 35], fill=C["red"]); d.line([4, 27, 4, 35], fill=C["red_hi"])
    d.rectangle([4, 35, 7, 37], fill=C["white"])
    d.rectangle([24, 27, 27, 35], fill=C["red_dk"])
    d.rectangle([24, 35, 27, 37], fill=C["white"])


def nut_body_side(d, throw=False):
    d.rectangle([11, 24, 21, 36], fill=C["red"])
    d.rectangle([11, 24, 13, 36], fill=C["red_dk"])
    d.polygon([(11, 36), (14, 36), (13, 40), (10, 39)], fill=C["red_dk"])
    d.rectangle([11, 33, 21, 34], fill=C["white"])
    for y in (27, 30):
        px(d, [(19, y)], "gold"); px(d, [(19, y + 1)], "gold_dk")
    d.rectangle([12, 23, 18, 25], fill=C["gold"]); d.line([12, 23, 18, 23], fill=C["gold_hi"])
    if throw:
        d.rectangle([17, 27, 28, 29], fill=C["red"]); d.line([17, 29, 28, 29], fill=C["red_dk"])
        d.rectangle([28, 26, 31, 29], fill=C["white"])
    else:
        d.rectangle([14, 27, 17, 35], fill=C["red_hi"]); d.line([17, 27, 17, 35], fill=C["red"])
        d.rectangle([14, 35, 17, 37], fill=C["white"])


def nut_legs(d, step, side=False):
    if side:
        if step == 0:
            d.rectangle([13, 37, 19, 43], fill=C["blue"]); d.line([18, 37, 18, 43], fill=C["blue_dk"])
            d.line([16, 37, 16, 42], fill=C["white_dk"])
            d.rectangle([12, 43, 21, 46], fill=C["boot"]); d.line([13, 43, 16, 43], fill=C["boot_hi"])
        else:
            d.polygon([(11, 37), (15, 37), (13, 43), (9, 43)], fill=C["blue"])
            d.polygon([(16, 37), (20, 37), (22, 43), (18, 43)], fill=C["blue_dk"])
            d.rectangle([7, 43, 14, 46], fill=C["boot"]); d.rectangle([17, 43, 24, 46], fill=C["boot"])
            px(d, [(8, 43), (18, 43)], "boot_hi")
        return
    for x0, lift in ((10, 0), (17, 1 if step else 0)):
        d.rectangle([x0, 37, x0 + 4, 43 - lift], fill=C["blue"])
        d.line([x0 + 4, 37, x0 + 4, 43 - lift], fill=C["blue_dk"])
        d.line([x0 + 2, 37, x0 + 2, 42 - lift], fill=C["white_dk"])   # лампас
        d.rectangle([x0 - 1, 43 - lift, x0 + 5, 46 - lift], fill=C["boot"])
        d.line([x0, 43 - lift, x0 + 2, 43 - lift], fill=C["boot_hi"])


def nutcracker_frame(view, step=0, throw=False):
    img, d = canvas(NW, NH)
    if view == "right":
        nut_legs(d, step, side=True)
        nut_body_side(d, throw)
        nut_face_right(d)
        nut_hat(d, 11, side=True)
    else:
        nut_legs(d, step)
        nut_body_front(d, back=(view == "up"))
        (nut_face_back if view == "up" else nut_face_front)(d)
        nut_hat(d, 10)
    return outline(img)


def nutcracker():
    down = [nutcracker_frame("down", s) for s in (0, 1)]
    up = [nutcracker_frame("up", s) for s in (0, 1)]
    right = [nutcracker_frame("right", s) for s in (0, 1)]
    throw = nutcracker_frame("right", 0, throw=True)
    return {"down": down, "up": up, "right": right, "left": [mirror(f) for f in right],
            "throw_right": [throw], "throw_left": [mirror(throw)]}


# ---------- Мыши ----------
def mouse_side(step=0):
    img, d = canvas()
    # хвост
    tail = [(5, 23), (4, 22), (3, 21), (2, 19), (2, 17), (3, 15), (4, 14)]
    for i, p in enumerate(tail):
        d.point(p, fill=C["pink_dk"]); d.point((p[0], p[1] + 1), fill=C["pink"])
    # тело
    d.ellipse([5, 13, 25, 29], fill=C["fur"])
    d.ellipse([7, 14, 21, 22], fill=C["fur_hi"])
    d.ellipse([9, 21, 22, 29], fill=C["fur_dk"])
    d.ellipse([12, 20, 22, 28], fill=C["white_dk"])               # животик
    # голова
    d.ellipse([16, 8, 30, 22], fill=C["fur"])
    d.ellipse([18, 9, 26, 15], fill=C["fur_hi"])
    d.polygon([(26, 13), (31, 17), (26, 20)], fill=C["fur"])       # мордочка
    px(d, [(31, 16), (31, 17), (30, 16)], "pink")                  # нос
    # ухо
    d.ellipse([15, 1, 25, 11], fill=C["fur"])
    d.ellipse([17, 3, 23, 9], fill=C["pink"])
    # глаз
    d.rectangle([24, 12, 25, 14], fill=C["eye"]); px(d, [(24, 12)], (255, 255, 255))
    # лапки
    feet = [(10, 28), (19, 28)] if step == 0 else [(8, 28), (21, 28)]
    for fx, fy in feet:
        d.rectangle([fx, fy, fx + 3, fy + 1], fill=C["pink_dk"])
    img = outline(img)
    d = ImageDraw.Draw(img)
    d.line([26, 18, 29, 21], fill=C["fur_hi"]); d.line([27, 17, 30, 19], fill=C["fur_hi"])
    return img


def mouse_front():
    img, d = canvas()
    d.ellipse([3, 2, 14, 13], fill=C["fur"]); d.ellipse([5, 4, 12, 11], fill=C["pink"])
    d.ellipse([17, 2, 28, 13], fill=C["fur"]); d.ellipse([19, 4, 26, 11], fill=C["pink"])
    d.ellipse([8, 15, 23, 30], fill=C["fur_dk"])
    d.ellipse([11, 18, 20, 29], fill=C["white_dk"])
    d.ellipse([7, 6, 24, 21], fill=C["fur"])
    d.ellipse([9, 7, 18, 13], fill=C["fur_hi"])
    d.rectangle([11, 11, 12, 13], fill=C["eye"]); d.rectangle([19, 11, 20, 13], fill=C["eye"])
    px(d, [(11, 11), (19, 11)], (255, 255, 255))
    d.rectangle([15, 16, 16, 17], fill=C["pink"])
    d.rectangle([10, 28, 13, 29], fill=C["pink_dk"]); d.rectangle([18, 28, 21, 29], fill=C["pink_dk"])
    img = outline(img)
    d = ImageDraw.Draw(img)
    for y in (16, 18):
        d.line([9, y, 12, y - 1], fill=C["fur_hi"]); d.line([19, y - 1, 22, y], fill=C["fur_hi"])
    return img


def add_torch(img):
    img = img.copy()
    d = ImageDraw.Draw(img)
    d.line([9, 7, 9, 18], fill=C["wood_dk"]); d.line([10, 7, 10, 18], fill=C["wood"])
    d.ellipse([6, 0, 13, 8], fill=C["flame"])
    d.ellipse([8, 2, 11, 7], fill=C["flame_hi"])
    return img


def mouse_king():
    img, d = canvas(48, 48)
    # мантия
    d.polygon([(10, 22), (38, 22), (44, 46), (4, 46)], fill=C["red"])
    d.polygon([(30, 22), (38, 22), (44, 46), (34, 46)], fill=C["red_dk"])
    d.line([10, 22, 4, 46], fill=C["red_hi"])
    d.rectangle([4, 43, 44, 46], fill=C["white"])                  # горностай
    for x in range(7, 44, 5):
        px(d, [(x, 44)], "eye")
    d.rectangle([12, 20, 36, 24], fill=C["white"])
    for x in range(14, 36, 5):
        px(d, [(x, 22)], "eye")
    # тело и живот
    d.ellipse([15, 22, 33, 42], fill=C["fur"])
    d.ellipse([19, 26, 29, 40], fill=C["white_dk"])
    # уши
    d.ellipse([6, 4, 18, 16], fill=C["fur"]); d.ellipse([8, 6, 16, 14], fill=C["pink"])
    d.ellipse([30, 4, 42, 16], fill=C["fur"]); d.ellipse([32, 6, 40, 14], fill=C["pink"])
    # голова
    d.ellipse([13, 8, 35, 26], fill=C["fur"])
    d.ellipse([16, 9, 27, 16], fill=C["fur_hi"])
    d.polygon([(17, 14), (22, 16), (17, 17)], fill=C["eye"])        # злые брови-глаза
    d.polygon([(31, 14), (26, 16), (31, 17)], fill=C["eye"])
    px(d, [(19, 16), (29, 16)], "eye_red")
    d.rectangle([23, 19, 25, 20], fill=C["pink"])
    d.line([21, 23, 27, 23], fill=C["eye"])
    px(d, [(22, 24), (26, 24)], "white")                           # клычки
    # корона
    d.rectangle([15, 4, 33, 9], fill=C["gold"])
    d.polygon([(15, 4), (17, 0), (19, 4)], fill=C["gold"])
    d.polygon([(22, 4), (24, 0), (26, 4)], fill=C["gold"])
    d.polygon([(29, 4), (31, 0), (33, 4)], fill=C["gold"])
    d.line([15, 9, 33, 9], fill=C["gold_dk"])
    px(d, [(19, 6), (29, 6)], "red"); d.rectangle([23, 5, 25, 7], fill=C["blue"])
    px(d, [(16, 5), (24, 1)], "gold_hi")
    # лапы с подарком
    d.rectangle([20, 30, 30, 38], fill=C["green"]); d.rectangle([24, 30, 26, 38], fill=C["gold"])
    d.ellipse([16, 30, 21, 35], fill=C["fur"]); d.ellipse([29, 30, 34, 35], fill=C["fur"])
    return outline(img)


# ---------- Предметы ----------
def gift(main, dark, hi):
    img, d = canvas()
    d.rectangle([5, 12, 26, 29], fill=C[main])
    d.rectangle([21, 12, 26, 29], fill=C[dark])
    d.line([5, 12, 5, 29], fill=C[hi])
    d.rectangle([4, 9, 27, 13], fill=C[main])                       # крышка
    d.rectangle([22, 9, 27, 13], fill=C[dark])
    d.line([4, 13, 27, 13], fill=C[dark])
    d.rectangle([14, 9, 17, 29], fill=C["gold"]); d.line([17, 9, 17, 29], fill=C["gold_dk"])
    d.ellipse([7, 2, 16, 10], fill=C["gold"]); d.ellipse([10, 4, 14, 8], fill=C["gold_dk"])
    d.ellipse([15, 2, 24, 10], fill=C["gold"]); d.ellipse([17, 4, 21, 8], fill=C["gold_dk"])
    d.rectangle([14, 6, 17, 9], fill=C["gold_hi"])
    return outline(img)


def snowball(r, size=32):
    img, d = canvas(size, size)
    c = size / 2 - 0.5
    d.ellipse([c - r, c - r, c + r, c + r], fill=C["snow"])
    d.chord([c - r, c - r, c + r, c + r], 20, 200, fill=C["snow_sh"])
    d.ellipse([c - r * 0.85, c - r * 0.95, c + r * 0.55, c + r * 0.45], fill=C["snow"])
    hx, hy = int(c - r * 0.45), int(c - r * 0.5)
    d.rectangle([hx, hy, hx + max(1, int(r * 0.25)), hy + max(1, int(r * 0.2))], fill=(255, 255, 255))
    if r > 8:
        for a in (0.5, 2.0, 3.6, 5.0):
            px(d, [(int(c + r * 0.6 * math.cos(a)), int(c + r * 0.6 * math.sin(a)))], "snow_sh2")
    return outline(img, C["snow_sh2"])


def snow_block(stage):
    img, d = canvas()
    top = [1, 8, 16][stage]
    d.rounded_rectangle([1, top, 30, 30], radius=4, fill=C["snow_sh2"])
    d.rounded_rectangle([2, top, 29, 26], radius=4, fill=C["snow"])
    d.rounded_rectangle([2, top + (26 - top) * 2 // 3, 29, 28], radius=3, fill=C["snow_sh"])
    d.line([5, top + 2, 15, top + 2], fill=(255, 255, 255))
    px(d, [(4, top + 3), (22, top + 5), (9, top + 8)], (255, 255, 255))
    if stage >= 1:
        for x in (6, 15, 24):
            d.line([x, 28, x, 31], fill=C["ice"])
    if stage == 2:
        d.ellipse([0, 27, 31, 31], fill=C["ice_hi"])
        d.rounded_rectangle([3, top, 28, 27], radius=4, fill=C["snow"])
    return img


def terricon():
    img, d = canvas()
    d.polygon([(1, 30), (15, 3), (17, 3), (31, 30)], fill=C["snow"])
    d.polygon([(16, 4), (31, 30), (19, 30)], fill=C["snow_sh"])
    d.line([1, 30, 31, 30], fill=C["snow_sh2"])
    for x, y in ((12, 22), (20, 25), (9, 27), (24, 28)):              # уголь — Караганда
        d.rectangle([x, y, x + 2, y + 1], fill=C["coal"]); px(d, [(x, y)], "coal_hi")
    px(d, [(13, 10), (10, 18), (16, 15)], (255, 255, 255))
    return outline(img, C["snow_sh2"])


def tree():
    img, d = canvas(64, 96)
    d.rectangle([28, 80, 35, 92], fill=C["wood"]); d.rectangle([33, 80, 35, 92], fill=C["wood_dk"])
    tiers = [(8, 34, 14), (22, 52, 20), (36, 70, 26), (50, 84, 30)]
    for top, bottom, half in tiers:
        pts = [(32, top)]
        for i in range(7):                                           # зубчатый край
            t = (i + 1) / 7
            pts.append((32 + half * t + (2 if i % 2 else 0), top + (bottom - top) * t))
        pts += [(32 - half - 2, bottom)]
        for i in range(6, -1, -1):
            t = (i + 1) / 7
            pts.append((32 - half * t - (2 if i % 2 else 0), top + (bottom - top) * t))
        d.polygon(pts, fill=C["green"])
        d.polygon([(32, top + 2), (32 + half, bottom), (36, bottom)], fill=C["green_dk"])
        d.line([32, top + 3, 32 - half // 2, top + (bottom - top) // 2], fill=C["green_hi"])
    for (y, half) in ((28, 10), (46, 16), (64, 22), (78, 26)):        # гирлянда
        for x in range(32 - half, 32 + half, 2):
            yy = y + int(3 * math.sin((x - 32) / half * math.pi))
            px(d, [(x, yy)], "gold")
    rnd = random.Random(3)
    for _ in range(22):
        y = rnd.randrange(16, 82)
        half = 4 + (y - 8) * 0.36
        x = int(32 + rnd.uniform(-half + 3, half - 3))
        col = rnd.choice(["red", "blue", "gold"])
        d.ellipse([x - 1, y - 1, x + 1, y + 1], fill=C[col]); px(d, [(x - 1, y - 1)], (255, 255, 255))
    star = []
    for i in range(10):
        r = 8 if i % 2 == 0 else 3.5
        a = -math.pi / 2 + i * math.pi / 5
        star.append((32 + r * math.cos(a), 9 + r * math.sin(a)))
    d.polygon(star, fill=C["gold"]); px(d, [(31, 6), (30, 8)], "gold_hi")
    return outline(img)


# ---------- Тайлы ----------
def floor_tile(seed=0):
    rnd = random.Random(seed)
    img, d = canvas()
    for row in range(4):
        y0 = row * 8
        tone = ["wood", "wood_hi", "wood", "wood_dk"][(row + seed) % 4]
        d.rectangle([0, y0, 31, y0 + 7], fill=C[tone])
        d.line([0, y0 + 7, 31, y0 + 7], fill=C["wood_seam"])
        d.line([0, y0, 31, y0], fill=C["wood_hi"] if tone != "wood_hi" else C["wood"])
        joint = (row * 11 + seed * 7) % 32
        d.line([joint, y0, joint, y0 + 6], fill=C["wood_seam"])
        for _ in range(2):
            gx = rnd.randrange(32); gy = y0 + rnd.randrange(2, 6)
            d.line([gx, gy, min(31, gx + rnd.randrange(3, 8)), gy], fill=C["wood_dk"])
    return img


def snow_tile(seed=1):
    rnd = random.Random(seed)
    img, d = canvas()
    d.rectangle([0, 0, 31, 31], fill=C["snow"])
    for _ in range(2):
        x, y = rnd.randrange(4, 28), rnd.randrange(4, 28)
        for _ in range(10):
            px(d, [(x + rnd.randrange(-4, 5), y + rnd.randrange(-2, 3))], "snow_sh")
    for _ in range(5):
        px(d, [(rnd.randrange(32), rnd.randrange(32))], (255, 255, 255))
    for _ in range(4):
        px(d, [(rnd.randrange(32), rnd.randrange(32))], "snow_sh2")
    return img


def ice_tile():
    img, d = canvas()
    d.rectangle([0, 0, 31, 31], fill=C["ice"])
    d.rectangle([0, 0, 31, 31], outline=C["ice_dk"])
    d.line([1, 1, 30, 1], fill=C["ice_hi"]); d.line([1, 1, 1, 30], fill=C["ice_hi"])
    for off in (4, 12, 20):
        d.line([off, 24, off + 8, 16], fill=C["ice_hi"])
        d.line([off + 1, 24, off + 9, 16], fill=C["ice_hi"])
    d.line([18, 6, 24, 10], fill=C["ice_dk"]); d.line([24, 10, 27, 9], fill=C["ice_dk"])
    d.rectangle([5, 5, 7, 6], fill=(255, 255, 255)); px(d, [(9, 5)], (255, 255, 255))
    return img


def wall_tile():
    img, d = canvas()
    d.rectangle([0, 0, 31, 31], fill=C["wall"])
    for x in (0, 8, 16, 24):
        d.line([x, 0, x, 31], fill=C["wall_dk"]); d.line([x + 1, 0, x + 1, 31], fill=C["wall_hi"])
    d.rectangle([0, 27, 31, 31], fill=C["wood_dk"]); d.line([0, 27, 31, 27], fill=C["wood_hi"])
    d.rectangle([0, 0, 31, 4], fill=C["snow"])
    for x in range(0, 32, 6):
        d.ellipse([x, 2, x + 5, 7], fill=C["snow"])
    d.line([0, 7, 31, 7], fill=C["snow_sh"])
    return img


def mouse_hole():
    img = wall_tile()
    d = ImageDraw.Draw(img)
    d.pieslice([6, 12, 25, 40], 180, 360, fill=C["wood_seam"])
    d.pieslice([8, 14, 23, 40], 180, 360, fill=(12, 12, 20))
    d.rectangle([6, 26, 25, 31], fill=(12, 12, 20))
    d.rectangle([5, 29, 26, 31], fill=C["wood_dk"])
    px(d, [(12, 22), (13, 22), (18, 22), (19, 22)], "flame_hi")      # глаза в темноте
    return img


# ---------- Иконки ----------
def icon_snowflake():
    img, d = canvas()
    for a in range(6):
        ang = a * math.pi / 3
        x2, y2 = 16 + 13 * math.cos(ang), 16 + 13 * math.sin(ang)
        d.line([16, 16, x2, y2], fill=C["ice_hi"], width=2)
        for t in (0.55, 0.8):
            bx, by = 16 + 13 * t * math.cos(ang), 16 + 13 * t * math.sin(ang)
            for s in (-1, 1):
                b2 = ang + s * 0.7
                d.line([bx, by, bx + 4 * math.cos(b2), by + 4 * math.sin(b2)], fill=C["ice_hi"])
    d.ellipse([13, 13, 19, 19], fill=(255, 255, 255))
    return img


def icon_clock():
    img, d = canvas()
    d.ellipse([3, 3, 28, 28], fill=C["white"], outline=C["blue"], width=3)
    d.line([16, 16, 16, 8], fill=OUT, width=2); d.line([16, 16, 22, 16], fill=OUT, width=2)
    for a in range(12):
        ang = a * math.pi / 6
        px(d, [(int(16 + 10 * math.cos(ang)), int(16 + 10 * math.sin(ang)))], "blue_dk")
    return img


def icon_crown():
    img, d = canvas()
    d.polygon([(3, 26), (3, 10), (9, 18), (16, 6), (23, 18), (29, 10), (29, 26)], fill=C["gold"])
    d.rectangle([3, 22, 29, 26], fill=C["gold_dk"])
    d.ellipse([14, 14, 18, 18], fill=C["red"]); d.ellipse([6, 18, 9, 21], fill=C["blue"])
    d.ellipse([23, 18, 26, 21], fill=C["blue"])
    px(d, [(16, 6), (4, 11), (28, 11)], "gold_hi")
    return outline(img)


def icon_star():
    img, d = canvas()
    pts = []
    for i in range(10):
        r = 14 if i % 2 == 0 else 6
        a = -math.pi / 2 + i * math.pi / 5
        pts.append((16 + r * math.cos(a), 17 + r * math.sin(a)))
    d.polygon(pts, fill=C["gold"])
    d.polygon([pts[0], pts[1], (16, 17), pts[9]], fill=C["gold_hi"])
    return outline(img, C["gold_dk"])


def portrait(img, box):
    return img.crop(box).resize((32, 32), Image.NEAREST)


# ---------- Сборка ----------
def save(img, rel):
    path = ROOT / rel
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path)


def sheet(frames):
    out = Image.new("RGBA", (sum(f.width for f in frames), max(f.height for f in frames)))
    x = 0
    for f in frames:
        out.paste(f, (x, 0)); x += f.width
    return out


def build():
    for old in ROOT.rglob("*.png"):
        old.unlink()
    items = []

    nut = nutcracker()
    for name, frames in nut.items():
        save(sheet(frames), f"characters/nutcracker_{name}.png")
        items.append((f"nutcracker_{name}", sheet(frames)))

    side = [mouse_side(0), mouse_side(1)]
    mice = {
        "mouse_down": [mouse_front()],
        "mouse_right": side,
        "mouse_left": [mirror(f) for f in side],
        "torch_mouse_right": [add_torch(f) for f in side],
        "torch_mouse_left": [mirror(add_torch(f)) for f in side],
    }
    for name, frames in mice.items():
        save(sheet(frames), f"characters/{name}.png")
        items.append((name, sheet(frames)))

    king = mouse_king()
    save(king, "characters/mouse_king.png")
    items.append(("mouse_king (48x48)", king))

    objects = {
        "gift_red": gift("red", "red_dk", "red_hi"),
        "gift_green": gift("green", "green_dk", "green_hi"),
        "gift_blue": gift("blue", "blue_dk", "ice"),
        "snowball": snowball(4),
        "snowball_rolling": snowball(13),
        "snow_block_0": snow_block(0),
        "snow_block_1": snow_block(1),
        "snow_block_2": snow_block(2),
        "terricon": terricon(),
        "tree": tree(),
    }
    for name, img in objects.items():
        save(img, f"objects/{name}.png")
        items.append((name + (" (64x96)" if name == "tree" else ""), img))

    tiles = {
        "floor": floor_tile(0), "floor_alt": floor_tile(1),
        "snow": snow_tile(1), "snow_alt": snow_tile(7),
        "ice": ice_tile(), "wall": wall_tile(), "mouse_hole": mouse_hole(),
    }
    for name, img in tiles.items():
        save(img, f"tiles/{name}.png")
        items.append((name, img))

    icons = {
        "icon_snowflake": icon_snowflake(), "icon_clock": icon_clock(),
        "icon_crown": icon_crown(), "icon_star": icon_star(),
        "portrait_nutcracker": portrait(nut["down"][0], (4, 2, 28, 26)),
        "portrait_mouse_king": portrait(king, (6, 0, 42, 30)),
    }
    for name, img in icons.items():
        save(img, f"ui/{name}.png")
        items.append((name, img))

    make_preview(items)
    make_scene(nut, mice, king, tiles, objects)


def make_preview(items):
    font = ImageFont.load_default()
    cols, cw, rh, pad = 4, 230, 150, 12
    rows = math.ceil(len(items) / cols)
    out = Image.new("RGBA", (cols * cw + pad, rows * rh + pad), (30, 34, 56, 255))
    d = ImageDraw.Draw(out)
    for i, (label, img) in enumerate(items):
        x, y = (i % cols) * cw + pad, (i // cols) * rh + pad
        k = min(PREVIEW, (rh - 24) / img.height, (cw - 20) / img.width)
        big = img.resize((int(img.width * k), int(img.height * k)), Image.NEAREST)
        out.alpha_composite(big, (x, y))
        d.text((x, y + big.height + 4), label, fill=(230, 230, 240), font=font)
    out.save(ROOT / "preview_all_sprites.png")


def make_scene(nut, mice, king, tiles, objects):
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
    T = 32
    cv = Image.new("RGBA", (len(lvl[0]) * T, len(lvl) * T), (0, 0, 0, 255))
    for y, row in enumerate(lvl):
        for x, ch in enumerate(row):
            base = {"W": tiles["wall"], "H": tiles["mouse_hole"], "I": tiles["ice"],
                    "S": tiles["snow"]}.get(ch, tiles["floor_alt" if (x + y) % 3 == 0 else "floor"])
            cv.alpha_composite(base, (x * T, y * T))
            if ch == "B":
                cv.alpha_composite(objects["snow_block_0"], (x * T, y * T))
            if ch == "M":
                cv.alpha_composite(objects["terricon"], (x * T, y * T))
    cv.alpha_composite(objects["tree"], (6 * T, 1 * T - 8))
    for gx, gy, g in ((5, 4, "gift_red"), (8, 4, "gift_green"), (6, 4, "gift_blue"), (7, 4, "gift_red")):
        cv.alpha_composite(objects[g], (gx * T + (8 if gx in (6, 7) else 0), gy * T + 8))
    cv.alpha_composite(nut["throw_right"][0], (2 * T, 7 * T - 16))
    cv.alpha_composite(objects["snowball"], (3 * T + 8, 7 * T - 6))
    cv.alpha_composite(mice["mouse_left"][0], (4 * T + 8, 7 * T))
    cv.alpha_composite(mice["torch_mouse_left"][0], (11 * T, 1 * T))
    cv.alpha_composite(mice["mouse_down"][0], (3 * T, 1 * T))
    cv.alpha_composite(objects["snowball_rolling"], (11 * T, 3 * T))
    cv.alpha_composite(mice["mouse_left"][1], (12 * T, 5 * T))
    cv.alpha_composite(mice["mouse_left"][0], (9 * T, 6 * T))
    cv.alpha_composite(king, (9 * T, 1 * T + 4))
    big = cv.resize((cv.width * 2, cv.height * 2), Image.NEAREST)
    big.save(ROOT / "preview_level_mockup.png")


if __name__ == "__main__":
    build()
    print("готово:", ROOT)
