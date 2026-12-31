"""Things to wear besides the Harbor Cap (osb_cap.py), where they are found, and their pictures.

Every item and every place is a model file of its own (FILES). The origin of a piece is the part of the body that carries it,
front to -Y: head and eyes at HeadSocket, back and bib at the chest, skirt at the pelvis, shoes at the ankles.

Clothes are fitted to the real coat: the body is built first and measured with rays, so after a change of the body run this again.
Set OSB_WEAR_SHOTS to a folder to get pictures of everything on the finished body as well.
"""
import math
import os

import bpy
import numpy as np
from mathutils import Euler, Matrix
from mathutils.bvhtree import BVHTree

import osb_actors as A
import osb_cap as C
from osb_core import B, PALETTE, ROOT, V, collection, empty, export

for name, look in {
    "wear_green": ("2C5E43", .85), "wear_green_dark": ("1F4532", .9), "wear_thread": ("A9C39A", .85), "wear_cream": ("F3E9D2", .8),
    "wear_teal": ("23635B", .8), "wear_teal_dark": ("184842", .85), "wear_yellow": ("F2B632", .75), "wear_buckle": ("4B4F55", .45, .4),
    "wear_apple": ("DE3B2C", .5), "wear_leaf": ("5FA63A", .7), "straw": ("E8C26A", .9), "straw_dark": ("C99B45", .9), "wear_red": ("C8412F", .8),
    "hard_yellow": ("FFC21F", .35), "tortoise": ("8A4B22", .3), "goggle_rubber": ("2A4FA8", .55), "goggle_lens": ("6FDDE6", .1),
    "shoe_blue": ("2C63C9", .7), "shoe_navy": ("1C3F86", .8), "shoe_sole": ("F7F3E8", .7), "sack": ("D9BC86", .95), "shirt_check": ("4F7DA8", .9),
    "tool_red": ("D23A2A", .4), "towel": ("4FB3C8", .95), "book_a": ("2F5F8C", .8), "book_b": ("B5452F", .8), "book_c": ("3F7A4B", .8), "page": ("F5EDD8", .9),
}.items():
    PALETTE.setdefault(name, look)

HC = V((0, -.03, 1.0))                              # middle of the skull
HEAD, CHEST, PELVIS = HC + V((0, 0, .055)), V((0, 0, .63)), V((0, 0, .46))
TILT = Matrix.Rotation(math.radians(-12), 4, 'X')   # hats sit lower at the back


def pillow(b, c, size, m, square=.35, seg=20, rings=12, xf=None):
    """A box with soft, full sides. square: 1 is an egg, towards 0 it becomes a box."""
    def p(x):
        return math.copysign(abs(x) ** square, x)
    vs, fs = [], []
    for i in range(rings + 1):
        a = -math.pi / 2 + math.pi * i / rings
        for j in range(seg):
            t = 2 * math.pi * j / seg
            vs.append(V((size[0] / 2 * p(math.cos(a)) * p(math.cos(t)), size[1] / 2 * p(math.cos(a)) * p(math.sin(t)), size[2] / 2 * p(math.sin(a)))))
    for i in range(rings):
        for j in range(seg):
            fs.append([i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j])
    x = Matrix.Translation(V(c))
    b.add(vs, fs, m, True, x @ xf if xf else x)


def ribbon(b, pts, half, thick, m):
    """A flat band with rounded edges along pts, which are (point, normal)."""
    n, vs, fs = len(pts), [], []
    ring = ((-1, 0), (-.9, .8), (0, 1), (.9, .8), (1, 0), (.9, -.8), (0, -1), (-.9, -.8))
    for i, (p, up) in enumerate(pts):
        along = (pts[min(i + 1, n - 1)][0] - pts[max(i - 1, 0)][0]).normalized()
        side = along.cross(up).normalized()
        up = side.cross(along)
        vs += [p + side * half * u + up * thick * w for u, w in ring]
    k = len(ring)
    for i in range(n - 1):
        fs += [[i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j] for j in range(k)]
    fs += [list(range(k))[::-1], [(n - 1) * k + j for j in range(k)]]
    b.add(vs, fs, m, True)


def curve(pts, n=8):
    """Catmull-Rom through pts."""
    k = [V(p) for p in pts]
    k = [k[0] * 2 - k[1]] + k + [k[-1] * 2 - k[-2]]
    out = []
    for i in range(1, len(k) - 2):
        a, q, c, d = k[i - 1:i + 3]
        out += [.5 * (2 * q + (c - a) * t + (2 * a - 5 * q + 4 * c - d) * t * t + (3 * q - a - 3 * c + d) * t ** 3) for t in (j / n for j in range(n))]
    return out + [k[-2]]


def lathe(b, profile, m, n=40, wave=None, xf=None):
    """Turned round z. profile: (r, z) or (r, z, material of the band up to the next point). wave(t, r) lifts points."""
    vs, base = [], len(profile)
    for q in profile:
        for i in range(n):
            t = 2 * math.pi * i / n
            z = q[1] + (wave(t, q[0]) if wave else 0)
            vs.append(V((q[0] * math.sin(t), -q[0] * math.cos(t), z)))
    o = len(b.v)
    b.add(vs, [], m, True, xf)
    for q in range(base - 1):                       # one shell whatever the colours: B.make turns loose strips either way
        i_mat = b.mi(profile[q][2] if len(profile[q]) > 2 else m)
        for i in range(n):
            b.f.append([o + q * n + i, o + q * n + (i + 1) % n, o + (q + 1) * n + (i + 1) % n, o + (q + 1) * n + i])
            b.m.append(i_mat)
            b.s.append(True)


def moved(b, start, xf):
    for i in range(start, len(b.v)):
        b.v[i] = xf @ b.v[i]
    b.inside = [(f, e, xf @ c if b.f[f][0] >= start else c) for f, e, c in b.inside]      # which way sheets face, see osb_cap.keep()


class Coat:
    """The outside of the body as it was built, fur included."""

    def __init__(self, objects):
        vs, fs = [], []
        for o in objects:
            off = len(vs)
            vs += [o.matrix_world @ v.co for v in o.data.vertices]
            fs += [[off + i for i in p.vertices] for p in o.data.polygons]
        self.tree = BVHTree.FromPolygons(vs, fs)

    def out(self, o, d, far=.6):
        """How far the coat reaches from o in the direction d, measured from outside."""
        hit = self.tree.ray_cast(o + d * far, -d, far)
        return (hit[0] - o).dot(d) if hit[0] else 0

    def shell(self, angles, heights, axis=(0, -.02)):
        """Radius over angle (0 is the front, + towards +x) and height, evened out like cloth lying on the tips of the fur."""
        r = np.array([[self.out(V((axis[0], axis[1], z)), V((math.sin(t), -math.cos(t), 0))) for t in angles] for z in heights])
        for _ in range(2):
            pad = np.pad(r, 1, mode='edge')
            r = np.max([pad[1 + i:pad.shape[0] - 1 + i, 1 + j:pad.shape[1] - 1 + j] for i in (-1, 0, 1) for j in (-1, 0, 1)], axis=0)
        for _ in range(6):
            pad = np.pad(r, 1, mode='edge')
            r = (pad[:-2, 1:-1] + pad[2:, 1:-1] + pad[1:-1, :-2] + pad[1:-1, 2:] + 2 * r) / 6
        return r


def under_arms(p, half=.158):
    """Bands go close along the ribs, under the fur, where the arms hang."""
    k = half / abs(p.x) if abs(p.x) > half else 1
    return V((p.x * k, p.y, p.z))


