"""Makes every picture of the three rooms, the list of lights, and the pictures to check them with.

Run: python -I build.py <output folder> <folder with Mage1.png, Skeleton.png, Lantern.png, Torch.png, Wisp.png, Courtyard.png> [folder for the check pictures]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import bosshall
import chapel
import graveyard
from parts import *
from props import FOOT, all_props

ROOMS = {"Graveyard": graveyard, "Chapel": chapel, "BossHall": bosshall}
STANDS = {
    "Graveyard": ((-10, 5, "Gravestone1"), (-5, -4, "Gravestone2"), (6, -5, "Gravestone1"), (10, 4, "Gravestone2"), (-12, -6, "Gravestone2"), (0, 4.5, "Angel")),
    "Chapel": tuple((x, y, "Pillar1") for y in (4.5, -4.5) for x in (-8, 0, 8)),
    "BossHall": tuple((x, y, "Pillar1") for y in (6, -6) for x in (-10, 10)),
}
NORTH_DOOR = {"Graveyard": (12, "SignChapel"), "Chapel": (13, "SignBoss")}


def figure(art, name):
    return Image.open(art / f"{name}.png").convert("RGBA").crop((0, 0, 24, 32))


def furnished(name, room, art, pieces, opened):
    """A room with everything the game puts in it, and a few fighters."""
    image = room.picture().convert("RGBA")

    def put(picture, x, y, foot):
        px, py = round(room.X + x * 16), round(room.Y - y * 16)
        image.paste(picture, (px - picture.width // 2, py - picture.height + foot), picture)

    shadow = Image.open(art / "Shadow.png").convert("RGBA")
    for kind, x, y, *_ in room.lights():
        if kind in ("lantern", "torch", "ghost"):
            sheet = Image.open(art / ({"lantern": "Lantern", "torch": "Torch", "ghost": "Wisp"}[kind] + ".png")).convert("RGBA")
            part = sheet.crop((0, 0, {"lantern": 8, "torch": 32, "ghost": 16}[kind], sheet.height))
            put(part, x, y, part.height // 2)
    if name in NORTH_DOOR:
        y, board = NORTH_DOOR[name]
        put(pieces["DoorOpen" if opened else "DoorClosed"], 0, y, 0)
        put(pieces[board], 0, y + 5.1, 0)
    half_x, half_y = (room.RIGHT - room.LEFT) / 32, (room.BOTTOM - room.TOP) / 32
    things = [(y, pieces[prop_name], x, FOOT[prop_name]) for x, y, prop_name in STANDS[name]]
    mages = [figure(art, f"Mage{i}") for i in (1, 2, 3, 4)]
    bones = figure(art, "Skeleton")
    for i, (x, y) in enumerate(((1.5, -1), (-3, 1.2), (4, 2), (-1.5, -3))):
        things.append((y, mages[i], x, 1))
    for x, y in ((-half_x + 1, 1), (-half_x + 2.2, -1), (-half_x + 3.5, .4), (-half_x + 5, -1.6), (half_x - 1, .6), (half_x - 2.5, -1.2), (half_x - 4, 1.4), (half_x - 1, -half_y + .6), (-half_x + 1, half_y - 1),
                 (-7.2, 5.6), (7.3, -3.4), (0, half_y - .8), (-8, 2), (3, 6.4), (half_x - 1.2, half_y - 1.4), (-half_x + 1.4, -half_y + .7)):
        things.append((y, bones, x, 1))
    for y, picture, x, foot in sorted(things, key=lambda t: -t[0]):
        if picture.width == 24:
            put(shadow, x, y, 3)
        put(picture, x, y, foot)
    return image.convert("RGB")


def views(room, full):
    """Cuts of the size of the screen: the middle, the four edges, the four corners. The camera stops 9 and 7 metres past the floor."""
    low_x, high_x = room.LEFT - 144, room.RIGHT + 144 - 640
    low_y, high_y = room.TOP - 112, room.BOTTOM + 112 - 360
    xs, ys = (low_x, room.X - 320, high_x), (low_y, room.Y - 180, high_y)
    return {f"{'nms'[j]}{'wme'[i]}": full.crop((x, y, x + 640, y + 360)) for j, y in enumerate(ys) for i, x in enumerate(xs)}


def main():
    out, art = Path(sys.argv[1]), Path(sys.argv[2])
    out.mkdir(parents=True, exist_ok=True)
    pieces = all_props()
    for name, picture in pieces.items():
        picture.save(out / f"{name}.png")
    lines, fulls = [], []
    for name, room in ROOMS.items():
        picture = room.picture()
        picture.save(out / f"{name}.png")
        for kind, x, y, *colour in room.lights():
            lines.append(" ".join([name, kind, f"{x:g}", f"{y:g}", *colour]))
        light = brightness(picture)[room.TOP:room.BOTTOM, room.LEFT:room.RIGHT]
        low, median, high = np.percentile(light, (5, 50, 95))
        print(f"{name}: {picture.width}x{picture.height}, origin at pixel {room.X},{room.Y}, floor median {median:.1f}, 5-95% {low:.0f}-{high:.0f}, spread {light.std():.1f}")
        full = furnished(name, room, art, pieces, name == "Chapel")
        fulls.append(full)
        if len(sys.argv) > 3:
            look = Path(sys.argv[3])
            full.save(look / f"full_{name}.png")
            for key, view in views(room, full).items():
                view.save(look / f"view_{name}_{key}.png")
    (out / "lights.txt").write_text("\n".join(lines) + "\n", encoding="utf8", newline="\n")
    overview(out, art, pieces, fulls)


def overview(out, art, pieces, fulls):
    """All rooms with their things in place, and every sprite below at twice its size."""
    gap = 12
    courtyard = Image.open(art / "Courtyard.png").convert("RGBA")
    gate = courtyard.crop((96, 280, 416, 552))
    gates = []
    for kind in ("DoorSideClosed", "DoorSideOpen"):
        one = gate.copy()
        door_picture = pieces[kind]
        one.paste(door_picture, (224 - 96 - door_picture.width // 2, 416 - 280 - door_picture.height // 2), door_picture)
        gates.append(one.convert("RGB"))
    names = [n for n in pieces if not n.startswith("DoorSide")]
    wide = sum(f.width for f in fulls) + gap * 4
    row = max(f.height for f in fulls)
    sheet = Image.new("RGB", (wide, row + gap * 3 + 272), FLAG_DARK)
    x = gap
    for full in fulls:
        sheet.paste(full, (x, gap))
        x += full.width + gap
    x, y = gap, row + gap * 2
    for one in gates:
        sheet.paste(one, (x, y))
        x += one.width + gap
    for name in names:
        big = pieces[name].resize((pieces[name].width * 2, pieces[name].height * 2), Image.NEAREST)
        sheet.paste(big, (x, y + 272 - big.height), big)
        x += big.width + gap
    sheet.save(out / "_overview.png")


if __name__ == "__main__":
    main()
