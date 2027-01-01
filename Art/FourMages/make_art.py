"""Turns the open-licence sources into the sprites of Four Mages. Needs Pillow.

Run from the repo root: py Art/FourMages/make_art.py
Where every source comes from: Docs/FourMages/ART_SOURCES.md
"""
import colorsys
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).parent / "Sources"
OUT = Path("Assets/Games/FourMages/Art")
OUT.mkdir(parents=True, exist_ok=True)
CRAWL = HERE / "dungeon-crawl"
PLAYERS = [(255, 241, 184), (255, 154, 200), (63, 224, 207), (185, 167, 143)]
random.seed(7)


def load(path):
    return Image.open(path).convert("RGBA")


def save(image, name):
    image.save(OUT / f"{name}.png")


def mix(a, b, share):
    return tuple(round(x + (y - x) * share) for x, y in zip(a, b))


def remap(image, change):
    result = image.copy()
    pixels = result.load()
    for y in range(result.height):
        for x in range(result.width):
            r, g, b, a = pixels[x, y]
            if a:
                pixels[x, y] = change(x, y, r, g, b, a)
    return result


def graded(image, tint, strength=1.0):
    return remap(image, lambda x, y, r, g, b, a: (
        min(255, round(r * tint[0] * strength)), min(255, round(g * tint[1] * strength)),
        min(255, round(b * tint[2] * strength)), a))


def mages():
    source = load(HERE / "mages-rework/mage-light.png")
    for slot, colour in enumerate(PLAYERS):
        dark, middle = mix((18, 12, 34), colour, 0.16), mix((52, 30, 74), colour, 0.72)

        def robe(x, y, r, g, b, a):
            hue, saturation, value = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if hue > 0.78:
                return 255, 250, 210, a
            if saturation < 0.3 and value > 0.55:
                return (26, 18, 38, a) if 8 < y % 32 < 17 else (214, 168, 72, a)
            light = (0.3 * r + 0.59 * g + 0.11 * b) / 130
            shade = mix(dark, middle, light * 2) if light < 0.5 else mix(middle, colour, min(1, light * 2 - 1))
            return (*shade, a)

        save(remap(source, robe), f"Mage{slot + 1}")


def characters():
    save(load(HERE / "skeletons-rework/skeleton-SWEN.png"), "Skeleton")
    save(load(CRAWL / "statue_sigmund.png"), "Dummy")
    shadow = Image.new("RGBA", (18, 7))
    warning = Image.new("RGBA", (26, 11))
    for image, colour, edge_only in ((shadow, (8, 6, 16, 150), False), (warning, (229, 38, 60, 255), True)):
        w, h = image.size
        for y in range(h):
            for x in range(w):
                far = ((x + .5 - w / 2) / (w / 2)) ** 2 + ((y + .5 - h / 2) / (h / 2)) ** 2
                if far <= 1:
                    image.putpixel((x, y), colour if not edge_only or far > .6 else (*colour[:3], 90))
    save(shadow, "Shadow")
    save(warning, "WarningFloor")


