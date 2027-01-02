"""Drawing functions shared by the three rooms of Four Mages. Needs Pillow and numpy.

Copied from Art/FourMages/places/make_places.py (own work), so that the rooms look like the courtyard.
New ones are in parts.py.
"""
import math
import random

import numpy as np
from PIL import Image, ImageDraw


def rgb(text):
    return tuple(bytes.fromhex(text))


# Palette of STYLE.md
VOID, NIGHT, DUSK, SLATE = rgb("0d0b14"), rgb("1c1a2b"), rgb("2b2a40"), rgb("3d3c55")
STONE, STONE_LIGHT, BRICK, MOSS = rgb("4f4a63"), rgb("6f6678"), rgb("5a3b3a"), rgb("2f4a3c")
OUTLINE, BONE, BONE_LIGHT, BONE_TOP = rgb("1a1226"), rgb("a79fae"), rgb("d9d0c4"), rgb("f3ead6")
GOLD, GOLD_LIGHT, FLAME, WHITE = rgb("d6a848"), rgb("ffe08a"), rgb("ff9420"), rgb("ffffff")
# Steps between two palette colours, as in the courtyard
FLAG, FLAG_DARK, GLOOM, MOSS_DARK = rgb("343349"), rgb("2f2e44"), rgb("15131f"), rgb("2e3c42")
# Moonlight outside, as around the courtyard
DEEP, SHADE, GROUND, GROUND_LIGHT = rgb("0c1216"), rgb("131f24"), rgb("19292c"), rgb("1e3235")
WAY, WAY_LIGHT = rgb("283e3f"), rgb("314a4a")
COOL, COOL_LIGHT, MOONLIT, MOON = rgb("2d4747"), rgb("3f5f5c"), rgb("5f8683"), rgb("9ccabd")
WATER_LIGHT, WATER_EDGE, GLOW = rgb("1f4547"), rgb("3a6b66"), rgb("6fc4bd")
BEHIND, ROOF_DARK, ROOF, ROOF_LIGHT = rgb("0f1620"), rgb("18242f"), rgb("20313f"), rgb("3a5464")
CASTLE_DARK, CASTLE, CASTLE_LIGHT, CASTLE_EDGE = rgb("1a1e2e"), rgb("272c42"), rgb("343b54"), rgb("4d5873")
WOOD_DARK, WOOD, WOOD_LIGHT = rgb("23242b"), rgb("45433f"), rgb("65625a")
WINDOW_DARK = rgb("8a6030")
RUIN = (COOL_LIGHT, MOONLIT, COOL)
FAR_RUIN = (COOL, COOL_LIGHT, GROUND_LIGHT)


def box(draw, x0, y0, x1, y1, colour):
    """A filled box. The right and bottom side are not part of it."""
    if x1 > x0 and y1 > y0:
        draw.rectangle((x0, y0, x1 - 1, y1 - 1), fill=colour)


