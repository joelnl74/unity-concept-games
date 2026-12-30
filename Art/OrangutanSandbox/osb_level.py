"""Main Street block: cart loop, shops, rooftop grips, marina edge, hillside and treehouse.

Hand-placed gameplay markers are empties:
  GRAB_*   a hold the orangutan can swing from      LOOP_nnn  centre line of the cart loop
  MARK_*   spawn and mission points                 PROP_<Type>_nnn  physics prop spawns
  NPC_<Type>_nnn  townspeople                       TRAIL_nnn centre line of the treehouse track
Mesh names: NC_* has no collision, COL_* is collision only, everything else is solid scenery.
"""
import math
import random
from osb_core import *

X0, X1, Y0, Y1, RAD = -70, 86, 0, 54, 15     # loop rectangle and corner radius
HALF = 4.0                                   # road half width
KERB = .14
LEAF = ["leaf_a", "leaf_a", "leaf_b", "leaf_c"]
FLOWERS = ["flower_pink", "flower_pink", "flower_white", "flower_yellow"]


def rounded(x0, x1, y0, y1, r, step=3.0):
    """Closed rounded rectangle, anticlockwise from the middle of the south side (cart drives east)."""
    pts = []

    def line(a, b):
        n = max(1, int((V(b) - V(a)).length / step))
        pts.extend([tuple(V(a).lerp(V(b), i / n)) for i in range(n)])

    def arc(cx, cy, a0):
        n = max(4, int(r * math.pi / 2 / step * 1.6))
        pts.extend([(cx + r * math.cos(a0 + math.pi / 2 * i / n), cy + r * math.sin(a0 + math.pi / 2 * i / n)) for i in range(n)])
    mid = (x0 + x1) / 2
    line((mid, y0), (x1 - r, y0)); arc(x1 - r, y0 + r, -math.pi / 2)
    line((x1, y0 + r), (x1, y1 - r)); arc(x1 - r, y1 - r, 0)
    line((x1 - r, y1), (x0 + r, y1)); arc(x0 + r, y1 - r, math.pi / 2)
    line((x0, y1 - r), (x0, y0 + r)); arc(x0 + r, y0 + r, math.pi)
    line((x0 + r, y0), (mid, y0))
    return pts