class Cloth:
    """A piece of cloth on a shell of the coat. at(x, z, off) is the point x metres round the front at height z."""

    def __init__(self, coat, low, high, wide=1.7, hold=None):
        self.t, self.z = np.linspace(-wide, wide, 61), np.linspace(low, high, 25)
        self.r = coat.shell(self.t, self.z)
        if hold:                                    # below this height it hangs instead of following the body in
            for i in range(len(self.z) - 1, -1, -1):
                if self.z[i] < hold and i + 1 < len(self.z):
                    self.r[i] = np.maximum(self.r[i], self.r[i + 1] - .0065)

    def radius(self, t, z):
        i = np.interp(z, self.z, np.arange(len(self.z)))
        a, f = int(min(i, len(self.z) - 2)), i - int(min(i, len(self.z) - 2))
        return float(np.interp(t, self.t, self.r[a]) * (1 - f) + np.interp(t, self.t, self.r[a + 1]) * f)

    def polar(self, t, z, off=0.0):
        r = self.radius(t, z) + off
        return V((r * math.sin(t), -.02 - r * math.cos(t), z))

    def at(self, x, z, off=0.0):
        t = x / .25
        for _ in range(12):
            t += (x - self.polar(t, z).x) / .25 * .8
        return self.polar(t, z, off)

    def pin(self, x, z, off=0.0):
        """Point and normal."""
        e = .012
        du, dv = self.at(x + e, z) - self.at(x - e, z), self.at(x, z + e) - self.at(x, z - e)
        n = du.cross(dv).normalized()
        n = n if n.dot(V((x, -.2, 0))) > 0 else -n
        return self.at(x, z) + n * off, n


def panel(b, cloth, edge, z0, z1, off, thick, m, cols=22, rows=14):
    """Cloth between heights z0 and z1; edge(z) is half its width. Front, back and a rolled edge."""
    def grid(o):
        return [[cloth.pin((2 * j / cols - 1) * edge(z), z, o)[0] for j in range(cols + 1)] for z in (z0 + (z1 - z0) * i / rows for i in range(rows + 1))]
    C.sheet(b, grid(off + thick), m)
    C.sheet(b, grid(off), m, True)
    rim = [(-1, i / rows) for i in range(rows + 1)] + [(2 * j / cols - 1, 1) for j in range(1, cols + 1)] + [(1, 1 - i / rows) for i in range(1, rows + 1)] + [(1 - 2 * j / cols, 0) for j in range(1, cols + 1)]
    line = [cloth.pin(u * edge(z0 + (z1 - z0) * v), z0 + (z1 - z0) * v, off + thick / 2) for u, v in rim]
    C.tube(b, line, thick * .75, m, 6, 1.0, False)


def stitches(b, cloth, pts, off, m, r=.0017, step=.017):
    """Dashes along a line of (x, z)."""
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        n = max(1, round(math.hypot(x1 - x0, z1 - z0) / step))
        for i in range(n):
            a, c = i / n, (i + .6) / n
            C.tube(b, [cloth.pin(x0 + (x1 - x0) * f, z0 + (z1 - z0) * f, off) for f in (a, (a + c) / 2, c)], r, m, 4, .7)


def flat(b, cloth, outline, x, z, off, thick, m):
    """A patch: an outline of (x, z) laid on the cloth, a little domed."""
    n = len(outline)
    vs = [cloth.pin(x + p, z + q, off)[0] for p, q in outline] + [cloth.pin(x + p * .9, z + q * .9, off + thick)[0] for p, q in outline] + [cloth.pin(x, z, off + thick * 1.25)[0]]
    b.add(vs, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [[n + i, n + (i + 1) % n, 2 * n] for i in range(n)], m, True)


# ------------------------------------------------------------ head
def bill(b, rx, ry, reach, half, round_to, thick, m, rim, drop=2.35, z=0.0):
    """A curved peak on an oval band."""
    across, out = 24, 6

    def top(u, v, low=0.0):
        a = u * round_to
        p0 = V((rx * math.sin(a), -ry * math.cos(a), 0))
        far = V((half * math.sin(u * math.pi / 2), -ry * .46 - (ry * .54 + reach) * max(0, math.cos(u * math.pi / 2)) ** .92, 0))
        p = p0.lerp(far, v)
        f = min(1, (p - p0).length / .085)
        f = f * f * (3 - 2 * f)
        p.z = z - (drop * p.x ** 2 + .10 * (p - p0).length) * f - low
        return p
    us = [2 * i / across - 1 for i in range(across + 1)]
    C.sheet(b, [[top(u, .97 * j / out) for u in us] for j in range(out + 1)], m, True)
    C.sheet(b, [[top(u, .97 * j / out, thick) for u in us] for j in range(out + 1)], m)
    C.tube(b, [(top(u, .97, thick / 2), V((0, 0, 1))) for u in us], thick * .72, rim, 6)


def visor(c):
    b = B(2)
    rx, ry, high = .199, .203, .056
    n, rows = 48, 5
    for off, m, turn in ((0, "wear_cream", False), (-.010, "wear_cream", True)):
        grid = []
        for i in range(rows + 1):
            h = i / rows
            k = 1 - .055 * h * h
            grid.append([V(((rx + off + .004 * math.sin(h * math.pi)) * k * math.sin(t), -(ry + off + .004 * math.sin(h * math.pi)) * k * math.cos(t), h * high)) for t in (2 * math.pi * j / n for j in range(n + 1))])
        C.sheet(b, grid, m, turn)
    for z, k, r in ((0, 1, .0085), (high, .945, .0075)):
        C.tube(b, [(V(((rx - .005) * k * math.sin(t), -(ry - .005) * k * math.cos(t), z)), V((math.sin(t), -math.cos(t), 0))) for t in (2 * math.pi * j / n for j in range(n + 1))], r, "wear_green", 6, 1.0, False)
    bill(b, rx, ry, .125, .176, 1.12, .013, "wear_green", "wear_green", 2.0, .002)
    b.make("FairwayVisor", c)


def straw_hat(c):
    b = B(3)
    R, H = .186, .150
    crown = []
    rows = 15
    for i in range(rows + 1):                       # woven rounds: a small step from each to the next
        a = i / rows * math.pi / 2
        r, z = R * math.cos(a) ** .62, H * math.sin(a) ** .80
        crown.append((r + .0022 * (i % 2), z, "straw" if i % 2 else "straw_dark"))
    crown[-1] = (.001, H)
    lathe(b, crown, "straw", 44)
    first = len(b.f)                                # seen from behind when the hat is pushed up
    lathe(b, [((R - .008) * math.cos(a) ** .62, (H - .008) * math.sin(a) ** .80) for a in (math.pi / 2 * i / 7 for i in range(7))] + [(.001, H - .008)], "straw_dark", 32)
    b.lining(first)

    WIDE = .122

    def wave(t, r):                                 # turned up behind and at the sides: room for the back, the shoulders and raised arms
        k = max(0, (r - R) / WIDE)
        return k * k * (.034 * math.sin(t) ** 2 + .078 * ((1 - math.cos(t)) / 2) ** 2 + .007 * math.sin(3 * t + 1)) - .012 * k
    brim = [(R - .012 + (WIDE + .005) * i / 12, .004 + .0018 * (i % 2), "straw" if i % 2 else "straw_dark") for i in range(13)]
    low = [(r, z - .010) for r, z, _ in brim][::-1]
    lathe(b, brim + [(brim[-1][0] + .007, -.002, "straw_dark")] + low, "straw_dark", 44, wave)
    band = [(R * math.cos(math.asin(min(1, (z / H) ** 1.25))) ** .62 + .0055, z) for z in (.010, .020, .034, .046)]
    lathe(b, [(band[0][0] - .008, band[0][1])] + band + [(band[-1][0] - .008, band[-1][1])], "wear_red", 44)
    for s in (-1, 1):                               # the ends of the band, a little to the side
        p = V((R * .92, -.045, .030))
        ribbon(b, [(p + V((.006 * q, -.018 * s * q - .01, -.022 * q + .004)), V((1, 0, .2))) for q in (0, 1, 2)], .012, .003, "wear_red")
    b.ball((R * .935, -.053, .030), (.010, .014, .014), "wear_red", 10, 6)
    b.make("StrawHat", c)


