"""Things that stand on the floor as sprites of their own, and the signs above the doors."""
from parts import *

# Pixels from the bottom of each picture to the middle of the foot: that is the pivot
FOOT = {"Pillar1": 12, "Gravestone1": 13, "Gravestone2": 12, "Angel": 15}
RUIN_TOP = MOON


def outlined(picture):
    """Adds one dark pixel around everything, outside only."""
    solid = np.asarray(picture)[..., 3] > 0
    wide = np.pad(solid, 1)
    around = (wide[:-2, 1:-1] | wide[2:, 1:-1] | wide[1:-1, :-2] | wide[1:-1, 2:]) & ~solid
    pixels = np.asarray(picture).copy()
    pixels[around] = (*OUTLINE, 255)
    return Image.fromarray(pixels, "RGBA")


def block(draw, x0, y0, x1, top, front, tones, cut=3):
    """A block of stone seen from above: its top face `top` high, then its front."""
    mid, light, dark, deep = tones
    y1, y2 = y0 + top, y0 + top + front
    draw.polygon(((x0 + cut, y0), (x1 - cut - 1, y0), (x1 - 1, y0 + cut), (x1 - 1, y1), (x0, y1), (x0, y0 + cut)), fill=light)
    draw.polygon(((x0, y1), (x1 - 1, y1), (x1 - 1, y2 - 1 - cut), (x1 - 1 - cut, y2 - 1), (x0 + cut, y2 - 1), (x0, y2 - 1 - cut)), fill=mid)
    draw.polygon(((x1 - 7, y1), (x1 - 1, y1), (x1 - 1, y2 - 1 - cut), (x1 - 1 - cut, y2 - 1), (x1 - 7, y2 - 1)), fill=dark)
    draw.line((x0 + cut, y2 - 1, x1 - 1 - cut, y2 - 1), fill=deep)
    draw.line((x0, y1, x1 - 2, y1), fill=light)


def shorter(picture, first, rows):
    """Takes one drum out, so that the pillar hides less of the fight behind it."""
    cut = Image.new("RGBA", (picture.width, picture.height - rows))
    cut.paste(picture.crop((0, 0, picture.width, first)), (0, 0))
    cut.paste(picture.crop((0, first + rows, picture.width, picture.height)), (0, first))
    return cut


def pillar():
    """A thick round pillar on a square foot. Its top has broken off."""
    wide, high = 44, 92
    tones = (STONE, STONE_LIGHT, SLATE, DUSK)
    picture = Image.new("RGBA", (wide, high))
    draw = ImageDraw.Draw(picture)
    foot = high - FOOT["Pillar1"]
    block(draw, 4, foot - 17, 40, 19, 9, (STONE, rgb("5d566e"), SLATE, DUSK), 4)
    draw.ellipse((6, foot - 14, 37, foot + 1), fill=SLATE)
    draw.ellipse((7, foot - 16, 36, foot - 2), fill=STONE)
    draw.arc((7, foot - 16, 36, foot - 2), 110, 250, fill=STONE_LIGHT)
    half, top = 12, 8
    break_line = (9, 7, 7, 5, 4, 4, 2, 2, 3, 5, 5, 8, 8, 9, 13, 14, 14, 17, 18, 18, 16, 16, 19, 21)
    for i in range(2 * half):
        across = (i + .5 - half) / half
        bottom = foot - 9 + round(math.sqrt(1 - across * across) * 5)
        flute = i % 6
        colour = DUSK if i > 20 else SLATE if i > 15 or flute == 5 else STONE_LIGHT if 2 < i < 9 and flute in (1, 2) else STONE
        draw.line((10 + i, top + break_line[i], 10 + i, bottom), fill=colour)
    # The broken surface, lit from above
    for i in range(2 * half):
        y = top + break_line[i]
        draw.line((10 + i, y, 10 + i, y + (2 if i < 18 else 1)), fill=BONE if 3 < i < 13 else STONE_LIGHT)
    for y in (30, 50):  # where the drums meet
        for i in range(2 * half):
            across = (i + .5 - half) / half
            draw.point((10 + i, y + round(math.sqrt(1 - across * across) * 4)), DUSK)
            if i < 15:
                draw.point((10 + i, y + 1 + round(math.sqrt(1 - across * across) * 4)), STONE_LIGHT)
    draw.polygon(((12, 58), (17, 57), (19, 61), (15, 65), (12, 64)), fill=DUSK)  # a chipped place
    draw.line((12, 65, 16, 65), fill=STONE_LIGHT)
    draw.line((24, 22, 22, 28, 25, 34, 23, 39), fill=DUSK)
    block(draw, 30, foot - 2, 41, 4, 5, (STONE, STONE_LIGHT, SLATE, DUSK), 1)  # a piece that fell down
    return outlined(picture)


