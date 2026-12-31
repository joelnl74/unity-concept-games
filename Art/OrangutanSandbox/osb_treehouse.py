"""The home of the orangutan: one giant cedar, the house in it, the lookout across the rope bridge, the clearing below and the
five cedars with a hold beside the track. Called by osb_level.build() and osb_world.hillside(); everything goes into Level.fbx.

The tree is built round the middle of its trunk, with z = 0 on the planks of the deck (x east, y north), and its objects stand
there. Names: Treehouse is solid as drawn, NC_Treehouse* has no collision, COL_Treehouse* is collision only. The trunk, its roots
and its six big boughs collide as the plain shapes in old_trunk(); what is drawn follows those shapes, so change both or none.
"""
import math
import os
import random

import bmesh
import numpy as np
from mathutils import Matrix
from osb_core import PALETTE, TEX, UP, B, V, hexv, save_tex
from osb_shops import Q
from osb_street import blossom

PALETTE.update({
    "treehouse_bark": ("7B5233", .95, 0, 0, "treehouse_bark", 2.4),
    "treehouse_iron": ("343D46", .5, .2), "treehouse_bolt": ("A9B0B6", .38, .6), "treehouse_dark": ("4A2C1C", .95),
    "treehouse_cut": ("D9A968", .9), "treehouse_ring": ("B98248", .9), "treehouse_room": ("C98F55", .85),
    "treehouse_canvas": ("F7BE43", .85), "treehouse_yellow": ("F3B52E", .6), "treehouse_rope": ("D8AE68", .95),
    "treehouse_shingle_a": ("7C6A66", .92), "treehouse_shingle_b": ("6B5B5A", .92), "treehouse_shingle_c": ("8C7871", .92),
    "treehouse_stone": ("9A9893", .9), "treehouse_stone_b": ("878683", .9), "treehouse_hammock": ("3F8F8A", .9),
    "treehouse_fire_glow": ("FFB63E", .5, 0, 1.6),
})
WOOD, IRON, BOLT, BARK, ROPE, SAIL, DARK = ("cedar", "treehouse_iron", "treehouse_bolt", "treehouse_bark", "treehouse_rope",
                                            "treehouse_canvas", "treehouse_dark")
LANTERN, LAMP, WINDOW = "lamp_glow", "shop_lamp_glow", "shop_window_glow"
GREENS = ("leaf_lime", "leaf_b", "leaf_a", "leaf_c")       # from sunlit to shaded
GROUND = -4.2                                              # the clearing, seen from the deck
STAIR = 7.5 * math.pi / 6                                  # direction in which the stairs go down


def _p(deg, r=5.25):
    return r * math.cos(math.radians(deg)), r * math.sin(math.radians(deg))


# outline of the deck, anticlockwise: twelve-sided as it always was, with a square bay for the house in the east
DECK = [_p(180), _p(210), _p(240), (0, -5.25), (4.4, -5.25), (7.15, -3.0), (7.15, 5.4), (0, 5.4), _p(120), _p(150)]
HX0, HX1, HY0, HY1 = 1.15, 6.90, 0.0, 5.10                 # the house
WALL, RIDGE = 2.75, 4.95                                   # height of the walls and of the ridge
MID = (HX0 + HX1) / 2
SLOPE = math.atan2(RIDGE - WALL, MID - HX0)
LOOK_A, LOOK_R, LOOK_W = math.radians(165), 13.2, 1.95     # the lookout tree and half the width of its platform
LOOK = V((LOOK_R * math.cos(LOOK_A), LOOK_R * math.sin(LOOK_A), .45))
HOLD_TREES = ((-75, 58.5), (-84.5, 70), (-73.5, 80), (-61, 91.5), (-50, 84))


# ---------------------------------------------------------------- texture
def _field(n, cx, cy, seed, octaves=3):
    """Soft noise that tiles, with its own number of cells in each direction."""
    r = np.random.default_rng(seed)
    out, amp, tot = np.zeros((n, n)), 1.0, 0.0

    def axis(c):
        t = np.arange(n) * c / n
        i = t.astype(int)
        f = t - i
        return i % c, (i + 1) % c, f * f * (3 - 2 * f)
    for o in range(octaves):
        a, b = cx * 2 ** o, cy * 2 ** o
        g = r.random((b, a))
        (x0, x1, fx), (y0, y1, fy) = axis(a), axis(b)
        row = g[:, x0] * (1 - fx) + g[:, x1] * fx
        out += amp * (row[y0] * (1 - fy)[:, None] + row[y1] * fy[:, None])
        tot += amp
        amp *= .5
    return out / tot


def make_bark(n=512):
    """Broad painted ribs of bark that part and join, darker between them. No light and no shadow in it, only the crevices."""
    y, x = np.mgrid[0:n, 0:n]
    warp = (_field(n, 3, 3, 5) - .5) * 92 + (_field(n, 7, 4, 6) - .5) * 16
    ribs = 9
    s = (x + warp) * ribs / n
    k = np.abs((s % 1) - .5) * 2                                              # 0 on the crest, 1 in the groove
    cell = (np.floor(s) % ribs).astype(int)
    tone = np.random.default_rng(9).uniform(-.10, .10, ribs)[cell]
    fine, broad = _field(n, 64, 6, 12, 2) - .5, _field(n, 4, 3, 13) - .5
    groove = np.clip((k - .50 - .34 * (_field(n, 9, 5, 14) - .5)) / .50, 0, 1) ** 1.6 * np.clip((_field(n, 5, 4, 15) - .30) * 3.4, .25, 1)
    lit = np.clip(.60 + tone + .30 * fine + .42 * broad - .26 * k, 0, 1)[..., None]
    c = hexv("6E4430") * (1 - lit) + hexv("B07A52") * lit
    save_tex("treehouse_bark", c * (1 - groove[..., None] * .42))


if not os.path.exists(os.path.join(TEX, "osb_treehouse_bark.png")):
    make_bark()


# ---------------------------------------------------------------- builder
def _spline(keys, n=5):
    k = [V(p) for p in keys]
    k = [k[0] * 2 - k[1]] + k + [k[-1] * 2 - k[-2]]
    out = []
    for i in range(1, len(k) - 2):
        a, b, c, d = k[i - 1:i + 3]
        for j in range(n):
            t = j / n
            out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [k[-2]]


def _between(xs, ys, x):
    for (a, b), (c, d) in zip(zip(xs, xs[1:]), zip(ys, ys[1:])):
        if x <= b:
            return c + (d - c) * max(0, (x - a) / (b - a))
    return ys[-1]


def _dir(a):
    return V((math.cos(a), math.sin(a), 0))


def buttress(t, z, z0, roots):
    """How far the roots push the trunk out in direction t at height z. roots: (angle, width, reach at z0)."""
    return sum(reach * math.exp(-(((t - a + math.pi) % (2 * math.pi) - math.pi) / w) ** 2) * math.exp(-(z - z0) / .85) for a, w, reach in roots)


