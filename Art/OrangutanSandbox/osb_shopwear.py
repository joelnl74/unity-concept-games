"""What the shops sell: nine things to wear and three loose things, with their pictures. None of it is found in town.

Every item is a model file of its own (FILES). The pieces follow the rules of osb_wear.py: the origin is the part of the body that
carries it, front to -Y, and clothes are fitted to the real coat with rays, so after a change of the body run this again.
Set OSB_WEAR_SHOTS to a folder to get pictures of everything on the finished body as well.
"""
import math
import os

import bpy
import numpy as np
from mathutils import Matrix

import osb_actors as A
import osb_cap as C
import osb_wear as W
from osb_core import B, PALETTE, ROOT, V, collection, export
from osb_wear import CHEST, HC, HEAD, curve, lathe, moved, pillow, ribbon

for name, look in {
    "knit_a": ("E8622C", .95), "knit_b": ("FFF0D0", .95), "silk_black": ("2B2D3A", .45), "silk_red": ("C93142", .5), "chef_white": ("FFFBF2", .85), "chef_band": ("F0E6D2", .85),
    "crown_gold": ("FFC83A", .25, .6), "gem_red": ("E0263C", .15), "gem_blue": ("2C7BE0", .15), "heart_frame": ("F0457F", .35), "heart_lens": ("FF9CC0", .15),
    "scarf_a": ("2F7F8C", .95), "scarf_b": ("FFE3A8", .95), "cape_out": ("D8263A", .75), "cape_in": ("FFC433", .8),
    "boot": ("FFCB2E", .3), "boot_sole": ("E8E2D0", .6), "boot_dark": ("D89A12", .4), "bread": ("D9923F", .85), "bread_light": ("F4CB85", .9), "buoy_red": ("F0542C", .5), "buoy_white": ("FFFBF0", .5), "buoy_rope": ("E3C48A", .9),
    "cover": ("2F6FB5", .7), "cover_gold": ("FFC94A", .5),
}.items():
    PALETTE.setdefault(name, look)


def turned(b, rows, m_of, n=72, inside=None):
    """Turned round z like lathe, but rows are (r(t), z(t)) functions; m_of(row) names the material above that row."""
    grid = [[V((r(t) * math.sin(t), -r(t) * math.cos(t), z(t))) for t in (2 * math.pi * j / n for j in range(n))] for r, z in rows]
    o = len(b.v)
    b.add([p for row in grid for p in row], [], "white", True)
    for q in range(len(rows) - 1):
        mat = b.mi(m_of(q))
        for j in range(n):
            b.f.append([o + q * n + j, o + q * n + (j + 1) % n, o + (q + 1) * n + (j + 1) % n, o + (q + 1) * n + j])
            b.m.append(mat)
            b.s.append(True)


# ------------------------------------------------------------ head
def beanie(c):
    b = B(31)
    R, H, rows = .190, .180, 16
    rib = lambda t: .0035 * math.cos(28 * t)
    dome = []
    for i in range(rows + 1):
        a = i / rows * math.pi / 2
        r, z = R * math.cos(a) ** .72 + .001, .030 + (H - .030) * math.sin(a) ** .9
        dome.append((lambda t, r=r, k=math.cos(a) ** .5: r + rib(t) * k, lambda t, z=z: z))
    turned(b, dome, lambda q: "knit_b" if q in (4, 5, 8) else "knit_a", 112)
    first = len(b.f)
    lathe(b, [((R - .010) * math.cos(a) ** .72, .020 + (H - .035) * math.sin(a) ** .9) for a in (math.pi / 2 * i / 7 for i in range(7))] + [(.001, H - .015)], "knit_a", 32)
    b.lining(first)
    cuff = [(R - .012, -.012), (R + .004, -.016), (R + .013, -.004), (R + .015, .020), (R + .013, .044), (R + .003, .054), (R - .012, .050), (R - .012, -.012)]      # closed on the inside, too
    turned(b, [(lambda t, r=r: r + rib(t) * .9, lambda t, z=z: z) for r, z in cuff], lambda q: "knit_b", 112)
    b.ball((0, 0, H + .038), (.052, .052, .048), "knit_b", 18, 12, .10)
    b.make("KnitBeanie", c)