def smooth_noise(width, height, scale, seed):
    """Soft hills between 0 and 1, about `scale` pixels wide."""
    grid = np.random.default_rng(seed).random((height // scale + 3, width // scale + 3))
    y, x = np.mgrid[0:height, 0:width] / scale
    row, column = y.astype(int), x.astype(int)
    fy, fx = y - row, x - column
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    upper = grid[row, column] * (1 - fx) + grid[row, column + 1] * fx
    lower = grid[row + 1, column] * (1 - fx) + grid[row + 1, column + 1] * fx
    return upper * (1 - fy) + lower * fy


def paint(image, x0, y0, mask, colour):
    """Colours every pixel of the mask, whose top left corner is at x0, y0."""
    stamp = Image.fromarray((mask * 255).astype(np.uint8))
    image.paste(colour, (x0, y0, x0 + stamp.width, y0 + stamp.height), stamp)


def flagstone_layout(free, dice):
    """Packs large stones of mixed sizes into the free cells, so that the floor does not look like a brick wall."""
    taken = ~free
    rows, columns = free.shape
    sizes = {(3, 2): 5, (2, 2): 5, (4, 2): 2, (2, 3): 4, (3, 3): 4, (4, 3): 2}
    small = ((2, 1), (1, 2), (1, 1))

    def fits(x, y, w, h):
        return x + w <= columns and y + h <= rows and not taken[y:y + h, x:x + w].any()

    def leaves_sliver(x, y, w):
        after = x + w
        return after < columns and not taken[y, after] and (after + 1 == columns or taken[y, after + 1])

    for y in range(rows):
        for x in range(columns):
            if taken[y, x]:
                continue
            large = [s for s in sizes if fits(x, y, *s) and not leaves_sliver(x, y, s[0])] or [s for s in sizes if fits(x, y, *s)]
            w, h = dice.choices(large, [sizes[s] for s in large])[0] if large else next(s for s in small if fits(x, y, *s))
            taken[y:y + h, x:x + w] = True
            yield x, y, w, h


def draw_masonry(draw, x0, y0, x1, y1, base, joint, light, dice, course=8, shown=.7):
    """A wall seen from the front. Only part of the joints is drawn: that keeps it calm."""
    box(draw, x0, y0, x1, y1, base)
    for row, y in enumerate(range(y0, y1, course)):
        bottom = min(y + course, y1)
        x = x0 - (row % 2) * 8
        while x < x1:
            length = dice.choice((14, 16, 20))
            left, right = max(x, x0), min(x + length, x1)
            if dice.random() < .09:
                box(draw, left, y, right, bottom, light)
            if dice.random() < shown and right > left:
                draw.line((left, bottom - 1, right - 1, bottom - 1), fill=joint)
                if right < x1:
                    draw.line((right - 1, y, right - 1, bottom - 1), fill=joint)
            x += length


def prop(image, x, y, width, height, shape, tones, dark=2, lean=0.0, details=None):
    """A solid thing with its foot in the middle at x, y: lit at the top and the left, dark at the right."""
    mask = Image.new("L", (width, height))
    shape(ImageDraw.Draw(mask))
    solid = np.asarray(mask) > 0
    padded = np.pad(solid, ((1, 0), (1, dark)))
    lit = solid & ~(padded[1:, :width] & padded[:-1, 1:width + 1])
    shaded = solid & ~padded[1:, 1 + dark:]
    picture = coloured(width, height, (solid, (*tones[0], 255)), (shaded, (*tones[2], 255)), (lit, (*tones[1], 255)))
    if details:
        details(ImageDraw.Draw(picture))
    if lean:
        pixels = np.pad(np.asarray(picture), ((0, 0), (height, height), (0, 0)))
        rows = [np.roll(row, round((height - 1 - i) * lean), axis=0) for i, row in enumerate(pixels)]
        picture = Image.fromarray(np.array(rows), "RGBA")
    image.paste(picture, (x - picture.width // 2, y - height), picture)


def near_line(width, height, points, radius, seed):
    """Mask of everything within `radius` of a line through the points, with a slightly uneven edge."""
    y, x = np.mgrid[0:height, 0:width]
    nearest = np.full((height, width), 1e9)
    for (ax, ay), (bx, by) in zip(points, points[1:]):
        dx, dy = bx - ax, by - ay
        along = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1)
        nearest = np.minimum(nearest, np.hypot(x - ax - along * dx, y - ay - along * dy))
    return nearest + smooth_noise(width, height, 13, seed) * 7 - 3.5 < radius


def draw_reeds(draw, x, y, count, seed):
    dice = random.Random(seed)
    for i in range(count):
        foot, height, bend = x + i * 3 + dice.randrange(-1, 2), dice.randrange(11, 23), dice.choice((-2, -1, 1, 2))
        draw.line((foot, y, foot, y - height // 2, foot + bend, y - height), fill=DEEP if i % 3 else COOL_LIGHT)
        if i % 3 == 1:
            box(draw, foot + bend - 1, y - height - 4, foot + bend + 1, y - height + 2, WOOD)


def draw_ground_shadow(draw, x, y, half):
    draw.ellipse((x - half + 3, y - 3, x + half + 7, y + 4), fill=SHADE)


def draw_bare_tree(draw, x, y, height, seed):
    """A dead tree as one clear dark shape, with moonlight along the left of the trunk."""
    dice, limbs = random.Random(seed), []

    def grow(px, py, angle, length, thick):
        for _ in range(2):
            angle += dice.uniform(-.2, .2)
            ex, ey = px + math.cos(angle) * length / 2, py + math.sin(angle) * length / 2
            limbs.append((px, py, ex, ey, thick))
            px, py = ex, ey
        if length > 7:
            for turn in (dice.uniform(-.85, -.4), dice.uniform(.35, .8)):
                lifted = angle + turn + (-math.pi / 2 - angle - turn) * .15
                grow(px, py, lifted, length * dice.uniform(.6, .82), max(1, thick - 2))

    grow(x, y - 2, -math.pi / 2 + dice.uniform(-.1, .1), height * .33, 8)
    draw.ellipse((x - 12, y - 4, x + 24, y + 5), fill=SHADE)
    draw.polygon(((x - 10, y + 2), (x - 4, y - 8), (x + 4, y - 8), (x + 10, y + 2), (x + 3, y), (x - 2, y + 3)), fill=DEEP)
    for ax, ay, bx, by, thick in limbs:
        draw.line((ax, ay, bx, by), fill=DEEP, width=thick)
    for ax, ay, bx, by, thick in limbs:
        if thick > 3:
            draw.line((ax - thick // 2, ay, bx - thick // 2, by), fill=COOL_LIGHT)
    draw.line((x - 9, y + 1, x - 4, y - 7), fill=COOL_LIGHT)


def draw_pine(draw, x, y, height):
    """A fir as a dark pile of four skirts, lit from the left."""
    half = height * .3
    box(draw, x - 2, y - 6, x + 2, y, DEEP)
    for tier in range(4):
        foot = y - 4 - round(tier * height * .2)
        wide = half * (1 - tier * .21)
        tip = foot - round(height * .36)
        draw.polygon(((x - wide, foot), (x, tip), (x + wide, foot), (x + wide * .4, foot + 2), (x - wide * .4, foot + 2)), fill=SHADE)
        draw.polygon(((x - wide, foot), (x, tip), (x - wide * .3, foot - 1)), fill=COOL if tier > 1 else GROUND_LIGHT)
        draw.line((x - wide * .4, foot + 2, x + wide * .4, foot + 2), fill=DEEP)


def draw_headstone(image, x, y, kind, lean=0.0):
    """kind: round, cross, broken, pillar or slab."""
    draw = ImageDraw.Draw(image)
    draw.ellipse((x - 9, y - 2, x + 13, y + 5), fill=SHADE)

    def shape(pen):
        if kind == "round":
            pen.ellipse((0, 0, 12, 12), fill=255)
            pen.rectangle((0, 6, 12, 17), fill=255)
        elif kind == "cross":
            pen.rectangle((4, 0, 8, 21), fill=255)
            pen.rectangle((0, 5, 12, 9), fill=255)
        elif kind == "broken":
            pen.polygon(((0, 10), (0, 4), (4, 2), (7, 6), (12, 5), (12, 10)), fill=255)
        elif kind == "pillar":
            pen.polygon(((3, 27), (4, 4), (6, 0), (8, 4), (9, 27)), fill=255)
            pen.rectangle((0, 24, 12, 29), fill=255)
        else:
            pen.polygon(((0, 15), (0, 3), (3, 0), (9, 0), (12, 3), (12, 15)), fill=255)

    def engraved(pen):
        if kind in ("round", "slab"):
            pen.line((4, 6, 8, 6), fill=COOL)
            pen.line((6, 4, 6, 9), fill=COOL)
            pen.line((3, 12, 8, 12), fill=COOL)

    height = {"round": 18, "cross": 22, "broken": 11, "pillar": 30, "slab": 16}[kind]
    prop(image, x, y, 13, height, shape, RUIN, lean=lean, details=engraved)
    draw.line((x - 7, y, x - 4, y - 3), fill=COOL)
    draw.line((x + 6, y, x + 8, y - 3), fill=COOL)


def draw_open_grave(image, x, y):
    """A black pit with lit edges, the heap of earth beside it and the spade still in it."""
    draw = ImageDraw.Draw(image)
    box(draw, x - 12, y - 21, x + 13, y + 15, COOL)
    box(draw, x - 10, y - 19, x + 11, y + 13, DEEP)
    box(draw, x - 10, y - 19, x + 11, y - 12, WOOD_DARK)
    draw.line((x - 12, y - 21, x + 12, y - 21), fill=MOONLIT)
    earth = (rgb("37383a"), rgb("55554f"), rgb("232930"))
    prop(image, x + 25, y + 14, 20, 30, lambda pen: pen.polygon(((0, 27), (2, 12), (7, 2), (12, 4), (17, 13), (19, 28), (10, 29)), fill=255), earth, dark=6)
    draw.line((x + 27, y - 34, x + 24, y - 10), fill=WOOD_LIGHT)
    draw.line((x + 25, y - 34, x + 30, y - 33), fill=WOOD_LIGHT)
    draw_headstone(image, x, y - 22, "round", .12)


def draw_iron_fence(draw, x0, x1, y):
    for bar in range(y - 12, y, 8):
        draw.line((x0, bar, x1, bar), fill=COOL_LIGHT)
    for x in range(x0 + 2, x1, 6):
        draw.line((x, y - 15, x, y), fill=DEEP)
        draw.point((x, y - 16), MOONLIT)
    draw.line((x0, y + 1, x1, y + 1), fill=SHADE)


def draw_pillar(image, x, y, height, wide=12):
    draw_ground_shadow(ImageDraw.Draw(image), x, y, wide // 2)

    def shape(pen):
        pen.rectangle((2, 3, wide + 1, height), fill=255)
        pen.rectangle((0, 0, wide + 3, 3), fill=255)
        pen.rectangle((0, height - 4, wide + 3, height), fill=255)

    prop(image, x, y, wide + 4, height, shape, RUIN, dark=3, details=lambda pen: pen.line((1, 4, wide + 1, 4), fill=COOL))


def draw_graveyard_gate(image, x, y):
    """Two pillars and an open iron gate under an iron arch."""
    draw = ImageDraw.Draw(image)
    draw.arc((x - 22, y - 50, x + 22, y - 14), 180, 360, fill=DEEP, width=3)
    draw.arc((x - 22, y - 51, x + 22, y - 15), 190, 290, fill=COOL_LIGHT)
    draw.line((x - 20, y - 32, x + 20, y - 32), fill=DEEP)
    for rod in range(x - 16, x + 17, 8):
        draw.line((rod, y - 32, rod, y - 32 - round(math.sqrt(max(0, 400 - (rod - x) ** 2)) * .8)), fill=DEEP)
    y_grid, x_grid = np.mgrid[-5:6, -5:6]  # a sickle moon on top
    paint(image, x - 5, y - 61, (np.hypot(x_grid, y_grid) < 4.6) & (np.hypot(x_grid - 2.5, y_grid + 1.5) > 3.8), MOONLIT)
    for side in (-1, 1):
        for i, rod in enumerate(range(3, 13, 3)):
            at = x + side * (20 - rod)
            draw.line((at, y - 24 + i * 2, at, y + i * 2 + 1), fill=DEEP)
        draw.line((x + side * 18, y - 20, x + side * 8, y - 13), fill=COOL_LIGHT)
        draw_pillar(image, x + side * 24, y + 2, 32)


def draw_mausoleum(image, x, y):
    """A small temple: steps, four columns, a cold light in the door, a gable with a moon."""
    draw = ImageDraw.Draw(image)
    box(draw, x - 42, y - 6, x + 58, y + 5, SHADE)
    # The roof behind the gable
    draw.polygon(((x - 46, y - 64), (x - 32, y - 104), (x + 32, y - 104), (x + 46, y - 64)), fill=ROOF_DARK)
    draw.polygon(((x - 46, y - 64), (x - 32, y - 104), (x, y - 104), (x, y - 88)), fill=ROOF)
    draw.line((x - 32, y - 104, x + 32, y - 104), fill=ROOF_LIGHT)
    for i, half in enumerate((48, 44, 40)):
        box(draw, x - half, y - 4 - i * 4, x + half, y - i * 4, COOL)
        draw.line((x - half, y - 4 - i * 4, x + half - 1, y - 4 - i * 4), fill=MOONLIT)
    box(draw, x - 38, y - 58, x + 38, y - 12, SHADE)
    box(draw, x - 12, y - 48, x + 12, y - 12, COOL)
    box(draw, x - 9, y - 45, x + 9, y - 12, DEEP)
    draw.polygon(((x - 5, y - 12), (x - 3, y - 36), (x + 3, y - 36), (x + 5, y - 12)), fill=WATER_LIGHT)
    draw.polygon(((x - 2, y - 12), (x - 1, y - 30), (x + 1, y - 30), (x + 2, y - 12)), fill=GLOW)
    for column in (-36, -19, 12, 29):
        box(draw, x + column, y - 58, x + column + 8, y - 12, COOL_LIGHT)
        box(draw, x + column, y - 58, x + column + 2, y - 12, MOONLIT)
        box(draw, x + column + 6, y - 58, x + column + 8, y - 12, COOL)
        for cap in (y - 58, y - 15):
            box(draw, x + column - 2, cap, x + column + 10, cap + 3, MOONLIT)
    prop(image, x, y - 56, 92, 34, lambda pen: (pen.polygon(((0, 25), (46, 0), (91, 25)), fill=255), pen.rectangle((0, 25, 91, 33), fill=255)), RUIN, dark=3)
    draw.polygon(((x - 32, y - 66), (x, y - 84), (x + 32, y - 66)), fill=COOL)
    draw.ellipse((x - 5, y - 78, x + 5, y - 68), fill=MOONLIT)
    draw.ellipse((x - 2, y - 79, x + 7, y - 70), fill=COOL)
    draw.line((x - 46, y - 64, x + 44, y - 64), fill=COOL)


def draw_round_tower(image, x, y, reach, front):
    """A round tower with a flat top; y is the middle of the top."""
    draw = ImageDraw.Draw(image)
    flat = reach * 3 // 4
    y_grid, x_grid = np.mgrid[0:flat + front, -reach:reach] + .5
    body = y_grid < front + flat * np.sqrt(1 - (x_grid / reach) ** 2)
    for mask, colour in ((body, CASTLE), (body & (x_grid < -reach * .7), CASTLE_LIGHT), (body & (x_grid > reach * .25), CASTLE_DARK)):
        paint(image, x - reach, y, mask, colour)
    draw.ellipse((x - reach, y - flat, x + reach - 1, y + flat), fill=CASTLE_LIGHT)
    draw.arc((x - reach, y - flat, x + reach - 1, y + flat), 130, 320, fill=CASTLE_EDGE)
    draw.ellipse((x - reach + 7, y - flat + 6, x + reach - 8, y + flat - 6), fill=CASTLE_DARK)
    draw.ellipse((x - reach + 8, y - flat + 9, x + reach - 9, y + flat - 6), fill=CASTLE)
    for i in range(12):
        angle = math.pi / 6 * (i + .5)
        px, py = x + math.cos(angle) * (reach - 4), y + math.sin(angle) * (flat - 3)
        box(draw, round(px) - 2, round(py) - 2, round(px) + 2, round(py) + 2, CASTLE_DARK)


def draw_lit_window(draw, x, y, wide, high, windows):
    """A window with its middle at x, y. `windows` collects the places for the lights of the game."""
    x0, y0 = x - wide // 2, y - high // 2
    box(draw, x0 - 1, y0 - 1, x0 + wide + 1, y0 + high + 1, CASTLE_DARK)
    box(draw, x0, y0, x0 + wide, y0 + high, GOLD)
    box(draw, x0, y0 + high // 2, x0 + wide, y0 + high, GOLD_LIGHT)
    draw.point(((x0, y0), (x0 + wide - 1, y0)), CASTLE_DARK)
    if wide > 4:
        draw.line((x0 + wide // 2, y0, x0 + wide // 2, y0 + high - 1), fill=WINDOW_DARK)
        draw.line((x0, y0 + high // 2, x0 + wide - 1, y0 + high // 2), fill=WINDOW_DARK)
    draw.line((x0 - 1, y0 + high, x0 + wide, y0 + high), fill=CASTLE_EDGE)
    windows.append((x0 + wide / 2, y0 + high / 2, wide, high))


def draw_hall(draw, x0, ridge, x1, eaves, foot, lit, windows):
    """A long building seen from the south: roof, and below it a front with windows. `lit` tells which ones are lit."""
    box(draw, x0 + 3, eaves, x1 - 3, foot, CASTLE)
    box(draw, x0 + 3, eaves, x1 - 3, eaves + 4, CASTLE_DARK)
    draw.polygon(((x0, eaves), (x0 + 8, ridge), (x1 - 8, ridge), (x1, eaves)), fill=ROOF)
    for row in range(ridge + 8, eaves - 2, 8):
        inset = 8 - 8 * (row - ridge) // (eaves - ridge)
        draw.line((x0 + inset, row, x1 - inset - 1, row), fill=ROOF_DARK)
    draw.polygon(((x1 - 14, ridge), (x1 - 8, ridge), (x1, eaves), (x1 - 10, eaves)), fill=ROOF_DARK)
    box(draw, x0 + 7, ridge - 1, x1 - 7, ridge + 1, ROOF_LIGHT)
    draw.line((x0, eaves, x0 + 8, ridge), fill=ROOF_LIGHT)
    box(draw, x0 - 1, eaves - 1, x1 + 1, eaves + 1, ROOF_LIGHT)
    step = (x1 - x0) / len(lit)
    for i, mark in enumerate(lit):
        x, y = round(x0 + step * (i + .5)), eaves + 12
        if mark == "#":
            draw_lit_window(draw, x, y, 6, 10, windows)
        elif mark == "o":
            box(draw, x - 3, y - 5, x + 3, y + 5, DEEP)
            draw.line((x - 4, y + 5, x + 3, y + 5), fill=CASTLE_LIGHT)


def draw_cone_tower(draw, x, tip, eaves, foot, reach, windows):
    """A round tower with a pointed roof."""
    for x0, x1, colour in ((-reach, reach, CASTLE), (-reach, -reach + 3, CASTLE_EDGE), (-reach + 3, -reach + 8, CASTLE_LIGHT), (reach - 7, reach, CASTLE_DARK)):
        box(draw, x + x0, eaves - 2, x + x1, foot, colour)
    wide = reach + 5
    for start, colour in ((-1, ROOF_LIGHT), (-.6, ROOF), (.25, ROOF_DARK)):
        draw.polygon(((x, tip), (x + wide * start, eaves + 4 * (1 - abs(start))), (x + wide // 2, eaves + 4), (x + wide, eaves)), fill=colour)
    draw.line((x + 1, tip, x + wide, eaves), fill=ROOF)
    draw.line((x - wide, eaves + 1, x - wide // 2, eaves + 5, x + wide // 2, eaves + 5, x + wide, eaves + 1), fill=DEEP)
    draw_lit_window(draw, x - 1, eaves + 17, 6, 10, windows)


def coloured(width, height, *layers):
    """A transparent picture with each mask filled with its colour (red, green, blue, opacity)."""
    pixels = np.zeros((height, width, 4), np.uint8)
    for mask, colour in layers:
        pixels[mask] = colour
    return Image.fromarray(pixels, "RGBA")


def bone_shapes(light, dark):
    """The pieces of a skeleton: light, with a dark pixel wherever nothing of the bone is below."""
    pieces = []
    for text in BONES:
        bone = drawn(text, {"#": light})
        solid = np.asarray(bone)[..., 3] > 0
        for y, x in zip(*np.nonzero(solid)):
            if y + 1 == bone.height or not solid[y + 1, x]:
                bone.putpixel((int(x), int(y)), (*dark, 255))
        pieces.append(bone)
    return pieces
