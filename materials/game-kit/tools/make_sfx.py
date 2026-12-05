"""8-битные звуки-заглушки для «Щелкунчик: Снежная оборона».

Синтез простыми волнами и шумом, как в старых приставках. Имена файлов
совпадают с таблицей «события → звук» в docs/ПОЛНЫЙ_ЦИКЛ_ИГРЫ.md.
Запуск: python make_sfx.py  ->  ../sfx/*.wav
"""
import wave
from pathlib import Path

import numpy as np

RATE = 22050
OUT = Path(__file__).resolve().parent.parent / "sfx"
rng = np.random.default_rng(7)


def env(n, attack=0.005, release=0.5):
    """Огибающая: быстрая атака, затухание к концу (release — доля длины)."""
    e = np.ones(n)
    a = max(1, int(attack * RATE))
    e[:a] = np.linspace(0, 1, a)
    r = max(1, int(n * release))
    e[-r:] *= np.linspace(1, 0, r)
    return e


# стиль варианта: a — как есть, b — мягкий (треугольник, ниже, глуше), c — ретро-резкий (выше, узкий импульс, 4 бита)
STYLES = {
    "a": {"pitch": 1.0, "soft": False, "crush": False},
    "b": {"pitch": 0.85, "soft": True, "crush": False},
    "c": {"pitch": 1.2, "soft": False, "crush": True},
}
STYLE = dict(STYLES["a"])


def tone(f0, f1, dur, wave_="square", duty=0.5, vol=0.5, release=0.6, vibrato=0.0):
    f0, f1 = f0 * STYLE["pitch"], f1 * STYLE["pitch"]
    if STYLE["soft"]:
        wave_ = "tri" if wave_ == "square" else wave_
        release = min(0.95, release * 1.3)
    if STYLE["crush"] and wave_ == "square":
        duty = 0.125
    n = int(dur * RATE)
    t = np.arange(n) / RATE
    freq = np.geomspace(f0, f1, n) if f0 != f1 else np.full(n, float(f0))
    if vibrato:
        freq = freq * (1 + vibrato * np.sin(2 * np.pi * 9 * t))
    phase = np.cumsum(freq) / RATE % 1.0
    if wave_ == "square":
        s = np.where(phase < duty, 1.0, -1.0)
    elif wave_ == "tri":
        s = 4 * np.abs(phase - 0.5) - 1
    else:
        s = np.sin(2 * np.pi * phase)
    return s * env(n, release=release) * vol


def noise(dur, vol=0.5, smooth=0.0, release=0.8, attack=0.002):
    """Шум; smooth 0..0.99 — чем больше, тем глуше (низкочастотный фильтр)."""
    if STYLE["soft"]:
        smooth = min(0.95, smooth + 0.3)
    n = int(dur * RATE)
    s = rng.uniform(-1, 1, n)
    if smooth:
        out = np.empty(n)
        acc = 0.0
        for i in range(n):
            acc = smooth * acc + (1 - smooth) * s[i]
            out[i] = acc
        s = out / (np.max(np.abs(out)) + 1e-9)
    return s * env(n, attack=attack, release=release) * vol


def notes(seq, dur, wave_="square", vol=0.4, gap=0.0, duty=0.5, release=0.5):
    """seq — частоты нот подряд (0 = пауза)."""
    parts = []
    for f in seq:
        parts.append(tone(f, f, dur, wave_, duty, vol, release) if f else np.zeros(int(dur * RATE)))
        if gap:
            parts.append(np.zeros(int(gap * RATE)))
    return np.concatenate(parts)


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def cat(*parts):
    return np.concatenate(parts)


# ноты (Гц)
C4, D4, E4, F4, G4, A4, B4 = 262, 294, 330, 349, 392, 440, 494
C5, D5, E5, F5, G5, A5, B5, C6 = 523, 587, 659, 698, 784, 880, 988, 1047