def hard_hat(c):
    b = B(4)
    R, H = .190, .176
    dome = [(R * math.cos(a) ** .80, H * math.sin(a) ** .88 + .004) for a in (math.pi / 2 * i / 11 for i in range(11))] + [(.001, H + .004)]
    lathe(b, dome, "hard_yellow", 44)
    first = len(b.f)
    lathe(b, [(R - .004, -.004)] + [((R - .009) * math.cos(a) ** .80, (H - .009) * math.sin(a) ** .88 + .004) for a in (math.pi / 2 * i / 7 for i in range(7))] + [(.001, H - .005)], "wear_buckle", 32)
    b.lining(first)

    def peak(t, r):                                 # the brim reaches further in front
        return -.10 * max(0, r - R)
    n = 44
    rims = []
    for k, z in ((0, .010), (.55, .007), (1, 0), (1, -.008), (0, -.004)):
        rims.append([V(((R - .004 + k * (.022 + .050 * max(0, math.cos(t)) ** 2)) * math.sin(t), -(R - .004 + k * (.022 + .050 * max(0, math.cos(t)) ** 2)) * math.cos(t), z - .014 * k * max(0, math.cos(t)))) for t in (2 * math.pi * j / n for j in range(n + 1))])
    C.sheet(b, rims, "hard_yellow", True)
    for x, w, h in ((0, .017, .013), (-.062, .010, .008), (.062, .010, .008)):          # ridges from front to back
        line = []
        for i in range(17):
            a = math.radians(24 + 132 * i / 16)
            y, z = -math.cos(a), math.sin(a)
            k = math.sqrt(max(.05, 1 - (x / R) ** 2))
            line.append((V((x, y * R * k * .985, H * k * z ** .88 + .004)), V((x / R, y, z)).normalized()))
        ribbon(b, line, w, h, "hard_yellow")
    b.box((0, -R * .99, .052), (.070, .014, .046), "wear_cream", 0, .006, math.radians(-14))
    b.ball((0, -R * 1.03, .052), (.015, .005, .015), "banner_blue", 12, 6)
    b.make("HardHat", c)


# ------------------------------------------------------------ eyes
def lens_frame(s):
    return Matrix.Translation(HC - HEAD + V((s * .063, -.184, .046))) @ Matrix.Rotation(s * .20, 4, 'Z') @ Matrix.Rotation(-.10, 4, 'X')


def arms(b, m, w=.013, h=.016):
    for s in (-1, 1):
        b.box(HC - HEAD + V((s * .154, -.100, .054)), (w, .174, h), m, -s * .16, .005, -.09)
        b.box(HC - HEAD + V((s * .131, -.176, .060)), (.026, .024, h * 1.15), m, s * .45, .006)


def reading_glasses(c):
    b = B(5)
    for s in (-1, 1):
        xf = lens_frame(s)
        o = len(b.v)
        b.ring((0, -.002, -.003), (0, 1, 0), .047, .0068, "tortoise", 32, 8)
        moved(b, o, xf)
    C.tube(b, [(HC - HEAD + V((x, -.196 - .010 * (1 - (x / .02) ** 2), .053 + .006 * (1 - (x / .02) ** 2))), V((0, -1, 0))) for x in (-.02, -.01, 0, .01, .02)], .0062, "tortoise", 8)
    arms(b, "tortoise")
    b.make("ReadingGlasses", c)


def goggles(c):
    b = B(6)
    for s in (-1, 1):
        o = len(b.v)
        n = 28
        rings = []
        for k, y in ((1.12, .030), (1.10, .004), (1.0, -.010), (.90, -.013), (.84, -.010)):
            rings.append([V((.058 * k * math.copysign(abs(math.cos(t)) ** .8, math.cos(t)), y, .040 * k * math.copysign(abs(math.sin(t)) ** .8, math.sin(t)))) for t in (2 * math.pi * j / n for j in range(n + 1))])
        C.sheet(b, rings, "goggle_rubber", False)
        cup = []                                    # the inside of the cup, seen when they lie on the box
        for k, y in ((1.12, .030), (1.05, .030), (1.03, .004), (.90, -.006)):
            cup.append([V((.058 * k * math.copysign(abs(math.cos(t)) ** .8, math.cos(t)), y, .040 * k * math.copysign(abs(math.sin(t)) ** .8, math.sin(t)))) for t in (2 * math.pi * j / n for j in range(n + 1))])
        C.sheet(b, cup, "goggle_rubber", True)
        b.ball((0, -.006, 0), (.0495, .0105, .0345), "goggle_lens", 24, 10)
        moved(b, o, lens_frame(s))
    b.box(HC - HEAD + V((0, -.192, .048)), (.030, .016, .016), "goggle_rubber", 0, .006)
    line = []                                       # the strap goes round the hair
    for i in range(41):
        t = .72 + (2 * math.pi - 1.44) * i / 40
        r = .172 + .036 * math.sin(math.pi * i / 40) ** .55
        line.append((HC - HEAD + V((r * math.sin(t), -.004 - r * 1.0 * math.cos(t), .050 - .014 * math.sin(math.pi * i / 40))), V((math.sin(t), -math.cos(t), 0))))
    ribbon(b, line, .012, .0045, "goggle_rubber")
    b.make("SwimGoggles", c)


# ------------------------------------------------------------ apron
def apple(b, cloth, x, z, off, k=1.0):
    out = []
    for i in range(28):
        t = 2 * math.pi * i / 28
        r = .036 * (1 + .10 * math.cos(2 * t) - .20 * max(0, math.sin(t)) ** 12 - .07 * max(0, -math.sin(t)) ** 12)
        out.append((r * 1.04 * math.cos(t) * k, r * math.sin(t) * k))
    flat(b, cloth, out, x, z, off, .006, "wear_apple")
    C.tube(b, [cloth.pin(x + .002 * k * i, z + (.028 + .010 * i) * k, off + .005) for i in range(3)], .0032, "timber", 6)
    flat(b, cloth, [(.020 * k * math.cos(t) * (1 if math.cos(t) > 0 else .9), .009 * k * math.sin(t) * abs(math.sin(t)) ** .3 + .010 * k * math.cos(t)) for t in (2 * math.pi * i / 16 for i in range(16))], x + .024 * k, z + .046 * k, off + .002, .004, "wear_leaf")