ICONS = {
    "Fire": ("""
......#.........
......##........
.....#a#........
.....#aa#.......
....#aaa#..#....
..#.#abaa##a#...
..##aabbaaaa#...
.#a#abbbbaaa#...
.#aaabbcbbaaa#..
.#aabbccbbbaa#..
.#aabbccccbaa#..
.#aabcccccbaa#..
..#aabccccba#...
...#aabccba#....
....########....
................""", "#4a1410", "#ff6a22", "#ffb43c", "#fff2a8"),
    "Water": ("""
.......#........
......#b#.......
......#b#.......
.....#bab#......
.....#baa#......
....#bbaaa#.....
....#baaaa#.....
...#bbaaaaa#....
...#bcbaaaaa#...
..#bccbaaaaa#...
..#bcbaaaaaa#...
..#bcbaaaaaa#...
..#bbbaaaaaa#...
...#bbaaaaa#....
....#######.....
................""", "#101c4a", "#2f8cf0", "#7cc8ff", "#ffffff"),
    "Storm": ("""
.........####...
........#bbb#...
.......#bbb#....
......#bcb#.....
.....#bcb#......
....#bcb####....
...#bccbbbb#....
...#####bcb#....
......#bcb#.....
.....#bcb#......
....#bcb#.......
....#bb#........
...#bb#.........
...#b#..........
...##...........
................""", "#24104a", "#a06cf0", "#b884ff", "#f4e6ff"),
    "Earth": ("""
................
.....#####......
...##ccbbb##....
..#ccbbbbaaa#...
..#cbbb#baaa#...
.#cbbb#bbaaaa#..
.#bbbb#baaaaa#..
.#bbb#aa#aaaa#..
.#bbaaaaa#aaa#..
.#baaaaaa#aaa#..
.#aaaaaaaa#aa#..
..#aaaaaaaaa#...
..#aaaaaaaa#....
...#########....
................
................""", "#1c2410", "#5f8a34", "#8cc152", "#d2f08c"),
}


def icons():
    for name, (drawing, *colours) in ICONS.items():
        image = Image.new("RGBA", (16, 16))
        for y, line in enumerate(drawing.strip("\n").split("\n")):
            for x, mark in enumerate(line):
                if mark != ".":
                    image.putpixel((x, y), (*bytes.fromhex(colours["#abc".index(mark)][1:]), 255))
        save(image, name)


def strip(frames, name):
    w, h = frames[0].size
    sheet = Image.new("RGBA", (w * len(frames), h))
    for i, frame in enumerate(frames):
        sheet.paste(frame, (i * w, 0))
    save(sheet, name)


def cut(image, width, first, last):
    return [image.crop((i * width, 0, (i + 1) * width, image.height)) for i in range(first, last)]


