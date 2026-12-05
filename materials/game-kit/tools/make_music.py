"""Варианты музыки для «Щелкунчик: Снежная оборона» — 8-бит, синтез кодом.

Мелодии — свои, плюс две народные/старые песни в общественном достоянии
(«Jingle Bells», 1857; «We Wish You a Merry Christmas», английская народная).
Каналы как у приставки: две «квадратные» волны (мелодия и аккорды), треугольник (бас), шум (барабаны).

Запуск: python make_music.py  ->  ../music/*.wav
"""
import wave
from pathlib import Path

import numpy as np

RATE = 22050
OUT = Path(__file__).resolve().parent.parent / "music"
rng = np.random.default_rng(3)

NAMES = {"C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4, "F": 5, "F#": 6, "Gb": 6,
         "G": 7, "G#": 8, "Ab": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11}


def freq(note):
    name, octave = note[:-1], int(note[-1])
    midi = 12 * (octave + 1) + NAMES[name]
    return 440.0 * 2 ** ((midi - 69) / 12)


def parse(text):
    """'E5:.5 G5:1 r:1' -> [(нота или None, доли)]"""
    out = []
    for tok in text.split():
        n, d = tok.split(":")
        out.append((None if n == "r" else n, float(d)))
    return out


# ---------- инструменты ----------

def osc(f, n, kind, duty=0.5):
    t = np.arange(n) / RATE
    ph = (f * t) % 1.0
    if kind == "pulse":
        return np.where(ph < duty, 1.0, -1.0)
    if kind == "tri":
        return 4 * np.abs(ph - 0.5) - 1
    return np.sin(2 * np.pi * ph)


def adsr(n, a=0.005, d=0.06, s=0.6, r=0.04):
    e = np.full(n, s)
    na, nd, nr = int(a * RATE), int(d * RATE), int(r * RATE)
    na = max(1, min(na, n)); nd = min(nd, n - na)
    e[:na] = np.linspace(0, 1, na)
    e[na:na + nd] = np.linspace(1, s, nd) if nd > 0 else e[na:na + nd]
    nr = min(nr, n)
    e[-nr:] *= np.linspace(1, 0, nr)
    return e


def render_line(notes, beat, kind, vol, duty=0.5, gate=0.9, env=None, vib=0.0):
    total = int(sum(d for _, d in notes) * beat * RATE)
    out = np.zeros(total + RATE)
    pos = 0
    for n, d in notes:
        length = int(d * beat * RATE)
        if n:
            on = max(1, int(length * gate))
            f = freq(n)
            if vib:
                t = np.arange(on) / RATE
                ph = np.cumsum(f * (1 + vib * np.sin(2 * np.pi * 6 * t) * np.clip(t * 4, 0, 1))) / RATE % 1.0
                s = np.where(ph < duty, 1.0, -1.0) if kind == "pulse" else np.sin(2 * np.pi * ph)
            else:
                s = osc(f, on, kind, duty)
            out[pos:pos + on] += s * (env(on) if env else adsr(on)) * vol
        pos += length
    return out[:total]


def bell_env(n):
    return np.exp(-np.arange(n) / RATE * 3.5) * adsr(n, a=0.002, d=0.0, s=1.0, r=0.02)


def pluck_env(n):
    return np.exp(-np.arange(n) / RATE * 9) * adsr(n, a=0.002, d=0.0, s=1.0, r=0.01)


def drum(kind, vol):
    if kind == "k":
        n = int(0.12 * RATE)
        t = np.arange(n) / RATE
        f = 150 * np.exp(-t * 30) + 45
        return np.sin(2 * np.pi * np.cumsum(f) / RATE) * np.exp(-t * 25) * vol
    if kind == "s":
        n = int(0.12 * RATE)
        return rng.uniform(-1, 1, n) * np.exp(-np.arange(n) / RATE * 28) * vol * 0.7
    n = int(0.03 * RATE)  # hat
    s = rng.uniform(-1, 1, n)
    s = np.diff(s, prepend=0)
    return s * np.exp(-np.arange(n) / RATE * 120) * vol * 0.35