SOUNDS = {
    "ui_click": lambda: tone(1200, 900, 0.04, duty=0.25, vol=0.3),
    "ui_start": lambda: notes([C5, E5, G5, C6], 0.07, vol=0.35),
    "countdown_beep": lambda: tone(660, 660, 0.12, duty=0.5, vol=0.35, release=0.3),
    "countdown_go": lambda: tone(990, 990, 0.35, duty=0.5, vol=0.4, release=0.5),
    "snow_collect": lambda: mix(noise(0.08, 0.25, 0.6), tone(900, 1500, 0.08, "tri", vol=0.25)),
    "terricon_scoop": lambda: mix(noise(0.12, 0.35, 0.8, release=0.6), tone(300, 500, 0.12, "tri", vol=0.2)),
    "no_snow": lambda: tone(140, 120, 0.25, duty=0.3, vol=0.35, release=0.2),
    "snowball_throw": lambda: noise(0.18, 0.35, 0.5, release=0.9, attack=0.03),
    "snowball_hit": lambda: mix(noise(0.12, 0.5, 0.85), tone(220, 90, 0.1, "tri", vol=0.4)),
    "snowball_splat": lambda: noise(0.1, 0.4, 0.75),
    "mouse_squeak": lambda: tone(1800, 2600, 0.09, "sine", vol=0.3, vibrato=0.04),
    "block_place": lambda: mix(noise(0.15, 0.55, 0.9), tone(160, 80, 0.12, "tri", vol=0.4)),
    "block_melt": lambda: cat(tone(1400, 700, 0.06, "sine", vol=0.25), np.zeros(1500),
                              tone(1200, 600, 0.06, "sine", vol=0.2)),
    "ball_roll": lambda: mix(noise(0.6, 0.45, 0.97, release=0.3, attack=0.05),
                             tone(70, 60, 0.6, "tri", vol=0.25, release=0.3)),
    "combo": lambda: notes([E5, G5, B5, E5 * 2], 0.05, duty=0.25, vol=0.3),
    "ice_slide": lambda: noise(0.4, 0.25, 0.3, release=0.7, attack=0.05),
    "mouse_chew": lambda: cat(*[noise(0.03, 0.3, 0.6) for _ in range(3)]),
    "mouse_steal": lambda: notes([E5, C5, A4], 0.08, duty=0.25, vol=0.3),
    "fire_hiss": lambda: noise(0.35, 0.3, 0.1, release=0.6, attack=0.05),
    "timer_tick": lambda: tone(1500, 1500, 0.03, duty=0.5, vol=0.25, release=0.5),
    "whistle": lambda: tone(2200, 2000, 0.45, "sine", vol=0.35, vibrato=0.02, release=0.3),
    "score_tick": lambda: tone(1000, 1000, 0.025, duty=0.25, vol=0.2),
    "star_get": lambda: mix(notes([C6, G5 * 2], 0.07, "tri", vol=0.35), noise(0.15, 0.08, 0.2)),
    "round_win": lambda: notes([C5, E5, G5, C6, 0, G5, C6], 0.09, vol=0.32),
    "round_lose": lambda: notes([G4, F4, E4, D4], 0.14, "tri", vol=0.4),
    "king_laugh": lambda: cat(*[tone(f, f * 0.8, 0.09, duty=0.3, vol=0.35, release=0.4) for f in (330, 300, 270, 240, 210)]),
    "king_hurt": lambda: tone(400, 150, 0.2, duty=0.3, vol=0.4, release=0.4),
    "victory": lambda: notes([C5, C5, G5, G5, A5, A5, G5, 0, F5, E5, D5, C6], 0.1, vol=0.3, gap=0.01),
    "defeat": lambda: notes([C5, B4, A4 * 0.944, G4], 0.22, "tri", vol=0.4, release=0.7),
    "record": lambda: mix(notes([C6, E5 * 2, G5 * 2, C6 * 2], 0.06, "tri", vol=0.3), noise(0.3, 0.06, 0.1)),
}


def write(name, data, folder=OUT):
    data = np.clip(data, -1, 1)
    if STYLE["crush"]:  # «приставочный» звук: реже отсчёты и 16 уровней громкости
        data = np.repeat(data[::3], 3)[:len(data)]
        data = np.round(data * 8) / 8
    pcm = (data * 32000).astype(np.int16)
    folder.mkdir(parents=True, exist_ok=True)
    with wave.open(str(folder / f"{name}.wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())


if __name__ == "__main__":
    import sys
    if len(sys.argv) > 1 and sys.argv[1] == "variants":
        # python make_sfx.py variants -> ../sfx_variants/<звук>_a|b|c.wav для выбора на слух
        folder = OUT.parent / "sfx_variants"
        for key, style in STYLES.items():
            STYLE.update(style)
            for name, make in SOUNDS.items():
                write(f"{name}_{key}", make(), folder)
        STYLE.update(STYLES["a"])
        print(f"{len(SOUNDS)} звуков x {len(STYLES)} варианта -> {folder}")
    else:
        for name, make in SOUNDS.items():
            write(name, make())
        print(f"{len(SOUNDS)} звуков -> {OUT}")
