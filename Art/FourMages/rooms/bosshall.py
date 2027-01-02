"""BossHall.png: the top hall of the bell tower, dark iron and bronze, high above violet clouds."""
import math
import random

from parts import *

WIDTH, HEIGHT = 928, 704
X, Y = WIDTH // 2, HEIGHT // 2
LEFT, RIGHT, TOP, BOTTOM = X - 272, X + 272, Y - 192, Y + 192
CIRCLE_Y = Y - 32  # two metres north of the middle
PLATE, PLATE_LIGHT, PLATE_JOINT, PLATE_EDGE = rgb("29283d"), rgb("2f2e46"), rgb("201f30"), rgb("37364f")
INLAY, INLAY_LIGHT = rgb("4a4147"), rgb("5b4d49")
NIGHT_SKY = (rgb("120f20"), rgb("1b1631"), rgb("261e45"), rgb("33285c"), rgb("44357a"))
WALL = (rgb("262438"), rgb("191827"), rgb("2e2c43"))
WALL_HIGH = 108
TORCHES = (-214, -92, 92, 214)
VIOLET, CANDLE_LIGHT = "A07CF0", "FFB860"


# ---- the night around the tower

def sky(image):
    """Banks of violet cloud far below, with the tips of towers in them."""
    draw = ImageDraw.Draw(image)
    image.paste(NIGHT_SKY[0], (0, 0, WIDTH, HEIGHT))
    clouds = cloud_shapes(WIDTH, HEIGHT, 71)
    low = np.mgrid[0:HEIGHT, 0:WIDTH][0] / HEIGHT
    for i, limit in enumerate((.33, .50, .64, .77)):
        paint(image, 0, 0, clouds + low * .10 > limit + .05, NIGHT_SKY[i + 1])
        if i == 1:
            for x, top, half in ((34, 226, 7), (74, 300, 10), (14, 372, 9), (884, 240, 9), (912, 330, 7), (854, 402, 10), (62, 440, 8), (884, 470, 9), (160, 620, 11), (330, 646, 9), (610, 642, 10), (780, 616, 11)):
                spire(draw, x, top, half)


