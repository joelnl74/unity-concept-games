"""The marina: boats, docks, the wooden face of the promenade, the navy davit, the boat repair shed and everything that stands
in the yard. osb_level.py and osb_world.py call the functions here; nothing is exported from this file itself.

Boats are built around their own origin with the bow towards +Y, and float WL below it. What can be climbed or held keeps the
collision it always had: the edges of docks and promenade, the piles and the boom of the crane are COL_ objects with the old
plain shapes, and the finer things drawn there are NC_. Ropes, bolts, fenders and other trim are NC_ too.
"""
import math
import os

import bpy
import numpy as np
from mathutils import Matrix
from osb_core import PALETTE, SWING, TEX, UP, V, B, hexv, noise, save_tex
from osb_cafe import K
from osb_street import bevelled
from osb_shops import Q, at

PALETTE.update({
    "marina_wood": ("C98B52", .78, 0, 0, "marina_wood", 2.4), "marina_pile": ("74563E", .9, 0, 0, "marina_pile", 6),
    "marina_navy": ("2A3860", .42), "marina_navy_deep": ("1F2C54", .5), "marina_blue": ("2C5CA6", .6),
    "marina_hull": ("F6F2E8", .3), "marina_deck": ("E8DFCC", .6), "marina_yellow": ("F7B92C", .42), "marina_rim": ("C9C8C3", .6),
    "marina_metal": ("616E86", .38, .25), "marina_tube": ("F2F1EB", .32), "marina_cap": ("F7F4EC", .5), "marina_rope": ("DCC596", .9),
    "marina_red": ("C5392D", .42), "marina_green": ("6E8B58", .55), "marina_plank": ("DDD1BD", .85), "marina_roof": ("304E88", .5),
    "marina_rubber": ("2A2D33", .85), "marina_glass": ("33495E", .12), "marina_floor": ("CDBEA4", .85), "marina_room": ("D6B78E", .9),
    "marina_sail": ("F8F1E0", .85), "marina_barnacle": ("E3DCC8", .9), "marina_dark": ("3A3F4A", .6), "marina_steel": ("9FA7B0", .35, .3),
    "marina_teal": ("2F7F86", .4), "marina_lens": ("FFF8E6", .15), "marina_lens_red": ("C22B22", .2), "marina_net": ("4F6A56", .9), "marina_sky": ("8FBBCB", .5),
    "marina_gloss": ("FFFFFF", .35, 0, 0, "marina_colours", 1), "marina_matt": ("FFFFFF", .75, 0, 0, "marina_colours", 1),
})
# plain colours share one little texture, so that an object needs few materials: smooth ones in marina_gloss, the rest in marina_matt
CHART = [k for k, p in PALETTE.items() if k.startswith("marina_") and len(p) < 5] + ["cream", "cardboard", "warm_wall"]
CELL, SIDE = 16, 8
WL = -.41                                                # the water in the space of a boat
SEA = -1.55
DOCKS = (-40, 2, 44)
PAINT = {"hull_white": "marina_hull", "hull_blue": "marina_navy", "plastic_red": "marina_red", "cart_green": "marina_green", "awning_yellow": "marina_yellow",
         "shop_blue": "marina_sky", "white": "marina_deck", "steel": "marina_rim", "plastic_blue": "marina_blue"}
ROWS = 8


def textures(n=512):
    """marina_wood: eight rows of quiet warm grain, one row per board, tiles sideways. marina_pile: dark wood that stands in the
    water, 6 m high from z -4 to 2: brown above, wet and mossy round the waterline; tiles sideways."""
    y, x = np.mgrid[0:n, 0:n]
    r = np.random.default_rng(31)
    row = y * ROWS // n
    tone = np.array([1.0, .93, 1.05, .97, 1.08, .90, 1.02, .96])[row]
    warm = r.uniform(-.02, .02, ROWS)[row]
    shift = r.integers(0, n, ROWS)[row]
    fine = noise(n, 4, 5, 4)
    bend = (9 * np.sin(2 * math.pi * (x + shift) / n) + 6 * np.sin(4 * math.pi * (x + 2 * shift) / n)).astype(int)
    grain = .55 * fine[(y * 13 + bend + shift) % n, (x + shift) % n] + .45 * fine[(y * 31 + bend * 2) % n, (x + 3 * shift) % n]
    c = hexv("D3965C")[None, None, :] * (tone * (.85 + .30 * grain))[..., None]
    c[..., 0] *= 1 + warm
    save_tex("marina_wood", c)
    w = n // 2
    y, x = np.mgrid[0:n, 0:w]
    z = y / n * 6 - 4
    s = noise(n, 6, 15, 4)
    streak = s[y, x * 8 % n]
    blotch = noise(n, 8, 16, 3)[y, x * 2 % n]
    boards = np.repeat(np.random.default_rng(3).uniform(.92, 1.08, 8), w // 8)[None, :]
    a = np.clip((-.62 - z + (blotch - .5) * 1.1) / .7, 0, 1)[..., None]
    m = (np.clip(1 - np.abs(z + 1.25 + (blotch - .5) * .5) / .50, 0, 1) * np.clip(blotch * 1.7 - .25, 0, 1))[..., None]
    c = hexv("93704F") * (1 - a) + hexv("54473A") * a
    c = c * (1 - m * .75) + hexv("6B763F") * m * .75
    save_tex("marina_pile", c * ((.78 + .44 * streak) * boards)[..., None])


    px = np.ones((SIDE * CELL, SIDE * CELL, 3), np.float32)
    for i, k in enumerate(CHART):
        r, q = divmod(i, SIDE)
        px[r * CELL:(r + 1) * CELL, q * CELL:(q + 1) * CELL] = hexv(PALETTE[k][0])
    save_tex("marina_colours", px)


if not os.path.exists(os.path.join(TEX, "osb_marina_colours.png")) or os.environ.get("OSB_MARINA_TEX"):
    textures()


# ---------------------------------------------------------------- builder
class M(Q):
    """The builder of the shops, plus grids with their own normals, rounded windows on curved surfaces, and the marina's wood."""

    def place_uv(self, m, u, v, c, L, H):
        t = self.tex(m)
        if t == "marina_wood":                                               # one row of the texture per board
            u, v, c = V(u), V(v), V(c)
            q = min(.94 / ROWS / H, 1 / 2.4)
            return u / 2.4, self.r.random() - u.dot(c) / 2.4, v * q, (self.r.randrange(ROWS) + .5) / ROWS - v.dot(c) * q
        if t == "marina_pile":
            u, v = V(u), V(v)
            up, side = (u, v) if abs(u.z) > abs(v.z) else (v, u)
            if abs(up.z) < .5:
                return u / 3, self.r.random(), v / 6, .95
            up = up if up.z > 0 else -up
            return side / 2, self.r.random(), up / 6, 4 / 6
        return super().place_uv(m, u, v, c, L, H)

    def skin(self, P, mats, out=None):
        """Surface over a grid of points, shaded as one round form. mats: one material, or one for every strip between columns.
        out: a direction the surface looks to; None: away from the middle of its row."""
        n, k = len(P), len(P[0])
        P = [[V(p) for p in r] for r in P]
        N, score = [], 0
        for i in range(n):
            mid = sum(P[i], V((0, 0, 0))) / k
            row = []
            for j in range(k):
                q = V((0, 0, 0))
                for a, b in ((1, 1), (2, 1), (1, 2), (3, 2)):
                    du = P[min(i + a, n - 1)][j] - P[max(i - a, 0)][j]
                    dv = P[i][min(j + b, k - 1)] - P[i][max(j - b, 0)]
                    q = du.cross(dv)
                    if q.length > 1e-7:
                        break
                q = q.normalized() if q.length > 1e-7 else V((0, 0, 0))
                row.append(q)
                score += q.dot(out if out is not None else (P[i][j] - mid))
            N.append(row)
        sg = -1 if score < 0 else 1
        N = [[q * sg if q.length else UP for q in r] for r in N]
        mats = [mats] * (k - 1) if isinstance(mats, str) else mats
        a = 0
        for j in range(1, k):
            if j == k - 1 or mats[j] != mats[a]:
                self.loft([r[a:j + 1] for r in P], mats[a], [r[a:j + 1] for r in N], False)
                a = j

    def window(self, fn, a0, a1, h0, h1, m="marina_glass", frame="marina_hull", off=.012, r=.35, w=.10, out=None):
        """Rounded pane on the surface fn(a, h). r: how round, 0 to 1; w: width of the frame as a share of the height."""
        ca, ch, sa, sh = (a0 + a1) / 2, (h0 + h1) / 2, (a1 - a0) / 2, (h1 - h0) / 2
        lx, ly = (fn(a1, ch) - fn(a0, ch)).length / 2, (fn(ca, h1) - fn(ca, h0)).length / 2
        R = min(min(lx, ly) * r * 1.6, min(lx, ly) * .98)
        n = (fn(a1, ch) - fn(a0, ch)).cross(fn(ca, h1) - fn(ca, h0)).normalized()
        if out is not None and n.dot(V(out)) < 0:
            n = -n

        def ring(grow, up):
            res = []
            for q in range(4):
                sx, sy = (1 if q in (0, 3) else -1), (1 if q in (0, 1) else -1)
                for j in range(3):
                    t = math.pi / 2 * (q + j / 2)
                    x, y = sx * (lx - R) + (R + grow) * math.cos(t), sy * (ly - R) + (R + grow) * math.sin(t)
                    res.append(fn(ca + sa * x / lx, ch + sh * y / ly) + n * up)
            return res
        if not frame:
            self.quad(ring(0, off), n, m)
            return
        g, mid = w * ly * 2, fn(ca, ch)
        a, b, c, d = ring(g, 0), ring(g * .75, off * 1.8), ring(0, off * 1.8), ring(-g * .1, off * .5)
        for p, q, lean in ((a, b, .8), (b, c, 0), (c, d, -.8)):
            for j in range(12):
                k = (j + 1) % 12
                self.quad([p[j], p[k], q[k], q[j]], [(x - mid).normalized() * lean + n for x in (p[j], p[k], q[k], q[j])], frame)
        self.quad(d, n, m)

    def glaze(self, fn, n=8, r=.16, m="marina_glass", out=None):
        """Pane that follows a strongly bent surface: fn(a, h), both from -1 to 1. r: how much of the ends is rounded off."""
        g = []
        for i in range(n + 1):
            a = -math.cos(math.pi * i / n) * .5 - .5 + i / n if i in (0, n) else -1 + 2 * i / n
            a = -1 if i == 0 else 1 if i == n else a
            e = max(0, (abs(a) - 1 + r) / r)
            k = 1 - r * 1.3 * (1 - math.sqrt(max(0, 1 - e * e)))
            g.append([fn(a, -k), fn(a, 0), fn(a, k)])
        self.skin(g, m, V(out))

    def bolt(self, p, n, r=.05, m="marina_steel", k=6):
        self.lathe([(r, 0, m), (r * .86, r * .70, m), (0, r * .85, m)], k, Matrix.Translation(V(p)) @ V(n).to_track_quat('Z', 'Y').to_matrix().to_4x4(), 95)

    def beam(self, a, b, w, h, m="marina_wood", bev=.03):
        """Squared timber from a to b, w wide and h high."""
        a, b = V(a), V(b)
        d = b - a
        self.rbox((a + b) / 2, (d.length, w, h), m, bev, math.atan2(d.y, d.x), 0, -math.asin(max(-1, min(1, d.z / d.length))))

    def plate(self, outline, w, m, xf, bev=.02, seg=2):
        """Outline (y, z), w thick along x, with rounded edges, then moved by xf."""
        me = bevelled(outline, -w / 2, w / 2, bev, seg)
        self.solid(me, m, xf)
        bpy.data.meshes.remove(me)

    def make(self, name, coll, **kw):
        """Moves the plain colours to the shared chart."""
        pick, slots = {}, []
        for i, k in enumerate(self.m):
            n = self.mats[k]
            if n in CHART:
                r, q = divmod(CHART.index(n), SIDE)
                pick[i] = (q + .5) / SIDE, (r + .5) / SIDE
                n = "marina_gloss" if PALETTE[n][1] < .47 else "marina_matt"
            if n not in slots:
                slots.append(n)
            self.m[i] = slots.index(n)
        self.mats = slots
        ob = super().make(name, coll, **kw)
        uv, ps = ob.data.uv_layers[0].data, ob.data.polygons
        for i, q in pick.items():
            for l in ps[i].loop_indices:
                uv[l].uv = q
        return ob

    def absorb(self, o):
        """Everything another builder has made so far, with or without normals of its own."""
        v0, f0 = len(self.v), len(self.f)
        self.v += o.v
        self.f += [[v0 + i for i in f] for f in o.f]
        self.m += [self.mi(o.mats[i]) for i in o.m]
        self.s += o.s
        self.nv.update({v0 + i: n for i, n in getattr(o, "nv", {}).items()})
        self.uv.update({f0 + i: q for i, q in getattr(o, "uv", {}).items() if q})
        self.keep |= {f0 + i for i in getattr(o, "keep", ())}


def give(b, o):
    """Puts the finished piece o into any builder. The plain builder of osb_core.py knows no given normals, so it hands over to
    this one when its object is made."""
    if isinstance(b, K):
        M.absorb(b, o)
        return
    if not hasattr(b, "marina"):
        b.marina = M(5)

        def make(name, coll, parent=None, origin=(0, 0, 0), recalc=True, bevel=0):
            q = M(1)
            q.absorb(b)
            if not recalc:
                q.keep |= set(range(len(q.f)))
            q.absorb(b.marina)
            if getattr(b, "shade", None):
                q.shade = dict(b.shade)
            return q.make(name, coll, parent=parent, origin=origin)
        b.make = make
    b.marina.absorb(o)


def move(o, xf):
    """A copy of piece o, moved."""
    q = M(1)
    q.absorb(o)
    R, back = xf.to_3x3(), xf.inverted()
    q.v = [xf @ p for p in q.v]
    q.nv = {i: R @ n for i, n in q.nv.items()}
    turn = back.to_3x3().transposed()                                        # texture placements are planes and move the other way
    q.uv = {i: (turn @ V(a[0]), a[1] + V(a[0]).dot(back.translation), turn @ V(a[2]), a[3] + V(a[2]).dot(back.translation)) for i, a in q.uv.items()}
    return q


def curve(pts, n=4):
    """Even curve through the points, for hoses and ropes."""
    p = [V(q) for q in pts]
    p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        for k in range(n):
            t = k / n
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [p[-2]]


def circle(n, r=1.0):
    return [(r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n)) for k in range(n + 1)]