def tomb():
    """A wide stone coffin with a heavy lid, and a round headstone behind it."""
    wide, high = 44, 52
    tones = (COOL_LIGHT, MOONLIT, COOL, GROUND_LIGHT)
    picture = Image.new("RGBA", (wide, high))
    draw = ImageDraw.Draw(picture)
    foot = high - FOOT["Gravestone1"]
    prop(picture, 22, foot - 9, 24, 29, lambda pen: (pen.ellipse((0, 0, 23, 22), fill=255), pen.rectangle((0, 11, 23, 28), fill=255)), RUIN, dark=4)
    draw.arc((13, 4, 30, 20), 180, 360, fill=COOL)
    draw.line((22, 7, 22, 17), fill=COOL, width=2)
    draw.line((17, 10, 26, 10), fill=COOL, width=2)
    block(draw, 5, foot - 8, 39, 10, 10, (COOL_LIGHT, COOL, COOL, GROUND_LIGHT), 1)
    for x in (9, 18, 27):  # panels on the front
        draw.rectangle((x, foot + 4, x + 6, foot + 9), fill=COOL, outline=GROUND_LIGHT)
    block(draw, 3, foot - 14, 41, 13, 5, (COOL_LIGHT, rgb("537571"), COOL, GROUND_LIGHT), 2)
    draw.line((4, foot - 12, 4, foot - 2), fill=MOON)
    draw.line((6, foot - 14, 30, foot - 14), fill=MOON)
    draw.line((10, foot - 8, 33, foot - 8), fill=COOL, width=2)  # a cross on the lid
    draw.line((16, foot - 12, 16, foot - 4), fill=COOL, width=2)
    draw.line((31, foot - 13, 28, foot - 7, 31, foot - 2, 29, foot + 2), fill=GROUND_LIGHT)
    for x, y in ((3, foot + 11), (37, foot + 10), (20, foot + 11)):
        box(draw, x, y - 2, x + 5, y + 1, MOSS)
        box(draw, x + 1, y - 3, x + 3, y - 2, rgb("44684c"))
    return outlined(picture)