def cloud_shapes(width, height, seed):
    """Wide calm banks between 0 and 1, three times as long as they are high, with a flat lower side."""
    small = smooth_noise(width // 4, height, 34, seed) * .72 + smooth_noise(width // 4, height, 13, seed + 1) * .28
    return np.asarray(Image.fromarray((small * 255).astype(np.uint8)).resize((width, height), Image.BILINEAR)) / 255


def clouds_in_front(image, y0):
    """A bank of cloud that hides the foot of the tower."""
    y, x = np.mgrid[0:HEIGHT, 0:WIDTH]
    bumps = cloud_shapes(WIDTH, HEIGHT, 55)[y0] * 46 + np.abs(np.sin(np.arange(WIDTH) / 23.0)) * 9
    for i, down in enumerate((0, 12, 30)):
        paint(image, 0, 0, y > y0 - bumps + down, NIGHT_SKY[i + 1])


def spire(draw, x, top, half):
    """A far tower as a flat shape, with one lit window."""
    dark, edge = rgb("15122a"), rgb("2c2450")
    draw.polygon(((x, top), (x - half - 2, top + half * 3), (x + half + 2, top + half * 3)), fill=dark)
    box(draw, x - half, top + half * 3, x + half, top + half * 3 + 62, dark)
    draw.line((x, top, x - half - 2, top + half * 3), fill=edge)
    draw.line((x - half, top + half * 3 + 1, x - half, top + half * 3 + 62), fill=edge)
    box(draw, x - 1, top + half * 3 + 8, x + 2, top + half * 3 + 13, WINDOW_DARK)


# ---- floor

def floor(image):
    """Wide stone plates with iron between them, and a round ritual circle with bronze lines."""
    draw, dice = ImageDraw.Draw(image), random.Random(31)
    wide, high = RIGHT - LEFT, BOTTOM - TOP
    box(draw, LEFT, TOP, RIGHT, BOTTOM, PLATE)
    for cx, cy, w, h in flagstone_layout(np.ones((high // 16, wide // 16), bool), dice):
        x0, y0, x1, y1 = LEFT + cx * 16, TOP + cy * 16, LEFT + (cx + w) * 16, TOP + (cy + h) * 16
        tone = PLATE_LIGHT if dice.random() < .5 else PLATE
        box(draw, x0, y0, x1, y1, tone)
        draw.line((x1 - 1, y0, x1 - 1, y1 - 1), fill=PLATE_JOINT)
        draw.line((x0, y1 - 1, x1 - 1, y1 - 1), fill=PLATE_JOINT)
        if dice.random() < .25:
            draw.polygon(((x0, y0), (x0 + 4, y0), (x0, y0 + 3)), fill=PLATE_JOINT)
        if tone == PLATE_LIGHT and w > 1 and dice.random() < .4:
            draw.line((x0 + 3, y0, x1 - 9, y0), fill=PLATE_EDGE)
    for i in range(18):
        crack(draw, dice.randrange(LEFT + 30, RIGHT - 50), dice.randrange(TOP + 30, BOTTOM - 30), i + 80, PLATE_JOINT, dice.choice((4, 6, 8)))
    iron_edge(draw)
    circle(image)
    for depth, colour in ((11, PLATE_JOINT), (5, IRON_DARK)):
        box(draw, LEFT, TOP, RIGHT, TOP + depth, colour)


def iron_edge(draw):
    """A strip of iron with rivets along the edge of the floor, with openings at the gates."""
    for x0, y0, x1, y1 in ((LEFT, TOP, LEFT + 10, Y - 40), (LEFT, Y + 40, LEFT + 10, BOTTOM), (RIGHT - 10, TOP, RIGHT, Y - 40), (RIGHT - 10, Y + 40, RIGHT, BOTTOM),
                           (LEFT, BOTTOM - 10, X - 40, BOTTOM), (X + 40, BOTTOM - 10, RIGHT, BOTTOM)):
        box(draw, x0, y0, x1, y1, IRON)
        draw.rectangle((x0, y0, x1 - 1, y1 - 1), outline=PLATE_JOINT)
        along_y = y1 - y0 > x1 - x0
        for at in range((y0 if along_y else x0) + 7, (y1 if along_y else x1) - 4, 16):
            px, py = ((x0 + x1) // 2 - 1, at) if along_y else (at, (y0 + y1) // 2 - 1)
            box(draw, px, py, px + 2, py + 2, IRON_LIGHT)


def circle(image):
    """Two bronze rings, an eight-pointed star between them, and eight small seals. Worn away in places."""
    reach = 100
    y, x = np.mgrid[-reach:reach, -reach:reach] + .5
    far = np.hypot(x, y)
    layer = Image.new("L", (2 * reach, 2 * reach))
    pen = ImageDraw.Draw(layer)
    points = [(reach + math.sin(math.pi / 4 * i) * 74, reach - math.cos(math.pi / 4 * i) * 74) for i in range(8)]
    for i in range(8):
        pen.line((points[i], points[(i + 3) % 8]), fill=1)
    for i in range(8):  # marks between the rings
        for step in (-2, -1, 1, 2):
            angle = math.pi / 4 * i + step * math.pi / 22
            a, b = ((reach + math.sin(angle) * r, reach - math.cos(angle) * r) for r in (82, 88 if step % 2 else 91))
            pen.line((a, b), fill=1)
    lines = np.asarray(layer) > 0
    lines = lines & (far > 33)
    wear = smooth_noise(2 * reach, 2 * reach, 13, 19)
    worn = wear > .76
    left, top = X - reach, CIRCLE_Y - reach
    paint(image, left, top, (far < 97) & (far > 79), PLATE_JOINT)
    paint(image, left, top, (far < 94) & (far > 80), PLATE)
    paint(image, left, top, far < 32, PLATE_JOINT)
    paint(image, left, top, far < 31, PLATE)
    ring = ((far < 96.5) & (far > 94.5)) | ((far < 80) & (far > 78)) | ((far < 33) & (far > 31)) | ((far < 23) & (far > 22))
    paint(image, left, top, (ring & ~worn) | (lines & (wear < .88)), INLAY)
    paint(image, left, top, ring & (x + y < -20) & ~worn, INLAY_LIGHT)  # light from the top left
    draw = ImageDraw.Draw(image)
    for i, (px, py) in enumerate(points):  # seals at the points of the star
        cx, cy = round(left + reach + (px - reach) * 1.17), round(top + reach + (py - reach) * 1.17)
        draw.ellipse((cx - 7, cy - 7, cx + 6, cy + 6), fill=PLATE, outline=INLAY)
        if i % 2:
            draw.line((cx - 3, cy, cx + 2, cy), fill=INLAY_LIGHT)
            draw.line((cx, cy - 3, cx, cy + 3), fill=INLAY_LIGHT)
        else:
            draw.polygon(((cx - 1, cy - 4), (cx + 3, cy), (cx - 1, cy + 3), (cx - 4, cy)), outline=INLAY_LIGHT)
    cx, cy = X, CIRCLE_Y  # a bell in the middle
    draw.polygon(((cx - 3, cy - 10), (cx + 2, cy - 10), (cx + 5, cy), (cx + 10, cy + 7), (cx - 11, cy + 7), (cx - 6, cy)), outline=INLAY)
    box(draw, cx - 2, cy + 9, cx + 2, cy + 12, INLAY)


# ---- walls

def iron_pillar(image, x, foot, high, wide=22):
    """A flat pillar in the wall, bound with iron."""
    draw = ImageDraw.Draw(image)
    half = wide // 2
    for x0, x1, colour in ((-half, half, DUSK), (-half, -half + 2, STONE), (-half + 2, -half + 7, SLATE), (half - 4, half, NIGHT)):
        box(draw, x + x0, foot - high, x + x1, foot, colour)
    for y in (foot - 12, foot - 40, foot - 68, foot - high):
        box(draw, x - half - 3, y, x + half + 3, y + 7, IRON_LIGHT)
        box(draw, x - half - 3, y, x + half + 2, y + 1, IRON_EDGE)
        box(draw, x - half - 3, y + 6, x + half + 3, y + 7, IRON_DARK)
        for rivet in (-half, -1, half - 2):
            box(draw, x + rivet, y + 3, x + rivet + 2, y + 5, STONE_LIGHT)
    draw.polygon(((x - half - 3, foot - high), (x, foot - high - 12), (x + half + 3, foot - high)), fill=IRON_LIGHT)
    draw.line((x - half - 3, foot - high, x, foot - high - 12), fill=IRON_EDGE)


def north_wall(image):
    draw, dice = ImageDraw.Draw(image), random.Random(6)
    x0, x1, top = LEFT - 30, RIGHT + 30, TOP - WALL_HIGH
    draw_masonry(draw, x0, top, x1, TOP, WALL[0], WALL[1], WALL[2], dice)
    box(draw, x0, TOP - 8, x1, TOP, IRON_DARK)
    box(draw, x0, TOP - 10, x1, TOP - 8, IRON_LIGHT)
    box(draw, x0, top - 9, x1, top, IRON)
    box(draw, x0, top - 9, x1, top - 7, IRON_EDGE)
    for x in range(x0 + 4, x1, 12):  # iron points on the wall
        draw.polygon(((x - 2, top - 9), (x, top - 19), (x + 2, top - 9)), fill=IRON_LIGHT)
        draw.point((x, top - 19), BONE)
    for side in (-1, 1):
        for offset, seed in ((126, 5), (180, 9)):
            stained_window(image, X + side * offset, TOP - 26, 12, 66, "violet" if offset == 126 else "rose", seed * (2 + side), IRON_LIGHT, IRON_EDGE)
        banner(image, X + side * 240, TOP - 94, 26, 62, 5 + side, "bell")
        for offset in (153, 212, 276):
            iron_pillar(image, X + side * offset, TOP, WALL_HIGH - 10)
    alcove(image)
    for side in (-1, 1):  # chains along the wall
        chain(draw, sagging((X + side * 92, TOP - 92), (X + side * 153, TOP - 92), 9, 8), size=4)
        chain(draw, sagging((X + side * 153, TOP - 92), (X + side * 212, TOP - 92), 9, 8), size=4)


def alcove(image):
    """A tall open arch to the night. The great bell hangs in it above three steps."""
    draw = ImageDraw.Draw(image)
    half, foot = 74, TOP
    for side in (-1, 1):
        iron_pillar(image, X + side * 92, TOP, WALL_HIGH - 4, 26)
    arch_frame(image, X, foot, half, 46, 122, 8, STONE, NIGHT, NIGHT_SKY[1], None)
    opening = arch_mask(half, 46, 122)
    y, x = np.mgrid[0:122, 0:2 * half]
    cloud = np.asarray(Image.fromarray((smooth_noise(half, 122, 11, 5) * 255).astype(np.uint8)).resize((2 * half, 122), Image.NEAREST)) / 255
    glow = 1 - np.hypot((x - half) / 84, (y - 74) / 74)
    for limit, colour in ((.30, NIGHT_SKY[2]), (.50, NIGHT_SKY[3]), (.70, NIGHT_SKY[4]), (.88, rgb("5a479c"))):
        paint(image, X - half, foot - 122, opening & (glow + cloud * .5 > limit), colour)
    for dx, top, size in ((-52, 70, 5), (-34, 52, 7), (38, 58, 6), (56, 74, 5)):
        sx = X + dx
        draw.polygon(((sx, foot - top), (sx - size - 1, foot - top + size * 3), (sx + size + 1, foot - top + size * 3)), fill=NIGHT_SKY[0])
        box(draw, sx - size, foot - top + size * 3, sx + size, foot - 18, NIGHT_SKY[0])
    for i, (reach, tone, light) in enumerate(((half, SLATE, STONE), (62, DUSK, STONE), (50, NIGHT, SLATE))):  # steps to the bell
        y1 = foot - i * 7
        box(draw, X - reach, y1 - 7, X + reach, y1, tone)
        draw.line((X - reach, y1 - 7, X + reach - 1, y1 - 7), fill=light)
    for side in (-1, 1):  # the beam and its chains
        chain(draw, [(X + side * 26, foot - 118), (X + side * 26, foot - 96)], size=5)
    box(draw, X - half + 6, foot - 100, X + half - 6, foot - 92, IRON)
    box(draw, X - half + 6, foot - 100, X + half - 6, foot - 99, IRON_EDGE)
    for rivet in range(X - 60, X + 62, 15):
        box(draw, rivet, foot - 97, rivet + 2, foot - 95, STONE_LIGHT)
    hang_bell(image, X, foot - 97, 74, 62, 1, 4)


def side_edges(image):
    """An iron rail on a stone edge in the west and the east, above the clouds."""
    draw = ImageDraw.Draw(image)
    for side in (-1, 1):
        x0 = LEFT - 24 if side < 0 else RIGHT
        for y in range(TOP + 26, BOTTOM, 64):  # iron arms that hold the edge
            a, b = (x0, x0 - 12) if side < 0 else (x0 + 24, x0 + 36)
            draw.polygon(((a, y), (b, y + 2), (b, y + 8), (a, y + 20)), fill=IRON)
            draw.line((a, y, b, y + 2), fill=IRON_EDGE)
        box(draw, x0, TOP - 20, x0 + 24, BOTTOM + 28, DUSK)
        draw.line((x0, TOP, x0, BOTTOM + 28), fill=STONE)
        draw.line((x0 + 23, TOP, x0 + 23, BOTTOM + 28), fill=NIGHT)
        for y in range(TOP + 8, BOTTOM + 20, 26):
            draw.line((x0 + 1, y, x0 + 22, y), fill=NIGHT)
        rail = x0 + 11
        box(draw, rail - 1, TOP, rail + 3, BOTTOM + 20, IRON_DARK)
        draw.line((rail - 1, TOP, rail - 1, BOTTOM + 20), fill=IRON_EDGE)
        for y in range(TOP + 14, BOTTOM + 16, 14):
            box(draw, rail - 3, y - 2, rail + 5, y + 3, IRON_LIGHT)
            box(draw, rail - 3, y - 2, rail + 4, y - 1, IRON_EDGE)
            box(draw, rail, y - 7, rail + 2, y - 1, STONE_LIGHT)
            draw.point((rail, y - 8), BONE)


def south_side(image):
    """The edge in the south and the outside of the tower below it: arches, iron bands, and then the clouds."""
    draw, dice = ImageDraw.Draw(image), random.Random(15)
    for a, b in ((LEFT - 24, X - 40), (X + 40, RIGHT + 24)):
        draw_masonry(draw, a, BOTTOM + 26, b, HEIGHT, rgb("1d1b2c"), rgb("131220"), rgb("242236"), dice, shown=.6)
        for i, x in enumerate(range(a + 34, b - 26, 62)):
            arch_frame(image, x, BOTTOM + 86, 15, 22, 44, 4, DUSK, NIGHT, NIGHT_SKY[1], None)
            opening = arch_mask(15, 22, 44)
            opening[:20] = False
            paint(image, x - 15, BOTTOM + 42, opening, NIGHT_SKY[2])
            opening[:32] = False
            paint(image, x - 15, BOTTOM + 42, opening, NIGHT_SKY[3])
        box(draw, a, BOTTOM, b, BOTTOM + 24, DUSK)
        box(draw, a, BOTTOM + 1, b, BOTTOM + 3, NIGHT)
        draw.line((a, BOTTOM, b - 1, BOTTOM), fill=STONE)
        for x in range(a + 18, b, 30):
            draw.line((x, BOTTOM + 3, x, BOTTOM + 23), fill=NIGHT)
        box(draw, a, BOTTOM + 24, b, BOTTOM + 30, IRON_LIGHT)
        box(draw, a, BOTTOM + 24, b, BOTTOM + 25, IRON_EDGE)
        box(draw, a, BOTTOM + 29, b, BOTTOM + 30, IRON_DARK)
        for x in range(a + 6, b - 2, 15):
            box(draw, x, BOTTOM + 26, x + 2, BOTTOM + 28, STONE_LIGHT)


def south_stairs(image):
    """The stairs the party comes up, between two iron posts."""
    draw = ImageDraw.Draw(image)
    box(draw, X - 52, BOTTOM + 24, X + 52, HEIGHT, rgb("1d1b2c"))
    for i in range(14):
        y = BOTTOM + i * 9
        tone = (SLATE, FLAG, DUSK, rgb("242337"), NIGHT, rgb("191727"), GLOOM, VOID)[min(7, i // 2 + (i > 0))]
        box(draw, X - 40, y, X + 40, y + 9, tone)
        draw.line((X - 40, y + 8, X + 39, y + 8), fill=VOID)
    draw.line((X - 40, BOTTOM, X + 39, BOTTOM), fill=STONE_LIGHT)
    for side in (-1, 1):
        x = X + side * 46
        box(draw, x - 6, BOTTOM + 8, x + 6, HEIGHT, DUSK)
        draw.line((x - 6, BOTTOM + 8, x - 6, HEIGHT), fill=STONE)
        draw.line((x + 5, BOTTOM + 8, x + 5, HEIGHT), fill=NIGHT)
        for y in range(BOTTOM + 34, HEIGHT, 20):
            draw.line((x - 5, y, x + 4, y), fill=NIGHT)
        box(draw, x - 8, BOTTOM - 10, x + 8, BOTTOM + 24, IRON_LIGHT)
        box(draw, x - 8, BOTTOM - 10, x - 6, BOTTOM + 24, IRON_EDGE)
        box(draw, x - 8, BOTTOM - 10, x + 8, BOTTOM - 8, IRON_EDGE)
        box(draw, x + 5, BOTTOM - 8, x + 8, BOTTOM + 24, IRON_DARK)
        draw.polygon(((x - 6, BOTTOM - 10), (x, BOTTOM - 20), (x + 6, BOTTOM - 10)), fill=IRON_LIGHT)
        draw.line((x - 6, BOTTOM - 10, x, BOTTOM - 20), fill=IRON_EDGE)
        for y in (BOTTOM - 4, BOTTOM + 17):
            box(draw, x - 3, y, x - 1, y + 2, BONE)
            box(draw, x + 2, y, x + 4, y + 2, BONE)


def bracket(image, x, y):
    """An iron ring on a plate, which holds a chain."""
    draw = ImageDraw.Draw(image)
    box(draw, x - 8, y - 8, x + 8, y + 8, IRON_DARK)
    box(draw, x - 7, y - 7, x + 7, y + 7, IRON_LIGHT)
    box(draw, x - 7, y - 7, x + 7, y - 6, IRON_EDGE)
    for dx, dy in ((-5, -4), (4, -4), (-5, 4), (4, 4)):
        box(draw, x + dx, y + dy, x + dx + 2, y + dy + 2, BONE)


def corner_bells(image):
    """Four cracked bells on huge chains, outside the walkable floor."""
    draw = ImageDraw.Draw(image)
    for side in (-1, 1):
        x = X + side * 352
        chain(draw, [(x, -6), (x, 62)], size=9)
        chain(draw, sagging((X + side * 290, 50), (x + side * 120, 26), 26), size=9)
        hang_bell(image, x, 52, 92, 78, side, 11 + side)
        x = X + side * 356
        chain(draw, sagging((X + side * 284, BOTTOM + 12), (x, BOTTOM + 18), 12, 10), size=9)
        chain(draw, [(x, BOTTOM + 20), (x + side * 60, BOTTOM - 46), (x + side * 120, BOTTOM - 112)], size=9)
        bracket(image, X + side * 284, BOTTOM + 11)
        hang_bell(image, x, BOTTOM + 14, 108, 92, -side, 21 + side)


FLAMES = []


def candle_places(image):
    flames = []
    for side in (-1, 1):
        flames.append(candle_post(image, X + side * 62, TOP + 1, 12, (4, 8, 10, 6)))
        flames.append(candle_post(image, X + side * 284, TOP + 22, 20, (6, 11, 8, 5), (IRON_LIGHT, IRON_EDGE, IRON)))
        flames.append(candle_post(image, X + side * 200, BOTTOM + 22, 14, (5, 10, 7, 4), (IRON_LIGHT, IRON_EDGE, IRON)))
    return flames


def picture():
    image = Image.new("RGB", (WIDTH, HEIGHT))
    sky(image)
    side_edges(image)
    south_side(image)
    floor(image)
    north_wall(image)
    for side in (-1, 1):
        side_gate(image, LEFT if side < 0 else RIGHT, Y, side, GATE_IRON, "iron", 12 + side)
    south_stairs(image)
    clouds_in_front(image, BOTTOM + 142)
    corner_bells(image)
    FLAMES[:] = candle_places(image)
    return image


def lights():
    def at(x, y):
        return (x - X) / 16, (Y - y) / 16

    yield from (("torch", *at(X + x, TOP - 26)) for x in TORCHES)
    yield ("window", *at(X, TOP - 60), VIOLET)
    yield from (("window", *at(X + side * 126, TOP - 58), "B090F4") for side in (-1, 1))
    yield from (("window", *at(X + side * 180, TOP - 58), "F08AC0") for side in (-1, 1))
    yield from (("window", *at(x, y), CANDLE_LIGHT) for x, y in FLAMES)