# ---------------------------------------------------------------- boats
class Hull:
    """Round-bilged hull. t runs from the stern (0) to the bow (1)."""

    def __init__(self, L, half, s0, s1, deep, aft=.76, rake=.075, flare=.30, full=2.4):
        self.L, self.half, self.s0, self.s1, self.deep, self.aft, self.rake, self.flare, self.full = L, half, s0, s1, deep, aft, rake, flare, full

    def w(self, t):
        t0 = .42
        k = self.aft + (1 - self.aft) * math.sin(math.pi / 2 * t / t0) if t < t0 else max(0, 1 - ((t - t0) / (1 - t0)) ** self.full) ** .82
        return self.half * k + .018

    def sheer(self, t):
        return self.s0 + self.s1 * max(0, t - .12) ** 1.8

    def keel(self, t):
        lift = max(max(0, t - .62) / .38, max(0, .22 - t) / .30) ** 1.7
        return min(-self.deep + (self.deep + WL - .07) * lift, WL - .07)

    def at(self, t, z):
        S, D = self.sheer(t), self.keel(t)
        f = min(max((S - z) / (S - D), 0), 1)
        x = self.w(t) * max(0, 1 - f ** 2.7) ** .60 * (1 - self.flare * t ** 3 * f)
        return x, -self.L / 2 + self.L * t - self.L * self.rake * t ** 5 * f + .05 * (1 - t) ** 8 * f

    def build(self, b, paint, stripe, boot, bottom, n=15, band=(.10, .19)):
        """Skin from edge to edge, with a stripe under the edge and one at the water. Returns the stations."""
        ts = [1 - (1 - i / (n - 1)) ** 1.25 for i in range(n)]
        P = []
        for t in ts:
            S, D = self.sheer(t), self.keel(t)
            zs = [S, S - band[0], S - band[1], (S - band[1] + WL + .15) / 2, WL + .15, WL + .03, D * .45 + WL * .55, D * .8 + WL * .2, D]
            half = [(max(self.at(t, z)[0], .004), self.at(t, z)[1], z) for z in zs]
            half[-1] = (0, half[-1][1], D)
            P.append([(-x, y, z) for x, y, z in half] + [q for q in half[-2::-1]])
        m = [paint, stripe, paint, paint, boot, bottom, bottom, bottom]
        b.skin(P, m + m[::-1])
        for j in range(8):                                                   # the stern
            q = [P[0][j], P[0][j + 1]] + ([P[0][15 - j]] if j < 7 else []) + [P[0][16 - j]]
            b.quad(q, (0, -1, .05), m[j])
        return ts

    def deck(self, b, ts, m, low=.05, camber=.05, cols=5):
        P = []
        for t in ts:
            x = self.w(t) * .985
            P.append([(x * u, -self.L / 2 + self.L * t, self.sheer(t) - low + camber * (1 - u * u) * min(1, x)) for u in [-1 + 2 * i / (cols - 1) for i in range(cols)]])
        b.skin(P, m, UP)

    def rail(self, b, ts, r, m, n=6):
        """Rounded edge all the way round."""
        pts = [V((-self.w(t), -self.L / 2 + self.L * t, self.sheer(t))) for t in ts]
        pts = pts[:-1] + [V((0, self.L / 2 + .015, self.sheer(1)))] + [V((-p.x, p.y, p.z)) for p in pts[-2::-1]]
        b.tube(pts, r, m, n)
        b.tube([pts[0], pts[-1]], r, m, n)


def fender(b, x, y, top, z, s=1.0, m="marina_navy"):
    """Hanging fender with an eye and a line up to `top`."""
    b.lathe([(0, -.33, m), (.07, -.315, m), (.125, -.25, m), (.14, -.16, m), (.14, .16, m), (.125, .25, m), (.07, .315, m), (.035, .37, m), (0, .38, m)], 8, at(x, y, z, 0, 0, 0, s), 60)
    if top is not None:
        b.tube([(x, y, z + .36 * s), (x, y, top)], .014, "marina_rope", 4, (False, False))


def boat(seed, L, hull, far=False, sails=False):
    """Sailing yacht, bow towards +Y."""
    b = M(seed)
    far = far or sails
    paint = PAINT.get(hull, hull)
    dark = paint == "marina_navy"
    h = Hull(L, L * .158, .66, .46, .62)
    ts = h.build(b, paint, "marina_hull" if dark else "marina_blue", "marina_hull" if dark else "marina_navy", "marina_red" if dark else "marina_navy", 10 if far else 14)
    h.deck(b, ts, "marina_deck")
    h.rail(b, ts, .045, "marina_wood" if dark else "marina_hull", 5 if far else 6)
    S = h.sheer
    ty = lambda y: y / L + .5
    # cabin: one rounded form that runs out into the foredeck
    y0, y1 = -L * .15, L * .27
    rise = lambda u: .66 * (1 - .55 * max(0, u - .35) ** 1.7 - .44 * max(0, u - .72) / .28)

    def cabin(u, a):
        """u from the back (0) to the front (1), a from one side over the top to the other"""
        y = y0 + (y1 - y0) * u
        c, s = math.cos(math.pi * a), math.sin(math.pi * a)
        z = max(s, 0) ** .5 * rise(u)
        w = h.half * (.70 - .22 * u ** 1.8) * (1 - .16 * z)
        return V((-w * math.copysign(abs(c) ** .42, c), y, S(ty(y)) - .03 + z))
    nu, na = (6, 10) if far else (9, 14)
    b.skin([[cabin(i / (nu - 1), j / (na - 1)) for j in range(na)] for i in range(nu)], "marina_hull")
    for u, d in ((0, -1), (1, 1)):
        b.quad([cabin(u, j / (na - 1)) for j in range(na)], (0, d, .1), "marina_hull")

    def wall(sg):
        def fn(u, k):
            p = cabin(u, math.asin(min(k * k, 1)) / math.pi)
            return V((sg * abs(p.x), p.y, p.z))
        return fn
    for sg in (-1, 1):
        for a, c in (((.10, .46), (.52, .72)) if far else ((.08, .28), (.33, .51), (.56, .70))):
            b.window(wall(sg), a, c, .36, .80, "marina_glass", None if far else "marina_rim", .014, .55, .10, (sg, 0, .2))
    b.rbox((0, y0 - .012, S(ty(y0)) + .28), (.54, .05, .60), "marina_wood", .015)
    b.rbox((0, y0 + .32, S(ty(y0)) + .645), (.62, .72, .06), "marina_deck", .02)
    # cockpit
    for sg in (-1, 1):
        b.soft((sg * h.half * .60, -L * .30, S(.2) + .10), (.20, L * .28, .30), .08, "marina_hull")
        if not far:
            b.rbox((sg * h.half * .38, -L * .30, S(.2) + .06), (.34, L * .26, .12), "marina_wood", .02)
    b.soft((0, -L * .445, S(.05) + .10), (h.half * 1.30, .22, .30), .08, "marina_hull")
    b.quad([(-h.half * .28, -L * .43, S(.1) + .014), (h.half * .28, -L * .43, S(.1) + .014), (h.half * .28, y0, S(.3) + .02), (-h.half * .28, y0, S(.3) + .02)], UP, "marina_wood")
    # mast, boom and the furled sail under its cover
    my, mz, bz = L * .06, L * 1.18, S(.56) + 1.28
    r = L * .0088
    b.tube([(0, my, S(.56) - .05), (0, my, mz * .55), (0, my, mz)], [r, r * .92, r * .62], "marina_tube", 7 if far else 10)
    end = -L * .39
    b.tube([(0, my, bz), (0, end - .12, bz - .04)], r * .72, "marina_tube", 6 if far else 8)
    if not sails:
        rings, nor, q = [], [], 7 if far else 8
        for s, rx, rz in ((0, .16, .20), (.03, .19, .30), (.12, .185, .29), (.30, .165, .245), (.5, .15, .21), (.7, .13, .175), (.88, .105, .135), (.97, .08, .10), (1, .02, .03)):
            y = my + .10 + (end - my - .10) * s
            sag = .012 * math.sin(s * 40)
            d = [(math.sin(2 * math.pi * j / q), math.cos(2 * math.pi * j / q)) for j in range(q)]
            rings.append([(rx * u, y, bz + rz * .62 + (rz + sag) * v) for u, v in d])
            nor.append([(u, 0, v) for u, v in d])
        b.loft(rings, "marina_blue", nor)
        b.lathe([(r, -.25, "marina_blue"), (.16, -.20, "marina_blue"), (.19, .10, "marina_blue"), (.15, .52, "marina_blue"), (r * 1.05, .66, "marina_blue")], 7 if far else 8, at(0, my, bz + .1), 95)
        if not far:                                                          # bands that hold it
            for s in (.30, .62):
                rx, rz = .188 - .088 * s, .290 - .152 * s
                y = my + .10 + (end - my - .10) * s
                b.tube([(rx * u, y, bz + rz * .62 + rz * v) for u, v in circle(8)], .012, "marina_tube", 3, (False, False))
    # stays
    wire = .017 if far else .0115
    bow, stern, top = V((0, L * .485, S(.98) + .05)), V((0, -L * .485, S(.02))), V((0, my, mz - .1))
    b.tube([top, bow], wire, "marina_steel", 4, (False, False))
    b.tube([top, stern], wire, "marina_steel", 4, (False, False))
    for sg in (-1, 1):
        arm = V((sg * L * .062, my - .05, mz * .56))
        b.tube([(0, my, mz * .56), arm], r * .42, "marina_tube", 5)
        b.tube([V((sg * h.w(.55) * .94, my - .1, S(.55) - .02)), arm, top - UP * (mz * .10)], wire, "marina_steel", 4, (False, False))
    if sails:                                                                # full sails, bellied to one side
        for lo, hi, foot, belly in (((0, my - .12, bz + .16), (0, my - .06, mz * .97), (.55, end, bz + .12), .55), ((0, L * .46, S(.95) + .35), (0, my + .35, mz * .90), (.75, my + .1, S(.6) + .95), .50)):
            lo, hi, foot = V(lo), V(hi), V(foot)
            for side in (0, 1):
                g = []
                for i in range(8):
                    u = i / 7
                    a, c = lo.lerp(hi, u), foot.lerp(hi, u)
                    g.append([a.lerp(c, j / 4) + V((belly * math.sin(math.pi * (j / 4) ** .8) * (1 - u) ** .7 + (.014 if side and 0 < j < 4 and i < 7 else 0), 0, 0)) for j in range(5)])
                b.skin(g, "marina_sail", V((1 if side else -1, 0, 0)))
    elif not far:                                                            # jib rolled up on the forestay
        b.tube([bow.lerp(top, k) for k in (.05, .08, .4, .8, .88)], [.02, .075, .06, .04, .015], "marina_sail", 7)
    # rails
    up, n = .56, 4
    side = lambda sg, t, z=0: V((sg * h.w(t) * .93, -L / 2 + L * t, S(t) + z))
    post = (.10, .42, .72) if far else (.10, .31, .52, .72)
    for sg in (-1, 1):
        for t in post:
            b.tube([side(sg, t), side(sg, t, up)], .02 if far else .014, "marina_tube", n)
        for z in ((up,) if far else (up, up * .55)):
            b.tube([side(sg, t, z) for t in post] + [side(sg, .84, z)], .016 if far else .009, "marina_tube", 4, (False, False))
        b.tube([side(sg, .84), side(sg, .84, up)], .018, "marina_tube", n)
        if not far:
            b.tube([side(sg, .93), side(sg, .93, up * 1.02)], .018, "marina_tube", n)
    nose = V((0, L * .5 + .02, S(1) + up * 1.05))
    b.tube([side(-1, .84, up), side(-1, .93, up * 1.02), nose + V((-.12, -.06, 0)), nose, nose + V((.12, -.06, 0)), side(1, .93, up * 1.02), side(1, .84, up)], .020, "marina_tube", n + 1)
    aft = lambda sg, z=up: V((sg * h.w(0) * .6, -L * .5 + .05, S(0) + z))
    b.tube([side(-1, .10, up), side(-1, .02, up), aft(-1), aft(1), side(1, .02, up), side(1, .10, up)], .020, "marina_tube", n + 1)
    if not far:
        for sg in (-1, 1):
            b.tube([aft(sg, 0), aft(sg)], .016, "marina_tube", 5)
        # wheel, winches, fenders, hatch, anchor
        w = V((0, -L * .36 - .08, S(.1) + .76))
        b.tube([(0, -L * .36, S(.1)), (0, -L * .36, S(.1) + .72)], [.09, .05], "marina_hull", 8)
        b.ring(w, (0, 1, 0), .30, .020, "marina_steel", 12, 4)
        for k in range(3):
            d = V((math.cos(k * math.pi / 3), 0, math.sin(k * math.pi / 3))) * .30
            b.tube([w - d, w + d], .010, "marina_steel", 4)
        for sg in (-1, 1):
            b.lathe([(.075, 0, "marina_metal"), (.06, .06, "marina_metal"), (.085, .13, "marina_metal"), (0, .14, "marina_metal")], 9, at(sg * h.half * .60, -L * .24, S(.22) + .25))
            for y in (-L * .20, L * .16):
                fender(b, sg * (h.at(ty(y), .10)[0] + .13), y, S(ty(y)) + .02, .10, .85, "marina_hull" if dark else "marina_navy")
        b.soft((0, L * .33, S(.83) + .02), (.56, .52, .11), .04, "marina_glass")
        b.rbox((0, L * .47, S(.97) + .03), (.12, .5, .08), "marina_steel", .02)
    return b


def seat(b, x, y, z, m="marina_navy"):
    o = M(1)
    o.soft((0, 0, .26), (.50, .46, .16), .06, m)
    o.soft((0, -.22, .56), (.48, .14, .52), .06, m)
    o.rbox((0, 0, .10), (.22, .22, .22), "marina_rim", .02)
    b.absorb(move(o, at(x, y, z)))