def apron(c, coat):
    low = Cloth(coat, .36, .72, hold=.52)
    high = Cloth(coat, .58, .84)
    T = .0075
    # the skirt lies on the belly and moves with the pelvis
    b = B(7)

    def edge(z):
        k = min(1, max(0, (.690 - z) / .10))
        return .152 + .036 * k * (2 - k) - .05 * max(0, (.430 - z) / .055) ** 2.4
    panel(b, low, edge, .378, .690, .006, T, "wear_green", 26, 16)
    ribbon(b, [low.pin(-.148 + .296 * i / 20, .672, .006 + T) for i in range(21)], .016, .006, "wear_green_dark")
    line = [(-edge(z) + .014, z) for z in (.648, .60, .55, .50, .45, .41)] + [(x, .390) for x in (-.10, -.05, 0, .05, .10)] + [(edge(z) - .014, z) for z in (.41, .45, .50, .55, .60, .648)]
    stitches(b, low, line, .006 + T, "wear_thread")
    pocket = lambda z: .092 - .026 * max(0, (.462 - z) / .030) ** 2
    panel(b, low, pocket, .435, .600, .006 + T, .0065, "wear_green", 16, 10)
    stitches(b, low, [(-.080, .588), (.080, .588)], .013 + T, "wear_thread")
    stitches(b, low, [(-.080, .575), (-.079, .47), (-.062, .449), (.062, .449), (.079, .47), (.080, .575)], .013 + T, "wear_thread")
    apple(b, low, 0, .515, .012 + T, 1.05)
    b.make("ApronSkirt", c, None, PELVIS)
    # bib, straps and the bow move with the chest
    b = B(8)
    panel(b, high, lambda z: .148 - .040 * max(0, (z - .67) / .12), .640, .790, .010, T, "wear_green", 18, 8)
    stitches(b, high, [(-.128, .66), (-.098, .776), (.098, .776), (.128, .66)], .010 + T, "wear_thread")
    for s in (-1, 1):
        # over the shoulder, close to the neck, and down to the bow
        way = [high.pin(s * .094, .762, .014)[0]]
        for x, y, z in ((.108, -.120, .86), (.112, -.040, .93), (.108, .060, .92), (.092, .150, .84), (.070, .20, .75), (.052, .22, .66), (.034, .22, .575)):
            o = V((s * x * .6, .0, .70))
            d = (V((s * x, y, z)) - o).normalized()
            way.append(o + d * (coat.out(o, d) + .012))
        line = curve(way, 5)
        ribbon(b, [(p, (p - V((p.x * .6, 0, .70))).normalized()) for p in line], .017, .0055, "wear_green")
        p, n = high.pin(s * .094, .757, .014 + T)
        b.cyl(p - n * .003, p + n * .009, .021, .019, "wear_yellow", 20)
        b.ring(p + n * .009, n, .0165, .0035, "wear_yellow", 20, 6)
    angles = np.linspace(.62, 2 * math.pi - .62, 49)
    levels = np.linspace(.560, .655, 6)
    rings = coat.shell(angles, levels)
    # from the bib down to the small of the back, where the bow is out of the way of a hat when the head tips back
    band = [(t, .655 - .095 * math.sin((t - .62) / (2 * math.pi - 1.24) * math.pi) ** 1.5) for t in angles]
    ring = [np.interp(z, levels, rings[:, i]) for i, (_, z) in enumerate(band)]
    ribbon(b, [(under_arms(V((r * math.sin(t), -.02 - r * math.cos(t), z)) + V((math.sin(t), -math.cos(t), 0)) * .010), V((math.sin(t), -math.cos(t), 0))) for (t, z), r in zip(band, ring)], .015, .005, "wear_green_dark")
    back = V((0, -.02 + ring[24] + .018, .560))
    b.ball(back, (.020, .014, .018), "wear_green", 12, 8)
    for s in (-1, 1):
        loop = curve([back, back + V((s * .050, .018, .034)), back + V((s * .098, .010, .020)), back + V((s * .090, .008, -.014)), back + V((s * .042, .014, -.010)), back], 6)
        ribbon(b, [(p, V((0, 1, .15)).normalized()) for p in loop], .0125, .004, "wear_green")
        tail = curve([back, back + V((s * .020, .016, -.036)), back + V((s * .040, .014, -.080))], 6)
        ribbon(b, [(p, V((0, 1, 0))) for p in tail], .014, .004, "wear_green")
    b.make("ApronBib", c, None, CHEST)


# ------------------------------------------------------------ backpack
def pack(c, coat):
    b = B(9)
    SIZE, z = .80, .612                             # low and small enough for the back of a hat when the head tips back
    y0 = max(coat.out(V((x, 0, q)), V((0, 1, 0))) for x in (-.09, 0, .09) for q in (.53, .61, .69)) - .012
    w, d, h = .300, .135, .300
    mid = y0 + d / 2
    pillow(b, (0, mid, z), (w, d, h), "wear_teal", .38, 28, 14)
    pillow(b, (0, mid + .002, z - h / 2 + .036), (w * 1.02, d * 1.05, .078), "wear_yellow", .36, 28, 10)
    # the flap: over the top and down the back
    vs = []
    prof = [(y0 + .012, z + h / 2 - .004), (y0 + .040, z + h / 2 + .012), (mid, z + h / 2 + .017), (mid + d * .36, z + h / 2 + .010), (mid + d / 2 + .010, z + h / 2 - .022), (mid + d / 2 + .017, z + .085), (mid + d / 2 + .018, z + .045), (mid + d / 2 + .017, z + .012)]
    line = curve([V((0, p, q)) for p, q in prof], 4)
    cols = 20
    for off, turn in ((0, False), (-.011, True)):
        grid = []
        for i, p in enumerate(line):
            f = i / (len(line) - 1)
            t = (line[min(i + 1, len(line) - 1)] - line[max(i - 1, 0)]).normalized()
            n = V((0, t.z * -1, t.y))
            half = w * .485 * (1 - .30 * max(0, (f - .80) / .20) ** 2.5)
            grid.append([V((half * u, p.y, p.z)) + n * off - V((0, .030, .014)) * abs(u) ** 5 for u in (2 * j / cols - 1 for j in range(cols + 1))])
        C.sheet(b, grid, "wear_yellow", turn)
        if off == 0:
            rim = [r[0] for r in grid] + grid[-1][1:-1] + [r[-1] for r in grid[::-1]]
    C.tube(b, [(p - V((0, .004, 0)), V((0, 1, .2))) for p in rim], .0072, "wear_yellow", 6, 1.0)
    face_y = mid + d / 2 + .019
    # the tree badge
    b.box((0, face_y + .001, z + .088), (.082, .008, .092), "wear_cream", 0, .012)
    for k, (hw, zz, hh) in enumerate(((.031, .058, .032), (.025, .076, .030), (.018, .093, .030))):
        b.add([(-hw, face_y + .008, z + zz), (hw, face_y + .008, z + zz), (0, face_y + .008, z + zz + hh), (0, face_y + .012, z + zz + hh * .3)], [[0, 1, 3], [1, 2, 3], [2, 0, 3]], "wear_green")
    b.box((0, face_y + .007, z + .053), (.010, .005, .014), "timber", 0, .002)
    # two buckled straps
    for s in (-1, 1):
        x = s * .078
        ribbon(b, [(V((x, face_y + .006 - .010 * max(0, i - 2), z + .035 - .026 * i)), V((0, 1, 0))) for i in range(5)], .0125, .004, "wear_yellow")
        for dx, dz, sx, sz in ((0, .015, .036, .007), (0, -.015, .036, .007), (.0165, 0, .007, .036), (-.0165, 0, .007, .036)):
            b.box((x + dx, face_y + .007, z - .004 + dz), (sx, .009, sz), "wear_buckle", 0, .002)
    # side pockets and the loop on top
    for s in (-1, 1):
        pillow(b, (s * (w / 2 + .016), mid, z - .060), (.056, d * .76, .130), "wear_teal", .42, 18, 10)
        pillow(b, (s * (w / 2 + .018), mid, z + .004), (.062, d * .82, .034), "wear_teal_dark", .45, 18, 8)
    loop = curve([V((-.034, y0 + .022, z + h / 2 + .004)), V((-.030, y0 + .020, z + h / 2 + .022)), V((0, y0 + .020, z + h / 2 + .030)), V((.030, y0 + .020, z + h / 2 + .022)), V((.034, y0 + .022, z + h / 2 + .004))], 5)
    C.tube(b, [(p, V((0, 1, 0))) for p in loop], .0095, "wear_teal_dark", 8, .8)
    moved(b, 0, Matrix.Translation((0, y0, z)) @ Matrix.Scale(SIZE, 4) @ Matrix.Translation((0, -y0, -z)))
    # shoulder straps: from the top of the pack over the shoulders, down the chest and back under the arms
    for s in (-1, 1):
        way = [V((s * .075, y0 + .017, z + .096))]
        for x, y, zz in ((.086, .200, .80), (.110, .130, .90), (.122, .040, .955), (.130, -.060, .93), (.140, -.150, .84), (.158, -.185, .75), (.190, -.150, .67), (.225, -.050, .615), (.215, .080, .590)):
            o = V((s * x * .55, 0, .72))
            d2 = (V((s * x, y, zz)) - o).normalized()
            p = o + d2 * (coat.out(o, d2) + .010)
            way.append(under_arms(p) if zz < .7 else p)
        way.append(V((s * .100, y0 + .014, z - .092)))
        line = curve(way, 5)
        ribbon(b, [(p, (p - V((p.x * .55, 0, .72))).normalized()) for p in line], .021, .0075, "wear_teal")
        i = len(line) // 2
        ribbon(b, [(p + (p - V((p.x * .55, 0, .72))).normalized() * .004, (p - V((p.x * .55, 0, .72))).normalized()) for p in line[i - 1:i + 2]], .025, .0075, "wear_buckle")
    b.make("TrailPack", c, None, CHEST)


