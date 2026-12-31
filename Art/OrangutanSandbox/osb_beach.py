"""The beach chair: a wooden folding lounger with a striped cloth, for one orangutan lying down.

    blender -b --factory-startup --python build_batch.py -- beach

The feet of whoever lies in it point to -Y. The pivot is on the ground under the crease between seat and back, so the numbers in
Config/LoungePoseConfig.asset (height of the seat, angle of the back) are the ones below.
"""
import math
import os

import bpy
import osb_core
from osb_core import PALETTE, ROOT, V, B, collection, export

MODELS = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Art", "Models", "Beach")
PALETTE.update({"beach_wood": ("C98A4B", .7), "beach_teal": ("1F8A8C", .85), "beach_cream": ("FFF3DC", .85), "beach_bolt": ("F2B233", .4)})

SEAT = .27                              # height of the cloth at the crease, m
BACK = math.radians(46)                 # of the back above level
LONG, FRONT, REAR = .82, .74, -.54      # back from the crease to its top bar; seat rail ahead of and behind the crease
HALF = .255                             # half the width of the cloth
RAIL = .288                             # middle of the side rails
SAG = .022
STRIPES = 7


def at(z, y, x=0.0):
    """From the side view, z towards the feet and y up, to Blender."""
    return V((x, -z, y))


def on_back(s, off=0.0):
    """s metres up the back from the crease, off metres in front of the cloth."""
    return -s * math.cos(BACK) + off * math.sin(BACK), SEAT + s * math.sin(BACK) + off * math.cos(BACK)


def beam(b, p, q, x, wide, high, m="beach_wood", bev=.014, over=0.0):
    """A bar between two points of the side view, over metres longer at both ends."""
    (z0, y0), (z1, y1) = p, q
    long = math.hypot(z1 - z0, y1 - y0) + 2 * over
    b.box(at((z0 + z1) / 2, (y0 + y1) / 2, x), (wide, long, high), m, bev=bev, rx=math.atan2(y1 - y0, -(z1 - z0)))


def bolt(b, z, y, side, x):
    b.cyl(at(z, y, side * x), at(z, y, side * (x + .012)), .019, .015, "beach_bolt", 10)


def cloth(b):
    """One piece from the top bar over the crease to the front bar. It hangs through a little in the middle."""
    line = []
    for i in range(13):
        s = LONG * (1 - i / 12)
        line.append((*on_back(s), 4 * (s / LONG) * (1 - s / LONG)))
    for i in range(1, 11):
        z = (FRONT - .03) * i / 10
        line.append((z, SEAT, 4 * (i / 10) * (1 - i / 10)))
    # the crease is round, and pulled down by whoever sits in it
    for _ in range(2):
        line = [line[0]] + [tuple((a + 2 * c + d) / 4 for a, c, d in zip(line[i - 1], line[i], line[i + 1])) for i in range(1, len(line) - 1)] + [line[-1]]
    columns = STRIPES * 2
    rows = []
    for i, (z, y, hang) in enumerate(line):
        p, q = line[max(i - 1, 0)], line[min(i + 1, len(line) - 1)]
        d = V((q[0] - p[0], q[1] - p[1])).normalized()
        n = V((-d.y, d.x))              # away from the cloth, to whoever lies on it
        n = n if n.y > 0 else -n
        row = []
        for j in range(columns + 1):
            u = 2 * j / columns - 1
            low = SAG * (.35 + .65 * min(hang * 1.6, 1)) * (1 - u * u)
            row.append((z - n.x * low, y - n.y * low, u * HALF, n))
        rows.append(row)
    for k in range(STRIPES):
        m = "beach_cream" if k % 2 else "beach_teal"
        vs, fs = [], []
        for thick in (0, .011):
            for row in rows:
                for j in range(3):
                    z, y, x, n = row[k * 2 + j]
                    vs.append(at(z - n.x * thick, y - n.y * thick, x))
        c = 3 * len(rows)
        for i in range(len(rows) - 1):
            for j in range(2):
                a = i * 3 + j
                fs += [[a, a + 1, a + 4, a + 3], [c + a, c + a + 3, c + a + 4, c + a + 1]]
            for j in (0, 2):
                a = i * 3 + j
                fs.append([a, a + 3, c + a + 3, c + a])
        for i in (0, len(rows) - 1):
            a = i * 3
            fs += [[a, a + 1, c + a + 1, c + a], [a + 1, a + 2, c + a + 2, c + a + 1]]
        b.add(vs, fs, m, True)
        # sewn round both bars
        x0, x1 = (2 * k / STRIPES - 1) * HALF, (2 * (k + 1) / STRIPES - 1) * HALF
        for z, y in (on_back(LONG, -.018), (FRONT - .03, SEAT - .02)):
            b.cyl(at(z, y, x0), at(z, y, x1), .030, .030, m, 14)


def chair():
    b = B(1)
    rail = SEAT - .02
    for side in (-1, 1):
        x = side * RAIL
        beam(b, (REAR, rail), (FRONT, rail), x, .05, .062)                                        # side of the seat
        beam(b, on_back(-.02, -.02), on_back(LONG + .05, -.02), x, .048, .058)                    # side of the back
        for z, tilt in ((FRONT - .15, .05), (REAR + .10, -.05)):                                  # legs
            beam(b, (z + tilt, .0), (z, rail), side * (RAIL - .048), .046, .062)
            bolt(b, z, rail, side, RAIL + .024)
        beam(b, on_back(.52, -.03), (REAR + .05, rail + .035), side * (RAIL - .046), .036, .044)  # holds the back up
        for i in range(3):                                                                        # the notches for it
            b.box(at(REAR + .035 + i * .075, rail + .043, x), (.05, .032, .034), "beach_wood", bev=.008)
        bolt(b, *on_back(.52, -.02), side, RAIL + .023)
        bolt(b, *on_back(0, -.02), side, RAIL + .023)
        arm = side * (RAIL + .058)                                                                # arm rest
        for z in (-.02, .30):
            beam(b, (z, rail - .02), (z, SEAT + .115), side * (RAIL + .043), .038, .05)
        b.box(at(.15, SEAT + .13, arm), (.10, .54, .034), "beach_wood", bev=.014)
    for z, y in ((FRONT - .12, .10), (REAR + .07, .10)):                                          # between the legs
        b.cyl(at(z, y, -RAIL + .03), at(z, y, RAIL - .03), .018, .018, "beach_wood", 10)
    for z, y in (on_back(LONG, -.018), (FRONT - .03, SEAT - .02)):                                # the bars the cloth hangs on
        b.cyl(at(z, y, -RAIL), at(z, y, RAIL), .022, .022, "beach_wood", 10)
    cloth(b)
    return b


def build():
    c = collection("BeachChair")
    ob = chair().make("BeachChair", c)
    print("[note] BeachChair: %d triangles, size %s" % (sum(len(p.vertices) - 2 for p in ob.data.polygons), [round(x, 3) for x in ob.dimensions]))
    old, osb_core.MODELS = osb_core.MODELS, MODELS
    os.makedirs(MODELS, exist_ok=True)
    export(c, "BeachChair.fbx", True)
    osb_core.MODELS = old
