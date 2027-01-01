"""Turns the open-licence sources into the sprites of Four Mages. Needs Pillow.

Run from the repo root: py Art/FourMages/make_art.py
Where every source comes from: Docs/FourMages/ART_SOURCES.md
"""
import colorsys
import math
import random
from pathlib import Path

from PIL import Image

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


def courtyard():
    """The floor is 48 by 28 metres at 16 pixels per metre, with 4 metres of wall and dark around it."""
    margin = 64
    w, h = 768 + 2 * margin, 448 + 2 * margin
    image = Image.new("RGBA", (w, h), (12, 11, 20, 255))
    floor = [graded(load(CRAWL / f"cobble_blood_{i}_old.png"), (.66, .62, .92), .92) for i in (4, 5, 7)]
    for y in range(margin, h - margin, 32):
        for x in range(margin, w - margin, 32):
            image.paste(random.choices(floor, (8, 5, 1))[0], (x, y))
    brick_tint = (.78, .74, 1.0)
    plain = [graded(load(CRAWL / f"catacombs_{i}.png"), brick_tint, .95) for i in (0, 1, 2, 3, 4)]
    top = [graded(tile, (1, 1, 1), .38) for tile in plain]
    for x in range(margin - 32, w - margin + 32, 32):
        image.paste(random.choice(top), (x, 0))
        image.paste(random.choice(plain), (x, 32))
        image.paste(random.choice(top), (x, h - margin))
    for y in range(32, h - margin, 32):
        for x in (margin - 32, w - margin):
            image.paste(random.choice(top), (x, y))
    dark = Image.new("RGBA", (96, 96), (8, 7, 14, 255))
    path = Image.new("RGBA", (64, 96))
    for y in range(0, 96, 32):
        for x in (0, 32):
            path.paste(floor[0], (x, y))
    centre_x, centre_y = w // 2, h // 2
    image.paste(dark.crop((0, 0, 80, 64)), (centre_x - 40, 0))
    for x in range(64):
        column = mix((8, 7, 14), (255, 255, 255), x / 64)
        for y in range(80):
            pixel = path.getpixel((x, y))[:3]
            faded = tuple(round(part * light / 255) for part, light in zip(pixel, column))
            image.putpixel((x, centre_y - 40 + y), (*faded, 255))
            image.putpixel((w - 1 - x, centre_y - 40 + y), (*faded, 255))
    pillar = graded(load(CRAWL / "statue_archer.png"), (.8, .76, 1), .9)
    for x in (centre_x - 64, centre_x + 32):
        image.alpha_composite(pillar, (x, 34))
    pixels = image.load()
    torches = [(margin + 48 + i * 112, 46) for i in range(7) if abs(margin + 48 + i * 112 - centre_x) > 70]
    for y in range(h):
        for x in range(w):
            r, g, b, a = pixels[x, y]
            # shadow under the walls, darker corners, warm light around the torches
            inside_y, inside_x = y - margin, min(x - margin, w - margin - x)
            shade = 1.0
            if 0 <= inside_y < 20 and inside_x >= 0:
                shade = .55 + .45 * (inside_y // 4) / 5
            far = math.hypot((x - centre_x) / (w / 2), (y - centre_y) / (h / 2))
            shade *= 1.08 - .30 * min(1.3, far) ** 2
            warm = sum(max(0, 1 - math.hypot(x - tx, (y - ty) * 1.1) / 92) ** 1.6 for tx, ty in torches)
            warm = round(warm * 8) / 8
            pixels[x, y] = (min(255, round(r * shade * (1 + 1.5 * warm))), min(255, round(g * shade * (1 + .75 * warm))),
                            min(255, round(b * shade * (1 + .1 * warm))), 255)
    save(image, "Courtyard")
    strip([load(CRAWL / f"torch_{i}.png") for i in range(1, 5)], "Torch")
    print("torches", [((x - centre_x) / 16, (centre_y - y) / 16) for x, y in torches])


mages()
characters()
icons()
spells()
round_patch([load(CRAWL / f"cloud_calc_dust_{i}.png") for i in range(4)], "ZoneSteam", .62, (.86, .92, 1))
round_patch([load(CRAWL / f"lava_{i}.png") for i in range(4)], "ZoneMagma", .9, (1, .9, .8))
round_patch([load(CRAWL / f"mud_{i}.png") for i in range(4)], "ZoneMud", .95, (1.35, 1.25, 1.15), 1.25)
courtyard()
