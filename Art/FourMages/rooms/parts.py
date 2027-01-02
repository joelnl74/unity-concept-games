"""New drawing functions for the three rooms: pointed arches, doors, gates, glass, candles, pews, chains, bells."""
import math
import random

import numpy as np
from PIL import Image, ImageDraw

from kit import *

# The opening of every door between two rooms. The door sprites fill exactly this shape.
DOOR_HALF, DOOR_SPRING, DOOR_APEX = 40, 34, 80
IRON_DARK, IRON, IRON_LIGHT, IRON_EDGE = rgb("14131f"), rgb("262537"), rgb("3a3a50"), rgb("5c5f7a")
BRONZE = (rgb("261d29"), rgb("3b2d37"), rgb("57423c"), rgb("7a5d3e"), rgb("b08a46"))
PEW_DARK, PEW, PEW_LIGHT, PEW_EDGE = rgb("2a1c27"), rgb("46292f"), BRICK, rgb("7d5347")
ROSE_DARK, ROSE, ROSE_LIGHT = rgb("43203a"), rgb("6b2f4c"), rgb("93456a")
GLASS = {
    "blue": (rgb("1f3a8a"), rgb("2f6fd0"), rgb("7fc0f4"), rgb("4a1f7a")),
    "violet": (rgb("4a1f7a"), rgb("7a50c8"), rgb("b894f4"), rgb("1f3a8a")),
    "rose": (rgb("6b2f63"), rgb("b04f8c"), rgb("f09ac0"), rgb("4a1f7a")),
    "amber": (rgb("7a3a1c"), rgb("c8782c"), rgb("ffd07a"), rgb("6b2f63")),
    "teal": (rgb("1d4a5c"), rgb("2f8f96"), rgb("7fe0cc"), rgb("1f3a8a")),
}


# ---------------------------------------------------------------- pointed arches

def arch_mask(half, spring, apex):
    """Pixels of a pointed arch, `apex` high. Straight up to `spring`, then two arcs that meet in a point."""
    rise = apex - spring
    off = (rise * rise - half * half) / (2 * half)
    reach = half + off
    y, x = np.mgrid[0:apex, 0:2 * half] + .5
    above = np.maximum(0, apex - y - spring)
    return np.abs(x - half) < np.sqrt(np.maximum(0, reach ** 2 - above ** 2)) - off


def paint_arch(image, x, foot, half, spring, apex, colour):
    paint(image, x - half, foot - apex, arch_mask(half, spring, apex), colour)


def arch_frame(image, x, foot, half, spring, apex, thick, stone, joint, inside=VOID, light=None):
    """An arch with a frame of wedge stones. The opening itself is half, spring, apex."""
    for grow, colour in ((thick + 1, joint), (thick, stone), (1, OUTLINE), (0, inside)):
        paint_arch(image, x, foot, half + grow, spring, apex + grow, colour)
    draw = ImageDraw.Draw(image)
    rise = apex - spring
    off = (rise * rise - half * half) / (2 * half)
    reach, last = half + off, math.atan2(rise, off) if off > 0 else math.pi / 2
    for side in (-1, 1):
        for step in range(1, 6):
            angle = last * step / 6
            ends = [(x - side * off + side * math.cos(angle) * (reach + r), foot - spring - math.sin(angle) * (reach + r)) for r in (2, thick - 1)]
            draw.line(ends, fill=joint)
        for y in range(foot - spring, foot, 10):
            x0 = x + side * (half + 1) if side > 0 else x - half - thick
            draw.line((x0, y, x0 + thick - 2, y), fill=joint)
    if light:  # light from the top left
        for y in range(foot - spring, foot):
            draw.point((x - half - thick, y), light)
        draw.polygon(((x - 4, foot - apex - thick - 2), (x + 3, foot - apex - thick - 2), (x + 3, foot - apex + 2), (x - 4, foot - apex + 2)), fill=light)


def passage(draw, x, foot, half=DOOR_HALF, lit=0):
    """Steps that go up into the dark, as in the courtyard. `lit` makes them a step brighter."""
    tones = (NIGHT, DUSK, SLATE, STONE, STONE_LIGHT)
    for i, depth in enumerate((20, 14, 8, 2)):
        colour = tones[i + lit]
        box(draw, x - half, foot - depth, x + half, foot - depth + 6, colour)
        draw.line((x - half, foot - depth + 5, x + half - 1, foot - depth + 5), fill=VOID)


def threshold(draw, x, foot, half=DOOR_HALF, tones=(STONE_LIGHT, STONE, DUSK)):
    box(draw, x - half - 2, foot, x + half + 2, foot + 4, tones[1])
    box(draw, x - half - 2, foot, x + half + 2, foot + 1, tones[0])
    box(draw, x - half - 2, foot + 4, x + half + 2, foot + 5, tones[2])