def render_drums(pattern, bars, beat, vol, steps_per_beat=4):
    """pattern — строка на такт: k=бочка, s=малый, h=хэт, .=пусто (16-е доли)."""
    step = beat / steps_per_beat
    total = int(bars * len(pattern) * step * RATE)
    out = np.zeros(total + RATE)
    for b in range(bars):
        for i, ch in enumerate(pattern):
            if ch != ".":
                pos = int((b * len(pattern) + i) * step * RATE)
                d = drum(ch, vol)
                out[pos:pos + len(d)] += d
    return out[:total]


CHORDS = {
    "C": ["C", "E", "G"], "Am": ["A", "C", "E"], "F": ["F", "A", "C"], "G": ["G", "B", "D"],
    "Em": ["E", "G", "B"], "Dm": ["D", "F", "A"], "E": ["E", "G#", "B"], "E7": ["E", "G#", "D"],
    "Bb": ["Bb", "D", "F"], "A": ["A", "C#", "E"], "Gm": ["G", "Bb", "D"], "D": ["D", "F#", "A"],
    "A7": ["A", "C#", "G"], "B7": ["B", "D#", "A"], "D7": ["D", "F#", "C"], "G7": ["G", "B", "F"],
}


def bass_line(chords, beats_per_bar, style, octave=2):
    out = []
    for ch in chords:
        parts = ch.split("/")  # 'F/G' — два аккорда в такте
        each = beats_per_bar / len(parts)
        for p in parts:
            root = CHORDS[p][0]
            fifth = CHORDS[p][2]
            if style == "eighths":
                for i in range(int(each * 2)):
                    out.append((root + str(octave + (i % 2)), 0.5))
            elif style == "walk":
                seq = [root + str(octave), fifth + str(octave), root + str(octave + 1), fifth + str(octave)]
                for i in range(int(each)):
                    out.append((seq[i % 4], 1))
            elif style == "waltz":
                out.append((root + str(octave), each))
            else:  # half
                out.append((root + str(octave), each))
    return out


def arp_line(chords, beats_per_bar, octave=4, rate=0.25, pattern=(0, 1, 2, 1)):
    out = []
    for ch in chords:
        parts = ch.split("/")
        each = beats_per_bar / len(parts)
        for p in parts:
            notes = CHORDS[p]
            for i in range(int(each / rate)):
                k = pattern[i % len(pattern)]
                out.append((notes[k] + str(octave + (1 if k == 0 and i % 8 >= 4 else 0)), rate))
    return out


def stab_line(chords, beats_per_bar, octave=4):
    """Аккорд на слабые доли (2 и 4): «ум-ЧА»."""
    lines = [[], [], []]
    for ch in chords:
        parts = ch.split("/")
        each = beats_per_bar / len(parts)
        for p in parts:
            for i in range(int(each)):
                for v in range(3):
                    lines[v].append((CHORDS[p][v] + str(octave) if i % 2 else None, 1))
    return lines


def echo(x, beat, amount=0.25):
    d = int(beat * 0.75 * RATE)
    y = x.copy()
    y[d:] += x[:-d] * amount
    return y


def mixdown(*tracks):
    n = max(len(t) for t in tracks)
    out = np.zeros(n)
    for t in tracks:
        out[:len(t)] += t
    peak = np.max(np.abs(out)) + 1e-9
    out = out / peak * 0.85
    fade = int(0.02 * RATE)
    out[-fade:] *= np.linspace(1, 0, fade)
    return out