def smooth(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


# track from the north-west corner of the loop up to the treehouse
TRAIL_KEYS = [(-70, 40, .02), (-73, 52, .4), (-80, 64, 2.6), (-79, 77, 5.2), (-68, 85, 7.6), (-55, 87, 9.4), (-44, 91, 10.5)]
TREEHOUSE = (-36, 98)


def catmull(keys, n=7):
    k = [V(p) for p in keys]
    k = [k[0] * 2 - k[1]] + k + [k[-1] * 2 - k[-2]]
    out = []
    for i in range(1, len(k) - 2):
        for j in range(n):
            t = j / n
            a, b, c, d = k[i - 1:i + 3]
            out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [k[-2]]


TRAIL = catmull(TRAIL_KEYS)


def ground(x, y):
    h = 24 * smooth(64, 135, y) + 13 * smooth(-82, -128, x) * smooth(-6, 40, y) if y > -9 else 0
    h += (1.1 * math.sin(x * .11 + 1) * math.cos(y * .13) + .6 * math.sin(x * .31) * math.sin(y * .27)) * smooth(66, 82, y)
    h *= smooth(128, 92, x) * .7 + .3
    best, bz = 1e9, 0
    for p in TRAIL:
        d = math.hypot(x - p.x, y - p.y)
        if d < best:
            best, bz = d, p.z
    if y > 44:
        k = smooth(9, 3.4, best)
        h = h * (1 - k) + (bz - .10) * k
    d = math.hypot(x - TREEHOUSE[0], y - TREEHOUSE[1])
    k = smooth(17, 11, d)
    return h * (1 - k) + 10.4 * k


# ---------------------------------------------------------------- pieces
def vines(b, x, y, ztop, length, w=1.0, ny=-1):
    n = int(length * 11 * w)
    for i in range(n):
        t = b.r.random() ** 1.3
        p = V((x + b.r.uniform(-w, w) * .5 * (1 - t * .6), y + ny * b.r.uniform(.02, .22), ztop - t * length))
        L = b.r.uniform(.22, .38)
        b.tuft(p, V((b.r.uniform(-.6, .6), ny * .35, -1)), V((b.r.uniform(-.3, .3), ny, .3)), L, L * .7, .08, b.r.choice(LEAF))


def flowers(b, c, rx, ry, n=26, h=.35):
    c = V(c)
    b.leaves(c, (rx, ry, h), int(n * 1.3), LEAF, .26)
    for _ in range(n):
        t = b.r.uniform(0, 6.28)
        k = math.sqrt(b.r.random())
        p = c + V((rx * k * math.cos(t), ry * k * math.sin(t), h * (1.05 - .5 * k * k) + b.r.uniform(-.02, .08)))
        b.ball(p, b.r.uniform(.06, .10), b.r.choice(FLOWERS), 6, 4, 0, False)


def planter(b, x, y, z=KERB, w=1.6, d=.7, rz=0):
    if rz:
        w, d = d, w
    b.box((x, y, z + .24), (w, d, .48), "timber_light", 0, .04)
    b.box((x, y, z + .46), (w + .08, d + .08, .06), "timber", 0, .02)
    flowers(b, (x, y, z + .50), w * .52, d * .55, int(14 * w + 8))


def rail(b, a, c, z, posts=1.4, h=1.05, bars=4, top="timber_light", m="black_metal"):
    a, c = V((*a, z)), V((*c, z))
    n = max(1, round((c - a).length / posts))
    rz = math.atan2(c.y - a.y, c.x - a.x)
    for i in range(n + 1):
        p = a.lerp(c, i / n)
        b.box((p.x, p.y, z + h / 2), (.06, .06, h), m, rz, .01)
    for i in range(bars):
        b.cyl(a + UP * (h * (i + .6) / (bars + .4)), c + UP * (h * (i + .6) / (bars + .4)), .014, None, m, 6)
    mid = (a + c) / 2
    b.box((mid.x, mid.y, z + h + .03), ((c - a).length + .1, .13, .07), top, rz, .02)


def awning(b, cloth, hit, x0, x1, y, z, out, drop, m, m2=None):
    """Cloth slope with a valance and a steel front bar you can hang from. The visible valance (cloth) hangs behind the bar,
    clear of the orangutan's arm. Its collision (hit) stays under the bar: the choice of the next hold depends on it."""
    n = max(4, round((x1 - x0) / .75))
    for i in range(n):
        a, c = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
        mm = m if (i % 2 == 0 or not m2) else m2
        b.prism([(y, z), (y, z + .06), (y - out, z - drop + .06), (y - out, z - drop)], a, c, mm)
        flap = [(a, z - drop + .02), (c, z - drop + .02), (c, z - drop - .24), ((a + c) / 2, z - drop - .34), (a, z - drop - .24)]
        cloth.prism(flap, y - out + .045, y - out + .085, mm, 'y')
        hit.prism(flap, y - out - .025, y - out + .015, mm, 'y')
    for x in (x0, x1):
        b.prism([(y, z), (y - out, z - drop), (y - out, z - drop - .2), (y, z - .25)], x - .02, x + .02, m)
        b.cyl((x, y, z - .95), (x, y - out, z - drop - .02), .03, None, "black_metal", 8)
    b.cyl((x0 - .15, y - out - .06, z - drop), (x1 + .15, y - out - .06, z - drop), .05, None, "black_metal", 10)


def window(b, x, y, z, w, h, frame="black_metal", box=False):
    b.box((x, y - .02, z), (w + .22, .14, h + .22), frame, 0, .03)
    b.box((x, y - .08, z), (w, .06, h), pane(x, y, z), 0, .01)
    b.box((x, y - .12, z), (.05, .05, h), frame, 0, .01)
    b.box((x, y - .12, z + h * .18), (w, .05, .05), frame, 0, .01)
    b.box((x, y - .10, z - h / 2 - .14), (w + .4, .26, .08), "curb", 0, .02)
    if box:
        b.box((x, y - .30, z - h / 2 - .02), (w + .1, .34, .26), "timber_light", 0, .03)
        flowers(b, (x, y - .30, z - h / 2 + .12), w * .5, .2, 16, .22)


def shop(c, g, name, x0, x1, y0, depth, h, wall, upper, awn, awn2=None, inner="warm_wall", seed=1, win_box=True):
    """Two-storey shop with an open-looking ground floor behind glass. g collects the glass."""
    b = B(seed)
    w, y1, mid = x1 - x0, y0 + depth, (x0 + x1) / 2
    gf = 3.75
    b.box((mid, y0 + depth / 2 + 1.6, gf / 2), (w, depth - 3.2, gf), wall, 0, .05)
    b.box((mid, y0 + depth / 2, (gf + h) / 2), (w, depth, h - gf), upper, 0, .06)
    b.box((mid, y0 - .06, gf + .05), (w + .16, .3, .34), "concrete_dark", 0, .05)
    for x in (x0 + .35, x1 - .35):
        b.box((x, y0 + 1.6, gf / 2), (.7, 3.24, gf), wall, 0, .06)
    # shop interior
    b.box((mid, y0 + 1.6, .10), (w - 1.3, 3.2, .16), "timber_light", 0, .01)
    b.box((mid, y0 + 3.17, gf / 2), (w - 1.3, .1, gf), inner, 0, .01)
    b.box((mid + 1, y0 + 2.4, .62), (w * .34, .6, 1.0), "timber", 0, .04)
    b.box((mid + 1, y0 + 2.4, 1.15), (w * .36, .7, .07), "curb", 0, .02)
    for s in range(2):
        b.box((mid, y0 + 3.0, 1.75 + s * .62), (w * .6, .28, .06), "timber", 0, .01)
        for i in range(int(w * 1.3)):
            hh = b.r.uniform(.16, .4)
            b.box((mid - w * .28 + i * .43, y0 + 2.98, 1.79 + s * .62 + hh / 2), (.26, .18, hh), b.r.choice(["awning_red", "awning_yellow", "shop_blue", "white", "leaf_a", "plastic_blue"]), 0, .02)
    for i in range(3):
        x = x0 + w * (i + 1) / 4
        b.cyl((x, y0 + 1.2, gf), (x, y0 + 1.2, 2.75), .012, None, "black_metal", 6)
        b.cyl((x, y0 + 1.2, 2.55), (x, y0 + 1.2, 2.80), .28, .07, "lamp_white", 12)
    # shopfront
    door = x0 + w * .72
    b.box((mid, y0 + .1, .38), (w - 1.4, .22, .5), "sign_dark", 0, .03)
    b.box((mid, y0 + .1, 3.28), (w - 1.4, .16, .12), "black_metal", 0, .02)
    n = max(3, round((w - 1.4) / 1.5))
    for i in range(n + 1):
        x = x0 + .7 + (w - 1.4) * i / n
        b.box((x, y0 + .1, 1.95), (.11, .16, 3.4), "black_metal", 0, .02)
    b.box((door, y0 + .02, 1.35), (1.15, .14, 2.5), "cedar", 0, .03)
    b.box((door, y0 - .06, 1.6), (.8, .06, 1.6), "glass_dark", 0, .02)
    b.box((door + .42, y0 - .12, 1.3), (.05, .08, .4), "hub", 0, .02)
    g.box((mid, y0 + .1, 1.9), (w - 1.4, .03, 2.7), "glass", 0, 0.002)
    # upper windows, cornice and parapet
    k = max(2, round(w / 4.2))
    for i in range(k):
        window(b, x0 + w * (i + .5) / k, y0, gf + (h - gf) * .52, 1.7, 1.75, box=win_box and i % 2 == 0)
        window(b, x0 + w * (i + .5) / k, y1 + .04, gf + (h - gf) * .5, 1.5, 1.5)
        b.box((x0 + w * (i + .5) / k, y1 + .03, 1.6), (1.6, .08, 2.2), "sign_dark", 0, .03)
    b.box((mid, y0 - .10, h - .10), (w + .3, .42, .26), "curb", 0, .05)
    b.box((mid, y0 + .15, h + .28), (w + .04, .3, .56), upper, 0, .04)
    b.box((mid, y1 - .15, h + .28), (w + .04, .3, .56), upper, 0, .04)
    for x in (x0 + .15, x1 - .15):
        b.box((x, y0 + depth / 2, h + .28), (.3, depth - .4, .56), upper, 0, .04)
    for (cx, cy, sx, sy) in ((mid, y0 + .15, w + .14, .42), (mid, y1 - .15, w + .14, .42), (x0 + .15, y0 + depth / 2, .42, depth), (x1 - .15, y0 + depth / 2, .42, depth)):
        b.box((cx, cy, h + .59), (sx, sy, .08), "curb", 0, .02)
    b.box((mid, y0 + depth / 2, h + .01), (w - .5, depth - .5, .06), "roof", 0, .005)
    if awn:
        cloth, hit = B(1), B(1)
        own = b if name == "Cafe" else B(1)       # an object of its own: Street_Awning* and Cafe_Awning take its place
        awning(own, cloth, hit, x0 + .5, x1 - .5, y0 - .12, 3.72, 3.0, .72, awn, awn2)
        cloth.make("NC_Valance" + name, c)
        hit.make("COL_Valance" + name, c)
        if own is not b:
            own.make("Shop_%s_Awning" % name, c)
    b.make("Shop_" + name, c)
    v = B(seed + 50)
    vines(v, x0 + .5, y0 - .05, h + .3, h * .62, 1.1)
    vines(v, x1 - .3, y0 - .05, h * .8, h * .4, .7)
    v.make("NC_Vines_" + name, c, recalc=True)


def gantry(b, x, y, zr, zbar, span=4.0, m="black_metal"):
    """Rooftop frame with a bar across the direction of travel. The yellow sleeve marks the hold."""
    for s in (-1, 1):
        b.box((x, y + s * span / 2, (zr + zbar) / 2), (.14, .14, zbar - zr), m, 0, .02)
        b.box((x, y + s * span / 2, zr + .06), (.5, .5, .12), "concrete_dark", 0, .03)
        b.cyl((x - .9, y + s * span / 2, zr + .1), (x, y + s * span / 2, zbar - .7), .035, None, m, 8)
    b.cyl((x, y - span / 2 - .3, zbar), (x, y + span / 2 + .3, zbar), .065, None, m, 12)
    b.cyl((x, y - .8, zbar), (x, y + .8, zbar), .082, None, "grip", 12)


def ac_unit(b, x, y, z, s=1.0):
    b.box((x, y, z + .55 * s), (1.5 * s, 1.1 * s, 1.0 * s), "steel", 0, .06)
    b.cyl((x, y, z + 1.04 * s), (x, y, z + 1.12 * s), .42 * s, None, "black_metal", 18)
    for i in range(5):
        b.box((x, y - .56 * s, z + (.25 + .14 * i) * s), (1.2 * s, .03, .06), "black_metal", 0, .01)


def conifer(seed, h):
    b = B(seed)
    b.cyl((0, 0, -.6), (0, 0, h * .5), .035 * h, .018 * h, "bark", 8)
    tiers = 8
    for i in range(tiers):
        t = i / tiers
        z = h * (.16 + .80 * t)
        R = h * .215 * (1 - t) ** .85 + .12
        n = 11 - i // 2
        off = b.r.random() * 6
        m = b.r.choice(["pine_a", "pine_b", "pine_c"])
        top = (0, 0, z + h * .20 * (1 - t * .45))
        vs = [top, (0, 0, z + .02 * h)]
        for j in range(n * 2):
            a = off + math.pi * j / n
            rr = R * (b.r.uniform(.92, 1.12) if j % 2 == 0 else .62)
            vs.append((rr * math.cos(a), rr * math.sin(a), z - (.045 * h * (1 - t) if j % 2 == 0 else -.03 * h)))
        k = n * 2
        b.add(vs, [[0, 2 + j, 2 + (j + 1) % k] for j in range(k)] + [[1, 2 + (j + 1) % k, 2 + j] for j in range(k)], m)
    return b


def big_cedar(seed, h):
    """Tall foreground conifer: drooping rows of the same big pointed leaves as the fur, on a dark core."""
    b = B(seed)
    b.cyl((0, 0, -.6), (0, 0, h * .7), .022 * h, .010 * h, "bark", 9)
    tiers = 11
    for i in range(tiers):
        t = i / (tiers - 1)
        z = h * (.20 + .74 * t)
        R = h * .155 * (1 - t) ** .8 + .25
        b.cyl((0, 0, z - R * .30), (0, 0, z + h * .085), R * .62, .03, "pine_c", 9, False)
        n = max(6, 13 - i // 2)
        for j in range(n):
            a = 2 * math.pi * (j + .5 * (i % 2)) / n + b.r.uniform(-.1, .1)
            d = V((math.cos(a), math.sin(a), 0))
            r = R * b.r.uniform(.88, 1.14)
            b.leaf(d * r * .12 + UP * (z + h * .035), d * r + UP * (z - r * .42), d * .45 + UP, r * .62, r * .10, "pine_a", b.r.choice(["pine_a", "pine_b", "pine_b"]), .12)
    b.leaf((0, 0, h * .93), (0, 0, h * 1.02), (0, -1, 0), .5, 0, "pine_a", "pine_b")
    return b


def street_tree(seed, h=6.2, limb=None):
    b = B(seed)
    b.cyl((0, 0, -.2), (.08, 0, h * .42), .17, .12, "bark", 9)
    for i in range(4):
        a = i * 1.6 + seed
        b.cyl((.08, 0, h * .38), (math.cos(a) * 1.1, math.sin(a) * 1.1, h * .68), .085, .04, "bark", 7)
    for i in range(6):
        a = i * 1.047 + seed * .7
        r = 1.15 if i % 2 else .85
        b.leaves((math.cos(a) * r, math.sin(a) * r, h * (.70 + .10 * (i % 3) / 2)), (1.05, 1.05, .8), 46, LEAF, .5)
    b.leaves((0, 0, h * .92), (1.2, 1.2, .85), 60, LEAF, .5)
    return b


def lamp(b, x, y, side, banner=True):
    """Street lamp; the arm reaches over the road on `side` (+1 north, -1 south) and can be grabbed."""
    b.cyl((x, y, 0), (x, y, .5), .13, .10, "black_metal", 10)
    b.cyl((x, y, .5), (x, y, 4.6), .06, .05, "black_metal", 10)
    pts = [V((x, y + side * .55 * (1 - math.cos(t)), 4.6 + .55 * math.sin(t))) for t in (0, .5, 1, 1.57, 2.1, 2.6, 3.14)]
    b.pipe(pts, .045, "black_metal")
    b.cyl(pts[-1], pts[-1] - UP * .14, .06, .26, "black_metal", 14)
    b.cyl(pts[-1] - UP * .14, pts[-1] - UP * .24, .17, .12, "lamp_white", 12)
    if banner:
        b.box((x + .42, y, 3.35), (.62, .03, 1.3), "banner_blue", 0, .01)
        b.cyl((x, y, 4.0), (x + .75, y, 4.0), .02, None, "black_metal", 6)
        for i in range(2):
            for j in range(4):
                b.box((x + .21 + j * .14, y, 3.42 - i * .16 + (.03 if j % 2 else -.03)), (.16, .04, .05), "white", 0, .01, 0, .5 if j % 2 else -.5)


def boat(seed, L, hull):
    b = B(seed)
    n = 9
    vs, fs = [], []
    for i in range(n):
        t = i / (n - 1)
        w = L * .15 * math.sin(math.pi * min(1, .28 + t * .72)) ** .6 * (1 if t < .98 else .1)
        y = -L / 2 + L * t
        sh = .75 + .25 * t * t
        vs += [(-w, y, sh), (-w * .7, y, -.1), (0, y, -.45 * (1 - t ** 3)), (w * .7, y, -.1), (w, y, sh)]
    for i in range(n - 1):
        for j in range(5):
            a = i * 5 + j
            k = i * 5 + (j + 1) % 5
            fs.append([a, k, k + 5, a + 5])
    fs += [[4, 3, 2, 1, 0], [len(vs) - 5 + j for j in range(5)]]
    b.add(vs, fs, hull, False)
    b.box((0, -L * .08, 1.05), (L * .17, L * .36, .5), "white", 0, .12)
    b.box((0, -L * .08, 1.10), (L * .175, L * .28, .16), "glass_dark", 0, .04)
    b.cyl((0, L * .06, .8), (0, L * .06, L * 1.18), .07, .04, "white", 8)
    b.cyl((0, L * .05, 2.0), (0, -L * .40, 1.9), .05, None, "white", 8)
    b.box((0, -L * .17, 2.12), (.26, L * .44, .24), "hull_blue", 0, .1)
    for y in (-L * .46, L * .48):
        b.cyl((0, L * .06, L * 1.16), (0, y, .9), .012, None, "steel", 4)
    return b


def house(b, x, y, z, w, d, h, wall, roof, detail=False):
    """Gabled home. With detail it gets doors, a porch, shutters, trim and a chimney, and returns the chimney's top."""
    b.box((x, y, z + h / 2 - 1), (w, d, h + 2), wall, 0, .05)
    b.prism([(x - w / 2 - .4, z + h - .1), (x + w / 2 + .4, z + h - .1), (x, z + h + w * .36)], y - d / 2 - .4, y + d / 2 + .4, roof, 'y')
    if not detail:
        for i in (-1, 1):
            b.box((x + i * w * .24, y - d / 2 - .02, z + h * .55), (w * .2, .1, h * .28), "white", 0, .02)
            b.box((x + i * w * .24, y - d / 2 - .06, z + h * .55), (w * .16, .08, h * .23), pane(x + i * w, y, z), 0, .01)
        return None
    seed = int(abs(x) * 7 + abs(y))
    door, shut = ("plastic_red", "banner_blue", "cart_green", "awning_yellow")[seed % 4], ("banner_blue", "cart_green", "sign_red", "white")[seed % 4]
    b.box((x, y, z + .15), (w + .16, d + .16, .5), "concrete_dark", 0, .04)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((x + sx * w / 2, y + sy * d / 2, z + h / 2), (.22, .22, h - .1), "white", 0, .02)
        b.box((x + sx * (w / 2 + .36), y, z + h - .10), (.14, d + .9, .14), "white", 0, .03)            # gutters
    rise = math.atan2(w * .36 + .1, w / 2 + .4)
    for sy in (-1, 1):
        yy = y + sy * (d / 2 + .42)
        for sx in (-1, 1):                                                                                  # barge boards
            b.box((x + sx * (w / 4 + .2), yy, z + h + w * .18 - .06), ((w / 2 + .4) / math.cos(rise), .10, .24), "white", 0, .02, 0, sx * rise)
        yf = y + sy * d / 2
        b.cyl((x, yf, z + h + w * .13), (x, yf + sy * .10, z + h + w * .13), w * .065, None, "white", 14)
        b.cyl((x, yf + sy * .08, z + h + w * .13), (x, yf + sy * .13, z + h + w * .13), w * .048, None, "glass_dark", 14)
        for i in (-1, 1):
            wx = x + i * w * .30
            b.box((wx, yf + sy * .04, z + h * .50), (1.42, .14, 1.62), "white", 0, .03)
            b.box((wx, yf + sy * .10, z + h * .50), (1.16, .08, 1.36), pane(wx, yf, z), 0, .01)
            b.box((wx, yf + sy * .14, z + h * .50), (.07, .05, 1.36), "white", 0, .01)
            b.box((wx, yf + sy * .14, z + h * .54), (1.16, .05, .07), "white", 0, .01)
            for s in (-1, 1):
                b.box((wx + s * .93, yf + sy * .05, z + h * .50), (.36, .09, 1.56), shut, 0, .02)
            b.box((wx, yf + sy * .24, z + h * .50 - .98), (1.5, .36, .26), "timber_light", 0, .03)
            flowers(b, (wx, yf + sy * .24, z + h * .50 - .84), .70, .2, 9, .2)
        b.box((x, yf + sy * .04, z + 1.30), (1.24, .14, 2.34), "white", 0, .03)
        b.box((x, yf + sy * .10, z + 1.26), (1.0, .10, 2.16), door, 0, .03)
        b.box((x, yf + sy * .16, z + 1.78), (.56, .04, .52), "glass_dark", 0, .01)
        b.ball((x + .36, yf + sy * .19, z + 1.2), .06, "hub", 6, 5)
        b.box((x, yf + sy * .62, z + .10), (2.5, 1.2, .24), "timber_light", 0, .03)
        for s in (-1.08, 1.08):
            b.box((x + s, yf + sy * 1.08, z + 1.35), (.12, .12, 2.4), "white", 0, .02)
        b.prism([(x - 1.45, z + 2.55), (x + 1.45, z + 2.55), (x, z + 3.20)], yf, yf + sy * 1.35, roof, 'y')
        b.box((x, yf + sy * .3, z + 2.44), (.22, .22, .2), "lamp_white", 0, .04)
    for sx in (-1, 1):
        for i in (-1, 1):
            b.box((x + sx * (w / 2 + .04), y + i * d * .24, z + h * .50), (.14, 1.2, 1.4), "white", 0, .03)
            b.box((x + sx * (w / 2 + .10), y + i * d * .24, z + h * .50), (.08, .96, 1.16), pane(x + sx, y + i, z), 0, .01)
    cx = x + w * .24
    top = z + h + w * .36 + .5
    b.box((cx, y + d * .16, (z + h + top) / 2), (.7, .7, top - z - h), "brick", 0, .04)
    b.box((cx, y + d * .16, top), (.86, .86, .16), "concrete_dark", 0, .03)
    b.cyl((cx, y + d * .16, top), (cx, y + d * .16, top + .3), .16, None, "sign_dark", 10)
    return cx, y + d * .16, top + .35


# ---------------------------------------------------------------- the level
def build():
    c = collection("Level")
    rng = random.Random(42)
    import osb_world as W
    loop = rounded(X0, X1, Y0, Y1, RAD)
    closed = loop + [loop[0]]

    # --- ground surfaces (open meshes, already facing up)
    W.terrain(c)
    g = B(1)
    g.strip([(p.x, p.y, p.z) for p in TRAIL[2:]], 2.1, 0, "dirt", .03)
    g.make("TrailSurface", c, recalc=False)
    g = B(1)
    g.strip(closed, HALF, .02, "asphalt")
    g.add([(X1 + 3.5, -8, .015), (X1 + 34, -8, .015), (X1 + 34, 44, .015), (X1 + 3.5, 44, .015)], [[0, 1, 2, 3]], "asphalt")
    g.make("Road", c, recalc=False)

    # --- kerbs, pavements, paint
    b = B(2)
    isl = rounded(X0 + HALF, X1 - HALF, Y0 + HALF, Y1 - HALF, RAD - HALF)
    b.prism(isl, -.3, KERB, "paving", 'z')
    for p, q in zip(isl, isl[1:] + isl[:1]):
        m = (V(p) + V(q)) / 2
        b.box((m.x, m.y, .06), ((V(q) - V(p)).length + .05, .28, .2), "curb", math.atan2(q[1] - p[1], q[0] - p[0]), .03)
    b.make("Island", c)
    b = B(3)
    out = rounded(X0 - HALF, X1 + HALF, Y0 - HALF, Y1 + HALF, RAD + HALF)
    for p, q in zip(out, out[1:] + out[:1]):
        m = (V(p) + V(q)) / 2
        if (m.x > X1 and 2 < m.y < 40) or (m.x < X0 and 34 < m.y < 58) or (m.x < X0 + 4 and m.y > 40 and m.y < 60):
            continue
        a = math.atan2(q[1] - p[1], q[0] - p[0])
        n = V((math.sin(a), -math.cos(a)))
        L = (V(q) - V(p)).length + .05
        b.box((m.x, m.y, .06), (L, .28, .2), "curb", a, .03)
        if m.y > -3.5:
            b.box((m.x + n.x * 1.5, m.y + n.y * 1.5, -.05), (L + .5, 2.8, .36), "paving", a, .02)
    b.box((8, -7.15, -.05), (170, 6.05, .38), "deck", 0, .03)
    b.box((8, -10.3, -1.1), (170, .5, 2.4), "timber", 0, .05)
    for i in range(43):
        b.cyl((-76 + i * 4, -10.4, -7), (-76 + i * 4, -10.4, .1), .22, None, "timber", 9)
    b.make("Promenade", c)
    p = B(4)
    for i in range(0, len(closed) - 1, 2):
        a, q = V(closed[i]), V(closed[i + 1])
        m = (a + q) / 2
        rz = math.atan2(q.y - a.y, q.x - a.x)
        p.box((m.x, m.y, .03), (1.7, .13, .012), "paint_yellow", rz, .001)
    for x in (-50, 20, 56):
        for i in range(7):
            p.box((x, -3.1 + i * 1.04, .03), (2.8, .52, .014), "paint", 0, .001)
    for i in range(6):
        p.box((X1 + 13 + i * 3.2, 33, .03), (.14, 6, .014), "paint", 0, .001)
    p.box((X1 + 14.6 + 3.2, 33, .028), (2.8, 5.6, .012), "paint_yellow", 0, .001)
    p.make("NC_RoadPaint", c)

    # --- shops. South faces look at the street; grips run west to east
    glass, cafe_glass = B(9), B(9)               # the café is replaced by single pieces (osb_cafe.py), so its share can be switched off
    FY = 9.0
    shop(c, cafe_glass, "Cafe", -46, -29, FY, 15, 7.8, "concrete", "cedar", "awning_yellow", None, "warm_wall", 11, False)
    shop(c, glass, "Books", -29, -13, FY + .6, 14, 8.8, "brick", "brick", "awning_blue", "white", "shop_red", 12)
    shop(c, glass, "Outfitter", -8, 9, FY, 16, 8.2, "concrete_dark", "cedar", "awning_yellow", None, "shop_blue", 13)
    shop(c, glass, "Bakery", 9, 26, FY + .8, 14, 9.4, "concrete", "concrete", "awning_red", "white", "warm_wall", 14)
    shop(c, glass, "Boathouse", 31, 48, FY, 15, 8.0, "concrete_dark", "cedar", "awning_blue", "white", "shop_blue", 15)
    glass.make("ShopGlass", c)
    cafe_glass.make("ShopGlass_Cafe", c)

    grips = []

    def grab(name, x, y, z):
        grips.append((name, x, y, z))
        empty("GRAB_" + name, (x, y, z), c)

    # cafe: awning bar, then a wide balcony
    ay, az = FY - .12 - 3.0 - .06, 3.72 - .72
    for i, x in enumerate((-43.5, -40.5, -37.5, -34.5, -31.5)):
        grab("awning_cafe_%d" % i, x, ay, az)
    b = B(20)
    b.box((-34, FY - .9, 4.42), (9, 1.9, .28), "concrete", 0, .05)
    for x in (-38, -34, -30):
        b.prism([(FY, 3.7), (FY, 4.3), (FY - 1.6, 4.3)], x - .1, x + .1, "black_metal")
    rail(b, (-38.4, FY - 1.8), (-29.6, FY - 1.8), 4.55)
    rail(b, (-38.4, FY - 1.8), (-38.4, FY), 4.55)
    rail(b, (-29.6, FY - 1.8), (-29.6, FY), 4.55)
    planter(b, -36.6, FY - 1.35, 4.56, 1.8, .5)
    planter(b, -31.4, FY - 1.35, 4.56, 1.8, .5)
    # cafe sign
    b.box((-42.2, FY - .16, 6.0), (5.2, .16, 1.35), "sign_red", 0, .05)
    b.make("CafeBalcony", c)
    for i, x in enumerate((-36.5, -33, -29.9)):
        grab("balcony_cafe_%d" % i, x, FY - 1.8, 5.62)
    t = bpy.data.curves.new("CafeText", 'FONT')
    t.body, t.size, t.extrude, t.align_x, t.align_y = "CAF\u00c9", 1.05, .04, 'CENTER', 'CENTER'
    signs = [("CAF\u00c9", -41.6, FY - .27, 6.0, 1.0), ("BOOKS", -21, FY + .6 - .38, 4.55, .62), ("OUTFITTER", .5, FY - .38, 4.5, .6), ("BAKERY", 17.5, FY + .8 - .38, 4.55, .62), ("BOATHOUSE", 39.5, FY - .38, 4.5, .6)]
    bpy.data.curves.remove(t)
    for s, x, y, z, size in signs:
        cu = bpy.data.curves.new("txt", 'FONT')
        cu.body, cu.size, cu.extrude, cu.align_x, cu.align_y, cu.resolution_u = s, size, .03, 'CENTER', 'CENTER', 3
        o = bpy.data.objects.new("txt", cu)
        c.objects.link(o)
        bpy.context.view_layer.update()
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(o)
        bpy.data.curves.remove(cu)
        tb = B(1)
        if s != "CAF\u00c9":
            tb.box((x, y + .09, z), (len(s) * size * .78 + .5, .12, size * 1.45), "sign_dark", 0, .04)
        if s != "CAF\u00c9":
            tb.make("NC_Sign_" + s, c)
        # letters keep their own winding: their caps and sides are not joined, so normals cannot be recalculated
        lb = B(1)
        lb.add([(x + v.co.x, y - v.co.z, z + v.co.y) for v in me.vertices], [list(f.vertices) for f in me.polygons], "curb")
        lb.make("NC_Letters_" + s.replace("\u00c9", "E"), c, recalc=False)
        bpy.data.meshes.remove(me)

    # rooftop route
    b = B(21)                                    # the first two are objects of their own: single pieces take their place
    b.box((-25, FY - .6, 8.35), (.24, 4.6, .24), "black_metal", 0, .03)        # sign beam over the pavement
    b.cyl((-25, FY - 2.75, 8.35), (-25, FY - 1.55, 8.35), .16, None, "grip", 12)
    b.cyl((-25, FY - 2.6, 8.4), (-25, FY + 1.4, 9.3), .03, None, "black_metal", 8)
    b.make("RooftopRoute_SignBeam", c)
    grab("beam_books", -25, FY - 2.1, 8.25)
    rz = {"books": 8.84, "out": 8.24, "bake": 9.44, "boat": 8.04}
    b = B(21)
    gantry(b, -17.5, 12, rz["books"], 11.7)
    b.make("RooftopRoute_FrameBooks", c)
    grab("roof_books", -17.5, 12, 11.7)
    b = B(21)
    b.cyl((-13.3, 12.6, 11.6), (-7.7, 12.6, 11.6), .05, None, "black_metal", 10)  # alley cable bar
    for x, z in ((-13.3, 8.9), (-7.7, 8.3)):
        b.box((x, 12.6, (z + 11.7) / 2), (.14, .14, 11.7 - z), "black_metal", 0, .02)
    b.cyl((-11.1, 12.6, 11.6), (-9.9, 12.6, 11.6), .075, None, "grip", 12)
    grab("alley_west", -10.5, 12.6, 11.6)
    # outfitter pergola
    for x in (-5.5, -2.2, 1.1, 4.4):
        b.box((x, 13, 11.5), (.16, 5.6, .22), "timber_light", 0, .03)
    for y in (10.8, 15.2):
        b.box((-.55, y, 11.3), (11.2, .18, .22), "timber", 0, .03)
        for x in (-5.6, -.55, 4.5):
            b.box((x, y, 9.75), (.2, .2, 3.1), "timber", 0, .03)
    for x in (-2.2, 4.4):
        b.box((x, 13, 11.38), (.22, 1.5, .1), "grip", 0, .03)
    grab("pergola_0", -2.2, 13, 11.35)
    grab("pergola_1", 4.4, 13, 11.35)
    ac_unit(b, 6.6, 20, rz["out"])
    ac_unit(b, -5, 21, rz["out"], 1.2)
    ac_unit(b, 22, 19.5, rz["bake"], 1.3)
    ac_unit(b, -24, 19, rz["books"], 1.2)
    ac_unit(b, 43, 19, rz["boat"], 1.2)
    ac_unit(b, -40, 19, 7.84, 1.2)
    gantry(b, 13, 12.4, rz["bake"], 12.5)
    grab("roof_bakery_0", 13, 12.4, 12.5)
    gantry(b, 21, 11.6, rz["bake"], 12.5)
    grab("roof_bakery_1", 21, 11.6, 12.5)
    b.cyl((25.7, 11, 11.7), (31.3, 11, 11.7), .05, None, "black_metal", 10)
    for x, z in ((25.7, 9.4), (31.3, 8.0)):
        b.box((x, 11, (z + 11.8) / 2), (.14, .14, 11.8 - z), "black_metal", 0, .02)
    b.cyl((27.9, 11, 11.7), (29.1, 11, 11.7), .075, None, "grip", 12)
    grab("alley_east", 28.5, 11, 11.7)
    gantry(b, 36.5, 10.6, rz["boat"], 11.0)
    grab("roof_boathouse", 36.5, 10.6, 11.0)
    # boat hoist reaching over the street: the last hold before the drop
    b.box((44.5, 11.5, 9.6), (.34, .34, 3.2), "awning_yellow", 0, .04)
    b.box((44.5, 7.2, 10.9), (.26, 9.4, .30), "awning_yellow", 0, .04)
    b.cyl((44.5, 11.5, 11.8), (44.5, 3.4, 11.1), .025, None, "black_metal", 6)
    b.box((44.5, 11.5, 11.4), (.2, .2, .9), "awning_yellow", 0, .03)
    b.cyl((44.5, 4.4, 10.8), (44.5, 4.4, 8.3), .025, None, "black_metal", 6)
    b.cyl((44.5, 3.85, 8.2), (44.5, 4.95, 8.2), .085, None, "grip", 12)
    grab("hoist", 44.5, 4.4, 8.2)
    # balcony on the bakery and lower holds on the other awnings
    for tag, xx, fy in (("books", (-26, -21, -16), FY + .6), ("out", (-5, 0.5, 6), FY), ("bakery", (12, 17.5, 23), FY + .8), ("boat", (34, 39.5, 45), FY)):
        for i, x in enumerate(xx):
            grab("awning_%s_%d" % (tag, i), x, fy - 3.18, az)
    b.box((17.5, FY - .1, 4.95), (9, 1.8, .24), "concrete_dark", 0, .05)
    rail(b, (13.1, FY - .95), (21.9, FY - .95), 5.05)
    grab("balcony_bakery_0", 14.5, FY - .95, 6.12)
    grab("balcony_bakery_1", 20.5, FY - .95, 6.12)
    # holds under the cornices so every facade can be climbed to the roof
    for i, (x, y, z) in enumerate(((-37, FY - .45, 7.75), (-21, FY + .15, 8.75), (1, FY - .45, 8.15), (17.5, FY + .35, 9.35), (40, FY - .45, 7.95), (-34, FY + 2, 8.4), (-37, 24.4, 7.6), (0, 25.4, 8.1), (40, 24.4, 7.9))):
        grab("cornice_%d" % i, x, y, z)
        b.box((x, y, z), (1.6, .16, .12), "grip", 0, .03)
    for i, (x, y, z) in enumerate(((-37, 24.45, 4.2), (0, 25.45, 4.2), (40, 24.45, 4.2))):
        grab("back_%d" % i, x, y, z)
        b.box((x, y - .1, z), (1.6, .3, .12), "grip", 0, .03)
    # string lights across both alleys
    for x0, x1, y, z in ((-13, -8, 10.2, 5.4), (-13, -8, 15, 5.4), (26, 31, 10.4, 5.4), (26, 31, 15, 5.4)):
        pts = [V((x0 + (x1 - x0) * i / 8, y, z - .5 * math.sin(math.pi * i / 8))) for i in range(9)]
        b.pipe(pts, .012, "black_metal", 5)
        for q in pts[1:-1]:
            b.ball(q - UP * .08, .07, "lamp_string", 7, 5)
    b.make("RooftopRoute", c)

    # --- street furniture, one object per kind: single pieces (osb_street.py) take their place
    b = B(30)
    for x in (-58, -47.5, -27, -10.5, 9, 28.5, 50, 58):
        planter(b, x, 5.6 if x not in (-10.5, 28.5) else 7.5)
    for x in range(-60, 72, 12):
        planter(b, x + 4, -5.2, .14, 1.7, .7)
    b.make("StreetFurniture_Planters", c)
    b = B(30)
    for x in range(-62, 74, 4):
        if all(abs(x - k) > 3 for k in (-50, 20, 56)):
            b.box((x, -4.45, .55), (.26, .26, .85), "timber", 0, .05)
            b.box((x, -4.45, .92), (.28, .28, .07), "grip", 0, .02)
    b.make("StreetFurniture_Bollards", c)
    b = B(30)
    for x in range(-74, 94, 3):          # marina railing
        b.box((x, -9.7, .75), (.2, .2, 1.3), "timber_light", 0, .04)
    for z in (.62, 1.02, 1.36):
        b.box((8, -9.7, z), (168, .12, .13), "timber_light", 0, .03)
    b.make("StreetFurniture_Railing", c)
    b = B(30)
    for x in (-36, -4, 32, 64):          # benches
        for i in range(3):
            b.box((x, -8.35 + i * .16, .60), (2.0, .13, .05), "timber_light", 0, .015)
            b.box((x, -8.62, .78 + i * .14), (2.0, .04, .11), "timber_light", 0, .015)
        for s in (-.8, .8):
            b.box((x + s, -8.3, .36), (.07, .5, .46), "black_metal", 0, .02)
    b.make("StreetFurniture_Benches", c)
    b = B(31)
    for i, x in enumerate((-54, -32, -11, 13, 35, 62)):
        lamp(b, x, -4.9, 1)
        grab("lamp_%d" % i, x, -3.8, 4.5)
    for i, (x, y) in enumerate(((-52, 6), (54, 6), (-20, 48.5), (20, 48.5), (60, 48.5))):
        lamp(b, x, y, -1 if y < 10 else 1, i < 2)
        grab("lampN_%d" % i, x, y + (-1.1 if y < 10 else 1.1), 4.5)
    b.make("Lamps", c)

    # --- marina
    b = B(40)
    for x in (-40, 2, 44):
        b.box((x, -24, -.75), (3, 27, .24), "deck", 0, .03)
        for y in (-13, -20, -27, -34):
            for s in (-1.4, 1.4):
                b.cyl((x + s, y, -10), (x + s, y, .5), .16, None, "timber", 8)
        b.box((x, -11.3, -.4), (2.2, 3.4, .16), "deck", 0, .02, .30)
    b.make("Docks", c)
    for i, (x, y, L, hull, rz) in enumerate(((-34, -22, 9, "hull_white", 0), (-46, -27, 8, "hull_blue", 3.14), (8.5, -21, 9.5, "hull_blue", 0), (-4.5, -27, 8.5, "hull_white", 0),
                                             (50.5, -22, 10, "hull_white", 3.14), (37.5, -26, 8, "hull_blue", 0), (24, -46, 11, "hull_white", 1.1), (-22, -52, 10, "hull_white", 2.0), (70, -44, 9, "hull_blue", .6))):
        o = boat(60 + i, L, hull).make("NC_Boat_%d" % i, c)
        o.location, o.rotation_euler = (x, y, -1.15), (0, 0, rz)
    b = B(41)     # maintenance shed and crane in the east yard
    b.box((X1 + 25, 14, 3.2), (13, 17, 6.4), "house_blue", 0, .08)
    b.prism([(X1 + 17.7, 6.3), (X1 + 32.3, 6.3), (X1 + 25, 9.4)], 5, 23, "roof_grey", 'y')
    b.box((X1 + 18.4, 14, 2.4), (.2, 7, 4.6), "white", 0, .04)
    for i in range(6):
        b.box((X1 + 18.28, 14, .5 + i * .75), (.08, 6.8, .06), "steel", 0, .01)
    b.box((X1 + 18.2, 14, 5.6), (.14, 5, .8), "banner_blue", 0, .03)
    for i, (x, y) in enumerate(((9, -3), (12, -4), (9.5, 24), (30, 28))):
        b.box((X1 + x, y, .75), (1.7, 1.7, 1.5), "crate", i * .3, .05)
        b.box((X1 + x, y, .75), (1.76, 1.76, .16), "timber", i * .3, .03)
    b.box((X1 + 11, -3.4, 2.1), (1.4, 1.4, 1.2), "crate", .5, .05)
    b.make("MarinaYard", c)
    b = B(42)
    cx, cy = X1 + 10, 4
    b.box((cx, cy, .5), (2.2, 2.2, 1), "concrete_dark", 0, .08)
    b.box((cx, cy, 5), (.6, .6, 8), "awning_yellow", 0, .06)
    b.box((cx - 5, cy, 8.8), (14, .45, .55), "awning_yellow", 0, .06)
    b.box((cx + 1.7, cy, 8.3), (1.4, 1.1, 1.0), "concrete_dark", 0, .08)
    b.cyl((cx - 11, cy, 8.6), (cx - 11, cy, 6.2), .03, None, "black_metal", 6)
    b.cyl((cx - 11, cy - .7, 6.1), (cx - 11, cy + .7, 6.1), .085, None, "grip", 12)
    b.make("MarinaCrane", c)
    grab("crane", cx - 11, cy, 6.1)
    grab("crane_mid", cx - 5, cy, 8.45)

    # --- behind the shops: homes, garden, back street
    b = B(50)
    smoke = []
    for i, (x, w, wall, roof) in enumerate(((-52, 8, "house_cream", "roof_red"), (-38, 9, "house_blue", "roof_grey"), (-22, 8, "white", "roof_red"), (-4, 9, "house_cream", "roof_grey"),
                                            (14, 8, "shop_blue", "roof_red"), (32, 9, "house_cream", "roof_grey"), (52, 9, "house_blue", "roof_red"))):
        smoke.append(house(b, x, 41, KERB, w, 7, 4.6, wall, roof, True))
    b.box((4, 41.6, .06), (124, 14.4, .26), "grass", 0, .05)
    for x in (-52, -38, -22, -4, 14, 32, 52):
        b.box((x + 1, 35.6, .10), (1.6, 4.4, .24), "paving", 0, .03)
    for x in range(-50, 68, 7):
        b.box((x, 33.6, .55), (5.4, .5, .9), "leaf_c", 0, .12)
    for i, x in enumerate((-60, -30, 4, 38, 66)):
        house(b, x, 67 + (i % 2) * 2, ground(x, 66), 10, 8, 5, ("house_blue", "house_cream")[i % 2], ("roof_grey", "roof_red")[i % 2], True)
    b.make("Houses", c)
    for i in (0, 3, 5):
        empty("MARK_smoke_%d" % i, smoke[i], c)

    # --- treehouse
    tx, ty = TREEHOUSE
    tz = 10.35
    b = B(55)
    b.cyl((tx, ty, tz - 1), (tx, ty, tz + 1.4), 2.0, 1.45, "bark", 12)
    b.cyl((tx, ty, tz + 1.4), (tx + .2, ty, tz + 11), 1.45, .9, "bark", 12)
    for i in range(7):
        a = i * .9
        b.cyl((tx + 1.2 * math.cos(a), ty + 1.2 * math.sin(a), tz + .9), (tx + 3.3 * math.cos(a), ty + 3.3 * math.sin(a), tz - .5), .5, .18, "bark", 8)
    for i in range(6):
        a = i * 1.047 + .3
        b.cyl((tx, ty, tz + 7.5), (tx + 5 * math.cos(a), ty + 5 * math.sin(a), tz + 10.5), .5, .2, "bark", 8)
    pz = tz + 4.2
    b.cyl((tx, ty, pz - .2), (tx, ty, pz), 5.2, None, "deck", 12, False)
    for i in range(12):
        a, d = i * math.pi / 6, (i + 1) * math.pi / 6
        p, q = (tx + 5 * math.cos(a), ty + 5 * math.sin(a)), (tx + 5 * math.cos(d), ty + 5 * math.sin(d))
        b.cyl((tx + 1.3 * math.cos(a), ty + 1.3 * math.sin(a), pz - 2.2), (tx + 4.4 * math.cos(a), ty + 4.4 * math.sin(a), pz - .2), .12, None, "timber", 7)
        if i != 7:
            rail(b, p, q, pz, 1.3, .95, 2, "timber_light", "timber")
    b.box((tx + 1.6, ty + 2.2, pz + 1.3), (4.2, 3.4, 2.6), "cedar", 0, .06)
    b.prism([(ty + .1, pz + 2.5), (ty + 4.3, pz + 2.5), (ty + 2.2, pz + 4.3)], tx - .9, tx + 4.1, "roof_red")
    b.box((tx + 1.2, ty + .46, pz + 1.0), (1.1, .1, 2.0), "timber", 0, .03)
    b.box((tx + 2.8, ty + .46, pz + 1.5), (1.0, .1, .9), "lamp_white", 0, .03)
    # stairs from the clearing
    a = 7.5 * math.pi / 6
    foot, top = V((tx + 12.0 * math.cos(a), ty + 12.0 * math.sin(a), tz)), V((tx + 5.0 * math.cos(a), ty + 5.0 * math.sin(a), pz))
    n = 17
    for i in range(n):
        q = foot.lerp(top, (i + .5) / n)
        b.box((q.x, q.y, q.z), (.62, 1.7, .10), "timber_light", a, .02)
    side = V((-math.sin(a), math.cos(a), 0)) * .9
    for s in (-1, 1):
        b.cyl(foot + side * s, top + side * s, .09, None, "timber", 7)
        b.cyl(foot + side * s + UP * .9, top + side * s + UP * .9, .05, None, "timber_light", 7)
    # tool bench
    b.box((tx - 9, ty + 3.5, tz + .8), (2.8, .9, .1), "timber_light", .5, .02)
    for sx in (-1.2, 1.2):
        b.box((tx - 9 + sx * math.cos(.5), ty + 3.5 + sx * math.sin(.5), tz + .35), (.12, .7, .9), "timber", .5, .02)
    b.box((tx - 9.25, ty + 3.95, tz + 1.6), (2.8, .08, 1.3), "timber", .5, .02)
    b.make("Treehouse", c)
    ramp = B(1)     # smooth invisible ramp so the stairs are easy to run up
    d = V((math.cos(a), math.sin(a), 0))
    f2, t2 = foot + d * .5 - UP * .1, top - d * .2 + UP * .06
    ramp.add([f2 - side, f2 + side, t2 + side, t2 - side, f2 - side - UP * .4, f2 + side - UP * .4, t2 + side - UP * .4, t2 - side - UP * .4],
             [[0, 1, 2, 3], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], "deck")
    ramp.make("COL_StairRamp", c)
    b = B(56)
    for i in range(7):
        a2 = i * .9
        r = 5.2 if i else 0
        b.leaves((tx + r * math.cos(a2), ty + r * math.sin(a2), tz + 11.5 + (i % 2) * 1.2), (3.4, 3.4, 2.2), 120, LEAF, 1.05)
    b.leaves((tx, ty, tz + 14), (4, 4, 2.4), 140, LEAF, 1.05)
    b.make("NC_TreehouseLeaves", c)

    # --- trees: hillside, street and a branch route beside the track
    pines = [conifer(70 + i, h).make("NC_Pine_%d" % i, c) for i, h in enumerate((11, 14, 9, 17))]
    trunks = B(77)
    first = [True] * 4
    placed = []

    def pine(x, y, k=None):
        k = rng.randrange(4) if k is None else k
        s = rng.uniform(.85, 1.2)
        z = ground(x, y) - .1
        if first[k]:
            o = pines[k]
            first[k] = False
        else:
            o = bpy.data.objects.new("NC_Pine_%d_%d" % (k, len(placed)), pines[k].data)
            c.objects.link(o)
        o.location, o.rotation_euler, o.scale = (x, y, z), (0, 0, rng.uniform(0, 6.28)), (s, s, s)
        trunks.cyl((x, y, z), (x, y, z + 5), .4, None, "bark", 6)
        placed.append((x, y))
    tries = 0
    while len(placed) < 150 and tries < 6000:
        tries += 1
        x, y = rng.uniform(-135, 118), rng.uniform(63, 138)
        if rng.random() < .25:
            x, y = rng.uniform(-135, -79), rng.uniform(2, 64)
        if min(math.hypot(x - p.x, y - p.y) for p in TRAIL) < 4.6 or math.hypot(x - tx, y - ty) < 15 or (y < 74 and min(abs(x - k) for k in (-60, -30, 4, 38, 66)) < 8):
            continue
        if any(math.hypot(x - a, y - q) < 4.2 for a, q in placed):
            continue
        # keep the view from the street to the treehouse open
        if -46 < x < -26 and 70 < y < 92:
            continue
        pine(x, y)
    for x, y in ((-10.5, 30), (28.5, 30), (-60, 30), (62, 32), (64, 22), (-61, 20), (57, 16), (72, 44), (-24, 30), (12, 30.5)):
        pine(x, y, rng.choice((0, 2)))
    # tall cedars behind the shops and at the end of the street: the skyline above the roofs
    cedars = [big_cedar(170 + i, h).make("NC_Cedar_%d" % i, c) for i, h in enumerate((29, 23))]
    for i, (x, y) in enumerate(((-27, 29.5), (-17.5, 28.5), (-6, 30), (3.5, 28.5), (19, 29), (27.5, 27.5), (37, 29.5), (47.5, 28), (54, 21), (66, 8.2), (73, 10.5), (62, 15), (71, 21), (104, -6.6), (113, -7), (-34, 28.5), (-46, 29))):
        k = i % 2
        o = cedars[k] if i < 2 else bpy.data.objects.new("NC_Cedar_%d_%d" % (k, i), cedars[k].data)
        if i >= 2:
            c.objects.link(o)
        s = .88 + .24 * ((i * 7) % 5) / 4
        o.location, o.rotation_euler, o.scale = (x, y, KERB), (0, 0, i * 1.3), (s, s, s)
        trunks.cyl((x, y, 0), (x, y, 5), .45, None, "bark", 7)
    trunks.make("COL_Trunks", c)
    trees = [street_tree(80 + i).make("NC_Tree_%d" % i, c) for i in range(3)]
    tr = B(78)
    spots = [(-55.5, 7), (-49, 6.6), (51, 6.8), (57.5, 8), (-42, -6), (-20, -6), (2, -6), (24, -6), (46, -6), (70, -6), (-30, 49), (6, 49), (42, 49), (-66, -5.5), (-59, 11), (62, 12)]
    for i, (x, y) in enumerate(spots):
        k = i % 3
        o = trees[k] if i < 3 else bpy.data.objects.new("NC_Tree_%d_%d" % (k, i), trees[k].data)
        if i >= 3:
            c.objects.link(o)
        s = rng.uniform(.88, 1.08)
        o.location, o.rotation_euler, o.scale = (x, y, KERB), (0, 0, rng.uniform(0, 6.28)), (s, s, s)
        tr.cyl((x, y, 0), (x, y, 3), .2, None, "bark", 6)
        if 4 <= i <= 9:                  # limb over the pavement, usable as a hold
            grab("tree_%d" % i, x, y + .9, 3.7)
    tr.make("COL_TreeTrunks", c)
    b = B(79)
    for i in range(4, 10):
        x, y = spots[i]
        b.cyl((x, y - .1, 3.3), (x, y + 1.7, 3.85), .10, .05, "bark", 8)
        b.leaves((x, y + 1.9, 4.0), (.5, .5, .35), 22, LEAF, .4)
    b.make("NC_BranchHolds_Street", c)
    dice, b = b.r, B(79)
    b.r = dice                                   # the same run of random numbers as before the split
    # big cedars with branch holds along the track
    for i, (x, y) in enumerate(((-75, 58.5), (-84.5, 70), (-73.5, 80), (-61, 91.5), (-50, 84))):
        z = ground(x, y)
        near = min(TRAIL, key=lambda p: math.hypot(x - p.x, y - p.y))
        d = V((near.x - x, near.y - y, 0)).normalized()
        b.cyl((x, y, z - .5), (x, y, z + 9), .55, .3, "bark", 10)
        tip = V((x, y, z + 4.2)) + d * 4.4
        b.cyl((x, y, z + 4.0), tip, .20, .10, "bark", 8)
        b.leaves(tip + d * .3 + UP * .15, (.9, .9, .5), 34, LEAF, .55)
        for j in range(5):
            aa = j * 1.26 + i
            b.leaves((x + 1.7 * math.cos(aa), y + 1.7 * math.sin(aa), z + 7.5 + .8 * (j % 2)), (1.7, 1.7, 1.1), 60, LEAF, .7)
        b.leaves((x, y, z + 9.4), (1.8, 1.8, 1.3), 70, LEAF, .7)
        h = V((x, y, z + 4.15)) + d * 3.3
        grab("cedar_%d" % i, h.x, h.y, h.z)
    b.make("NC_BranchHolds", c)

    # --- the country around, the bay, and what makes the town look lived in
    trees = W.build(c, pines, placed)

    # --- gameplay markers
    for i, p in enumerate(loop):
        empty("LOOP_%03d" % i, (p[0], p[1], .05), c)
    for i, p in enumerate(TRAIL):
        empty("TRAIL_%03d" % i, p, c)
    for n, p in {"spawn_cart": (-54.5, .9, .3), "spawn_player": (-60.5, 3.0, .2), "parking": (X1 + 17.8, 33, .1), "landing": (56, 0, .1),
                 "treehouse": (tx - 2, ty - 3, pz + .1), "blower": (-26.5, 6.6, .5), "stunt_look": (-34, 6, 4)}.items():
        empty("MARK_" + n, p, c)
    P = []
    P += [("Table", -44, 7.2), ("Table", -40.6, 7.4), ("Table", -37, 7.2), ("Umbrella", -47.4, 7.6), ("Chair", -44.9, 7.2), ("Chair", -43.1, 7.2), ("Chair", -41.5, 7.4), ("Chair", -39.7, 7.4), ("Chair", -37.9, 7.2), ("Chair", -36.1, 7.2)]
    P += [("Cone", x, 3.2) for x in (-20, -18, -16)] + [("Cone", X1 + 8, y) for y in (12, 14, 16)] + [("Cone", 52, 4.8), ("Cone", 53.2, 4.8)]
    P += [("Crate", 13, 7), ("Crate", 14, 7.1), ("Crate", 15, 7), ("Crate", 13.5, 7.05, .6), ("Crate", 14.5, 7.05, .6), ("Crate", 14, 7.05, 1.1)]
    P += [("Box", 33, 7.2), ("Box", 33.7, 7.3), ("Box", 33.3, 7.2, .5), ("Box", X1 + 12, 19), ("Box", X1 + 12.6, 19.2), ("Box", X1 + 12.3, 19.1, .5), ("Box", X1 + 12.3, 19.1, .95)]
    P += [("Bucket", -14.8, 7.6), ("Bucket", 25, 7.6), ("Bucket", X1 + 11, 22), ("Bin", -28.5, 5.2), ("Bin", 10.5, 5.2), ("Bin", 49, 5.2), ("Bin", -8, -8.6), ("Bin", 36, -8.6)]
    P += [("Sign", -33.5, 5.0), ("Sign", 4, 5.0), ("Sign", 29.5, 6), ("Umbrella", 3, 7.6), ("Table", 1, 7.4), ("Chair", 0, 7.4), ("Chair", 2, 7.4)]
    P += [("Apple", 16 + .25 * i, 6.4 + .2 * (i % 3), 0) for i in range(8)] + [("Banana", -41 + .3 * i, 7.35, .8) for i in range(3)] + [("Banana", 1, 7.4, .8), ("Banana", tx - 3, ty - 2.4, pz), ("Banana", -17.5, 14.5, 8.9), ("Banana", 13, 15.5, 9.5)]
    P += [("Chair", -40, 14, 7.85), ("Bucket", -2, 11.5, 8.3), ("Box", 18, 15, 9.5), ("Box", 18.5, 15.1, 9.5), ("Chair", tx + 2.5, ty - 2, pz), ("Bucket", tx - 7, ty + 4.5, tz)]
    # boardwalk, along the railing: something to tidy for the three people who live there
    P += [("Chair", -53.4, -8.7), ("Bucket", -52.3, -8.9), ("Crate", -51.1, -8.7)]                              # fishing spot
    P += [("Table", 18.7, -8.6), ("Chair", 17.6, -8.6), ("Banana", 18.7, -8.6, .8)]                             # snack
    P += [("Box", 67.5, -8.7), ("Box", 68.2, -8.6), ("Box", 67.8, -8.7, .5), ("Cone", 69.3, -8.6)]              # parcels
    for i, p in enumerate(P):
        empty("PROP_%s_%03d" % (p[0], i), (p[1], p[2], (p[3] if len(p) > 3 else KERB) + .03), c)
    for i, (k, x, y) in enumerate((("PersonA", -52, -6.8), ("PersonB", -24, -7), ("PersonC", -2, 6.6), ("PersonA", 18, -7.2), ("PersonC", 29, 6.4), ("PersonB", 42, -6.8), ("PersonA", 60, 6.4),
                                   ("PersonC", 66, -7), ("PersonB", -33, 6.2), ("PersonB", X1 + 14, 10))):
        empty("NPC_%s_%03d" % (k, i), (x, y, KERB + .03), c)
    export(c, "Level.fbx", True)
    return {"grips": len(grips), "faces": sum(len(o.data.polygons) for o in c.objects if o.type == 'MESH'), "objects": len(c.objects), "pines": len(placed), "far trees": trees}