def door_leaf(width, height, tones, dice):
    """One closed wooden leaf, with planks, two iron bands, rivets and a ring."""
    dark, wood, light, edge = tones
    leaf = Image.new("RGBA", (width, height), (*wood, 255))
    draw = ImageDraw.Draw(leaf)
    for x in range(0, width, 8):
        draw.line((x, 0, x, height), fill=dark)
        if dice.random() < .5:
            top = dice.randrange(10, height - 30)
            draw.line((x + 2, top, x + 2, top + dice.randrange(10, 26)), fill=light)
    return leaf


def door(opened):
    """Both leaves of a door between two rooms. Pivot: bottom centre."""
    wide, high = 2 * DOOR_HALF, DOOR_APEX
    picture = Image.new("RGB", (wide, high), VOID)
    draw = ImageDraw.Draw(picture)
    middle = DOOR_HALF
    if opened:
        passage(draw, middle, high, lit=1)
        # A little light from the next room on the back wall and on the jambs
        for half, top, colour in ((17, 62, GLOOM), (12, 54, NIGHT), (7, 46, DUSK)):
            paint_arch(picture, middle, high - 20, half, 20, top - 10, colour)
        for side in (-1, 1):  # the leaves, swung inward, seen from their narrow side
            def at(near, up):
                return middle + side * (DOOR_HALF - near), high - up
            draw.polygon((at(0, 80), at(0, 0), at(14, 7), at(14, 62)), fill=PEW)
            draw.polygon((at(9, 74), at(9, 5), at(14, 7), at(14, 62)), fill=PEW_DARK)
            draw.line((at(14, 62), at(14, 7)), fill=PEW_EDGE)
            draw.line((at(5, 76), at(5, 3)), fill=PEW_DARK)
            for low in (14, 40):
                draw.polygon((at(0, low + 4), at(0, low), at(14, low + 4), at(14, low + 7)), fill=IRON_LIGHT)
                draw.line((at(0, low + 4), at(14, low + 7)), fill=IRON_EDGE)
    else:
        dice = random.Random(7)
        leaf = door_leaf(DOOR_HALF, high, (PEW_DARK, PEW, PEW_LIGHT, PEW_EDGE), dice)
        picture.paste(leaf, (0, 0))
        picture.paste(door_leaf(DOOR_HALF, high, (PEW_DARK, PEW, PEW_LIGHT, PEW_EDGE), dice), (middle, 0))
        for low in (10, 46):  # iron bands that end in a point towards the middle
            y = high - low
            for side in (-1, 1):
                outer, tip = middle + side * DOOR_HALF, middle + side * 7
                draw.polygon(((outer, y - 5), (tip + side * 5, y - 5), (tip, y - 3), (tip + side * 5, y), (outer, y)), fill=IRON_LIGHT)
                draw.line((outer, y - 5, tip + side * 5, y - 5), fill=IRON_EDGE)
                draw.line((outer, y + 1, tip + side * 5, y + 1), fill=PEW_DARK)
                for rivet in range(13, DOOR_HALF - 2, 9):
                    rx = middle + side * rivet
                    box(draw, rx - 1, y - 4, rx + 1, y - 2, BONE)
        box(draw, middle - 1, 0, middle + 1, high, OUTLINE)
        draw.line((middle + 1, 4, middle + 1, high), fill=PEW_EDGE)
        for side in (-1, 1):  # rings
            rx = middle + side * 8
            draw.ellipse((rx - 4, high - 36, rx + 3, high - 29), outline=GOLD)
            box(draw, rx - 2, high - 38, rx + 1, high - 35, GOLD_LIGHT)
        edge = arch_mask(DOOR_HALF, DOOR_SPRING, DOOR_APEX)
        ys, xs = np.nonzero(edge & ~np.pad(edge, ((1, 0), (0, 0)))[:-1])
        for y, x in zip(ys, xs):  # shadow of the arch on the wood
            for down in range(3):
                if y + down < high:
                    picture.putpixel((int(x), int(y + down)), PEW_DARK if down else OUTLINE)
        box(draw, 0, high - 2, wide, high, OUTLINE)
    mask = Image.fromarray((arch_mask(DOOR_HALF, DOOR_SPRING, DOOR_APEX) * 255).astype(np.uint8))
    picture.putalpha(mask)
    return picture


# ---------------------------------------------------------------- gates in the west and the east wall

GATE_PURPLE = {"roof": NIGHT, "rim": DUSK, "line": GLOOM, "face": (NIGHT, GLOOM, DUSK), "corner": STONE, "edge": STONE_LIGHT, "steps": (STONE, SLATE, DUSK, NIGHT)}
GATE_RUIN = {"roof": GROUND_LIGHT, "rim": COOL_LIGHT, "line": GROUND, "face": (COOL, GROUND_LIGHT, COOL_LIGHT), "corner": MOONLIT, "edge": MOON, "steps": (COOL_LIGHT, COOL, GROUND_LIGHT, SHADE)}
GATE_IRON = {"roof": IRON, "rim": IRON_LIGHT, "line": IRON_DARK, "face": (NIGHT, IRON_DARK, DUSK), "corner": IRON_LIGHT, "edge": IRON_EDGE, "steps": (STONE, SLATE, DUSK, NIGHT)}


