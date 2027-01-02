"""Graveyard.png: grass and old flagstones under the moon, a low broken wall, and the front of the church in the north."""
import math
import random

from parts import *

WIDTH, HEIGHT = 960, 704
X, Y = WIDTH // 2, HEIGHT // 2
LEFT, RIGHT, TOP, BOTTOM = X - 288, X + 288, Y - 192, Y + 192
GRASS, GRASS_DARK, GRASS_TUFT = rgb("20303a"), rgb("1e2b33"), rgb("2c3f45")
SLAB, SLAB_LIGHT, SLAB_JOINT = rgb("2b3345"), rgb("30394c"), rgb("232c38")
PLAZA_Y = Y - 72  # the angel stands here
MIST, MIST_LIGHT = rgb("1f3138"), rgb("29404a")

LANTERNS = ((-54, 612), (54, 612), (-97, 161), (97, 161), (-404, 330), (404, 330))  # feet, x from the middle
GHOSTS = ((96, 120), (118, 560), (300, 640), (806, 180), (872, 470), (640, 650))


def far_ground(image, draw):
    """Darker grass behind the wall, with flat banks of mist."""
    image.paste(SHADE, (0, 0, WIDTH, HEIGHT))
    hills = smooth_noise(WIDTH, HEIGHT, 62, 31) * .8 + smooth_noise(WIDTH, HEIGHT, 15, 32) * .2
    paint(image, 0, 0, hills > .42, GROUND)
    paint(image, 0, 0, hills > .68, GROUND_LIGHT)
    for points in (((-10, Y), (200, Y)), ((760, Y), (970, Y)), ((X, 540), (X - 6, 620), (X + 10, 720))):
        way = near_line(WIDTH, HEIGHT, points, 30, 50)
        paint(image, 0, 0, way, WAY)
        paint(image, 0, 0, np.roll(way, 1, 0) & ~way, SHADE)