def motorboat(seed, L0, hull, top="white", far=False):
    """Open motorboat with a foredeck, a raked windscreen and, on every other one, a hard top on posts. Bow towards +Y."""
    b = M(seed)
    paint, L = PAINT.get(hull, hull), L0
    white = paint == "marina_hull"
    second, cloth = ("marina_navy", "marina_navy") if white else ("marina_hull", "marina_deck")
    h = Hull(L, L * .185, .42, .52, .64, .90, .09, .34, 2.2)
    ts = h.build(b, paint, second, second, "marina_navy" if white else "marina_navy_deep", 9 if far else 13, (.13, .23))
    S, half, fore = h.sheer, h.half, .52
    h.deck(b, [fore] + [t for t in ts if t > fore + .02], "marina_deck" if white else "marina_hull", .03, .10)
    h.rail(b, ts, .045, "marina_rim" if white else "marina_hull", 5 if far else 6)
    # the well behind the foredeck
    floor, tw = S(.2) - .46, [.045, .15, .3, .42, fore]
    P = [[(x, -L / 2 + L * t, z) for x, z in ((-h.w(t), S(t) - .01), (-h.w(t) + .13, S(t) - .01), (-h.w(t) + .16, floor), (h.w(t) - .16, floor), (h.w(t) - .13, S(t) - .01), (h.w(t), S(t) - .01))] for t in tw]
    for i in range(4):
        for j, (n, m) in enumerate((((0, 0, 1), "marina_deck"), ((1, 0, .1), "marina_hull"), ((0, 0, 1), "marina_wood"), ((-1, 0, .1), "marina_hull"), ((0, 0, 1), "marina_deck"))):
            b.quad([P[i][j], P[i][j + 1], P[i + 1][j + 1], P[i + 1][j]], n, m)
    b.quad([P[0][1], P[0][2], P[0][3], P[0][4]], (0, 1, 0), "marina_hull")
    b.quad([P[0][0], P[0][5], (h.w(0), -L / 2, S(0) - .01), (-h.w(0), -L / 2, S(0) - .01)], UP, "marina_deck")
    y = -L / 2 + L * fore
    b.quad([(-h.w(fore), y, S(fore) - .03), (h.w(fore), y, S(fore) - .03), (h.w(fore), y, floor), (-h.w(fore), y, floor)], (0, -1, 0), "marina_hull")
    b.soft((0, y - .10, S(fore) + .05), (half * 1.35, .42, .30), .09, "marina_hull")

    def screen(a, k):
        """Windscreen, bent round the front and leaning back"""
        t = (a - .5) * 2
        w = half * (.86 - .12 * k)
        return V((w * math.sin(t * 1.35) / math.sin(1.35), y + .62 - .66 * abs(t) ** 2.6 - .34 * k, S(fore) + .02 + .10 * (1 - abs(t)) * (1 - k) + .56 * k))
    na = 7 if far else 11
    for d, back in ((V((0, 1, .4)), 0), (V((0, -1, -.4)), .02)):
        b.skin([[screen(j / (na - 1), k) - V((0, back, 0)) for j in range(na)] for k in (0, 1)], "marina_glass", d)
    for k in (0, 1):
        b.tube([screen(j / (na - 1), k) for j in range(na)], .024, "marina_tube" if k else "marina_hull", 5)
    for a in (0, .3, .7, 1):
        b.tube([screen(a, 0), screen(a, 1)], .020, "marina_tube", 5)
    sz = floor + .02
    if far:
        b.soft((0, -L * .16, sz + .30), (half * 1.1, .6, .55), .1, "marina_navy")
    else:
        for sg in (-1, 1):
            seat(b, sg * half * .42, y - .82, sz, cloth)
        b.ring((half * .42, y - .36, S(fore) + .13), (0, 1, -.45), .16, .016, "marina_dark", 12, 5)
        b.soft((0, -L * .40, sz + .20), (half * 1.45, .50, .40), .07, cloth)
        b.soft((0, -L * .445, sz + .48), (half * 1.45, .16, .40), .06, cloth)
    if top != "white" or seed % 2 == 0:
        z = S(fore) + 1.42
        b.soft((0, y - .62, z), (half * 1.62, L * .30, .11), .05, PAINT.get(top, top) if top != "white" else paint)
        for sg in (-1, 1):
            b.tube([(sg * half * .78, y - .02, S(fore) + .02), (sg * half * .70, y - .16, z)], .026, "marina_tube", 5)
            b.tube([(sg * half * .80, y - 1.35, S(.35)), (sg * half * .70, y - 1.22, z)], .026, "marina_tube", 5)
        b.lathe([(.06, 0, "marina_hull"), (.05, .09, "marina_hull"), (0, .12, "marina_hull")], 8, at(0, y - .5, z + .05))
        b.tube([(half * .4, y - .9, z), (half * .4, y - 1.15, z + .95)], .014, "marina_tube", 4)
    # outboard engine
    e = -L / 2
    b.soft((0, e - .24, S(0) + .28), (.42, .58, .50), .13, "marina_hull" if paint == "marina_navy" else "marina_navy", None, 1 if far else 2)
    b.rbox((0, e - .24, S(0) + .16), (.435, .595, .06), "marina_rim", .01)
    b.tube([(0, e - .26, S(0) + .06), (0, e - .28, -.75)], [.13, .08], "marina_dark", 7)
    # bow rail and fenders
    side = lambda sg, t, z=0: V((sg * h.w(t) * .92, -L / 2 + L * t, S(t) + z))
    b.tube([side(-1, .60), side(-1, .66, .27), side(-1, .8, .30), side(-1, .92, .31), V((0, L * .485, S(1) + .33)), side(1, .92, .31), side(1, .8, .30), side(1, .66, .27), side(1, .60)], .020, "marina_tube", 5)
    if not far:
        for sg in (-1, 1):
            for t in (.74, .88):
                b.tube([side(sg, t), side(sg, t, .29)], .014, "marina_tube", 4)
            for t in (.22, .56):
                fender(b, sg * (h.at(t, .02)[0] + .11), -L / 2 + L * t, S(t) + .02, -.02, .72, second)
    return b


def rowboat(seed, hull):
    """Dinghy with a pair of oars. The water stands at -.10; the bottom boards stay above it."""
    b = M(seed)
    m, L, n = PAINT.get(hull, hull), 3.8, 10

    def ring(i, k, lift):
        u = -1 + 2 * i / (n - 1)
        w = .66 * (((1 - u ** 2.4) ** .7 if u > 0 else 1 - .30 * u * u)) * k + .012
        top, foot = .44 + .20 * abs(u) ** 2.4, -.28 + .30 * max(0, u) ** 4 + lift
        return [(-w * math.cos(math.pi * j / 10), .25 + u * L / 2 * (1 if k == 1 else .985), top - (top - foot) * math.sin(math.pi * j / 10) ** .55) for j in range(11)]
    P, I = [ring(i, 1, 0) for i in range(n)], [ring(i, .93, .34) for i in range(n)]
    b.skin(P, m)
    b.skin(I, "marina_deck" if m == "marina_hull" else "marina_plank", UP)
    b.quad(P[0], (0, -1, 0), m)
    b.quad(I[0], (0, 1, 0), m)
    edge = [V(p[0]) for p in P] + [V(p[10]) for p in P[::-1]]
    b.tube(edge, .036, "marina_wood", 6)
    b.tube([edge[0], edge[-1]], .036, "marina_wood", 6)
    for y, w in ((-1.25, 1.02), (-.25, 1.18), (.80, 1.05)):
        b.rbox((0, y, .30), (w, .26, .05), "marina_wood", .015)
    b.rbox((0, .1, .085), (.62, 2.6, .04), "marina_wood", .01)
    for sg in (-1, 1):
        a, c = V((sg * .30, 1.25, .37)), V((sg * .40, -1.45, .42))
        b.tube([a, a.lerp(c, .72), c], .022, "marina_wood", 6)
        b.soft(a.lerp(c, .97), (.15, .55, .03), .014, "marina_hull", None, 1)
        b.ring((sg * .64, -.05, .50), (0, 1, .1), .04, .010, "marina_metal", 8, 4)
    return b


def ferry(b0):
    """Harbour ferry, sea green and white, bow towards +Y."""
    b = M(3)
    g, w, L, W = "marina_teal", "marina_hull", 42, 7.0
    plan = lambda t: W * (min(1, .80 + t * 1.6) if t < .5 else max(0, 1 - (max(0, t - .62) / .38) ** 2.4) ** .75)
    edge = lambda t: 2.5 + 1.1 * max(0, t - .6) ** 2 / .16
    ts = [0, .04, .10, .2, .4, .6, .7, .78, .85, .91, .95, .98, 1]
    P = []
    for t in ts:
        y, S = -20 + L * t, edge(t)
        half = [(plan(t) + .03, y, S), (plan(t) + .02, y, S - .45), (plan(t) * .99, y - .6 * t ** 6, 1.0), (plan(t) * .95 * (1 - .25 * t ** 4), y - 2.0 * t ** 6, -.25), (plan(t) * .90 * (1 - .3 * t ** 4), y - 2.2 * t ** 6, -.75)]
        P.append([(-x, a, z) for x, a, z in half] + [(0, half[-1][1], -.9)] + half[::-1])
    m = [w, g, g, "marina_navy_deep", "marina_navy_deep"]
    b.skin(P, m + m[::-1])
    for j in range(4):
        b.quad([P[0][j], P[0][j + 1], P[0][9 - j], P[0][10 - j]], (0, -1, 0), m[j])
    b.skin([[(plan(t) * u, -20 + L * t, edge(t) - .15) for u in (-1, 0, 1)] for t in ts], "marina_deck", UP)

    def house(z0, z1, y0, y1, half, glass, step, win):
        """Deck house with a round front, its windows and the edge of the deck above"""
        R = half * .75
        pts = [(half, y0 + .8), (half, y1 - R)] + [(half - R + R * math.cos(a), y1 - R + R * math.sin(a)) for a in [math.pi / 2 * k / 5 for k in range(1, 6)]]
        ring = pts + [(-x, y) for x, y in pts[::-1]] + [(-half + .5, y0), (half - .5, y0)]
        nor = []
        for i in range(len(ring)):
            d = V(ring[(i + 1) % len(ring)]) - V(ring[i - 1])
            nor.append(V((d.y, -d.x, 0)).normalized())
        b.loft([[(x, y, z) for x, y in ring] for z in (z0, z1)], w, [nor, nor])
        out = [(x + q.x * .55, y + q.y * .55) for (x, y), q in zip(ring, nor)]
        b.loft([[(x, y, z) for x, y in out] for z in (z1, z1 + .28)], g, [nor, nor])
        b.quad([(x, y, z1 + .28) for x, y in out], UP, "marina_deck")
        b.quad([(x, y, z1) for x, y in out], -UP, w)
        k = max(1, round((y1 - R - y0 - 2) / step))
        lo, hi = z0 + (z1 - z0) * .42, z0 + (z1 - z0) * .84
        for i in range(k):
            y = y0 + 1.4 + (y1 - R - y0 - 2.2) * (i + .5) / k
            for sg in (-1, 1):
                b.window(lambda a, z, s=sg, yy=y: V((s * (half + .01), yy + a, z)), -win / 2, win / 2, lo, hi, glass, None, .02, .24, .1, (sg, 0, 0))
        for i in range(-2, 3):
            a = math.pi / 2 + i * .36
            c, d = V((math.cos(a), math.sin(a), 0)), V((-math.sin(a), math.cos(a), 0))
            o = V(((half - R) * (-1 if i > 0 else 1 if i < 0 else 0), y1 - R, 0))
            b.window(lambda u, z, c=c, d=d, o=o: o + c * (R + .03) + d * u + UP * z, -win * .42, win * .42, lo, hi, glass, None, .04, .24, .1, c)
    house(2.3, 5.7, -17.5, 16.0, 6.1, "window_lit_a", 2.0, 1.35)
    house(5.98, 8.5, -14.0, 12.5, 5.1, "window_lit_b", 2.0, 1.35)
    house(8.78, 11.0, 5.0, 11.2, 3.0, "window_lit_a", 1.6, 1.2)
    b.tube([(0, -5, 8.7), (0, -5.3, 10.8), (0, -5.36, 11.2), (0, -5.5, 12.2), (0, -5.6, 13.0)], [1.65, 1.55, 1.52, 1.48, 1.42], g, 16)
    b.tube([(0, -5.36, 11.2), (0, -5.5, 12.2)], 1.56, w, 16, (False, False))
    b.tube([(0, -5.6, 12.98), (0, -5.61, 13.06)], 1.2, "marina_dark", 14)
    for sg in (-1, 1):
        for y in (-11, -6.5, -2, 2.5):                                       # lifeboats
            b.ball((sg * 4.3, y, 9.45), (.55, 1.6, .50), "marina_yellow", 10, 6)
            b.ball((sg * 4.3, y, 9.62), (.50, 1.5, .42), w, 10, 6)
        for q in (0, .45):
            b.tube([(sg * 6.45, -17, 6.9 + q), (sg * 6.45, 11.5, 6.9 + q)], .05, w, 4)
        for k in range(12):
            b.tube([(sg * 6.45, -17 + k * 2.55, 6.0), (sg * 6.45, -17 + k * 2.55, 7.35)], .045, w, 4)
    b.tube([(0, 7, 11.2), (0, 6.6, 15.2)], [.14, .08], w, 7)
    b.tube([(-1.1, 6.7, 13.8), (1.1, 6.7, 13.8)], .06, w, 5)
    give(b0, b)


FLOATS = [(-35.4, -33.5, 0, "motor", "hull_blue"), (-45.2, -17.5, math.pi, "motor", "hull_white"), (-3.2, -16.8, math.pi, "motor", "plastic_red"), (7.0, -33.0, 0, "motor", "hull_white"),
          (49.0, -34.0, 0, "motor", "cart_green"), (39.2, -15.8, 0, "motor", "hull_white"), (-37.6, -14.6, .1, "row", "plastic_red"), (4.6, -13.8, .05, "row", "awning_yellow"),
          (46.6, -14.4, -.1, "row", "shop_blue"), (-1.0, -36.0, math.pi, "row", "cart_green"), (-68, -30, .5, "sail", "hull_white"), (-82, -52, .7, "motor", "hull_blue"),
          (88, -28, 2.7, "sail", "hull_blue"), (104, -20, 1.6, "motor", "plastic_red"), (116, -58, 2.2, "sail", "hull_white"), (-12, -53, 1.0, "sail", "hull_blue"), (52, -72, 2.4, "sail", "hull_white")]


def on_the_water(c):
    """What sails along a route, and what lies at anchor or at the docks."""
    b = B(600)
    ferry(b)
    b.make("NC_Craft_Ferry", c)
    motorboat(601, 7.5, "plastic_red", far=True).make("NC_Craft_Motor", c)
    for i, hull in enumerate(("hull_white", "hull_blue")):
        boat(602 + i, 10.5, hull, sails=True).make("NC_Craft_Sail%d" % i, c)
    for i, (x, y, rz, kind, hull) in enumerate(FLOATS):
        far = y < -40 or x > 100 or kind == "sail"
        s = motorboat(620 + i, 6.4, hull, far=far) if kind == "motor" else rowboat(620 + i, hull) if kind == "row" else boat(620 + i, 9 + i % 3, hull, far)
        o = s.make("NC_Float_%d" % i, c)
        o.location, o.rotation_euler = (x, y, SEA + (.42 if kind != "row" else .10)), (0, 0, rz)
    for i, (x, y) in enumerate(((-20, -44), (20, -44), (60, -40), (-60, -44), (92, -44), (-58, -18), (22, -19), (64, -17))):
        s, m, w = M(640 + i), "marina_red" if i % 2 else "marina_teal", "marina_cap"
        s.lathe([(0, -.52, m), (.46, -.50, m), (.58, -.36, m), (.60, .10, m), (.52, .24, m), (.36, .30, m), (.33, .34, m), (.32, .66, w), (.315, .94, m), (.30, 1.18, m), (.22, 1.29, m), (0, 1.33, m)], 12, None, 40)
        s.ring((0, 0, .02), UP, .60, .045, "marina_rubber", 12, 4)
        s.lathe([(.09, 0, "marina_dark"), (.09, .05, "marina_dark"), (.075, .05, "lamp_glow"), (.075, .17, "lamp_glow"), (.10, .18, "marina_dark"), (.05, .24, "marina_dark"), (0, .245, "marina_dark")], 9, at(0, 0, 1.32), 40)
        o = s.make("NC_Float_Buoy%d" % i, c)
        o.location = (x, y, SEA)


def life_ring(b, xf, R=.30, r=.085):
    """White and red ring in the x-z plane with a line round it."""
    for k in range(4):
        a0 = k * math.pi / 2 + .28
        for m, a, d, rr, q in (("marina_red", a0, 1.0, r, 5), ("marina_cap", a0 + 1.0, math.pi / 2 - 1.0, r * 1.05, 3)):
            b.tube([xf @ V((R * math.cos(a + d * i / q), 0, R * math.sin(a + d * i / q))) for i in range(q + 1)], rr, m, 8, (False, False))
    b.tube([xf @ V((u * (R + r * (1.35 if k % 4 == 2 else 1.0)), -.01, v * (R + r * (1.35 if k % 4 == 2 else 1.0)))) for k, (u, v) in enumerate(circle(16))], .012, "marina_rope", 3, (False, False))


