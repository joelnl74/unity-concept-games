"""Puts the strips of the warrior on one sheet per colour, and his weapon glow, the way the game cuts them.

Run: python build.py <folder with the strips> <folder Assets/Games/FourMages/Art>. Needs Pillow.
The strips are in Art/WardStyleA/v2/warrior on the art branch; README.md there has the sizes and times.
"""
import sys
from pathlib import Path
from PIL import Image

CELL = 96
COLUMNS = 16
ROWS = 8
CLIPS = (("idle", 4), ("walk", 6), ("sweep", 5), ("guard", 4), ("slam", 5), ("throw", 5))
DIRECTIONS = "SWEN"  # down, left, right, up
ALL_ROUND = (("spin", 8), ("fall", 3))
SHEETS = {"violet": "Warrior1", "orange": "Warrior2", "blue": "Warrior3", "green": "Warrior4", "glow": "WarriorGlow"}

strips = [(f"{clip}_{direction}", count) for clip, count in CLIPS for direction in DIRECTIONS] + list(ALL_ROUND)
source, out = Path(sys.argv[1]), Path(sys.argv[2])
for folder, name in SHEETS.items():
    sheet = Image.new("RGBA", (CELL * COLUMNS, CELL * ROWS))
    place = 0
    for strip_name, count in strips:
        file = source / folder / f"{strip_name}{'_glow' if folder == 'glow' else ''}.png"
        if file.exists() or folder != "glow":  # some strips have no glow
            strip = Image.open(file).convert("RGBA")
            assert strip.size == (CELL * count, CELL), (folder, strip_name, strip.size)
            for i in range(count):
                cell = strip.crop((i * CELL, 0, (i + 1) * CELL, CELL))
                sheet.paste(cell, ((place + i) % COLUMNS * CELL, (place + i) // COLUMNS * CELL))
        place += count
    sheet.save(out / f"{name}.png")