def write(name, data):
    OUT.mkdir(parents=True, exist_ok=True)
    pcm = (np.clip(data, -1, 1) * 32000).astype(np.int16)
    with wave.open(str(OUT / f"{name}.wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(pcm.tobytes())
    print(f"{name}: {len(data) / RATE:.0f} с")


# ---------- треки ----------

def track_snow_defense():
    """1. «Снежная оборона» — бодрая основная тема раундов, до мажор, 150 BPM."""
    beat = 60 / 150
    A = parse("E5:.5 G5:.5 C6:1 B5:.5 G5:.5 E5:1 "
              "A5:.5 G5:.5 E5:.5 C5:.5 D5:1 E5:1 "
              "F5:.5 A5:.5 C6:1 A5:.5 F5:.5 A5:1 "
              "G5:1.5 F5:.5 E5:.5 D5:.5 B4:1 "
              "E5:.5 G5:.5 C6:1 D6:.5 C6:.5 G5:1 "
              "A5:.5 C6:.5 B5:.5 A5:.5 G5:1 E5:1 "
              "F5:.5 E5:.5 D5:.5 F5:.5 G5:.5 F5:.5 E5:.5 D5:.5 "
              "C5:2 r:1 G4:.5 B4:.5")
    B = parse("A5:1 G5:.5 F5:.5 E5:1 C5:1 "
              "B4:1 D5:.5 G5:.5 B5:1 G5:1 "
              "E5:.5 G5:.5 B5:1 G5:.5 E5:.5 B4:1 "
              "C5:.5 E5:.5 A5:1 G5:.5 E5:.5 C5:1 "
              "D5:.5 F5:.5 A5:1 F5:.5 D5:.5 A4:1 "
              "B4:.5 D5:.5 G5:1 F5:.5 D5:.5 B4:1 "
              "C5:.5 E5:.5 G5:.5 C6:.5 E6:1 C6:1 "
              "D6:1 B5:1 G5:1 r:1")
    ca = ["C", "Am", "F", "G", "C", "Am", "F/G", "C"]
    cb = ["F", "G", "Em", "Am", "Dm", "G", "C", "G"]
    form = [(A, ca), (A, ca), (B, cb), (A, ca)]
    lead = sum((m for m, _ in form), [])
    chords = sum((c for _, c in form), [])
    bars = len(chords)
    return mixdown(
        echo(render_line(lead, beat, "pulse", 0.30, duty=0.25, gate=0.85), beat),
        render_line(arp_line(chords, 4), beat, "pulse", 0.07, duty=0.125, gate=0.7),
        render_line(bass_line(chords, 4, "eighths"), beat, "tri", 0.45, gate=0.8),
        render_drums("k...h.h.s...h.h.k.k.h.h.s...h.hh", bars // 2, beat, 0.6),
    )


def track_jingle_bells():
    """2. «Jingle Bells» (общественное достояние) — праздничная, 165 BPM."""
    beat = 60 / 165
    verse = parse("G4:1 E5:1 D5:1 C5:1 G4:3 G4:.5 G4:.5 "
                  "G4:1 E5:1 D5:1 C5:1 A4:4 "
                  "A4:1 F5:1 E5:1 D5:1 B4:4 "
                  "G5:1 G5:1 F5:1 D5:1 E5:4 "
                  "G4:1 E5:1 D5:1 C5:1 G4:4 "
                  "G4:1 E5:1 D5:1 C5:1 A4:3 A4:1 "
                  "A4:1 F5:1 E5:1 D5:1 G5:1 G5:1 G5:1 G5:1 "
                  "A5:1 G5:1 F5:1 D5:1 C5:2 G5:2")
    chorus = parse("E5:1 E5:1 E5:2 E5:1 E5:1 E5:2 "
                   "E5:1 G5:1 C5:1.5 D5:.5 E5:4 "
                   "F5:1 F5:1 F5:1.5 F5:.5 F5:1 E5:1 E5:1 E5:.5 E5:.5 "
                   "E5:1 D5:1 D5:1 E5:1 D5:2 G5:2 "
                   "E5:1 E5:1 E5:2 E5:1 E5:1 E5:2 "
                   "E5:1 G5:1 C5:1.5 D5:.5 E5:4 "
                   "F5:1 F5:1 F5:1.5 F5:.5 F5:1 E5:1 E5:1 E5:.5 E5:.5 "
                   "G5:1 G5:1 F5:1 D5:1 C5:4")
    cv = ["C", "C", "C", "F", "Dm", "G", "G", "C", "C", "C", "C", "F", "F", "G", "G", "C"]
    cc = ["C", "C", "C", "C", "F", "C", "D7", "G", "C", "C", "C", "C", "F", "C", "G", "C"]
    lead = verse + chorus + chorus
    chords = cv + cc + cc
    bars = len(chords)
    return mixdown(
        echo(render_line(lead, beat, "pulse", 0.30, duty=0.5, gate=0.8), beat, 0.2),
        render_line(arp_line(chords, 4, octave=4, rate=0.5, pattern=(0, 2, 1, 2)), beat, "pulse", 0.07, duty=0.25, gate=0.6),
        render_line(bass_line(chords, 4, "walk"), beat, "tri", 0.5, gate=0.75),
        render_drums("k...h...s...h.h.k...h.k.s...h...", bars // 2, beat, 0.55),
        # бубенцы: короткий высокий шум на каждую восьмую
        render_drums("h.h.h.h.h.h.h.h.", bars, beat, 0.5),
    )


def track_mouse_fuss():
    """3. «Мышиная возня» — крадущаяся, ля минор, 132 BPM (раунды 2–3)."""
    beat = 60 / 132
    A1 = parse("A4:.5 r:.5 C5:.5 r:.5 E5:.5 D#5:.5 E5:1 "
               "A4:.5 r:.5 C5:.5 r:.5 E5:.5 F5:.5 E5:.5 D5:.5 "
               "D5:.5 r:.5 F5:.5 r:.5 A5:.5 G#5:.5 A5:1 "
               "G#5:.5 F5:.5 E5:.5 D5:.5 B4:1 E5:1")
    A2 = parse("A4:.5 r:.5 C5:.5 r:.5 E5:.5 D#5:.5 E5:1 "
               "A4:.5 r:.5 C5:.5 r:.5 E5:.5 F5:.5 E5:.5 D5:.5 "
               "D5:.5 r:.5 F5:.5 r:.5 A5:.5 G#5:.5 A5:1 "
               "E5:.5 F5:.5 G#5:.5 B5:.5 A5:2")
    B = parse("F5:1 E5:.5 D5:.5 C5:1 A4:1 "
              "G5:1 F5:.5 E5:.5 D5:1 B4:1 "
              "G#4:.5 B4:.5 E5:.5 G#5:.5 B5:1 G#5:1 "
              "A5:.5 E5:.5 C5:.5 A4:.5 A4:2")
    ca = ["Am", "Am", "Dm", "E7"]
    cb = ["F", "G", "E", "Am"]
    lead = A1 + A2 + B + B + A1 + A2
    chords = ca * 2 + cb * 2 + ca * 2
    bars = len(chords)
    return mixdown(
        render_line(lead, beat, "pulse", 0.30, duty=0.125, gate=0.55),
        render_line(bass_line(chords, 4, "walk"), beat, "tri", 0.55, gate=0.5),
        render_line(arp_line(chords, 4, octave=5, rate=1, pattern=(2, 1)), beat, "sine", 0.06, env=pluck_env),
        render_drums("k.......s.......k.....k.s.....h.", bars // 2, beat, 0.55),
    )


def track_mouse_king():
    """4. «Мышиный король» — финал, ре минор, 168 BPM, напор."""
    beat = 60 / 168
    A = parse("D5:1 A4:.5 D5:.5 F5:1 E5:.5 D5:.5 "
              "F5:1 D5:.5 F5:.5 Bb5:1 A5:.5 F5:.5 "
              "G5:1 E5:.5 G5:.5 C6:1 Bb5:.5 G5:.5 "
              "A5:1.5 G5:.5 F5:.5 E5:.5 C#5:1 "
              "D5:1 A4:.5 D5:.5 F5:1 E5:.5 D5:.5 "
              "F5:1 D5:.5 F5:.5 Bb5:1 A5:.5 F5:.5 "
              "G5:1 E5:.5 G5:.5 C6:1 Bb5:.5 G5:.5 "
              "A5:.5 C#6:.5 E6:.5 C#6:.5 A5:2")
    B = parse("Bb5:.5 A5:.5 G5:1 D5:1 G5:1 "
              "A5:.5 G5:.5 F5:1 D5:1 A4:1 "
              "Bb4:.5 D5:.5 F5:.5 Bb5:.5 A5:1 G5:1 "
              "A5:1 E5:.5 C#5:.5 A4:2")
    ca = ["Dm", "Bb", "C", "A", "Dm", "Bb", "C", "A"]
    cb = ["Gm", "Dm", "Bb", "A"]
    lead = A + B + B + A
    chords = ca + cb + cb + ca
    bars = len(chords)
    return mixdown(
        echo(render_line(lead, beat, "pulse", 0.30, duty=0.5, gate=0.9, vib=0.006), beat, 0.18),
        render_line(arp_line(chords, 4, octave=4, rate=0.25, pattern=(0, 1, 2, 1)), beat, "pulse", 0.06, duty=0.125, gate=0.6),
        render_line(bass_line(chords, 4, "eighths"), beat, "tri", 0.55, gate=0.85),
        render_drums("k.h.k.h.s.h.k.h.k.h.k.h.s.h.s.hs", bars // 2, beat, 0.65),
    )


def track_winter_night():
    """5. «Зимняя ночь» — спокойная тема меню, фа мажор, 92 BPM, колокольчики."""
    beat = 60 / 92
    m = parse("A5:1.5 G5:.5 F5:1 C5:1 "
              "D5:1.5 E5:.5 F5:1 A5:1 "
              "Bb5:1.5 A5:.5 G5:1 F5:1 "
              "G5:3 r:1 "
              "A5:1.5 G5:.5 F5:1 C6:1 "
              "D6:1.5 C6:.5 A5:1 F5:1 "
              "Bb5:1 A5:1 G5:1 E5:1 "
              "F5:3 r:1")
    chords = ["F", "Dm", "Bb", "C", "F", "Dm", "Bb/C", "F"] * 2
    lead = m + m
    return mixdown(
        echo(render_line(lead, beat, "sine", 0.35, gate=0.98, env=bell_env), beat, 0.35),
        echo(render_line(lead, beat, "tri", 0.10, gate=0.9), beat, 0.2),
        render_line(arp_line(chords, 4, octave=4, rate=0.5, pattern=(0, 1, 2, 1)), beat, "sine", 0.12, env=pluck_env),
        render_line(bass_line(chords, 4, "half"), beat, "tri", 0.35, gate=0.95),
    )


def track_we_wish():
    """6. «We Wish You a Merry Christmas» (народная) — вальс 3/4, соль мажор, 150 BPM."""
    beat = 60 / 150
    m = parse("D5:1 "
              "G5:1 G5:.5 A5:.5 G5:.5 F#5:.5 E5:1 E5:1 E5:1 "
              "A5:1 A5:.5 B5:.5 A5:.5 G5:.5 F#5:1 D5:1 D5:1 "
              "B5:1 B5:.5 C6:.5 B5:.5 A5:.5 G5:1 E5:1 D5:.5 D5:.5 "
              "E5:1 A5:1 F#5:1 G5:2")
    lead = m + m + m
    # аккорды по тактам (первая доля — затакт)
    bars = ["G", "C", "A7", "D", "B7", "Em", "C/D", "G"]
    chords = bars * 3
    pick = [(None, 1)]
    bass = pick + bass_line(chords, 3, "waltz")
    stabs = []
    for ch in chords:
        for p in ch.split("/"):
            n = 3 // len(ch.split("/"))
            stabs.append([(None, 1)] + [(CHORDS[p][v] + "4", 1) for v in range(1)] * (n - 1) if n > 1 else [(CHORDS[p][1] + "4", 1)])
    harm = pick + [x for s in stabs for x in s]
    harm2 = pick + [(None if i % 3 == 0 else CHORDS[c.split('/')[0]][2] + "4", 1)
                    for c in chords for i in range(3)]
    return mixdown(
        echo(render_line(lead, beat, "pulse", 0.30, duty=0.25, gate=0.85), beat, 0.2),
        render_line(harm, beat, "pulse", 0.06, duty=0.25, gate=0.5),
        render_line(harm2, beat, "pulse", 0.05, duty=0.25, gate=0.5),
        render_line(bass, beat, "tri", 0.5, gate=0.8),
        np.concatenate([np.zeros(int(beat * RATE)), render_drums("k...h...h...", len(chords), beat, 0.5)]),
    )


TRACKS = {
    "music_1_snow_defense": track_snow_defense,
    "music_2_jingle_bells": track_jingle_bells,
    "music_3_mouse_fuss": track_mouse_fuss,
    "music_4_mouse_king": track_mouse_king,
    "music_5_winter_night": track_winter_night,
    "music_6_we_wish": track_we_wish,
}

if __name__ == "__main__":
    for name, make in TRACKS.items():
        write(name, make())