# ---------------------------------------------------------------- crates and other things that lie about
def crate(b, x, y, z, s, rz=0, m="marina_wood"):
    """Wooden crate: a frame of battens and a cross on every side."""
    o = M(b.r.randrange(9999))
    t, w, h = s * .055, s * .15, s
    o.slab((0, 0, h / 2), (s - 2 * t, s - 2 * t, h - .02), m, "FKLR")
    for f in range(4):
        o.uv[f] = o.place_uv(m, (1, 0, 0) if f < 2 else (0, 1, 0), UP, (0, 0, h / 2), s, h * 1.2)
    o.rbox((0, 0, h - t / 2), (s * .99, s * .99, t), m, .012)
    for sx in (-1, 1):
        for sy in (-1, 1):
            if s > .9:
                o.rbox((sx * (s - w) / 2, sy * (s - w) / 2, h / 2 - t / 2), (w, w, h - t), m, .012)
            else:                                                            # small ones: only the two faces that show
                q = M(1)
                q.slab((sx * (s - w) / 2, sy * (s - w) / 2, h / 2 - t / 2), (w, w, h - t), m, ("L" if sx < 0 else "R") + ("F" if sy < 0 else "K"))
                for f in range(2):
                    q.uv[f] = o.place_uv(m, UP, (0, 1, 0) if f == 0 else (1, 0, 0), (0, 0, 0), h, w * 1.3)
                o.absorb(q)

    def bar(L, thick, high):
        q = M(1)
        q.r = o.r
        q.slab((0, 0, 0), (L, thick, high), m, "FTB")
        for f in range(3):
            q.uv[f] = q.place_uv(m, (1, 0, 0), UP, (0, 0, 0), L, high * 1.2)
        return q
    L, a = math.hypot(s - 2 * w, h - 2 * w - t), math.atan2(h - 2 * w - t, s - 2 * w)
    for k in range(4):
        side = Matrix.Rotation(k * math.pi / 2, 4, 'Z') @ Matrix.Translation((0, -(s - t) / 2 + .002, 0))
        for zz in (w * .5, h - t - w * .5):
            o.absorb(move(bar(s - 2 * w, t, w), side @ Matrix.Translation((0, 0, zz))))
        for sg in (-1, 1):
            o.absorb(move(bar(L, t * .8 - (.006 if sg > 0 else 0), w * .8), side @ Matrix.Translation((0, t * .12, (h - t) / 2)) @ Matrix.Rotation(sg * a, 4, 'Y')))
    give(b, move(o, at(x, y, z, rz)))


def cool_box(b, x, y, z, rz=0, s=1.0, m="marina_green"):
    o = M(1)
    o.soft((0, 0, .24), (.86, .56, .46), .05, m)
    o.soft((0, 0, .535), (.92, .62, .15), .05, m)
    o.rbox((0, 0, .462), (.89, .59, .03), "marina_dark", .006)
    for u in (-.24, .24):
        o.rbox((u, -.315, .46), (.07, .03, .14), "marina_rim", .01)
    for sg in (-1, 1):
        for v in (-1, 1):
            o.rbox((sg * .385, v * .24, .24), (.13, .12, .42), "marina_rim", .02)
        o.tube([(sg * .44, -.14, .34), (sg * .50, -.13, .30), (sg * .50, .13, .30), (sg * .44, .14, .34)], .016, "marina_dark", 5)
    give(b, move(o, at(x, y, z, rz, 0, 0, s)))


