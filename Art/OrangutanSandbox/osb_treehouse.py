"""The clearing below the treehouse and the five cedars with a hold beside the track, for Level.fbx: called by osb_level.build() and
osb_world.hillside(). Also the builder of timber, bark and leaves, and the small pieces, for the treehouse itself: that is
osb_treehouse_house.py and osb_treehouse_line.py.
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
def trunk_r(z):
    return _between((GROUND - 1, GROUND + 1.4, GROUND + 11, 14, 22.5), (2.0, 1.45, .90, .52, .08), z)


def lean(z):
    return .2 * min(1, max(0, (z - GROUND - 1.4) / 9.6)), 0


# ---------------------------------------------------------------- pieces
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


# ---------------------------------------------------------------- a window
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


# ---------------------------------------------------------------- things to put down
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


# ---------------------------------------------------------------- called by osb_level.build()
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
    for a, up in ((.4, .19), (2.4, .29), (4.3, .29)):                         # the ground falls away under the first
        p, s = o + _dir(a) * 2.35 + UP * up, _dir(a + math.pi / 2) * 1.05
        log(b, p - s, p + s)


def shell(k, rows, off):
    """Collision of a cloth: the grid of points and the same moved by off, closed all round."""
    a, n, off = len(rows), len(rows[0]), V(off)
    q = [[i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j] for i in range(a - 1) for j in range(n - 1)]
    rim = [j for j in range(n)] + [i * n + n - 1 for i in range(1, a)] + [(a - 1) * n + j for j in range(n - 2, -1, -1)] + [i * n for i in range(a - 2, 0, -1)]
    fs = q + [[a * n + i for i in f[::-1]] for f in q] + [[j, i, a * n + i, a * n + j] for i, j in zip(rim, rim[1:] + rim[:1])]
    u, v = V(rows[0][1]) - V(rows[0][0]), V(rows[1][0]) - V(rows[0][0])
    k.add([p for r in rows for p in r] + [V(p) + off for r in rows for p in r], fs if u.cross(v).dot(off) < 0 else [f[::-1] for f in fs], WOOD)


def tent(b, n, k, x, y, g):
    """Honey canvas over a ridge pole, open to the south. k takes the collision of the cloth."""
    from osb_town import closed
    H, W, D = 2.05, 1.7, 1.75
    side = lambda sg, ts, vs: [[V((x + sg * W * (1 - t) ** 1.12, y + v * D, g + .02 + H * t - .16 * (1 - v * v) * t)) for t in ts] for v in vs]
    for a, e, u, h in ((D * .4, D - .02, .93, .88), (D - .10, D, .97, 1)):    # it is full from the dark cloth to the back
        closed(k, [(x - W * u, g - .05), (x + W * u, g - .05), (x, g + H * h)], y + a, y + e)
    closed(k, [(x - .5, g - .05), (x + .5, g - .05), (x + .5, g + .18), (x - .5, g + .18)], y - 1.45, y + .45)       # the bed
    for sg in (-1, 1):
        shell(k, side(sg, (0, .25, .5, .75, 1), (-1, -.5, 0, .5, 1)), (-sg * .06, 0, -.05))
        k.tube([(x + sg * .10, y - D - .02, g + H - .14), (x + sg * .62, y - D - .03, g + .95), (x + sg * 1.12, y - D + .02, g + .10)], [.05, .10, .07], WOOD, 6)
        rows = side(sg, (0, .2, .4, .6, .8, 1), (-1, -.67, -.33, 0, .33, .67, 1))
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


def hammock(b, n, k, p, q):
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
    shell(k, rows[::2], (0, 0, -.06))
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
    import osb_ground as N
    runs[0] = [p for p in runs[0] if N.off_road(*p) > N.WALK + .3]            # the pavement of the ring road stays free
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
    b, n, l, k = T(890), T(891), T(892), T(893)
    camp(b, n, tx + 8.6, ty - 5.7, g)
    tent(b, n, k, tx + 11.0, ty + 1.4, g)
    hammock(b, n, k, (tx - 6.4, ty + 9.2, g), (tx - 1.6, ty + 10.6, g))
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
    for x, y, rz, L in ((-24, 84, .5, 4.5), (-60.9, 76.4, 2.75, 5), (-48, 77, .2, 4), (-88, 58, 1.2, 4), (-23.5, 105, 2.62, 5)):      # fallen logs, where the ground is even; the compass lies behind the second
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
    k.make("COL_Camp", c)