# ------------------------------------------------------------ shoes
def shoe(c, s):
    """Shoe space is foot space of osb_actors.foot: x to the big toe, y up, z to the toes; the ground is at -.085. s: 1 left, -1 right."""
    def place(x, y, z):
        return V((-s * x, -z, y))
    b = B(10)
    k = A.Soft((-.12, -.11, -.13), (.12, .09, .25), .0065)
    up = k.tube([(0, .050, .000), (0, -.005, -.004), (0, -.040, -.034)], (.056, .055, .052), .012)
    for x in (.034, -.002, -.040):
        up = A.soft_min(up, k.tube([(x * .5, -.046, -.024), (x * 1.12, -.050, .150)], (.046, .039)), .022)
    up = A.soft_min(up, k.tube([(0, .010, .020), (.003, -.036, .110)], (.047, .040)), .026)
    up = -A.soft_min(-up, k.p[..., 1] + .070, .006)
    up = -A.soft_min(-up, .062 - k.p[..., 1], .006)
    k.skin(b, up, "shoe_blue", place, 2200)
    cap = A.soft_min(k.tube([(.037, -.054, .148), (.0, -.054, .162)], (.053, .053)), k.tube([(0, -.054, .162), (-.047, -.054, .142)], (.053, .050)), .02)
    cap = -A.soft_min(-cap, k.p[..., 1] + .070, .006)
    cap = -A.soft_min(-cap, k.p[..., 2] - .134, .004)
    k.skin(b, cap, "shoe_sole", place, 900)
    # the sole: the outline of the foot, pushed out a little
    n, line = 40, []
    for i in range(n):
        t = 2 * math.pi * i / n
        zz = math.cos(t)
        half = .068 + .026 * A.np.clip((zz + .35) / 1.1, 0, 1) if zz > -.35 else .068
        line.append((half * math.copysign(abs(math.sin(t)) ** .72, math.sin(t)) - .004, .054 + .150 * math.copysign(abs(zz) ** .86, zz)))
    rows = ((.93, -.085), (1.0, -.079), (1.02, -.066), (1.0, -.052), (.93, -.048))
    vs = [place(x * f, y, .054 + (z - .054) * f) for f, y in rows for x, z in line]
    b.add(vs, [[r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i] for r in range(len(rows) - 1) for i in range(n)] + [list(range(n)), [(len(rows) - 1) * n + i for i in range(n)]], "shoe_sole", True)
    C.tube(b, [(place(x * 1.022, -.066, .054 + (z - .054) * 1.022), place(x, 0, z - .054).normalized()) for x, z in line + line[:1]], .0042, "wear_red", 5, 1.0, False)
    # laces, tongue and a padded collar
    tree = BVHTree.FromPolygons(b.v, b.f)

    def on(x, z, off):
        o = place(x, .3, z)
        hit = tree.ray_cast(o, V((0, 0, -1)))
        return hit[0] + hit[1] * (off if hit[1].z > 0 else -off), hit[1] if hit[1].z > 0 else -hit[1]
    for i in range(4):
        z = .058 + .021 * i
        ribbon(b, [on(-.032 + .064 * j / 8, z + .004 * math.sin(j + i), .003) for j in range(9)], .0062, .0036, "shoe_sole")
    for q in (-1, 1):
        b.ball(on(q * .020, .050, .008)[0] + V((0, 0, .002)), (.017, .012, .0055), "shoe_sole", 10, 6)
    b.ball(on(0, .050, .006)[0], (.007, .007, .006), "shoe_sole", 8, 6)
    b.ring(place(0, .054, -.001), (0, 0, 1), .049, .0135, "shoe_navy", 26, 8)
    for side in (-1, 1):                            # one stripe on each side
        pts = []
        for i in range(9):
            zz, y = .010 + .070 * i / 8, -.046 + .040 * (1 - i / 8)
            o = place(side * .3, y, zz)
            hit = tree.ray_cast(o, place(-side, 0, 0).normalized())
            pts.append((hit[0] + place(side, 0, 0).normalized() * .002, place(side, 0, 0).normalized()))
        for _ in range(4):
            pts = [pts[0]] + [((pts[i - 1][0] + pts[i][0] * 2 + pts[i + 1][0]) / 4, pts[i][1]) for i in range(1, len(pts) - 1)] + [pts[-1]]
        ribbon(b, pts, .0075, .003, "shoe_sole")
    b.make("Sneaker" + ("L" if s > 0 else "R"), c)


# ------------------------------------------------------------ where they are found
def post(b, x, y, h, m="timber", r=.055):
    b.cyl((x, y, 0), (x, y, h), r, r * .92, m, 12)
    b.ball((x, y, h), (r * .98, r * .98, r * .5), m, 12, 6)


