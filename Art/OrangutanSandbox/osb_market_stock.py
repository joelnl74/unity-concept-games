"""What stands in the supermarket: racks and their goods, produce, checkout, coolers, lamps, and the loose things that can be thrown
and pushed. See osb_market.py.

A rack is 2.35 high and 1.10 deep. Its top is a stone slab without anything on it, because that is where the orangutan runs.
"""
import math
import random

from mathutils import Matrix
from osb_core import UP, V
from osb_market import M, WOOD, bolt, piece, post
from osb_market_hall import apple, plate

RACK_H, RACK_D = 2.35, 1.10
LEVELS = ((.20, .44), (.70, .42), (1.18, .40), (1.64, .38))                    # top of a board, and the room above it


# ---------------------------------------------------------------- packaging
KINDS = [("box", "yellow"), ("can", "band"), ("bag", "cream"), ("box", "green"), ("can", "blue"), ("carton", "milk"), ("box", "red"), ("bottle", "wine"), ("jar", "jar"), ("pack", "blue"),
         ("box", "amber"), ("bag", "coral"), ("can", "red"), ("box", "yellow"), ("bottle", "green_dark"), ("pack", "yellow"), ("jar", "aqua"), ("bag", "green"), ("box", "blue"), ("carton", "aqua")]
WIDTH = {"box": (.17, .20, .23), "can": (.145, .155), "jar": (.14, .15), "bag": (.23, .26), "bottle": (.105, .115), "carton": (.135, .15), "pack": (.29, .34)}
DEPTH = {"box": .30, "bag": .20, "pack": .30}                                 # the others are as deep as wide


def label(b, x, y, z, w, h):
    b.quad([(x - w / 2, y, z - h / 2), (x + w / 2, y, z - h / 2), (x + w / 2, y, z + h / 2), (x - w / 2, y, z + h / 2)], (0, -1, 0), "@label")


def bag(b, col, x, y, z, w, h, d, near):
    """Paper or foil bag: round below, pinched shut above."""
    n = 8 if near else 6
    rows = ((0, .44, .40), (.14, .50, .50), (.58, .49, .46), (.86, .45, .20), (1, .47, .05)) if near else ((0, .48, .46), (.60, .49, .46), (1, .46, .05))
    vs = []
    for q, a, e in rows:
        for j in range(n):
            t = 2 * math.pi * (j + .5) / n
            c, s = math.cos(t), math.sin(t)
            vs.append(V((x + math.copysign(abs(c) ** .6, c) * a * w, y + d / 2 + math.copysign(abs(s) ** .6, s) * e * d, z + q * h)))
    b.add(vs, [[i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j] for i in range(len(rows) - 1) for j in range(n)], "@" + col, True)
    label(b, x, y - .004, z + h * .36, w * .52, h * .30)


def unit(b, kind, col, x, y, z, w, h, d, near):
    """One packet, tin, jar, bag, bottle, drink carton or flat pack with its front at y, facing -Y."""
    if kind in ("box", "pack"):
        if near:
            b.rbox((x, y + d / 2, z + h / 2), (w - .008, d, h), "@" + col, .012, hide=(1, 1))
        else:
            b.slab((x, y + d / 2, z + h / 2), (w - .008, d, h), "@" + col, "FTLR")
        label(b, x, y - (.002 if near else .004), z + h * (.46 if kind == "box" else .5), w * (.52 if kind == "box" else .62), h * (.40 if kind == "box" else .46))
    elif kind == "bag":
        bag(b, col, x, y, z, w, h, d, near)
    elif kind == "carton":
        k, e, m = h * .76, w / 2 - .004, "@" + col
        b.slab((x, y + d / 2, z + k / 2), (w - .008, d, k), m, "FLR")
        c = y + d / 2
        b.quad([(x - e, y, z + k), (x + e, y, z + k), (x + e, c, z + h * .94), (x - e, c, z + h * .94)], (0, -1, 1), "@label")
        b.quad([(x + e, y + d, z + k), (x - e, y + d, z + k), (x - e, c, z + h * .94), (x + e, c, z + h * .94)], (0, 1, 1), "@label")
        b.slab((x, c, z + h * .96), (w - .008, .012, h * .08), "@label", "FK")
        for s in (-1, 1):
            b.quad([(x + s * e, y, z + k), (x + s * e, y + d, z + k), (x + s * e, c, z + h * .94)], (s, 0, 0), m)
        b.quad([(x - e, y - .003, z + k * .16), (x + e, y - .003, z + k * .16), (x + e, y - .003, z + k * .46), (x - e, y - .003, z + k * .46)], (0, -1, 0), "@blue" if col == "milk" else "@label")
    else:
        r, n, m = w / 2 - .004, 10 if near else 5, "@can" if kind == "can" else "@" + col
        if kind == "bottle":
            rows = [(r, 0, m), (r, h * .20, "@label"), (r, h * .52, m), (r * .92, h * .62, m), (r * .36, h * .78, m), (r * .36, h * .92, "@" + ("shade" if near else col)), (r * .38, h, "@shade"), (0, h, "@shade")]
            rows = rows if near else [rows[i] for i in (0, 1, 2, 4, 6)]
        else:
            lid = "@tin" if kind == "can" else "@wire_dark"
            rows = [(r, 0, m), (r, h * .24, "@" + col if kind == "can" else "@label"), (r, h * .76, m), (r, h * .90, lid), (r * .97, h, lid), (0, h - .004, lid)]
            rows = rows if near else [rows[i] for i in (0, 1, 2, 4, 5)]
        b.lathe(rows, n, Matrix.Translation((x, y + r, z)))