def top_hat(c):
    b = B(32)
    R, H = .176, .235
    side = [(R + .008, .0), (R + .002, .02), (R - .006, .09), (R - .004, .16), (R + .012, H - .012), (R + .008, H), (R - .03, H + .004), (.001, H + .005)]
    lathe(b, [(r, z) for r, z in side], "silk_black", 48)
    first = len(b.f)
    lathe(b, [(R - .002, .0), (R - .014, .09), (R - .004, H - .02), (.001, H - .012)], "silk_red", 36)
    b.lining(first)
    curl = lambda t, r: .030 * max(0, (r - R) / .062) ** 2 * math.sin(t) ** 2
    lathe(b, [(R - .006, .004), (R + .02, .003), (R + .045, .004), (R + .062, .010), (R + .067, .004), (R + .062, -.004), (R + .03, -.008), (R - .006, -.006)], "silk_black", 48, curl)
    lathe(b, [(R - .004, .010), (R + .010, .012), (R + .008, .034), (R + .004, .056), (R - .008, .058)], "silk_red", 48)
    b.make("TopHat", c)


def chef_hat(c):
    b = B(33)
    R = .180
    lathe(b, [(R - .008, -.004), (R + .006, -.006), (R + .010, .0), (R + .008, .040), (R + .006, .078), (R - .006, .084)], "chef_band", 48)
    lobes = lambda t: math.cos(9 * t)
    prof = [(R - .004, .078, 0), (R + .030, .100, .5), (R + .058, .140, 1), (R + .052, .185, 1), (R + .015, .222, .9), (R - .05, .240, .6), (R - .11, .238, .3), (.001, .232, 0)]
    turned(b, [(lambda t, r=r, k=k: r + .013 * k * lobes(t), lambda t, z=z, k=k: z + .005 * k * lobes(t)) for r, z, k in prof], lambda q: "chef_white", 108)
    first = len(b.f)
    lathe(b, [(R - .010, .0), (R - .010, .08), (R - .02, .15), (.001, .19)], "chef_band", 32)
    b.lining(first)
    b.make("ChefHat", c)


def crown(c):
    b = B(34)
    R, n, k = .186, 96, 8
    def tip(t):                                     # pointed, the front one a little higher
        s = abs(((t * k / (2 * math.pi)) % 1) - .5) * 2         # 1 in the middle of a point
        return .052 + (.070 + .018 * max(0, math.cos(t)) ** 8) * s ** 1.3
    low = lambda t: 0
    turned(b, [(lambda t: R, low), (lambda t: R + .012, low), (lambda t: R + .014 + .10 * tip(t) * .3, tip), (lambda t: R + .004 + .10 * tip(t) * .3, tip), (lambda t: R, low)], lambda q: "crown_gold", n)
    for z, r in ((.004, .0085), (.036, .006)):
        b.ring((0, 0, z), (0, 0, 1), R + .010, r, "crown_gold", 48, 8)
    for i in range(k):
        t = 2 * math.pi * (i + 0) / k
        p = V((math.sin(t), -math.cos(t), 0))
        b.ball(p * (R + .016 + .03 * tip(t)) + V((0, 0, tip(t) + .006)), (.013, .013, .013), "crown_gold", 10, 8)
        b.ball(p * (R + .017) + V((0, 0, .062)), (.012, .012, .016), "gem_red" if i % 2 == 0 else "gem_blue", 8, 6)
    b.make("GoldCrown", c)


# ------------------------------------------------------------ eyes
def heart(k=1.0, n=40):
    out = []
    for i in range(n):
        t = 2 * math.pi * i / n
        out.append((.054 * k * math.sin(t) ** 3, .0034 * k * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))))
    return out