class T(Q):
    """The builder of the shops with bark, timbers between two points, bolts, boulders and foliage."""

    def __init__(self, seed=1):
        super().__init__(seed)
        self.vuv, self.shade = {}, {}

    # -- wood
    def place_uv(self, m, u, v, c, L, H):
        """A timber is one piece however long it is: its grain is stretched rather than cut by a joint."""
        q = super().place_uv(m, u, v, c, min(L, 3.0), H)
        if q and L > 3.0 and self.tex(m) == "cedar":
            k = 2.0 / L
            u0 = q[1] + q[0].dot(V(c))
            q = (V(u) * V(q[0]).length * k * 1.0, u0 - V(u).dot(V(c)) * V(q[0]).length * k, q[2], q[3])
        return q

    def sheet(self, rows, m, uvs=None):
        """Smooth skin over a grid of points; the normals come from the grid. A row that ends where it began is a ring."""
        a, n = len(rows), len(rows[0])
        G = [[V(p) for p in r] for r in rows]
        ring = n > 3 and (G[0][0] - G[0][-1]).length < 1e-4
        nor = []
        for i in range(a):
            nn = []
            for j in range(n):
                u = G[min(i + 1, a - 1)][j] - G[max(i - 1, 0)][j]
                v = G[i][j + 1 if j < n - 1 else 1] - G[i][j - 1 if j else n - 2] if ring else G[i][min(j + 1, n - 1)] - G[i][max(j - 1, 0)]
                q = v.cross(u)
                nn.append(q.normalized() if q.length > 1e-9 else UP.copy())
            nor.append(nn)
        o = len(self.v)
        self.loft(G, m, nor, False)
        for i, r in enumerate(uvs or ()):
            for j, q in enumerate(r):
                self.vuv[o + i * n + j] = q

    def trunk(self, zs, radius, seed, n=60, ribs=15, depth=.045, roots=(), lean=None, tile=2.4):
        """Trunk with ribs of bark. radius(z) is the middle of the ribs."""
        r = random.Random(seed)
        a0, a1, a2, k0, k1 = r.uniform(0, 6.28), r.uniform(0, 6.28), r.uniform(0, 6.28), r.uniform(.25, .7), r.uniform(.5, 1.1)
        rows, uvs = [], []
        around = max(1, round(2 * math.pi * radius(zs[len(zs) // 2]) / tile))
        for z in zs:
            R, (x, y) = radius(z), lean(z) if lean else (0, 0)
            row, uv = [], []
            for j in range(n + 1):
                t = 2 * math.pi * (j % n) / n
                w = .55 * math.sin(z * k0 + a0 + 2 * math.sin(t)) + .5 * math.sin(z * k1 + a1 + 3 * t)
                c = (math.sin(ribs * t + w * 1.5) * .5 + .5) ** .55
                k = R * (1 + depth * (1.6 * c - 1) + depth * .5 * math.sin(3 * t + z * .35 + a2)) + buttress(t, z, zs[0], roots)
                row.append((x + k * math.cos(t), y + k * math.sin(t), z))
                uv.append((around * j / n, z / tile / 1.5))
            rows.append(row)
            uvs.append(uv)
        self.sheet(rows, BARK, uvs)

    def limb(self, keys, rs, n=10, cut=False, steps=5, ribs=.05):
        """Bough along a curve. rs: thickness at every key. cut: a sawn end."""
        P = _spline(keys, steps)
        R = [_between(range(len(keys)), rs, i / steps) for i in range(len(P))]
        tan = [(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized() for i in range(len(P))]
        a = tan[0].orthogonal().normalized()
        rows, uvs, L = [], [], 0
        around = max(1, round(2 * math.pi * max(rs) / 1.6))
        for i, (p, t, r) in enumerate(zip(P, tan, R)):
            a = (a - t * a.dot(t)).normalized()
            q = t.cross(a)
            L += (p - P[i - 1]).length if i else 0
            rows.append([p + (a * math.cos(6.2832 * (j % n) / n) + q * math.sin(6.2832 * (j % n) / n)) * r * (1 + ribs * (1 if j % 2 else -1)) for j in range(n + 1)])
            uvs.append([(around * j / n, L / 3) for j in range(n + 1)])
        self.sheet(rows, BARK, uvs)
        if cut:
            self.sawn(P[-1], tan[-1], R[-1])
        return P

    def sawn(self, p, d, r, n=14):
        """End grain with rings."""
        xf = Matrix.Translation(V(p)) @ V(d).to_track_quat('Z', 'Y').to_matrix().to_4x4()
        cut, ring = "treehouse_cut", "treehouse_ring"
        self.lathe([(r * 1.03, -.02, BARK), (r * .97, .014, ring), (r * .86, .018, cut), (r * .52, .018, ring), (r * .44, .018, cut), (0, .02, cut)], n, xf)

    def beam(self, a, b, w, h, m=WOOD, bev=.028):
        """Timber from a to b, w wide and h high."""
        a, b = V(a), V(b)
        d = b - a
        self.rbox((a + b) / 2, (d.length, w, h), m, bev, math.atan2(d.y, d.x), 0, -math.asin(max(-1, min(1, d.z / d.length))))

    def bolt(self, p, n, r=.042):
        xf = Matrix.Translation(V(p)) @ V(n).to_track_quat('Z', 'Y').to_matrix().to_4x4()
        self.lathe([(r * 1.35, -.004, BOLT), (r * 1.1, .024, BOLT), (0, .038, BOLT)], 7, xf, 75)

    def rope(self, pts, r=.028, n=6):
        self.tube(pts, r, ROPE, n)

    def stone(self, c, size, seed, m="treehouse_stone", sub=3):
        """Big smooth boulder, flattened by a few soft planes."""
        r = random.Random(seed)
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1)
        planes = [(V((r.gauss(0, 1), r.gauss(0, 1), r.gauss(.2, .8))).normalized(), r.uniform(.66, .86)) for _ in range(7)]
        f, g = r.uniform(0, 6.28), r.uniform(0, 6.28)
        turn = Matrix.Rotation(r.uniform(0, 6.28), 3, 'Z')
        for v in bm.verts:
            p = v.co.copy()
            k = min([1.0] + [1 - (p.dot(q) - e) * .82 for q, e in planes if p.dot(q) > e])
            p = p * k * (1 + .05 * math.sin(3 * p.x + f) * math.cos(3 * p.y + g))
            v.co = turn @ V((p.x * size[0], p.y * size[1], p.z * size[2]))
        bm.normal_update()
        o = len(self.v)
        self.add([V(c) + v.co for v in bm.verts], [[v.index for v in q.verts] for q in bm.faces], m, True)
        for v in bm.verts:
            self.nv[o + v.index] = v.normal.copy()
        bm.free()

    # -- leaves
    def finger(self, root, tip, n, W, m, soft, open_=(.5, 1), sway=.8, arch=.10, fold=.30):
        """One pointed leaf, folded along its middle: 6 triangles, seen from both sides. It is still where it grows and moves
        most at the tip."""
        root, tip, n = V(root), V(tip), V(n)
        d = tip - root
        L = d.length
        d = d / L
        s = d.cross(n)
        s = s.normalized() if s.length > 1e-3 else d.orthogonal().normalized()
        n = s.cross(d).normalized()
        w = W / 2
        at = lambda t: root + d * L * t + n * L * arch * 4 * t * (1 - t)
        for sg in (-1, 1):
            o = len(self.v)
            pts = [(0, 0), (.26, .82), (.60, .88), (1, 0), (.5, 0)]
            self.add([at(t) + s * sg * w * k - n * w * fold * k for t, k in pts], [[0, 1, 4], [1, 2, 4], [2, 3, 4]], m, True)
            for i, (t, k) in enumerate(pts):
                q = (n + s * sg * (fold * .55 + k * .30) - d * (.5 - t) * arch * 3).normalized()
                self.nv[o + i] = (q + soft * .9).normalized()
                self.shade[o + i] = (open_[0] + (open_[1] - open_[0]) * t, sway * t)

    def frond(self, p, d, up, L, m, soft, open_=(.45, 1.0), pairs=3, droop=.30, wide=.50, slim=.44, web=.52):
        """Spray of a cedar bough: leaves in pairs along a hanging rib, all pointing forward, ending in one long finger."""
        p, d = V(p), V(d).normalized()
        s = d.cross(V(up)).normalized()
        up = s.cross(d).normalized()
        rib = lambda t: p + d * L * t - UP * droop * L * t * t
        if web:                                                               # a broad dark leaf underneath joins the fingers to one shape
            self.finger(p - up * L * .035, rib(.93) - up * L * .035, up, L * web, GREENS[min(3, GREENS.index(m) + 2)], soft, (open_[0] * .7, open_[1] * .72), .7, -droop * .22)
        for i in range(pairs):
            t = .06 + .64 * i / max(1, pairs - 1)
            q = rib(t)
            tan = (rib(t + .05) - q).normalized()
            a = math.radians(64 - 30 * t + self.r.uniform(-5, 5))
            ll = L * wide * (1.05 - .45 * abs(t - .22) - .35 * max(0, t - .4)) * self.r.uniform(.92, 1.08)
            o = open_[0] + (open_[1] - open_[0]) * t
            for sg in (-1, 1):
                dd = tan * math.cos(a) + s * sg * math.sin(a) - UP * (.18 + .20 * self.r.random())
                self.finger(q, q + dd.normalized() * ll, up + s * sg * .30, ll * slim, m, soft, (o * .72, min(1, o + .22)), .5 + .4 * t)
        q = rib(.70)
        self.finger(q, q + (rib(1) - rib(.72)).normalized() * L * .36, up, L * .36 * (slim + .04), m, soft, (open_[1] * .78, open_[1]), 1)

    def blob(self, c, rad, k=.3):
        """Dark heart of a crown, so that no sky shines through."""
        o = len(self.v)
        self.ball(c, rad, "leaf_c", 9, 6)
        self.shade.update({i: (k, 0) for i in range(o, len(self.v))})

    # -- result
    def join(self, o, at=(0, 0, 0)):
        """Adds another builder of this kind, moved to a place."""
        v0, f0, at = len(self.v), len(self.f), V(at)
        self.merge(o, Matrix.Translation(at))
        self.vuv.update({v0 + i: q for i, q in o.vuv.items()})
        self.shade.update({v0 + i: q for i, q in o.shade.items()})
        self.uv.update({f0 + f: (q[0], q[1] - q[0].dot(at), q[2], q[3] - q[2].dot(at)) for f, q in o.uv.items() if q})

    def make(self, name, coll, at=(0, 0, 0)):
        ob = super().make(name, coll)
        uv = ob.data.uv_layers[0].data
        for l in ob.data.loops if self.vuv else ():
            q = self.vuv.get(l.vertex_index)
            if q:
                uv[l.index].uv = q
        ob.location = at
        return ob


# ---------------------------------------------------------------- foliage of a cedar
def bough(w, l, keys, rs, R, bare=.36, rows=4, tone=0, under=True, spread=.44, steps=3, n=8, pairs=3, web=.52):
    """One bough along keys: bare wood near the trunk, then sprays on both sides and a long tip, darker ones hanging below."""
    r = l.r
    w.limb(keys, rs, n, steps=steps)
    P = _spline(keys, 5)
    d = V((P[-1].x - P[0].x, P[-1].y - P[0].y, 0)).normalized()
    s = V((-d.y, d.x, 0))
    m = len(P) - 1

    def at(t):
        i = min(int(t * m), m - 1)
        return P[i].lerp(P[i + 1], t * m - i)
    soft = (d * .45 + UP).normalized()
    pick = lambda k: GREENS[max(0, min(3, int(round(k + tone + r.uniform(-.55, .55)))))]
    for i in range(rows):
        h = i / max(1, rows - 1)
        t = bare + (.90 - bare) * h
        p = at(t)
        f = (at(min(1, t + .08)) - at(t - .02)).normalized()
        L = R * spread * (1.02 - .55 * abs(h - .30)) * r.uniform(.9, 1.1)
        for sg in (-1, 1):
            a = math.radians(60 - 22 * h + r.uniform(-8, 8))
            l.frond(p + UP * .04, f * math.cos(a) + s * sg * math.sin(a), UP + s * sg * .25, L, pick(.55), soft, (.50, 1.0), pairs, .34, web=web)
        if under and i < rows - 1:
            sg = 1 if (i + int(P[-1].x * 9)) % 2 else -1
            l.frond(p - UP * R * .03, f * .55 + s * sg * .6 - UP * .55, UP * .6 + f, L * .82, pick(2.6), (d * .5 + UP * .4).normalized(), (.34, .66), 2, .40, .58, .52)
    l.frond(at(.84), at(1) - at(.84) - UP * .06 * R, UP, R * min(.42, spread * 1.1), pick(.2), soft, (.60, 1.0), 3, .30, web=web)


def crown(w, l, zs, reach, radius, seed, count=(7, 5), lean=None, rows=4, bare=.36, rise=.10, fall=.12, spread=.44, thick=.34, tone=0, pairs=3, n=7, steps=2, web=.52):
    """Tiers of boughs up a trunk. reach(z): how far they go, radius(z): the trunk."""
    r = random.Random(seed)
    turn = r.uniform(0, 6)
    for i, z in enumerate(zs):
        f = i / max(1, len(zs) - 1)
        m = round(count[0] + (count[1] - count[0]) * f)
        turn += 2.4
        for j in range(m):
            a = turn + 2 * math.pi * (j + r.uniform(-.16, .16)) / m
            R, zz = reach(z) * r.uniform(.88, 1.12), z + r.uniform(-.35, .35) * (1 - f * .5)
            d, s = _dir(a), _dir(a + math.pi / 2) * r.uniform(-.06, .06) * R
            base = V((*(lean(zz) if lean else (0, 0)), zz)) + d * radius(zz) * .6
            up, k = R * rise * (1 + f), max(.045, radius(zz) * thick)
            keys = [base, base + d * R * .30 + UP * up * .75, base + d * R * .62 + s + UP * up * .9, base + d * R * .90 + s * 1.5 - UP * R * fall * (1 - .6 * f)]
            bough(w, l, keys, [k, k * .66, k * .40, k * .14], R, bare * (1 - .5 * f), rows if f < .8 else rows - 1, tone + .35 - .7 * f, f < .85, spread, steps, n, pairs, web)


def tip(l, p, L):
    """The leader: sprays that reach up round the very top."""
    for i in range(5):
        d = _dir(i * 1.257)
        l.frond(V(p) - UP * .08 * i, d * .5 + UP * .9, d + UP * .5, L, GREENS[i % 2], UP, (.7, 1), 3, .5)


# ---------------------------------------------------------------- the tree
ROOTS = [(i * .9, .17 + .03 * (i % 3), 2.15) for i in range(7)]
FORKS = [i * 1.047 + .3 for i in range(6)]                 # directions of the six big boughs


def trunk_r(z):
    return _between((GROUND - 1, GROUND + 1.4, GROUND + 11, 14, 22.5), (2.0, 1.45, .90, .52, .08), z)


def lean(z):
    return .2 * min(1, max(0, (z - GROUND - 1.4) / 9.6)), 0


def old_trunk(k):
    """Collision of the trunk, the roots and the big boughs. These shapes stay as they are: climbing depends on them."""
    z = GROUND
    k.cyl((0, 0, z - 1), (0, 0, z + 1.4), 2.0, 1.45, "bark", 12)
    k.cyl((0, 0, z + 1.4), (.2, 0, z + 11), 1.45, .9, "bark", 12)
    for i in range(7):
        d = _dir(i * .9)
        k.cyl(d * 1.2 + UP * (z + .9), d * 3.3 + UP * (z - .5), .5, .18, "bark", 8)
    for a in FORKS:
        k.cyl((0, 0, z + 7.5), _dir(a) * 5 + UP * (z + 10.5), .5, .2, "bark", 8)


def the_tree(b, n, l):
    zs = [GROUND - .6 + .26 * i for i in range(13)] + [GROUND + 3.2 + .7 * i for i in range(8)] + [5.0 + 2.2 * i for i in range(9)]
    n.trunk(zs, trunk_r, 3, 64, 16, .062, ROOTS, lean)
    # the six big boughs: bare to the end of their collision, then they bend down with their sprays
    for i, a in enumerate(FORKS):
        d = _dir(a)
        A, E = UP * (GROUND + 7.5), d * 5 + UP * (GROUND + 10.5)
        R = 8.6 + .5 * (i % 2)
        keys = [A + (E - A) * .12, A + (E - A) * .5, A + (E - A) * .96, d * (R * .80) + UP * (E.z + .85), d * R + UP * (E.z - .15)]
        bough(n, l, keys, [.50, .36, .20, .12, .05], R * .86, .46, 6, .15, True, .32, 3, 12, 4, .22)
    reach = lambda z: _between((7, 9, 14, 19, 22.5), (7.6, 7.0, 4.8, 2.6, .9), z)
    crown(n, l, [7.6, 9.3], reach, trunk_r, 19, (7, 7), lean, 5, .30, .10, .12, .34, .34, -.2, n=6, web=.34)
    crown(n, l, [11.2, 13.2, 14.9, 16.6, 18.3, 19.9, 21.2], reach, trunk_r, 12, (7, 5), lean, 3, .30, .10, .12, .48, .34, -.2, n=5)
    tip(l, (*lean(22), 22.2), 1.5)
    for z, k in ((9.6, 2.3), (13, 1.7), (16.5, 1.05)):
        l.blob((*lean(z), z), (k, k, 1.7))
    # a sawn limb under the deck
    d = _dir(math.radians(263))
    b.limb([d * .9 - UP * 2.35, d * 2.6 - UP * 1.95, d * 6.6 - UP * 1.35], [.58, .42, .36], 14, True)
    # boards to climb by, up the south-east side to the deck
    for i in range(6):
        a, z = math.radians(290 + 14 * i), GROUND + .55 + .56 * i
        d = _dir(a)
        s = V((-d.y, d.x, 0))
        r = trunk_r(z) + max(buttress(a + e, z, GROUND - .6, ROOTS) for e in (-.2, 0, .2)) * .8
        n.rbox(d * (r + .15) + UP * z, (.62, .96, .17), WOOD, .035, a)
        for e in (-.33, .33):
            n.bolt(d * (r + .46) + s * e + UP * z, d, .036)


# ---------------------------------------------------------------- the deck
def clip(y):
    """West and east end of the deck at y."""
    xs = [ax + (bx - ax) * (y - ay) / (by - ay) for (ax, ay), (bx, by) in zip(DECK, DECK[1:] + DECK[:1]) if ay != by and min(ay, by) - 1e-6 <= y <= max(ay, by) + 1e-6]
    return min(xs), max(xs)


def rail(b, n, k, p, q, posts=(True, True), h=1.04, step=1.55):
    """Railing of the pictures: thick posts, a broad cap, three dark bars. b solid, n without collision, k collision."""
    p, q = V((*p, 0)[:3]), V((*q, 0)[:3])
    d = q - p
    L, rz = d.length, math.atan2(d.y, d.x)
    u = V((math.cos(rz), math.sin(rz), 0))
    m = max(1, round(L / step))
    for i in range(m + 1):
        if i == 0 and not posts[0] or i == m and not posts[1]:
            continue
        b.rbox(p.lerp(q, i / m) + UP * (h / 2 - .10), (.17, .17, h + .06), WOOD, .025, rz)
    b.beam(p + UP * (h - .01) - u * .11, q + UP * (h - .01) + u * .11, .25, .10, WOOD, .03)
    for t in (.26, .50, .74):
        n.tube([p + UP * t, q + UP * t], .026, IRON, 6, (False, False))
    k.box((p + q) / 2 + UP * h / 2, (L, .10, h), "deck", rz, .01, 0, -math.asin(d.z / L))


def reach_of(d):
    """How far the deck goes from the middle of the trunk in direction d."""
    best = 99
    for (ax, ay), (bx, by) in zip(DECK, DECK[1:] + DECK[:1]):
        c = (bx - ax) * d.y - (by - ay) * d.x
        t = ((bx - ax) * ay - (by - ay) * ax) / c if abs(c) > 1e-6 else -1
        s = (ay * d.x - ax * d.y) / c if abs(c) > 1e-6 else -1
        best = min(best, t) if t > 0 and -1e-6 <= s <= 1 + 1e-6 else best
    return best


def the_deck(b, n, k):
    # planks from west to east, laid between the rims
    y, w = -5.25, .305
    while y < 5.39:
        y1 = min(y + w, 5.4)
        (a0, c0), (a1, c1) = clip(min(y + .001, 5.39)), clip(y1 - .001)
        cuts = [0]
        for c in sorted((b.r.uniform(.12, .5), b.r.uniform(.5, .88))) + [1]:
            if c - cuts[-1] > .12:
                cuts.append(c)
        cuts[-1] = 1
        for s, t in zip(cuts, cuts[1:]):
            p = [V((a0 + (c0 - a0) * s, y, 0)), V((a0 + (c0 - a0) * t, y, 0)), V((a1 + (c1 - a1) * t, y1, 0)), V((a1 + (c1 - a1) * s, y1, 0))]
            if all(math.hypot(q.x, q.y) < 1.15 for q in p):
                continue
            e, mid = .014, sum(p, V((0, 0, 0))) / 4
            i = [p[0] + V((e * .6, e, 0)), p[1] + V((-e * .6, e, 0)), p[2] + V((-e * .6, -e, 0)), p[3] + V((e * .6, -e, 0))]
            uv = b.place_uv(WOOD, V((1, 0, 0)), V((0, 1, 0)), mid, 2 * max(abs(q.x - mid.x) for q in p) + .04, y1 - y)
            b.quad(i, UP, WOOD, uv)
            b.quad([q - UP * .10 for q in i], -UP, WOOD, uv)
            for j, o in enumerate(((0, -1, 0), (1, 0, 0), (0, 1, 0), (-1, 0, 0))):
                o = (V(o) * .8 + UP * .6)
                b.quad([p[j] - UP * .018, p[(j + 1) % 4] - UP * .018, i[(j + 1) % 4], i[j]], [o, o, UP, UP], WOOD, uv)
        y = y1
    b.quad([V((*q, -.085)) for q in DECK][::-1], -UP, DARK)
    # the rim: a thick beam with a nosing board on top
    for p, q in zip(DECK, DECK[1:] + DECK[:1]):
        p, q = V((*p, 0)), V((*q, 0))
        u, L = (q - p).normalized(), (q - p).length
        out = V((u.y, -u.x, 0))
        b.beam(p - UP * .21 - out * .06 - u * .03, q - UP * .21 - out * .06 + u * .03, .17, .36, WOOD, .03)
        b.beam(p - UP * .028 - out * .06 - u * .035, q - UP * .028 - out * .06 + u * .035, .34, .095, WOOD, .03)
        m = max(2, round(L / 1.35))
        for j in range(m):
            n.bolt(p + u * (.32 + (L - .64) * j / (m - 1)) - UP * .22 + out * .027, out, .046)
    # joists and big diagonal braces with bolts
    for a, r, z in ((8, 6.3, -3.0), (38, 6.2, -3.0), (68, 0, 0), (90, 4.7, -2.7), (118, 4.4, -2.6), (142, 4.4, -2.6), (165, 4.4, -2.6), (190, 4.4, -2.6), (212, 0, 0), (238, 4.4, -2.6), (263, 0, 0), (288, 0, 0), (312, 5.6, -2.9), (338, 6.3, -3.1)):
        d = _dir(math.radians(a))
        b.beam(d * 1.0 - UP * .27, d * (reach_of(d) - .12) - UP * .27, .19, .30, WOOD, .025)
        if not r:
            continue
        A, E, s = d * (trunk_r(z) - .10) + UP * z, d * r - UP * .42, V((-d.y, d.x, 0))
        b.beam(A, E, .25, .33, WOOD, .04)
        for t in (.14, .90):
            for sg in (-1, 1):
                n.bolt(A.lerp(E, t) + s * sg * .127, s * sg, .06)
    for y in (-2.4, 4.9):                                                # the bay of the house stands on posts too
        b.beam((1.0, y, -.33), (7.0, y, -.33), .19, .26, WOOD, .025)
    for x, y in ((6.7, 4.9), (6.7, -2.4)):
        b.rbox((x, y, GROUND / 2 - .45), (.30, .30, -GROUND), WOOD, .045)
        b.stone((x, y, GROUND + .10), (.46, .46, .32), 40 + int(y))
    # railings, open where the stairs and the bridge arrive
    pt = [V((x * .977, y * .977, 0)) for x, y in DECK]
    rail(b, n, k, pt[2], pt[3])
    rail(b, n, k, pt[3], (4.32, -5.12), (False, True))
    rail(b, n, k, (4.32, -5.12), (7.02, -2.94), (False, True))
    rail(b, n, k, (7.02, -2.94), (7.02, -.30), (False, False))
    rail(b, n, k, pt[0], pt[1])
    u, m = (pt[0] - pt[9]).normalized(), (pt[9] + pt[0]) / 2
    rail(b, n, k, pt[9], m - u * .66)
    rail(b, n, k, m + u * .66, pt[0], (True, False))
    rail(b, n, k, pt[8], pt[9], (True, False))
    rail(b, n, k, (0, 5.27), pt[8], (True, False))
    rail(b, n, k, (HX0, 5.27), (0, 5.27), (False, False))


def the_stairs(b, n):
    foot, top = _dir(STAIR) * 12 + UP * GROUND, _dir(STAIR) * 5
    side, d = V((-math.sin(STAIR), math.cos(STAIR), 0)), (top - foot).normalized()
    for i in range(17):
        q = foot.lerp(top, (i + .5) / 17)
        b.rbox((q.x, q.y, q.z - .01), (.46, 1.86, .12), WOOD, .03, STAIR)
    for s in (-1, 1):
        o = side * s * .98
        b.beam(foot + o - UP * .14 - d * .1, top + o - UP * .14 + d * .05, .15, .34, WOOD, .03)
        for t in (.03, .27, .51, .75, .965):
            c = foot.lerp(top, t) + o
            b.rbox((c.x, c.y, c.z + .43), (.15, .15, 1.16), WOOD, .025, STAIR)
            n.bolt(c + side * s * .078 - UP * .06, side * s, .04)
        b.beam(foot + o + UP, foot.lerp(top, .985) + o + UP, .19, .10, WOOD, .03)
        for h in (.36, .66):
            n.tube([foot.lerp(top, .03) + o + UP * h, foot.lerp(top, .965) + o + UP * h], .024, IRON, 6, (False, False))


# ---------------------------------------------------------------- the house
DOORS, ROUND, RR = (3.92, 6.42, .06, 2.28), (2.52, 1.62), .66
FACE = {"S": ((1, 0, 0), (0, -1, 0)), "W": ((0, -1, 0), (-1, 0, 0)), "E": ((0, 1, 0), (1, 0, 0)), "N": ((-1, 0, 0), (0, 1, 0))}


def frame(n, O, side, u0, u1, w0, w1, mull=(1, 1), t=.09, glow=True):
    """Dark frame with bars and, for a small window, its pane: dark glass by day, lit in the evening like those of the homes."""
    U, N = (V(q) for q in FACE[side])
    rz = math.atan2(U.y, U.x)
    c = lambda u, w, k=0: V(O) + U * u + UP * w + N * k
    um, wm = (u0 + u1) / 2, (w0 + w1) / 2
    for u in (u0, u1):
        n.rbox(c(u, wm, .02), (t, .15, w1 - w0 + t), IRON, .02, rz)
    for w in (w0, w1):
        n.rbox(c(um, w, .022), (u1 - u0 + t, .16, t), IRON, .02, rz)
    for i in range(1, mull[0] + 1):
        n.rbox(c(u0 + (u1 - u0) * i / (mull[0] + 1), wm, .03), (t * .62, .10, w1 - w0), IRON, .012, rz)
    for i in range(1, mull[1] + 1):
        n.rbox(c(um, w0 + (w1 - w0) * i / (mull[1] + 1), .028), (u1 - u0, .09, t * .55), IRON, .012, rz)
    if glow:
        n.quad([c(u0, w0, .012), c(u1, w0, .012), c(u1, w1, .012), c(u0, w1, .012)], N, "window_lit_a")


def pendant(n, x, y, z, top, r=.24):
    n.tube([(x, y, top), (x, y, z + .20)], .012, IRON, 5, (False, False))
    xf = Matrix.Translation((x, y, z))
    n.lathe([(r, 0, "treehouse_yellow"), (r * .74, .11, "treehouse_yellow"), (r * .30, .19, "treehouse_yellow"), (.03, .24, "treehouse_yellow")], 12, xf, 80)
    n.lathe([(0, .02, LAMP), (r, 0, LAMP)], 12, xf)
    n.ball((x, y, z + .01), r * .42, LAMP, 8, 5)


def the_room(n):
    """What can be seen through the round window and the doors."""
    x0, x1, y0, y1, h = HX0 + .12, HX1 - .12, HY0 + .10, 2.7, 2.7
    room, q = "treehouse_room", n.quad
    q([(x0, y1, 0), (x1, y1, 0), (x1, y1, h), (x0, y1, h)], (0, -1, 0), room)
    q([(x0, y0, 0), (x0, y1, 0), (x0, y1, h), (x0, y0, h)], (1, 0, 0), room)
    q([(x1, y1, 0), (x1, y0, 0), (x1, y0, h), (x1, y1, h)], (-1, 0, 0), room)
    q([(x0, y0, .012), (x1, y0, .012), (x1, y1, .012), (x0, y1, .012)], UP, WOOD)
    q([(x0, y0, h), (x1, y0, h), (x1, y1, h), (x0, y1, h)], -UP, room)
    q([(4.45, y1 - .03, .95), (5.95, y1 - .03, .95), (5.95, y1 - .03, 2.0), (4.45, y1 - .03, 2.0)], (0, -1, 0), WINDOW)     # lit window to the back room
    for x in (4.45, 5.2, 5.95):
        n.rbox((x, y1 - .06, 1.475), (.07, .07, 1.12), WOOD, .01)
    for z in (.95, 2.0):
        n.rbox((5.2, y1 - .06, z), (1.6, .08, .08), WOOD, .01)
    n.quad([(x0 + .1, y1 - .02, .9), (4.2, y1 - .02, .9), (4.2, y1 - .02, 2.3), (x0 + .1, y1 - .02, 2.3)], (0, -1, 0), WINDOW)   # the glow behind the shelves
    for z in (.95, 1.40, 1.85):
        n.rbox((2.75, y1 - .16, z), (2.8, .28, .05), "@oak_dark", .01)
        x = 1.45
        while x < 4.05:
            w, t = n.r.uniform(.07, .13), n.r.uniform(.20, .32)
            if n.r.random() < .72:
                n.slab((x, y1 - .15, z + .025 + t / 2), (w * .92, .18, t), n.r.choice(("@teal", "@cream", "@tomato", "@sun", "@leaf", "@navy_light", "@paper")), "FLRT")
            x += w
    for x, y, z in ((2.25, .95, 1.72), (2.95, 1.5, 1.50), (4.55, 1.0, 1.72), (5.75, 1.3, 1.80), (5.2, 2.0, 1.62)):
        pendant(n, x, y, z, h)
    n.lathe([(0, .70, "@oak"), (.62, .70, "@oak"), (.62, .76, "@oak"), (0, .76, "@oak")], 14, Matrix.Translation((5.1, 1.6, 0)))
    n.tube([(5.1, 1.6, 0), (5.1, 1.6, .7)], .06, "@oak_dark", 7)


def the_house(b, n, g):
    rows = [0, *[.24 * i for i in range(1, 12)], WALL]
    cx, cz = ROUND
    b.wall((0, HY0, 0), *FACE["S"], HX0, HX1, 0, WALL, WOOD, rows, 1.9, ((cx - RR, cx + RR, cz - RR, cz + RR), DOORS), "ff", DARK)
    b.wall((HX0, 0, 0), *FACE["W"], -HY1, -HY0, 0, WALL, WOOD, rows, 2.0, (), "ff", DARK)
    b.wall((HX1, 0, 0), *FACE["E"], HY0, HY1, 0, WALL, WOOD, rows, 2.0, (), "ff", DARK)
    b.wall((0, HY1, 0), *FACE["N"], -HX1, -HX0, 0, WALL, WOOD, rows, 2.0, (), "ff", DARK)
    half = MID - HX0
    for y, N in ((HY0, V((0, -1, 0))), (HY1, V((0, 1, 0)))):                  # gables: rows of planks cut to the slope
        for i in range(10):
            z0, z1, e = WALL + i * .24, min(WALL + (i + 1) * .24, RIDGE), .012
            if z1 - z0 < .03:
                break
            w0, w1 = half * (RIDGE - z0 - e) / (RIDGE - WALL), half * (RIDGE - z1 + e) / (RIDGE - WALL)
            b.quad([V((MID - w0, y, z0 + e)), V((MID + w0, y, z0 + e)), V((MID + w1, y, z1 - e)), V((MID - w1, y, z1 - e))], N, WOOD,
                   b.place_uv(WOOD, V((1, 0, 0)), UP, V((MID, y, (z0 + z1) / 2)), 2 * w0, z1 - z0))
        b.quad([V((HX0, y - N.y * .02, WALL)), V((HX1, y - N.y * .02, WALL)), V((MID, y - N.y * .02, RIDGE))], N, DARK)
    the_room(n)
    # round window with cross bars
    ri, ro = .60, .80
    for i in range(24):                                                       # what the ring leaves open of the square hole
        a0, a1 = i * math.pi / 12, (i + 1) * math.pi / 12
        k = [RR * 1.03 / max(abs(math.cos(a)), abs(math.sin(a))) for a in (a0, a1)]
        b.quad([(cx + ri * math.cos(a0), HY0 - .004, cz + ri * math.sin(a0)), (cx + k[0] * math.cos(a0), HY0 - .004, cz + k[0] * math.sin(a0)),
                (cx + k[1] * math.cos(a1), HY0 - .004, cz + k[1] * math.sin(a1)), (cx + ri * math.cos(a1), HY0 - .004, cz + ri * math.sin(a1))], (0, -1, 0), WOOD)
    n.lathe([(ro, -.02, IRON), (ro, .07, IRON), (ro - .035, .105, IRON), (ri + .035, .105, IRON), (ri, .07, IRON), (ri, -.10, IRON)], 32,
            Matrix.Translation((cx, HY0, cz)) @ Matrix.Rotation(math.pi / 2, 4, 'X'), 50)
    for w, h in ((.085, 1.24), (1.24, .085)):
        n.rbox((cx, HY0 - .035, cz), (w, .10, h), IRON, .018)
    for i in range(8):
        a = i * math.pi / 4 + .39
        n.bolt((cx + .70 * math.cos(a), HY0 - .107, cz + .70 * math.sin(a)), (0, -1, 0), .022)
    g.quad([(cx + ri * 1.02 * math.cos(i * math.pi / 12), HY0 + .015, cz + ri * 1.02 * math.sin(i * math.pi / 12)) for i in range(24)], (0, -1, 0), "glass")
    # sliding doors: dark frame, three leaves
    u0, u1, w0, w1 = DOORS
    frame(n, (0, HY0, 0), "S", u0, u1, w0 + .02, w1, (0, 0), .10, False)
    for i in range(3):
        a, c = u0 + (u1 - u0) * i / 3, u0 + (u1 - u0) * (i + 1) / 3
        for u in (a + .045, c - .045):
            n.rbox((u, HY0 + .06, (w0 + w1) / 2), (.07, .05, w1 - w0), IRON, .01)
        for w, t in ((w0 + .12, .10), (w1 - .08, .08), (1.05, .04)):
            n.rbox(((a + c) / 2, HY0 + .06, w), (c - a, .05, t), IRON, .01)
    for x in (4.68, 5.66):
        n.tube([(x, HY0 + .03, .95), (x, HY0 - .05, .98), (x, HY0 - .05, 1.30), (x, HY0 + .03, 1.33)], .014, BOLT, 6)
    g.quad([(u0, HY0 + .06, w0), (u1, HY0 + .06, w0), (u1, HY0 + .06, w1), (u0, HY0 + .06, w1)], (0, -1, 0), "glass")
    # windows to the east and north, and the small one in the gable
    frame(n, (HX1, 0, 0), "E", .75, 1.95, .95, 2.05)
    frame(n, (HX1, 0, 0), "E", 3.2, 4.4, .95, 2.05)
    frame(n, (0, HY1, 0), "N", -4.9, -3.5, .95, 2.05)
    frame(n, (0, HY0, 0), "S", MID - .34, MID + .34, 3.02, 3.70, (1, 1), .085)
    # posts, plates and sill beams
    for x, y in ((HX1, HY0), (HX1, HY1), (HX0, HY1)):
        b.rbox((x, y, WALL / 2), (.24, .24, WALL), WOOD, .035)
    b.rbox((3.60, HY0 - .03, WALL / 2), (.18, .18, WALL), WOOD, .03)
    for y in (HY0 - .03, HY1 + .03):
        b.beam((HX0 - .1, y, WALL), (HX1 + .16, y, WALL), .22, .24, WOOD, .03)
    for x in (HX0 - .03, HX1 + .03):
        b.beam((x, 1.1 if x < 2 else HY0, .10), (x, HY1, .10), .12, .20, WOOD, .025)
    roof(b, n)


def roof(b, n):
    over, y0, y1 = .62, HY0 - .85, HY1 + .55
    c, s = math.cos(SLOPE), math.sin(SLOPE)
    L = (MID - HX0 + over) / c                                                # along the slope, from the ridge to the eave
    top = V((MID, 0, RIDGE + .16))
    in_trunk = lambda p: math.hypot(p.x - .1, p.y) < trunk_r(p.z) - .12
    for sg in (-1, 1):
        d, N = V((sg * c, 0, -s)), V((sg * s, 0, c))
        b.rbox(top + d * L / 2 + V((0, (y0 + y1) / 2, 0)), (L, y1 - y0, .10), WOOD, .02, 0, 0, sg * SLOPE)
        for i in range(8):                                                    # rafters; the outer two are the thick boards of the gable
            edge = i in (0, 7)
            w, h = (.17, .30) if edge else (.13, .20)
            base = top - N * (.05 + h / 2) + V((0, y0 + .10 + (y1 - y0 - .20) * i / 7, 0))
            a, e = base + d * (.02 if edge else L * .58), base + d * (L - (0 if edge else .06))
            b.beam(a, e, w, h, WOOD, .035 if edge else .025)
            if edge:
                o = V((0, -1 if i == 0 else 1, 0))
                for t in (.40, L * .5, L - .3):
                    n.bolt(base + d * t + o * w / 2, o, .04)
        rows = 11                                                             # shingles, each with its own width, tone and tilt
        step = (L + .05) / rows
        for i in range(rows):
            y = y0 - .05 - (b.r.uniform(0, .22) if i % 2 else 0)
            while y < y1 + .05:
                w = b.r.uniform(.34, .56)
                a, e = max(y, y0 - .05) + .008, min(y + w, y1 + .05) - .008
                y += w
                t0, t1 = i * step - .02, (i + 1) * step + .07 + b.r.uniform(-.02, .02)
                h1, bev = .118 + b.r.uniform(-.008, .012), .022
                p = lambda t, yy, h: top + d * t + N * h + V((0, yy, 0))
                if e - a < .08 or in_trunk(p(t0, a, 0)) and in_trunk(p(t1, e, 0)):
                    continue
                m = b.r.choice(("treehouse_shingle_a", "treehouse_shingle_a", "treehouse_shingle_b", "treehouse_shingle_c"))
                n.quad([p(t0, a, .058), p(t0, e, .058), p(t1 - bev, e, h1), p(t1 - bev, a, h1)], N, m)
                n.quad([p(t1 - bev, a, h1), p(t1 - bev, e, h1), p(t1, e, h1 - bev), p(t1, a, h1 - bev)], [N, N, N + d, N + d], m)
                n.quad([p(t1, a, h1 - bev), p(t1, e, h1 - bev), p(t1, e, .05), p(t1, a, .05)], d, m)
                for yy, o in ((a, -1), (e, 1)):
                    n.quad([p(t0, yy, .04), p(t1, yy, .04), p(t1, yy, h1 - bev), p(t0, yy, .058)], V((0, o, 0)), m)
    y = y0 - .06
    while y < y1:                                                             # ridge caps
        e = min(y + .46, y1 + .06)
        for sg in (-1, 1):
            d, N = V((sg * c, 0, -s)), V((sg * s, 0, c))
            r = top + UP * .19
            q = [r + V((0, y, 0)), r + V((0, e, 0)), top + d * .26 + N * .15 + V((0, e, 0)), top + d * .26 + N * .15 + V((0, y, 0))]
            n.quad(q, [N + UP, N + UP, N, N], "treehouse_shingle_b")
            n.quad([q[3], q[2], q[2] - N * .06, q[3] - N * .06], d, "treehouse_shingle_b")
            n.quad([q[0], q[3], q[3] - N * .08, q[0] - UP * .14], (0, -1, 0), "treehouse_shingle_b")
        y += .44
    b.beam((MID, y0 - .10, RIDGE - .10), (MID, HY0 + .1, RIDGE - .10), .20, .28, WOOD, .035)
    x, y = MID + 1.25, 2.7                                                    # chimney
    z = RIDGE - math.tan(SLOPE) * 1.25
    b.rbox((x, y, z + .75), (.50, .50, 1.9), IRON, .05)
    z += .25
    n.rbox((x, y, z + 1.10), (.58, .58, .10), IRON, .03)
    n.rbox((x, y, z + 1.52), (.40, .40, .22), IRON, .03)
    n.rbox((x, y, z + 1.68), (.64, .64, .12), IRON, .04)


# ---------------------------------------------------------------- things on the deck
def canvas(n, A, B_, C, D, sag=.32, m=8):
    """Sail between four corners with hollow edges, hanging in the middle. A thin hem gives it body."""
    A, B_, C, D = V(A), V(B_), V(C), V(D)
    mid = (A + B_ + C + D) / 4
    rows = []
    for i in range(m + 1):
        row = []
        for j in range(m + 1):
            u, v = j / m, i / m
            U, W = 4 * u * (1 - u), 4 * v * (1 - v)
            pull = .55 * (U * (1 - W) + W * (1 - U))
            row.append(((A * (1 - u) + B_ * u) * (1 - v) + (D * (1 - u) + C * u) * v).lerp(mid, .30 * pull) - UP * sag * (U * W * .75 + .25 * pull))
        rows.append(row)
    n.sheet(rows, SAIL)
    n.sheet([[p - UP * .022 for p in r[::-1]] for r in rows], SAIL)
    edge = rows[0] + [r[m] for r in rows[1:]] + rows[m][-2::-1] + [r[0] for r in rows[-2::-1]]
    n.tube([p - UP * .01 for p in edge], .022, SAIL, 5, (False, False))
    for p in (A, B_, C, D):
        n.ring(p + (p - mid).normalized() * .04, UP, .045, .012, BOLT, 10, 5)


def chair(b, x, y, a):
    R = Matrix.Rotation(a, 3, 'Z')
    at = lambda u, v, z: V((x, y, z)) + R @ V((u, v, 0))
    b.soft(at(0, 0, .46), (.50, .48, .10), .045, "treehouse_yellow", R, 2)
    b.soft(at(0, .25, .80), (.50, .09, .52), .04, "treehouse_yellow", R @ Matrix.Rotation(-.16, 3, 'X'), 2)
    for u in (-.19, .19):
        for v in (-.18, .18):
            b.tube([at(u, v, .42), at(u * 1.12, v * 1.3, 0)], .022, IRON, 6)


def table(b, n, x, y):
    xf = Matrix.Translation((x, y, 0))
    b.lathe([(0, .70, WOOD), (.50, .70, WOOD), (.53, .725, WOOD), (.53, .755, WOOD), (.50, .78, WOOD), (0, .78, WOOD)], 20, xf)
    b.lathe([(.30, 0, IRON), (.30, .03, IRON), (.05, .06, IRON), (.045, .70, IRON)], 12, xf)
    for dx, dy, m in ((-.20, .08, "@cream"), (.22, -.06, "@teal_light")):
        n.lathe([(.035, .78, m), (.05, .80, m), (.052, .88, m), (.044, .88, m), (.040, .82, "@choc"), (0, .82, "@choc")], 10, Matrix.Translation((x + dx, y + dy, 0)))


def flower_box(b, l, p, u, out, w, heads=8, hang=5, box=True, long=1.05):
    """Timber box with pink hydrangeas, a cushion of leaves and green that hangs over the front."""
    p, u, out = V(p), V(u).normalized(), V(out).normalized()
    r = l.r
    if box:
        rz = math.atan2(u.y, u.x)
        b.rbox(p + UP * .16, (w, .34, .34), WOOD, .035, rz)
        b.rbox(p + UP * .33, (w + .08, .42, .07), WOOD, .025, rz)
    top = p + UP * .34
    for _ in range(int(w * 26)):
        s, o = r.uniform(-.5, .5) * w, r.uniform(-.17, .17)
        d = u * (s / w * 1.1 + r.uniform(-.3, .3)) + out * (o * 3.4 + .12 + r.uniform(-.2, .2)) + UP * r.uniform(.25, 1.0)
        q, L = top + u * s + out * o, r.uniform(.26, .42)
        l.finger(q, q + d.normalized() * L, out * .4 + UP if d.z > .2 else out, L * .52, r.choice(GREENS[:3]), UP * .6 + out * .5, (.45, 1), .6)
    for i in range(heads):
        s = (i + .5 + r.uniform(-.25, .25)) / heads - .5
        c = top + u * s * w * .94 + out * (.10 * (1 if i % 2 else -1) + .05) + UP * (.26 + r.uniform(-.03, .08) + (0 if i % 2 else .05))
        blossom(l, c, r.uniform(.15, .19), UP * .9 + out * .5)
    for i in range(hang):                                                     # trailing green
        q = top + u * w * ((i + .5 + r.uniform(-.3, .3)) / hang - .5) + out * .18
        L = r.uniform(.42, 1) * long
        m = int(L / .105)
        for j in range(m):
            t = j / m
            c = q - UP * L * t + out * (.09 * math.sin(t * 2.5) + .05)
            for sg in (-1, 1):
                a, ll = u * sg * r.uniform(.5, .9) - UP * .75 + out * .35, r.uniform(.17, .23) * (1 - .35 * t)
                l.finger(c, c + a.normalized() * ll, out + UP * .3, ll * .66, r.choice(GREENS[:3]), out * .8 + UP * .3, (.55, 1), .6)


def crate(b, n, c, s=.86, rz=0):
    """Wooden crate with a frame of boards."""
    c, h, R = V(c), s * .72, Matrix.Rotation(rz, 3, 'Z')
    b.rbox(c, (s * .92, s * .92, h), WOOD, .02, rz)
    for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        n.rbox(c + R @ V((sx * s * .45, sy * s * .45, 0)), (.11, .11, h + .05), WOOD, .02, rz)
    for k in range(4):
        o, t = R @ _dir(k * math.pi / 2), R @ _dir((k + 1) * math.pi / 2)
        for z in (-1, 1):
            n.rbox(c + o * s * .475 + UP * z * h * .42, (.05, s * .88, .12), WOOD, .015, rz + k * math.pi / 2)
            for e in (-1, 1):
                n.bolt(c + o * s * .505 + t * s * .42 * e + UP * z * h * .42, o, .022)


def lantern(n, c, s=1.0):
    """Dark metal lantern with a warm light. c is its middle."""
    c = V(c)
    n.rbox(c, (.17 * s, .17 * s, .22 * s), LANTERN, .02)
    for sx in (-1, 1):
        for sy in (-1, 1):
            n.slab(c + V((sx * .095 * s, sy * .095 * s, 0)), (.03 * s, .03 * s, .27 * s), IRON, "FKLR")
    n.rbox(c - UP * .14 * s, (.25 * s, .25 * s, .045 * s), IRON, .012)
    n.rbox(c + UP * .15 * s, (.29 * s, .29 * s, .05 * s), IRON, .015)
    n.lathe([(.13 * s, .17 * s, IRON), (.04 * s, .26 * s, IRON), (0, .27 * s, IRON)], 8, Matrix.Translation(c))


def lift(b, n):
    """Luggage lift at the south-east corner of the house: tall post, beam, pulley and a crate on a rope."""
    x, y, top = 7.02, -.18, 4.15
    b.rbox((x, y, top / 2), (.28, .28, top + .1), WOOD, .04)
    b.beam((x - .55, y, top), (x + 2.95, y, top), .24, .27, WOOD, .04)
    b.beam((x + .06, y, top - 1.55), (x + 1.65, y, top - .10), .19, .22, WOOD, .035)
    for p in ((x, y - .145, top), (x + .26, y - .10, top - 1.35), (x + 1.42, y - .10, top - .31)):
        n.bolt(p, (0, -1, 0), .05)
    px, pz = x + 2.45, top - .46
    n.rbox((px, y, top - .24), (.10, .20, .26), IRON, .02)
    n.lathe([(0, -.05, IRON), (.17, -.05, IRON), (.20, -.03, IRON), (.15, 0, IRON), (.20, .03, IRON), (.17, .05, IRON), (0, .05, IRON)], 16, Matrix.Translation((px, y, pz)) @ Matrix.Rotation(math.pi / 2, 4, 'X'), 40)
    for sg in (-1, 1):
        n.bolt((px, y + sg * .05, pz), (0, sg, 0), .05)
    c = V((px + .17, y, .95))
    knot = c + UP * .92
    n.rope([(px + .17, y, pz), knot], .030)
    n.rope([(px - .17, y, pz), (px - .7, y - .10, top - 1.0), (x + .9, y - .16, top - 1.95), (x + .10, y - .17, 1.35)], .026)
    for i in range(3):
        n.ring((x, y, 1.18 + .075 * i), UP, .205, .032, ROPE, 10, 4)
    n.ball(knot, .075, ROPE, 8, 6)
    n.ball(knot + UP * .13, .055, ROPE, 8, 6)
    for sx in (-1, 1):
        for sy in (-1, 1):
            n.rope([knot, knot + V((sx * .16, sy * .16, -.26)), c + V((sx * .36, sy * .36, .34))], .024, 5)
    crate(b, n, c)


def edge_of(i):
    """Middle, direction and outside of one side of the deck."""
    a, c = V((*DECK[i], 0)), V((*DECK[(i + 1) % len(DECK)], 0))
    u = (c - a).normalized()
    return (a + c) / 2, u, V((u.y, -u.x, 0))


def on_the_deck(b, n, l):
    for x, y, h in ((6.84, -2.90, 2.55), (3.70, -5.02, 2.80)):                # honey sail over the terrace
        b.rbox((x, y, h / 2), (.13, .13, h), IRON, .02)
        n.rbox((x, y, h), (.17, .17, .07), IRON, .02)
    canvas(n, (3.35, HY0 - .16, 2.96), (6.60, HY0 - .16, 2.84), (6.78, -2.80, 2.44), (3.76, -4.90, 2.70), .30)
    table(b, n, 5.30, -2.55)
    chair(b, 4.42, -2.85, math.radians(100))
    chair(b, 6.12, -2.20, math.radians(-75))
    lift(b, n)
    # flowers: on the south and south-east side, under the round window and beside the entrance
    flower_box(b, l, (1.9, -5.52, .22), (1, 0, 0), (0, -1, 0), 1.7, 9, 7)
    flower_box(b, l, (ROUND[0], -.33, .26), (1, 0, 0), (0, -1, 0), 1.25, 5, 5, True, .52)
    for i, w in ((4, 1.5), (0, 1.35)):
        m, u, out = edge_of(i)
        flower_box(b, l, m + out * .22 + UP * .22, u, out, w, 7, 6)
    for x in (3.60, 6.72):                                                    # lanterns beside the door and at the stairs
        n.tube([(x, HY0 - .10, 2.28), (x, HY0 - .28, 2.31), (x, HY0 - .28, 2.18)], .016, IRON, 6)
        lantern(n, (x, HY0 - .28, 1.98), .8)
    for i in (1, 2):
        lantern(n, (DECK[i][0] * .977, DECK[i][1] * .977, 1.22), .9)
    n.rbox((5.17, -.50, .025), (1.3, .62, .035), "@rug", .015)


# ---------------------------------------------------------------- lookout and bridge
def lookout(b, n, l, k, ground):
    """The second small platform, round a slim cedar to the west."""
    C, g, R = LOOK, ground - LOOK.z, LOOK_W
    lr = lambda z: _between((g - .4, g + .5, 0, 5, 13), (.80, .70, .58, .42, .07), z)
    w, f = T(31), T(32)
    w.trunk([g - .4 + .32 * i for i in range(6)] + [g + 1.7 + .8 * i for i in range(int((3.5 - g) / .8))] + [3.4 + 1.2 * i for i in range(9)], lr, 8, 32, 9, .05, [(i * 1.05 + .3, .3, .55) for i in range(6)], tile=1.8)
    b.join(w, C)
    w = T(33)
    crown(w, f, [3.7, 4.9, 6.1, 7.3, 8.5, 9.7, 10.9, 11.9], lambda z: _between((3.2, 5, 9, 13), (3.3, 3.2, 2.0, .7), z), lr, 44, (5, 4), None, 2, .24, .08, .16, .68, .24, n=4, pairs=2)
    tip(f, (0, 0, 12.6), 1.1)
    n.join(w, C)
    l.join(f, C)
    d = -_dir(LOOK_A)                                                         # towards the house
    s, rz = V((-d.y, d.x, 0)), math.atan2(d.y, d.x)
    a0, corner = LOOK_A + math.pi - math.pi / 8, math.tan(math.pi / 8)        # eight sides, one of them faces the bridge
    pts = [C + _dir(a0 + i * math.pi / 4) * R / math.cos(math.pi / 8) for i in range(8)]
    m = 13
    for i in range(m):
        u = -R + 2 * R * (i + .5) / m
        half = R - max(0, abs(u) - R * corner)
        b.rbox(C + s * u - UP * .04, (2 * half - .06, 2 * R / m - .012, .08), WOOD, .014, rz)
    for i in range(8):
        p, q = pts[i], pts[(i + 1) % 8]
        u = (q - p).normalized()
        o = V((u.y, -u.x, 0))
        b.beam(p - UP * .17 - o * .05 - u * .02, q - UP * .17 - o * .05 + u * .02, .14, .28, WOOD, .03)
        for t in (.25, .75):
            n.bolt(p.lerp(q, t) - UP * .17 + o * .02, o, .04)
        if i:
            rail(b, n, k, p.lerp(C, .06), q.lerp(C, .06), (True, i == 7), .98)
        e = _dir(a0 + i * math.pi / 4)
        b.beam(C + e * .5 - UP * 1.35, C + e * 1.65 - UP * .26, .14, .18, WOOD, .028)
    o = _dir(a0 + 2.5 * math.pi / 4)
    flower_box(b, l, C + o * (R + .16) + UP * .20, (-o.y, o.x, 0), o, 1.1, 5, 4)
    e = C + V((.60, -1.15, 0))                                                # a brass telescope that looks over the bay
    for a in range(3):
        n.tube([e + UP * 1.02, e + _dir(a * 2.09) * .26], .020, "@oak_dark", 6)
    e, v = e + UP * 1.10, V((.42, -.90, .10)).normalized()
    for a, c, r, m in ((-.42, -.12, .042, "@brass"), (-.12, .42, .058, "@brass"), (.40, .48, .070, IRON)):
        n.tube([e + v * a, e + v * c], r, m, 10)
    bridge(b, n, k)


def bridge(b, n, k):
    """Rope bridge between the two decks: boards on ropes, a rope rail. The collision is one smooth strip with sides."""
    d = _dir(LOOK_A)
    s, rz = V((-d.y, d.x, 0)), math.atan2(d.y, d.x)
    A = d * (5.25 * math.cos(math.radians(15)) + .02) - UP * .02
    E = V((LOOK.x, LOOK.y, LOOK.z - .02)) - d * (LOOK_W + .02)
    at = lambda t: A.lerp(E, t) - UP * .62 * 4 * t * (1 - t)
    m = round((E - A).length / .34)
    for i in range(m):
        t = (i + .5) / m
        q = at(t + .5 / m) - at(t - .5 / m)
        n.rbox(at(t) + s * b.r.uniform(-.02, .02) - UP * .035, (.285, 1.12, .075), WOOD, .02, rz + b.r.uniform(-.02, .02), 0, -math.asin(q.z / q.length))
    posts = 7
    for sg in (-1, 1):
        o = s * sg * .52
        high = lambda t: at(t) + o * 1.06 + UP * (.92 + .10 * abs(2 * t - 1))
        low = lambda i, z: at((i + .5) / posts) + o + UP * z
        n.rope([at(i / 14) + o - UP * .09 for i in range(15)], .034)
        n.rope([high(i / 14) for i in range(15)], .036)
        for i in range(posts):
            p, q = low(i, 0), high((i + .5) / posts)
            n.rope([p, q], .024, 5)
            n.ball(q, .062, ROPE, 7, 5)
            n.ball(p + UP * .03, .052, ROPE, 7, 5)
            if i < posts - 1:
                n.rope([low(i, .47), low(i, .47).lerp(low(i + 1, .47), .5) - UP * .04, low(i + 1, .47)], .018, 4)
        for e in (0, 1):
            p = at(e) + o * 1.08 + d * (-.13 if e == 0 else .13)
            b.rbox((p.x, p.y, p.z + .56), (.18, .18, 1.22), WOOD, .03, rz)
            for j in range(3):
                n.ring((p.x, p.y, p.z + .92 + .06 * j), UP, .125, .026, ROPE, 9, 4)
    for i in range(10):
        p, q = at(i / 10) - d * (.25 if i == 0 else 0), at((i + 1) / 10) + d * (.25 if i == 9 else 0)
        for w0, w1, z0, z1 in ((-.60, .60, -.10, .012), (.58, .66, 0, .95), (-.66, -.58, 0, .95)):
            k.add([e + s * w + UP * z for z in (z0, z1) for e, w in ((p, w0), (q, w0), (q, w1), (p, w1))],
                  [[3, 2, 1, 0], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], "deck")


# ---------------------------------------------------------------- called by osb_level.build()
def treehouse(c):
    from osb_level import TREEHOUSE, ground
    home = V((*TREEHOUSE, 10.35 - GROUND))
    b, n, l, g, k, ramp = T(55), T(56), T(57), T(59), B(58), B(1)
    the_tree(b, n, l)
    the_deck(b, n, k)
    the_stairs(b, n)
    the_house(b, n, g)
    on_the_deck(b, n, l)
    lookout(b, n, l, k, ground(home.x + LOOK.x, home.y + LOOK.y) - home.z)
    old_trunk(k)
    b.make("Treehouse", c, home)
    n.make("NC_TreehouseDetail", c, home)
    g.make("NC_TreehouseGlass", c, home)
    l.make("NC_TreehouseLeaves", c, home)
    k.make("COL_TreehouseShapes", c).location = home
    # smooth invisible ramp so the stairs are easy to run up
    foot, top, d = home + _dir(STAIR) * 12 + UP * GROUND, home + _dir(STAIR) * 5, _dir(STAIR)
    side = V((-d.y, d.x, 0)) * .9
    f2, t2 = foot + d * .5 - UP * .1, top - d * .2 + UP * .06
    ramp.add([f2 - side, f2 + side, t2 + side, t2 - side, f2 - side - UP * .4, f2 + side - UP * .4, t2 + side - UP * .4, t2 - side - UP * .4],
             [[0, 1, 2, 3], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], "deck")
    ramp.make("COL_StairRamp", c)


def cedars_with_holds(c, grab):
    """The five cedars beside the track. Their arms carry the holds cedar_0..4: trunk, arm and hold are where they always were."""
    from osb_level import TRAIL, ground
    from osb_core import B
    w, hit = T(79), B(80)
    for i, (x, y) in enumerate(HOLD_TREES):
        z = ground(x, y)
        hit.cyl((x, y, z - .5), (x, y, z + 9), .55, .30, "bark", 10)
        near = min(TRAIL, key=lambda p: math.hypot(x - p.x, y - p.y))
        d = V((near.x - x, near.y - y, 0)).normalized()
        s = V((-d.y, d.x, 0))
        tall = (13.5, 14.5, 12.5, 13.0, 12.0)[i]
        r = lambda q: _between((-.5, 9, tall), (.55, .30, .06), q)
        t = T(90 + i)
        t.trunk([-.5 + .3 * j for j in range(6)] + [1.6 + .8 * j for j in range(int((tall - 1.6) / .8) + 1)], r, 20 + i, 24, 7, .055, [(j * 1.2 + i, .32, .50) for j in range(5)], tile=1.6)
        arm = lambda u: d * u + UP * (4.0 + .2 * u / 4.4)                     # straight, .20 to .10 thick; the hold is on it, 3.3 m out
        t.limb([d * .15 + UP * 3.80, arm(1.0), arm(2.2), arm(3.3), arm(4.4), arm(5.0) + UP * .08], [.36, .19, .152, .127, .10, .04], 10, steps=4, ribs=.03)
        for m, (u, q, L, e) in enumerate(((1, 0, 1.25, 4.95), (.7, .75, 1.05, 4.8), (.7, -.75, 1.05, 4.8), (.15, 1, .85, 4.45), (.15, -1, .85, 4.45), (.9, .3, .85, 4.6), (.9, -.35, .85, 4.6))):   # leaves only beyond the hands
            t.frond(arm(e) + UP * (.06 if m < 5 else .12), d * u + s * q + UP * (.20 if m < 5 else .75), UP, L, GREENS[(2, 1, 2, 1, 1, 0, 0)[m]], UP, (.55, 1), 3, .30, web=.20)
        crown(t, t, [6.0 + (tall - 7.0) * j / 5 for j in range(6)], lambda q: _between((5.5, 7, tall), (3.3, 3.2, .8), q), r, 60 + i, (5, 3), None, 2, .24, .08, .16, .70, .24, n=4, pairs=2)
        tip(t, (0, 0, tall - .35), 1.0)
        w.join(t, (x, y, z))
        h = V((x, y, z + 4.15)) + d * 3.3
        grab("cedar_%d" % i, h.x, h.y, h.z)
    w.make("NC_BranchHolds", c)
    hit.make("COL_HoldTrunks", c)


# ---------------------------------------------------------------- the clearing, called by osb_world.hillside()
def fence(b, pts, z):
    """Chunky fence of the pictures: square posts and two rails. pts [(x, y)], z(x, y) gives the ground."""
    P = [V((x, y, z(x, y))) for x, y in pts]
    for i, p in enumerate(P):
        a = P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]
        b.rbox(p + UP * .40, (.21, .21, 1.30), WOOD, .04, math.atan2(a.y, a.x))
        for h in (.42, .82) if i else ():
            b.beam(P[i - 1] + UP * h, p + UP * h, .10, .17, WOOD, .03)


def log(b, p, q, r=.32):
    p, q = V(p), V(q)
    b.limb([p, (p + q) / 2, q], [r, r * .97, r * .93], 12, True, 2)
    b.sawn(p, p - q, r)


def fern(l, x, y, z, s, seed):
    r = random.Random(seed)
    for i in range(8):
        d = _dir(math.pi / 4 * i + r.uniform(-.25, .25))
        l.frond(V((x, y, z)) + d * .06, d * .75 + UP * r.uniform(.75, 1.15), UP - d * .3, s * r.uniform(.85, 1.15), GREENS[i % 3], UP * .8 + d * .2, (.35, 1), 5, .62, .38, .50, 0)


def camp(b, n, x, y, g):
    """Fire place with three logs to sit on."""
    for i in range(10):
        p = _dir(i * .628) * .78
        b.stone((x + p.x, y + p.y, g + .08), (.27, .24, .21), 200 + i, ("treehouse_stone", "treehouse_stone_b")[i % 2], 2)
    n.lathe([(.66, .03, DARK), (0, .07, DARK)], 14, Matrix.Translation((x, y, g)))
    o = V((x, y, g))
    for i in range(5):
        d = _dir(i * 1.257)
        n.limb([o + d * .52 + UP * .08, o + d * .24 + UP * .34, o - d * .04 + UP * .62], [.075, .07, .06], 7, False, 1)
    for a, h in ((0, .62), (2.1, .48), (4.2, .44)):                           # a small friendly flame
        m = "treehouse_fire_glow"
        n.lathe([(.02, .06, m), (.15, .20, m), (.10, .20 + h * .5, m), (0, .20 + h, m)], 8, Matrix.Translation(o + _dir(a) * .10), 80)
    for a in (.4, 2.4, 4.3):
        p, s = o + _dir(a) * 2.35 + UP * .29, _dir(a + math.pi / 2) * 1.05
        log(b, p - s, p + s)


def tent(b, n, x, y, g):
    """Honey canvas over a ridge pole, open to the south."""
    H, W, D = 2.05, 1.7, 1.75
    for sg in (-1, 1):
        rows = [[V((x + sg * W * (1 - t) ** 1.12, y + v * D, g + .02 + H * t - .16 * (1 - v * v) * t)) for t in (0, .2, .4, .6, .8, 1)] for v in (-1, -.67, -.33, 0, .33, .67, 1)]
        n.sheet(rows if sg > 0 else rows[::-1], SAIL)
        n.sheet([[p - V((sg * .03, 0, .03)) for p in q] for q in (rows[::-1] if sg > 0 else rows)], SAIL)
        n.tube([(x + sg * .10, y - D - .02, g + H - .14), (x + sg * .62, y - D - .03, g + .95), (x + sg * 1.12, y - D + .02, g + .10)], [.05, .10, .07], SAIL, 8)
        for v in (-1, 1):
            peg = V((x + sg * (W + .75), y + v * (D + .45), g + .03))
            n.rope([(x + sg * W * .47, y + v * D, g + H * .52), peg], .014, 4)
            n.rbox(peg + UP * .03, (.05, .05, .24), WOOD, .01)
            b.beam((x + sg * .72, y + v * (D + .14), g), (x - sg * .10, y + v * (D + .14), g + H + .16), .075, .075, WOOD, .015)
    n.quad([(x + W * .97, y + D - .03, g), (x - W * .97, y + D - .03, g), (x, y + D - .03, g + H)], (0, 1, 0), SAIL)
    n.quad([(x - W * .95, y + D * .4, g + .03), (x + W * .95, y + D * .4, g + .03), (x, y + D * .4, g + H * .90)], (0, -1, 0), DARK)
    b.beam((x, y - D - .25, g + H - .03), (x, y + D + .25, g + H - .03), .09, .09, WOOD, .02)
    n.soft((x, y - .5, g + .10), (1.0, 1.9, .16), .07, "@teal_light", None, 2)
    n.soft((x, y + .1, g + .22), (.62, .34, .14), .06, "@cream", None, 2)


def hammock(b, n, p, q):
    p, q = V(p), V(q)
    u = (q - p).normalized()
    s = V((-u.y, u.x, 0))
    hook = []
    for e, sg in ((p, -1), (q, 1)):
        b.beam(e - UP * .4, e + UP * 2.1 + u * sg * .22, .21, .21, WOOD, .04)
        n.ring(e + UP * 1.72 + u * sg * .18, UP, .15, .03, ROPE, 9, 4)
        hook.append(e + UP * 1.72 + u * sg * .04)
    rows = []
    for i in range(13):
        t = i / 12
        wide, c = .62 * math.sin(math.pi * (.10 + .80 * t)) ** .8, p.lerp(q, .16 + .68 * t) + UP * (1.42 - 2.9 * t * (1 - t))
        rows.append([c + s * wide * v + UP * .24 * v * v * (.6 + math.sin(math.pi * t)) for v in (-1, -.6, -.2, .2, .6, 1)])
    n.sheet(rows, "treehouse_hammock")
    n.sheet([[w - UP * .02 for w in r[::-1]] for r in rows], "treehouse_hammock")
    for h, row in zip(hook, (rows[0], rows[-1])):
        for w in row:
            n.rope([h, w], .012, 4)
    n.soft(rows[2][2] + UP * .12 + s * .08, (.36, .52, .14), .06, "treehouse_yellow", Matrix.Rotation(math.atan2(u.y, u.x), 3, 'Z') @ Matrix.Rotation(.45, 3, 'Y'), 2)


def tool_bench(b, n, x, y, g, a):
    R = Matrix.Rotation(a, 3, 'Z')
    at = lambda u, v, z: V((x, y, g + z)) + R @ V((u, v, 0))
    k = lambda u, z: at(u, .405, z)                                           # on the board behind the bench
    f = R @ V((0, -1, 0))
    for i in range(3):
        b.rbox(at(0, -.30 + .30 * i, .86), (2.8, .285, .11), WOOD, .025, a)
    for u in (-1.2, 1.2):
        for v in (-.30, .30):
            b.rbox(at(u, v, .41), (.15, .15, .82), WOOD, .03, a)
        b.rbox(at(u, .50, 1.0), (.14, .14, 2.1), WOOD, .03, a)
    b.rbox(at(0, 0, .28), (2.5, .62, .07), WOOD, .02, a)
    for i in range(4):
        b.rbox(at(0, .45, 1.10 + .245 * i), (2.55, .06, .235), WOOD, .018, a)
    n.tube([k(-.95, 1.25), k(-.95, 1.72)], .024, "@oak_dark", 6)              # hammer, saw, screwdriver, spanner, rope
    n.rbox(k(-.95, 1.76), (.24, .07, .09), IRON, .015, a)
    n.quad([k(-.48, 1.42) + f * .012, k(.10, 1.42) + f * .012, k(.10, 1.52) + f * .012, k(-.48, 1.66) + f * .012], f, "@steel")
    n.rbox(k(-.55, 1.54), (.14, .05, .24), "@oak_dark", .02, a)
    n.tube([k(.30, 1.25), k(.30, 1.55)], .032, "@tomato", 6)
    n.tube([k(.30, 1.55), k(.30, 1.82)], .013, BOLT, 6)
    n.tube([k(.58, 1.30), k(.58, 1.74)], .022, BOLT, 6)
    n.ring(k(.58, 1.80), f, .055, .020, BOLT, 10, 5)
    for i in range(2):
        n.ring(k(.98, 1.56 - .02 * i) + f * .05 * i, f, .16 - .02 * i, .032, ROPE, 14, 6)
    n.rbox(at(.75, -.05, 1.03), (.56, .30, .24), "@tomato", .03, a)
    n.tube([at(.55, -.05, 1.14), at(.55, -.05, 1.27), at(.95, -.05, 1.27), at(.95, -.05, 1.14)], .018, IRON, 6)
    n.lathe([(.11, 0, "@teal"), (.12, .02, "@teal"), (.12, .24, "@teal"), (.10, .24, "@teal"), (.10, .22, "@cream"), (0, .22, "@cream")], 12, Matrix.Translation(at(-.15, -.12, .915)))
    n.rbox(at(-.85, -.08, .95), (.62, .24, .07), WOOD, .015, a + .3)


def track_fences(b, trail, ground):
    """Along the falling side of the track, open at the trees with holds, and round the south edge of the clearing."""
    runs, last = [[]], None
    for i in range(7, 39):
        d = trail[i + 1] - trail[i]
        for t in (0, .5):
            e = trail[i].lerp(trail[i + 1], t) + V((d.y, -d.x, 0)).normalized() * 3.35
            if min(math.hypot(e.x - v.x, e.y - v.y) for v in trail) < 3.05:
                continue
            if any(math.hypot(e.x - x, e.y - y) < 2.6 for x, y in HOLD_TREES):
                runs.append([])
                last = None
            elif last is None or math.hypot(e.x - last[0], e.y - last[1]) > 2.0:
                last = (e.x, e.y)
                runs[-1].append(last)
    from osb_level import TREEHOUSE
    arc = [_dir(math.radians(252 + 98 * i / 13)) * 13.9 for i in range(14)]
    runs.append([(TREEHOUSE[0] + p.x, TREEHOUSE[1] + p.y) for p in arc])
    for run in runs:
        if len(run) > 1:
            fence(b, run, ground)


def clearing(c):
    from osb_level import TRAIL, TREEHOUSE, ground
    tx, ty = TREEHOUSE
    g = 10.36
    b, n, l = T(890), T(891), T(892)
    camp(b, n, tx + 8.6, ty - 5.7, g)
    tent(b, n, tx + 11.0, ty + 1.4, g)
    hammock(b, n, (tx - 6.4, ty + 9.2, g), (tx - 1.6, ty + 10.6, g))
    tool_bench(b, n, tx - 9, ty + 3.9, g, .5)
    for dx, dy, z, s, rz in ((-11.4, .3, 0, .80, .1), (-10.45, .25, 0, .72, -.12), (-11.35, 1.25, 0, .70, .3), (-10.95, .35, .59, .64, .35)):
        crate(b, n, (tx + dx, ty + dy, g + z + s * .36 + .02), s, rz)
    for i, t in enumerate(range(8, len(TRAIL) - 3, 6)):                       # lanterns beside the track
        d = TRAIL[t + 1] - TRAIL[t]
        o = V((-d.y, d.x, 0)).normalized() * (1 if i % 2 else -1)
        q = TRAIL[t] + o * 3.0
        q.z = ground(q.x, q.y)
        b.rbox(q + UP * .85, (.18, .18, 2.5), WOOD, .04, math.atan2(o.y, o.x))
        n.beam(q + UP * 1.98 + o * .16, q + UP * 1.98 - o * .55, .11, .13, WOOD, .03)
        n.beam(q + UP * 1.60, q + UP * 1.94 - o * .30, .08, .09, WOOD, .02)
        h = q + UP * 1.98 - o * .44
        n.rope([h - UP * .05, h - UP * .20], .012, 4)
        lantern(n, h - UP * .42, 1.05)
    track_fences(b, TRAIL, ground)
    for x, y, rz, L in ((-24, 84, .5, 4.5), (-62, 78, 1.9, 5), (-48, 77, .2, 4), (-88, 58, 1.2, 4), (-22, 107, None, 5)):       # fallen logs
        if rz is None:                                                        # across the slope
            rz = math.atan2(ground(x, y + 2) - ground(x, y - 2), ground(x + 2, y) - ground(x - 2, y)) + math.pi / 2
        p, d = V((x, y, 0)), _dir(rz) * L / 2
        z0, z1 = ground(x - d.x, y - d.y), ground(x + d.x, y + d.y)
        up = max(ground(x + d.x * k, y + d.y * k) - (z0 + z1) / 2 - (z1 - z0) / 2 * k for k in (-1, -.5, 0, .5, 1)) + .22
        log(b, p - d + UP * (z0 + up), p + d + UP * (z1 + up), .40)
    # boulders, ferns and hydrangeas at the foot of the tree, clear of the stairs and of the boards on the trunk
    at = lambda deg, r, z=0: V((tx, ty, g + z)) + _dir(math.radians(deg)) * r
    for i, (deg, d, sx, sy, sz) in enumerate(((22, 4.6, 1.15, .95, .85), (8, 5.6, .70, .62, .50), (262, 4.6, .95, .80, .70), (249, 5.6, .55, .50, .38), (150, 4.7, 1.25, 1.0, .95), (135, 5.9, .75, .68, .52),
                                              (95, 4.4, 1.0, .9, .75), (60, 4.6, 1.3, 1.05, .90), (190, 4.5, .85, .72, .60))):
        b.stone(at(deg, d, sz * .35), (sx, sy, sz), 300 + i, ("treehouse_stone", "treehouse_stone_b", "treehouse_stone")[i % 3])
    for i, (deg, d, s) in enumerate(((30, 5.8, 1.15), (276, 4.9, 1.2), (254, 5.2, 1.05), (270, 5.9, .8), (160, 5.8, 1.2), (143, 4.0, 1.3), (108, 5.3, 1.1), (75, 5.6, 1.2), (180, 5.2, .95))):
        p = at(deg, d, -.02)
        fern(l, p.x, p.y, p.z, s, 400 + i)
    for i, (deg, d) in enumerate(((342, 6.4), (150, 6.6), (258, 6.7))):
        o, p = _dir(math.radians(deg)), at(deg, d)
        flower_box(b, l, p - UP * .30, (-o.y, o.x, 0), o, 1.2, 6, 0, False)
        for j in range(12):
            q = _dir(j * .5236)
            l.frond(p + q * .15, q + UP * .55, UP, .62, GREENS[j % 3], UP * .7 + q * .4, (.4, 1), 3, .5, .5, .5, 0)
    b.make("HillThings", c)
    n.make("NC_HillDetail", c)
    l.make("NC_HillLeaves", c)