def row(b, r, x0, x1, y, z, room, near, start):
    """Fills one board from end to end and up to its front edge: small groups of the same thing, put down by hand. Low things stand
    on each other, now and then somebody has taken the upper one or pushed one back."""
    x, k = x0, start
    while x < x1 - .10:
        kind, col = KINDS[k % len(KINDS)]
        k += r.choice((1, 2, 3))
        w = r.choice(WIDTH[kind])
        low = kind in ("can", "jar", "pack")
        h = (room - .055) / 2 * r.uniform(.90, 1) if low else (room - .04) * (r.uniform(.84, .97) if kind != "carton" else .80)
        for i in range(r.choice({"box": (2, 3, 3, 4), "pack": (1, 1, 2), "bag": (2, 2, 3), "carton": (3, 4)}.get(kind, (2, 3, 4)))):
            if x + w > x1 + .012:
                if x1 - x < .10:
                    return
                break
            d = DEPTH.get(kind, w)
            back = r.choice((0, 0, .004, .010, .018, .05))
            for j in range(2 if low and r.random() > .16 else 1):
                o = M(1)
                unit(o, kind, col, 0, -d / 2, 0, w, h, d, near)
                b.merge(o, Matrix.Translation((x + w / 2 + r.uniform(-.004, .004), y + back + d / 2 + j * r.uniform(-.004, .012), z + j * h)) @ Matrix.Rotation(r.uniform(-.07, .07), 4, 'Z'))
            x += w + r.choice((0, 0, .004, .010))
        x += r.choice((0, .006, .012, .035))


def face(b, seed, L, near, y=-RACK_D / 2 + .022, half=None, levels=LEVELS):
    r = random.Random(seed)
    for i, (z, room) in enumerate(levels):
        row(b, r, -L / 2 + .05, L / 2 - .05, y, z, room, near, seed * 5 + i * 7)


# ---------------------------------------------------------------- racks
def boards(b, L, d, y0=0.0, front=True, rail=.075):
    """Shelf boards with a steel lip on both long sides."""
    for z, _ in LEVELS:
        b.rbox((0, y0, z - .025), (L, d - .05, .05), "@cream", .010)
        for s in (-1, 1):
            b.rbox((0, y0 + s * (d / 2 - .02), z - .045), (L, .045, rail), "@teal", .012)


@piece("MarketShelf")
def shelf(c):
    """Two metres of rack, goods on both sides. Modules stand end to end."""
    for far in (False, True):
        b = M(50)
        L, d = 2.0, RACK_D
        if far:
            for z, _ in LEVELS:
                b.slab((0, 0, z - .035), (L, d, .075), "@teal", "FKT")
            b.slab((0, 0, RACK_H - .06), (L, d + .06, .12), "@stone", "FKTB")
            b.slab((0, 0, 2.15), (L, d, .16), "@teal", "FKB")
            b.slab((0, 0, 1.2), (L, .08, 2.2), "@teal_dark", "FK")
            for x in (-L / 2 + .045, L / 2 - .045):
                b.slab((x, 0, 1.1), (.09, d, 2.2), "@teal", "FKLR")
        else:
            boards(b, L, d)
            b.slab((0, 0, 1.12), (L, .06, 2.0), "@teal_dark", "FK")
            b.rbox((0, 0, .08), (L, d - .10, .14), "@teal_dark", .015)
            for s in (-1, 1):
                b.rbox((0, s * (d / 2 - .03), 2.145), (L, .07, .17), "@teal", .014)
                for x in (-L / 2 + .045, L / 2 - .045):
                    b.rbox((x, s * (d / 2 - .035), 1.09), (.09, .09, 2.18), "@teal", .012)
            for x in (-L / 2 + .045, L / 2 - .045):
                b.slab((x, 0, 1.1), (.03, d - .14, 2.1), "@teal:.85", "LR")
            b.rbox((0, 0, RACK_H - .06), (L - .004, d + .06, .12), "@stone", .03)
        b.make("MarketShelf" + "_Far" * far, c)


@piece("MarketGoods")
def goods(c):
    """What fills one side of a MarketShelf, front towards -Y: groceries A to D and cartons for the stock room."""
    for k, name in enumerate("ABCD"):
        for far in (False, True):
            b = M(60 + k)
            face(b, 3 + k, 2.0 - .10, not far)
            b.make("MarketGoods_" + name + "_Far" * far, c)
    for far in (False, True):
        b, r = M(66), random.Random(9)
        for z, room in LEVELS:
            x = -.88
            while x < .60:
                w, h = r.uniform(.34, .52), r.uniform(.26, room - .06)
                w = min(w, .88 - x)
                carton(b, (x + w / 2, -RACK_D / 2 + .30, z), (w - .03, .46, h), not far)
                x += w + r.uniform(0, .05)
        b.make("MarketGoods_Stock" + "_Far" * far, c)


def carton(b, at, size, near=True, rz=0, m="@card"):
    x, y, z = at
    w, d, h = size
    if not near:
        b.slab((x, y, z + h / 2), size, m, "FKTLR", rz)
        return
    b.rbox((x, y, z + h / 2), size, m, .012, rz)
    R = Matrix.Rotation(rz, 3, 'Z')
    b.slab(V((x, y, z + h + .001)), (.055, d - .02, .004), "@tape", "T", rz)
    for s in (-1, 1):
        b.slab(V((x, y, z + h - .05)) + R @ V((0, s * (d / 2 + .001), 0)), (.055, .004, .10), "@tape", "FK", rz)
    b.slab(V((x, y, z + h * .45)) + R @ V((w * .22, -d / 2 - .001, 0)), (w * .28, .004, h * .30), "@label", "F", rz)


@piece("MarketEndcap")
def endcap(c):
    """The reinforced end of a row of racks: heavy posts, bolts and a thick slab. Goods on the front and on both sides."""
    W, d = 1.36, .80
    for far in (False, True):
        b = M(70)
        for z, _ in LEVELS:
            b.rbox((0, 0, z - .025), (W - .16, d - .12, .05), "@cream", .010) if not far else b.slab((0, 0, z - .025), (W, d, .06), "@teal", "FLRT")
            if not far:
                for s in (-1, 1):
                    b.rbox((s * (W / 2 - .06), 0, z - .055), (.07, d - .26, .115), "@teal", .016)
                    b.rbox((0, s * (d / 2 - .06), z - .055), (W - .26, .07, .115), "@teal", .016)
        b.slab((0, .04, 1.12), (W - .5, d - .56, 2.0), "@teal_dark", "FKLR")
        for s in (-1, 1):
            if far:
                for t in (-1, 1):
                    b.slab((s * (W / 2 - .085), t * (d / 2 - .085), 1.12), (.17, .17, 2.24), "@teal", "FKLR")
                continue
            for t in (-1, 1):
                post(b, s * (W / 2 - .085), t * (d / 2 - .085), 2.25, .17, .27, ((s, 0, 0), (0, t, 0)) if t < 0 else ((s, 0, 0),))
            b.rbox((s * (W / 2 - .07), 0, 2.13), (.10, d - .3, .17), "@teal", .018)
            b.rbox((0, s * (d / 2 - .07), 2.13), (W - .3, .10, .17), "@teal", .018)
        if far:
            b.slab((0, 0, 2.14), (W, d, .18), "@teal", "FKLR")
            b.slab((0, 0, RACK_H - .07), (W + .02, d + .02, .14), "@stone", "FKLRTB")
        else:
            b.rbox((0, 0, RACK_H - .07), (W + .03, d + .03, .14), "@stone", .035)
        b.make("MarketEndcap" + "_Far" * far, c)
    for k, name in enumerate("AB"):
        for far in (False, True):
            b = M(72 + k)
            r = random.Random(21 + k)
            for i, (z, room) in enumerate(LEVELS):
                for turn, L, off in ((0, W - .36, d / 2 - .085), (-1, d - .36, W / 2 - .085), (1, d - .36, W / 2 - .085)):
                    o = M(1)
                    row(o, r, -L / 2, L / 2, -off - .022, z, room, not far, k * 6 + i * 5 + turn + 1)
                    b.merge(o, Matrix.Rotation(turn * math.pi / 2, 4, 'Z'))
            b.make("MarketEndcap_Goods" + name + "_Far" * far, c)