def side_gate(image, edge, middle, side, tones, leaf, seed, length=88, half=40):
    """A gatehouse in the west (-1) or east (1) wall, as in the courtyard: a passage that goes down into the dark."""
    draw, dice = ImageDraw.Draw(image), random.Random(seed)
    upper, lower = middle - half, middle + half

    def span(near, far):
        return sorted((edge + side * near, edge + side * far))

    def part(near, far, y0, y1, colour):
        x0, x1 = span(near, far)
        box(draw, x0, y0, x1, y1, colour)

    part(0, length, upper - 84, lower + 44, VOID)
    for y0, y1 in ((upper - 82, upper - 40), (lower, lower + 42)):
        x0, x1 = span(0, length - 2)
        box(draw, x0, y0, x1, y1, tones["roof"])
        draw.rectangle((x0, y0, x1 - 1, y1 - 1), outline=tones["rim"])
        draw.rectangle((x0 + 7, y0 + 7, x1 - 8, y1 - 8), outline=tones["line"])
        for x in range(x0 + 12, x1 - 10, 16):
            box(draw, x, y0 + 1, x + 6, y0 + 7, tones["line"])
            box(draw, x, y1 - 7, x + 6, y1 - 1, tones["line"])
    x0, x1 = span(0, length - 2)
    base, joint, light = tones["face"]
    draw_masonry(draw, x0, upper - 40, x1, upper, base, joint, light, dice)
    for row in range(5):
        part(0, 12 if row % 2 else 8, upper - 40 + row * 8, upper - 33 + row * 8, tones["corner"])
    for near, far, colour in ((0, 9, tones["steps"][0]), (9, 20, tones["steps"][1]), (20, 32, tones["steps"][2]), (32, 46, tones["steps"][3]), (46, length - 2, VOID)):
        part(near, far, upper, lower, colour)
        part(far - 1, far, upper, lower, VOID)
    gate_leaf(draw, part, upper, leaf)
    part(-3, 0, upper + 1, lower - 1, tones["corner"])
    part(0, 2, upper, lower, tones["edge"])
    part(0, 46, upper, upper + 3, joint)
    for y0 in (upper - 4, lower - 4):
        part(-4, 8, y0, y0 + 8, tones["corner"])
        part(-4, 8, y0, y0 + 2, tones["edge"])


def gate_leaf(draw, part, upper, leaf):
    """The open gate against the end of the wall: wood, or iron bars with points."""
    part(16, 42, upper - 33, upper, VOID)
    if leaf == "wood":
        part(17, 41, upper - 32, upper, BRICK)
        for plank in (23, 29, 35):
            part(plank, plank + 1, upper - 32, upper, OUTLINE)
        for band in (upper - 27, upper - 9):
            part(17, 41, band, band + 2, STONE)
    else:
        bar, rail = (MOONLIT, COOL_LIGHT) if leaf == "fence" else (IRON_EDGE, IRON_LIGHT)
        for near in range(18, 41, 5):
            part(near, near + 2, upper - 36, upper, bar)
            part(near, near + 2, upper - 38, upper - 36, BONE if leaf == "iron" else MOON)
        for band in (upper - 28, upper - 8):
            part(17, 42, band, band + 2, rail)