def scarecrow(c):
    b = B(20)
    post(b, 0, 0, 1.18, "timber_light", .045)
    b.cyl((-.62, 0, .86), (.62, 0, .90), .035, .035, "timber_light", 10)
    pillow(b, (0, -.005, .74), (.40, .25, .46), "shirt_check", .55, 20, 12)
    for s in (-1, 1):
        b.cyl((s * .15, 0, .88), (s * .50, 0, .885), .085, .10, "shirt_check", 14)
        for i in range(9):                          # straw out of the sleeves
            a = 2 * math.pi * i / 9
            b.tuft((s * .48, .05 * math.cos(a), .885 + .05 * math.sin(a)), (s, .35 * math.cos(a), .35 * math.sin(a)), (0, math.cos(a), math.sin(a)), .17, .035, .01, "straw")
    for i in range(14):
        a = 2 * math.pi * i / 14
        b.tuft((.15 * math.cos(a), .09 * math.sin(a), .55), (.3 * math.cos(a), .3 * math.sin(a), -1), (math.cos(a), math.sin(a), 0), .20, .045, .015, "straw")
    b.ball((0, -.01, 1.20), (.155, .150, .165), "sack", 22, 14)
    b.ring((0, -.005, 1.055), (0, 0, 1), .075, .018, "straw_dark", 18, 6)
    for s in (-1, 1):
        b.cyl((s * .055, -.150, 1.215), (s * .055, -.162, 1.215), .020, None, "eye", 14)
    C.tube(b, [(V((x, -.158 + 1.6 * x * x, 1.135 + 3.2 * x * x)), V((0, -1, 0))) for x in (-.07, -.045, -.02, 0, .02, .045, .07)], .006, "eye", 6)
    for x, z in ((-.09, .80), (.07, .64)):
        b.box((x, -.128, z), (.085, .010, .085), ("wear_red", "wear_yellow")[x > 0], 0, .003, 0, .2)
    b.make("Scarecrow", c)
    k = B(1)
    k.box((0, 0, .58), (.36, .28, 1.16), "timber", 0, 0)
    k.make("COL_Scarecrow", c)


def starter_post(c):
    """A starter's hut in small: a board with a hook, a scorecard and the flag of a golf hole."""
    b = B(21)
    for s in (-1, 1):
        post(b, s * .42, 0, 1.18)
    b.box((0, 0, .83), (.80, .05, .46), "wear_green", 0, .012)
    b.box((0, 0, 1.085), (.98, .10, .05), "timber_light", 0, .012)
    b.box((0, 0, .585), (.88, .07, .045), "timber_light", 0, .010)
    b.box((-.20, -.030, .83), (.26, .012, .32), "wear_cream", 0, .004)
    for i in range(5):
        b.box((-.20, -.038, .95 - .055 * i), (.20, .004, .010), "wear_buckle", 0, .001)
    b.ring((.18, -.032, .83), (0, 1, 0), .085, .012, "wear_yellow", 26, 6)       # one lap
    b.add([(.245, -.038, .83), (.285, -.038, .83), (.265, -.038, .79)], [[0, 1, 2]], "wear_yellow")
    b.cyl((0, 0, 1.10), (0, 0, 1.24), .020, .020, "timber", 10)                       # the visor sits on this, as wide as a head
    b.ball((0, 0, 1.238), (.186, .188, .120), "timber_light", 24, 12)
    b.cyl((.68, .02, 0), (.68, .02, 2.05), .014, .012, "white", 10)
    n = 8
    for turn in (False, True):
        C.sheet(b, [[V((.69 + .46 * i / n, .02 + .028 * math.sin(i * .9) * i / n + (.004 if turn else 0), 2.02 - k * .30 * (1 - i / n) - .15 * i / n)) for i in range(n + 1)] for k in (0, .5, 1)], "wear_red", not turn)
    b.ball((.68, .02, 2.06), .022, "wear_yellow", 10, 6)
    b.make("StarterPost", c)
    k = B(1)
    k.box((0, 0, .6), (.96, .14, 1.2), "timber", 0, 0)
    k.make("COL_StarterPost", c)


def market_basket(c):
    """A big open basket and a clothes stand next to it."""
    b = B(22)
    R0, R1, H, n = .46, .58, .50, 40
    for off, turn in ((0, False), (-.035, True)):
        rows = []
        for i in range(11):
            h = i / 10
            rows.append([V(((R0 + (R1 - R0) * h + off + .010 * math.cos(j * math.pi + i * math.pi)) * math.sin(2 * math.pi * j / n), -(R0 + (R1 - R0) * h + off + .010 * math.cos(j * math.pi + i * math.pi)) * math.cos(2 * math.pi * j / n), .02 + (H - .02) * h)) for j in range(n + 1)])
        C.sheet(b, rows, "straw_dark", turn)
    b.cyl((0, 0, .02), (0, 0, .05), R0 - .02, None, "straw_dark", 32)
    b.ring((0, 0, H), (0, 0, 1), R1 - .012, .034, "straw", 40, 8)
    b.ring((0, 0, .035), (0, 0, 1), R0 - .005, .028, "straw", 40, 8)
    b.ring((0, 0, H * .55), (0, 0, 1), R0 + (R1 - R0) * .55 + .004, .020, "straw", 40, 6)
    for s in (-1, 1):
        C.tube(b, [(p, V((1, 0, 0))) for p in curve([V((s * R1, -.12, H)), V((s * (R1 + .05), -.08, H + .12)), V((s * (R1 + .06), 0, H + .15)), V((s * (R1 + .05), .08, H + .12)), V((s * R1, .12, H))], 5)], .022, "straw", 8)
    b.box((0, -R1 - .005, .29), (.36, .020, .20), "wear_green", 0, .010, math.radians(-13))
    o = len(b.v)
    b.ball((0, 0, 0), (.060, .012, .058), "wear_apple", 20, 10)
    b.box((.004, 0, .066), (.010, .010, .030), "timber", 0, .003)
    b.ball((.030, 0, .070), (.026, .006, .013), "wear_leaf", 12, 6)
    moved(b, o, Matrix.Translation((0, -R1 - .020, .285)) @ Matrix.Rotation(math.radians(-13), 4, 'X'))
    x = 1.05                                        # the stand with the apron
    b.cyl((x, 0, 0), (x, 0, .04), .24, .22, "timber", 24)
    b.cyl((x, 0, .04), (x, 0, 1.22), .030, .026, "timber_light", 12)
    b.cyl((x - .20, 0, 1.12), (x + .20, 0, 1.12), .020, None, "timber_light", 10)
    b.ball((x, 0, 1.24), .045, "wear_yellow", 14, 8)
    b.make("MarketBasket", c)
    k = B(1)                                        # open at the top, so fruit falls in
    for i in range(10):
        t = 2 * math.pi * (i + .5) / 10
        k.box((.53 * math.sin(t), -.53 * math.cos(t), .25), (.36, .06, .50), "timber", t, 0)
    k.cyl((0, 0, 0), (0, 0, .05), .50, None, "timber", 10)
    k.box((x, 0, .6), (.16, .16, 1.2), "timber", 0, 0)
    k.make("COL_MarketBasket", c)


def pack_rack(c):
    """A log bench with a peg board: put the tools down, take the pack."""
    b = B(23)
    for s in (-1, 1):
        post(b, s * .62, .10, 1.42)
    b.box((0, .10, 1.18), (1.40, .07, .24), "timber_light", 0, .014)
    for x in (-.40, .05, .42):
        b.cyl((x, .07, 1.17), (x, -.09, 1.21), .018, .016, "timber", 10)
        b.ball((x, -.095, 1.211), .024, "timber", 10, 6)
    b.box((0, -.16, .36), (1.50, .52, .07), "timber_light", 0, .016)
    for s in (-1, 1):
        b.box((s * .60, -.16, .17), (.12, .44, .33), "timber", 0, .014)
    # where the toolbox goes: its outline in yellow
    for x, y, w, d in ((.40, -.33, .52, .02), (.40, -.05, .52, .02), (.15, -.19, .02, .30), (.65, -.19, .02, .30)):
        b.box((x, y, .398), (w, d, .006), "grip", 0, .001)
    b.make("PackRack", c)
    k = B(1)
    k.box((0, -.16, .20), (1.50, .52, .39), "timber", 0, 0)
    k.box((0, .10, .72), (1.36, .10, 1.44), "timber", 0, 0)
    k.make("COL_PackRack", c)