def heart_glasses(c):
    b = B(35)
    for s in (-1, 1):
        o = len(b.v)
        line = [(V((x, -.002, z + .002)), V((0, -1, 0))) for x, z in heart()]
        C.tube(b, line + line[:1], .0078, "heart_frame", 8, 1.0, False)
        flat = [V((x, -.003, z + .002)) for x, z in heart(.96)]
        back = [p + V((0, .003, 0)) for p in flat]
        m, first = len(flat), len(b.f)
        b.add(flat + back + [V((0, -.010, .002)), V((0, .002, .002))], [[(i + 1) % m, i, 2 * m] for i in range(m)] + [[m + i, m + (i + 1) % m, 2 * m + 1] for i in range(m)], "heart_lens", True)
        C.keep(b, first)
        moved(b, o, W.lens_frame(s))
    b.box(HC - HEAD + V((0, -.194, .054)), (.032, .012, .012), "heart_frame", 0, .005)
    W.arms(b, "heart_frame")
    b.make("HeartGlasses", c)


# ------------------------------------------------------------ chest
def around(coat, z, off, n=48, dip=0.0, wide=.150):
    """A line round the neck: points and the way out. dip lowers the front, wide keeps it close at the shoulders."""
    out = []
    for i in range(n + 1):
        t = 2 * math.pi * i / n
        d = V((math.sin(t), -math.cos(t), 0))
        zz = z - dip * max(0, math.cos(t)) ** 1.5
        r = min(max(coat.out(V((0, 0, zz)), d), .09), wide / max(abs(d.x), .35))
        out.append([r, zz, d])
    rs = [q[0] for q in out[:-1]]
    for _ in range(6):
        rs = [(rs[i - 1] + 2 * rs[i] + rs[(i + 1) % n]) / 4 for i in range(n)]
    return [(q[2] * (rs[i % n] + off) + V((0, 0, q[1])), q[2]) for i, q in enumerate(out)]


def bow_tie(c, coat):
    b = B(36)
    ring = around(coat, .862, .004, 48, .060, .128)
    ribbon(b, ring, .012, .004, "silk_red")
    p, n = ring[0][0] + V((0, -.018, -.002)), V((0, -1, 0))
    for s in (-1, 1):
        rows = []
        for i in range(9):
            u = i / 8
            h = .018 + .040 * math.sin(min(1, u * 1.15) * math.pi / 2) ** 1.4
            th = .010 + .016 * math.sin(u * math.pi) ** .8
            rows.append([p + V((s * (.012 + .100 * u), -th * math.cos(a) - .004, h * math.sin(a) * (1 + .06 * math.cos(3 * a)))) for a in (2 * math.pi * j / 20 for j in range(21))])
        C.sheet(b, rows, "silk_red", s > 0)
        b.add([sum(rows[-1][:-1], V((0, 0, 0))) / 20 + V((s * .002, 0, 0))] + rows[-1][:-1], [[0, 1 + j, 1 + (j + 1) % 20] for j in range(20)], "silk_red", True)
        for q in (-.018, .018):
            b.ball(p + V((s * .070, -.027, q)), (.008, .004, .008), "wear_cream", 8, 6)
    pillow(b, p + V((0, -.010, 0)), (.036, .036, .046), "silk_red", .5, 16, 10)
    b.make("BowTie", c, None, CHEST)


def scarf(c, coat):
    b = B(37)
    ring = around(coat, .872, .010, 72, .055, .150)
    parts = 12
    for i in range(parts):                          # stripes
        piece = ring[i * 6:(i + 1) * 6 + 1]
        C.tube(b, [(q, n) for q, n in piece], .034, "scarf_a" if i % 2 else "scarf_b", 12, 1.25)
    for s, length, lean in ((1, .27, .05), (-1, .19, .02)):
        x0 = s * .036
        cells = 6
        line = []
        for i in range(cells * 3 + 1):
            u = i / (cells * 3)
            z = .800 - length * u
            x = x0 + s * lean * u
            r = coat.out(V((x, 0, z)), V((0, -1, 0)))
            line.append([x, r + .018, z])
        for _ in range(4):
            for i in range(1, len(line) - 1):
                line[i][1] = max(line[i][1], (line[i - 1][1] + line[i + 1][1]) / 2)
        pts = [(V((x, -r, z)), V((0, -1, 0))) for x, r, z in line]
        for i in range(cells):
            ribbon(b, pts[i * 3:i * 3 + 4], .038, .011, "scarf_a" if i % 2 else "scarf_b")
        for k in range(5):
            q = pts[-1][0] + V((-.030 + .015 * k, 0, 0))
            C.tube(b, [(q, V((0, -1, 0))), (q + V((0, .002, -.022)), V((0, -1, 0))), (q + V((.002, .0, -.040)), V((0, -1, 0)))], .0048, "scarf_b", 5, 1.0)
    pillow(b, V((.004, -coat.out(V((0, 0, .805)), V((0, -1, 0))) - .036, .806)), (.092, .056, .072), "scarf_a", .6, 18, 12)
    b.make("StripedScarf", c, None, CHEST)


