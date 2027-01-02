"""Draws the last small pieces of Four Mages: light through the gate, mist, warning lines and sign, the plate behind typed elements.

Run from the repo root: py Art/FourMages/extras.py <folder of WarningFloor.png> <output folder>
"""
import random
import sys
from pathlib import Path

from PIL import Image

SIGN = """
..#####..
.#rrrrr#.
#rrrrrrr#
#rrrrrrr#
#rrrrrrr#
#rrrrrrr#
.#rrrrr#.
.#rrrrr#.
.#rrrrr#.
..#rrr#..
..#rrr#..
..#####..
..#####..
.#rrrrr#.
.#rrrrr#.
.#rrrrr#.
..#####.."""
BAYER = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))
WHITE = (255, 255, 255, 255)


def moon_beam(width=160, height=224):
    """Two panes of light that widen and fade toward the floor, in a few hard steps."""
    light = Image.new("L", (width, height))
    for y in range(height):
        for x in range(width):
            best = 0
            for pane in (-15, 15):
                inside = 1 - abs(x - (40 + pane * (1 + y * .004) + y * .36)) / (13 + y * .085)
                best = max(best, min(1, inside * 2.2))
            light.putpixel((x, y), round(best * min(1, y / 24) * max(0, 1 - y / height) ** .8 * 6) * 42)
    return Image.merge("RGBA", (light,) * 4)


def mist():
    random.seed(3)
    image = Image.new("RGBA", (256, 64))
    blobs = [(random.uniform(30, 226), random.uniform(20, 44), random.uniform(22, 60), random.uniform(4, 11)) for _ in range(16)]
    for y in range(64):
        for x in range(256):
            thick = sum(max(0, 1 - ((x - cx) / rx) ** 2 - ((y - cy) / ry) ** 2) for cx, cy, rx, ry in blobs)
            if thick * 1.1 > (BAYER[y % 4][x % 4] + .5) / 16:
                image.putpixel((x, y), WHITE)
    return image


def warning_sign():
    image = Image.new("RGBA", (9, 17))
    for y, line in enumerate(SIGN.split()):
        for x, mark in enumerate(line):
            if mark != ".":
                image.putpixel((x, y), (224, 32, 58, 255) if mark == "r" else (26, 18, 38, 255))
    return image


def rune_plate():
    image = Image.new("RGBA", (16, 16))
    for y in range(16):
        for x in range(16):
            side, end = x in (0, 15), y in (0, 15)
            if not (side and end):
                image.putpixel((x, y), WHITE if side or end else (26, 22, 40, 235))
    return image


def only_line(picture):
    image = picture.convert("RGBA")
    image.putdata([pixel if pixel[3] == 255 else (0, 0, 0, 0) for pixel in image.getdata()])
    return image


places, output = Path(sys.argv[1]), Path(sys.argv[2])
moon_beam().save(output / "MoonBeam.png")
mist().save(output / "Mist.png")
warning_sign().save(output / "WarningSign.png")
rune_plate().save(output / "RunePlate.png")
only_line(Image.open(places / "WarningFloor.png")).save(output / "WarningLine.png")
only_line(Image.open(places / "WarningFloorBig.png")).save(output / "WarningLineBig.png")


def gate_light(width=160, height=176):
    """Light that pours out of a gate and widens over the floor, in hard steps, split by three bars."""
    light = Image.new("L", (width, height))
    for y in range(height):
        for x in range(width):
            half = 22 + y * .3
            across = (x + .5 - width / 2) / half
            if abs(across) < 1:
                bar = min(abs(across - at) for at in (-.5, 0, .5)) < .05
                value = min(1, (1 - abs(across)) * 2.5) * (1 - y / height) ** 1.1 * (.55 if bar else 1)
                light.putpixel((x, y), round(value * 7) * 36)
    return Image.merge("RGBA", (light,) * 4)


def pillar(width=24, height=128):
    """Light from above on a mage who appears: brighter in the middle and near the floor."""
    image = Image.new("RGBA", (width, height))
    for y in range(height):
        for x in range(width):
            side = abs(x + .5 - width / 2) / (width / 2)
            step = 3 if side < .3 else 2 if side < .65 else 1
            if y > height - 4 and side > .8:
                continue
            shown = (y / height) ** .8 * step / 3
            if shown * 4.99 >= 1 or (x + y) % 2:
                image.putpixel((x, y), (255, 255, 255, round(shown * 5) * 36))
    return image


gate_light().save(output / "GateLight.png")
pillar().save(output / "Pillar.png")