# ---------------------------------------------------------------- crossbar
BAR_Z, BAR_L = 3.75, 3.60


@piece("MarketCrossbar")
def crossbar(c):
    """The bar over the aisle, on one heavy post. It sticks out towards -Y; the apple hangs next to the post, the rest is free."""
    b, m = M(80), "@teal"
    z = BAR_Z
    b.rbox((0, 0, .06), (.62, .62, .12), "@teal_dark", .025)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.dome((sx * .23, sy * .23, .12), (0, 0, 1), .04, .03, "@bolt")
    b.rbox((0, 0, 2.02), (.27, .27, 3.94), m, .025)
    b.rbox((0, 0, z), (.43, .40, .52), m, .035)
    b.rbox((0, 0, z + .32), (.30, .30, .14), m, .03)
    for s in (-1, 1):
        for y in (-.125, .125):
            for h in (-.17, .17):
                bolt(b, (s * .215, y, z + h), (s, 0, 0), .044)
    b.tube([(0, -.10, z), (0, -BAR_L + .03, z), (0, -BAR_L, z)], [.078, .078, .055], m, 14)
    b.rbox((0, -.50, z - .52), (.11, 1.16, .13), m, .02, 0, -math.radians(47))
    b.rbox((0, -.16, z - .92), (.15, .06, .42), m, .015)
    # the sign
    y = -.92
    b.lathe([(.096, -.055, "@iron"), (.104, -.045, "@iron"), (.104, .045, "@iron"), (.096, .055, "@iron")], 14, Matrix.Translation((0, y, z)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    b.rbox((0, y, z - .17), (.055, .08, .20), "@iron", .012)
    b.rbox((0, y, z - .27), (.10, .16, .06), "@iron", .012)
    b.rbox((0, y, z - .66), (.10, .76, .76), m, .05)
    b.rbox((0, y, z - .66), (.125, .60, .60), WOOD, .012)
    apple(b, (0, y, z - .69), .20, .19, True, 'x')
    b.make("MarketCrossbar", c)


# ---------------------------------------------------------------- fruit and vegetables
def heap(b, x0, x1, y0, y1, r, m, height, near=True, jitter=.18, tones=(.92, 1.06), second=None):
    """Round fruit in rows like the cells of a honeycomb, on the surface height(x, y)."""
    dy = r * 1.72
    rows = max(1, int((y1 - y0 - 2 * r) / dy) + 1)
    y0 += (y1 - y0 - 2 * r - (rows - 1) * dy) / 2
    for i in range(rows):
        n = int((x1 - x0) / (2 * r) - (.5 if i % 2 else 0))
        for j in range(n):
            x = x0 + r * (1 + (i % 2)) + 2 * r * j + ((x1 - x0) - 2 * r * n - (r if i % 2 else 0)) / 2
            y = y0 + r + i * dy
            x, y = x + b.r.uniform(-1, 1) * jitter * r * .4, y + b.r.uniform(-1, 1) * jitter * r * .4
            c = second if second and b.r.random() < .3 else m
            z = height(x, y) + r * .55 + b.r.uniform(0, jitter) * r
            b.fruit((x, y, z), r * 1.02, "@%s:%.2f" % (c, b.r.uniform(*tones)), 8 if near else 5, turn=b.r.random())
            if near and m.startswith(("apple", "lime")):
                b.cyl((x, y, z + r * .86), (x + .008, y, z + r * 1.20), .006, .005, "@stalk", 4)


def bed(b, x0, x1, y0, y1, height, m):
    """What a heap lies on, in the colour of the fruit, so that it looks filled to the bottom."""
    for i in range(4):
        for j in range(4):
            xs, ys = [x0 + (x1 - x0) * (i + q) / 4 for q in (0, 1)], [y0 + (y1 - y0) * (j + q) / 4 for q in (0, 1)]
            b.quad([(x, y, height(x, y) + .012) for x, y in ((xs[0], ys[0]), (xs[1], ys[0]), (xs[1], ys[1]), (xs[0], ys[1]))], UP, "@%s:.66" % m)


def tray(b, W, y0, y1, z0, z1, deep=.16):
    """Sloping wooden tray with a rim, higher at the back."""
    t = math.atan2(z1 - z0, y1 - y0)
    L = math.hypot(y1 - y0, z1 - z0)
    m = V((0, (y0 + y1) / 2, (z0 + z1) / 2))
    n = V((0, -math.sin(t), math.cos(t)))
    b.quad([(-W / 2, y0, z0), (W / 2, y0, z0), (W / 2, y1, z1), (-W / 2, y1, z1)], n, "@card_dark:.7")
    for s in (-1, 1):
        b.rbox(m + V((s * (W / 2 - .025), 0, 0)) + n * deep * .2, (.05, L + .02, deep), WOOD, .014, 0, t)
    for y, z in ((y0, z0), (y1, z1)):
        b.rbox(V((0, y, z)) + n * deep * .2, (W, .05, deep), WOOD, .014, 0, t)


@piece("MarketFruitBin")
def fruit_bin(c):
    """Two steps of sloping trays on a panelled base, as wide as deep. A: apples and oranges, B: limes and lemons, C: all sorts."""
    W, D = 1.80, 1.60
    for far in (False, True):
        b = M(90)
        y0, ym, y1 = -D / 2, -.02, D / 2
        for (a, e), (za, ze) in (((y0, ym), (.62, .86)), ((ym, y1), (.98, 1.26))):
            tray(b, W, a + .04, e - .04, za, ze)
        side = [(y0 + .05, .10), (y1 - .05, .10), (y1 - .05, 1.22), (ym, .95), (ym, .84), (y0 + .05, .60)]
        for s in (-1, 1):
            b.quad([(s * (W / 2 - .06), y, z) for y, z in side], (s, 0, 0), WOOD)
        for x in (-W / 4, W / 4):
            b.rbox((x, y0 + .06, .34), (W / 2 - .10, .05, .48), WOOD, .014, hide=(1, 1))
        b.slab((0, y1 - .06, .64), (W - .1, .02, 1.1), "@teal_dark", "K")
        b.slab((0, ym - .03, .93), (W - .12, .02, .16), WOOD, "F")
        for x in (-W / 2 + .045, 0, W / 2 - .045):
            b.rbox((x, y0 + .05, .31), (.09, .10, .62), "@teal", .014)
        for s in (-1, 1):
            b.rbox((s * (W / 2 - .045), y1 - .05, .62), (.09, .10, 1.24), "@teal", .014)
            b.rbox((s * (W / 2 - .05), 0, .10), (.09, D - .1, .11), "@teal", .014)
            b.rbox((s * (W / 2 - .05), ym, .48), (.085, .09, .90), "@teal", .014)
        b.rbox((0, y0 + .05, .10), (W - .05, .10, .11), "@teal", .014)
        b.rbox((0, y0 + .055, .575), (W - .05, .10, .08), "@teal", .014)
        b.make("MarketFruitBin", c) if not far else None
    for name, kinds in (("A", ("apple", "orange", "orange", "lime")), ("B", ("lime", "lime", "lemon", "apple")), ("C", ("orange", "plum", "apple", "lemon"))):
        for far in (False, True):
            b = M(91 + ord(name))
            for i, k in enumerate(kinds):
                x0 = -W / 2 + .07 + (W / 2 - .06) * (i % 2)
                a, e, za, ze = ((y0, ym, .62, .86), (ym, y1, .98, 1.26))[i // 2]
                q = (ze - za) / (e - a - .08)
                box = (x0, x0 + W / 2 - .08, a + .05, e - .05)
                hill = lambda x, y: .15 * max(0, 1 - ((x - (box[0] + box[1]) / 2) / (box[1] - box[0]) * 1.9) ** 2) * max(0, 1 - ((y - (box[2] + box[3]) / 2) / (box[3] - box[2]) * 1.9) ** 2) ** .7
                full = lambda x, y: za + (y - a - .04) * q + hill(x, y)
                heap(b, *box, .070 if k in ("plum", "lemon") else .078, k, full, not far)
                bed(b, *box, full, k)
            b.slab((0, (y0 + ym) / 2 + .02, .78), (.03, ym - y0 - .1, .22), WOOD, "FTLR")
            b.slab((0, (y1 + ym) / 2 + .02, 1.16), (.03, y1 - ym - .1, .26), WOOD, "FTLR")
            b.make("MarketFruitBin_Fruit" + name + "_Far" * far, c)


def bananas(b, at, rz, s=1.0, n=6):
    """A hand of bananas, lying with the tips up."""
    o = M(3)
    for i in range(n):
        a = (i - (n - 1) / 2) * .17
        pts, rs = [], []
        for j in range(6):
            t = j / 5
            q = -.9 + 1.9 * t
            pts.append(V((math.sin(a) * (.10 + .42 * t) + a * .02, -.02 - .40 * t * math.cos(a * .6), .055 + .15 * (1 - math.cos(q)) + (.02 if i % 2 else 0))))
            rs.append((.016, .034, .042, .042, .034, .013)[j])
        o.tube(pts, rs, "@banana:%.2f" % (1.0 if i % 2 else .93), 6, (False, True), .92)
        o.cyl(pts[-1], pts[-1] + (pts[-1] - pts[-2]).normalized() * .02, .012, .009, "@banana_tip", 5)
    o.cyl((0, -.01, .07), (0, .06, .12), .035, .028, "@banana_tip", 6)
    b.merge(o, Matrix.Translation(V(at)) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Scale(s, 4))


def lettuce(b, at, r, near=True):
    c = V(at)
    b.ball(c + UP * r * .45, (r * .72, r * .72, r * .62), "@lettuce_dark", 7, 4)
    n = 9 if near else 5
    for k, (cnt, th, lift) in enumerate(((n, 74, .95), (max(4, n - 3), 38, 1.02))):
        for i in range(cnt):
            a = 2 * math.pi * (i + .5 * k) / cnt + b.r.uniform(-.15, .15)
            t = math.radians(th)
            d = V((math.cos(a) * math.sin(t), math.sin(a) * math.sin(t), math.cos(t)))
            p, q = c + UP * r * .30 + d * r * .28, c + UP * r * .42 + d * r * lift
            b.broad(p, q, (UP + d * .6).normalized(), r * .92, "@" + ("lettuce", "leaf_lime")[(i + k) % 2], "@lettuce_dark", (d + UP).normalized(), .20, .22)


def pineapple(b, at, s=1.0, lean=0):
    o = M(5)
    o.lathe([(0, 0, "@pine:.8"), (.075, .01, "@pine:.85"), (.105, .08, "@pine"), (.110, .16, "@pine:1.05"), (.092, .24, "@pine"), (.050, .29, "@pine:.9"), (0, .30, "@pine")], 10, None, 95)
    for k, (cnt, t, L) in enumerate(((7, 62, .16), (6, 38, .20), (4, 12, .22))):
        for i in range(cnt):
            a = 2 * math.pi * (i + .5 * (k % 2)) / cnt
            t2 = math.radians(t)
            d = V((math.cos(a) * math.sin(t2), math.sin(a) * math.sin(t2), math.cos(t2)))
            o.tuft((d.x * .02, d.y * .02, .27), d, (UP * .6 - V((d.x, d.y, 0)) * .8), L, .055, .02, "@" + ("leaf_b", "leaf_a", "leaf_lime")[k])
    b.merge(o, Matrix.Translation(V(at)) @ Matrix.Rotation(lean, 4, 'Y') @ Matrix.Scale(s, 4))


@piece("MarketProduceTable")
def produce_table(c):
    """One part of the island in the middle, open on all sides. Low enough to jump over. A, B and C are what can lie on it."""
    W, D, H = 1.80, 1.40, .68
    b = M(100)
    b.rbox((0, 0, .07), (W - .10, D - .10, .12), "@teal_dark", .015)
    for s in (-1, 1):
        for x in (-W / 4, W / 4):
            b.rbox((x, s * (D / 2 - .05), .36), (W / 2 - .10, .06, .46), WOOD, .014)
        for x in (-W / 2 + .045, 0, W / 2 - .045):
            b.rbox((x, s * (D / 2 - .045), .33), (.09, .09, .64), "@teal", .014)
        b.rbox((s * (W / 2 - .05), 0, .36), (.06, D - .18, .46), WOOD, .014)
        b.rbox((0, s * (D / 2 - .045), .61), (W, .10, .08), "@teal", .014)
        b.rbox((0, s * (D / 2 - .045), .12), (W, .10, .09), "@teal", .014)
        b.rbox((0, s * (D / 2 - .035), H + .01), (W, .10, .11), WOOD, .018)
        b.rbox((s * (W / 2 - .035), 0, H + .01), (.09, D - .16, .11), WOOD, .018)
        b.rbox((s * (W / 2 - .045), 0, .61), (.10, D - .18, .08), "@teal", .014)
    b.quad([(-W / 2 + .06, -D / 2 + .06, H - .04), (W / 2 - .06, -D / 2 + .06, H - .04), (W / 2 - .06, D / 2 - .06, H - .04), (-W / 2 + .06, D / 2 - .06, H - .04)], UP, "@card_dark:.7")
    b.make("MarketProduceTable", c)
    mound = lambda x, y: H - .05 + .33 * (1 - (abs(y) / (D / 2 - .05)) ** 1.7) * (1 - (abs(x) / (W / 2 - .05)) ** 5)
    for name in "ABC":
        for far in (False, True):
            b = M(101 + ord(name))
            X, Y = W / 2 - .08, D / 2 - .08
            us, vs = [X * k for k in (-1, -.8, -.55, .55, .8, 1)], [Y * k for k in (-1, -.6, -.2, .2, .6, 1)]
            for x0, x1 in zip(us, us[1:]):                                    # what the fruit lies on, a little lower than the fruit
                for y0, y1 in zip(vs, vs[1:]):
                    b.quad([(x, y, mound(x, y) - .012) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))], UP, "@card_dark:.7")
            if name == "A":
                for i in range(3):
                    for j in range(3):
                        lettuce(b, (-X + .17 + .26 * i, -Y + .22 + .42 * j, mound(0, -Y + .22 + .42 * j) - .02), .17, not far)
                for i in range(3):
                    for j in range(3):
                        bananas(b, (.10 + .30 * i, -Y + .46 + .40 * j, mound(0, -Y + .3 + .40 * j)), .1 * (j - 1) + .05 * i, .92, 6 if not far else 3)
            elif name == "B":
                heap(b, -X, -.02, -Y, Y, .062, "plum", mound, not far, second="wine")
                heap(b, .02, X, -Y, Y, .078, "lime", mound, not far)
            else:
                heap(b, -X, -.30, -Y, Y, .072, "lemon", mound, not far)
                heap(b, .34, X, -Y, Y, .078, "apple", mound, not far)
                for j in range(4):
                    for i in range(2):
                        pineapple(b, (-.13 + .28 * i, -Y + .16 + .29 * j, mound(0, -Y + .16 + .29 * j) - .02), .95, b.r.uniform(-.15, .15))
            b.make("MarketProduceTable_" + name + "_Far" * far, c)


@piece("MarketLowDisplay")
def low_display(c):
    """Offers on a pallet: a flat, solid block to vault over on the way to the racks."""
    W, D = 1.70, .80
    b = M(110)
    for y in (-.30, 0, .30):
        b.rbox((0, y, .05), (W, .12, .09), WOOD, .012)
    b.rbox((0, 0, .115), (W, D, .04), WOOD, .010)
    r = random.Random(4)
    for i in range(6):
        for j in range(2):
            x, y = -W / 2 + (W / 6) * (i + .5), -D / 4 + D / 2 * j
            col = ("yellow", "green", "red", "blue", "yellow", "coral")[i]
            b.rbox((x, y, .34), (W / 6 - .012, D / 2 - .012, .41), "@" + col, .014)
            for s, yy in ((-1, y - D / 4 + .004), (1, y + D / 4 - .004)):
                if s == (-1 if j == 0 else 1):
                    b.slab((x, yy, .36), (.15, .004, .17), "@label", "F" if s < 0 else "K")
        if i in (0, 5):
            for j in range(2):
                b.slab(((-1 if i == 0 else 1) * (W / 2 - .003), -D / 4 + D / 2 * j, .36), (.004, .18, .17), "@label", "L" if i == 0 else "R")
    b.rbox((0, 0, .60), (W + .06, D + .06, .10), "@stone", .028)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.rbox((sx * (W / 2), sy * (D / 2), .32), (.07, .07, .52), "@teal", .012)
    b.make("MarketLowDisplay", c)


# ---------------------------------------------------------------- cooler, checkout, lamp, plant
@piece("MarketFridge")
def fridge(c):
    """Cooler with three glass doors and light inside."""
    W, D, H = 2.0, .85, 2.35
    b, g = M(120), M(121)
    b.rbox((0, .035, .11), (W - .02, D - .09, .22), "@teal_dark", .02)
    b.rbox((0, 0, H - .14), (W, D, .28), "@teal", .03)
    for x in (-W / 2 + .04, W / 2 - .04):
        b.rbox((x, .02, H / 2), (.08, D - .04, H - .1), "@teal", .016)
    b.slab((0, D / 2 - .016, H / 2 - .07), (W - .06, .02, H - .36), "@teal_dark", "K")                       # the back, a little inside its frame
    b.quad([(-W / 2 + .08, D / 2 - .10, .22), (W / 2 - .08, D / 2 - .10, .22), (W / 2 - .08, D / 2 - .10, H - .28), (-W / 2 + .08, D / 2 - .10, H - .28)], (0, -1, 0), "market_cold_glow")
    b.quad([(-W / 2 + .1, -D / 2 - .003, H - .21), (W / 2 - .1, -D / 2 - .003, H - .21), (W / 2 - .1, -D / 2 - .003, H - .09), (-W / 2 + .1, -D / 2 - .003, H - .09)], (0, -1, 0), "market_cold_glow")
    r = random.Random(6)
    for k, z in enumerate((.24, .68, 1.10, 1.52)):
        b.slab((0, .04, z - .015), (W - .18, D - .30, .03), "@bolt", "FT")
        for i in range(17):
            x = -W / 2 + .15 + i * .1065
            col = (("milk", "milk", "aqua", "blue_light"), ("orange", "lemon", "red", "orange"), ("green", "aqua", "lime", "wine"), ("red", "coral", "milk", "blue"))[k][(i // 5) % 4]
            h = .29 if k % 2 == 0 else .25
            b.lathe([(.040, z, "@" + col), (.042, z + h * .58, "@" + col), (.018, z + h * .78, "@" + col), (.018, z + h * .92, "@label"), (.020, z + h, "@label"), (0, z + h, "@label")], 7, Matrix.Translation((x, -D / 2 + .22, 0)), 40)
            b.slab((x, -D / 2 + .176, z + h * .32), (.045, .004, h * .26), "@label", "F")
    for i in range(3):
        w = (W - .16) / 3
        x = -W / 2 + .08 + w * (i + .5)
        for s in (-1, 1):
            b.rbox((x + s * (w / 2 - .025), -D / 2 + .02, H / 2 - .03), (.045, .05, H - .52), "@iron", .010)
            b.rbox((x, -D / 2 + .02, H / 2 - .03 + s * (H / 2 - .285)), (w - .02, .05, .05), "@iron", .010)
        b.rbox((x + w / 2 - .085, -D / 2 - .03, 1.15), (.025, .035, .55), "@bolt", .010)
        for s in (-1, 1):                                                     # what holds the handle on the frame
            b.rbox((x + w / 2 - .068, -D / 2 - .012, 1.15 + s * .22), (.06, .03, .03), "@bolt", .006)
        g.quad([(x - w / 2 + .04, -D / 2 + .02, .25), (x + w / 2 - .04, -D / 2 + .02, .25), (x + w / 2 - .04, -D / 2 + .02, H - .30), (x - w / 2 + .04, -D / 2 + .02, H - .30)], (0, -1, 0), "glass")
    b.make("MarketFridge", c)
    g.make("MarketFridge_Glass", c)


@piece("MarketCheckout")
def checkout(c):
    """Counter with a belt. The customer walks along the front (-Y), the shopkeeper stands behind it. The place for the till, on the
    right half, is left empty: the shops bring their own."""
    L, D, H = 2.60, .85, .92
    b = M(130)
    b.rbox((0, .03, .06), (L - .12, D - .14, .12), "@teal_dark", .015)
    b.rbox((0, 0, H / 2 + .02), (L - .06, D - .06, H - .16), "@teal", .025)
    for i in range(4):
        x = -L / 2 + (L / 4) * (i + .5)
        b.rbox((x, -D / 2 + .02, H / 2 + .01), (L / 4 - .10, .05, H - .34), WOOD, .014)
    b.rbox((0, 0, H - .03), (L, D, .08), "@stone", .025)
    b.rbox((-.52, -.10, H + .012), (1.36, .46, .035), "@black", .012)
    for s in (-1, 1):
        b.rbox((-.52, -.10 + s * .25, H + .018), (1.44, .035, .05), "@bolt", .012)
    b.tube([(-1.21, -.32, H + .015), (-1.21, .12, H + .015)], .028, "@wire_dark", 8)
    for i, (k, col) in enumerate((("box", "yellow"), ("can", "red"), ("box", "green"))):
        unit(b, k, col, -.95 + i * .24, -.20, H + .03, .15, .26, .16, True)
    b.fruit((-.22, -.08, H + .07), .07, "@orange")
    b.rbox((L / 2 - .26, -D / 2 + .05, H + .115), (.26, .03, .23), "@teal", .012)
    # lamp with the apple of the shop
    x = -L / 2 + .16
    b.tube([(x, D / 2 - .12, H), (x, D / 2 - .12, 2.42)], .028, "@iron", 8)
    b.rbox((x, D / 2 - .12, 2.52), (.36, .16, .36), "@teal", .03)
    s = M(131)
    for q in (-1, 1):
        y = D / 2 - .12 + q * .082
        s.quad([(x - .13, y, 2.39), (x + .13, y, 2.39), (x + .13, y, 2.65), (x - .13, y, 2.65)], (0, q, 0), "market_lamp_glow")
    apple(b, (x, D / 2 - .12, 2.51), .085, .19)
    b.make("MarketCheckout", c)
    s.make("MarketCheckout_Lamp", c)


@piece("MarketTill")
def till(c):
    """The till for a checkout, like the ones in the shops of the street. Pivot at its foot, the display towards the customer (-Y)."""
    b = M(135)
    b.rbox((0, 0, .10), (.42, .36, .20), "@red", .04)
    b.rbox((0, -.186, .075), (.34, .02, .09), "@coral", .008)
    b.rbox((0, .08, .32), (.38, .10, .28), "@coral", .03)
    b.rbox((0, .025, .33), (.28, .02, .17), "@aqua", .006)
    for i in range(3):
        for j in range(2):
            b.rbox((-.09 + i * .09, -.10 + j * .075, .205), (.06, .05, .025), "@label", .006)
    b.make("MarketTill", c)


@piece("MarketLamp")
def lamp(c):
    """Pendant with an enamel shade. Pivot where it hangs from the beam; the bulb is 1.27 below."""
    b, i = M(140), "@iron"
    y, dk, g = "@shade", "@shade_dark", "market_lamp_glow"
    b.lathe([(.075, 0, i), (.075, -.03, i), (.03, -.05, i), (.014, -.06, i), (.014, -.92, i), (.05, -.93, i), (.065, -.95, i), (.065, -1.02, i), (.085, -1.03, i)][::-1], 10, None, 40)
    b.lathe([(.085, -1.02, i), (.10, -1.05, y), (.20, -1.085, y), (.31, -1.16, y), (.375, -1.26, y), (.385, -1.30, y), (.375, -1.31, y)][::-1], 20, None, 60)
    b.lathe([(.365, -1.305, "@label"), (.30, -1.18, "@label"), (.12, -1.10, "@label"), (0, -1.09, "@label")][::-1], 20, None, 95)
    b.lathe([(0, -1.34, g), (.10, -1.325, g), (.165, -1.28, g), (.17, -1.22, g), (.10, -1.15, g)], 12, None, 95)
    b.make("MarketLamp", c)


@piece("MarketPlant")
def plant(c):
    """Broad green leaves in a cedar box, for corners and for the top of a rack that is no way through."""
    b = M(150)
    for z in (.13, .35):
        for s in (-1, 1):
            b.rbox((0, s * .30, z), (.66, .05, .205), WOOD, .014)
            b.rbox((s * .305, 0, z), (.05, .56, .205), WOOD, .014)
    b.quad([(-.28, -.28, .40), (.28, -.28, .40), (.28, .28, .40), (-.28, .28, .40)], UP, "@stalk:.7")
    for k, (n, th, L, z) in enumerate(((11, 82, .50, .46), (10, 58, .60, .52), (8, 34, .66, .58), (5, 12, .62, .66))):
        for i in range(n):
            a = 2 * math.pi * (i + .5 * (k % 2) + b.r.uniform(-.2, .2)) / n
            t = math.radians(th + b.r.uniform(-8, 8))
            d = V((math.cos(a) * math.sin(t), math.sin(a) * math.sin(t), math.cos(t)))
            p = V((math.cos(a) * .06, math.sin(a) * .06, z))
            j = p + d * L * .48
            b.tube([p, j], .010, "@leaf_b", 4, (False, False))
            q = j + (d - UP * .42).normalized() * L * .72
            b.broad(j, q, (UP + V((d.x, d.y, 0)) * .7).normalized(), L * .50, "@" + b.r.choice(("leaf_a", "leaf_lime", "leaf_b", "leaf_a")), "@leaf_c", (d + UP * .6).normalized(), .16, .26)
    b.make("MarketPlant", c)


def spray(b, at, a, th, L, w, droop=.42, stem=.48):
    """One leaf on its stalk, bending over under its own weight."""
    t = math.radians(th)
    d = V((math.cos(a) * math.sin(t), math.sin(a) * math.sin(t), math.cos(t)))
    p = V(at)
    j = p + d * L * stem
    b.tube([p, j], .009, "@leaf_b", 3, (False, False))
    q = j + (d - UP * droop).normalized() * L * .72
    b.broad(j, q, (UP + V((d.x, d.y, 0)) * .7).normalized(), L * w, "@" + b.r.choice(("leaf_a", "leaf_lime:.92", "leaf_a", "leaf_b:1.1")), "@leaf_b", (d + UP * .6).normalized(), .16, .26)


BOX_L, BOX_D, BOX_H = 1.70, .46, .36


@piece("MarketPlantBox")
def plant_box(c):
    """Long cedar box full of leaves for the top of a row of racks. It stands at the back edge, the way along the front stays free."""
    for far in (False, True):
        b = M(151)
        for s in (-1, 1):
            if far:
                b.slab((0, s * (BOX_D / 2 - .02), BOX_H / 2), (BOX_L, .04, BOX_H), WOOD, "F" if s < 0 else "K")
                b.slab((s * (BOX_L / 2 - .02), 0, BOX_H / 2), (.04, BOX_D, BOX_H), WOOD, "L" if s < 0 else "R")
                continue
            for z in (.09, .27):
                b.rbox((0, s * (BOX_D / 2 - .02), z), (BOX_L, .04, .175), WOOD, .012)
                b.rbox((s * (BOX_L / 2 - .02), 0, z), (.04, BOX_D - .06, .175), WOOD, .012)
            for x in (-BOX_L / 2 + .05, BOX_L / 2 - .05):
                b.rbox((x, s * (BOX_D / 2 + .004), BOX_H / 2), (.09, .03, BOX_H + .02), WOOD, .010)
        b.quad([(-BOX_L / 2 + .04, -BOX_D / 2 + .04, BOX_H - .05), (BOX_L / 2 - .04, -BOX_D / 2 + .04, BOX_H - .05), (BOX_L / 2 - .04, BOX_D / 2 - .04, BOX_H - .05), (-BOX_L / 2 + .04, BOX_D / 2 - .04, BOX_H - .05)], UP, "@leaf_c:.62")
        for k, (n, th, L, z) in enumerate(((26, 92, .36, .36), (24, 64, .42, .40), (20, 38, .44, .46), (10, 14, .44, .50)) if not far else ((13, 88, .40, .36), (12, 54, .46, .40), (8, 22, .50, .46))):
            for i in range(n):                                                # around the edge below, along the middle above
                u = (i + .5 * (k % 2) + .5) / n
                a = 2 * math.pi * u + b.r.uniform(-.25, .25)
                x = math.cos(a) * (BOX_L / 2 - .16) * (1, .92, .84, .66)[k]
                spray(b, (x, math.sin(a) * .10, z), a if abs(math.sin(a)) > .35 else a + b.r.uniform(-.5, .5), th + b.r.uniform(-9, 9), L * b.r.uniform(.88, 1.1), .74 if not far else 1.05)
        b.make("MarketPlantBox" + "_Far" * far, c)


@piece("MarketVine")
def vine(c):
    """Green that hangs from the railing of the upper floor. Pivot at the top, against the railing; front -Y. A is long, B shorter."""
    for name, length, count, seed in (("A", 2.35, 72, 5), ("B", 1.55, 50, 8)):
        for far in (False, True):
            b = M(152 + seed)
            for i in range(9 if not far else 5):                              # the tuft over the handrail
                spray(b, (b.r.uniform(-.22, .22), -.02, -.02), math.pi * (1 + (i + .5) / (9 if not far else 5)), 66 + b.r.uniform(-14, 14), .23, .80 if not far else 1.1)
            strands = ((0, 1), (-.24, .74), (.25, .60), (-.09, .88), (.13, .80))
            for s, (x0, part) in enumerate(strands):
                L, ph = length * part, b.r.random() * 6
                path = lambda t: V((x0 * (1 - .35 * t) + .05 * math.sin(ph + t * 5) * t, -.07 - .05 * (s % 2) - .05 * math.sin(t * 3), -L * t))
                n = round(count * part / sum(q for _, q in strands)) if not far else round(count * part / sum(q for _, q in strands) * .5)
                if not far:
                    b.tube([path(q / 4) for q in range(5)], .010, "@leaf_b", 3, (False, False))
                for i in range(n):
                    t = ((i + .4) / n) ** 1.1
                    side = -1 if i % 2 else 1
                    size = b.r.uniform(.24, .30) * (1 - .30 * t) * (1.35 if far else 1)
                    d = V((side * (.60 - .3 * t) + b.r.uniform(-.2, .2), -.40, -.80)).normalized()
                    p = path(t)
                    b.broad(p, p + d * size, V((d.x * .25, -.85, .50)).normalized(), size * .82, "@" + b.r.choice(("leaf_a", "leaf_lime:.88", "leaf_b:1.1", "leaf_a", "leaf_a:.9")), "@leaf_b", V((d.x * .3, -.6, .6)).normalized(), .16, .24)
            b.make("MarketVine_" + name + "_Far" * far, c)


# ---------------------------------------------------------------- loose things: PropItems
@piece("MarketTrolley")
def trolley(c):
    """Shopping trolley, pushed towards -Y. The basket is open and holds fruit."""
    b, w = M(160), "@wire"
    z0, z1 = .50, .98
    lo, hi = (.21, -.36, .27), (.28, -.50, .34)                                 # half width, front and back at the bottom and at the rim
    P = lambda t, u, v: V((u * (lo[0] + (hi[0] - lo[0]) * t), (lo[1] + (hi[1] - lo[1]) * t) * (1 - v) / 2 + (lo[2] + (hi[2] - lo[2]) * t) * (1 + v) / 2, z0 + (z1 - z0) * t))
    ring = lambda t: [P(t, -1, -1), P(t, 1, -1), P(t, 1, 1), P(t, -1, 1), P(t, -1, -1)]
    for t, r in ((0, .012), (.34, .007), (.67, .007), (1, .016)):
        pts = ring(t)
        for p, q in zip(pts, pts[1:]):
            b.tube([p, q], r, w, 6 if r > .01 else 4, (True, True))
    for i in range(1, 8):
        v = -1 + 2 * i / 8
        for u in (-1, 1):
            b.tube([P(0, u, v), P(1, u, v)], .0065, w, 4, (False, False))
        b.tube([P(0, -1, v), P(0, 1, v)], .0065, w, 4, (False, False))
    for i in range(1, 5):
        u = -1 + 2 * i / 5
        for v in (-1, 1):
            b.tube([P(0, u, v), P(1, u, v)], .0065, w, 4, (False, False))
        b.tube([P(0, u, -1), P(0, u, 1)], .0065, w, 4, (False, False))
    for s in (-1, 1):
        b.tube([(s * .19, .38, .98), (s * .19, .30, .50), (s * .20, .22, .30), (s * .22, .30, .175), (s * .22, .30, .17)], .015, "@wire_dark", 6)
        b.tube([(s * .20, .22, .30), (s * .16, -.34, .24), (s * .15, -.40, .17)], .015, "@wire_dark", 6)
        b.tube([(s * .22, .30, .175), (s * .15, -.40, .175)], .015, "@wire_dark", 6)
        b.tube([(s * .19, -.32, .50), (s * .16, -.34, .24)], .013, "@wire_dark", 6)
        b.tube([(s * .25, .34, .98), (s * .25, .43, 1.06)], .014, "@wire_dark", 6)
        for y, x in ((.30, .22), (-.40, .15)):
            b.rbox((s * x, y + .02, .13), (.05, .05, .09), "@wire_dark", .010)
            b.lathe([(.055, -.018, "@tyre"), (.065, -.012, "@tyre"), (.065, .012, "@tyre"), (.055, .018, "@tyre"), (0, .020, "@bolt")], 12, Matrix.Translation((s * x, y + .03, .066)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'), 60)
            b.lathe([(0, -.020, "@bolt"), (.055, -.018, "@tyre")], 12, Matrix.Translation((s * x, y + .03, .066)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'), 60)
    b.tube([(-.15, -.40, .175), (.15, -.40, .175)], .014, "@wire_dark", 6)
    b.tube([(-.31, .43, 1.06), (.31, .43, 1.06)], .026, "@handle", 10)
    for s in (-1, 1):
        b.ball((s * .31, .43, 1.06), .030, "@handle", 8, 5)
    b.make("MarketTrolley", c)


@piece("MarketFruitCrate")
def fruit_crate(c):
    """Open wooden crate for loose fruit. It is empty, so what lies in it rolls out when it falls over."""
    b = M(170)
    W, D, H = .62, .46, .34
    b.rbox((0, 0, .015), (W - .04, D - .04, .03), WOOD, .006)
    for i in range(3):
        z = .062 + i * .110
        for s in (-1, 1):
            b.rbox((0, s * (D / 2 - .013), z), (W, .024, .100), WOOD, .008)
            if i < 2:
                b.rbox((s * (W / 2 - .013), 0, z), (.024, D - .05, .100), WOOD, .008)
            else:
                for q in (-1, 1):                                             # a hole to hold it by
                    b.rbox((s * (W / 2 - .013), q * .145, z), (.024, .115, .100), WOOD, .008)
                b.rbox((s * (W / 2 - .013), 0, z + .035), (.024, .20, .030), WOOD, .006)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.rbox((sx * (W / 2 - .045), sy * (D / 2 - .045), H / 2 + .005), (.04, .04, H - .01), WOOD, .008)
    b.make("MarketFruitCrate", c)


@piece("MarketFruit")
def fruit(c):
    """Loose fruit next to the apple and the banana of Props.fbx: the same size and pivot as the apple."""
    b = M(180)
    b.ball((0, 0, .075), (.078, .078, .075), "@orange", 12, 8)
    b.dome((0, 0, .147), (0, 0, 1), .014, .008, "@lettuce_dark", 6)
    b.make("MarketFruit_Orange", c)
    b = M(181)
    b.ball((0, 0, .075), (.08, .08, .074), "@lime", 12, 8)
    b.cyl((0, 0, .14), (.01, 0, .185), .007, None, "@stalk", 5)
    b.tuft((.005, 0, .165), (1, .2, .3), (0, 0, 1), .06, .035, .01, "@leaf_b")
    b.make("MarketFruit_GreenApple", c)