def cape(c, coat):
    b = B(38)
    cols, rows, top, low = 32, 20, .860, .270
    grid = []
    hold = np.zeros(cols + 1)
    for i in range(rows + 1):
        v = i / rows
        z = top - (top - low) * v
        row = []
        for j in range(cols + 1):
            u = 2 * j / cols - 1
            t = math.pi - u * (1.42 + .10 * v)      # behind, round to the shoulders
            d = V((math.sin(t), -math.cos(t), 0))
            r = coat.out(V((0, 0, max(z, .40))), d) + .022 + .05 * v ** 1.5
            half = abs(d.x)
            if abs(u) > .55 and .45 < z < .80:      # inside of the hanging arms
                r = min(r, (.175 + .02 * v) / max(half, .2))
            hold[j] = max(hold[j] - .004, r)
            row.append((hold[j] + .012 * v * math.cos(9 * u * math.pi / 2), d, z))
        grid.append(row)
    r = np.array([[q[0] for q in row] for row in grid])
    for _ in range(5):
        pad = np.pad(r, 1, mode='edge')
        r = (pad[:-2, 1:-1] + pad[2:, 1:-1] + pad[1:-1, :-2] + pad[1:-1, 2:] + 2 * r) / 6
    def sheet(off):
        return [[q[1] * (r[i][j] + off) + V((0, 0, q[2])) for j, q in enumerate(row)] for i, row in enumerate(grid)]
    out, inn = sheet(.0), sheet(-.009)
    C.sheet(b, out, "cape_out")
    C.sheet(b, inn, "cape_in", True)
    rim = [row[0] for row in out] + out[-1][1:-1] + [row[-1] for row in out[::-1]]
    C.tube(b, [(p, V((0, 1, .2))) for p in rim], .0085, "cape_in", 6, 1.0)
    ring = around(coat, .872, .012, 48, .055, .155)
    C.tube(b, ring, .020, "cape_out", 10, 1.4, False)
    p = ring[0][0]
    for s in (-1, 1):
        b.ball(p + V((s * .036, -.016, .002)), (.022, .012, .022), "crown_gold", 14, 8)
    C.tube(b, [(p + V((x, -.026 - .004 * math.cos(x * 40), -.012 * math.cos(x * 43))), V((0, -1, 0))) for x in (-.036, -.018, 0, .018, .036)], .006, "crown_gold", 6)
    b.make("HeroCape", c, None, CHEST)