def side_door(opened):
    """The exit in the west wall of the courtyard. The middle of the picture is the edge of the floor at (-24, 0)."""
    wide, high = 176, 160
    full = Image.new("RGB", (wide, high), VOID)
    middle, edge = high // 2, wide // 2
    side_gate(full, edge, middle, -1, GATE_PURPLE, "wood", 4)
    draw = ImageDraw.Draw(full)
    upper, lower = middle - 40, middle + 40
    solid = Image.new("L", (wide, high))
    cover = ImageDraw.Draw(solid)
    if opened:
        # The same passage with a light in it, and the second leaf folded back at the lower side
        for near, far, colour in ((9, 20, STONE), (20, 32, SLATE), (32, 46, DUSK), (46, 62, NIGHT)):
            box(draw, edge - far + 1, upper + 3, edge - near, lower, colour)
        for near in (20, 32, 46, 62):
            box(draw, edge - near, upper + 3, edge - near + 1, lower, VOID)
        box(draw, edge - 44, lower - 7, edge - 12, lower, OUTLINE)
        box(draw, edge - 43, lower - 6, edge - 13, lower - 1, BRICK)
        box(draw, edge - 43, lower - 6, edge - 13, lower - 5, PEW_EDGE)
        for x in (edge - 37, edge - 20):
            box(draw, x, lower - 6, x + 3, lower - 1, STONE_LIGHT)
        cover.rectangle((edge - 86, upper - 40, edge - 1, lower - 1), fill=255)
    else:
        # The gate shut across the passage: two leaves of heavy beams with iron on them, and the bar that holds them
        box(draw, edge - 46, upper, edge - 8, lower, NIGHT)
        box(draw, edge - 86, upper, edge - 32, lower, VOID)
        draw.rectangle((edge - 42, upper - 33, edge - 16, upper), fill=NIGHT)  # no leaf against the wall now
        draw_masonry(draw, edge - 44, upper - 40, edge - 12, upper, NIGHT, GLOOM, DUSK, random.Random(9))
        box(draw, edge - 34, upper - 10, edge - 5, lower - 2, OUTLINE)
        for i, y in enumerate(range(upper - 9, lower - 3, 8)):
            box(draw, edge - 33, y, edge - 6, min(y + 7, lower - 3), BRICK)
            box(draw, edge - 33, y, edge - 6, y + 1, PEW_EDGE)
            if i % 3 == 1:
                draw.line((edge - 26, y + 4, edge - 14, y + 4), fill=PEW)
        box(draw, edge - 34, middle - 6, edge - 5, middle - 4, OUTLINE)  # where the leaves meet
        for x in (edge - 30, edge - 13):
            box(draw, x, upper - 10, x + 4, lower - 2, STONE)
            box(draw, x, upper - 10, x + 1, lower - 2, STONE_LIGHT)
            box(draw, x + 4, upper - 10, x + 5, lower - 2, OUTLINE)
            for y in range(upper - 5, lower - 4, 16):
                box(draw, x + 1, y, x + 3, y + 2, BONE)
        box(draw, edge - 26, middle - 16, edge - 9, middle + 6, OUTLINE)  # the lock
        box(draw, edge - 25, middle - 15, edge - 10, middle + 5, STONE)
        box(draw, edge - 25, middle - 15, edge - 10, middle - 14, BONE)
        box(draw, edge - 19, middle - 10, edge - 16, middle - 7, OUTLINE)
        box(draw, edge - 18, middle - 7, edge - 17, middle - 2, OUTLINE)
        box(draw, edge - 34, upper - 12, edge - 5, upper - 9, STONE_LIGHT)
        cover.rectangle((edge - 86, upper - 40, edge - 1, lower - 1), fill=255)
    for y0 in (upper - 4, lower - 4):
        box(draw, edge - 8, y0, edge + 4, y0 + 8, STONE)
        box(draw, edge - 8, y0, edge + 4, y0 + 2, STONE_LIGHT)
        cover.rectangle((edge - 8, y0, edge + 3, y0 + 7), fill=255)
    cover.rectangle((edge, upper + 1, edge + 2, lower - 2), fill=255)
    full.putalpha(solid)
    return full


# ---------------------------------------------------------------- glass, candles, cloth

