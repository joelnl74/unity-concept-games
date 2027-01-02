"""Puts the strips of the four mages on one sheet each, the way the game cuts them, and their heads in the HUD.

Run: python build.py <folder Assets/Games/FourMages/Art>. Needs Pillow.
The strips come from Art/WardStyleA/final, where README.md has the sizes and times.
"""
import sys
from pathlib import Path
from PIL import Image

CELL = 64
PICTURES = (("idle", 4), ("walk", 6), ("cast", 3))
DIRECTIONS = "SWEN"  # down, left, right, up, as in WalkSheet.RowOf
SLOTS = ("violet", "orange", "blue", "green")
HEAD = (20, 23, 44, 43)

here = Path(__file__).parent
out = Path(sys.argv[1])
for slot, colour in enumerate(SLOTS, 1):
    sheet = Image.new("RGBA", (CELL * sum(n for _, n in PICTURES), CELL * len(DIRECTIONS)))
    for row, direction in enumerate(DIRECTIONS):
        x = 0
        for name, count in PICTURES:
            strip = Image.open(here / colour / f"{name}_{direction}.png").convert("RGBA")
            assert strip.size == (CELL * count, CELL), (colour, name, direction, strip.size)
            sheet.paste(strip, (x, row * CELL))
            x += strip.width
    sheet.save(out / f"Mage{slot}.png")
    sheet.crop(HEAD).save(out / f"Portrait{slot}.png")
