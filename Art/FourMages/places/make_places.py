"""Draws the place and the interface pieces of Four Mages (art pass 2). Needs Pillow and numpy.

Run from anywhere: python -I make_places.py <Sources folder> <output folder>
Everything is drawn here, in the colours of STYLE.md, except the two statues of the
courtyard: those come from Sources/dungeon-crawl and are brought back to the palette.
"""
import json
import math
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw


def rgb(text):
    return tuple(bytes.fromhex(text))


# Palette of STYLE.md
VOID, NIGHT, DUSK, SLATE = rgb("0d0b14"), rgb("1c1a2b"), rgb("2b2a40"), rgb("3d3c55")
STONE, STONE_LIGHT, BRICK, MOSS = rgb("4f4a63"), rgb("6f6678"), rgb("5a3b3a"), rgb("2f4a3c")
OUTLINE, BONE = rgb("1a1226"), rgb("a79fae")
GOLD, GOLD_LIGHT, DANGER, DANGER_DARK = rgb("d6a848"), rgb("ffe08a"), rgb("e0203a"), rgb("7a1c1c")
FLAME, WHITE = rgb("ff9420"), rgb("ffffff")
# Steps between two palette colours: the floor needs tones closer together than the palette has them
FLAG, FLAG_DARK = rgb("343349"), rgb("2f2e44")
GLOOM, MOSS_DARK, GRASS = rgb("15131f"), rgb("2e3c42"), rgb("1a2226")

# The picture is 76 by 52 metres at 16 pixels per metre; the walkable floor is 48 by 28 metres in its middle
WIDTH, HEIGHT = 1216, 832
MIDDLE_X, MIDDLE_Y = WIDTH // 2, HEIGHT // 2
LEFT, RIGHT, TOP, BOTTOM = MIDDLE_X - 384, MIDDLE_X + 384, MIDDLE_Y - 224, MIDDLE_Y + 224
DOOR_HALF = 40
CELL = 16


def metres(x, y):
    """A place in the game as a pixel of the picture."""
    return round(MIDDLE_X + x * 16), round(MIDDLE_Y - y * 16)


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


# ---------------------------------------------------------------- courtyard: floor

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


def draw_flagstone(draw, x0, y0, x1, y1, tone, edge, dice):
    """One worn stone with its joint on the right and at the bottom, and a chipped corner here and there."""
    box(draw, x0, y0, x1, y1, tone)
    draw.line((x1 - 1, y0, x1 - 1, y1 - 1), fill=DUSK)
    draw.line((x0, y1 - 1, x1 - 1, y1 - 1), fill=DUSK)
    for corner_x, side in ((x0, 1), (x1 - 2, -1)):
        for corner_y, down in ((y0, 1), (y1 - 2, -1)):
            if dice.random() < .5:
                draw.point((corner_x, corner_y), DUSK)
            if dice.random() < .12:
                draw.polygon(((corner_x, corner_y), (corner_x + 3 * side, corner_y), (corner_x, corner_y + 2 * down)), fill=DUSK)
    if edge != tone and x1 - x0 > 24 and dice.random() < .5:
        start = x0 + dice.randrange(2, 8)
        draw.line((start, y0, start + dice.randrange(8, x1 - x0 - 10), y0), fill=edge)
        draw.line((x0, y0 + 2, x0, y0 + dice.randrange(5, 12)), fill=edge)


def draw_flagstones(draw, dice):
    """The floor, with a lighter worn way from each of the three doors to the middle."""
    columns, rows = (RIGHT - LEFT) // CELL, (BOTTOM - TOP) // CELL
    y, x = np.mgrid[0:rows, 0:columns]
    path = (np.abs(y + .5 - rows / 2) < 3) | (np.abs(x + .5 - columns / 2) < 3) & (y < rows / 2)
    for free, tones, shares in ((~path, (FLAG, FLAG_DARK), (7, 3)), (path, (SLATE, FLAG), (14, 1))):
        for cx, cy, w, h in flagstone_layout(free, dice):
            x0, y0 = LEFT + cx * CELL, TOP + cy * CELL
            tone = dice.choices(tones, shares)[0]
            draw_flagstone(draw, x0, y0, x0 + w * CELL, y0 + h * CELL, tone, SLATE if tone == FLAG else FLAG, dice)


def draw_sun(image):
    """A worn sun, set into the floor in the middle. Where it is worn away the flagstones show."""
    reach = 97
    y, x = np.mgrid[-reach:reach, -reach:reach] + .5
    far, turn = np.hypot(x, y), np.arctan2(y, x)
    worn = (smooth_noise(2 * reach, 2 * reach, 15, 8) > .80) & (far > 40)
    sharp = np.abs((turn / (math.pi / 4) + .5) % 1 - .5) * 2
    between = np.abs((turn / (math.pi / 4)) % 1 - .5) * 2
    rays = (far > 36) & ((far < 82 - 62 * sharp) | (far < 64 - 58 * between))
    shapes = (
        (far < 96, DUSK), (far < 95, SLATE), (far < 86, DUSK), (far < 85, FLAG_DARK), (rays, SLATE),
        (far < 36, DUSK), (far < 35, FLAG), (far < 27, DUSK), (far < 26, SLATE))
    for mask, colour in shapes:
        paint(image, MIDDLE_X - reach, MIDDLE_Y - reach, mask & ~worn, colour)
    draw = ImageDraw.Draw(image)
    for i in range(24):
        angle = math.pi / 12 * (i + .5)
        ends = [(MIDDLE_X + math.cos(angle) * r, MIDDLE_Y + math.sin(angle) * r) for r in (87, 94)]
        draw.line(ends, fill=DUSK)