# ------------------------------------------------------------ feet
def boot(c, s):
    """Foot space as in osb_wear.shoe."""
    def place(x, y, z):
        return V((-s * x, -z, y))
    b = B(39)
    k = A.Soft((-.13, -.11, -.14), (.13, .13, .26), .0065)
    up = k.tube([(0, .110, .000), (0, .02, -.002), (0, -.040, -.030)], (.069, .062, .056), .014)
    for x in (.034, -.002, -.040):
        up = A.soft_min(up, k.tube([(x * .5, -.044, -.024), (x * 1.10, -.044, .152)], (.050, .047)), .024)
    up = A.soft_min(up, k.tube([(0, .010, .020), (.003, -.030, .110)], (.052, .046)), .028)
    up = -A.soft_min(-up, k.p[..., 1] + .070, .006)
    up = -A.soft_min(-up, .108 - k.p[..., 1], .004)
    k.skin(b, up, "boot", place, 2400)
    n, line = 40, []
    for i in range(n):
        t = 2 * math.pi * i / n
        zz = math.cos(t)
        half = .070 + .026 * np.clip((zz + .35) / 1.1, 0, 1) if zz > -.35 else .070
        line.append((half * math.copysign(abs(math.sin(t)) ** .72, math.sin(t)) - .004, .054 + .153 * math.copysign(abs(zz) ** .86, zz)))
    rows = ((.93, -.085), (1.0, -.079), (1.03, -.066), (1.0, -.056), (.93, -.052))
    b.add([place(x * f, y, .054 + (z - .054) * f) for f, y in rows for x, z in line],
          [[r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i] for r in range(len(rows) - 1) for i in range(n)] + [list(range(n)), [(len(rows) - 1) * n + i for i in range(n)]], "boot_sole", True)
    b.ring(place(0, .108, 0), (0, 0, 1), .066, .0095, "boot_dark", 28, 8)
    b.ring(place(0, .078, 0), (0, 0, 1), .069, .0045, "boot_dark", 28, 6)
    b.box(place(0, .085, -.072), (.022, .012, .052), "boot_dark", 0, .005)
    b.make("RainBoot" + ("L" if s > 0 else "R"), c)


# ------------------------------------------------------------ loose things, standing on the ground at the origin
def book(c):
    b = B(41)
    w, d, h = .20, .27, .055
    b.box((.004, 0, h / 2), (w - .014, d - .020, h - .014), "page", 0, .003)
    for z in (.004, h - .004):
        b.box((0, 0, z), (w, d, .009), "cover", 0, .003)
    b.box((-w / 2 + .002, 0, h / 2), (.012, d, h), "cover", 0, .005)
    b.box((.006, .03, h + .001), (.110, .090, .003), "cover_gold", 0, .001)
    b.box((.006, -.085, h + .001), (.110, .018, .003), "cover_gold", 0, .001)
    b.make("Book", c)


def bread(c):
    b = B(42)
    pts = 14
    line = [(V((0, -.21 + .42 * i / pts, .048)), V((0, 0, 1))) for i in range(pts + 1)]
    n, vs = 16, []
    for i, (p, _) in enumerate(line):
        u = 2 * i / pts - 1
        r = .054 * max(.05, 1 - abs(u) ** 3.2) ** .5
        vs += [p + V((r * math.cos(a), 0, r * .88 * math.sin(a))) for a in (2 * math.pi * j / n for j in range(n))]
    b.add(vs, [[i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j] for i in range(pts) for j in range(n)] + [list(range(n))[::-1], [pts * n + j for j in range(n)]], "bread", True)
    for y in (-.13, -.065, 0, .065, .13):
        C.tube(b, [(V((x, y + x * .55, .048 + .0475 * math.sqrt(max(.05, 1 - (x / .054) ** 2)))), V((0, 0, 1))) for x in (-.034, -.017, 0, .017, .034)], .010, "bread_light", 6, .6)
    b.make("Bread", c)