def spells():
    spells_folder = HERE / "pixel-art-spells"
    magic = HERE / "gothicvania-magic-pack-9"
    save(load(spells_folder / "Fireball.png"), "FlightFire")
    save(load(spells_folder / "Water Bolt.png"), "FlightWater")
    save(load(spells_folder / "Arcane Bolt.png"), "FlightStorm")
    rock = load(CRAWL / "rock_0_new.png")
    rock = rock.crop(rock.getbbox())
    tile = Image.new("RGBA", (20, 20))
    tile.paste(rock, ((20 - rock.width) // 2, (20 - rock.height) // 2))
    tile = remap(tile, lambda x, y, r, g, b, a: (*mix((30, 38, 20), (176, 214, 110), min(1, (r + g + b) / 420)), a))
    strip([tile.rotate(-90 * i) for i in range(4)], "FlightEarth")

    bomb = load(magic / "Fire-bomb.png")
    strip(cut(bomb, 64, 7, 14), "ImpactFire")
    stone = remap(bomb, lambda x, y, r, g, b, a: (*mix((34, 40, 24), (206, 222, 150), (r * .5 + g + b * .5) / 510), a))
    strip(cut(stone, 64, 7, 14), "ImpactEarth")
    strip(cut(load(magic / "Dark-Bolt.png"), 64, 5, 11), "ImpactStorm")
    save(load(spells_folder / "Splash.png"), "ImpactWater")
    death = load(HERE / "gothicvania-church/enemy-death.png")
    strip(cut(death, 81, 3, 9), "ImpactBlast")


def round_patch(tiles, name, alpha, tint, strength=1.0):
    size = 128
    image = Image.new("RGBA", (size, size))
    for y in range(0, size, 32):
        for x in range(0, size, 32):
            image.paste(random.choice(tiles), (x, y))
    image = graded(image, tint, strength)
    wave = [random.uniform(0, 6.28) for _ in range(3)]
    for y in range(size):
        for x in range(size):
            dx, dy = x + .5 - size / 2, y + .5 - size / 2
            angle, far = math.atan2(dy, dx), math.hypot(dx, dy) / (size / 2)
            edge = .93 + .03 * math.sin(5 * angle + wave[0]) + .03 * math.sin(9 * angle + wave[1])
            r, g, b, a = image.getpixel((x, y))
            if far > edge or (far > edge - .07 and (x // 2 + y // 2) % 2):
                image.putpixel((x, y), (0, 0, 0, 0))
            else:
                image.putpixel((x, y), (r, g, b, round(min(a, 255) * alpha) if a else round(120 * alpha)))
    save(image, name)


def flat(image, strength):
    """Pulls a tile towards its own average, so that the floor stays calm behind the fight."""
    small = image.convert("RGB").resize((1, 1), Image.BOX).getpixel((0, 0))
    return remap(image, lambda x, y, r, g, b, a: (*mix((r, g, b), small, strength), a))


def patches(w, h, count, smallest, largest):
    """Soft round spots, 0 to 1, for moss and damp stone."""
    spots = [(random.uniform(0, w), random.uniform(0, h), random.uniform(smallest, largest)) for _ in range(count)]
    return lambda x, y: max(max(0, 1 - math.hypot(x - sx, (y - sy) * 1.3) / size) for sx, sy, size in spots)


def courtyard():
    """The floor is 48 by 28 metres at 16 pixels per metre, with 4 metres of wall and dark around it."""
    margin = 64
    w, h = 768 + 2 * margin, 448 + 2 * margin
    centre_x, centre_y = w // 2, h // 2
    image = Image.new("RGBA", (w, h), (12, 11, 20, 255))
    cobble_tint, slab_tint = (.80, .76, 1.06), (.74, .70, .96)
    cobble = [flat(graded(load(CRAWL / f"cobble_blood_{i}_old.png"), cobble_tint, .95), .30) for i in (1, 2, 4)]
    slabs = [flat(graded(load(CRAWL / f"rect_gray_{i}_old.png"), slab_tint, .80), .35) for i in range(4)]
    moss = [load(CRAWL / f"moss_{i}.png") for i in range(4)]

    def tiled(tiles, weights=None):
        layer = Image.new("RGBA", (w, h))
        for y in range(margin, h - margin, 32):
            for x in range(0, w, 32):
                layer.paste(random.choices(tiles, weights)[0], (x, y))
        return layer

    stones, paving, green = tiled(cobble), tiled(slabs), tiled(moss)
    image.paste(stones.crop((margin, margin, w - margin, h - margin)), (margin, margin))
    pixels, paved, grown = image.load(), paving.load(), green.load()
    mossy, damp = patches(w, h, 26, 26, 74), patches(w, h, 16, 30, 90)
    for y in range(margin, h - margin):
        for x in range(margin, w - margin):
            dx, dy = x - centre_x, y - centre_y
            edge = 5 * math.sin(x * .11) * math.sin(y * .07) + 3 * math.sin((x + y) * .23)
            on_path = abs(dx) < 40 + edge and dy < 0 or abs(dy) < 40 + edge or math.hypot(dx, dy) < 104
            r, g, b = paved[x, y][:3] if on_path else pixels[x, y][:3]
            amount = mossy(x, y) * (.5 if on_path else 1)
            mr, mg, mb = grown[x, y][:3]
            # Only the bright blades of the moss, broken up by a checkerboard at the edge of a spot
            if mg > 30 and (amount > .45 or amount > .15 and (x // 2 + y // 2) % 2):
                r, g, b = mix((r, g, b), (mr + 30, mg * .72 + 44, mb + 52), .75)
            wet = damp(x, y)
            if wet > .5 or wet > .35 and (x + y) % 2:
                r, g, b = r * .74, g * .78, b * .92
            pixels[x, y] = (round(r), round(g), round(b), 255)

    # The seal the mages defend is carved into the stone
    seal = magic_seal(192)
    for y in range(seal.height):
        for x in range(seal.width):
            if seal.getpixel((x, y))[3]:
                px, py = centre_x - 96 + x, centre_y - 96 + y
                pixels[px, py] = (*mix(pixels[px, py][:3], (13, 11, 24), .72), 255)
                below = pixels[px, py + 1]
                if not (y + 1 < seal.height and seal.getpixel((x, y + 1))[3]):
                    pixels[px, py + 1] = (*mix(below[:3], (150, 138, 190), .35), 255)

    bones = bone_shapes()
    for _ in range(46):
        bone = random.choice(bones).rotate(90 * random.randrange(4))
        bone = graded(bone, (.52, .48, .56))
        x, y = random.randrange(margin + 8, w - margin - 24), random.randrange(margin + 20, h - margin - 24)
        image.alpha_composite(bone, (x, y))
    # Old and nearly black: bright red is only for an attack that is about to land
    for i in (1, 2, 3, 4):
        stain = remap(load(CRAWL / f"blood_red_{i}_new.png"), lambda x, y, r, g, b, a: (round(r * .16) + 8, 9, 18, round(a * .6)))
        for _ in range(2):
            image.alpha_composite(stain, (random.randrange(margin, w - margin - 32), random.randrange(margin, h - margin - 32)))

    brick_tint = (.92, .84, 1.12)
    plain = [graded(load(CRAWL / f"catacombs_{i}.png"), brick_tint, 1.05) for i in (0, 1, 2, 3, 4)]
    top = [graded(tile, (1, 1, 1), .30) for tile in plain]
    for x in range(margin - 32, w - margin + 32, 32):
        image.paste(random.choice(top), (x, 0))
        image.paste(random.choice(plain), (x, 32))
        image.paste(random.choice(top), (x, h - margin))
    for y in range(32, h - margin, 32):
        for x in (margin - 32, w - margin):
            image.paste(random.choice(top), (x, y))
    draw = ImageDraw.Draw(image)
    # A light rim on top of the wall, and a dark foot where it meets the floor
    draw.rectangle((margin - 32, 30, w - margin + 31, 31), fill=(92, 84, 122, 255))
    draw.rectangle((margin, 62, w - margin - 1, 63), fill=(18, 15, 28, 255))
    dark = (8, 7, 14)
    draw.rectangle((centre_x - 40, 0, centre_x + 39, 63), fill=(*dark, 255))
    for x in range(64):
        for y in range(80):
            shade = x / 64
            pixel = paved[x, centre_y - 40 + y][:3]
            faded = (*(round(part * (edge_part / 255)) for part, edge_part in zip(pixel, mix(dark, (255, 255, 255), shade))), 255)
            image.putpixel((x, centre_y - 40 + y), faded)
            image.putpixel((w - 1 - x, centre_y - 40 + y), faded)
    for step in range(4):
        draw.rectangle((centre_x - 40, 48 + step * 4, centre_x + 39, 51 + step * 4), fill=(*mix(dark, (70, 64, 96), .2 + step * .22), 255))
    pillar = graded(load(CRAWL / "statue_archer.png"), (.95, .9, 1.15), 1)
    for x in (centre_x - 76, centre_x + 44):
        image.alpha_composite(pillar, (x, 34))
    scenery = load(HERE / "dark-fantasy-scenery/misc_scenery.png")
    candles, skull, cage = scenery.crop((4, 8, 43, 64)), scenery.crop((26, 82, 73, 102)), scenery.crop((44, 0, 75, 78))
    candles, skull, cage = (graded(part.crop(part.getbbox()), (.9, .86, 1.05)) for part in (candles, skull, cage))
    for x in (centre_x - 170, centre_x + 132, centre_x - 292, centre_x + 254):
        image.alpha_composite(candles, (x, 66 - candles.height))
    for x in (centre_x - 232, centre_x + 196):
        image.alpha_composite(cage, (x, max(0, 58 - cage.height)))
    for x in (centre_x - 350, centre_x + 300):
        image.alpha_composite(skull, (x, 66 - skull.height))

    pixels = image.load()
    for y in range(margin, margin + 24):
        for x in range(margin, w - margin):
            shade = .45 + .55 * ((y - margin) // 4) / 6
            r, g, b, a = pixels[x, y]
            if abs(x - centre_x) > 40:
                pixels[x, y] = (round(r * shade), round(g * shade), round(b * shade), a)
    save(image, "Courtyard")
    strip([load(CRAWL / f"torch_{i}.png") for i in range(1, 5)], "Torch")


def magic_seal(size):
    """A white circle of runes. The game gives it the colour of a player."""
    image = Image.new("RGBA", (size, size))
    draw = ImageDraw.Draw(image)
    middle = (size - 1) / 2
    white = (255, 255, 255, 255)
    thick = max(1, size // 96)

    def circle(share, width):
        far = middle * share
        draw.ellipse((middle - far, middle - far, middle + far, middle + far), outline=white, width=width)

    def point(angle, share):
        return middle + math.cos(angle) * middle * share, middle + math.sin(angle) * middle * share

    circle(1, 2 * thick)
    circle(.90, thick)
    circle(.66, thick)
    circle(.20, thick)
    star = [point(math.pi / 4 * i - math.pi / 2, .66) for i in range(8)]
    for i in range(8):
        draw.line((star[i], star[(i + 3) % 8]), fill=white, width=thick)
    strokes = ((-1, -1, -1, 1), (-1, -1, 1, 0), (1, 0, -1, 1), (1, -1, 1, 1), (-1, 0, 1, 0), (-1, 1, 1, -1), (0, -1, 0, 1))
    for i in range(16):
        angle = math.pi / 8 * (i + .5)
        for ax, ay, bx, by in random.sample(strokes, 3):
            ends = []
            for along, out in ((ax, ay), (bx, by)):
                ends.append(point(angle + along * .07, .78 + out * .065))
            draw.line(ends, fill=white, width=thick)
    return image


BONES = (
    """.####.
######
#..#.#
######
.####.
.#.#..""",
    """#.....#
#######
#.....#""",
    """##....
###...
..##..
...###
....##""",
    """#.#.#
#####
#.#.#""",
    """###
.##
##.""",
    """##..
.###""",
    """.#.
###
.#.
.#.
###""",
    """####
#..#
.##.""",
)


def drawn(text, colours):
    lines = text.split("\n")
    image = Image.new("RGBA", (max(map(len, lines)), len(lines)))
    for y, line in enumerate(lines):
        for x, mark in enumerate(line):
            if mark != ".":
                image.putpixel((x, y), (*bytes.fromhex(colours[mark]), 255))
    return image


def bone_shapes():
    result = []
    for text in BONES:
        bone = drawn(text, {"#": "e6e0ee"})
        for x in range(bone.width):
            for y in range(bone.height):
                if bone.getpixel((x, y))[3] and (y + 1 == bone.height or not bone.getpixel((x, y + 1))[3]):
                    bone.putpixel((x, y), (150, 142, 172, 255))
        result.append(bone)
    return result


def particles():
    """One row of eight 16 by 16 cells for each kind, in the order of ParticleKind."""
    sheet = Image.new("RGBA", (128, 128))

    def block(row, column, points, colour, alpha=255):
        for x, y in points:
            sheet.putpixel((column * 16 + 8 + x, row * 16 + 8 + y), (*bytes.fromhex(colour), alpha))

    dot = {1: [(0, 0)], 2: [(0, 0), (-1, 0), (0, -1), (-1, -1)], 3: [(x, y) for x in (-1, 0, 1) for y in (-1, 0, 1)]}
    plus = [(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)]
    for i, (size, colour) in enumerate(zip((3, 3, 2, 2, 2, 1, 1, 1), (
            "fff6c8", "ffdf6e", "ffc044", "ff9430", "ff6a22", "e84a1e", "a5301e", "5a201e"))):
        block(0, i, dot[size], colour)
    for i, colour in enumerate(("f2fcff", "c4ecff", "8fd6ff", "62bcff", "3fa0f5", "3584d8", "2a63b0", "1f467f")):
        block(1, i, dot[2] + ([(0, -2)] if i < 4 else []), colour)
        if i < 5:
            block(1, i, [(-1, -1)], "ffffff")
    long = plus + [(2, 0), (-2, 0), (0, 2), (0, -2)]
    for i, (points, colour) in enumerate(zip((long, plus, long, dot[1], plus, long, plus, dot[1]), (
            "ffffff", "f4e6ff", "e2c6ff", "ffffff", "d0a4ff", "b884ff", "a06cf0", "7a48cc"))):
        block(2, i, points, colour)
        block(2, i, dot[1], "ffffff")
    for i in range(8):
        points = [(x, y) for x in range(-2, 3) for y in range(-2, 2) if abs(x + .3) + abs(y) * 1.2 < random.uniform(1.6, 3)] or dot[2]
        block(3, i, points, "6f8a44")
        block(3, i, [p for p in points if (p[0], p[1] - 1) not in points], "b4d672")
        block(3, i, [p for p in points if (p[0], p[1] + 1) not in points], "3a4626")
    for i, bone in enumerate(bone_shapes()):
        sheet.paste(bone, (i * 16 + 8 - bone.width // 2, 64 + 8 - bone.height // 2))
    for row, light, dark in ((5, (168, 158, 184), (96, 88, 116)), (6, (240, 250, 255), (160, 190, 214))):
        for i in range(8):
            far = 2.5 + i * .62
            lumps = [(random.uniform(-far, far) * .35, random.uniform(-far, far) * .35, far * .72) for _ in range(4)]
            for y in range(-8, 8):
                for x in range(-8, 8):
                    inside = max(size - math.hypot(x + .5 - lx, y + .5 - ly) for lx, ly, size in lumps)
                    gone = (i - 3) / 5
                    hole = ((x * 5 + y * 3) % 7 + (x + y) % 2 * 3) / 10
                    if inside > 0 and hole >= gone:
                        block(row, i, [(x, y)], "%02x%02x%02x" % (light if y < -far * .1 else mix(light, dark, .55 if y < far * .4 else 1)))
    for i, points in enumerate((long, plus, plus, long, plus, dot[2], dot[1], dot[1])):
        block(7, i, points, "ffffff")
    save(sheet, "Particles")

    mist = Image.new("RGBA", (256, 64))
    cloud = [(random.uniform(40, 216), random.uniform(22, 42), random.uniform(14, 30)) for _ in range(13)]
    for y in range(64):
        for x in range(256):
            inside = max(1 - math.hypot((x - cx) * .55, y - cy) / size for cx, cy, size in cloud)
            level = round(max(0, inside) * 4) / 4
            if level:
                mist.putpixel((x, y), (255, 255, 255, round(255 * level)))
    save(mist, "Mist")


SMALL_ICONS = {
    "Fire": ("""....a....
...aa....
...aba.a.
.a.abbaa.
.aabbbba.
.abbcbba.
.abcccba.
.aabccba.
..aaaaa..""", {"a": "ff6a22", "b": "ffb43c", "c": "fff2a8"}),
    "Water": ("""....b....
....b....
...bba...
...baa...
..bbaaa..
..bcaaa..
..bcaaa..
..bbaaa..
...aaa...""", {"a": "2f8cf0", "b": "7cc8ff", "c": "ffffff"}),
    "Storm": ("""....bbbb.
...bccb..
...bcb...
..bccbbb.
..bbbccb.
....bcb..
...bcb...
...bb....
..bb.....""", {"b": "b884ff", "c": "ffffff"}),
    "Earth": ("""..bbbb...
.bccbba..
bcbbb.aa.
bbbb.aaa.
bbba.aaaa
bbaaa.aaa
baaaa.aaa
.aaaaaaa.
..aaaaa..""", {"a": "5f8a34", "b": "8cc152", "c": "d2f08c"}),
}


def marks():
    for name, (text, colours) in SMALL_ICONS.items():
        save(drawn(text, colours), f"Mark{name}")
    frames = []
    for step in range(12):
        ring = Image.new("RGBA", (19, 19))
        for y in range(19):
            for x in range(19):
                far = math.hypot(x - 9, y - 9)
                turn = (math.atan2(x - 9, 9 - y) / (2 * math.pi)) % 1
                if 7.4 < far < 9.5:
                    ring.putpixel((x, y), (255, 255, 255, 255) if turn >= step / 12 else (70, 64, 92, 255))
        frames.append(ring)
    strip(frames, "MarkRing")
    plate = Image.new("RGBA", (19, 19))
    for y in range(19):
        for x in range(19):
            if math.hypot(x - 9, y - 9) < 9.5:
                plate.putpixel((x, y), (20, 18, 31, 255))
    save(plate, "MarkPlate")


def hud():
    def frame(name, fill, light, middle, dark, stud):
        image = Image.new("RGBA", (24, 24))
        draw = ImageDraw.Draw(image)
        for inset, colour in enumerate((dark, light, middle, dark)):
            draw.rectangle((1 + inset, 1 + inset, 22 - inset, 22 - inset), outline=colour)
        draw.rectangle((5, 5, 18, 18), fill=fill)
        draw.line((2, 21, 21, 21), fill=middle)
        draw.line((21, 2, 21, 21), fill=middle)
        if stud:
            for cx, cy in ((3, 3), (20, 3), (3, 20), (20, 20)):
                for y in range(24):
                    for x in range(24):
                        far = abs(x - cx) + abs(y - cy)
                        if far <= 3:
                            image.putpixel((x, y), dark if far == 3 else (255, 232, 160, 255) if far == 0 else stud)
        save(image, name)

    iron, shade, black = (122, 112, 150, 255), (70, 62, 94, 255), (14, 12, 22, 255)
    frame("HudFrame", (20, 17, 32, 216), iron, shade, black, (206, 152, 58, 255))
    frame("HudSlot", (12, 10, 20, 230), (206, 152, 58, 255), (122, 82, 38, 255), black, None)
    bar = Image.new("RGBA", (12, 8), (28, 24, 40, 255))
    draw = ImageDraw.Draw(bar)
    draw.rectangle((0, 0, 11, 7), outline=black)
    draw.rectangle((1, 1, 10, 6), outline=shade)
    save(bar, "HudBar")
    shine = Image.new("RGBA", (2, 4))
    for y, tone in enumerate((255, 224, 190, 148)):
        for x in range(2):
            shine.putpixel((x, y), (tone, tone, tone, 255))
    save(shine, "HudFill")
    for slot in range(4):
        sheet = Image.open(OUT / f"Mage{slot + 1}.png")
        save(sheet.crop((28, 65, 44, 81)), f"Portrait{slot + 1}")


mages()
characters()
icons()
spells()
round_patch([load(CRAWL / f"cloud_calc_dust_{i}.png") for i in range(4)], "ZoneSteam", .62, (.86, .92, 1))
round_patch([load(CRAWL / f"lava_{i}.png") for i in range(4)], "ZoneMagma", .9, (1, .9, .8))
round_patch([load(CRAWL / f"mud_{i}.png") for i in range(4)], "ZoneMud", .95, (1.35, 1.25, 1.15), 1.25)
courtyard()
save(magic_seal(96), "Seal")
particles()
marks()
hud()