def crates(b, x, y, z, n, s=.62):
    """A heap in the places of the old plain boxes, with a cool box on top now and then."""
    for i in range(n):
        k = i % 3
        px, py, pz = x + (k % 2) * s * 1.12 + b.r.uniform(-.05, .05), y + (k // 2) * s * 1.1, z + (i // 3) * s
        pick, rz = b.r.random() < .3, b.r.uniform(-.15, .15)
        if pick and i + 3 >= n:
            cool_box(b, px, py, pz, rz, s * 1.02)
        else:
            crate(b, px, py, pz, s, rz)


def rope_coil(b, x, y, z, R=.24, turns=3, m="marina_rope"):
    for k in range(turns):
        rr = R - .014 * (k % 2)
        b.tube([(x + rr * u + .02 * k, y + rr * v, z + .034 + .056 * k) for u, v in circle(12)], .034, m, 5, (False, False))
    b.tube([(x + (R - .08) * u, y + (R - .08) * v, z + .034) for u, v in circle(9)], .034, m, 4, (False, False))
    b.tube([(x + R, y, z + .04), (x + R + .12, y + .05, z + .034), (x + R + .18, y + .20, z + .034)], .034, m, 6)


def hung_rope(m="marina_rope", R=.20):
    """Coil on a hook; the wall is at y 0, the coil hangs in front of it (-y)."""
    o = M(1)
    for k in range(3):
        rr = R + .014 * k
        o.tube([(rr * .74 * v, -.05 - .035 * k, -.28 + rr * 1.3 * u) for u, v in circle(12)], .026, m, 5, (False, False))
    o.rbox((0, -.09, -.28), (.26, .15, .06), m, .02)
    o.tube([(0, 0, 0), (0, -.16, .01)], .018, "marina_metal", 5)
    return o


def pots(b, x, y, z, n):
    """Crab pots: round cages with a net, stacked, with a rope and floats."""
    o = M(2)
    for i in range(n):
        px, py, pz = x + (i % 2) * .95 + b.r.uniform(-.06, .06), y + b.r.uniform(-.08, .08), z + (i // 2) * .46
        for h, r in ((.03, .42), (.42, .36)):
            o.ring((px, py, pz + h), UP, r, .028, "marina_metal", 12, 3)
        off = b.r.random()
        for k in range(7):
            u, v = math.cos(off + k * math.pi / 3.5), math.sin(off + k * math.pi / 3.5)
            o.tube([(px + .42 * u, py + .42 * v, pz + .03), (px + .425 * u, py + .425 * v, pz + .23), (px + .36 * u, py + .36 * v, pz + .42)], .019, "marina_metal", 3, (False, False))
        o.lathe([(.40, .02, "marina_net"), (.405, .22, "marina_net"), (.34, .40, "marina_net"), (.13, .41, "marina_rubber"), (0, .38, "marina_rubber")], 12, at(px, py, pz), 60)
    for u, m in ((.45, "marina_red"), (.76, "marina_cap")):
        o.lathe([(0, -.15, m), (.10, -.12, m), (.145, 0, m), (.10, .12, m), (.03, .16, m), (.03, .20, m), (0, .205, m)], 10, at(x + u, y - .55, z + .14, .4, 1.25), 60)
    rope_coil(o, x + .08, y - .64, z, .20, 2)
    give(b, o)


def pot_box(b, x, y, z, n):
    """The plain shape of a heap of pots, for collision."""
    b.hull((x + (.475 if n > 1 else 0), y, z + (n + 1) // 2 * .23), (.84 + (.95 if n > 1 else 0), .84, (n + 1) // 2 * .46))


def ring_buoy(b, x, y, z, ny=-1):
    o = M(1)
    life_ring(o, at(x, y, z, 0 if ny < 0 else math.pi), .27, .078)
    give(b, o)


def drum(b, x, y, z, m):
    prof = [(.285, 0, m), (.30, .02, m)]
    for h in (.28, .58):
        prof += [(.30, h, m), (.318, h + .02, m), (.318, h + .04, m), (.30, h + .06, m)]
    b.lathe(prof + [(.30, .88, m), (.31, .90, m), (.31, .925, m), (.28, .925, m), (.275, .90, "marina_rim"), (0, .90, "marina_rim")], 14, at(x, y, z), 60)
    b.lathe([(.05, 0, "marina_dark"), (.045, .035, "marina_dark"), (0, .035, "marina_dark")], 7, at(x + .15, y, z + .90), 60)


def pallet(b, x, y, n):
    for i in range(n):
        j = b.r.uniform(-.03, .03)
        for s in range(4):
            c, size = (x + j, y - .48 + s * .32, .16 + i * .17), (1.24, .23, .045)
            if i == n - 1:
                b.rbox(c, size, "marina_wood", .012, j)
            else:                                                            # inside the stack only the ends show
                b.slab(c, size, "marina_wood", "FKLR", j)
        for s in (-.5, 0, .5):
            b.slab((x + s + j, y, .075 + i * .17), (.10, 1.12, .11), "marina_wood", "FKLR", j)


# ---------------------------------------------------------------- vehicles
def wheel(b, x, y, r, w, sg, hub="marina_rim"):
    """Wheel on an axle along y that stands on the ground; sg is the side that shows its hub."""
    t = "marina_rubber"
    b.lathe([(r * .92, -w / 2, t), (r, -w * .28, t), (r, w * .28, t), (r * .90, w / 2, t), (r * .62, w / 2 - .005, t), (r * .60, w / 2 - .03, hub), (r * .22, w / 2 + .008, hub), (0, w / 2 + .012, hub)], 12, at(x, y, r, 0, -math.pi / 2 * sg), 40)


def car_piece(m, van=False):
    """Small rounded car on the ground, nose along +x."""
    b = M(1)
    n, w = (4.6, 1.95) if van else (3.8, 1.74)
    zb, belt = .24, .98 if van else .86                                      # underside, and the line below the windows

    def body(u, k):
        """u from tail to nose, k from the sill (0) round the shoulder to the middle of the top (1)"""
        e, nose = abs(2 * u - 1), max(0, u - .60) / .40
        half = w / 2 * (1 - .13 * e ** 5)
        top = belt - (.04 if van else .10) * nose ** 1.8 - .06 * max(0, .15 - u) / .15
        low = zb + .10 * max(0, e - .82) / .18
        c, s = max(math.cos(math.pi / 2 * k), 0) ** .42, math.sin(math.pi / 2 * k) ** .55
        return V((-n / 2 + n * u + (.05 if u > .5 else -.05) * (1 - (2 * k - 1) ** 2) * e ** 8, half * c, low + (top - low) * s))
    us = [(1 - math.cos(math.pi * i / 14)) / 2 * .6 + i / 14 * .4 for i in range(15)]
    P = []
    for u in us:
        half = [body(u, k) for k in (0, .12, .3, .5, .66, .8, 1)]
        P.append(half + [V((p.x, -p.y, p.z)) for p in half[-2::-1]])
    b.skin(P, m)
    for i, d in ((0, -1), (-1, 1)):                                          # rounded ends
        ring, c = P[i], V((P[i][0].x, 0, (zb + belt) / 2))
        inner = [c + (p - c) * .72 + V((d * .09, 0, 0)) for p in ring]
        lean = lambda p: V((d * .7, (p - c).y, (p - c).z))
        for j in range(len(ring) - 1):
            b.quad([ring[j], ring[j + 1], inner[j + 1], inner[j]], [lean(ring[j]), lean(ring[j + 1]), V((d, 0, 0)), V((d, 0, 0))], m)
        b.quad(inner, (d, 0, 0), m)
    # cabin
    x0, x1, roof, f0, f1, tw = (-n / 2 + .10, 1.62, 2.22, .06, .52, .86) if van else (-1.42, .88, 1.50, .42, .62, .78)
    wide = lambda h: w / 2 * (.925 + (tw - .925) * h ** 1.3)
    high = lambda h: belt - .05 + (roof - belt + .05) * h

    def cab(a, h):
        """a goes round the cabin, h from the belt (0) to the edge of the roof (1)"""
        c, s = math.cos(2 * math.pi * a), math.sin(2 * math.pi * a)
        xa, xb = x0 + f0 * h ** 1.1, x1 - f1 * h ** 1.1
        return V(((xa + xb) / 2 + (xb - xa) / 2 * math.copysign(abs(c) ** .34, c), wide(h) * math.copysign(abs(s) ** .34, s), high(h)))
    na, xm = 20, (x0 + x1) / 2
    rows = [[cab(j / na, h) for j in range(na)] for h in (0, .3, .6, .86)]
    rows.append([V((p.x * .985 + xm * .015, p.y * .965, roof - .035)) for p in [cab(j / na, .97) for j in range(na)]])
    rows.append([V((xm + (p.x - xm) * .86, p.y * .80, roof + .012)) for p in rows[-1]])
    nor = [[V(((r[(j + 1) % na] - r[j - 1]).y, -(r[(j + 1) % na] - r[j - 1]).x, 0)).normalized() + UP * up for j in range(na)] for r, up in zip(rows, (.12, .16, .22, .45, 1.1, 5))]
    b.loft(rows, m, nor)
    b.quad(rows[-1], UP, m)
    g = "marina_glass"
    def end(s, across, h0, h1):
        def fn(a, k):
            h, f = (h0 + h1) / 2 + (h1 - h0) / 2 * k, abs(a) * across
            xa, xb = x0 + f0 * h ** 1.1, x1 - f1 * h ** 1.1
            return V(((xa + xb) / 2 + s * ((xb - xa) / 2 * (1 - f ** 5.88) ** .17 + .014), wide(h) * a * across, high(h) + .004))
        return fn
    b.glaze(end(1, .86, .14, .86), 10, .20, g, (1, 0, .4))
    b.glaze(end(-1, .80, .36 if van else .18, .84), 10, .22, g, (-1, 0, .3))

    def flank(x, z):
        """Half the width of the painted body at this place, as it is drawn."""
        i = min(range(len(P) - 1), key=lambda i: abs((P[i][3].x + P[i + 1][3].x) / 2 - x))
        t = max(0, min(1, (x - P[i][3].x) / (P[i + 1][3].x - P[i][3].x)))
        side = [P[i][j].lerp(P[i + 1][j], t) for j in range(7)]
        return next(p.y + (q.y - p.y) * (z - p.z) / (q.z - p.z) for p, q in zip(side, side[1:]) if p.z <= z <= q.z)
    for sg in (-1, 1):
        def side_window(xa0, xa1, xb0, xb1):
            """lower edge from xa0 to xa1, upper edge from xb0 to xb1"""
            def fn(a, h):
                k = .16 + .68 * h
                return V(((xa0 + (xb0 - xa0) * h) * (1 - a) + (xa1 + (xb1 - xa1) * h) * a, sg * (wide(k) + .004), high(k)))
            b.window(fn, 0, 1, 0, 1, g, None, .010, .40, .05, (0, sg, .2))
        if van:
            side_window(.44, 1.36, .44, 1.06)
            b.rbox((-.95, sg * (w / 2 * .90 + .012), 1.50), (1.9, .02, .30), "marina_teal", .006)
        else:
            side_window(-.20, .66, -.20, .30)
            side_window(-1.20, -.28, -.98, -.28)
        dx = .36 if van else -.25                                            # door, handle, mirror
        b.slab((dx, sg * w / 2 * .985, belt - .32), (.014, .02, .50), "marina_dark", "F" if sg < 0 else "K")
        b.rbox((dx + .22, sg * (flank(dx + .22, belt - .15) + .008), belt - .15), (.17, .035, .035), "marina_rim", .012)
        mx, h = x1 - (.26 if van else .30), .10
        xa, xb = x0 + f0 * h ** 1.1, x1 - f1 * h ** 1.1
        my = wide(h) * (1 - min(1, abs(mx - (xa + xb) / 2) / ((xb - xa) / 2)) ** 2.94) ** .34              # where the cabin is, below the window
        b.tube([(mx, sg * (my - .10), high(h)), (mx, sg * (my + .13), belt + .07)], .022, "marina_dark", 6)
        b.soft((mx, sg * (my + .15), belt + .10), (.12, .20, .13), .045, m, None, 1)
        r = .36 if van else .33                                              # wheels under dark arches with a raised lip
        for f in (-n * .305, n * .305):
            y = body(.5 + f / n, .25).y
            q = [(f + (r + .085) * math.cos(t), max(r + (r + .085) * math.sin(t), zb)) for t in [math.pi * (-.10 + 1.2 * i / 8) for i in range(9)]]
            b.quad([V((a, sg * (y + .012), z)) for a, z in q], (0, sg, 0), "marina_rubber")
            b.tube([V((a, sg * (y + .004), z)) for a, z in q], .034, m, 4, (False, False))
            wheel(b, f, sg * (y - .055), r, .20, sg)
        zl = belt - (.30 if van else .24)                                    # lamps
        b.lathe([(.15, -.10, "marina_rim"), (.142, .035, "marina_rim"), (.118, .035, "marina_lens"), (.07, .065, "marina_lens"), (0, .072, "marina_lens")], 11, at(n / 2 + .085, sg * w * .315, zl, 0, 0, math.pi / 2), 60)
        b.soft((-n / 2 - .055, sg * w * .345, zl + .02), (.07, .16, .26), .03, "marina_lens_red", None, 1)
    for s in (-1, 1):
        b.soft((s * (n / 2 + .04), 0, zb + .15), (.22, w * .90, .17), .07, "marina_rim", None, 1)
    b.rbox((n / 2 + .11, 0, belt - (.30 if van else .24)), (.03, w * .34, .12), "marina_dark", .01)
    b.rbox((0, 0, zb + .03), (n * .90, w * .84, .16), "marina_rubber", .03)
    return b


def car(b, x, y, z, rz, m, van=False):
    give(b, move(car_piece(PAINT.get(m, m), van), at(x, y, z, rz)))


# ---------------------------------------------------------------- the face of the promenade
def pile(b, x, y, z0, z1, r, n=12, m="marina_pile"):
    """Round pile with the marks of the water on it, and a white conical cap."""
    off, p, k = b.r.random(), V((x, y, 0)), .5
    for i in range(n):
        a, c = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        d0, d1 = V((math.cos(a), math.sin(a), 0)), V((math.cos(c), math.sin(c), 0))
        U = (d1 - d0).normalized()
        uv = (U * k, off + (i + .5) * (d1 - d0).length * r * k - U.dot(p + (d0 + d1) / 2 * r) * k, UP / 6, 4 / 6)
        b.quad([p + d0 * r + UP * z0, p + d1 * r + UP * z0, p + d1 * r + UP * z1, p + d0 * r + UP * z1], [d0, d1, d1, d0], m, uv)
    c, R = "marina_cap", r + .03
    b.lathe([(r, -.02, c), (R - .015, -.02, c), (R, 0, c), (R, .13, c), (R - .02, .15, c), (.035, .30, c), (0, .305, c)], n, at(x, y, z1), 25)


def barnacles(b, x, y, z, n, w=.30, nx=(1, 0, 0), ny=(0, -1, 0)):
    """A few shells in a cluster on a face with its normal along ny."""
    turn = V(ny).to_track_quat('Z', 'Y').to_matrix().to_4x4()
    for i in range(n):
        s = b.r.uniform(.028, .052)
        p = V((x, y, z)) + V(nx) * b.r.gauss(0, w * .34) + UP * b.r.gauss(0, .085)
        b.lathe([(s, 0, "marina_barnacle"), (s * .82, s * .55, "marina_barnacle"), (s * .42, s * .95, "marina_barnacle"), (0, s * .75, "marina_rubber")], 5, Matrix.Translation(p) @ turn, 70)


def quay_face(c):
    """Cap timber, dark planks, bolted walers and square posts between the promenade and the water. Its collision is the plain
    beam and the round posts that always stood here, and nothing drawn stands out of it by more than a few centimetres."""
    b, y = M(300), -10.42                                                    # y: face of the planks
    posts = sorted([x for x in range(-76, 93, 4) if min(abs(x - d) for d in DOCKS) > 2.0] + [d + s * 1.95 for d in DOCKS for s in (-1, 1)])
    x = -77.0
    while x < 92.99:
        w, g = min(b.r.choice((.42, .50, .50, .58)), 93 - x), .012
        uv = b.place_uv("marina_pile", (1, 0, 0), UP, (0, 0, 0), w, 3)
        p = [(x, y + g), (x + g, y), (x + w - g, y), (x + w, y + g)]
        for (u0, v0), (u1, v1), n in ((p[0], p[1], (-.7, -1, 0)), (p[1], p[2], (0, -1, 0)), (p[2], p[3], (.7, -1, 0))):
            b.quad([(u0, v0, -2.3), (u1, v1, -2.3), (u1, v1, -.2), (u0, v0, -.2)], n, "marina_pile", uv)
        x += w
    for s, u in ((-1, -77), (1, 93)):
        b.quad([(u, -10.42, -2.3), (u, -10.05, -2.3), (u, -10.05, 0), (u, -10.42, 0)], (s, 0, 0), "marina_pile", b.place_uv("marina_pile", (0, 1, 0), UP, (0, 0, 0), 1, 3))
    for p in posts:
        b.rbox((p, -10.49, -3.6), (.42, .32, 6.86), "marina_pile", .045, hide=(1, 1))
        b.bolt((p, -10.55, -.06), (0, -1, 0), .055)
        if b.r.random() < .5:
            barnacles(b, p + b.r.uniform(-.06, .06), -10.65, -1.26 + b.r.uniform(-.06, .05), b.r.randint(3, 6), .26)
    for a, e in zip([-77.0] + posts, posts + [93.0]):
        if e - a < .6 or any(abs((a + e) / 2 - d) < .1 for d in DOCKS):
            continue
        u0, u1 = a + (.20 if a > -77 else 0), e - (.20 if e < 93 else 0)
        for z, h in ((-.68, .24), (-1.20, .22)):
            b.rbox(((u0 + u1) / 2, y - .065, z), (u1 - u0, .13, h), "marina_wood", .025, hide=(1, 1))
            for q in (u0 + .20, u1 - .20):
                b.bolt((q, y - .13, z), (0, -1, 0), .05)
        if b.r.random() < .3 and e - a > 2:
            barnacles(b, b.r.uniform(a + .7, e - .7), y - .002, -1.40, b.r.randint(3, 6), .3)
    joints = [-77.0] + [p for i, p in enumerate(posts) if i % 2 == 0 and -74 < p < 90] + [93.0]
    for a, e in zip(joints, joints[1:]):                                     # the cap: long timbers, end to end
        b.rbox(((a + e) / 2, -10.34, -.055), (e - a - .006, .42, .36), "marina_wood", .04)
    b.make("NC_PromenadeFace", c)
    k = B(3)
    k.box((8, -10.3, -1.1), (170, .5, 2.4), "timber", 0, .05)
    for i in range(43):
        k.cyl((-76 + i * 4, -10.4, -7), (-76 + i * 4, -10.4, .1), .22, None, "timber", 9)
    k.make("COL_PromenadeFace", c)


# ---------------------------------------------------------------- docks
TOP = -.63


def cleat(b, x, y, z, m="marina_metal"):
    b.rbox((x, y, z + .025), (.22, .34, .05), m, .015)
    b.rbox((x, y, z + .11), (.11, .17, .14), m, .03)
    b.soft((x, y, z + .20), (.15, .42, .085), .035, m, None, 1)


def swim_ladder(b, x, y, z, rz):
    """White tubes over the edge and down into the water; the way down is along -y before turning."""
    o = M(1)
    for sg in (-1, 1):
        s = sg * .24
        bow = [(s, .10 + .24 * math.cos(a), .55 + .26 * math.sin(a)) for a in [math.pi * k / 7 for k in range(1, 7)]]
        o.tube([(s, .34, -.02), (s, .34, .55)] + bow + [(s, -.14, .55), (s, -.14, -1.55)], .036, "marina_tube", 8)
        o.lathe([(.07, 0, "marina_rim"), (.06, .025, "marina_rim"), (.03, .03, "marina_rim")], 8, at(s, .34, 0), 60)
    for k in range(5):
        o.tube([(-.24, -.14, -.16 - k * .30), (.24, -.14, -.16 - k * .30)], .028, "marina_tube", 6, (False, False))
    b.absorb(move(o, at(x, y, z, rz)))


def docks(c):
    """The three docks with piles, ramps and what is fixed to them. Edges, top and ramp are where they always were: 3 x 27 m,
    top at z -.63. The piles are drawn a little thicker than their collision."""
    b, t, k = M(40), M(41), B(40)
    y0, y1 = -37.5, -10.5
    for di, x in enumerate(DOCKS):
        n = round((y1 - y0 - .30) / .34)
        w = (y1 - y0 - .30) / n
        for i in range(n):
            yy = y0 + .15 + w * (i + .5)
            uv, g, h = b.place_uv("marina_wood", (1, 0, 0), (0, 1, 0), (x, yy, 0), 2.7, w), .010, w / 2 - .001
            for (v0, z0), (v1, z1), lean in (((-h, -g), (g - h, 0), -.6), ((g - h, 0), (h - g, 0), 0), ((h - g, 0), (h, -g), .6)):
                b.quad([(x - 1.36, yy + v0, TOP + z0), (x + 1.36, yy + v0, TOP + z0), (x + 1.36, yy + v1, TOP + z1), (x - 1.36, yy + v1, TOP + z1)], [(0, lean, 1)] * 2 + [(0, lean, 1)] * 2, "marina_wood", uv)
            if i % 5 == 2:
                for sg in (-1, 1):
                    t.lathe([(.022, 0, "marina_metal"), (.016, .007, "marina_metal"), (0, .008, "marina_metal")], 5, at(x + sg * 1.24, yy, TOP - .001), 60)
        for sg in (-1, 1):                                                   # pale edge, dark beam, floats
            b.rbox((x + sg * 1.425, (y0 + y1) / 2, TOP - .075), (.15, y1 - y0, .15), "marina_rim", .028)
            b.rbox((x + sg * 1.41, (y0 + y1) / 2, TOP - .195), (.14, y1 - y0 - .04, .09), "marina_wood", .02)
            t.rbox((x + sg * 1.36, (y0 + y1) / 2, TOP - .36), (.14, y1 - y0 - .20, .26), "marina_pile", .03)
        b.rbox((x, y0 + .075, TOP - .075), (2.70, .15, .15), "marina_rim", .028)
        b.rbox((x, y0 + .09, TOP - .195), (2.70, .14, .09), "marina_wood", .02)
        t.rbox((x, y0 + .15, TOP - .36), (2.70, .14, .26), "marina_pile", .03)
        b.slab((x, (y0 + y1) / 2, TOP - .23), (2.8, y1 - y0 - .1, .02), "marina_dark", "B")
        for yy in range(-35, -11, 4):
            t.rbox((x, yy, TOP - .78), (2.2, 2.5, .60), "marina_dark", .08, hide=(2, 1))
        for yy in (-13, -20, -27, -34):
            for s in (-1, 1):
                k.cyl((x + s * 1.4, yy, -10), (x + s * 1.4, yy, .5), .16, None, "timber", 8)
                pile(t, x + s * 1.42, yy, -8, .28, .185)
                t.tube([(x + s * 1.42 + .225 * u, yy + .225 * v, TOP + .02) for u, v in circle(10)], .035, "marina_metal", 4, (False, False))
                barnacles(t, x + s * 1.605, yy, -1.34, 4, .16, (0, 1, 0), (s, 0, 0))
        for i, yy in enumerate((-16, -25.5, -31)):                           # cleats and ropes
            for s in (-1, 1):
                cx = x + s * 1.20
                cleat(t, cx, yy, TOP)
                if (i + di + (s > 0)) % 2 == 0:
                    rope_coil(t, x + s * .92, yy + .48, TOP, .21, 3)
                    t.tube([(cx, yy + .06, TOP + .13), (cx - s * .06, yy + .22, TOP + .10), (x + s * 1.04, yy + .33, TOP + .04), (x + s * .92, yy + .28, TOP + .036)], .030, "marina_rope", 6)
        for i, yy in enumerate((-17.6, -23.4, -29.4, -35.6)):                # fenders; the first place on the east side is the ladder's
            for s in (-1, 1):
                if s < 0 or i:
                    fx = x + s * 1.665
                    fender(t, fx, yy, None, TOP - .52, 1.05)
                    t.tube([(x + s * 1.42, yy, TOP), (x + s * 1.44, yy, TOP + .09), (x + s * 1.56, yy, TOP + .10), (fx, yy, TOP - .02), (fx, yy, TOP - .14)], .026, "marina_metal", 6)
        swim_ladder(t, x + 1.44, -18.2, TOP, math.pi / 2)
        swim_ladder(t, x + .55, y0 + .06, TOP, 0)
        o = M(60 + di)                                                       # the ramp up to the promenade, 2.2 x 3.4 m
        for i in range(11):
            o.rbox((0, -1.7 + 3.4 * (i + .5) / 11, .04), (2.0, 3.4 / 11 - .006, .08), "marina_wood", .012)
        for s in (-1, 1):
            o.rbox((s * 1.05, 0, 0), (.10, 3.4, .16), "marina_navy", .025)
        b.absorb(move(o, at(x, -11.3, -.4, 0, .30)))
    b.make("Docks", c)
    t.make("NC_DockTrim", c)
    k.make("COL_DockPiles", c)


def dock_things(c, z=TOP):
    b, t = M(851), M(852)
    for i, x in enumerate(DOCKS):
        crate(b, x - 1.0, -36.75, z, .62, .06)
        crate(b, x - .98, -36.75, z + .62, .54, -.12)
        crate(b, x - 1.02, -36.05, z, .54, .10)
        cool_box(b, x - 1.0, -35.35, z, math.pi / 2 + .05, .80)
        pots(t, x + .30, -34.9, z, 1)
        if i == 1:
            cool_box(b, x - 1.0, -29.6, z, math.pi / 2, .85, "marina_navy")
        else:
            pots(b, x - 1.02, -29.6, z, 2)
        crate(b, x + .98, -21.6 - i, z, .56, .1)
        crate(b, x + .98, -22.22 - i, z, .50, -.06)
        crate(b, x + .98, -21.8 - i, z + .56, .44, .22)
        # lamp post at the foot of the ramp
        lx, ly = x + 1.15, -13.75
        b.rbox((lx, ly, z + .05), (.34, .34, .10), "marina_metal", .02)
        b.rbox((lx, ly, z + .56), (.20, .20, .96), "marina_navy", .04)
        t.soft((lx, ly, z + 1.13), (.23, .23, .18), .06, "lamp_glow", None, 1)
        t.lathe([(.19, 0, "marina_navy"), (.19, .04, "marina_navy"), (.05, .11, "marina_navy"), (0, .115, "marina_navy")], 10, at(lx, ly, z + 1.21), 50)
        # life ring on its board
        b.rbox((x + 1.24, -28.0, z + .62), (.10, .10, 1.24), "marina_cap", .02)
        b.rbox((x + 1.22, -28.0, z + .92), (.07, .78, .74), "marina_navy", .03)
        life_ring(t, at(x + 1.14, -28.0, z + .92, -math.pi / 2), .25, .075)
    b.make("DockThings", c)
    t.make("NC_DockThings", c)


# ---------------------------------------------------------------- the davit
def davit(c, cx, cy):
    """Red yard crane, so that it is never taken for the navy davit on the pier (osb_marina_line.py).
    The hold crane is the yellow bar at x cx-11, z 6.1. The way up to it is the mast: base, mast, neck, winch and boom are
    solid in COL_MarinaCrane, because the drawn crane leaves the collision to that twin."""
    b, t = M(42), M(43)
    n, y, bz = "marina_red", "marina_yellow", 8.80
    flat = lambda s=0: at(cx, cy + s, 0, -math.pi / 2) @ Matrix.Diagonal((1, -1, 1, 1))      # outline (forward, z): forward is towards -x
    b.rbox((cx, cy, .14), (3.0, 3.0, .28), "concrete", .06)
    b.rbox((cx, cy, .36), (2.3, 2.3, .20), n, .05)
    for sx in (-1, 1):
        for sy in (-1, 1):
            t.lathe([(.16, 0, "marina_rim"), (.16, .04, "marina_steel"), (.12, .04, "marina_steel"), (.12, .16, "marina_steel"), (.08, .20, "marina_steel"), (0, .205, "marina_steel")], 6, at(cx + sx * .90, cy + sy * .90, .46), 30)

    def ring(w, z, r=.08):
        return [(cx + sx * (w / 2 - (0 if q else r)), cy + sy * (w / 2 - (r if q else 0)), z) for sx, sy, qs in ((1, -1, (0, 1)), (1, 1, (1, 0)), (-1, 1, (0, 1)), (-1, -1, (1, 0))) for q in qs]
    nr = [(sx * (1 if q else .35), sy * (.35 if q else 1), .12) for sx, sy, qs in ((1, -1, (0, 1)), (1, 1, (1, 0)), (-1, 1, (0, 1)), (-1, -1, (1, 0))) for q in qs]
    for z0, z1, w0, w1 in ((.44, 1.45, 1.42, 1.22), (1.45, 1.65, 1.22, .92)):
        b.loft([ring(w0, z0), ring(w1, z1)], n, [nr, nr])
    b.rbox((cx, cy, 4.2), (.84, .84, 5.6), n, .07)
    b.rbox((cx, cy, 6.75), (1.04, 1.02, .22), n, .05)
    # neck: two cheeks and the box between them lean forward to the head
    for sy in (-1, 1):
        b.plate([(-.52, 6.80), (.52, 6.80), (1.35, 8.02), (3.15, 8.02), (3.15, 9.36), (.62, 9.36), (-.52, 7.95)], .10, n, flat(sy * .47), .03)
        for u, z in ((-.18, 7.25), (.15, 7.9), (1.25, 8.75), (2.80, 8.30), (2.80, 9.08), (1.85, 8.30)):
            t.bolt((cx - u, cy + sy * .52, z), (0, sy, 0), .09)
    b.plate([(-.44, 6.80), (.44, 6.80), (1.30, 8.10), (3.05, 8.10), (3.05, 9.28), (.66, 9.28), (-.44, 7.90)], .88, n, flat(), .04)
    # boom; it reaches from the head to x cx-12 as before
    t.lathe([(.42, 0, n), (.42, .16, n), (.38, .20, n), (.28, .22, n)], 18, at(cx - 3.05, cy, bz, 0, 0, -math.pi / 2), 40)
    t.tube([(cx - 3.0, cy, bz), (cx - 7.4, cy, bz), (cx - 11.9, cy, bz)], [.285, .280, .275], n, 18, (False, False))
    t.lathe([(0, 0, n), (.36, 0, n), (.39, .03, n), (.39, .15, n), (.36, .18, n), (.12, .18, n), (.10, .22, n), (0, .23, n)], 18, at(cx - 11.82, cy, bz, 0, 0, -math.pi / 2), 40)
    for s in (-.85, .85):                                                    # yellow bands on both sides of the hold in the middle
        t.lathe([(.27, -.07, y), (.297, -.06, y), (.297, .06, y), (.27, .07, y)], 18, at(cx - 5 + s, cy, bz, 0, 0, math.pi / 2), 40)
    k = B(42)
    k.box((cx - 5, cy, 8.8), (14, .45, .55), "timber", 0, .06)
    k.box((cx, cy, .14), (3.0, 3.0, .28), "timber", 0, .03)
    k.box((cx, cy, .36), (2.3, 2.3, .20), "timber", 0, .03)
    k.box((cx, cy, 1.0), (1.3, 1.3, 1.15), "timber", 0, .1)
    k.box((cx, cy, 4.2), (.84, .84, 6.0), "timber", 0, .05)
    k.prism([(cx - u, z) for u, z in ((-.52, 6.80), (.52, 6.80), (1.35, 8.02), (3.15, 8.02), (3.15, 9.36), (.62, 9.36), (-.52, 7.95))], cy - .52, cy + .52, "timber", 'y')
    k.box((cx - 1.75, cy, 9.72), (1.92, 1.40, 1.76), "timber", 0, .06)
    if not SWING:
        k.cyl((cx - 11, cy, 8.6), (cx - 11, cy, 6.2), .03, None, "timber", 6)
        k.cyl((cx - 11, cy - .7, 6.1), (cx - 11, cy + .7, 6.1), .085, None, "timber", 12)
    k.make("COL_MarinaCrane", c)
    # winch: yellow cheeks, a dark drum with rope on it
    wx, wz = cx - 1.75, 9.38
    for sy in (-1, 1):
        b.plate([(-.95, 0), (.95, 0), (.95, .62), (.62, 1.22), (-.50, 1.22), (-.95, .72)], .16, y, at(wx, cy + sy * .62, wz, -math.pi / 2) @ Matrix.Diagonal((1, -1, 1, 1)), .06, 3)
        for u, z in ((-.70, .22), (.70, .22), (.42, .98), (-.40, .98)):
            t.bolt((wx - u, cy + sy * .70, wz + z), (0, sy, 0), .08)
        t.lathe([(.22, 0, "marina_dark"), (.22, .07, "marina_dark"), (.15, .10, "marina_dark"), (0, .11, "marina_dark")], 12, at(wx, cy + sy * .70, wz + .60, 0, -math.pi / 2 * sy), 50)
    b.rbox((wx, cy, wz + .05), (1.96, 1.10, .12), y, .03)
    b.rbox((wx + .86, cy, wz + .36), (.14, 1.12, .60), y, .04)
    prof = [(.50, -.53, "marina_dark"), (.50, -.46, "marina_dark")]
    for q in range(9):
        a = -.45 + q * .1
        prof += [(.37, a, "marina_rubber"), (.42, a + .025, "marina_rubber"), (.42, a + .075, "marina_rubber")]
    b.lathe(prof + [(.37, .45, "marina_dark"), (.50, .46, "marina_dark"), (.50, .53, "marina_dark")], 18, at(wx, cy, wz + .66, 0, -math.pi / 2), 25)
    # rope over the boom to the hook
    hx = cx - 11
    t.tube([(wx - .40, cy, wz + .80), (cx - 4.2, cy, 9.20), (hx + .30, cy, 9.14)], .030, "marina_rubber", 5)
    t.lathe([(.29, -.19, y), (.34, -.17, y), (.36, -.14, y), (.36, .14, y), (.34, .17, y), (.29, .19, y)], 18, at(hx, cy, bz, 0, 0, math.pi / 2), 40)
    if not SWING:                                                            # else osb_swing.crane_hook hangs here
        t.rbox((hx, cy, bz - .42), (.24, .30, .20), y, .04)
        for s in (-.05, .05):
            t.tube([(hx + s, cy, 8.32), (hx + s, cy, 7.55)], .022, "marina_rubber", 5)
        t.soft((hx, cy, 7.36), (.28, .36, .46), .08, y)
        for sy in (-1, 1):
            t.bolt((hx, cy + sy * .18, 7.40), (0, sy, 0), .075)
        t.ring((hx, cy, 7.03), (1, 0, 0), .10, .036, "marina_metal", 14, 7)
        # slings down to the ends of the bar, clear of the hands in the middle
        for sy in (-1, 1):
            t.tube([(hx, cy + sy * .05, 6.97), (hx, cy + sy * .60, 6.24)], .030, "marina_dark", 6)
            t.lathe([(.085, 0, y), (.13, .015, y), (.13, .085, y), (.11, .10, y), (0, .105, y)], 14, at(hx, cy + sy * .60, 6.1, 0, -math.pi / 2 * sy), 40)
            t.ring((hx, cy + sy * .64, 6.24), (1, 0, 0), .06, .024, "marina_metal", 10, 5)
        t.tube([(hx, cy - .69, 6.1), (hx, cy + .69, 6.1)], .085, y, 14)
    # switch box and its cable
    b.soft((cx, cy - .53, 2.75), (.52, .24, .80), .06, "marina_rim")
    for u in (-.19, .19):
        for z in (-.31, .31):
            t.bolt((cx + u, cy - .65, 2.75 + z), (0, -1, 0), .028)
    t.tube(curve([(cx, cy - .52, 2.36), (cx, cy - .53, 1.9), (cx, cy - .72, 1.5), (cx, cy - .80, .5)]), .045, "marina_dark", 7)
    t.tube(curve([(cx + .30, cy - .45, 3.1), (cx + .30, cy - .52, 6.2), (cx + .12, cy - .57, 6.95), (cx - .4, cy - .57, 7.7)]), .035, "marina_dark", 6)
    t.rbox((cx - .43, cy - .57, 7.74), (.20, .11, .16), "marina_steel", .025)
    # back beam with the counterweight: exactly the end of the boom in COL_MarinaCrane, the way up to the boom starts on it
    b.rbox((cx + .355, cy, bz), (1.71, .43, .55), n, .04)
    b.box((cx + 1.58, cy, bz), (.78, .38, .47), "marina_dark")
    for i, m in enumerate(("marina_dark", y, "marina_dark")):
        b.rbox((cx + 1.33 + .27 * i, cy, bz), (.25, .45, .55), m, .035)
        for sy in (-1, 1):
            t.bolt((cx + 1.33 + .27 * i, cy + sy * .225, bz), (0, sy, 0), .06)
    b.make("MarinaCrane", c)
    t.make("NC_CraneTrim", c)


# ---------------------------------------------------------------- the repair shed
def lamp_dome(b, x, y, z, top, s=1.0):
    """Hanging lamp: yellow shade, warm light inside."""
    m, d, g = "marina_yellow", "marina_dark", "shop_lamp_glow"
    b.tube([(x, y, z + .30 * s), (x, y, top)], .018, d, 5)
    b.lathe([(.42 * s, 0, m), (.40 * s, .07 * s, m), (.24 * s, .22 * s, m), (.10 * s, .28 * s, d), (.08 * s, .40 * s, d), (0, .41 * s, d)], 16, at(x, y, z), 40)
    b.lathe([(0, .055 * s, g), (.40 * s, .010 * s, g)], 16, at(x, y, z) @ Matrix.Diagonal((1, 1, 1, 1)), 40)
    b.ball((x, y, z + .03 * s), (.13 * s, .13 * s, .11 * s), g, 10, 6)


def shed(c, X1):
    """Boat shed of the yard, green roof (the blue one is the repair shed on the pier): 13 x 17 m, open towards the street in the west in two bays, with a boarded pier between them that stops a
    runaway cart. The outside of walls and roof is where the old blue shed had it."""
    b, t, i = M(410), M(411), M(412)
    x0, x1, y0, y1 = X1 + 18.5, X1 + 31.5, 5.5, 22.5
    H, P, wd, nv, ym, xr = 6.3, .26, "marina_wood", "marina_dark", 14.0, X1 + 25
    b.rbox((xr, ym, -.02), (13.0, 16.9, .12), "marina_floor", .02)
    b.rbox((x0 - .10, ym, -.01), (.50, 16.9, .12), "marina_metal", .02)

    def wall(p, q, out, holes=()):
        """Pale boards outside, darker ones inside; holes (from, to, low, high) are windows"""
        p, q, N = V((*p, 0)), V((*q, 0)), V((*out, 0))
        L = (q - p).length
        U = (q - p) / L
        rz, n, g = math.atan2(U.y, U.x), round(L / .52), .012
        for k in range(n):
            a, e = L * k / n, L * (k + 1) / n
            cuts = [a + g, *(s for h in holes for s in h[:2] if a + g + .01 < s < e - g - .01), e - g]        # a window may begin in the middle of a board
            for (ua, da), (ub, db), lean in (((a, g), (a + g, 0), -.7), *(((s, 0), (t, 0), 0) for s, t in zip(cuts, cuts[1:])), ((e - g, 0), (e, g), .7)):
                h = next((h for h in holes if h[0] < (ua + ub) / 2 < h[1]), None)
                for z0, z1 in ((.42, h[2]), (h[3], H)) if h else ((.42, H),):
                    b.quad([p + U * ua - N * da + UP * z0, p + U * ub - N * db + UP * z0, p + U * ub - N * db + UP * z1, p + U * ua - N * da + UP * z1], N + U * lean, "marina_plank")
        b.rbox((p + q) / 2 + UP * .21 - N * .08, (L + .06, .32, .42), "concrete", .03, rz)
        b.panel(p - N * P, U, -N, 0, L, 0, H, "marina_room", holes)
        for k in range(1, round(L / 1.1)):
            a = L * k / round(L / 1.1)
            if not any(h[0] - .1 < a < h[1] + .1 for h in holes):
                b.rbox(p + U * a - N * (P + .02) + UP * H / 2, (.09, .06, H), "marina_wood", .012, rz)
        for h0, h1, z0, z1 in holes:
            m, cz, w, hh = p + U * (h0 + h1) / 2 - N * P / 2, (z0 + z1) / 2, h1 - h0, z1 - z0
            for s in (-1, 1):
                b.rbox(m + U * s * w / 2 + UP * cz, (.12, P + .10, hh + .12), nv, .02, rz)
                b.rbox(m + UP * (cz + s * hh / 2), (w, P + .10, .12), nv, .02, rz)
                b.quad([m + U * u * w / 2 + N * s * .012 + UP * (cz + v * hh / 2) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))], N * s, "marina_glass")
            b.rbox(m + UP * cz, (.06, .10, hh), nv, .01, rz)
            b.rbox(m + UP * (cz + .15), (w, .10, .06), nv, .01, rz)
            b.rbox(m + N * (P / 2 + .06) + UP * (z0 - .10), (w + .30, .26, .09), wd, .02, rz)
    wins = lambda L, n: [(L * (k + .5) / n - .85, L * (k + .5) / n + .85, 2.4, 3.9) for k in range(n)]
    wall((x0, y0), (x1, y0), (0, -1), wins(13, 3))
    wall((x1, y0), (x1, y1), (1, 0), wins(17, 3))
    wall((x1, y1), (x0, y1), (0, 1))
    for y in (y0, y1):
        b.rbox((x1, y, H / 2), (.40, .40, H), wd, .04)
    # gables
    zr, ex = 9.4, x0 - .8
    slope = (zr - H) / (xr - ex)
    for y, s in ((y0, -1), (y1, 1)):
        for off, m, sd in ((0, "marina_plank", 1), (P, "marina_room", -1)):
            b.quad([(x0, y - s * off, H), (x1, y - s * off, H), (x1, y - s * off, H + slope * .8), (xr, y - s * off, zr - .10), (x0, y - s * off, H + slope * .8)], (0, s * sd, 0), m)
        b.rbox((xr, y + s * .05, H + .02), (13.2, .22, .30), wd, .03)
        for k in range(-5, 6):
            h = zr - H - slope * abs(k * 1.08) - .25
            b.rbox((xr + k * 1.08, y + s * .015, H + h / 2), (.06, .05, h), "marina_plank", .012)
        b.lathe([(.52, 0, nv), (.52, .08, nv), (.43, .10, nv), (.41, .04, "marina_glass"), (0, .04, "marina_glass")], 20, at(xr, y + s * .03, 7.75, 0, -s * math.pi / 2), 40)
    # roof: navy sheets with standing seams
    th, yr0, yr1 = .16, 5.0, 23.0
    for s in (-1, 1):
        e, r = V((xr + s * (xr - ex), 0, H)), V((xr, 0, zr))
        d, L, cen = (r - e).normalized(), (r - e).length, (e + r) / 2
        n = V((s * d.z, 0, abs(d.x)))
        tilt = math.asin(d.z) if s > 0 else -math.asin(d.z)
        q = lambda p, y, k: V((p.x, y, p.z)) + n * k
        b.quad([q(e, yr0, 0), q(e, yr1, 0), q(r, yr1, 0), q(r, yr0, 0)], n, "marina_green")
        b.quad([q(e, yr0, -th), q(e, yr1, -th), q(r, yr1, -th), q(r, yr0, -th)], -n, "marina_plank")
        for k in range(21):
            b.rbox(V((cen.x, yr0 + .10 + (yr1 - yr0 - .20) * k / 20, cen.z)) + n * .035, (L, .055, .09), "marina_green", .018, 0, 0, tilt)
        for y in (yr0, yr1):
            b.rbox(V((cen.x, y, cen.z)) - n * .10, (L + .06, .14, .34), nv, .04, 0, 0, tilt)
        b.rbox((e.x + s * .02, ym, H - .06), (.20, 18.1, .30), nv, .05)
        t.tube([(e.x + s * .17, yr0 - .02, H + .02), (e.x + s * .17, yr1 + .02, H + .02)], .085, nv, 8)
    b.tube([(xr, yr0 - .06, zr + .05), (xr, yr1 + .06, zr + .05)], .17, nv, 10)
    for y in (10.8, 17.2):                                                   # vents
        b.lathe([(.34, 0, nv), (.34, .55, nv), (.52, .58, nv), (.52, .66, nv), (.10, .95, nv), (0, .96, nv)], 14, at(xr, y, zr + .05), 40)
    # front: posts on stone feet, knee braces, a deep beam with yellow plates, boards between the posts of the piers
    fx, bz, pw = x0 - .02, 5.46, .52
    for y in (y0 + .28, 7.72, 12.45, 15.55, 20.28, y1 - .28):
        b.rbox((fx, y, .24), (pw + .20, pw + .20, .50), "concrete", .05)
        b.rbox((fx, y, 2.8), (pw, pw, 5.0), wd, .05)
        for z in (.78, 4.80):
            t.bolt((fx - pw / 2, y, z), (-1, 0, 0), .055)
    b.rbox((fx - .14, ym, bz + .06), (.66, 17.5, .74), wd, .06)
    for y in (y0 + 1.1, 10.1, ym, 17.9, y1 - 1.1):
        t.rbox((fx - .49, y, bz + .08), (.07, 1.50, .36), "marina_yellow", .03)
        for s in (-.60, .60):
            t.bolt((fx - .525, y + s, bz + .08), (-1, 0, 0), .06)
    for y, s in ((7.72, 1), (12.45, -1), (15.55, 1), (20.28, -1)):
        b.beam((fx, y + s * .12, 3.60), (fx, y + s * 1.50, bz - .20), .32, .32, wd, .04)
    for a, e in ((y0 + .5, 7.50), (12.68, 15.32), (20.50, y1 - .5)):
        n = round((e - a) / .44)
        for k in range(n):
            b.rbox((fx + .06, a + (e - a) * (k + .5) / n, 2.75), (.16, (e - a) / n - .008, 5.1), "marina_plank", .02)
    b.rbox((fx + .02, ym, 6.05), (.34, 17.3, .56), nv, .03)
    for y in (7.98, 12.19, 15.81, 20.02):                                    # navy frame of each bay
        b.rbox((fx + .18, y, 2.55), (.16, .14, 5.10), nv, .03)
    for a, e in ((7.98, 12.19), (15.81, 20.02)):
        b.rbox((fx + .18, (a + e) / 2, 5.02), (.16, e - a, .16), nv, .03)
        t.rbox((x0 + 1.0, (a + e) / 2, .046), (.12, e - a - .3, .012), "marina_yellow", .004)
    # timbers of the roof
    for y in (7.6, 10.8, 14.0, 17.2, 20.4):
        b.rbox((xr, y, 5.98), (12.6, .22, .30), wd, .03)
        b.rbox((xr, y, 7.5), (.20, .20, 2.9), wd, .02)
        for s in (-1, 1):
            b.beam((xr + s * 6.3, y, H - .06), (xr, y, zr - .42), .20, .24, wd, .03)
            b.beam((xr + s * 3.0, y, 6.1), (xr + s * .2, y, 8.55), .14, .16, wd, .02)
    # ---- the south bay is the workshop: a bench along the south wall with a board of tools over it
    bx, by = x0 + 4.4, y0 + .75
    b.rbox((bx, by, .96), (4.6, .86, .10), wd, .025)
    b.rbox((bx, by, .30), (4.3, .72, .06), wd, .02)
    for u in (-2.1, 0, 2.1):
        for v in (-.32, .32):
            b.rbox((bx + u, by + v, .48), (.13, .13, .90), wd, .02)
    ty = y0 + P + .11
    i.rbox((bx + .1, y0 + P + .05, 1.70), (3.6, .07, 1.10), "marina_dark", .02)
    for k in range(6):                                                       # spanners, big to small
        x, L = bx - 1.45 + k * .30, .62 - k * .055
        i.rbox((x, ty, 1.75), (.055, .03, L), "marina_steel", .01)
        for s in (-1, 1):
            i.ring((x, ty, 1.75 + s * (L / 2 + .04)), (0, 1, 0), .050, .024, "marina_steel", 8, 4)
    for k, m in enumerate(("marina_red", "marina_yellow", "marina_blue")):   # hammers, a saw
        x = bx + .55 + k * .32
        i.rbox((x, ty, 1.62), (.045, .035, .46), wd, .012)
        i.rbox((x, ty + .02, 1.88), (.20, .06, .08), m, .015)
    i.rbox((bx + 1.55, ty, 1.70), (.40, .03, .16), "marina_steel", .01)
    i.rbox((bx + 1.55, ty, 1.85), (.16, .04, .16), "marina_yellow", .02)
    for x, m, h in ((-1.9, "marina_yellow", .26), (-1.45, "marina_yellow", .20), (.9, "marina_red", .22), (1.8, "marina_yellow", .30)):
        i.soft((bx + x, by - .05, 1.01 + h / 2), (.36, .28, h), .04, m, None, 1)
    i.rbox((bx - .4, by + .10, 1.10), (.20, .30, .18), "marina_metal", .03)    # vice
    i.rbox((bx - .4, by + .34, 1.18), (.22, .10, .14), "marina_metal", .02)
    i.tube([(bx - .4, by + .36, 1.12), (bx - .4, by + .56, 1.12)], .02, "marina_steel", 6)
    for u in (-1.2, .9):
        b.soft((bx + u, by, .55), (.70, .52, .42), .05, "marina_yellow", None, 1)
    # red tool chest on wheels, its drawers towards the street
    rx, ry = x0 + 3.0, 10.6
    b.soft((rx, ry, .60), (.62, 1.10, .86), .05, "marina_red")
    b.rbox((rx, ry, 1.06), (.68, 1.16, .07), "marina_dark", .02)
    for k in range(5):
        i.rbox((rx - .315, ry, .30 + k * .155), (.03, .96, .125), "marina_red", .012)
        i.rbox((rx - .34, ry, .335 + k * .155), (.03, .60, .03), "marina_steel", .01)
    for sx in (-.22, .22):
        for sy in (-.42, .42):
            i.lathe([(0, -.03, "marina_rubber"), (.08, -.03, "marina_rubber"), (.08, .03, "marina_rubber"), (0, .03, "marina_rubber")], 9, at(rx + sx, ry + sy, .12, 0, math.pi / 2), 40)
    i.soft((rx, ry - .2, 1.15), (.22, .34, .10), .03, "marina_navy", None, 1)
    # shelves along the back wall
    sx = x1 - P - .36
    for y in (7.4, 9.5, 11.6, 14.6, 16.7, 18.8):
        for u in (-.98, .98):
            for v in (-.28, .28):
                b.slab((sx + v, y + u, 1.7), (.06, .06, 3.4), "marina_navy_deep", "FKLR")
        for z in (.35, 1.20, 2.05, 2.90):
            b.rbox((sx, y, z), (.62, 2.04, .05), "marina_navy_deep", .012)
            u = -.92
            while u < .62:
                w, h = i.r.uniform(.30, .50), i.r.uniform(.26, .48)
                if u + w < .93 and i.r.random() < .86:
                    m = i.r.choice(("marina_yellow", "marina_yellow", "marina_yellow", "marina_red", "marina_wood", "marina_blue", "marina_plank"))
                    i.soft((sx - .04, y + u + w / 2, z + .03 + h / 2), (.44, w - .05, h), .035, m, None, 1)
                    if m == "marina_yellow":
                        i.rbox((sx - .265, y + u + w / 2, z + h * .70), (.02, w * .4, .05), "marina_dark", .005)
                u += w
    # ---- the north bay holds a boat on trestles, bow to the street
    mx, my = x0 + 4.7, 17.9
    b.absorb(move(motorboat(871, 6.0, "hull_white"), at(mx, my, 1.62, math.pi / 2)))
    for u in (-1.75, 1.35):
        b.rbox((mx + u, my, .92), (.20, 1.30, .16), nv, .03)
        for s in (-1, 1):
            b.beam((mx + u, my + s * .95, .06), (mx + u, my + s * .42, 1.02), .16, .16, nv, .03)
            b.beam((mx + u - .42, my + s * .95, .10), (mx + u + .42, my + s * .95, .10), .14, .14, nv, .03)
            i.rbox((mx + u, my + s * .50, 1.06), (.34, .30, .12), "marina_rubber", .03, 0, s * .5)
    # yellow bins, drums, crates, a ladder and ropes
    b.soft((x0 + 1.55, 7.05, .46), (.80, .80, .90), .06, "marina_yellow")
    i.rbox((x0 + 1.55, 7.05, .93), (.88, .88, .06), "marina_yellow", .02)
    b.soft((x0 + 1.4, 13.2, .40), (.62, .74, .78), .06, "marina_yellow")
    drum(b, x0 + 1.4, 21.5, .04, "marina_blue")
    drum(b, x0 + 2.15, 21.7, .04, "marina_red")
    for x, z, s, r in ((11.2, .04, .8, .1), (11.2, .84, .66, -.1), (10.2, .04, .7, .05)):
        crate(b, x0 + x, 21.4, z, s, r)
    yl = y1 - P
    for s in (-.22, .22):
        i.beam((x0 + 7.4 + s, yl - .55, .04), (x0 + 7.4 + s, yl - .06, 4.2), .05, .10, "marina_yellow", .012)
    for k in range(12):
        f = (k + .7) / 12.4
        i.tube([(x0 + 7.18, yl - .55 + .49 * f, .04 + 4.16 * f), (x0 + 7.62, yl - .55 + .49 * f, .04 + 4.16 * f)], .022, "marina_steel", 5, (False, False))
    for y in (13.5, 14.3, 15.0):
        i.absorb(move(hung_rope(), at(x0 + .13, y, 2.1, math.pi / 2)))
    for x, y, z in ((1.5, 10.1, 3.55), (1.5, 17.9, 3.75), (7.2, 9.6, 4.1), (9.4, 17.9, 4.1)):
        top = H + slope * (xr - ex - abs(x0 + x - xr)) - th * math.hypot(1, slope)
        lamp_dome(i, x0 + x, y, z, top + .02)                                 # up to the boards of the roof
        i.rbox((x0 + x, y, top - .01), (.15, .15, .10), "marina_dark", .015)
    # outside: life ring on the pier, wall lamps
    life_ring(t, at(fx - .12, ym, 2.55, -math.pi / 2), .46, .125)
    t.tube([(fx - .02, ym, 3.20), (fx - .16, ym, 3.21)], .03, "marina_metal", 6)
    for y in (6.72, 21.28):
        t.tube([(fx - .02, y, 3.75), (fx - .34, y, 3.95), (fx - .48, y, 3.80)], .028, "marina_dark", 6)
        t.lathe([(.23, 0, "marina_dark"), (.21, .05, "marina_dark"), (.07, .17, "marina_dark"), (0, .19, "marina_dark")], 12, at(fx - .48, y, 3.62), 40)
        t.ball((fx - .48, y, 3.63), (.10, .10, .08), "shop_lamp_glow", 8, 5)
    # crates in the yard, where they always stood
    for k, (x, y) in enumerate(((9, -3), (12, -4), (9.5, 24), (28.4, 28))):
        crate(b, X1 + x, y, 0, 1.5, k * .3)
    crate(b, X1 + 9.05, -3.05, 1.5, 1.1, .5)
    cool_box(b, X1 + 10.45, -2.2, .01, .3, 1.25)
    b.make("MarinaYard", c)
    t.make("NC_ShedTrim", c)
    i.make("NC_ShedInside", c)


# ---------------------------------------------------------------- things in the yard
def container(b, x, y, z, m, rz=0):
    """Sea container with soft corrugation, 6.1 x 2.44 x 2.5 m."""
    o, L, W, H = M(1), 6.1, 2.44, 2.5
    m = PAINT.get(m, m)
    for sg in (-1, 1):                                                       # frame
        for v in (-1, 1):
            o.rbox((sg * (L / 2 - .07), v * (W / 2 - .07), H / 2), (.16, .16, H), m, .03)
        for zz in (.09, H - .08):
            o.slab((0, sg * (W / 2 - .05), zz), (L - .2, .13, .17), m, "FKTB")
            o.slab((sg * (L / 2 - .05), 0, zz), (.13, W - .2, .17), m, "LRTB")
        g = [(-L / 2 + .14 + (L - .28) * k / 44, sg * (W / 2 - (.035 if k % 4 in (0, 3) else .095))) for k in range(45)]
        for a, e in zip(g, g[1:]):
            n = V((e[1] - a[1], -(e[0] - a[0]), 0)) * (1 if sg < 0 else -1)
            o.quad([(*a, .16), (*e, .16), (*e, H - .15), (*a, H - .15)], n.normalized() + V((0, sg * .5, 0)), m)
    o.rbox((0, 0, H - .05), (L - .2, W - .2, .06), m, .01)
    o.slab((-L / 2 + .08, 0, H / 2), (.02, W - .2, H - .2), m, "L")
    for v in (-1, 1):                                                        # doors
        o.rbox((L / 2 - .05, v * .56, H / 2), (.07, 1.05, H - .32), m, .02)
        for u in (.35, .85):
            o.tube([(L / 2 + .02, v * u, .16), (L / 2 + .02, v * u, H - .16)], .022, "marina_rim", 5)
            o.rbox((L / 2 + .03, v * u, 1.05), (.04, .22, .05), "marina_rim", .01)
    give(b, move(o, at(x, y, z, rz)))


def forklift(b, x, y, z=0):
    """Nose (the forks) along +x."""
    o, m, d = M(1), "marina_yellow", "marina_dark"
    o.soft((-.15, 0, .60), (1.75, 1.08, .56), .12, m, None, 2)
    o.soft((-.88, 0, .82), (.50, 1.10, .98), .20, d, None, 2)
    o.rbox((-.20, 0, .34), (1.5, .96, .20), d, .04)
    o.soft((.52, 0, .92), (.34, 1.0, .42), .10, m)
    o.soft((-.38, 0, .98), (.50, .52, .14), .05, d)
    o.soft((-.60, 0, 1.28), (.14, .50, .52), .05, d)
    o.tube([(.45, 0, 1.05), (.24, 0, 1.34)], .03, d, 6)
    o.ring((.22, 0, 1.36), (-.55, 0, 1), .17, .020, d, 14, 5)
    for s in (-.46, .46):
        o.tube([(.62, s, 1.05), (.46, s, 1.95), (.36, s, 2.12)], .035, d, 6)
        o.tube([(-.92, s, 1.25), (-.84, s, 1.95), (-.74, s, 2.12)], .035, d, 6)
    o.soft((-.19, 0, 2.15), (1.30, 1.08, .09), .04, m)
    for s in (-.36, .36):
        o.rbox((.86, s, 1.30), (.13, .11, 2.50), "marina_metal", .02)
        o.rbox((1.02, s * .72, .56), (.06, .12, .90), d, .015)
        o.rbox((1.52, s * .72, .13), (1.10, .13, .055), d, .015)
    for zz in (.45, 1.3, 2.45):
        o.rbox((.88, 0, zz), (.09, .80, .10), "marina_metal", .02)
    o.tube([(.82, 0, .3), (.82, 0, 2.2)], .05, "marina_steel", 8)
    for u, r in ((-.72, .26), (.52, .32)):
        for s in (-1, 1):
            wheel(o, u, s * .50, r, .20, s, m)
    give(b, move(o, at(x, y, z)))


def kayak(b, x, y, z, m):
    """Along x, keel at z."""
    P = []
    for i in range(13):
        u = -1 + i / 6
        w, h = .31 * max(0, 1 - abs(u) ** 2.2) ** .85 + .008, .17 * max(0, 1 - abs(u) ** 3) ** .6 + .012
        P.append([(x + u * 2.1, y + w * p, z + .19 + .12 * abs(u) ** 3 + h * q * (1 if q < 0 else .8)) for p, q in circle(10)])
    b.skin(P, m)
    b.tube([(x + .46 * p, y + .20 * q, z + .335) for p, q in circle(14)], .030, "marina_dark", 5, (False, False))
    b.quad([(x + .44 * p, y + .19 * q, z + .338) for p, q in circle(14)[:-1]], UP, "marina_rubber")


def yard_things(c):
    b, t = M(860), M(861)
    for x, y, zz, m, rz in ((102.2, 43.2, 0, "plastic_red", 0), (109.0, 43.3, 0, "hull_blue", 0), (115.8, 43.2, 0, "marina_teal", 0), (105.4, 43.3, 2.5, "awning_yellow", .03), (112.6, 43.2, 2.5, "steel", 0)):
        container(b, x, y, zz + .02, m, rz)
    forklift(b, 108.6, 26.6, .015)
    for x, y, n in ((111.8, 26.5, 5), (93.0, 41.5, 6), (119.2, 25.6, 4)):
        pallet(b, x, y, n)
    for i, (x, y) in enumerate(((102.9, 24.2), (103.6, 24.3), (103.2, 24.95), (93.6, 38.6), (94.3, 38.9))):
        drum(b, x, y, .015, ("marina_blue", "marina_red", "marina_teal")[i % 3])
    k = M(1)
    for x, y, n in ((100.8, -5.4, 8), (103.2, -6.6, 6), (98.4, -6.8, 6)):
        pots(t, x, y, .02, n)
        pot_box(k, x, y, .02, n)
    k.make("COL_YardPots", c)
    # fuel pump under a little roof
    x, y = 92.4, -5.6
    b.rbox((x, y, .12), (2.6, 1.6, .22), "concrete", .05)
    b.soft((x, y, 1.02), (.86, .54, 1.62), .10, "marina_red")
    b.soft((x, y, 1.90), (.92, .60, .22), .08, "marina_cap")
    for s in (-1, 1):
        t.rbox((x, y + s * .275, 1.42), (.60, .04, .42), "marina_cap", .015)
        t.rbox((x, y + s * .30, 1.48), (.44, .02, .16), "marina_dark", .005)
        t.rbox((x, y + s * .275, .80), (.60, .03, .50), "marina_cap", .015)
        t.rbox((x + s * .47, y, 1.35), (.10, .16, .26), "marina_dark", .02)
        t.tube(curve([(x + s * .48, y, 1.46), (x + s * .60, y + .10, 1.25), (x + s * .62, y + .16, .65), (x + s * .54, y + .14, .34), (x + s * .46, y + .10, .60)]), .026, "marina_rubber", 6)
        b.tube([(x + s * 1.1, y, .2), (x + s * 1.1, y, 2.92)], .075, "marina_tube", 10)
        b.lathe([(.16, 0, "marina_navy"), (.15, .08, "marina_navy"), (.08, .12, "marina_navy")], 10, at(x + s * 1.1, y, .22), 40)
    b.soft((x, y, 3.02), (3.1, 2.1, .26), .10, "marina_navy")
    b.rbox((x, y, 2.96), (3.14, 2.14, .07), "marina_cap", .02)
    t.rbox((x, y, 2.90), (.9, .3, .05), "lamp_glow", .015)
    # kayaks on a rack against the north wall of the shed
    for i, m in enumerate(("marina_red", "marina_yellow", "marina_teal", "marina_blue")):
        kayak(b, 110.6, 23.42, .46 + i * .62, m)
    for x in (109.4, 111.8):
        b.rbox((x, 22.98, 1.5), (.14, .14, 3.0), "marina_wood", .025)
        b.rbox((x, 23.3, .05), (.16, .9, .10), "marina_wood", .02)
        for i in range(4):
            b.rbox((x, 23.38, .42 + i * .62), (.09, .84, .08), "marina_wood", .02)
    for x, m in ((110.2, "shop_blue"), (113.4, "plastic_red"), (116.6, "white")):
        car(b, x, 34.1 if m == "white" else 33, .02, math.pi / 2, m, m == "white")
    # floodlights
    for x, y in ((99.2, 24.6), (119.8, 39.5), (93.2, 45.0)):
        b.rbox((x, y, .16), (.62, .62, .34), "concrete", .05)
        b.tube([(x, y, .3), (x, y, .62), (x, y, 7.05)], [.15, .115, .075], "marina_navy", 10)
        b.rbox((x, y, 7.05), (1.5, .12, .12), "marina_navy", .03, .6)
        for s in (-.52, .52):
            o = M(1)
            o.soft((0, 0, 0), (.52, .24, .40), .06, "marina_navy")
            o.window(lambda a, h: V((a, -.121, h)), -.20, .20, -.14, .14, "lamp_glow", None, .006, .3, .1, (0, -1, 0))
            t.absorb(move(o, at(x + s * math.cos(.6), y + s * math.sin(.6), 7.30, .6 + (0 if y < 30 else math.pi), .5)))
    b.make("YardThings", c)
    t.make("NC_YardTrim", c)
    for i, (x, y, rz) in enumerate(((112.4, -2.0, math.pi / 2), (117.4, 28.6, 0))):                    # boats out of the water, on stands
        s = motorboat(871, 6.2, "hull_white", "shop_blue") if i else boat(870, 9, "hull_blue")
        for u in (-2.2, 0, 2.0):
            for e in (-1, 1):
                s.beam((e * 1.35, u, -1.20), (e * .80, u, -.40), .11, .11, "marina_yellow", .02)
                s.rbox((e * 1.35, u, -1.22), (.36, .36, .06), "marina_yellow", .015)
                s.rbox((e * .80, u, -.35), (.26, .30, .07), "marina_rubber", .02, 0, 0, -e * .9)
            s.rbox((0, u, -.95), (.55, .34, .58), "marina_wood", .03)
        o = s.make("CradleBoat_%d" % i, c)
        o.location, o.rotation_euler = (x, y, 1.27), (0, 0, rz)


# ---------------------------------------------------------------- on the promenade
def kiosk(b, x, y, z):
    """Ice-cream kiosk, open to the promenade in the north."""
    red, w, nv = "marina_red", "marina_cap", "marina_navy"
    b.soft((x, y, z + .60), (2.74, 1.94, 1.16), .10, red, None, 2)
    b.rbox((x, y, z + .07), (2.82, 2.02, .14), nv, .03)
    b.soft((x, y, z + 1.22), (2.96, 2.16, .11), .045, w)
    for k in range(9):                                                       # boards on the front
        b.rbox((x - 1.12 + k * .28, y + .975, z + .64), (.255, .04, .84), "marina_deck" if k % 2 else w, .012)
    for u in (-1.30, 1.30):
        for v in (-.90, .90):
            b.tube([(x + u, y + v, z + 1.2), (x + u, y + v, z + 2.36)], .045, "marina_tube", 8)
    b.rbox((x, y - .80, z + 1.80), (2.5, .10, 1.12), w, .02)
    b.rbox((x - .62, y - .73, z + 1.86), (1.02, .05, .74), "marina_navy_deep", .02)
    for k in range(4):
        b.rbox((x - .68, y - .70, z + 2.10 - k * .15), (.62 - .1 * (k % 2), .02, .045), w, .005)
    b.rbox((x + .62, y - .66, z + 1.62), (.95, .20, .05), "marina_wood", .012)
    for k, m in enumerate((red, "marina_yellow", "marina_blue", "marina_teal")):
        b.lathe([(.07, 0, m), (.075, .02, m), (.075, .20, m), (.04, .25, m), (.04, .29, m), (0, .295, m)], 9, at(x + .28 + k * .22, y - .66, z + 1.645), 50)
    for k, m in enumerate(("cream", "marina_cap", "warm_wall", "marina_dark", "marina_teal")):             # tubs and cones
        u = x - .80 + k * .40
        b.lathe([(.14, 0, "marina_steel"), (.15, .16, "marina_steel"), (.135, .165, "marina_steel")], 10, at(u, y + .28, z + 1.27), 50)
        b.ball((u, y + .28, z + 1.42), (.135, .135, .09), m, 9, 6)
        b.lathe([(0, 0, "cardboard"), (.062, .20, "cardboard"), (.066, .215, "cardboard")], 9, at(u, y + .86, z + 1.28), 50)
        b.ball((u, y + .86, z + 1.545), .078, m, 9, 6)
    top, n = V((x, y, z + 3.14)), 12                                         # canopy of bowed segments with a scalloped edge
    for i in range(n):
        m = red if i % 2 else w
        a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        arc = ((0, a0), (.5, (a0 + a1) / 2), (1, a1))
        P = [[V((x + 2.0 * k * math.cos(a), y + 1.40 * k * math.sin(a), top.z - .80 * k ** 1.25 - .05 * math.sin(math.pi * f) * k)) for f, a in arc] for k in (.01, .35, .7, 1)]
        P.append([V((x + 2.02 * math.cos(a), y + 1.42 * math.sin(a), top.z - .80 - (.29 if f == .5 else .18))) for f, a in arc])
        mid = V((math.cos(arc[1][1]), math.sin(arc[1][1]), .9))
        for g, up in ((P[:4], .02), (P[3:], 0)):
            b.skin(g, m, mid)
            b.skin([[p - V((mid.x, mid.y, 0)) * .018 - UP * up for p in r] for r in g], w, -mid)
    b.lathe([(0, 0, "cardboard"), (.07, .05, "cardboard"), (.27, .60, "cardboard"), (.29, .62, "cardboard"), (.29, .67, "cardboard"), (.22, .68, "cardboard")], 14, at(x, y, z + 3.05), 40)
    for k, r, m in ((3.86, .27, "cream"), (4.10, .21, w), (4.29, .15, "warm_wall"), (4.46, .055, red)):
        b.ball((x, y, z + k), (r, r, r * .92), m, 14, 9)


def promenade_things(c, kerb):
    b, nv = M(850), "marina_navy"
    kiosk(b, 8.5, -8.5, kerb)                                                # its canopy ends before the line where swimmers climb out (y -6.6)
    for x in (-15.5, 27.5, 55):                                              # telescopes
        b.lathe([(.20, 0, nv), (.20, .05, nv), (.10, .10, nv), (.065, .20, nv), (.055, .95, nv), (.10, .99, nv), (.10, 1.04, nv), (0, 1.05, nv)], 12, at(x, -9.15, .14), 45)
        b.lathe([(0, -.40, "marina_dark"), (.055, -.40, "marina_dark"), (.065, -.32, "marina_metal"), (.13, -.26, "marina_teal"), (.15, .10, "marina_teal"), (.16, .30, "marina_cap"), (.185, .32, "marina_cap"), (.185, .42, "marina_cap"), (.15, .42, "marina_dark"), (0, .38, "marina_glass")], 14, at(x, -9.22, 1.36, 0, math.pi / 2 - .16), 40)
        for s in (-1, 1):
            b.rbox((x + s * .165, -9.15, 1.26), (.035, .12, .28), nv, .012)
            b.tube([(x + s * .10, -8.92, 1.36), (x + s * .26, -8.86, 1.32)], .018, "marina_dark", 5)
    for x in (-60.5, -27.5, 17, 62.5, 81):                                   # lifebuoys on their posts
        b.rbox((x, -9.55, .95), (.14, .14, 1.72), "marina_wood", .025)
        b.rbox((x, -9.50, 1.55), (.84, .07, .84), nv, .05)
        b.rbox((x, -9.52, 2.02), (.98, .24, .07), "marina_wood", .02)
        life_ring(b, at(x, -9.41, 1.53, math.pi), .27, .078)
    for x in (-49, 13.5, 40.5, 69):                                          # fishing rods
        p, q = V((x, -9.35, .2)), V((x + .15, -11.6, 3.1))
        pts = [p.lerp(q, k / 7) + V((0, .10, .16)) * (4 * k / 7 * (1 - k / 7)) for k in range(8)]
        b.tube(pts[:3], .026, "marina_dark", 6)
        b.tube(pts[2:], [.017, .015, .012, .010, .008, .007], "marina_wood", 5)
        b.lathe([(0, -.05, "marina_steel"), (.055, -.05, "marina_steel"), (.055, .05, "marina_steel"), (0, .05, "marina_steel")], 9, at(x + .05, -9.60, .80, 0, 0, math.pi / 2), 40)
        b.tube([q, q + V((0, -.08, -4.5))], .005, "marina_tube", 3, (False, False))
        m = ("marina_blue", "marina_red")[int(x) % 2]
        b.lathe([(.16, 0, m), (.21, .33, m), (.222, .34, m), (.222, .37, m), (.19, .37, m), (.165, .10, "marina_dark"), (0, .10, "marina_dark")], 12, at(x + .5, -9.2, .14), 40)
        b.tube([(x + .5 + .21 * math.cos(a), -9.1, .50 + .20 * math.sin(a)) for a in [math.pi * k / 6 for k in range(7)]], .010, "marina_steel", 4)
    pots(b, -70.5, -8.6, kerb, 5); pots(b, 78, -8.7, kerb, 6); crates(b, -67.6, -8.9, kerb, 5, .55); crates(b, 84, -8.8, kerb, 7, .6)
    b.make("PromenadeThings", c)


# ---------------------------------------------------------------- what the shared files call
def section(c, X1):
    """The part "marina" of osb_level.build(): docks, moored boats, shed and crane."""
    docks(c)
    for i, (x, y, L, hull, rz) in enumerate(((-34, -22, 9, "hull_white", 0), (-46, -27, 8, "hull_blue", 3.14), (8.5, -21, 9.5, "hull_blue", 0), (-4.5, -27, 8.5, "hull_white", 0),
                                             (50.5, -22, 10, "hull_white", 3.14), (37.5, -26, 8, "hull_blue", 0), (24, -46, 11, "hull_white", 1.1), (-22, -52, 10, "hull_white", 2.0), (70, -44, 9, "hull_blue", .6))):
        o = boat(60 + i, L, hull, y < -40).make("NC_Boat_%d" % i, c)
        o.location, o.rotation_euler = (x, y, -1.15), (0, 0, rz)
    shed(c, X1)
    davit(c, X1 + 10, 4)


def waterfront(c, kerb):
    promenade_things(c, kerb)
    dock_things(c)
    yard_things(c)