def life_ring(c):
    b = B(43)
    R, r, n, k = .215, .062, 48, 12
    first = [V(((R + r * math.cos(q)) * math.cos(t), (R + r * math.cos(q)) * math.sin(t), r + r * math.sin(q))) for t in (2 * math.pi * i / n for i in range(n)) for q in (2 * math.pi * j / k for j in range(k))]
    o = len(b.v)
    b.add(first, [], "buoy_red", True)
    for i in range(n):
        m = b.mi("buoy_white" if (i // 6) % 2 else "buoy_red")
        for j in range(k):
            b.f.append([o + i * k + j, o + ((i + 1) % n) * k + j, o + ((i + 1) % n) * k + (j + 1) % k, o + i * k + (j + 1) % k])
            b.m.append(m)
            b.s.append(True)
    rope = []
    for i in range(65):
        t = 2 * math.pi * i / 64
        q = R + r + .004 + .022 * abs(math.sin(2 * t))
        rope.append((V((q * math.cos(t), q * math.sin(t), r)), V((0, 0, 1))))
    C.tube(b, rope, .0085, "buoy_rope", 6, 1.0, False)
    b.make("LifeRing", c)


# ------------------------------------------------------------ all together
W.HATS.update({"KnitBeanie": .012, "TopHat": .020, "ChefHat": .010, "GoldCrown": .045})
W.CARRIER.update({"HeartGlasses": HEAD, "BowTie": CHEST, "StripedScarf": CHEST, "HeroCape": CHEST, "RainBootL": V((.115, 0, A.ANKLE)), "RainBootR": V((-.115, 0, A.ANKLE))})
ITEMS = {                                           # objects, eye, middle, width
    "KnitBeanie": (("KnitBeanie",), (-.75, -1.25, .50), (0, 0, .095), .56),
    "TopHat": (("TopHat",), (-.75, -1.25, .50), (0, 0, .110), .66),
    "ChefHat": (("ChefHat",), (-.75, -1.25, .50), (0, 0, .115), .62),
    "GoldCrown": (("GoldCrown",), (-.75, -1.25, .62), (0, 0, .060), .56),
    "HeartGlasses": (("HeartGlasses",), (-.55, -1.3, .30), None, .42),
    "BowTie": (("BowTie",), (-.35, -1.4, .20), (0, -.16, .800), .42),
    "StripedScarf": (("StripedScarf",), (-.45, -1.4, .35), (0, -.08, .730), .62),
    "HeroCape": (("HeroCape",), (.75, 1.3, .30), (0, .04, .570), .84),
    "RainBoots": (("RainBootL", "RainBootR"), (-.95, -1.1, .75), (0, -.03, .100), .54),
    "Book": (("Book",), (-.75, -1.0, 1.0), (0, 0, .03), .40),
    "Bread": (("Bread",), (-1.1, -.8, .9), (0, 0, .05), .50),
    "LifeRing": (("LifeRing",), (-.5, -1.0, 1.3), (0, 0, .06), .70),
}
FILES = {n: [n] for n in ("KnitBeanie", "TopHat", "ChefHat", "GoldCrown", "HeartGlasses", "BowTie", "StripedScarf", "HeroCape", "Book", "Bread", "LifeRing")}
FILES["RainBoots"] = ["RainBootL", "RainBootR"]
LOOKS = {"beanie_scarf": (("KnitBeanie", "StripedScarf", "HeadGlasses"), ("HeadCrown",)), "tophat_bow": (("TopHat", "BowTie", "HeadGlasses"), ("HeadCrown",)),
         "chef_boots": (("ChefHat", "RainBootL", "RainBootR", "HeadGlasses"), ("HeadCrown", "FootL", "FootR")), "crown_cape_heart": (("GoldCrown", "HeroCape", "HeartGlasses"), ())}


def pictures():
    icons = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "UI", "Icons")
    shots = os.environ.get("OSB_WEAR_SHOTS")
    bpy.context.view_layer.update()
    if not os.environ.get("OSB_WEAR_NOICONS"):
        for name, (parts, eye, at, wide) in ITEMS.items():
            for p in parts:
                if p in W.CARRIER:
                    W.dress(p)
            if name == "RainBoots":
                bpy.data.objects["RainBootL"].matrix_world = Matrix.Translation((.095, .02, .085)) @ Matrix.Rotation(-.12, 4, 'Z')
                bpy.data.objects["RainBootR"].matrix_world = Matrix.Translation((-.095, -.04, .085)) @ Matrix.Rotation(.10, 4, 'Z')
            middle = V(at) if at else HC + V((0, -.12, .045))
            C.only(*parts)
            C.studio(middle + V(eye), middle, (320, 320), wide, os.path.join(icons, name + ".png"))
    if not shots:
        return
    body = [n for n in bpy.data.collections["OSB_ShopBody"].objects.keys() if not n.startswith("HandOpen")]
    for look, (on, off) in LOOKS.items():
        W.dress(*[n for n in on if n != "HeadGlasses"])
        C.only(*[n for n in body if n not in off and n != "HeadGlasses"], *on)
        for view, eye in (("front", (-.8, -1.6, .35)), ("back", (.8, 1.6, .45))):
            C.studio(V((0, -.02, .68)) + V(eye), V((0, -.02, .68)), (480, 600), 1.6, os.path.join(shots, "%s_%s.png" % (look, view)))


def build():
    body = collection("OSB_ShopBody")
    A.orangutan(body)
    bpy.context.view_layer.update()
    coat = W.Coat([bpy.data.objects[n] for n in ("Chest", "Pelvis")])
    c = collection("OSB_ShopWear")
    for piece in (beanie, top_hat, chef_hat, crown, heart_glasses, book, bread, life_ring):
        piece(c)
    for piece in (bow_tie, scarf, cape):
        piece(c, coat)
    boot(c, 1)
    boot(c, -1)
    for o in c.objects:                             # each piece is exported around its own origin
        o.location = (0, 0, 0)
        print("[note] %s %d triangles, %d materials" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), len(o.data.materials)))
    if not os.environ.get("OSB_WEAR_NOEXPORT"):
        for name, parts in FILES.items():
            f = collection("OSB_ShopFile_" + name)
            for part in parts:
                f.objects.link(bpy.data.objects[part])
            export(f, name + ".fbx", True)
            for part in parts:
                f.objects.unlink(bpy.data.objects[part])
    pictures()