def draw_cracks(draw, dice, count):
    for _ in range(count):
        x, y = dice.uniform(LEFT + 30, RIGHT - 60), dice.uniform(TOP + 30, BOTTOM - 30)
        angle = dice.uniform(0, 2 * math.pi)
        points = [(x, y)]
        for _ in range(dice.randrange(3, 6)):
            angle += dice.uniform(-.8, .8)
            step = dice.uniform(5, 11)
            points.append((points[-1][0] + math.cos(angle) * step, points[-1][1] + math.sin(angle) * step))
        draw.line(points, fill=DUSK)
        fork = points[len(points) // 2]
        draw.line((fork, (fork[0] + math.cos(angle + 1.2) * 7, fork[1] + math.sin(angle + 1.2) * 7)), fill=DUSK)


def draw_moss(image):
    """Moss grows in from the walls and leaves the paths free."""
    w, h = RIGHT - LEFT, BOTTOM - TOP
    y, x = np.mgrid[0:h, 0:w]
    to_wall = np.minimum(np.minimum(x, w - x), np.minimum(y, h - y))
    close = np.clip(1 - to_wall / 52, 0, 1)
    path = (np.abs(y - h / 2) < DOOR_HALF + 6) | (np.abs(x - w / 2) < DOOR_HALF + 6) & (y < h / 2)
    joint = (np.asarray(image)[TOP:BOTTOM, LEFT:RIGHT] == DUSK).all(axis=2)
    by_joint = joint.copy()
    for shift in (-2, -1, 1, 2):
        by_joint |= np.roll(joint, shift, 0) | np.roll(joint, shift, 1)
    amount = smooth_noise(w, h, 30, 11) * .62 + smooth_noise(w, h, 5, 12) * .3 + close * .3 + by_joint * .12 - path * .6
    paint(image, LEFT, TOP, amount > .84, MOSS_DARK)
    paint(image, LEFT, TOP, amount > .95, MOSS)


def draw_wall_shadow(draw):
    """The light comes from the top left: the north and the west wall throw a shadow on the floor."""
    for depth, colour in ((11, DUSK), (5, NIGHT)):
        box(draw, LEFT, TOP, MIDDLE_X - DOOR_HALF, TOP + depth, colour)
        box(draw, MIDDLE_X + DOOR_HALF, TOP, RIGHT, TOP + depth, colour)
    for depth, colour in ((7, DUSK), (3, NIGHT)):
        box(draw, LEFT, TOP, LEFT + depth, MIDDLE_Y - DOOR_HALF, colour)
        box(draw, LEFT, MIDDLE_Y + DOOR_HALF, LEFT + depth, BOTTOM, colour)


def draw_old_bones(image, dice, count):
    """A few dull bones along the walls, where nobody fights."""
    for _ in range(count):
        bone = dice.choice(bone_shapes(STONE_LIGHT, STONE)).rotate(90 * dice.randrange(4), expand=True)
        x = dice.choice((dice.randrange(LEFT + 12, LEFT + 70), dice.randrange(RIGHT - 80, RIGHT - 16)))
        y = dice.choice((dice.randrange(TOP + 16, MIDDLE_Y - 60), dice.randrange(MIDDLE_Y + 60, BOTTOM - 14)))
        image.paste(bone, (x, y), bone)


def draw_floor(image):
    draw, dice = ImageDraw.Draw(image), random.Random(21)
    draw_flagstones(draw, dice)
    draw_cracks(draw, dice, 22)
    draw_sun(image)
    draw_moss(image)
    draw_old_bones(image, dice, 14)
    draw_wall_shadow(draw)


# ---------------------------------------------------------------- courtyard: castle around the floor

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


def draw_wall_top(draw, x0, y0, x1, y1, dice):
    """The walk on top of a thick wall: two long rows of slabs, seen from above."""
    box(draw, x0, y0, x1, y1, NIGHT)
    along = x1 - x0 > y1 - y0
    length, start = (x1 - x0, x0) if along else (y1 - y0, y0)
    middle = (y0 + y1) // 2 if along else (x0 + x1) // 2
    draw.line((x0, middle, x1 - 1, middle) if along else (middle, y0, middle, y1 - 1), fill=GLOOM)
    for side in range(2):
        at = start + dice.randrange(8, 30)
        while at < start + length:
            if along:
                draw.line((at, (y0, middle)[side], at, (middle, y1 - 1)[side]), fill=GLOOM)
            else:
                draw.line(((x0, middle)[side], at, (middle, x1 - 1)[side], at), fill=GLOOM)
            at += dice.randrange(22, 40)


def draw_battlements(draw, x0, x1, y, front=DUSK):
    """A row of teeth on the edge of a wall, seen from the front."""
    for x in range(x0, x1 - 9, 20):
        box(draw, x, y - 8, x + 12, y, front)
        box(draw, x, y - 11, x + 12, y - 8, SLATE if front == DUSK else DUSK)
        draw.line((x + 11, y - 8, x + 11, y - 1), fill=GLOOM)


def draw_roof(draw, x0, y0, x1, y1, dice):
    """A slate roof, seen from the south, with its ridge at the top."""
    box(draw, x0, y0, x1, y1, NIGHT)
    for row, y in enumerate(range(y0 + 7, y1, 7)):
        draw.line((x0, y, x1 - 1, y), fill=GLOOM)
        for x in range(x0 + 3 + row % 2 * 5, x1, 10):
            if dice.random() < .75:
                draw.line((x, y - 6, x, y), fill=GLOOM)
    for _ in range((x1 - x0) * (y1 - y0) // 900):
        x, y = dice.randrange(x0, x1 - 8), y0 + 7 * dice.randrange(0, max(1, (y1 - y0) // 7 - 1))
        box(draw, x, y + 1, x + 8, y + 7, GLOOM)
    box(draw, x0 - 2, y0 - 3, x1 + 2, y0, DUSK)
    box(draw, x0 - 2, y1 - 2, x1 + 2, y1, VOID)


def draw_building(draw, x0, y0, x1, y1, front, dice):
    """A dim castle building: a roof, and below it a front of `front` pixels high with narrow windows."""
    draw_masonry(draw, x0 + 4, y1 - front, x1 - 4, y1, GLOOM, VOID, NIGHT, dice, shown=.45)
    for x in range(x0 + 22, x1 - 20, 34):
        box(draw, x, y1 - front + 9, x + 6, y1 - front + 21, VOID)
        draw.line((x - 1, y1 - front + 21, x + 6, y1 - front + 21), fill=DUSK)
    draw_roof(draw, x0, y0, x1, y1 - front, dice)
    box(draw, x0 + 4, y1, x1 - 4, y1 + 4, VOID)


def draw_tower(draw, x0, y0, size, front, dice):
    """A square tower: its top with battlements seen from above, and its front below."""
    x1, y1 = x0 + size, y0 + size
    draw_masonry(draw, x0, y1, x1, y1 + front, GLOOM, VOID, NIGHT, dice, shown=.6)
    box(draw, x0, y0, x1, y1, DUSK)
    box(draw, x0 + 7, y0 + 7, x1 - 7, y1 - 7, GLOOM)
    for at in range(10, size - 8, 14):
        box(draw, x0 + at, y0, x0 + at + 5, y0 + 7, NIGHT)
        box(draw, x0 + at, y1 - 7, x0 + at + 5, y1, NIGHT)
        box(draw, x0, y0 + at, x0 + 7, y0 + at + 5, NIGHT)
        box(draw, x1 - 7, y0 + at, x1, y0 + at + 5, NIGHT)
    draw.line((x0, y0, x1 - 1, y0), fill=SLATE)
    draw.line((x0, y0, x0, y1 - 1), fill=SLATE)
    box(draw, x0, y1 - 1, x1, y1, VOID)


def draw_ground(image, draw, dice):
    """Dead grass around the castle, in two dim tones, with tufts."""
    box(draw, 0, 0, WIDTH, HEIGHT, GLOOM)
    paint(image, 0, 0, smooth_noise(WIDTH, HEIGHT, 38, 31) * .75 + smooth_noise(WIDTH, HEIGHT, 7, 32) * .25 > .56, GRASS)
    for _ in range(620):
        x, y = dice.randrange(4, WIDTH - 4), dice.randrange(4, HEIGHT - 4)
        draw.line((x, y, x - 1, y - 3), fill=NIGHT)
        draw.line((x + 2, y, x + 3, y - 2), fill=NIGHT)


def draw_grave(draw, x, y, kind):
    """A grave with its foot at x, y."""
    box(draw, x - 7, y - 1, x + 10, y + 3, VOID)
    if kind == 0:
        box(draw, x - 5, y - 13, x + 5, y, DUSK)
        box(draw, x - 4, y - 15, x + 4, y - 13, DUSK)
        draw.line((x - 4, y - 15, x + 3, y - 15), fill=SLATE)
        draw.line((x - 5, y - 13, x - 5, y - 1), fill=SLATE)
        box(draw, x - 2, y - 10, x + 3, y - 9, GLOOM)
        box(draw, x - 2, y - 7, x + 2, y - 6, GLOOM)
    elif kind == 1:
        box(draw, x - 1, y - 18, x + 3, y, DUSK)
        box(draw, x - 6, y - 13, x + 8, y - 9, DUSK)
        draw.line((x - 1, y - 18, x - 1, y - 1), fill=SLATE)
        draw.line((x - 6, y - 13, x + 7, y - 13), fill=SLATE)
    else:
        draw.polygon(((x - 6, y), (x - 6, y - 7), (x - 1, y - 9), (x + 2, y - 5), (x + 5, y - 6), (x + 5, y)), fill=DUSK)
        draw.line((x - 6, y - 7, x - 1, y - 9), fill=SLATE)


def draw_dead_tree(draw, x, y, height, dice):
    """A bare tree with its foot at x, y."""
    def branch(px, py, angle, length, thick):
        ex, ey = px + math.cos(angle) * length, py + math.sin(angle) * length
        draw.line((px, py, ex, ey), fill=VOID, width=thick)
        if thick > 1:
            draw.line((px - thick // 2, py, ex - thick // 2, ey), fill=DUSK)
        if length > 7:
            for turn in (dice.uniform(-.75, -.35), dice.uniform(.3, .7)):
                branch(ex, ey, angle + turn, length * dice.uniform(.6, .78), max(1, thick - 2))

    draw.ellipse((x - 14, y - 4, x + 16, y + 5), fill=VOID)
    branch(x, y, -math.pi / 2 + dice.uniform(-.12, .12), height * .34, 6)


def draw_fence(draw, x0, x1, y):
    draw.line((x0, y - 10, x1, y - 10), fill=DUSK)
    draw.line((x0, y - 3, x1, y - 3), fill=NIGHT)
    for x in range(x0, x1 + 1, 7):
        draw.line((x, y - 14, x, y), fill=DUSK)


def draw_gardens(draw, dice):
    """Graves, trees and roofs to the left, to the right and below. Nothing here is as bright as the floor."""
    for x0, x1 in ((0, LEFT - 88), (RIGHT + 88, WIDTH)):
        for x in range(x0, x1, 26):
            box(draw, x + 1, MIDDLE_Y - 18 + dice.randrange(-3, 4), x + 24, MIDDLE_Y + 16 + dice.randrange(-3, 4), NIGHT)
    draw_building(draw, -10, 24, 158, 104, 30, dice)
    draw_building(draw, 1058, 24, 1230, 104, 30, dice)
    draw_building(draw, -10, 150, 150, 262, 34, dice)
    draw_building(draw, 1052, 560, 1230, 690, 36, dice)
    draw_tower(draw, 1118, 150, 72, 54, dice)
    draw_tower(draw, 22, 622, 64, 50, dice)
    for x in range(1098, 1210, 34):
        for y in (318, 350):
            draw_grave(draw, x + dice.randrange(-3, 4), y + dice.randrange(-2, 3), dice.randrange(3))
    for x in range(22, 130, 38):
        for y in (512, 548, 584):
            if dice.random() < .8:
                draw_grave(draw, x + dice.randrange(-3, 4), y + dice.randrange(-2, 3), dice.randrange(3))
    for x in range(250, 980, 44):
        for y in (768, 804):
            if dice.random() < .62:
                draw_grave(draw, x + dice.randrange(-8, 9), y + dice.randrange(-3, 4), dice.randrange(3))
    for x, y, height in ((60, 352, 74), (104, 484, 58), (1112, 516, 76), (1180, 470, 60), (212, 800, 72), (1030, 806, 70), (566, 790, 60)):
        draw_dead_tree(draw, x, y, height, dice)
    draw_fence(draw, 0, 148, 618)
    draw_fence(draw, 1084, 1215, 374)


def draw_castle_behind(draw, dice):
    """Roofs and towers behind the north wall."""
    box(draw, 168, 0, WIDTH - 168, TOP - 64, VOID)
    for x0, y0, x1 in ((166, 22, 330), (396, 10, 520), (696, 10, 820), (888, 22, 1050)):
        draw_building(draw, x0, y0, x1, TOP - 72, 30, dice)
    for x0 in (334, 826):
        draw_tower(draw, x0, 12, 56, 60, dice)
    draw_building(draw, 528, -8, 688, TOP - 90, 30, dice)


def draw_north_wall(draw, dice):
    box(draw, LEFT - 40, TOP - 78, RIGHT + 40, TOP - 64, NIGHT)
    draw_masonry(draw, LEFT, TOP - 64, RIGHT, TOP, DUSK, NIGHT, FLAG_DARK, dice)
    draw_battlements(draw, LEFT - 36, RIGHT + 40, TOP - 64)
    box(draw, LEFT, TOP - 64, RIGHT, TOP - 62, STONE)
    box(draw, LEFT, TOP - 62, RIGHT, TOP - 60, NIGHT)
    box(draw, LEFT, TOP - 6, RIGHT, TOP, NIGHT)
    for away in (248, 304, 366):  # between the torches, the candles and the cages
        for x in (MIDDLE_X - away, MIDDLE_X + away):
            box(draw, x - 7, TOP - 60, x + 7, TOP, FLAG_DARK)
            draw.line((x - 7, TOP - 60, x - 7, TOP - 1), fill=SLATE)
            draw.line((x + 6, TOP - 60, x + 6, TOP - 1), fill=NIGHT)


def draw_side_walls(draw, dice):
    for x0, x1, inner in ((LEFT - 40, LEFT, LEFT - 1), (RIGHT, RIGHT + 40, RIGHT)):
        draw_wall_top(draw, x0, TOP - 64, x1, BOTTOM + 34, dice)
        draw.line((x0, TOP - 64, x0, BOTTOM + 34), fill=VOID)
        draw.line((x1 - 1, TOP - 64, x1 - 1, BOTTOM + 34), fill=VOID)
        draw.line((inner, TOP, inner, BOTTOM), fill=STONE)


def draw_south_wall(draw, dice):
    draw_wall_top(draw, LEFT - 40, BOTTOM, RIGHT + 40, BOTTOM + 34, dice)
    draw.line((LEFT, BOTTOM, RIGHT - 1, BOTTOM), fill=STONE)
    draw_masonry(draw, LEFT - 40, BOTTOM + 34, RIGHT + 40, BOTTOM + 86, GLOOM, VOID, NIGHT, dice, shown=.5)
    draw_battlements(draw, LEFT - 36, RIGHT + 40, BOTTOM + 38, NIGHT)
    for x in range(LEFT - 30, RIGHT + 30, 92):
        box(draw, x, BOTTOM + 44, x + 18, BOTTOM + 94, NIGHT)
        box(draw, x, BOTTOM + 42, x + 18, BOTTOM + 46, DUSK)
        draw.line((x + 17, BOTTOM + 46, x + 17, BOTTOM + 93), fill=VOID)
    box(draw, LEFT - 40, BOTTOM + 92, RIGHT + 40, BOTTOM + 97, VOID)


def draw_side_door(draw, side, dice):
    """A gatehouse in the west (-1) or east (1) wall: a passage that goes down into the dark."""
    edge = LEFT if side < 0 else RIGHT
    upper, lower = MIDDLE_Y - DOOR_HALF, MIDDLE_Y + DOOR_HALF

    def part(near, far, y0, y1, colour):
        """A box between two distances from the edge of the floor, outwards."""
        xs = sorted((edge + side * near, edge + side * far))
        box(draw, xs[0], y0, xs[1], y1, colour)

    def span(near, far):
        return sorted((edge + side * near, edge + side * far))

    part(0, 88, upper - 84, lower + 44, VOID)
    for y0, y1 in ((upper - 82, upper - 40), (lower, lower + 42)):
        x0, x1 = span(0, 86)
        box(draw, x0, y0, x1, y1, NIGHT)
        draw.rectangle((x0, y0, x1 - 1, y1 - 1), outline=DUSK)
        draw.rectangle((x0 + 7, y0 + 7, x1 - 8, y1 - 8), outline=GLOOM)
        for x in range(x0 + 12, x1 - 10, 16):
            box(draw, x, y0 + 1, x + 6, y0 + 7, GLOOM)
            box(draw, x, y1 - 7, x + 6, y1 - 1, GLOOM)
    # The end of the wall, seen from the front, with its corner stones and the open door against it
    x0, x1 = span(0, 86)
    draw_masonry(draw, x0, upper - 40, x1, upper, NIGHT, GLOOM, DUSK, dice)
    for row in range(5):
        part(0, 12 if row % 2 else 8, upper - 40 + row * 8, upper - 33 + row * 8, STONE)
    part(16, 42, upper - 33, upper, VOID)
    part(17, 41, upper - 32, upper, BRICK)
    for plank in (23, 29, 35):
        part(plank, plank + 1, upper - 32, upper, OUTLINE)
    for band in (upper - 27, upper - 9):
        part(17, 41, band, band + 2, STONE)
    # Steps: light at the floor, black at the end
    part(-3, 0, upper + 1, lower - 1, STONE)
    for near, far, colour in ((0, 9, STONE), (9, 20, SLATE), (20, 32, DUSK), (32, 46, NIGHT), (46, 86, VOID)):
        part(near, far, upper, lower, colour)
        part(far - 1, far, upper, lower, VOID)
    part(0, 2, upper, lower, STONE_LIGHT)
    part(0, 46, upper, upper + 3, NIGHT)
    for y0 in (upper - 4, lower - 4):
        part(-4, 8, y0, y0 + 8, STONE)
        part(-4, 8, y0, y0 + 2, STONE_LIGHT)


def draw_north_door(image, draw):
    """An arch in the north wall with light steps in front of a black passage."""
    half, rise, foot = DOOR_HALF, 30, TOP
    spring = foot - 44
    house = half + 18
    box(draw, MIDDLE_X - house, spring - rise - 16, MIDDLE_X + house, foot, DUSK)
    draw.rectangle((MIDDLE_X - house, spring - rise - 16, MIDDLE_X + house - 1, foot), outline=NIGHT)
    draw_battlements(draw, MIDDLE_X - house, MIDDLE_X + house, spring - rise - 14)
    box(draw, MIDDLE_X - house, spring - rise - 15, MIDDLE_X + house, spring - rise - 13, STONE)
    for grow, colour in ((9, NIGHT), (8, STONE), (1, OUTLINE), (0, VOID)):
        draw.ellipse((MIDDLE_X - half - grow, spring - rise - grow, MIDDLE_X + half + grow - 1, spring + rise + grow), fill=colour)
        box(draw, MIDDLE_X - half - grow, spring, MIDDLE_X + half + grow, foot, colour)
    for i in range(1, 10):
        angle = math.pi / 10 * i
        near, far = ((MIDDLE_X + math.cos(angle) * (half + r), spring - math.sin(angle) * (rise + r)) for r in (2, 7))
        draw.line((near, far), fill=NIGHT)
    for y in range(spring + 4, foot, 10):
        for x in (MIDDLE_X - half - 8, MIDDLE_X + half + 1):
            draw.line((x, y, x + 6, y), fill=NIGHT)
    box(draw, MIDDLE_X - 4, spring - rise - 10, MIDDLE_X + 4, spring - rise + 2, STONE_LIGHT)
    for depth, colour in ((20, NIGHT), (14, DUSK), (8, SLATE), (2, STONE)):
        box(draw, MIDDLE_X - half, foot - depth, MIDDLE_X + half, foot - depth + 6, colour)
        draw.line((MIDDLE_X - half, foot - depth + 5, MIDDLE_X + half - 1, foot - depth + 5), fill=VOID)
    box(draw, MIDDLE_X - half - 2, foot, MIDDLE_X + half + 2, foot + 4, STONE)
    box(draw, MIDDLE_X - half - 2, foot, MIDDLE_X + half + 2, foot + 1, STONE_LIGHT)
    box(draw, MIDDLE_X - half - 2, foot + 4, MIDDLE_X + half + 2, foot + 5, DUSK)


def draw_candles(draw, x):
    """Five candles on an iron stand against the north wall. The game puts a light at 15.6 metres."""
    _, flame_y = metres(0, 15.6)
    for i, lift in enumerate((3, 1, 0, 1, 3)):
        cx = x - 14 + i * 7
        top = flame_y + lift
        draw.point((cx, top - 3), FLAME)
        box(draw, cx - 1, top - 2, cx + 1, top, GOLD_LIGHT)
        draw.point((cx, top), FLAME)
        box(draw, cx - 1, top + 1, cx + 1, top + 7, BONE)
        draw.point((cx, top + 6), STONE_LIGHT)
    box(draw, x - 16, flame_y + 9, x + 17, flame_y + 11, STONE)
    box(draw, x - 1, flame_y + 11, x + 1, flame_y + 23, STONE)
    box(draw, x - 6, flame_y + 22, x + 6, flame_y + 24, STONE)


def draw_cage(draw, x, y):
    """An empty iron cage that hangs on a chain from x, y."""
    for link in range(y, y + 14, 4):
        box(draw, x - 1, link, x + 1, link + 3, SLATE)
    draw.ellipse((x - 10, y + 14, x + 9, y + 32), fill=NIGHT, outline=STONE)
    box(draw, x - 10, y + 23, x + 10, y + 46, NIGHT)
    for bar in (-10, -5, 0, 4, 9):
        draw.line((x + bar, y + (23 if abs(bar) > 8 else 16), x + bar, y + 46), fill=STONE)
    for band in (y + 24, y + 45):
        box(draw, x - 11, band, x + 11, band + 2, STONE)
        draw.line((x - 11, band, x - 4, band), fill=STONE_LIGHT)


def to_palette(image, ramp, brightness=1.0):
    """Brings a picture from Sources back to a few palette colours, by its brightness."""
    pixels = np.asarray(image.convert("RGBA")).astype(float)
    light = pixels[..., :3] @ (.299, .587, .114) * brightness
    solid = pixels[..., 3] > 127
    beside = np.pad(solid, 1)
    solid &= (beside[1:-1, :-2] | beside[1:-1, 2:]) & (beside[:-2, 1:-1] | beside[2:, 1:-1])  # no lone pixels
    steps = np.quantile(light[solid], np.linspace(0, 1, len(ramp) + 1)[1:-1])
    colours = np.array(ramp, np.uint8)[np.digitize(light, steps)]
    return Image.fromarray(np.dstack((colours, (solid * 255).astype(np.uint8))), "RGBA")


def draw_wall_ornaments(image, draw, sources):
    for x in (-17, -9.4, 9.4, 17):
        draw_candles(draw, metres(x, 0)[0])
    statue = to_palette(Image.open(sources / "dungeon-crawl/statue_archer.png"), (OUTLINE, DUSK, STONE, STONE_LIGHT))
    for x, flip in ((MIDDLE_X - 84, False), (MIDDLE_X + 52, True)):
        figure = statue.transpose(Image.FLIP_LEFT_RIGHT) if flip else statue
        image.paste(figure, (x, TOP - 30), figure)
    for x in (-12, 12):
        draw_cage(draw, metres(x, 0)[0], TOP - 60)


def courtyard(sources):
    image = Image.new("RGB", (WIDTH, HEIGHT), GLOOM)
    draw, dice = ImageDraw.Draw(image), random.Random(4)
    draw_ground(image, draw, dice)
    draw_gardens(draw, dice)
    draw_castle_behind(draw, dice)
    draw_floor(image)
    draw_side_walls(draw, dice)
    draw_south_wall(draw, dice)
    draw_north_wall(draw, dice)
    for side in (-1, 1):
        draw_side_door(draw, side, dice)
    draw_north_door(image, draw)
    draw_wall_ornaments(image, draw, sources)
    return image


# ---------------------------------------------------------------- the world outside the walls

# Moonlight outside: cool steps next to the palette, so that the warm purple floor and the fighters stand out
DEEP, SHADE, GROUND, GROUND_LIGHT = rgb("0c1216"), rgb("131f24"), rgb("19292c"), rgb("1e3235")
WAY, WAY_LIGHT = rgb("283e3f"), rgb("314a4a")
COOL, COOL_LIGHT, MOONLIT, MOON = rgb("2d4747"), rgb("3f5f5c"), rgb("5f8683"), rgb("9ccabd")
WATER_DEEP, WATER, WATER_LIGHT, WATER_EDGE = rgb("10252a"), rgb("173539"), rgb("1f4547"), rgb("3a6b66")
BEHIND, ROOF_DARK, ROOF, ROOF_LIGHT = rgb("0f1620"), rgb("18242f"), rgb("20313f"), rgb("3a5464")
CASTLE_DARK, CASTLE, CASTLE_LIGHT, CASTLE_EDGE = rgb("1a1e2e"), rgb("272c42"), rgb("343b54"), rgb("4d5873")
WOOD_DARK, WOOD, WOOD_LIGHT = rgb("23242b"), rgb("45433f"), rgb("65625a")
CAP_DARK, CAP, CAP_LIGHT, GLOW = rgb("2a2c50"), rgb("414275"), rgb("6464a0"), rgb("6fc4bd")
WINDOW_DARK = rgb("8a6030")
RUIN = (COOL_LIGHT, MOONLIT, COOL)
FAR_RUIN = (COOL, COOL_LIGHT, GROUND_LIGHT)
CASTLE_STONE = (CASTLE, CASTLE_EDGE, CASTLE_DARK)

WALL_LEFT, WALL_RIGHT, MOAT_TOP = LEFT - 40, RIGHT + 40, BOTTOM + 40
MOON_X, MOON_Y = 664, 706
BRIDGE_X = 880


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


def near_line(points, radius, seed):
    """Mask of everything within `radius` of a line through the points, with a slightly uneven edge."""
    y, x = np.mgrid[0:HEIGHT, 0:WIDTH]
    nearest = np.full((HEIGHT, WIDTH), 1e9)
    for (ax, ay), (bx, by) in zip(points, points[1:]):
        dx, dy = bx - ax, by - ay
        along = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1)
        nearest = np.minimum(nearest, np.hypot(x - ax - along * dx, y - ay - along * dy))
    return nearest + smooth_noise(WIDTH, HEIGHT, 13, seed) * 7 - 3.5 < radius


# ---- ground and water

WAYS = (
    ((-10, 416), (150, 416)), ((74, 290), (74, 416)), ((74, 416), (76, 500), (60, 570), (66, 640), (96, 700)),
    ((1070, 416), (1226, 416)), ((1148, 356), (1148, 416)), ((1148, 416), (1146, 500)),
    ((BRIDGE_X, 740), (BRIDGE_X, 776), (780, 800), (600, 794), (420, 804), (300, 840)), ((432, 742), (430, 804)),
)


def outside_ground(image):
    """Grass in two wide, quiet tones, and the trodden ways."""
    image.paste(GROUND, (0, 0, WIDTH, HEIGHT))
    paint(image, 0, 0, smooth_noise(WIDTH, HEIGHT, 62, 31) * .8 + smooth_noise(WIDTH, HEIGHT, 15, 32) * .2 > .57, GROUND_LIGHT)
    ways = np.zeros((HEIGHT, WIDTH), bool)
    for i, points in enumerate(WAYS):
        ways |= near_line(points, 10 if i not in (0, 3) else 17, 50)
    paint(image, 0, 0, ways, WAY)
    paint(image, 0, 0, np.roll(ways, 1, 0) & ~ways, SHADE)
    draw, dice = ImageDraw.Draw(image), random.Random(12)
    for _ in range(420):  # worn slabs in the ways
        x, y, w, h = dice.randrange(WIDTH - 12), dice.randrange(HEIGHT - 8), dice.randrange(6, 12), dice.randrange(4, 7)
        if ways[max(0, y - 2):y + h + 2, max(0, x - 2):x + w + 2].all():
            box(draw, x, y, x + w, y + h, WAY_LIGHT)
            draw.line((x, y + h, x + w - 1, y + h), fill=GROUND_LIGHT)
    for _ in range(80):  # tufts, in small groups
        x, y = dice.randrange(8, WIDTH - 12), dice.randrange(40, HEIGHT - 8)
        if not ways[y - 5:y + 3, x - 6:x + 12].any():
            for step in range(dice.randrange(2, 4)):
                tuft_x, tuft_y = x + step * 6, y + step % 2 * 3
                draw.line((tuft_x, tuft_y, tuft_x - 2, tuft_y - 4), fill=COOL)
                draw.line((tuft_x + 1, tuft_y, tuft_x + 1, tuft_y - 5), fill=COOL)
                draw.line((tuft_x + 2, tuft_y, tuft_x + 4, tuft_y - 3), fill=COOL)


def shores():
    """Upper and lower edge of the moat for every column of the picture."""
    wave = smooth_noise(WIDTH, 2, 46, 61)[0], smooth_noise(WIDTH, 2, 58, 62)[0]
    upper, lower = 690 + wave[0] * 18, 743 + wave[1] * 14
    upper[WALL_LEFT:WALL_RIGHT] = MOAT_TOP
    return upper.astype(int), lower.astype(int)


def draw_moat(image):
    upper, lower = shores()
    y, x = np.mgrid[0:HEIGHT, 0:WIDTH]
    wet = (y >= upper) & (y < lower)
    wall = (x >= WALL_LEFT) & (x < WALL_RIGHT)
    paint(image, 0, 0, (y >= upper - 5) & (y < upper) & ~wall, SHADE)  # the steep side of the near bank
    paint(image, 0, 0, (y >= upper - 6) & (y < upper - 5) & ~wall, COOL)
    paint(image, 0, 0, wet, WATER)
    # Long calm streaks: the noise is stretched sideways
    calm = np.asarray(Image.fromarray((smooth_noise(WIDTH // 8, HEIGHT, 7, 63) * 255).astype(np.uint8)).resize((WIDTH, HEIGHT), Image.NEAREST))
    paint(image, 0, 0, wet & (calm > 158), WATER_LIGHT)
    teeth = wall & (y < MOAT_TOP + 9 + 5 * ((x - WALL_LEFT + 2) % 20 < 12))  # the wall mirrored in the water
    paint(image, 0, 0, wet & (teeth | (y < upper + 4)), WATER_DEEP)
    paint(image, 0, 0, (y == lower - 1) & (calm[0] > 90), WATER_EDGE)
    paint(image, 0, 0, (y >= lower) & (y < lower + 2), COOL)
    draw, dice = ImageDraw.Draw(image), random.Random(5)
    for _ in range(46):
        column, length = dice.randrange(10, WIDTH - 30), dice.randrange(7, 18)
        row = dice.randrange(upper[column] + 16, max(upper[column] + 17, lower[column] - 5))
        draw.line((column, row, column + length, row), fill=WATER_EDGE if dice.random() < .3 else WATER_LIGHT)


def draw_moon_mirror(draw):
    """The moon in the water: a disc cut into stripes, with a path of light above and below it."""
    for dy in range(-9, 10):
        half = round(math.sqrt(1 - (dy / 9.5) ** 2) * 17)
        shift = (0, 1, -1, 2, 0, -2)[dy % 6]
        if dy % 5 == 3:
            draw.line((MOON_X - half // 2 + shift, MOON_Y + dy, MOON_X + half - 3, MOON_Y + dy), fill=MOONLIT)
        else:
            draw.line((MOON_X - half + shift, MOON_Y + dy, MOON_X + half + shift, MOON_Y + dy), fill=MOON)
    for x, y, w, h in ((-6, -5, 7, 3), (4, 0, 6, 3), (-3, 5, 4, 2)):
        draw.ellipse((MOON_X + x, MOON_Y + y, MOON_X + x + w, MOON_Y + y + h), fill=rgb("8bb5b6"))
    for dy, half, shift in ((-17, 7, 2), (-13, 12, -2), (12, 21, 3), (16, 14, -5), (20, 19, 4), (25, 10, -3), (30, 13, 2)):
        draw.line((MOON_X - half + shift, MOON_Y + dy, MOON_X + half + shift, MOON_Y + dy), fill=MOONLIT if abs(dy) < 20 else WATER_EDGE)


def draw_reeds(draw, x, y, count, seed):
    dice = random.Random(seed)
    for i in range(count):
        foot, height, bend = x + i * 3 + dice.randrange(-1, 2), dice.randrange(11, 23), dice.choice((-2, -1, 1, 2))
        draw.line((foot, y, foot, y - height // 2, foot + bend, y - height), fill=DEEP if i % 3 else COOL_LIGHT)
        if i % 3 == 1:
            box(draw, foot + bend - 1, y - height - 4, foot + bend + 1, y - height + 2, WOOD)


# ---- trees, graves and small things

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


# ---- the east: a ruined chapel and a garden of giant mushrooms

def draw_chapel(image, x, y):
    """A chapel without a roof. Its front still stands, with half of the rose window."""
    draw = ImageDraw.Draw(image)
    left, right = x - 52, x + 52
    box(draw, left, y - 178, right, y - 60, SHADE)
    for row in range(y - 170, y - 90, 18):  # the floor of the nave, and what is left of its pillars
        draw.line((left + 8, row, right - 8, row), fill=GROUND)
    # The far wall with three tall windows
    far = y - 176
    prop(image, x, far, 104, 50, lambda pen: pen.polygon(((0, 49), (0, 12), (8, 8), (20, 10), (34, 0), (62, 2), (70, 14), (80, 12), (88, 24), (103, 22), (103, 49)), fill=255), FAR_RUIN, dark=3)
    for window in (-30, 0, 26):
        top = far - (36 if window <= 0 else 24)
        draw.ellipse((x + window - 6, top - 6, x + window + 6, top + 6), fill=DEEP)
        box(draw, x + window - 6, top, x + window + 7, far - 6, DEEP)
        draw.line((x + window, top - 4, x + window, far - 7), fill=COOL)
        draw.polygon(((x + window - 4, far), (x + window + 5, far), (x + window + 17, far + 24), (x + window + 6, far + 24)), fill=COOL)  # moonlight through the window
    # The side walls seen from above, the right one broken
    for x0, parts in ((left, ((y - 200, y - 70),)), (right - 10, ((y - 196, y - 158), (y - 136, y - 70)))):
        for y0, y1 in parts:
            box(draw, x0, y0, x0 + 10, y1, COOL)
            draw.line((x0, y0, x0, y1), fill=MOONLIT)
            draw.line((x0, y0, x0 + 9, y0), fill=MOONLIT)
            draw.line((x0 + 9, y0 + 1, x0 + 9, y1), fill=GROUND_LIGHT)
    for column, height in ((-28, 22), (22, 12)):
        draw_pillar(image, x + column, y - 128, height, 8)
    # The front
    draw.ellipse((left - 2, y - 6, right + 16, y + 8), fill=SHADE)

    def front(pen):
        pen.polygon(((4, 139), (4, 68), (14, 58), (52, 8), (60, 12), (66, 24), (74, 30), (76, 44), (88, 52), (92, 68), (102, 74), (102, 139)), fill=255)
        pen.rectangle((0, 62, 12, 139), fill=255)
        pen.polygon(((0, 62), (6, 48), (12, 62)), fill=255)
        pen.rectangle((96, 84, 108, 139), fill=255)

    def openings(pen):
        for course in range(50, 138, 11):  # a few joints, only on the quiet parts
            pen.line((16, course + 11, 27, course + 11), fill=COOL)
            pen.line((80, course + 16, 92, course + 16), fill=COOL)
        pen.line((12, 64, 12, 139), fill=COOL)
        pen.line((96, 84, 96, 139), fill=COOL)
        # The rose window: cold glass, a stone wheel, and a hole where the right upper part fell out
        cx, cy, reach = 54, 58, 19
        pen.ellipse((cx - reach - 3, cy - reach - 3, cx + reach + 3, cy + reach + 3), fill=MOONLIT)
        pen.ellipse((cx - reach, cy - reach, cx + reach, cy + reach), fill=DEEP)
        for petal in range(8):
            angle = math.pi / 4 * (petal + .5)
            px, py = cx + math.cos(angle) * 12.5, cy + math.sin(angle) * 12.5
            if petal not in (6, 7, 0):
                pen.ellipse((px - 4, py - 4, px + 4, py + 4), fill=WATER_EDGE if petal % 2 else GLOW)
        for spoke in range(8):
            if spoke not in (7, 0):
                angle = math.pi / 4 * spoke
                pen.line((cx + math.cos(angle) * 5, cy + math.sin(angle) * 5, cx + math.cos(angle) * reach, cy + math.sin(angle) * reach), fill=MOONLIT)
        pen.ellipse((cx - 5, cy - 5, cx + 5, cy + 5), fill=MOONLIT)
        pen.ellipse((cx - 2, cy - 2, cx + 2, cy + 2), fill=DEEP)
        # The door
        for grow, colour in ((5, MOONLIT), (4, COOL), (0, DEEP)):
            pen.ellipse((54 - 13 - grow, 92 - grow, 54 + 13 + grow, 122 + grow), fill=colour)
            pen.rectangle((54 - 13 - grow, 107, 54 + 13 + grow, 139), fill=colour)
        pen.rectangle((41, 133, 67, 136), fill=COOL)
        pen.rectangle((41, 137, 67, 139), fill=COOL_LIGHT)

    prop(image, x, y, 109, 140, front, RUIN, dark=3, details=openings)
    for dx, dy, size in ((44, 8, 12), (60, 2, 8), (57, 13, 7), (30, 11, 6), (-40, 7, 7)):
        prop(image, x + dx, y + dy, size, size * 3 // 4, lambda pen: pen.rectangle((0, 0, 20, 20), fill=255), RUIN)


def draw_mushroom(image, x, y, wide, stem):
    """A giant mushroom that lights the ground below it a little."""
    draw = ImageDraw.Draw(image)
    high, neck = wide * 9 // 20, max(3, wide // 7)
    draw.ellipse((x - wide // 2, y - wide // 7, x + wide // 2 + 4, y + wide // 6), fill=rgb("243b45"))
    draw.ellipse((x - wide // 4, y - 3, x + wide // 3 + 3, y + 3), fill=GROUND)
    top = y - stem
    draw.polygon(((x - neck, y), (x - neck + 1, top), (x + neck - 1, top), (x + neck, y), (x, y + 2)), fill=COOL_LIGHT)
    draw.polygon(((x - neck, y), (x - neck + 1, top), (x - 1, top), (x - neck // 2, y)), fill=MOONLIT)
    gill = max(2, wide // 9)
    draw.ellipse((x - wide // 2 + 2, top - gill, x + wide // 2 - 2, top + gill), fill=WATER_EDGE)
    draw.arc((x - wide // 2 + 2, top - gill, x + wide // 2 - 2, top + gill), 15, 165, fill=GLOW)
    y_grid, x_grid = np.mgrid[0:high, 0:wide] + .5
    far = ((x_grid - wide / 2) / (wide / 2)) ** 2 + ((y_grid - high) / high) ** 2
    lit = ((x_grid - wide * .36) / (wide * .37)) ** 2 + ((y_grid - high * .62) / (high * .56)) ** 2 < 1
    bright = ((x_grid - wide * .33) / (wide * .2)) ** 2 + ((y_grid - high * .38) / (high * .22)) ** 2 < 1
    cap = coloured(wide, high, (far < 1, (*CAP_DARK, 255)), ((far < 1) & lit, (*CAP, 255)), ((far < 1) & bright, (*CAP_LIGHT, 255)))
    image.paste(cap, (x - wide // 2, top - high + 1), cap)
    for dx, dy, size in ((.05, .72, .09), (-.24, .36, .07), (.27, .38, .07), (.03, .3, .05)):
        reach = max(1, round(wide * size / 1.3))
        draw.ellipse((x + wide * dx - reach, top - high * dy - reach * .7, x + wide * dx + reach, top - high * dy + reach * .7), fill=GLOW)


def draw_well(image, x, y):
    draw = ImageDraw.Draw(image)
    draw.ellipse((x - 20, y - 7, x + 27, y + 7), fill=SHADE)
    prop(image, x, y + 4, 40, 28, lambda pen: (pen.ellipse((0, 0, 39, 16), fill=255), pen.rectangle((0, 8, 39, 19), fill=255), pen.ellipse((0, 11, 39, 27), fill=255)), RUIN, dark=5)
    draw.ellipse((x - 15, y - 22, x + 14, y - 11), fill=DEEP)
    draw.arc((x - 15, y - 22, x + 14, y - 11), 20, 160, fill=WATER_EDGE)
    for joint in (-10, 2, 12):
        draw.line((x + joint, y - 6, x + joint, y + 1), fill=COOL)
    for post in (-18, 16):
        box(draw, x + post, y - 46, x + post + 3, y - 12, WOOD)
        draw.line((x + post, y - 46, x + post, y - 13), fill=WOOD_LIGHT)
    draw.line((x - 16, y - 35, x + 16, y - 35), fill=WOOD)
    draw.line((x, y - 35, x, y - 24), fill=WOOD_LIGHT)
    box(draw, x - 4, y - 25, x + 5, y - 17, WOOD)
    draw.line((x - 4, y - 25, x + 4, y - 25), fill=WOOD_LIGHT)
    draw.polygon(((x - 26, y - 42), (x - 16, y - 62), (x + 16, y - 62), (x + 26, y - 42)), fill=ROOF)
    draw.line((x - 16, y - 62, x + 16, y - 62), fill=MOONLIT)
    draw.line((x - 26, y - 42, x + 26, y - 42), fill=DEEP)
    for row in (y - 56, y - 49):
        half = 16 + (row - y + 62) // 2
        draw.line((x - half, row, x + half, row), fill=ROOF_DARK)


# ---- the south: low wall, bridge, jetty, boat

def draw_low_south_wall(image):
    """A low wall: first its walk, then the teeth on the outer edge, then a short front above the water."""
    draw = ImageDraw.Draw(image)
    box(draw, WALL_LEFT, BOTTOM + 1, WALL_RIGHT, MOAT_TOP, CASTLE)
    box(draw, WALL_LEFT, BOTTOM + 1, WALL_RIGHT, BOTTOM + 3, CASTLE_DARK)
    dice = random.Random(41)
    at = WALL_LEFT + 24
    while at < WALL_RIGHT:
        draw.line((at, BOTTOM + 3, at, BOTTOM + 18), fill=CASTLE_DARK)
        at += dice.randrange(30, 52)
    box(draw, WALL_LEFT, BOTTOM + 18, WALL_RIGHT, BOTTOM + 20, CASTLE_LIGHT)
    draw_masonry(draw, WALL_LEFT, BOTTOM + 20, WALL_RIGHT, MOAT_TOP, CASTLE_DARK, DEEP, rgb("20253a"), dice, shown=0)
    for x in range(WALL_LEFT + 4, WALL_RIGHT - 10, 20):
        box(draw, x, BOTTOM + 11, x + 12, BOTTOM + 18, CASTLE_LIGHT)
        draw.line((x, BOTTOM + 11, x + 11, BOTTOM + 11), fill=CASTLE_EDGE)
        draw.line((x, BOTTOM + 11, x, BOTTOM + 27), fill=CASTLE_EDGE)
        box(draw, x + 1, BOTTOM + 18, x + 12, BOTTOM + 28, CASTLE)
        draw.line((x + 11, BOTTOM + 18, x + 11, BOTTOM + 27), fill=DEEP)


def draw_side_wall_tops(image):
    """The walks on the side walls, with teeth on the outer edge, and their shadow on the grass in the east."""
    draw = ImageDraw.Draw(image)
    box(draw, WALL_RIGHT, TOP - 70, WALL_RIGHT + 9, MOAT_TOP + 8, SHADE)
    for x0, outer in ((WALL_LEFT, WALL_LEFT), (RIGHT + 1, WALL_RIGHT - 9)):
        box(draw, x0, TOP - 64, x0 + 39, MOAT_TOP, CASTLE)
        dice = random.Random(x0)
        at = TOP + 10
        while at < BOTTOM:
            draw.line((x0 + 1, at, x0 + 37, at), fill=CASTLE_DARK)
            at += dice.randrange(28, 50)
        draw.line((x0 + 38 if x0 == WALL_LEFT else x0, TOP, x0 + 38 if x0 == WALL_LEFT else x0, BOTTOM), fill=CASTLE_DARK)
        for y in range(TOP - 50, BOTTOM, 20):
            box(draw, outer, y, outer + 9, y + 12, CASTLE_LIGHT)
            draw.line((outer, y, outer + 8, y), fill=CASTLE_EDGE)
            draw.line((outer, y, outer, y + 11), fill=CASTLE_EDGE)
            box(draw, outer, y + 12, outer + 9, y + 15, CASTLE_DARK)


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


def draw_bridge(image):
    """A stone bridge from a small gate in the south wall to the far bank."""
    draw = ImageDraw.Draw(image)
    x, top, foot = BRIDGE_X, MOAT_TOP - 4, 760
    box(draw, x + 22, top, x + 34, foot - 8, WATER_DEEP)
    for y in (702, 732):
        for side in (-1, 1):
            near, tip = x + side * 20, x + side * 33
            draw.polygon(((near, y - 7), (tip - side * 4, y - 6), (tip, y), (tip - side * 4, y + 6), (near, y + 12)), fill=COOL)
            draw.polygon(((near, y - 7), (tip - side * 4, y - 6), (tip, y), (tip - side * 4, y + 3), (near, y + 3)), fill=COOL_LIGHT)
            draw.line((near, y - 7, tip - side * 4, y - 6, tip, y), fill=MOONLIT)
    box(draw, x - 23, top, x + 23, foot, WAY)
    dice = random.Random(3)
    for row, y in enumerate(range(top, foot, 8)):
        draw.line((x - 17, y, x + 16, y), fill=GROUND_LIGHT)
        at = x - 17 + dice.randrange(6, 16)
        draw.line((at, y, at, y + 7), fill=GROUND_LIGHT)
        if row % 3 == 1:
            box(draw, at + 1, y + 1, min(at + 12, x + 16), y + 8, WAY_LIGHT)
    for x0 in (x - 24, x + 17):
        box(draw, x0, top, x0 + 7, foot, COOL_LIGHT)
        draw.line((x0, top, x0, foot), fill=MOONLIT)
        draw.line((x0 + 6, top, x0 + 6, foot), fill=COOL)
        for y in range(top + 12, foot, 14):
            draw.line((x0 + 1, y, x0 + 5, y), fill=COOL)
        prop(image, x0 + 3, foot + 6, 12, 18, lambda pen: pen.rectangle((0, 0, 11, 17), fill=255), RUIN, dark=3)
    # The gate: a square tower on the wall, with the arch on the side of the water
    prop(image, x, MOAT_TOP + 6, 76, 44, lambda pen: pen.rectangle((0, 0, 75, 43), fill=255), (CASTLE, CASTLE_EDGE, CASTLE_DARK), dark=3)
    box(draw, x - 31, BOTTOM + 9, x + 31, BOTTOM + 21, CASTLE_DARK)
    for dx in range(-36, 33, 16):
        box(draw, x + dx, BOTTOM + 3, x + dx + 8, BOTTOM + 9, CASTLE_LIGHT)
        box(draw, x + dx, BOTTOM + 20, x + dx + 8, BOTTOM + 27, CASTLE_LIGHT)
        draw.line((x + dx, BOTTOM + 20, x + dx + 7, BOTTOM + 20), fill=CASTLE_EDGE)
    draw.ellipse((x - 15, BOTTOM + 28, x + 14, BOTTOM + 52), fill=DEEP)
    draw.arc((x - 16, BOTTOM + 27, x + 15, BOTTOM + 53), 180, 360, fill=CASTLE_EDGE)
    box(draw, x - 15, BOTTOM + 40, x + 15, MOAT_TOP + 7, DEEP)


def draw_jetty_and_boat(image):
    draw = ImageDraw.Draw(image)
    x, top, foot = 432, 704, 760
    box(draw, x + 11, top + 6, x + 17, foot - 6, WATER_DEEP)
    for y in (top + 2, top + 22, top + 42):
        for post in (x - 13, x + 9):
            box(draw, post, y - 7, post + 4, y + 10, WOOD_DARK)
    for i, y in enumerate(range(top, foot, 6)):
        uneven = (0, 1, 0, 2, 0, 1)[i % 6]
        box(draw, x - 11 + uneven, y, x + 11 - uneven // 2, y + 5, WOOD if i % 4 != 2 else rgb("3c3b3a"))
        draw.line((x - 11 + uneven, y, x + 10 - uneven // 2, y), fill=WOOD_LIGHT)
        draw.line((x - 10, y + 5, x + 10, y + 5), fill=WOOD_DARK)
    for y in (top + 2, top + 42):
        for post in (x - 13, x + 9):
            box(draw, post, y - 9, post + 4, y, WOOD)
            box(draw, post, y - 9, post + 4, y - 7, WOOD_LIGHT)
    # The boat lies beside it, on a rope
    bx, by = x + 42, 724
    draw.ellipse((bx - 21, by + 1, bx + 25, by + 12), fill=WATER_DEEP)
    draw.polygon(((bx - 22, by - 6), (bx - 12, by - 9), (bx + 12, by - 9), (bx + 25, by - 5), (bx + 16, by + 5), (bx + 9, by + 8), (bx - 13, by + 8), (bx - 20, by + 2)), fill=WOOD)
    draw.polygon(((bx - 17, by - 4), (bx - 10, by - 7), (bx + 11, by - 7), (bx + 19, by - 4), (bx + 12, by + 1), (bx - 12, by + 1)), fill=WOOD_DARK)
    draw.line((bx - 22, by - 6, bx - 12, by - 9, bx + 12, by - 9, bx + 25, by - 5), fill=WOOD_LIGHT)
    draw.line((bx - 19, by - 3, bx - 12, by + 2, bx + 12, by + 2, bx + 23, by - 4), fill=WOOD_LIGHT)
    for seat in (-7, 6):
        box(draw, bx + seat, by - 7, bx + seat + 4, by + 2, WOOD)
    draw.line((bx - 2, by - 12, bx + 14, by + 12), fill=WOOD_LIGHT)
    draw.line((x + 12, top + 4, bx - 22, by - 6), fill=WOOD)


# ---- the north: roofs and towers with lit windows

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


def draw_flag_tower(draw, x, top, foot, windows, flags):
    """A square tower with a flat top and a flag pole."""
    box(draw, x - 24, top, x + 24, foot, CASTLE)
    box(draw, x - 24, top, x - 21, foot, CASTLE_EDGE)
    box(draw, x + 18, top, x + 24, foot, CASTLE_DARK)
    box(draw, x - 26, top, x + 26, top + 16, CASTLE_LIGHT)
    box(draw, x - 20, top + 4, x + 20, top + 12, CASTLE_DARK)
    for dx in range(-26, 20, 10):
        box(draw, x + dx + 6, top, x + dx + 10, top + 3, CASTLE_DARK)
        box(draw, x + dx + 6, top + 12, x + dx + 10, top + 16, CASTLE_DARK)
    draw.line((x - 26, top, x + 25, top), fill=CASTLE_EDGE)
    draw.line((x - 26, top + 16, x + 25, top + 16), fill=DEEP)
    draw_lit_window(draw, x - 8, top + 28, 6, 10, windows)
    draw_lit_window(draw, x + 8, top + 28, 6, 10, windows)
    box(draw, x - 1, top - 20, x + 1, top + 9, MOONLIT)
    box(draw, x - 2, top - 22, x + 2, top - 20, GOLD)
    flags.append((x + 1, top - 19))


def draw_dome(draw, x, foot, windows):
    """The observatory: a round house with a dome and a slit for the telescope."""
    box(draw, x - 28, foot - 32, x + 28, foot, CASTLE)
    box(draw, x - 28, foot - 32, x - 24, foot, CASTLE_EDGE)
    box(draw, x + 20, foot - 32, x + 28, foot, CASTLE_DARK)
    draw.pieslice((x - 30, foot - 62, x + 30, foot), 180, 360, fill=ROOF_DARK)
    draw.pieslice((x - 30, foot - 62, x + 14, foot), 180, 360, fill=ROOF)
    draw.arc((x - 30, foot - 62, x + 30, foot), 185, 275, fill=MOONLIT)
    draw.polygon(((x + 2, foot - 61), (x + 9, foot - 60), (x + 15, foot - 38), (x + 6, foot - 38)), fill=GOLD)
    draw.polygon(((x + 4, foot - 53), (x + 9, foot - 53), (x + 13, foot - 38), (x + 7, foot - 38)), fill=GOLD_LIGHT)
    windows.append((x + 8.5, foot - 49, 10, 22))
    box(draw, x - 31, foot - 33, x + 31, foot - 30, CASTLE_EDGE)
    for dx in (-14, 4):
        draw_lit_window(draw, x + dx, foot - 18, 6, 10, windows)


def draw_castle_north(draw, windows, flags):
    """All of it stands behind the north wall. The camera sees only the part below 48 pixels from the top."""
    foot = TOP - 78
    box(draw, 168, 0, WIDTH - 168, foot, BEHIND)
    for x0, x1, ridge in ((180, 330, 10), (350, 520, 4), (700, 860, 4), (880, 1040, 10)):  # further roofs, out of view
        draw_hall(draw, x0, ridge, x1, 34, 44, ".", windows)
    draw_hall(draw, 168, 50, 330, 82, foot, "#o##o", windows)
    draw_hall(draw, 384, 64, 450, 90, foot, "#o", windows)
    draw_hall(draw, 766, 64, 826, 90, foot, "o#", windows)
    draw_hall(draw, 884, 50, 1048, 82, foot, "o##o#", windows)
    draw_hall(draw, 520, 38, 696, 68, 104, "##o#o##", windows)
    for x in (478, 738):
        draw_flag_tower(draw, x, 70, foot, windows, flags)
    draw_cone_tower(draw, 357, 46, 82, foot, 19, windows)
    draw_dome(draw, 854, foot, windows)
    for x, ridge in ((214, 50), (1000, 50)):
        box(draw, x, ridge - 8, x + 10, ridge + 8, CASTLE)
        box(draw, x - 1, ridge - 9, x + 11, ridge - 6, CASTLE_EDGE)


# ---- everything together

def draw_far_places(image):
    """Everything that stands on the grass, from the back to the front."""
    draw = ImageDraw.Draw(image)
    things = []

    def add(foot, function, *values):
        things.append((foot, function, values))

    for x, y, height in ((14, 96, 84), (60, 82, 78), (104, 98, 90), (150, 88, 84), (34, 132, 86), (82, 140, 78), (134, 142, 92), (8, 176, 84), (166, 176, 74),
                         (1062, 88, 84), (1104, 96, 88), (1150, 90, 80), (1200, 100, 92), (1066, 142, 88), (1060, 200, 84), (1212, 168, 78), (1064, 262, 74)):
        add(y, draw_pine, draw, x, y, height)
    # West: the graveyard
    add(296, draw_mausoleum, image, 74, 296)
    for x, y, kind, lean in ((16, 334, "round", -.15), (40, 350, "cross", 0), (112, 340, "slab", .18), (128, 366, "round", 0), (18, 368, "broken", 0),
                             (18, 492, "slab", 0), (42, 496, "round", .2), (104, 494, "cross", -.12), (20, 536, "cross", .15), (96, 532, "pillar", 0),
                             (18, 578, "round", -.2), (164, 526, "round", 0), (28, 618, "pillar", 0), (104, 618, "slab", -.15), (128, 628, "cross", .1),
                             (30, 664, "round", 0), (104, 664, "broken", 0), (156, 596, "broken", 0)):
        add(y, draw_headstone, image, x, y, kind, lean)
    add(574, draw_open_grave, image, 116, 574)
    add(387, draw_iron_fence, draw, 0, 44, 387)
    add(387, draw_iron_fence, draw, 104, 136, 387)
    add(388, draw_graveyard_gate, image, 74, 388)
    add(456, draw_iron_fence, draw, 0, 56, 456)
    add(456, draw_iron_fence, draw, 96, 136, 456)
    for x, y, height, seed in ((14, 420, 92, 4), (146, 690, 70, 9), (34, 700, 88, 6), (160, 284, 84, 3)):
        add(y, draw_bare_tree, draw, x, y, height, seed)
    # East: the chapel and the mushrooms
    add(356, draw_chapel, image, 1148, 356)
    for x, y, height in ((1100, 392, 20), (1196, 394, 13), (1108, 448, 11), (1190, 450, 24)):
        add(y, draw_pillar, image, x, y, height, 9)
    add(506, draw_well, image, 1146, 506)
    for x, y, wide, stem in ((1190, 560, 58, 34), (1106, 566, 44, 28), (1062, 548, 26, 15), (1150, 600, 24, 12), (1064, 618, 40, 24), (1132, 654, 62, 36), (1196, 640, 34, 20),
                             (1092, 668, 20, 9), (1180, 676, 26, 13), (1052, 672, 18, 9), (1208, 590, 16, 8), (1128, 586, 14, 7)):
        add(y, draw_mushroom, image, x, y, wide, stem)
    # South: the far bank
    for x, y, height, seed in ((226, 786, 104, 14), (560, 790, 92, 21), (748, 786, 82, 8), (1010, 790, 108, 17), (90, 800, 90, 5), (1160, 800, 96, 11)):
        add(y, draw_bare_tree, draw, x, y, height, seed)
    for x, y, kind, lean in ((150, 782, "round", .15), (292, 780, "cross", 0), (330, 774, "round", -.16), (368, 782, "slab", 0), (500, 776, "cross", .14), (528, 782, "broken", 0),
                             (610, 774, "round", .12), (644, 778, "pillar", 0), (690, 774, "slab", -.15), (806, 776, "cross", 0), (944, 776, "round", .1), (974, 782, "broken", 0),
                             (1060, 778, "pillar", 0), (1096, 784, "cross", -.14), (30, 786, "slab", 0), (350, 826, "round", 0), (700, 824, "cross", 0), (960, 822, "slab", 0)):
        add(y, draw_headstone, image, x, y, kind, lean)
    for foot, function, values in sorted(things, key=lambda thing: thing[0]):
        function(*values)


CASTLE_PARTS = (  # what stays exactly as it was: floor, north wall, doors
    (LEFT - 1, TOP, RIGHT + 1, BOTTOM + 1), (WALL_LEFT, TOP - 78, WALL_RIGHT, TOP - 64), (LEFT, TOP - 64, RIGHT, TOP), (MIDDLE_X - 58, TOP - 90, MIDDLE_X + 58, TOP),
    (LEFT - 88, MIDDLE_Y - 124, LEFT, MIDDLE_Y + 84), (RIGHT, MIDDLE_Y - 124, RIGHT + 88, MIDDLE_Y + 84),
    *((x, TOP - 99, x + 12, TOP - 88) for x in range(MIDDLE_X - 58, MIDDLE_X + 49, 20)))


def courtyard_with_outside(sources):
    """The courtyard, with a new world around it. Also gives the places of lit windows and flags, in pixels."""
    # The old picture is drawn first: the stones of the north wall depend on everything that drew from the dice before it
    old = courtyard(sources)
    image, windows, flags = Image.new("RGB", (WIDTH, HEIGHT)), [], []
    draw = ImageDraw.Draw(image)
    outside_ground(image)
    draw_moat(image)
    draw_moon_mirror(draw)
    draw_castle_north(draw, windows, flags)
    draw_side_wall_tops(image)
    draw_low_south_wall(image)
    draw_bridge(image)
    draw_jetty_and_boat(image)
    upper, lower = shores()
    for x, count, seed in ((206, 7, 1), (330, 9, 2), (520, 6, 3), (730, 8, 4), (950, 7, 5), (1120, 9, 6), (20, 8, 7)):
        draw_reeds(draw, x, int(lower[x]) + 2, count, seed)
    draw_far_places(image)
    for x in (WALL_LEFT + 14, WALL_RIGHT - 14):
        draw_round_tower(image, x, BOTTOM + 12, 32, 26)
    for part in CASTLE_PARTS:
        image.paste(old.crop(part), part[:2])
    return image, windows, flags


# ---------------------------------------------------------------- small moving pieces outside

def wisp():
    """A ghost light: a pale core in a round glow, with a tail that swings once in six frames."""
    frames = []
    for frame in range(6):
        turn = 2 * math.pi * frame / 6
        picture = Image.new("RGBA", (16, 16))
        draw = ImageDraw.Draw(picture)
        bob = round(math.sin(turn))
        for step in range(7):  # the tail, upwards
            x = 7.5 + math.sin(turn - step * .7) * step * .42
            half = (2.4, 2, 1.6, 1.1, .6, .5, .5)[step]
            y = 8 + bob - step
            if y >= 0 and not (step == 5 and frame % 2):
                box(draw, round(x - half), y, round(x + half) + 1, y + 1, (*rgb("2f8a8e"), 255))
        draw.ellipse((4, 7 + bob, 11, 14 + bob), fill=(*rgb("2f8a8e"), 255))
        draw.ellipse((5, 8 + bob, 10, 13 + bob), fill=(*GLOW, 255))
        box(draw, 7, 9 + bob, 9, 12 + bob, (*rgb("dcfff4"), 255))
        frames.append(picture)
    return strip(frames)


RAVEN_BODY = """................
................
................
................
................
................
................
.....rrr........
....rbbbb.......
...rbbbbb.......
..rbwbbbb.......
.rbbbwbb........
rbbbbbb.........
bb..l.l.........
b...l.l.........
...ll.ll........"""
RAVEN_HEADS = {  # right, half left, left, low, on the ground: rows with the place of their top left corner
    "right": (7, 3, ".rrr..\nrbbbb.\nbbebyy\nbbbbb.\nbbbb.."), "up": (7, 2, ".rrr..\nrbbbyy\nbbebb.\nbbbb..\nbbbb..\nbbb..."),
    "left": (4, 3, "..rrr.\n.rbbbr\nyybebb\n..bbbb\n..bbbb"), "low": (8, 7, ".rr..\nbbbb.\nbbebb\n.bbby\n...yy"),
    "peck": (8, 9, "rrr..\nbbbb.\nbbeb.\n.bbbb\n..yy.\n..y.."),
}


def raven():
    """Sits, looks up, looks back, sits, bends down, pecks."""
    colours = {"b": rgb("161a28"), "r": MOONLIT, "w": COOL_LIGHT, "e": rgb("dcfff4"), "y": BONE, "l": STONE_LIGHT}
    frames = []
    for name in ("right", "up", "left", "right", "low", "peck"):
        picture = drawn(RAVEN_BODY, colours)
        x, y, text = RAVEN_HEADS[name]
        head = drawn(text, colours)
        picture.paste(head, (x, y), head)
        frames.append(picture)
    return strip(frames)


def water_glitter():
    """Moonlight on the moat: short flat dashes, most of them in the middle, that grow, shrink and drift."""
    dice, dashes = random.Random(19), []
    for row in range(1, 16, 2):
        for _ in range(3):
            dashes.append((min(58, max(5, dice.gauss(32, 14))), row, dice.randrange(4)))
    frames = []
    for frame in range(4):
        picture = Image.new("RGBA", (64, 16))
        draw = ImageDraw.Draw(picture)
        for x, row, phase in dashes:
            half = (1, 3, 5, 2)[(frame + phase) % 4]
            colour = (WATER_EDGE, MOONLIT, MOON, MOONLIT)[(frame + phase) % 4]
            centre = round(x) + (0, 1, 1, 0)[(frame + phase) % 4]
            draw.line((max(0, centre - half), row, min(63, centre + half), row), fill=(*colour, 255))
        frames.append(picture)
    return strip(frames)


def flag():
    """A blue flag with a golden sun. Its left edge belongs on the pole; the wave runs to the right."""
    dark, cloth, light = rgb("243a5e"), rgb("35568a"), rgb("5c82b0")
    frames = []
    for frame in range(6):
        pixels = np.zeros((24, 24, 4), np.uint8)
        for x in range(23):
            wave = x * .42 - 2 * math.pi * frame / 6
            lift = round(math.sin(wave) * min(1, x / 9) * 2)
            slope = math.cos(wave)
            tone = light if slope > .55 and x > 2 else dark if slope < -.55 and x > 2 else cloth
            notch = max(0, x - 16)
            for row in range(13):
                if notch and abs(row - 6) < notch:
                    continue
                sun = (x - 8) ** 2 + (row - 6) ** 2 <= 8 or (abs(x - 8) + abs(row - 6) == 4 and (x == 8 or row == 6))
                edge = row in (0, 12)
                pixels[row + 3 + lift, x] = (*(GOLD if sun else dark if edge and tone != light else tone), 255)
        frames.append(Image.fromarray(pixels, "RGBA"))
    return strip(frames)


LANTERN = """..iiii..
.i....i.
..iiii..
.iLLLLi.
.iogggi.
.ioggwi.
.ioggwi.
.iogggi.
.iiiiii.
...Li...
...Li...
...Li...
...Li...
...Li...
..LLii..
.LLiiii."""


def lantern():
    return drawn(LANTERN, {"i": rgb("1a2029"), "L": COOL_LIGHT, "o": FLAME, "g": GOLD_LIGHT, "w": rgb("fff1b8")})


# Feet of the lanterns and ravens, and middles of the wisps and the water, in pixels of the picture
LANTERNS = ((50, 358), (98, 358), (94, 478), (46, 520), (84, 604), (44, 660), (442, 699), (856, 750), (904, 750), (1122, 398), (1174, 398), (1112, 492))
RAVENS = ((104, 193, "mausoleum"), (24, 560, "headstone"), (637, 652, "south wall"), (424, 698, "jetty"), (1103, 266, "chapel"), (1138, 445, "well roof"))
WISPS = ((26, 300), (114, 420), (74, 548), (150, 690), (600, 760), (1162, 204), (1086, 590), (1166, 620))
WATERS = ((MOON_X, 704), (MOON_X + 4, 724), (310, 712), (366, 724), (814, 712), (944, 710), (1085, 718), (165, 722))


def places(windows, flags):
    """All places in metres, for the game. x and y are the middle of the picture to put there."""
    def at(x, y):
        return {"x": round((x - MIDDLE_X) / 16, 4), "y": round((MIDDLE_Y - y) / 16, 4)}

    return {
        "about": "Metres, 0,0 is the middle of Courtyard.png, x to the right, y up. x,y is the middle of the sprite (pivot in its centre). "
                 "foot_y is where it stands, for sorting.",
        "lanterns": [at(x, y - 8) | {"light_y": at(0, y - 10)["y"], "foot_y": at(0, y)["y"]} for x, y in LANTERNS],
        "windows": [at(x, y) | {"width": wide / 16, "height": high / 16} for x, y, wide, high in windows],
        "wisps": [at(x, y) for x, y in WISPS],
        "ravens": [at(x, y - 8) | {"foot_y": at(0, y)["y"], "on": on} for x, y, on in RAVENS],
        "water": [at(x, y) for x, y in WATERS],
        "flags": [at(x + 12, y + 9) | {"pole_x": at(x, 0)["x"], "pole_top_y": at(0, y - 3)["y"]} for x, y in flags],
    }


def mockup(image, pieces, spots):
    """Four views of the size of the screen (left, right, bottom, top), with the moving pieces in place."""
    full = image.convert("RGBA")
    for kind, name, size in (("water", "MoatGlitter", 64), ("flags", "Flag", 24), ("lanterns", "Lantern", 8), ("ravens", "Raven", 16), ("wisps", "Wisp", 16)):
        sheet = pieces[name]
        for i, spot in enumerate(spots[kind]):
            first = i % (sheet.width // size) * size
            piece = sheet.crop((first, 0, first + size, sheet.height))
            full.paste(piece, (round(MIDDLE_X + spot["x"] * 16 - size / 2), round(MIDDLE_Y - spot["y"] * 16 - sheet.height / 2)), piece)
    views = Image.new("RGB", (1288, 728), WHITE)
    for i, (x, y) in enumerate(((0, 236), (576, 236), (288, 424), (288, 48))):
        views.paste(full.crop((x, y, x + 640, y + 360)).convert("RGB"), (i % 2 * 648, i // 2 * 368))
    return full.convert("RGB"), views


# ---------------------------------------------------------------- marks on the floor

# Strokes of a rune: across from -1 to 1, outwards from -1 to 1
RUNES = (
    ((0, -1, 0, 1), (0, 1, 1, .3), (0, .2, 1, -.5)),
    ((-.8, -1, -.8, 1), (-.8, 1, .8, .2), (.8, .2, .8, -1)),
    ((0, -1, 0, 1), (-1, .2, 0, 1), (1, .2, 0, 1)),
    ((-.8, -1, -.8, 1), (.8, -1, .8, 1), (-.8, .5, .8, -.5)),
    ((0, -1, 0, 1), (-1, -.5, 1, .5)),
    ((-.8, 1, .8, 0), (.8, 0, -.8, -1)),
    ((-.8, -1, .8, 1), (.8, -1, -.8, 1)),
    ((0, 1, -1, 0), (-1, 0, 0, -1), (0, -1, 1, 0), (1, 0, 0, 1)),
)


def seal(size, runes, rune_size, star_step):
    """A round of runes with lines of one pixel, drawn for exactly this size."""
    image = Image.new("RGBA", (size, size))
    draw = ImageDraw.Draw(image)
    middle = (size - 1) / 2

    def circle(radius):
        draw.ellipse((middle - radius, middle - radius, middle + radius, middle + radius), outline=WHITE)

    def point(angle, radius):
        return middle + math.cos(angle) * radius, middle + math.sin(angle) * radius

    outer = middle
    inner = outer - 2 * rune_size - 7
    circle(outer)
    circle(outer - 2)
    circle(inner)
    star = [point(math.pi / 4 * i - math.pi / 2, inner) for i in range(8)]
    for i in range(8):
        draw.line((star[i], star[(i + star_step) % 8]), fill=WHITE)
    hub = round(inner * .2) + .5
    draw.ellipse((middle - hub, middle - hub, middle + hub, middle + hub), fill=(0, 0, 0, 0), outline=WHITE)
    band = (outer - 2 + inner) / 2
    for i in range(runes):
        angle = 2 * math.pi / runes * i - math.pi / 2
        for ax, ay, bx, by in RUNES[i % len(RUNES)]:
            ends = []
            for across, out in ((ax, ay), (bx, by)):
                x, y = point(angle, band + out * rune_size)
                ends.append((x - math.sin(angle) * across * rune_size * .7, y + math.cos(angle) * across * rune_size * .7))
            draw.line([(round(x), round(y)) for x, y in ends], fill=WHITE)
        tick = 2 * math.pi / runes * (i + .5) - math.pi / 2
        draw.point([tuple(map(round, point(tick, band)))], fill=WHITE)
    return image


def oval(width, height, thick):
    """Pixels of an oval ring, pixels inside it, and for each pixel its turn: 0 at the top, clockwise to 1."""
    y, x = np.mgrid[0:height, 0:width] + .5
    dx, dy = x - width / 2, y - height / 2
    whole = (dx / (width / 2)) ** 2 + (dy / (height / 2)) ** 2 <= 1
    inside = (dx / (width / 2 - thick)) ** 2 + (dy / (height / 2 - thick)) ** 2 <= 1
    turn = np.arctan2(dx / width, -dy / height) / (2 * math.pi) % 1
    return whole & ~inside, inside, turn


def coloured(width, height, *layers):
    """A transparent picture with each mask filled with its colour (red, green, blue, opacity)."""
    pixels = np.zeros((height, width, 4), np.uint8)
    for mask, colour in layers:
        pixels[mask] = colour
    return Image.fromarray(pixels, "RGBA")


def own_ring():
    ring, _, turn = oval(26, 12, 1.5)
    gap = np.abs((turn * 3 + .5) % 1 - .5) < .13
    return coloured(26, 12, (ring & ~gap, (*WHITE, 255)))


def friend_ring():
    ring, _, turn = oval(26, 12, 1.5)
    sides = np.minimum(np.abs(turn - .25), np.abs(turn - .75)) < .12
    return coloured(26, 12, (ring & sides, (*WHITE, 255)))


def warning_floor(width, height):
    ring, inside, _ = oval(width, height, 2)
    return coloured(width, height, (inside, (*DANGER_DARK, 140)), (ring, (*DANGER, 255)))


def drawn(text, colours):
    """A picture from lines of text: one mark is one pixel, a dot is empty."""
    lines = text.split("\n")
    image = Image.new("RGBA", (max(map(len, lines)), len(lines)))
    for y, line in enumerate(lines):
        for x, mark in enumerate(line):
            if mark != ".":
                image.putpixel((x, y), (*colours[mark], 255))
    return image


WARNING_SIGN = """.#####.
#rrrrr#
#rrrrr#
#rrrrr#
#rrrrr#
.#rrr#.
.#rrr#.
..###..
.#rrr#.
.#rrr#.
..###.."""


def strip(frames):
    sheet = Image.new("RGBA", (sum(frame.width for frame in frames), frames[0].height))
    for i, frame in enumerate(frames):
        sheet.paste(frame, (i * frame.width, 0))
    return sheet


def beacon():
    """A straight column of light: three widths of light, which fade towards the top in four steps, with rising sparks."""
    y, x = np.mgrid[0:48, 0:16]
    across = np.minimum(x, 15 - x)
    frames = []
    for frame in range(4):
        # The steps of the fade are ragged, and move up and down from frame to frame
        ragged = np.array((0, 2, -1, 3, 1, -2, 2, 0))[across] + np.array((0, 1, 2, 1))[frame]
        fade = np.clip((y + ragged) // 7, 0, 4) / 4
        light = np.select((across >= 6, across >= 4, across >= 2), (190, 105, 45), 0)
        light = np.where((y == 47) & (across < 4), 0, light)
        opacity = (light * fade).astype(np.uint8)
        picture = Image.fromarray(np.dstack((np.full((48, 16, 3), 255, np.uint8), opacity)), "RGBA")
        for spark_x, start in ((4, 40), (9, 24), (11, 8)):
            spark_y = (start - frame * 11) % 44
            box(ImageDraw.Draw(picture), spark_x, spark_y, spark_x + 1, spark_y + 2, (*WHITE, 255))
        frames.append(picture)
    return strip(frames)


def revive_ring():
    """Frame 1 has one twelfth filled, frame 12 is full."""
    ring, _, turn = oval(34, 17, 3)
    edge, _, _ = oval(34, 17, 1)
    frames = []
    for filled in range(1, 13):
        done = ring & ~edge & (turn < filled / 12)
        frames.append(coloured(34, 17, (ring, (*DUSK, 255)), (edge, (*OUTLINE, 255)), (done, (*WHITE, 255))))
    return strip(frames)


# ---------------------------------------------------------------- interface

def hud_frame():
    image = Image.new("RGBA", (24, 24), (*VOID, 205))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, 23, 23), outline=(*STONE, 255))
    for x, right in ((0, 1), (23, -1)):
        for y, down in ((0, 1), (23, -1)):
            draw.line((x, y, x + 3 * right, y), fill=(*GOLD, 255))
            draw.line((x, y, x, y + 3 * down), fill=(*GOLD, 255))
    return image


def hud_slot(edge, corner, glow=None):
    image = Image.new("RGBA", (24, 24), (*VOID, 225))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, 23, 23), outline=(*edge, 255))
    if glow:
        draw.rectangle((1, 1, 22, 22), outline=(*glow, 255))
    for x, right in ((0, 1), (23, -1)):
        for y, down in ((0, 1), (23, -1)):
            draw.line((x, y, x + 2 * right, y), fill=(*corner, 255))
            draw.line((x, y, x, y + 2 * down), fill=(*corner, 255))
    return image


def hud_bar():
    image = Image.new("RGBA", (12, 8), (*VOID, 255))
    ImageDraw.Draw(image).rectangle((0, 0, 11, 7), outline=(*STONE, 255))
    return image


def hud_fill():
    image = Image.new("RGBA", (2, 4))
    for y, tone in enumerate((255, 228, 228, 176)):
        box(ImageDraw.Draw(image), 0, y, 2, y + 1, (tone, tone, tone, 255))
    return image


# ---------------------------------------------------------------- particles

BONES = (
    ".####.\n######\n#..#.#\n######\n.####.\n.#.#..", "#.....#\n#######\n#.....#", "##....\n###...\n..##..\n...###\n....##",
    "#.#.#\n#####\n#.#.#", "###\n.##\n##.", "##..\n.###", ".#.\n###\n.#.\n.#.\n###", "####\n#..#\n.##.")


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


def particles():
    """One row of eight 16 by 16 cells for each kind, in the order of ParticleKind:
    fire, water, storm, earth, bones, smoke, steam, sparkle."""
    dice = random.Random(7)
    sheet = Image.new("RGBA", (128, 128))

    def block(row, column, points, colour):
        for x, y in points:
            sheet.putpixel((column * 16 + 8 + x, row * 16 + 8 + y), (*colour, 255))

    dot = {1: [(0, 0)], 2: [(0, 0), (-1, 0), (0, -1), (-1, -1)], 3: [(x, y) for x in (-1, 0, 1) for y in (-1, 0, 1)]}
    plus = [(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)]
    long = plus + [(2, 0), (-2, 0), (0, 2), (0, -2)]
    fire = "fff1b8 ffe08a ff9420 ff9420 ff9420 de4a20 de4a20 7a1c1c".split()
    for i, (size, colour) in enumerate(zip((3, 3, 2, 2, 2, 1, 1, 1), fire)):
        block(0, i, dot[size], rgb(colour))
    water = "9fdcff 9fdcff 9fdcff 2f8cf0 2f8cf0 2f8cf0 1f3a8a 1f3a8a".split()
    for i, colour in enumerate(water):
        block(1, i, dot[2] + ([(0, -2)] if i < 4 else []), rgb(colour))
        if i < 5:
            block(1, i, [(-1, -1)], WHITE if i < 2 else rgb("9fdcff"))
    storm = "f4e6ff f4e6ff b884ff f4e6ff b884ff b884ff b884ff 4a1f7a".split()
    for i, (points, colour) in enumerate(zip((long, plus, long, dot[1], plus, long, plus, dot[1]), storm)):
        block(2, i, points, rgb(colour))
        if i < 7:
            block(2, i, dot[1], rgb("f4e6ff"))
    for i in range(8):
        points = [(x, y) for x in range(-2, 3) for y in range(-2, 2) if abs(x + .3) + abs(y) * 1.2 < dice.uniform(1.6, 3)] or dot[2]
        block(3, i, points, rgb("6f9c3a"))
        block(3, i, [p for p in points if (p[0], p[1] - 1) not in points], rgb("c8e67a"))
        block(3, i, [p for p in points if (p[0], p[1] + 1) not in points], rgb("3d5a2a"))
    for i, bone in enumerate(bone_shapes(BONE, STONE_LIGHT)):
        sheet.paste(bone, (i * 16 + 8 - bone.width // 2, 64 + 8 - bone.height // 2))
    smoke, steam = (STONE_LIGHT, STONE, SLATE), (rgb("7793b1"), rgb("63708a"), STONE)
    for row, tones in ((5, smoke), (6, steam)):
        for i in range(8):
            draw_puff(block, row, i, tones, dice)
    for i, points in enumerate((long, plus, plus, long, plus, dot[2], dot[1], dot[1])):
        block(7, i, points, WHITE)
    return sheet


def draw_puff(block, row, step, tones, dice):
    """A cloud that grows and then falls apart into holes. Light on top, dark below."""
    far = 2.5 + step * .62
    lumps = [(dice.uniform(-far, far) * .35, dice.uniform(-far, far) * .35, far * .72) for _ in range(4)]
    for y in range(-8, 8):
        for x in range(-8, 8):
            inside = max(size - math.hypot(x + .5 - lx, y + .5 - ly) for lx, ly, size in lumps)
            hole = ((x * 5 + y * 3) % 7 + (x + y) % 2 * 3) / 10
            if inside > 0 and hole >= (step - 3) / 5:
                block(row, step, [(x, y)], tones[0 if y < -far * .1 else 1 if y < far * .4 else 2])


def main():
    sources, output = Path(sys.argv[1]), Path(sys.argv[2])
    output.mkdir(parents=True, exist_ok=True)
    image, windows, flags = courtyard_with_outside(sources)
    spots = places(windows, flags)
    pieces = {"Wisp": wisp(), "Raven": raven(), "MoatGlitter": water_glitter(), "Flag": flag(), "Lantern": lantern()}
    _, views = mockup(image, pieces, spots)
    (output / "places.json").write_text(json.dumps(spots, indent=1), encoding="utf-8")
    pictures = {
        "Courtyard": image, **pieces, "_mockup": views,
        "Seal96": seal(96, 8, 4, 3), "Seal144": seal(144, 12, 5, 3), "Seal192": seal(192, 16, 7, 3),
        "OwnRing": own_ring(), "FriendRing": friend_ring(),
        "WarningFloor": warning_floor(28, 13), "WarningFloorBig": warning_floor(46, 21),
        "Beacon": beacon(), "ReviveRing": revive_ring(),
        "HudFrame": hud_frame(), "HudSlot": hud_slot(STONE, GOLD), "HudSlotReady": hud_slot(GOLD_LIGHT, GOLD_LIGHT, GOLD),
        "HudBar": hud_bar(), "HudFill": hud_fill(), "Particles": particles(),
    }
    for name, picture in pictures.items():
        picture.save(output / f"{name}.png")
        print(f"{name}.png {picture.width}x{picture.height}")


if __name__ == "__main__":
    main()