def toolbox(c):
    b = B(24)
    w, d, h = .46, .24, .17
    b.box((0, 0, h / 2), (w, d, h), "tool_red", 0, .014)
    b.box((0, 0, h + .004), (w + .012, d + .012, .020), "wear_buckle", 0, .006)
    b.prism([(-d / 2, h + .012), (d / 2, h + .012), (d * .30, h + .070), (-d * .30, h + .070)], -w / 2, w / 2, "tool_red")
    for s in (-1, 1):
        b.box((s * .13, -d / 2 - .008, h + .002), (.050, .018, .060), "steel", 0, .005)
        b.box((s * .13, 0, h + .098), (.022, .030, .070), "wear_buckle", 0, .006)
        for y in (-1, 1):
            b.box((s * (w / 2 - .02), y * (d / 2 - .02), .010), (.055, .055, .028), "wear_buckle", 0, .008)
    b.cyl((-.16, 0, h + .130), (.16, 0, h + .130), .019, None, "wear_buckle", 12)
    b.box((0, -d / 2 - .003, .085), (.13, .008, .065), "wear_cream", 0, .004)
    o = len(b.v)                                    # a small spanner on the label
    b.box((0, 0, 0), (.066, .006, .013), "wear_buckle", 0, .002)
    b.ring((.036, 0, 0), (0, 1, 0), .012, .005, "wear_buckle", 12, 5)
    b.ring((-.036, 0, 0), (0, 1, 0), .010, .0045, "wear_buckle", 12, 5)
    moved(b, o, Matrix.Translation((0, -d / 2 - .009, .085)) @ Matrix.Rotation(.5, 4, 'Y'))
    b.make("Toolbox", c)


def book_stack(c):
    b = B(25)
    z = 0
    for i, (w, d, h, m, turn) in enumerate(((.46, .34, .075, "book_a", .1), (.42, .32, .060, "book_b", -.15), (.44, .30, .085, "book_c", .22), (.38, .29, .055, "book_a", -.05), (.40, .30, .070, "book_b", .30))):
        for zz, hh, mm, ww in ((h / 2, h * .74, "page", .97), (h * .065, h * .13, m, 1), (h * .935, h * .13, m, 1)):
            b.box((0, 0, z + zz), (w * ww, d * ww, hh), mm, turn, .004)
        q = Matrix.Rotation(turn, 4, 'Z') @ V((-w / 2, 0, 0))
        b.box((q.x, q.y, z + h / 2), (.022, d, h), m, turn, .009)
        z += h
    for s in (-1, 1):                               # an open book on top
        rows = [[V((s * (.005 + .155 * j / 8), y, z + .012 + .026 * math.sin(math.pi * (.12 + .80 * j / 8)))) for j in range(9)] for y in (-.12, 0, .12)]
        C.sheet(b, rows, "page", s < 0)
        b.box((s * .083, 0, z + .005), (.170, .262, .010), "book_c", 0, .003)
        for i in range(5):
            b.box((s * .085, -.080 + .036 * i, z + .040), (.100, .008, .002), "wear_buckle", 0, .0005)
    b.make("BookStack", c)
    k = B(1)
    k.box((0, 0, z / 2), (.44, .34, z), "timber", 0, 0)
    k.make("COL_BookStack", c)


def towel_box(c):
    """A bather's things: a low box with a striped towel over it."""
    b = B(26)
    W, D, H = .62, .44, .36
    b.box((0, 0, H / 2), (W - .04, D - .04, H - .02), "timber", 0, .006)
    for k in range(3):
        z = .06 + (H - .08) * (k + .5) / 3
        for s in (-1, 1):
            b.box((0, s * (D / 2 - .012), z), (W, .024, .085), "white", 0, .006)
            b.box((s * (W / 2 - .012), 0, z), (.024, D - .02, .085), "white", 0, .006)
    b.box((0, 0, H), (W + .02, D + .02, .030), "white", 0, .008)
    strip = curve([V((0, -D / 2 - .030, .10)), V((0, -D / 2 - .032, .22)), V((0, -D / 2 - .022, H + .010)), V((0, -D / 2 + .05, H + .026)), V((0, 0, H + .024)), V((0, D / 2 - .05, H + .026)), V((0, D / 2 + .022, H + .010)), V((0, D / 2 + .032, .24))], 4)
    for i, m in enumerate(("towel", "white", "towel", "wear_yellow", "towel", "white", "towel")):
        x0 = -.21 + .06 * i
        for off, turn in ((.006, False), (-.004, True)):
            C.sheet(b, [[p + V((x, 0, 0)) + V((0, 0 if abs(p.y) < D / 2 else math.copysign(off, p.y), off if abs(p.y) < D / 2 else 0)) for x in (x0, x0 + .06)] for p in strip], m, turn)
    b.make("TowelBox", c)
    k = B(1)
    k.box((0, 0, H / 2 + .01), (W, D, H + .02), "timber", 0, 0)
    k.make("COL_TowelBox", c)


def podium(c):
    """The winner's step, with a star: here the shoes wait for whoever lands the stunt."""
    b = B(27)
    b.box((0, 0, .06), (.92, .66, .12), "timber", 0, .02)
    b.box((0, 0, .36), (.80, .54, .50), "banner_blue", 0, .03)
    b.box((0, 0, .625), (.90, .64, .05), "wear_cream", 0, .018)
    star = [(math.sin(math.pi * i / 5) * (.155 if i % 2 == 0 else .068), math.cos(math.pi * i / 5) * (.155 if i % 2 == 0 else .068)) for i in range(10)]
    for y, turn in ((-.270, 1), (.270, -1)):
        vs = [V((x * turn, y, .36 + z)) for x, z in star] + [V((x * .8 * turn, y - .022 * turn, .36 + z * .8)) for x, z in star] + [V((0, y - .030 * turn, .36))]
        b.add(vs, [[i, (i + 1) % 10, 10 + (i + 1) % 10, 10 + i] for i in range(10)] + [[10 + i, 10 + (i + 1) % 10, 20] for i in range(10)], "wear_yellow", False)
    b.make("Podium", c)
    k = B(1)
    k.box((0, 0, .325), (.90, .64, .65), "timber", 0, 0)
    k.make("COL_Podium", c)


# ------------------------------------------------------------ all together
ITEMS = {                                           # objects, icon: eye, middle, width
    "StrawHat": (("StrawHat",), (-.75, -1.25, .62), (0, 0, .045), .78),
    "HardHat": (("HardHat",), (-.75, -1.25, .50), (0, -.02, .070), .54),
    "FairwayVisor": (("FairwayVisor",), (-.75, -1.25, .62), (0, -.055, .010), .56),
    "Sunglasses": (("HeadGlasses",), (-.55, -1.3, .30), None, .42),
    "ReadingGlasses": (("ReadingGlasses",), (-.55, -1.3, .30), None, .42),
    "SwimGoggles": (("SwimGoggles",), (-.55, -1.3, .40), (0, -.02, -.01), .52),
    "MarketApron": (("ApronSkirt", "ApronBib"), (-.55, -1.4, .20), (0, -.10, .640), .66),
    "TrailPack": (("TrailPack",), (.65, 1.3, .30), (0, .06, .71), .64),
    "BlueSneakers": (("SneakerL", "SneakerR"), (-.95, -1.1, .75), (0, -.05, .080), .50),
}
CARRIER = {"ApronSkirt": PELVIS, "ApronBib": CHEST, "TrailPack": CHEST, "SneakerL": V((.115, 0, A.ANKLE)), "SneakerR": V((-.115, 0, A.ANKLE)), "ReadingGlasses": HEAD, "SwimGoggles": HEAD}
HATS = {"StrawHat": .020, "HardHat": .016, "FairwayVisor": .004}