def stained_window(image, x, foot, half, height, name, seed, frame=STONE, edge=STONE_LIGHT, sill=True):
    """A tall pointed window: two lights and a round one above, with lead between the panes."""
    dark, mid, light, other = GLASS[name]
    spring = height - round(half * 1.5)
    for grow, colour in ((5, NIGHT), (4, frame), (1, OUTLINE), (0, OUTLINE)):
        paint_arch(image, x, foot + min(grow, 3), half + grow, spring, height + grow + min(grow, 3), colour)
    dice = random.Random(seed)
    opening = arch_mask(half, spring, height)
    y, x_grid = np.mgrid[0:height, 0:2 * half]
    across = np.abs(x_grid - half + .5)
    pixels = np.zeros((height, 2 * half, 3), np.uint8) + np.array(OUTLINE, np.uint8)
    shades = (dark, dark, mid, mid, mid, light, other)
    row_high, column_wide = 7, 5
    for row in range(height // row_high + 1):
        for column in range(half // column_wide + 1):  # the same on both sides
            outer = (column + 1) * column_wide >= half - 1
            colour = (dark if row % 2 else other) if outer else dice.choice(shades)
            if not outer and row in (3, 4) and column == 0:
                colour = light
            shift = 3 if column % 2 else 0
            pane = ((y + shift) // row_high == row) & ((across - 1.5) // column_wide == column)
            lead = ((y + shift) % row_high == 0) | ((across - 1.5) % column_wide < 1)
            pixels[pane & ~lead] = colour
    middle_y = height - spring - 2  # the round light in the point
    far = np.hypot(x_grid - half + .5, y - middle_y)
    reach = half * .52
    for limit, colour in ((reach + 2, frame), (reach, OUTLINE), (reach - 1, mid), (reach * .45, light)):
        pixels[far < limit] = colour
    pixels[(far < reach) & ((np.abs(x_grid - half + .5) < .6) | (np.abs(y - middle_y) < .6)) & (far > reach * .45)] = OUTLINE
    pixels[(across < 1.5) & (y > middle_y + reach)] = frame
    block = Image.fromarray(pixels)
    image.paste(block, (x - half, foot - height), Image.fromarray((opening * 255).astype(np.uint8)))
    draw = ImageDraw.Draw(image)
    draw.line((x - half - 4, foot - spring, x - half - 4, foot), fill=edge)
    if sill:
        box(draw, x - half - 7, foot + 1, x + half + 7, foot + 5, frame)
        box(draw, x - half - 7, foot + 1, x + half + 7, foot + 2, edge)
        box(draw, x - half - 7, foot + 5, x + half + 7, foot + 6, NIGHT)


def candles(draw, x, foot, heights, step=4):
    """A group of candles of different heights, with their feet at `foot`."""
    left = x - (len(heights) - 1) * step // 2
    order = sorted(range(len(heights)), key=lambda i: -heights[i])
    for i in order:
        cx, drop = left + i * step, (i % 2)
        top = foot - heights[i] + drop
        box(draw, cx - 1, top, cx + 2, foot + drop, STONE_LIGHT)
        box(draw, cx - 1, top, cx + 1, foot + drop, BONE)
        draw.point((cx - 1, top), BONE_LIGHT)
        draw.point((cx, top - 1), OUTLINE)
        box(draw, cx - 1, top - 4, cx + 1, top - 1, GOLD_LIGHT)
        draw.point(((cx, top - 5), (cx - 1, top - 2)), FLAME)


def candle_post(image, x, foot, height, heights, tones=(STONE, STONE_LIGHT, SLATE), wide=16):
    """A short stone post with candles on it. Gives the middle of the flames."""
    draw = ImageDraw.Draw(image)
    draw.ellipse((x - wide // 2 - 1, foot - 3, x + wide // 2 + 5, foot + 3), fill=NIGHT)

    def shape(pen):
        pen.rectangle((3, 4, wide + 1, height), fill=255)
        pen.rectangle((0, 0, wide + 4, 4), fill=255)
        pen.rectangle((1, height - 5, wide + 3, height), fill=255)

    def joints(pen):
        pen.line((3, 5, wide + 1, 5), fill=NIGHT)
        for y in range(12, height - 6, 8):
            pen.line((4, y, wide, y), fill=tones[2])

    prop(image, x, foot, wide + 5, height, shape, tones, dark=3, details=joints)
    candles(draw, x, foot - height + 2, heights)
    return x, foot - height - max(heights) // 2 - 2


def banner(image, x, top, wide, high, seed, sign="moon"):
    """A torn cloth on an iron rod."""
    draw, dice = ImageDraw.Draw(image), random.Random(seed)
    half = wide // 2
    ends = [(x - half + wide * i / 6, top + high - (0 if i % 2 else 7) - dice.randrange(0, 7)) for i in range(7)]
    draw.polygon([(x - half, top), *ends, (x + half, top)], fill=ROSE)
    draw.polygon([(x + half - 4, top), (x + half - 4, top + high - 12), ends[-1], (x + half, top)], fill=ROSE_DARK)
    draw.line((x - half, top, x - half, top + high - 12), fill=ROSE_LIGHT)
    for fold in (x - half // 2, x + half // 3):
        draw.line((fold, top + high // 2, fold, top + high - 13), fill=ROSE_DARK)
    box(draw, x - half, top, x + half + 1, top + 3, ROSE_DARK)
    box(draw, x - half - 3, top - 2, x + half + 4, top, IRON_EDGE)
    box(draw, x - half - 4, top - 3, x - half - 2, top + 1, GOLD)
    box(draw, x + half + 3, top - 3, x + half + 5, top + 1, GOLD)
    cy = top + high // 3 + 2
    if sign == "moon":
        y, xs = np.mgrid[-7:8, -7:8]
        paint(image, x - 7, cy - 7, (np.hypot(xs, y) < 6) & (np.hypot(xs - 3, y + 1) > 5), GOLD)
    else:  # a bell
        draw.polygon(((x - 2, cy - 6), (x + 2, cy - 6), (x + 4, cy + 2), (x + 6, cy + 5), (x - 6, cy + 5), (x - 4, cy + 2)), fill=GOLD)
        box(draw, x - 1, cy + 6, x + 2, cy + 8, GOLD)


def hooded_statue(height=46, tones=(STONE, STONE_LIGHT, SLATE)):
    """A hooded stone figure with folded hands, on a small foot."""
    wide = 24
    picture = Image.new("RGBA", (wide, height))
    top = height - 46

    def shape(pen):
        pen.polygon(((12, top), (16, top + 4), (17, top + 10), (21, top + 16), (20, top + 26), (20, top + 40), (3, top + 40), (3, top + 26), (2, top + 16), (6, top + 10), (7, top + 4)), fill=255)
        pen.rectangle((0, height - 6, 23, height - 1), fill=255)

    def details(pen):
        pen.polygon(((9, top + 6), (12, top + 3), (14, top + 6), (14, top + 10), (12, top + 12), (9, top + 10)), fill=OUTLINE)
        pen.line((5, top + 18, 11, top + 23), fill=tones[2])
        pen.line((18, top + 18, 12, top + 23), fill=tones[2])
        box(pen, 10, top + 21, 14, top + 24, tones[1])
        for x, start in ((7, 27), (11, 26), (15, 28)):
            pen.line((x, top + start, x - (1 if x < 11 else 0), top + 39), fill=tones[2])
        pen.line((8, top + 28, 7, top + 38), fill=tones[1])
        pen.line((2, top + 41, 20, top + 41), fill=tones[2])

    prop(picture, 12, height, wide, height, shape, tones, dark=3, details=details)
    return picture


def column(image, x, foot, height, broken=None, tones=(STONE, STONE_LIGHT, SLATE, DUSK), wide=18, iron=False):
    """A tall column seen from the front: a stepped base, a shaft of three rods, a head or a broken top."""
    draw = ImageDraw.Draw(image)
    mid, light, dark, deep = tones
    half, top = wide // 2, foot - height
    draw.ellipse((x - half - 5, foot - 4, x + half + 9, foot + 3), fill=NIGHT)
    ragged = [0] * wide
    if broken is not None:
        dice = random.Random(broken)
        level = dice.randrange(0, 6)
        for i in range(0, wide, 3):
            level = min(13, max(0, level + dice.randrange(-5, 6)))
            ragged[i:i + 3] = [level] * 3
    for i in range(wide):
        part = (i % (wide // 3)) / (wide // 3)
        colour = light if i < 2 else (deep if i >= wide - 3 else (dark if part > .66 else mid))
        draw.line((x - half + i, top + ragged[i], x - half + i, foot), fill=colour)
        if broken is not None:
            draw.line((x - half + i, top + ragged[i], x - half + i, top + ragged[i] + 1), fill=light if i < wide - 4 else mid)
    for y in range(foot - 22, top + 18, -20):
        draw.line((x - half, y, x + half - 1, y), fill=deep)
    steps = [(3, 9), (5, 5)]
    for grow, up in steps:
        box(draw, x - half - grow, foot - up, x + half + grow, foot - up + 5, mid)
        box(draw, x - half - grow, foot - up, x + half + grow - 2, foot - up + 1, light)
        box(draw, x + half + grow - 3, foot - up + 1, x + half + grow, foot - up + 5, deep)
    if broken is None:
        for grow, down in ((4, 4), (6, 0)):
            box(draw, x - half - grow, top + down, x + half + grow, top + down + 4, mid)
            box(draw, x - half - grow, top + down, x + half + grow - 2, top + down + 1, light)
            box(draw, x + half + grow - 3, top + down + 1, x + half + grow, top + down + 4, deep)
    if iron:
        for y in range(foot - 30, top + 12, -28):
            box(draw, x - half - 2, y, x + half + 2, y + 5, IRON)
            box(draw, x - half - 2, y, x + half + 2, y + 1, IRON_EDGE)
            for rivet in (-half + 1, -1, half - 3):
                box(draw, x + rivet, y + 2, x + rivet + 2, y + 4, BONE)


def pew(image, x, foot, wide, broken=False, lean=0.0):
    """A church bench seen from behind: a high back of boards, two ends with a knob, and the seat in front of it."""
    high = 27
    picture = Image.new("RGBA", (wide, high))
    draw = ImageDraw.Draw(picture)
    box(draw, 2, 0, wide - 2, 5, PEW_DARK)       # the shelf for the books, further away
    box(draw, 2, 0, wide - 2, 1, PEW)
    box(draw, 4, 6, wide - 4, high - 2, PEW)
    box(draw, 2, 5, wide - 2, 9, PEW_LIGHT)
    box(draw, 2, 5, wide - 2, 6, PEW_EDGE)
    box(draw, 4, 9, wide - 4, 10, PEW_DARK)
    for at in range(14, wide - 8, 13):
        box(draw, at, 10, at + 1, high - 3, PEW_DARK)
    box(draw, 4, high - 5, wide - 4, high - 4, PEW_DARK)
    box(draw, 4, high - 2, wide - 4, high, OUTLINE)
    for left in (0, wide - 6):
        box(draw, left, 3, left + 6, high, PEW_LIGHT)
        box(draw, left, 3, left + 1, high, PEW_EDGE)
        box(draw, left + 5, 4, left + 6, high, PEW_DARK)
        box(draw, left + 1, 1, left + 5, 3, PEW_EDGE)
        box(draw, left, high - 1, left + 6, high, OUTLINE)
    if broken:  # a piece of the back is gone
        cut = ImageDraw.Draw(picture)
        at = wide // 2
        cut.polygon(((at, 0), (at + 16, 0), (at + 14, 9), (at + 9, 13), (at + 7, 19), (at + 3, 12), (at - 1, 8)), fill=(0, 0, 0, 0))
    if lean:
        pixels = np.pad(np.asarray(picture), ((round(abs(lean) * wide), 0), (0, 0), (0, 0)))
        columns = [np.roll(pixels[:, i], -round((i if lean > 0 else wide - 1 - i) * abs(lean)), axis=0) for i in range(wide)]
        picture = Image.fromarray(np.stack(columns, axis=1), "RGBA")
    shadow = ImageDraw.Draw(image)
    box(shadow, x - wide // 2 + 2, foot - 2, x + wide // 2 + 4, foot + 3, VOID)
    image.paste(picture, (x - wide // 2, foot - picture.height), picture)


def rubble(image, x, y, count, tones, seed, spread=14):
    dice = random.Random(seed)
    for cx, cy in sorted(((x + dice.randrange(-spread, spread + 1), y + dice.randrange(-spread // 3, spread // 3 + 1)) for _ in range(count)), key=lambda p: p[1]):
        wide, high = dice.choice(((9, 7), (7, 5), (6, 5), (11, 8), (5, 4)))
        prop(image, cx, cy, wide, high, lambda pen: pen.polygon(((0, high), (0, 2), (2, 0), (wide - 3, 0), (wide - 1, 2), (wide - 1, high)), fill=255), tones)


def ivy(image, x, top, length, seed, tones=(rgb("1f2f2c"), MOSS, rgb("44684c"))):
    """A plant that hangs down a wall: a full cushion at the top, then a few strands with leaves."""
    draw, dice = ImageDraw.Draw(image), random.Random(seed)
    leaves = [(x + dice.randrange(-3, 19), top + dice.randrange(-3, 7)) for _ in range(16)]
    for strand in range(dice.randrange(3, 5)):
        at, y, end = x + strand * 5, top, top + length * dice.uniform(.4, 1)
        while y < end:
            leaves.append((at + dice.choice((-2, -1, 1, 2)), y))
            at += dice.choice((-1, 0, 0, 1))
            y += dice.choice((3, 3, 4))
    for lx, ly in leaves:
        box(draw, lx - 1, ly, lx + 3, ly + 4, tones[0])
    for i, (lx, ly) in enumerate(leaves):
        box(draw, lx - 1, ly, lx + 2, ly + 2, tones[1 + (i % 4 == 0)])


# ---------------------------------------------------------------- iron and bronze

def chain(draw, points, tones=(IRON_DARK, IRON_EDGE), size=5):
    """A chain along a line of points: a link seen from the front, a link seen from the side, and so on."""
    places, rest = [], 0.0
    for (ax, ay), (bx, by) in zip(points, points[1:]):
        length = math.hypot(bx - ax, by - ay)
        ux, uy = (bx - ax) / length, (by - ay) / length
        while rest < length:
            places.append((ax + ux * rest, ay + uy * rest, ux, uy))
            rest += size
        rest -= length
    if size > 6:  # a huge chain: long open links, and between them links seen from the side
        for turn in (1, 0):
            for i, (x, y, ux, uy) in enumerate(places):
                if i % 2 != turn:
                    continue
                long, wide = size * .8, size * (.16 if turn else .42)
                outer = [(x + ux * a * long - uy * b * wide, y + uy * a * long + ux * b * wide) for a, b in ((-1, -.5), (-.6, -1), (.6, -1), (1, -.5), (1, .5), (.6, 1), (-.6, 1), (-1, .5))]
                if turn:
                    draw.line((x - ux * long, y - uy * long, x + ux * long, y + uy * long), fill=tones[0], width=5)
                    draw.line((x - ux * long * .8, y - uy * long * .8, x + ux * long * .8, y + uy * long * .8), fill=IRON_LIGHT, width=3)
                    draw.line((x - ux * long * .8 - 1, y - uy * long * .8, x + ux * long * .8 - 1, y + uy * long * .8), fill=tones[1])
                else:
                    draw.line((*outer, outer[0]), fill=tones[0], width=5)
                    draw.line((*outer, outer[0]), fill=IRON_LIGHT, width=3)
                    draw.line([(px - .6, py - .6) for px, py in outer[:4]], fill=tones[1])
        return
    half = size * .62
    for i, (x, y, ux, uy) in enumerate(places):
        if i % 2:
            draw.line((x - ux * half, y - uy * half, x + ux * half, y + uy * half), fill=tones[0], width=3)
            draw.line((x - ux * half, y - uy * half, x + ux * half, y + uy * half), fill=tones[1])
    for i, (x, y, ux, uy) in enumerate(places):
        if not i % 2:
            reach = size // 2
            draw.ellipse((x - reach, y - reach, x + reach, y + reach), fill=tones[0], outline=tones[1])


def sagging(start, end, sag, count=14):
    return [(start[0] + (end[0] - start[0]) * i / count, start[1] + (end[1] - start[1]) * i / count + sag * 4 * (i / count) * (1 - i / count)) for i in range(count + 1)]


BELL_LINE = ((0, .16), (.04, .30), (.12, .40), (.3, .46), (.55, .54), (.74, .66), (.87, .84), (.93, .97), (1, 1))


def bell(wide, high, cracked=0, seed=1, tones=BRONZE, sign=True):
    """A bronze bell with a crown, bands and, if wanted, a piece broken out of its lip."""
    crown = high // 7
    full = high + crown
    picture = Image.new("RGBA", (wide + 2, full + 5))
    draw = ImageDraw.Draw(picture)
    middle = wide / 2 + .5
    draw.ellipse((middle - wide * .1, 0, middle + wide * .1, crown + 4), outline=tones[3], width=max(2, wide // 24))
    draw.ellipse((middle - wide * .45, full - 5, middle + wide * .45, full + 4), fill=tones[0])  # the inside, seen from a little above
    draw.ellipse((middle - wide * .07, full - 4, middle + wide * .07, full + 4), fill=tones[1])  # the clapper
    ys, widths = zip(*BELL_LINE)
    for row in range(high):
        half = wide / 2 * np.interp(row / high, ys, widths)
        y = crown + row
        for start, end, colour in ((-1, 1, tones[1]), (-.94, .42, tones[2]), (-.74, -.3, tones[3]), (.72, 1, tones[0])):
            draw.line((middle + half * start, y, middle + half * end, y), fill=colour)
        if .12 < row / high < .86:
            draw.line((middle - half * .62, y, middle - half * .54, y), fill=tones[4])
    for at, thick in ((.16, 1), (.2, 1), (.70, 2), (.78, 1), (.93, 2)):
        row = round(high * at)
        half = wide / 2 * np.interp(at, ys, widths)
        for extra in range(thick):
            y = crown + row + extra
            draw.line((middle - half, y, middle + half * .3, y), fill=tones[3] if not extra else tones[1])
            draw.line((middle + half * .3, y, middle + half, y), fill=tones[1] if not extra else tones[0])
        draw.line((middle - half * .74, crown + row, middle - half * .34, crown + row), fill=tones[4])
    if sign:  # a cross-like star in the middle
        cx, cy = middle + wide * .04, crown + high * .46
        arm = wide * .11
        draw.line((cx, cy - arm * 1.2, cx, cy + arm * 1.5), fill=tones[0], width=3)
        draw.line((cx - arm, cy - arm * .3, cx + arm, cy - arm * .3), fill=tones[0], width=3)
        draw.line((cx - 1, cy - arm * 1.2, cx - 1, cy + arm * 1.4), fill=tones[3])
    if cracked:
        dice = random.Random(seed)
        at = middle + wide * .12 * cracked
        size = wide * .17
        line = [(at - size, full + 6), (at - size * .6, full - high * .12), (at - size * .1, full - high * .17), (at - size * .2, full - high * .26), (at + size * .15, full - high * .42),
                (at + size * .3, full - high * .22), (at + size * .7, full - high * .14), (at + size, full + 6)]
        draw.polygon(line, fill=tones[0])
        inner = [(x + (at - x) * .35, y + high * .05) for x, y in line]
        draw.polygon(inner, fill=VOID)
        draw.line(line[:5], fill=tones[4])
        draw.line([line[4], (at + size * .05, full - high * .55), (at + size * .3, full - high * .64)], fill=tones[0], width=2)
    return picture


def hang_bell(image, x, top, wide, high, cracked=0, seed=1):
    """A bell with its ring at x, top."""
    picture = bell(wide, high, cracked, seed)
    image.paste(picture, (round(x - picture.width / 2), top), picture)


# ---------------------------------------------------------------- floor

def tint(image, mask, x0, y0, colour, amount):
    """Mixes a colour into what is there: the pattern of the floor stays, and no new steps appear."""
    height, width = mask.shape
    area = np.asarray(image.crop((x0, y0, x0 + width, y0 + height))).astype(float)
    mixed = area + (np.array(colour) - area) * amount
    area[mask] = mixed[mask]
    image.paste(Image.fromarray(area.round().astype(np.uint8)), (x0, y0))


def polygon_mask(width, height, *shapes):
    mask = Image.new("L", (width, height))
    for shape in shapes:
        ImageDraw.Draw(mask).polygon(shape, fill=255)
    return np.asarray(mask) > 0


def crack(draw, x, y, seed, colour, steps=5):
    dice = random.Random(seed)
    angle = dice.uniform(0, 2 * math.pi)
    points = [(x, y)]
    for _ in range(steps):
        angle += dice.uniform(-.8, .8)
        step = dice.uniform(5, 11)
        points.append((points[-1][0] + math.cos(angle) * step, points[-1][1] + math.sin(angle) * step))
    draw.line(points, fill=colour)
    fork = points[len(points) // 2]
    draw.line((fork, (fork[0] + math.cos(angle + 1.2) * 7, fork[1] + math.sin(angle + 1.2) * 7)), fill=colour)


def brightness(image):
    return np.asarray(image.convert("RGB")).astype(float) @ (.299, .587, .114)
