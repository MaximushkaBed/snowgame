"""Кладёт выбранные на слух варианты звуков и музыки в папки игры.

Выбор сделан 05.12.2026 на странице прослушивания. Запуск после make_sfx.py variants и make_music.py:
    python apply_audio_choice.py
"""
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent

SFX_CHOICE = {
    "ui_click": "b", "ui_start": "b", "countdown_beep": "b", "countdown_go": "a",
    "snow_collect": "b", "terricon_scoop": "a", "no_snow": "a", "snowball_throw": "a",
    "snowball_hit": "a", "snowball_splat": "c", "mouse_squeak": "a", "block_place": "a",
    "block_melt": "b", "ball_roll": "a", "combo": "c", "ice_slide": "b", "mouse_chew": "c",
    "mouse_steal": "a", "fire_hiss": "b", "timer_tick": "a", "whistle": "c", "score_tick": "a",
    "star_get": "a", "round_win": "a", "round_lose": "a", "king_laugh": "c", "king_hurt": "a",
    "victory": "a", "defeat": "a", "record": "a",
}

# куда в игре -> какой трек
MUSIC_CHOICE = {
    "music_menu": "music_5_winter_night",     # меню, заставка, рекорды
    "music_round_1": "music_1_snow_defense",  # раунд 1
    "music_round_2_3": "music_3_mouse_fuss",  # раунды 2–3
    "music_final": "music_4_mouse_king",      # финал с королём
}

if __name__ == "__main__":
    for name, v in SFX_CHOICE.items():
        shutil.copyfile(ROOT / "sfx_variants" / f"{name}_{v}.wav", ROOT / "sfx" / f"{name}.wav")
    src = ROOT / "music"
    dst = ROOT / "music_game"
    dst.mkdir(exist_ok=True)
    for slot, track in MUSIC_CHOICE.items():
        shutil.copyfile(src / f"{track}.wav", dst / f"{slot}.wav")
    print(f"звуков: {len(SFX_CHOICE)} -> sfx/, музыки: {len(MUSIC_CHOICE)} -> music_game/")