def cross():
    """A tall cross with a ring, on two heavy steps."""
    wide, high = 44, 66
    picture = Image.new("RGBA", (wide, high))
    draw = ImageDraw.Draw(picture)
    foot = high - FOOT["Gravestone2"]
    block(draw, 4, foot - 13, 40, 16, 8, (COOL_LIGHT, rgb("537571"), COOL, GROUND_LIGHT), 3)
    draw.line((7, foot - 13, 34, foot - 13), fill=MOONLIT)
    block(draw, 10, foot - 17, 34, 9, 6, (COOL_LIGHT, MOONLIT, COOL, GROUND_LIGHT), 2)

    def shape(pen):
        pen.ellipse((5, 4, 26, 25), fill=255)
        pen.ellipse((9, 8, 22, 21), fill=0)
        pen.polygon(((12, 0), (19, 0), (18, 14), (21, 40), (10, 40), (13, 14)), fill=255)
        pen.polygon(((0, 11), (14, 12), (17, 12), (31, 11), (31, 18), (17, 17), (14, 17), (0, 18)), fill=255)

    def lines(pen):
        pen.line((16, 20, 16, 40), fill=COOL)
        pen.line((14, 24, 17, 27, 14, 30, 17, 33, 14, 36), fill=COOL)
        pen.ellipse((13, 12, 18, 17), fill=MOONLIT, outline=COOL)

    prop(picture, 22, foot - 11, 32, 41, shape, RUIN, dark=3, details=lines)
    for x, top, length in ((6, foot + 2, 9), (31, foot - 9, 10)):
        for i in range(length // 2):
            box(draw, x + i % 2, top + i * 2, x + 3 + i % 2, top + i * 2 + 2, MOSS)
    return outlined(picture)


def angel():
    """A stone angel with lowered head. Both hands rest on a sword that points to the ground."""
    wide, high = 64, 100
    picture = Image.new("RGBA", (wide, high))
    draw = ImageDraw.Draw(picture)
    foot, x = high - FOOT["Angel"], 32
    block(draw, 9, foot - 20, 55, 22, 12, (COOL_LIGHT, rgb("537571"), COOL, GROUND_LIGHT), 5)
    draw.line((15, foot - 20, 47, foot - 20), fill=MOONLIT)
    draw.rectangle((20, foot + 5, 42, foot + 10), fill=COOL, outline=GROUND_LIGHT)
    draw.line((24, foot + 8, 38, foot + 8), fill=COOL_LIGHT)
    draw.ellipse((18, foot - 16, 46, foot - 2), fill=COOL)
    base = foot - 8  # where the robe stands
    for side in (-1, 1):  # wings: a strong upper edge and three rows of feathers
        def at(dx, up):
            return x + side * dx, base - up
        tones = (COOL_LIGHT, MOONLIT, COOL) if side < 0 else (COOL, COOL_LIGHT, GROUND_LIGHT)
        feathers = (((3, 40), (9, 52), (18, 66), (24, 70), (28, 66), (29, 52), (27, 36), (23, 22), (20, 12), (17, 19), (14, 14), (12, 22), (9, 18), (7, 28)), tones[0])
        draw.polygon([at(*p) for p in feathers[0]], fill=feathers[1])
        for a, b in (((8, 44), (9, 19)), ((13, 50), (14, 16)), ((18, 54), (17, 20)), ((22, 56), (20, 14)), ((25, 56), (23, 24))):
            draw.line((at(*a), at(*b)), fill=tones[2])
        for points in (((7, 42), (12, 46), (18, 46), (24, 44), (28, 46)), ((8, 33), (13, 35), (19, 34), (26, 33))):
            draw.line([at(*p) for p in points], fill=tones[2])
        draw.line([at(*p) for p in ((3, 41), (9, 53), (18, 66), (24, 70), (28, 66))], fill=MOON if side < 0 else MOONLIT, width=2)
        draw.line([at(*p) for p in ((28, 65), (29, 52), (27, 37))], fill=tones[1])

    def body(pen):
        pen.polygon(((11, 15), (17, 15), (21, 18), (26, 28), (24, 34), (19, 36), (21, 44), (26, 60), (25, 62), (3, 62), (2, 60), (7, 44), (9, 36), (4, 34), (2, 28), (7, 18)), fill=255)

    def folds(pen):
        for a, b in (((10, 40), (6, 60)), ((18, 40), (21, 60)), ((13, 46), (11, 61))):
            pen.line((a, b), fill=COOL)
        pen.line(((8, 42), (4, 59)), fill=MOON)
        pen.polygon(((10, 20), (18, 20), (19, 30), (15, 32), (13, 32), (9, 30)), fill=COOL)  # the chest, between the arms
        pen.line(((11, 21), (13, 26)), fill=COOL_LIGHT)
        pen.line(((17, 21), (15, 26)), fill=COOL_LIGHT)
        pen.polygon(((6, 19), (9, 19), (9, 25), (7, 28), (13, 30), (13, 34), (5, 33), (3, 28)), fill=MOONLIT)  # sleeves
        pen.polygon(((22, 19), (19, 19), (19, 25), (21, 28), (15, 30), (15, 34), (23, 33), (25, 28)), fill=COOL_LIGHT)
        pen.line(((6, 19), (3, 28)), fill=MOON)
        pen.line(((4, 34), (12, 35)), fill=GROUND_LIGHT)
        pen.line(((16, 35), (23, 34)), fill=GROUND_LIGHT)
        pen.line(((9, 30), (9, 33)), fill=COOL)
        pen.line(((19, 30), (19, 33)), fill=COOL)

    prop(picture, x, base + 1, 28, 63, body, RUIN, dark=4, details=folds)
    top = base + 1 - 63
    # Head with long hair, looking down
    draw.ellipse((x - 6, top + 2, x + 5, top + 14), fill=COOL)
    draw.polygon(((x - 6, top + 8), (x - 7, top + 19), (x - 3, top + 17), (x + 3, top + 17), (x + 6, top + 19), (x + 5, top + 8)), fill=COOL)
    draw.ellipse((x - 4, top + 5, x + 3, top + 15), fill=MOONLIT)
    draw.ellipse((x - 6, top + 1, x + 5, top + 9), fill=COOL_LIGHT)
    draw.arc((x - 6, top + 1, x + 5, top + 10), 170, 290, fill=MOON)
    draw.line((x - 3, top + 11, x - 2, top + 11), fill=GROUND_LIGHT)
    draw.line((x + 1, top + 11, x + 2, top + 11), fill=GROUND_LIGHT)
    # Sword: knob, hands, guard, blade
    box(draw, x - 1, top + 27, x + 2, top + 30, MOON)
    box(draw, x - 3, top + 30, x + 3, top + 34, MOONLIT)
    draw.line((x - 3, top + 32, x + 2, top + 32), fill=COOL)
    box(draw, x - 7, top + 35, x + 7, top + 38, MOONLIT)
    draw.line((x - 7, top + 35, x + 5, top + 35), fill=MOON)
    draw.line((x - 7, top + 38, x + 6, top + 38), fill=COOL)
    box(draw, x - 2, top + 39, x + 2, top + 62, MOONLIT)
    draw.line((x - 2, top + 39, x - 2, top + 61), fill=MOON)
    draw.line((x + 1, top + 39, x + 1, top + 62), fill=COOL)
    box(draw, x - 1, top + 62, x + 1, top + 65, COOL)
    for dx, y in ((-21, foot - 4), (14, foot + 3), (-16, foot + 11), (19, foot + 9)):
        box(draw, x + dx, y, x + dx + 5, y + 2, MOSS)
        box(draw, x + dx + 1, y - 1, x + dx + 4, y, rgb("44684c"))
    return outlined(picture)


# ---------------------------------------------------------------- signs

SKULL = """
..g...gg...g..
..gg..gg..gg..
..gggggggggg..
..gyggrrggyg..
..gggggggggg..
.bbbbbbbbbbbs.
.bwwbbbbbbbbs.
bbwbbbbbbbbbss
bbb###bb###bss
bbb###bb###bss
bbb###bb###bss
.bbbbb##bbbss.
.sbbbb##bbss..
..sbbbbbbss...
..b#b#b#b#s...
..b#b#b#b#s..."""
SIGN_COLOURS = {"g": GOLD, "y": GOLD_LIGHT, "r": rgb("c25a9a"), "b": BONE, "w": BONE_LIGHT, "s": STONE_LIGHT, "#": OUTLINE}


def sign(kind):
    """A board on two short chains, 32 by 32."""
    picture = Image.new("RGBA", (32, 32))
    draw = ImageDraw.Draw(picture)
    for x in (6, 24):
        box(draw, x, 0, x + 2, 2, IRON_EDGE)
        box(draw, x - 1, 2, x + 3, 5, IRON_EDGE)
        box(draw, x, 3, x + 2, 4, OUTLINE)
    box(draw, 2, 6, 30, 30, IRON_LIGHT)
    draw.line((2, 6, 29, 6), fill=IRON_EDGE)
    draw.line((2, 6, 2, 29), fill=IRON_EDGE)
    box(draw, 4, 8, 28, 28, rgb("201d30"))
    for x in (3, 28):
        for y in (7, 28):
            draw.point((x, y), BONE)
    if kind == "graveyard":
        box(draw, 5, 24, 27, 27, MOSS)
        prop(picture, 16, 26, 15, 17, lambda pen: (pen.ellipse((0, 0, 14, 14), fill=255), pen.rectangle((0, 7, 14, 17), fill=255)), (STONE_LIGHT, BONE_LIGHT, STONE), dark=3)
        box(draw, 15, 12, 17, 21, OUTLINE)
        box(draw, 12, 14, 20, 16, OUTLINE)
        for x in (6, 10, 21, 25):
            draw.line((x, 25, x, 22), fill=rgb("6f9c3a"))
    elif kind == "chapel":
        paint_arch(picture, 16, 28, 8, 9, 19, BONE)
        paint_arch(picture, 16, 27, 6, 9, 16, OUTLINE)
        mask = arch_mask(6, 9, 16)
        y, x = np.mgrid[0:16, 0:12]
        for part, colour in (((x < 5) & (y < 8), "b894f4"), ((x > 6) & (y < 8), "7a50c8"), ((x < 5) & (y > 8), "2f8cf0"), ((x > 6) & (y > 8), "c25a9a")):
            paint(picture, 10, 11, mask & part, rgb(colour))
        draw.line((11, 21, 13, 21), fill=rgb("9fdcff"))
        draw.line((12, 15, 13, 15), fill=rgb("f4e6ff"))
    else:
        for y, row in enumerate(SKULL.split()):
            for x, mark in enumerate(row):
                if mark != ".":
                    draw.point((x + 9, y + 10), SIGN_COLOURS[mark])
    return outlined_inside(picture)


def outlined_inside(picture):
    """The same dark outline; the picture leaves room for it."""
    return outlined(picture)


def all_props():
    return {"Pillar1": shorter(pillar(), 30, 20), "Gravestone1": tomb(), "Gravestone2": cross(), "Angel": angel(),
            "SignGraveyard": sign("graveyard"), "SignChapel": sign("chapel"), "SignBoss": sign("boss"),
            "DoorClosed": door(False), "DoorOpen": door(True), "DoorSideClosed": side_door(False), "DoorSideOpen": side_door(True)}