# ------------------------------------------------------------ pictures of loose things the shops trade in
TRADED = {                                          # name of the picture: the object, or the mesh, in the models
    "Coffee": ("Coffee",), "Donut": ("Donut",), "IceCream": ("IceCream",), "Handbag": ("Handbag",), "Camera": ("Camera",), "Phone": ("PhoneBlue",),
    "Hat": ("Hat.003",), "Toolbox": ("Toolbox",), "Apple": ("Apple",), "Banana": ("Banana",), "Bucket": ("Bucket",), "Box": ("Box",), "Crate": ("Crate",), "Cone": ("Cone",), "Umbrella": ("Umbrella",),
    "Orange": ("MarketFruit_Orange",), "GreenApple": ("MarketFruit_GreenApple",),
}


def supermarket_fruit():
    """The fruit of the supermarket shares one chart of colours, which has to be looked up next to the model."""
    art = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Art")
    bpy.ops.import_scene.fbx(filepath=os.path.join(art, "Models", "Supermarket", "MarketFruit.fbx"))
    chart = bpy.data.images.load(os.path.join(art, "Textures", "Supermarket", "market_colours.png"))
    for m in bpy.data.materials:
        if m.name.startswith("M_market_colours") and m.node_tree:
            shader = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
            picture = m.node_tree.nodes.new("ShaderNodeTexImage")
            picture.image = chart
            m.node_tree.links.new(picture.outputs[0], shader.inputs["Base Color"])


def trade_pictures():
    """Reads the finished models, so the pictures always show what is in the game."""
    icons = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "UI", "Icons")
    folder = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Resources", "OrangutanSandbox", "Models")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for f in ("Props.fbx", "People.fbx", "Toolbox.fbx"):
        bpy.ops.import_scene.fbx(filepath=os.path.join(folder, f))
    supermarket_fruit()
    bpy.context.view_layer.update()
    for name, (root,) in TRADED.items():
        top = bpy.data.objects.get(root) or next((o for o in bpy.data.objects if o.type == 'MESH' and o.data.name == root), None)
        if not top:
            print("[note] no model for", name, [o.name for o in bpy.data.objects if o.parent is None][:60])
            continue
        parts = [o for o in [top, *top.children_recursive] if o.type == 'MESH' and not any(w in o.name for w in ("Broken", "Strap"))]
        pts = [o.matrix_world @ V(q) for o in parts for q in o.bound_box]
        lo, hi = V([min(p[i] for p in pts) for i in range(3)]), V([max(p[i] for p in pts) for i in range(3)])
        C.only(*[o.name for o in parts])
        C.studio((lo + hi) / 2 + V((-.75, -1.25, .75)) * 2, (lo + hi) / 2, (320, 320), (hi - lo).length * .98, os.path.join(icons, "Trade%s.png" % name))