def mist(image, middle, reach, x0, x1, seed):
    """One flat bank of mist on the ground, with long tongues. Things that stand nearer are drawn over it."""
    small = smooth_noise(WIDTH // 5, HEIGHT, 8, seed)
    wide = np.asarray(Image.fromarray((small * 255).astype(np.uint8)).resize((WIDTH, HEIGHT), Image.NEAREST)) / 255
    y, x = np.mgrid[0:HEIGHT, 0:WIDTH]
    far = ((y - middle) / reach) ** 2 + ((x - (x0 + x1) / 2) / ((x1 - x0) / 2)) ** 2
    bank = np.where(far < 1, wide * .6 + (1 - far) * .5, 0)
    paint(image, 0, 0, bank > .6, MIST)
    paint(image, 0, 0, bank > .84, MIST_LIGHT)


def floor(image):
    draw, dice = ImageDraw.Draw(image), random.Random(21)
    wide, high = RIGHT - LEFT, BOTTOM - TOP
    box(draw, LEFT, TOP, RIGHT, BOTTOM, GRASS)
    hills = smooth_noise(wide, high, 44, 5) * .75 + smooth_noise(wide, high, 9, 6) * .25
    paint(image, LEFT, TOP, hills > .55, GRASS_DARK)

    def stone(x0, y0, x1, y1, tone):
        box(draw, x0, y0, x1 - 1, y1 - 1, tone)
        box(draw, x0, y1 - 1, x1 - 1, y1, SLAB_JOINT)
        box(draw, x1 - 1, y0, x1, y1, SLAB_JOINT)
        for cx, side in ((x0, 1), (x1 - 2, -1)):
            for cy, down in ((y0, 1), (y1 - 2, -1)):
                size = dice.choice((0, 1, 1, 2, 4))
                if size:
                    draw.polygon(((cx, cy), (cx + size * side, cy), (cx, cy + size * down)), fill=GRASS)
        if tone == SLAB_LIGHT and x1 - x0 > 24 and dice.random() < .4:
            draw.line((x0 + 4, y0, x1 - dice.randrange(8, 16), y0), fill=rgb("384256"))

    # Old paths: whole in the middle, with more and more grass between the stones at the sides
    columns, rows = wide // 16, high // 16
    row, column = np.mgrid[0:rows, 0:columns]
    across, along = np.abs(row + .5 - rows / 2), np.abs(column + .5 - columns / 2)
    plaza = np.hypot(column + .5 - columns / 2, row + .5 - (PLAZA_Y - TOP) / 16)
    path = (across < 3) | (along < 3)
    loose = smooth_noise(columns, rows, 5, 77)
    free = (path | ((plaza > 7) & (loose > .60))) & (plaza > 6.3)
    for cx, cy, w, h in small_stones(free, dice):
        mx, my = cx + w / 2, cy + h / 2
        edge = not (abs(my - rows / 2) < 2 or abs(mx - columns / 2) < 2)
        if dice.random() < (.36 if edge else .07):
            continue
        x0, y0 = LEFT + cx * 16 + dice.randrange(2), TOP + cy * 16 + dice.randrange(2)
        stone(x0, y0, x0 + w * 16 - dice.randrange(3), y0 + h * 16 - dice.randrange(3), SLAB_LIGHT if not edge and dice.random() < .45 else SLAB)
    ring(image)
    # Grave slabs that lie flat in the grass: dull, and never under one of the stones that stand
    for x, y, turn in ((-196, -140, 0), (-120, 128, 1), (184, 138, 0), (226, -126, 1), (96, 92, 1), (-60, -150, 0)):
        ledger(draw, X + x, Y + y, turn)
    for i in range(12):
        crack(draw, dice.randrange(LEFT + 40, RIGHT - 60), Y + dice.randrange(-40, 40), i, SLAB_JOINT, 3)
    for _ in range(120):
        x, y = dice.randrange(LEFT + 6, RIGHT - 8), dice.randrange(TOP + 10, BOTTOM - 4)
        if all(image.getpixel((x + d, y)) in (GRASS, GRASS_DARK) for d in (-3, 0, 4)):
            draw.line((x, y, x - 2, y - 3), fill=GRASS_TUFT)
            draw.line((x + 1, y, x + 1, y - 4), fill=GRASS_TUFT)
            draw.line((x + 2, y, x + 4, y - 2), fill=GRASS_TUFT)
    # More grass and dead leaves towards the walls
    y, x = np.mgrid[0:high, 0:wide]
    close = np.clip(1 - np.minimum(np.minimum(x, wide - x), np.minimum(y, high - y)) / 40, 0, 1)
    gate = (np.abs(y - high / 2) < 44) | (np.abs(x - wide / 2) < 44)
    overgrown = (smooth_noise(wide, high, 16, 9) * .7 + close * .55 > .82) & ~gate
    paint(image, LEFT, TOP, overgrown, rgb("263a3a"))
    paint(image, LEFT, TOP, np.roll(overgrown, 1, 0) & ~overgrown, GRASS_DARK)
    wall_shadow(image)


def small_stones(free, dice):
    """Packs small uneven stones into the free cells."""
    taken = ~free
    rows, columns = free.shape
    for y in range(rows):
        for x in range(columns):
            if taken[y, x]:
                continue
            fit = [(w, h) for w, h in ((2, 2), (2, 1), (2, 1), (1, 2), (1, 1), (3, 2)) if x + w <= columns and y + h <= rows and not taken[y:y + h, x:x + w].any()]
            w, h = dice.choice(fit)
            taken[y:y + h, x:x + w] = True
            yield x, y, w, h


def wall_shadow(image):
    """The north and the west wall throw a short shadow on the grass."""
    draw = ImageDraw.Draw(image)
    for depth, colour in ((9, GRASS_DARK), (4, rgb("18232a"))):
        box(draw, LEFT, TOP, X - 42, TOP + depth, colour)
        box(draw, X + 42, TOP, RIGHT, TOP + depth, colour)
    box(draw, LEFT, TOP, LEFT + 4, Y - 40, rgb("18232a"))
    box(draw, LEFT, Y + 40, LEFT + 4, BOTTOM, rgb("18232a"))


def ring(image):
    """A round place of wedge stones, where the angel stands."""
    reach = 100
    y, x = np.mgrid[-reach:reach, -reach:reach] + .5
    far, turn = np.hypot(x, y), np.arctan2(y, x)
    worn = smooth_noise(2 * reach, 2 * reach, 17, 4) > .74
    shapes = [(far < 96, SLAB_JOINT), (far < 95, SLAB), (far < 78, SLAB_JOINT), (far < 77, SLAB_LIGHT), (far < 50, SLAB_JOINT), (far < 49, SLAB), (far < 26, SLAB_JOINT), (far < 25, SLAB_LIGHT)]
    for count, inner, outer, shift in ((28, 78, 95, 0), (20, 50, 77, .5), (12, 26, 49, 0)):
        part = (turn / (2 * math.pi) * count + shift) % 1
        joint = (np.minimum(part, 1 - part) * 2 * math.pi / count * far < .7) & (far > inner) & (far < outer)
        shapes.append((joint, SLAB_JOINT))
    for mask, colour in shapes:
        paint(image, X - reach, PLAZA_Y - reach, mask & ~(worn & (far > 30)), colour)


def ledger(draw, x, y, kind):
    box(draw, x - 15, y - 9, x + 17, y + 11, SLAB_JOINT)
    box(draw, x - 16, y - 10, x + 16, y + 10, SLAB)
    draw.rectangle((x - 13, y - 7, x + 12, y + 6), outline=SLAB_JOINT)
    if kind:
        draw.line((x - 8, y, x + 7, y), fill=SLAB_JOINT)
        draw.line((x + 3, y - 4, x + 3, y + 3), fill=SLAB_JOINT)
    else:
        for row in (-3, 0, 3):
            draw.line((x - 8, y + row, x + 6 - abs(row), y + row), fill=SLAB_JOINT)


# ---- the walls

def low_wall(image, x0, x1, foot, seed, gaps=(), high=22, tones=RUIN):
    """A low wall seen from the front, with a ragged top, a light upper edge and ivy."""
    draw, dice = ImageDraw.Draw(image), random.Random(seed)
    mid, light, dark = tones
    level, tops = 0, []
    for x in range(x0, x1, 8):
        hole = any(a <= x < b for a, b in gaps)
        level = dice.choice((9, 12, 14)) if hole else max(0, min(5, level + dice.choice((-3, 0, 0, 0, 3))))
        tops.append((x, foot - high + level))
    for x, top in tops:
        end = min(x + 8, x1)
        box(draw, x, top - 5, end, top, light)
        box(draw, x, top - 4, end, top, mid)
        box(draw, x, top, end, foot, dark)
        draw.line((x, top, end - 1, top), fill=GROUND_LIGHT)
    for row, y in enumerate(range(foot - high + 7, foot, 7)):
        for x in range(x0 + row % 2 * 8, x1 - 4, 16):
            top = tops[min(len(tops) - 1, (x - x0) // 8)][1]
            if y > top + 2 and dice.random() < .7:
                draw.line((x, y, min(x1 - 1, x + 13), y), fill=GROUND_LIGHT)
                draw.line((x, y, x, min(foot - 1, y + 6)), fill=GROUND_LIGHT)
    box(draw, x0, foot - 1, x1, foot + 3, SHADE)
    for (ax, a), (bx, b) in zip(tops, tops[1:]):
        if b > a:
            draw.line((bx - 1, a - 4, bx - 1, b), fill=dark)


def wall_fence(draw, x0, x1, y, seed, gaps=()):
    """Iron bars with points on top of a wall. Some lean, some are gone."""
    dice = random.Random(seed)
    for x in range(x0 + 3, x1, 6):
        if any(a - 4 <= x < b + 4 for a, b in gaps) or dice.random() < .06:
            continue
        lean = dice.choice((0, 0, 0, 0, 1, -1))
        draw.line((x + lean, y - 19, x, y), fill=DEEP)
        draw.line((x + lean, y - 21, x + lean, y - 19), fill=MOONLIT)
    for a, b in zip([x0] + [g[1] for g in gaps], [g[0] for g in gaps] + [x1]):
        for bar in (y - 15, y - 4):
            if b - a > 8:
                draw.line((a, bar, b - 1, bar), fill=COOL_LIGHT)


def pier(image, x, foot, high=40, ball=True):
    """A square pier with a cap and a stone ball."""
    def shape(pen):
        pen.rectangle((2, 12, 17, high), fill=255)
        pen.rectangle((0, 9, 19, 13), fill=255)
        pen.rectangle((0, high - 5, 19, high), fill=255)
        if ball:
            pen.ellipse((5, 0, 14, 9), fill=255)
        else:
            pen.polygon(((3, 9), (5, 5), (9, 7), (12, 3), (15, 9)), fill=255)

    def joints(pen):
        pen.line((2, 14, 17, 14), fill=COOL)
        for y in range(21, high - 6, 8):
            pen.line((3, y, 15, y), fill=COOL)

    prop(image, x, foot, 20, high, shape, RUIN, dark=3, details=joints)


def side_wall(image, side, seed):
    """The wall in the west or the east, seen from above, with its fence and its piers."""
    draw, dice = ImageDraw.Draw(image), random.Random(seed)
    x0 = LEFT - 18 if side < 0 else RIGHT + 2
    fence_x = x0 + 8
    if side > 0:
        box(draw, x0 + 16, TOP, x0 + 24, BOTTOM + 14, SHADE)
    shift = 0
    for y in range(TOP - 20, BOTTOM + 12, 8):
        if dice.random() < .3:
            shift = dice.choice((0, 0, 1, 2))
        hole = (side < 0 and 470 < y < 500) or (side > 0 and 196 < y < 222)
        if hole:
            continue
        box(draw, x0 + shift, y, x0 + 16 - (shift + 1) // 2, y + 8, COOL_LIGHT)
        box(draw, x0 + shift, y, x0 + shift + 1, y + 8, MOONLIT)
        box(draw, x0 + 13 - shift, y, x0 + 16 - (shift + 1) // 2, y + 8, COOL)
        if dice.random() < .42:
            draw.line((x0 + shift + 1, y, x0 + 14, y), fill=COOL)
    for y in range(TOP - 14, BOTTOM + 8, 9):
        if (side < 0 and 462 < y < 504) or (side > 0 and 190 < y < 226) or abs(y - Y) < 84:
            continue
        box(draw, fence_x - 1, y - 5, fence_x + 2, y + 1, DEEP)
        draw.line((fence_x, y - 7, fence_x, y - 5), fill=MOONLIT)
    rubble(image, x0 + 8, 484 if side < 0 else 210, 6, RUIN, seed + 3, 9)


# ---- the front of the church

CHURCH = (CASTLE, CASTLE_EDGE, CASTLE_DARK)


def church(image):
    """The front of the chapel: a gable over the door, two towers, and the sides with windows full of candle light."""
    draw, dice = ImageDraw.Draw(image), random.Random(8)
    foot = TOP
    # The long roofs further back
    for x0, x1, ridge in ((X - 176, X - 92, foot - 126), (X + 92, X + 176, foot - 126)):
        a, b = (14, 0) if x0 < X else (0, 14)  # the outer end of the roof slopes
        draw.polygon(((x0, foot - 78), (x0 + a, ridge), (x1 - b, ridge), (x1, foot - 78)), fill=ROOF)
        for row in range(ridge + 8, foot - 80, 8):
            rest = 48 - (row - ridge)
            draw.line((x0 + a * rest // 48, row, x1 - b * rest // 48, row), fill=ROOF_DARK)
        draw.line((x0 + a, ridge, x1 - b, ridge), fill=ROOF_LIGHT)
        draw.line((x0, foot - 78, x1, foot - 78), fill=ROOF_LIGHT)
        draw_masonry(draw, x0 + 4, foot - 77, x1, foot, CASTLE_DARK, BEHIND, CASTLE, dice, shown=.5)
        box(draw, x0 + 4, foot - 77, x1, foot - 72, BEHIND)
        for wx in (x0 + 26, x0 + 58):
            stained_window(image, wx, foot - 18, 9, 44, "amber" if wx < X else "violet", wx, CASTLE_LIGHT, CASTLE_EDGE)
        for bx in (x0 + 2, x0 + 40):
            prop(image, bx + 3, foot, 9, 66, lambda pen: pen.polygon(((1, 8), (4, 0), (8, 8), (8, 66), (0, 66), (0, 40)), fill=255), CHURCH, dark=3)
    # The gable over the door
    half = 62
    draw.polygon(((X - half - 6, foot - 92), (X, foot - 166), (X + half + 6, foot - 92)), fill=CASTLE_DARK)
    draw.polygon(((X - half, foot - 92), (X, foot - 160), (X + half, foot - 92)), fill=CASTLE)
    draw.line((X - half - 6, foot - 92, X, foot - 166), fill=CASTLE_EDGE, width=2)
    draw.line((X + half + 6, foot - 92, X, foot - 166), fill=CASTLE_LIGHT, width=2)
    draw_masonry(draw, X - half, foot - 92, X + half, foot, CASTLE, CASTLE_DARK, rgb("2d3349"), dice)
    rose(image, X, foot - 133, 11)  # above the place where the game hangs a sign
    for side in (-1, 1):
        tower(image, draw, X + side * 79, foot, side)
    arch_frame(image, X, foot, DOOR_HALF, DOOR_SPRING, DOOR_APEX, 9, STONE, NIGHT, VOID, STONE_LIGHT)
    passage(draw, X, foot)
    threshold(draw, X, foot)
    box(draw, X - 54, foot + 5, X + 54, foot + 9, SLATE)
    draw.line((X - 54, foot + 5, X + 53, foot + 5), fill=STONE)
    draw.line((X - 54, foot + 9, X + 53, foot + 9), fill=SLAB_JOINT)


def rose(image, x, y, reach, name="violet", stone=CASTLE_EDGE):
    """A round window with eight petals."""
    dark, mid, light, other = GLASS[name]
    size = reach + 4
    yg, xg = np.mgrid[-size:size, -size:size] + .5
    far, turn = np.hypot(xg, yg), np.arctan2(yg, xg)
    petal = (turn / (math.pi / 4)) % 2 < 1
    spoke = np.abs((turn / (math.pi / 4) + .5) % 1 - .5) * (math.pi / 4) * far < .8
    for mask, colour in ((far < reach + 3, NIGHT), (far < reach + 2, stone), (far < reach, OUTLINE), ((far < reach - 1) & petal, mid), ((far < reach - 1) & ~petal, dark),
                         ((far < reach * .8) & (far > reach * .5) & petal, light), ((far < reach * .7) & (far > reach * .5) & ~petal, other),
                         (spoke & (far < reach), OUTLINE), (far < reach * .36, stone), (far < reach * .22, light)):
        paint(image, x - size, y - size, mask, colour)


def tower(image, draw, x, foot, side):
    """A slim tower with a pointed roof and two narrow windows with light."""
    top = foot - 118
    for x0, x1, colour in ((-17, 17, CASTLE), (-17, -14, CASTLE_EDGE), (-14, -9, CASTLE_LIGHT), (9, 17, CASTLE_DARK)):
        box(draw, x + x0, top, x + x1, foot, colour)
    for y in (foot - 84, foot - 46, foot - 8):
        box(draw, x - 20, y, x + 20, y + 4, CASTLE_LIGHT)
        draw.line((x - 20, y, x + 16, y), fill=CASTLE_EDGE)
        draw.line((x - 20, y + 4, x + 19, y + 4), fill=CASTLE_DARK)
    for start, colour in ((-1, ROOF_LIGHT), (-.6, ROOF), (.25, ROOF_DARK)):
        draw.polygon(((x, top - 44), (x + 22 * start, top), (x + 22, top)), fill=colour)
    box(draw, x - 22, top, x + 22, top + 3, ROOF_LIGHT)
    for y in (foot - 76, foot - 38):
        paint_arch(image, x, y + 26, 5, 16, 25, CASTLE_DARK)
        paint_arch(image, x, y + 25, 4, 15, 23, GOLD)
        box(draw, x - 4, y + 14, x + 4, y + 25, GOLD_LIGHT)
        draw.line((x, y + 4, x, y + 24), fill=WINDOW_DARK)
        draw.line((x - 4, y + 13, x + 3, y + 13), fill=WINDOW_DARK)


# ---- what stands outside

def mausoleum_small(image, x, y):
    """A grave house with an iron door."""
    draw = ImageDraw.Draw(image)
    box(draw, x - 30, y - 4, x + 40, y + 5, DEEP)
    prop(image, x, y, 64, 44, lambda pen: pen.rectangle((2, 0, 61, 43), fill=255), FAR_RUIN, dark=4)
    prop(image, x, y - 40, 72, 22, lambda pen: pen.polygon(((0, 21), (0, 17), (35, 0), (71, 17), (71, 21)), fill=255), RUIN, dark=3)
    draw.polygon(((x - 24, y - 45), (x, y - 56), (x + 24, y - 45)), fill=COOL)
    arch_frame(image, x, y, 9, 16, 27, 3, MOONLIT, COOL, DEEP)
    for bar in range(-7, 9, 4):
        draw.line((x + bar, y - 20, x + bar, y), fill=COOL_LIGHT)
    draw.line((x - 9, y - 13, x + 8, y - 13), fill=COOL_LIGHT)
    for side in (-25, 19):
        box(draw, x + side, y - 40, x + side + 7, y, COOL_LIGHT)
        box(draw, x + side, y - 40, x + side + 2, y, MOONLIT)
    box(draw, x - 34, y - 3, x + 34, y + 1, COOL_LIGHT)
    draw.line((x - 34, y - 3, x + 33, y - 3), fill=MOONLIT)


def behind_north(image, draw):
    things = [(y, draw_pine, (draw, x, y, high)) for x, y, high in (
        (22, 92, 84), (64, 104, 92), (112, 90, 80), (190, 96, 88), (236, 86, 78), (272, 104, 86), (700, 96, 86), (742, 86, 80), (790, 106, 92), (852, 92, 82), (900, 104, 90), (944, 90, 84), (152, 82, 80), (660, 88, 78))]
    things += [(130, mausoleum_small, (image, 216, 130)), (128, mausoleum_small, (image, 764, 128))]
    things += [(y, draw_headstone, (image, x, y, kind, lean)) for x, y, kind, lean in (
        (150, 128, "cross", .1), (272, 126, "round", -.1), (176, 118, "slab", 0), (706, 128, "pillar", 0), (812, 122, "cross", -.12), (668, 122, "round", .15), (284, 112, "pillar", 0))]
    things += [(116, mist, (image, 116, 16, 40, 330, 81)), (116, mist, (image, 116, 16, 640, 940, 82))]
    for foot, function, values in sorted(things, key=lambda t: t[0]):
        function(*values)


def sides_and_south(image, draw):
    things = []
    for x, y, kind, lean in (
            (24, 190, "round", -.1), (62, 184, "cross", .1), (104, 196, "slab", 0), (140, 184, "round", .15), (30, 232, "slab", 0), (72, 236, "pillar", 0), (116, 238, "cross", -.1), (148, 232, "broken", 0),
            (40, 490, "round", .1), (92, 486, "cross", 0), (136, 496, "slab", -.1), (26, 534, "cross", -.12), (76, 538, "round", 0), (140, 544, "pillar", 0), (48, 584, "broken", 0), (110, 590, "round", -.15),
            (822, 196, "slab", .1), (866, 188, "round", 0), (916, 200, "cross", -.1), (842, 240, "pillar", 0), (892, 244, "slab", 0), (936, 238, "round", .15),
            (826, 500, "cross", 0), (880, 494, "round", -.1), (928, 504, "slab", 0), (806, 548, "round", .1), (858, 546, "broken", 0), (912, 552, "pillar", 0), (830, 594, "slab", 0), (890, 600, "cross", .12),
            (222, 626, "round", 0), (262, 620, "cross", -.1), (306, 632, "slab", .12), (346, 622, "pillar", 0), (392, 634, "round", 0), (572, 630, "cross", 0), (614, 622, "slab", -.1), (654, 634, "round", .1),
            (700, 624, "pillar", 0), (742, 630, "broken", 0), (242, 668, "slab", 0), (330, 676, "cross", 0), (600, 674, "round", 0), (690, 676, "cross", .1)):
        things.append((y, draw_headstone, (image, x, y, kind, lean)))
    for x, y, high, seed in ((60, 300, 88, 4), (150, 640, 92, 9), (20, 660, 84, 6), (906, 306, 92, 3), (812, 656, 96, 14), (430, 696, 88, 21), (548, 690, 84, 8), (934, 690, 86, 17), (290, 700, 92, 11), (720, 700, 90, 5)):
        things.append((y, draw_bare_tree, (draw, x, y, high, seed)))
    things += [(460, mausoleum_small, (image, 52, 456)), (466, mausoleum_small, (image, 912, 462)), (560, draw_open_grave, (image, 188, 634))]
    for x0, x1 in ((0, 104), (856, 960)):
        things += [(322, draw_iron_fence, (draw, x0, x1, 322)), (396, draw_iron_fence, (draw, x0, x1, 398))]
    for middle, reach, x0, x1, seed in ((258, 14, -40, 110, 1), (210, 12, 840, 1000, 2), (512, 14, -30, 150, 3), (530, 16, 800, 990, 4), (598, 15, 150, 430, 5), (612, 14, 540, 800, 6),
                                        (652, 17, -60, 300, 7), (660, 16, 360, 660, 8), (664, 16, 700, 1000, 9)):
        things.append((middle, mist, (image, middle, reach, x0, x1, 90 + seed)))
    for foot, function, values in sorted(things, key=lambda t: t[0]):
        function(*values)


def south_gate(image):
    """Where the party comes in: two piers, the iron gate folded open, and steps down to the way."""
    draw = ImageDraw.Draw(image)
    for i, tone in enumerate((SLAB_LIGHT, SLAB, SLAB_JOINT)):
        box(draw, X - 40, BOTTOM + i * 8, X + 40, BOTTOM + 8 + i * 8, tone)
        draw.line((X - 40, BOTTOM + 7 + i * 8, X + 39, BOTTOM + 7 + i * 8), fill=SHADE)
    for side in (-1, 1):
        for i in range(5):  # the leaves, open to the south
            x = X + side * (41 - i)
            draw.line((x, BOTTOM + 10 + i * 6, x, BOTTOM + 30 + i * 5), fill=DEEP if i % 2 else COOL_LIGHT)
        pier(image, X + side * 50, BOTTOM + 24, 42)


def picture():
    image = Image.new("RGB", (WIDTH, HEIGHT))
    draw = ImageDraw.Draw(image)
    far_ground(image, draw)
    behind_north(image, draw)
    church(image)
    floor(image)
    sides_and_south(image, draw)
    gaps = ((232, 256), (712, 744))
    for x0, x1, seed in ((LEFT - 18, X - 176, 5), (X + 176, RIGHT + 18, 6)):
        wall_fence(draw, x0, x1, TOP - 22, seed, [g for g in gaps if x0 < g[0] < x1])
        low_wall(image, x0, x1, TOP, seed, gaps)
    for x in (LEFT - 8, 268, X - 184, X + 184, 692, RIGHT + 10):
        pier(image, x, TOP + 1, 48, ball=x not in (268,))
    for side in (-1, 1):
        side_wall(image, side, 30 + side)
        side_gate(image, LEFT if side < 0 else RIGHT, Y, side, GATE_RUIN, "fence", 12 + side)
    gaps = ((330, 352), (610, 640))
    for x0, x1, seed in ((LEFT - 18, X - 44, 7), (X + 44, RIGHT + 18, 9)):
        low_wall(image, x0, x1, BOTTOM + 24, seed, gaps, high=18)
    for x in (LEFT - 8, 300, 660, RIGHT + 10):
        pier(image, x, BOTTOM + 28, 40, ball=x != 660)
    south_gate(image)
    for x, top, length, seed in ((204, TOP - 20, 22, 1), (700, TOP - 24, 26, 2), (X - 186, TOP - 66, 52, 3), (X + 168, TOP - 72, 60, 4)):
        ivy(image, x, top, length, seed)
    return image


def lights():
    def at(x, y):
        return (x - X) / 16, (Y - y) / 16

    yield from (("lantern", *at(X + x, y - 8)) for x, y in LANTERNS)
    yield from (("ghost", *at(x, y)) for x, y in GHOSTS)
    yield from (("window", *at(x, TOP - 38), colour) for x, colour in ((X - 134, "FFB860"), (X + 134, "B894F4")))
    yield ("window", *at(X, TOP - 60), "FFB860")


if __name__ == "__main__":
    import sys
    picture().save(sys.argv[1])