def dress(*names):
    """Puts pieces where the body carries them and shows only these."""
    for n in names:
        o = bpy.data.objects[n]
        if n in HATS:
            o.matrix_world = Matrix.Translation(HEAD + V((0, .006, HATS[n]))) @ TILT
        elif n in CARRIER:
            o.matrix_world = Matrix.Translation(CARRIER[n])


def pictures():
    icons = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "UI", "Icons")
    shots = os.environ.get("OSB_WEAR_SHOTS")
    only = [n for n in os.environ.get("OSB_WEAR_ONLY", "").split(",") if n]
    bpy.context.view_layer.update()
    for name, (parts, eye, at, wide) in ITEMS.items():
        if only and name not in only:
            continue
        for p in parts:
            if p not in HATS:
                dress(p)
        if name == "BlueSneakers":                  # side by side, one a little ahead
            bpy.data.objects["SneakerL"].matrix_world = Matrix.Translation((.085, .02, .085)) @ Matrix.Rotation(-.12, 4, 'Z')
            bpy.data.objects["SneakerR"].matrix_world = Matrix.Translation((-.085, -.04, .085)) @ Matrix.Rotation(.10, 4, 'Z')
        elif name in HATS:
            bpy.data.objects[parts[0]].matrix_world = Matrix.Identity(4)
        elif parts[0] in ("SwimGoggles",):
            bpy.data.objects[parts[0]].matrix_world = Matrix.Identity(4)
        middle = V(at) if at else HC + V((0, -.12, .045))
        C.only(*parts)
        C.studio(middle + V(eye), middle, (320, 320), wide, os.path.join(icons, name + ".png"))
    C.only("Head", "HeadCrown", "HeadEyes")
    if not only or "EyesBare" in only:
        C.studio(HEAD + V((-.55, -1.3, .16)), HEAD + V((0, -.08, -.03)), (320, 320), .46, os.path.join(icons, "EyesBare.png"))
        C.only(*[n for n in bpy.data.collections["OSB_WearBody"].objects.keys() if not n.startswith(("HandOpen",))])
        C.studio(V((-.75, -1.4, .95)), V((0, -.03, .60)), (320, 320), 1.32, os.path.join(icons, "BodyBare.png"))
        C.studio(V((.75, 1.4, 1.05)), V((0, 0, .60)), (320, 320), 1.32, os.path.join(icons, "BackBare.png"))
        C.only("FootL", "FootR", "ShinL", "ShinR")
        C.studio(V((-.95, -1.1, .80)), V((0, -.05, .11)), (320, 320), .56, os.path.join(icons, "FeetBare.png"))
    if not shots or os.environ.get("OSB_WEAR_NOLOOKS"):
        return
    bpy.context.scene.cycles.samples = 16
    want = os.environ.get("OSB_WEAR_LOOKS", "").split(",")
    if "spots" in want:
        for n, wide in (("Scarecrow", 1.9), ("StarterPost", 2.6), ("MarketBasket", 2.4), ("PackRack", 2.1), ("Toolbox", .8), ("BookStack", .8), ("TowelBox", 1.1), ("Podium", 1.2)):
            C.only(n)
            o = bpy.data.objects[n]
            m = sum((o.matrix_world @ V(q) for q in o.bound_box), V((0, 0, 0))) / 8
            C.studio(m + V((-.9, -2.2, .9)), m, (380, 380), wide, os.path.join(shots, "spot_%s.png" % n))
        return
    body = [n for n in bpy.data.collections["OSB_WearBody"].objects.keys() if not n.startswith("HandOpen")]
    looks = {"bare": ((), ("HeadGlasses",)), "sun": (("HeadGlasses",), ()), "visor_apron": (("HeadGlasses", "FairwayVisor", "ApronSkirt", "ApronBib"), ()),
             "straw_reading_pack": (("StrawHat", "ReadingGlasses", "TrailPack"), ("HeadCrown",)), "hard_goggles_shoes": (("HardHat", "SwimGoggles", "SneakerL", "SneakerR"), ("HeadCrown", "FootL", "FootR"))}
    for look, (on, off) in looks.items():
        if look not in want:
            continue
        dress(*[n for n in on if n != "HeadGlasses"])
        C.only(*[n for n in body if n not in off and n != "HeadGlasses"], *on)
        for view, eye in (("front", (-.8, -1.6, .35)), ("back", (.8, 1.6, .45))):
            bpy.context.scene.cycles.samples = 24
            C.studio(V((0, -.02, .62)) + V(eye), V((0, -.02, .62)), (520, 620), 1.55, os.path.join(shots, "%s_%s.png" % (look, view)))


FILES = {
    "FairwayVisor": ["FairwayVisor"], "StrawHat": ["StrawHat"], "HardHat": ["HardHat"], "ReadingGlasses": ["ReadingGlasses"],
    "SwimGoggles": ["SwimGoggles"], "MarketApron": ["ApronBib", "ApronSkirt"], "TrailPack": ["TrailPack"], "BlueSneakers": ["SneakerL", "SneakerR"],
    "Scarecrow": ["Scarecrow", "COL_Scarecrow"], "StarterPost": ["StarterPost", "COL_StarterPost"], "MarketBasket": ["MarketBasket", "COL_MarketBasket"],
    "PackRack": ["PackRack", "COL_PackRack"], "Toolbox": ["Toolbox"], "BookStack": ["BookStack", "COL_BookStack"],
    "TowelBox": ["TowelBox", "COL_TowelBox"], "Podium": ["Podium", "COL_Podium"],
}


def export_files(made):
    left = {o.name for o in made}
    for name, parts in FILES.items():
        c = collection("OSB_File_" + name)
        for part in parts:
            c.objects.link(bpy.data.objects[part])
            left.remove(part)
        export(c, name + ".fbx", True)
        for part in parts:
            c.objects.unlink(bpy.data.objects[part])
    assert not left, "in no model file: %s" % sorted(left)


def build():
    body = collection("OSB_WearBody")
    A.orangutan(body)
    bpy.context.view_layer.update()
    coat = Coat([bpy.data.objects[n] for n in ("Chest", "Pelvis")])
    c = collection("OSB_Wearables")
    visor(c)
    straw_hat(c)
    hard_hat(c)
    reading_glasses(c)
    goggles(c)
    apron(c, coat)
    pack(c, coat)
    shoe(c, 1)
    shoe(c, -1)
    for o in c.objects:                             # each piece is exported around its own origin
        o.location = (0, 0, 0)
    out = not os.environ.get("OSB_WEAR_NOEXPORT")
    s = collection("OSB_WearSpots")
    scarecrow(s)
    starter_post(s)
    market_basket(s)
    pack_rack(s)
    toolbox(s)
    book_stack(s)
    towel_box(s)
    podium(s)
    if out:
        export_files(list(c.objects) + list(s.objects))
    for o in list(c.objects) + list(s.objects):
        print("[note] %s %d triangles, %d materials" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), len(o.data.materials)))
    pictures()
