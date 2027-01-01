"""Chapel.png: the inside of a ruined church, with glass in the north wall and pews in the aisles."""
import math
import random

from parts import *

WIDTH, HEIGHT = 896, 736
X, Y = WIDTH // 2, HEIGHT // 2
LEFT, RIGHT, TOP, BOTTOM = X - 256, X + 256, Y - 208, Y + 208
AISLE = 112  # from the edge of the floor to the outer wall
TILE_DARK, TILE, TILE_JOINT, TILE_LIGHT = rgb("252439"), rgb("2a2943"), rgb("212033"), rgb("31304b")
AISLE_FLOOR, AISLE_JOINT = rgb("211f31"), rgb("1b1929")
WALL = (rgb("2f2c44"), NIGHT, rgb("37344e"))
WALL_HIGH = 104

# Middle of each window in the north wall, from the middle of the room, with its glass
WINDOWS = ((-306, "teal"), (-212, "blue"), (-128, "rose"), (128, "violet"), (212, "blue"), (306, "amber"))
LIGHT_OF = {"teal": "7FE0CC", "blue": "6FA8F4", "rose": "F08AC0", "violet": "B090F4", "amber": "FFC070"}
TORCHES = (-170, 170)
CANDLE_LIGHT = "FFB860"


def floor(image):
    """Large chequered tiles in two close tones, worn in the middle, with coloured light from the windows."""
    draw, dice = ImageDraw.Draw(image), random.Random(14)
    wide, high = RIGHT - LEFT, BOTTOM - TOP
    size = 32
    for row in range(high // size + 1):
        for column in range(wide // size):
            x0, y0 = LEFT + column * size, TOP + row * size
            x1, y1 = x0 + size, min(y0 + size, BOTTOM)
            tone = TILE if (row + column) % 2 else TILE_DARK
            box(draw, x0, y0, x1, y1, tone)
            draw.line((x0, y1 - 1, x1 - 1, y1 - 1), fill=TILE_JOINT)
            draw.line((x1 - 1, y0, x1 - 1, y1 - 1), fill=TILE_JOINT)
            if dice.random() < .3:  # a chipped corner
                cx, side = dice.choice(((x0, 1), (x1 - 2, -1)))
                cy, down = dice.choice(((y0, 1), (y1 - 2, -1)))
                reach = dice.randrange(2, 7)
                draw.polygon(((cx, cy), (cx + reach * side, cy), (cx, cy + reach * down)), fill=TILE_JOINT)
            if tone == TILE and dice.random() < .3:
                draw.line((x0 + 4, y0 + 1, x0 + dice.randrange(12, 26), y0 + 1), fill=TILE_LIGHT)
    for i in range(16):
        crack(draw, dice.randrange(LEFT + 30, RIGHT - 50), dice.randrange(TOP + 30, BOTTOM - 30), i + 40, TILE_JOINT)
    for x, y in ((-180, 60), (150, -40), (-70, -128), (212, 142), (-226, -96), (86, 176)):  # a few tiles are gone
        x0, y0 = LEFT + (X + x - LEFT) // size * size, TOP + (Y + y - TOP) // size * size
        hole = smooth_noise(size - 1, size - 1, 9, abs(x)) > .42
        paint(image, x0, y0, hole, TILE_JOINT)
    coloured_light(image)
    y, x = np.mgrid[0:high, 0:wide]
    close = np.clip(1 - np.minimum(np.minimum(x, wide - x), np.minimum(y, high - y)) / 34, 0, 1)
    way = (np.abs(y - high / 2) < 46) | (np.abs(x - wide / 2) < 46)
    grown = smooth_noise(wide, high, 22, 9) * .55 + smooth_noise(wide, high, 5, 10) * .25 + close * .42
    moss = (grown > .80) & ~way
    paint(image, LEFT, TOP, moss, rgb("2b3742"))
    paint(image, LEFT, TOP, (grown > .93) & ~way, rgb("2f4240"))
    for depth, colour in ((11, TILE_JOINT), (5, NIGHT)):  # shadow of the north wall
        box(draw, LEFT, TOP, X - 42, TOP + depth, colour)
        box(draw, X + 42, TOP, RIGHT, TOP + depth, colour)
    petals(draw, dice)


def petals(draw, dice):
    """Dry leaves of roses near the walls."""
    for _ in range(64):
        x = dice.choice((dice.randrange(LEFT + 6, LEFT + 60), dice.randrange(RIGHT - 60, RIGHT - 6)))
        y = dice.choice((dice.randrange(TOP + 12, Y - 60), dice.randrange(Y + 60, BOTTOM - 6)))
        box(draw, x, y, x + 2, y + 1, rgb("4d2c42"))
        draw.point((x + dice.choice((0, 2)), y + 1), rgb("3a2438"))


def coloured_light(image):
    """The light of each window lies on the floor in two long panes with a cross between them."""
    wide, high = RIGHT - LEFT, BOTTOM - TOP
    for offset, name in WINDOWS:
        if abs(offset) > 256:
            continue
        colour = rgb(LIGHT_OF[name].lower())
        x = X + offset - LEFT
        for top, bottom, amount in ((18, 62, .17), (66, 112, .13), (116, 168, .08)):
            shapes = []
            for a, b in ((-13, -1), (1, 13)):
                def at(side, y):
                    return x + side * (1 + y * .003) + y * .30, y
                shapes.append((at(a, top), at(b, top), at(b, bottom), at(a, bottom)))
            tint(image, polygon_mask(wide, high, *shapes), LEFT, TOP, colour, amount)


def aisles(image):
    """The two side aisles: a darker floor, a step along the nave, and the pews."""
    draw, dice = ImageDraw.Draw(image), random.Random(3)
    for side, x0, x1 in ((-1, LEFT - AISLE, LEFT), (1, RIGHT, RIGHT + AISLE)):
        box(draw, x0, TOP, x1, BOTTOM, AISLE_FLOOR)
        for y in range(TOP, BOTTOM, 24):
            draw.line((x0, y, x1, y), fill=AISLE_JOINT)
            for x in range(x0 + (y - TOP) // 24 % 2 * 14, x1, 28):
                draw.line((x, y, x, y + 23), fill=AISLE_JOINT)
        box(draw, x0, TOP, x1, TOP + 10, VOID)
        edge = LEFT - 7 if side < 0 else RIGHT
        box(draw, edge, TOP, edge + 7, BOTTOM, SLATE)  # the step
        draw.line((edge, TOP, edge, BOTTOM), fill=STONE if side < 0 else STONE_LIGHT)
        draw.line((edge + 6, TOP, edge + 6, BOTTOM), fill=STONE_LIGHT if side < 0 else NIGHT)
        for y in range(TOP + 20, BOTTOM, 34):
            draw.line((edge + 1, y, edge + 5, y), fill=DUSK)
        if side < 0:
            box(draw, x0, TOP, x0 + 8, BOTTOM, VOID)  # the outer wall stands in the light of the moon


def furniture(image):
    """Pews, pillars of the arcade, statues and candles, from the back to the front. Gives the middles of the candle flames."""
    things, flames = [], []

    def add(foot, function, *values):
        things.append((foot, function, values))

    def post(x, foot, high, heights):
        flames.append(candle_post(image, x, foot, high, heights))

    for side in (-1, 1):
        middle = X + side * (256 + 62)
        for i, (y, broken, lean, shift) in enumerate(((-166, False, 0, 0), (-134, side > 0, 0, 2), (102, False, 0, 0), (136, side < 0, 0, -2), (170, False, .12 * side, 4))):
            add(Y + y + 12, pew, image, middle + shift * side, Y + y + 12, 78, broken, lean)
        for y, high, broken in ((-130, 74, None), (-204 + 380, 74, 3 if side > 0 else None), (96, 52, 5 if side < 0 else 8)):
            add(Y + y, column, image, X + side * (256 + 17), Y + y, high, broken)
        add(BOTTOM - 4, post, X + side * (256 + 92), BOTTOM - 4, 20, (6, 11, 8, 5))
        add(BOTTOM - 3, post, X + side * (256 + 46), BOTTOM - 3, 14, (5, 9, 6))
        add(Y - 128, post, X + side * (256 + 42), Y - 127, 20, (5, 9, 12, 6))
        add(Y + 190, rubble, image, X + side * (256 + 20), Y + 199, 6, (STONE, STONE_LIGHT, SLATE), 7 + side, 11)
        add(Y + 98, rubble, image, X + side * (256 + 36), Y + 100, 5, (STONE, STONE_LIGHT, SLATE), 17 + side, 9)
    for foot, function, values in sorted(things, key=lambda thing: thing[0]):
        function(*values)
    return flames


# ---- the north wall

def half_column(image, x, foot, high):
    """A flat column in the wall, up to its top."""
    draw = ImageDraw.Draw(image)
    for x0, x1, colour in ((-7, 7, SLATE), (-7, -5, STONE_LIGHT), (-5, -1, STONE), (4, 7, DUSK)):
        box(draw, x + x0, foot - high, x + x1, foot, colour)
    for y in range(foot - 24, foot - high + 10, -18):
        draw.line((x - 7, y, x + 6, y), fill=DUSK)
    for grow, y, tall in ((3, foot - 12, 12), (5, foot - 6, 6), (3, foot - high + 12, 5), (5, foot - high + 7, 5)):
        box(draw, x - 7 - grow, y, x + 7 + grow, y + tall, STONE)
        box(draw, x - 7 - grow, y, x + 5 + grow, y + 1, STONE_LIGHT)
        box(draw, x + 4 + grow, y + 1, x + 7 + grow, y + tall, DUSK)


def niche(image, x, foot, flip=False):
    """A hooded figure in a niche."""
    arch_frame(image, x, foot - 12, 13, 36, 56, 3, STONE, NIGHT, NIGHT, None)
    statue = hooded_statue()
    statue = statue.transpose(Image.FLIP_LEFT_RIGHT) if flip else statue
    image.paste(statue, (x - 12, foot - 56), statue)
    draw = ImageDraw.Draw(image)
    box(draw, x - 18, foot - 12, x + 18, foot - 1, SLATE)
    box(draw, x - 18, foot - 12, x + 18, foot - 10, STONE_LIGHT)
    box(draw, x - 15, foot - 7, x + 15, foot - 6, DUSK)


def north_wall(image):
    draw, dice = ImageDraw.Draw(image), random.Random(6)
    x0, x1, top = LEFT - AISLE - 28, RIGHT + AISLE + 28, TOP - WALL_HIGH
    draw_masonry(draw, x0, top, x1, TOP, WALL[0], WALL[1], WALL[2], dice)
    box(draw, x0, TOP - 7, x1, TOP, NIGHT)
    box(draw, x0, TOP - 9, x1, TOP - 7, SLATE)
    level = 0
    for x in range(x0, x1, 8):  # the broken top, with the walk on it
        level = max(-4, min(14, level + dice.choice((-5, 0, 0, 0, 5))))
        box(draw, x, top - 16, x + 8, top + level, BEHIND)
        box(draw, x, top + level - 9, x + 8, top + level, DUSK)
        box(draw, x, top + level - 9, x + 8, top + level - 7, STONE)
        box(draw, x, top + level, x + 8, top + level + 2, NIGHT)
    for side in (-1, 1):
        for offset in (64, 104, 152, 188, 236, 276, 338):
            half_column(image, X + side * offset, TOP, WALL_HIGH - 12)
        niche(image, X + side * 84, TOP, side > 0)
        banner(image, X + side * 170, TOP - 86, 22, 34, 5 + side)
    for offset, name in WINDOWS:
        stained_window(image, X + offset, TOP - 22, 14, 62, name, abs(offset) + (offset > 0))
    for x, top_, length, seed in ((X - 352, TOP - 88, 60, 1), (X - 250, TOP - 92, 52, 2), (X + 262, TOP - 90, 64, 3), (X + 331, TOP - 84, 46, 4)):
        ivy(image, x, top_, length, seed)
    # The door, with a small gable
    house = DOOR_HALF + 16
    box(draw, X - house, TOP - 92, X + house, TOP, DUSK)
    draw.polygon(((X - house - 4, TOP - 92), (X, TOP - 122), (X + house + 4, TOP - 92)), fill=DUSK)
    draw.line((X - house - 4, TOP - 92, X, TOP - 122), fill=STONE_LIGHT, width=2)
    draw.line((X + house + 4, TOP - 92, X, TOP - 122), fill=STONE, width=2)
    draw.line((X - house, TOP - 91, X - house, TOP), fill=STONE)
    draw.line((X + house - 1, TOP - 91, X + house - 1, TOP), fill=NIGHT)
    arch_frame(image, X, TOP, DOOR_HALF, DOOR_SPRING, DOOR_APEX, 9, STONE, NIGHT, VOID, STONE_LIGHT)
    passage(draw, X, TOP)
    threshold(draw, X, TOP)


def behind(image):
    """The bell tower and the roofs of the next hall in the north, graves and trees around."""
    draw = ImageDraw.Draw(image)
    image.paste(SHADE, (0, 0, WIDTH, HEIGHT))
    hills = smooth_noise(WIDTH, HEIGHT, 62, 41) * .8 + smooth_noise(WIDTH, HEIGHT, 15, 42) * .2
    paint(image, 0, 0, hills > .42, GROUND)
    paint(image, 0, 0, hills > .68, GROUND_LIGHT)
    box(draw, 0, 0, WIDTH, TOP - WALL_HIGH + 8, BEHIND)
    windows = []
    for x, foot, high in ((20, 62, 70), (64, 70, 78), (830, 66, 74), (874, 72, 80)):
        draw_pine(draw, x, foot, high)
    draw_hall(draw, 96, 8, 270, 34, 62, "o#o#o", windows)
    draw_hall(draw, 626, 8, 800, 34, 62, "o#o#o", windows)
    draw_cone_tower(draw, 306, -6, 22, 62, 19, windows)
    draw_cone_tower(draw, 590, -6, 22, 62, 19, windows)


def outer_walls(image):
    """The walls of the aisles and the south wall, seen from above, with what is below them."""
    draw, dice = ImageDraw.Draw(image), random.Random(12)
    for side in (-1, 1):
        x0 = LEFT - AISLE - 28 if side < 0 else RIGHT + AISLE
        x1 = x0 + 28
        for y in range(TOP + 20, BOTTOM + 20, 78):  # buttresses outside
            bx = x0 - 16 if side < 0 else x1
            box(draw, bx, y, bx + 16, y + 26, CASTLE)
            box(draw, bx, y, bx + 16, y + 2, CASTLE_EDGE)
            box(draw, bx, y + 26, bx + 16, y + 40, CASTLE_DARK)
        box(draw, x0, TOP - WALL_HIGH + 4, x1, BOTTOM + 30, DUSK)
        draw.line((x0, TOP - WALL_HIGH, x0, BOTTOM + 30), fill=STONE)
        draw.line((x1 - 1, TOP - WALL_HIGH, x1 - 1, BOTTOM + 30), fill=NIGHT if side < 0 else SLATE)
        draw.line((x0 if side > 0 else x1 - 2, TOP, x0 if side > 0 else x1 - 2, BOTTOM), fill=STONE)
        for y in range(TOP - 80, BOTTOM + 20, 22):
            draw.line((x0 + 1, y, x1 - 2, y), fill=NIGHT)
            draw.line((x0 + dice.choice((9, 14, 19)), y, x0 + dice.choice((9, 14, 19)), y + 21), fill=NIGHT)
    # South wall: its top, and below it the front of the church with the door the party came through
    x0, x1 = LEFT - AISLE - 28, RIGHT + AISLE + 28
    for a, b in ((x0, X - 40), (X + 40, x1)):
        box(draw, a, BOTTOM, b, BOTTOM + 28, DUSK)
        draw.line((a, BOTTOM, b - 1, BOTTOM), fill=STONE)
        box(draw, a, BOTTOM + 1, b, BOTTOM + 3, NIGHT)
        for x in range(a + 20, b - 6, 34):
            draw.line((x, BOTTOM + 4, x, BOTTOM + 15), fill=NIGHT)
            draw.line((x + 15, BOTTOM + 15, x + 15, BOTTOM + 27), fill=NIGHT)
        draw.line((a, BOTTOM + 15, b - 1, BOTTOM + 15), fill=NIGHT)
        box(draw, a, BOTTOM + 27, b, BOTTOM + 29, STONE)
        draw_masonry(draw, a, BOTTOM + 29, b, BOTTOM + 96, CASTLE_DARK, BEHIND, CASTLE, dice, shown=.5)
        for x in range(a + 30, b - 20, 76):
            box(draw, x, BOTTOM + 30, x + 14, BOTTOM + 104, CASTLE)
            box(draw, x, BOTTOM + 30, x + 2, BOTTOM + 104, CASTLE_EDGE)
            box(draw, x + 11, BOTTOM + 30, x + 14, BOTTOM + 104, CASTLE_DARK)
            box(draw, x - 2, BOTTOM + 56, x + 16, BOTTOM + 60, CASTLE_LIGHT)
            if x + 60 < b:
                paint_arch(image, x + 45, BOTTOM + 84, 9, 26, 40, CASTLE_LIGHT)
                paint_arch(image, x + 45, BOTTOM + 84, 7, 25, 37, GLOOM)
                for bar in range(x + 40, x + 52, 4):
                    draw.line((bar, BOTTOM + 52, bar, BOTTOM + 83), fill=CASTLE_DARK)
        box(draw, a, BOTTOM + 96, b, BOTTOM + 103, DEEP)
    for y, kind, x in ((700, "round", 96), (712, "cross", 170), (704, "slab", 250), (716, "pillar", 330), (712, "round", 560), (702, "cross", 640), (714, "slab", 724), (706, "round", 800)):
        draw_headstone(image, x, y, kind, (x % 5 - 2) * .05)
    for x, y, high, seed in ((30, 690, 92, 4), (868, 696, 90, 9)):
        draw_bare_tree(draw, x, y, high, seed)


def south_entry(image):
    """The open door in the south wall: two piers, and steps that go down and out."""
    draw = ImageDraw.Draw(image)
    way = near_line(WIDTH, HEIGHT, ((X, BOTTOM + 128), (X, HEIGHT + 60)), 46, 50)
    way[:BOTTOM + 96] = False
    paint(image, 0, 0, way, WAY)
    box(draw, X - 40, BOTTOM + 50, X + 40, BOTTOM + 104, WAY)
    for i, tone in enumerate((SLATE, FLAG, DUSK, AISLE_FLOOR, NIGHT, rgb("1f2a31"))):
        box(draw, X - 40, BOTTOM + i * 9, X + 40, BOTTOM + 9 + i * 9, tone)
        draw.line((X - 40, BOTTOM + 8 + i * 9, X + 39, BOTTOM + 8 + i * 9), fill=VOID)
    draw.line((X - 40, BOTTOM, X + 39, BOTTOM), fill=STONE_LIGHT)
    for side in (-1, 1):  # the leaves, open to the outside, seen from above
        x = X + side * 40 - (6 if side > 0 else 0)
        box(draw, x, BOTTOM + 22, x + 6, BOTTOM + 56, OUTLINE)
        box(draw, x + 1, BOTTOM + 22, x + 5, BOTTOM + 55, BRICK)
        box(draw, x + 1, BOTTOM + 22, x + 2, BOTTOM + 55, PEW_EDGE)
        px = X + side * 50
        box(draw, px - 10, BOTTOM - 8, px + 10, BOTTOM + 32, STONE)
        box(draw, px - 10, BOTTOM - 8, px + 10, BOTTOM - 6, STONE_LIGHT)
        box(draw, px - 10, BOTTOM - 8, px - 8, BOTTOM + 32, STONE_LIGHT)
        box(draw, px + 7, BOTTOM - 6, px + 10, BOTTOM + 32, SLATE)
        box(draw, px - 6, BOTTOM - 3, px + 5, BOTTOM + 26, SLATE)
        box(draw, px - 10, BOTTOM + 32, px + 10, BOTTOM + 100, CASTLE)
        box(draw, px - 10, BOTTOM + 32, px - 8, BOTTOM + 100, CASTLE_EDGE)


FLAMES = []


def picture():
    image = Image.new("RGB", (WIDTH, HEIGHT))
    behind(image)
    aisles(image)
    outer_walls(image)
    floor(image)
    north_wall(image)
    for side in (-1, 1):
        side_gate(image, LEFT if side < 0 else RIGHT, Y, side, GATE_PURPLE, "wood", 12 + side, AISLE + 2)
    south_entry(image)
    FLAMES[:] = furniture(image)
    return image


def lights():
    def at(x, y):
        return (x - X) / 16, (Y - y) / 16

    yield from (("window", *at(X + offset, TOP - 52), LIGHT_OF[name]) for offset, name in WINDOWS)
    yield from (("torch", *at(X + x, TOP - 24)) for x in TORCHES)
    yield from (("window", *at(x, y), CANDLE_LIGHT) for x, y in FLAMES)
