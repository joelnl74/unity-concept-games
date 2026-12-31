"""The golf course west of the town, all of it in Golf.fbx.

A. The course itself, at its place in the world: course() draws the mown grass, greens, bunkers, cart path, stone bank, fences,
pond, plank bridge and planting. shape(), wild(), shore() and cells() bend the land of the level to it (see golf_land.patch).
B. pieces(): shelter, clubhouse, trees and small things as single pieces for the Unity Editor.

The path is made of straight lines and arcs, so every bend has a known radius; its height comes from KEYS. Everything on the
course stands on at(x, y) = land - .06, like the rest of the level. The pines of the level keep their places: the hill they stand
on, x -98 to -135, stays as it is, and the course lies behind it.
"""
import math
import random

import bpy
from mathutils import Matrix
from mathutils.geometry import delaunay_2d_cdt
from osb_core import *
from osb_cafe import K, planter_piece
from osb_street import bunch
import osb_nature as N
import osb_street

PALETTE.update({
    "golf_stripe_light": ("80B040", .95), "golf_stripe_dark": ("70A239", .95), "golf_stripe_mid": ("78A93C", .95),
    "golf_green": ("9AC552", .95), "golf_fringe": ("659A38", .95),
    "golf_sand": ("CDBB9C", .95), "golf_path": ("A69E96", .92), "golf_edging": ("CDC4B6", .9), "golf_joint": ("968E86", .95), "golf_mud": ("8B7A5C", .95),
    "golf_stone": ("A5A19D", .92), "golf_stone_warm": ("B2A99E", .92), "golf_block": ("BFB6A8", .9),
    "golf_roof": ("3B6B54", .62), "golf_roof_dark": ("2C5342", .7), "golf_slate": ("56616E", .8), "golf_slate_dark": ("465059", .8), "golf_frame": ("343D46", .5),
    "golf_plate": ("4C535B", .5, .3), "golf_bolt": ("A3A9AF", .4, .4), "golf_flag": ("D9342B", .7), "golf_white": ("F7F2E6", .6),
    "golf_cup": ("26302A", .9), "golf_soffit": ("9A6636", .85), "golf_glass": ("4C6B80", .10, .1), "golf_canvas": ("F7BE43", .8),
    "golf_window_glow": ("D2A266", .4, 0, .18), "golf_lamp_glow": ("FFD98A", .35, 0, 1.1),
})

class S(osb_street.S):
    """The street kit's builder; a long timber is one piece, so the butt joints of the plank texture are kept off it."""

    def place_uv(self, m, u, v, c, L, H):
        if self.tex(m) != "cedar" or L <= 3.0:
            return super().place_uv(m, u, v, c, L, H)
        t = super().place_uv(m, u, v, V((0, 0, 0)), 2.95, H)                 # a clean stretch for 2.95 m, drawn out to the length
        k = 2.95 / L
        c = V(c)
        return t[0] * k, t[1] - t[0].dot(c) * k, t[2], t[3] - t[2].dot(c)


    def broad(self, *a, **k):
        super().broad(*a, **k)                                               # the foliage shader draws both sides: the lower sheet is not needed
        for i in range(len(self.v) - 5, len(self.v)):
            self.nv.pop(i, None)
        del self.v[-5:], self.f[-4:], self.m[-4:], self.s[-4:]

    def make(self, name, coll, **kw):
        own = dict(zip(osb_street.LEAVES, (N.SUN, N.LIME, N.MID, N.DEEP)))
        self.mats = [own.get(m, m) for m in self.mats]
        return super().make(name, coll, **kw)


STEP = .5                                                               # distance between the points of a centre line
HALF, LIP = 1.6, 1.86                                                   # half the driving width of the path, and the outer foot of its edging
GAP = .06
SPLIT = 12                                                              # this far from the fork its two ways are clear of each other


def smooth(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- the outline of the play area
OLD = [(-93, -46), (122.4, -46), (122.4, 46), (97, 46), (97, 60), (84, 77), (-16, 77), (-12, 90), (-14, 110), (-26, 119), (-46, 119), (-60, 106), (-76, 99), (-94, 87)]
WEST = [(-112, 88), (-135, 88), (-165, 87), (-190, 84), (-208, 76), (-219, 62), (-222, 44), (-221, 20), (-213, 0), (-199, -8.6), (-180, -10.4), (-97, -12.5)]
OUTLINE = OLD + WEST + [(-93, -14.5)]


def inside(x, y, poly=OUTLINE):
    hit = False
    for (ax, ay), (bx, by) in zip(poly, poly[1:] + poly[:1]):
        if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax:
            hit = not hit
    return hit


def edge_gap(x, y):
    best = 1e9
    for (ax, ay), (bx, by) in zip(OUTLINE[12:], OUTLINE[13:]):
        dx, dy = bx - ax, by - ay
        t = max(0, min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)))
        best = min(best, math.hypot(ax + dx * t - x, ay + dy * t - y))
    return best


# ---------------------------------------------------------------- the path
FORK = (-132.5, -3.806)
ENTRY = [((-68.78, 5.70), 0), ((-89.0, -.95), 16), (FORK, 0)]                # from the ring road past the park to the fork
LOOP = [(FORK, 0), ((-144, -4.56), 12.5), ((-152, 28), 20), ((-164, 43), 16), ((-186, 43.5), 13), ((-189.5, 4), 12.5), ((-172, -6.4), 20), (FORK, 0)]
# height of the land under the path, at places near it, in order along the way
KEYS = [((-68.78, 5.70), 0), ((-99, -1.6), .05), ((-108, -2.2), .12), (FORK, .65), ((-141, -2.0), 1.15), ((-145.2, 3), 1.6), ((-146.6, 5.8), 1.98), ((-149.3, 17.2), 2.08), ((-152, 28), 3.32), ((-164, 43), 5.2), ((-176, 43.3), 5.45), ((-185.5, 38), 4.85),
        ((-187.3, 27), 3.9), ((-189, 12), 2.5), ((-184, 0), 1.6), ((-172, -6), 1.2), ((-157, -5.4), 1.15), ((-144.5, -4.6), 1.18), (FORK, .65)]
BRIDGE = ((-157.6, -5.45), 4.4)                                             # middle, and half its length
_net = {}


def rounded_line(keys, step=STEP):
    """Straight lines with an arc of the given radius at every corner."""
    P = [V(p) for p, r in keys]
    out = [P[0]]

    def go(a, b):
        n = max(1, round((b - a).length / step))
        out.extend(a.lerp(b, i / n) for i in range(1, n + 1))
    for i in range(1, len(P) - 1):
        u, w = (P[i] - P[i - 1]).normalized(), (P[i + 1] - P[i]).normalized()
        turn = math.atan2(u.x * w.y - u.y * w.x, u.dot(w))
        r = keys[i][1]
        a, side = P[i] - u * r * math.tan(abs(turn) / 2), V((-u.y, u.x)) * math.copysign(1, turn)
        go(out[-1], a)
        c, n = a + side * r, max(2, round(abs(turn) * r / step))
        for k in range(1, n + 1):
            q = turn * k / n
            out.append(c + V((-side.x * math.cos(q) + side.y * math.sin(q), -side.x * math.sin(q) - side.y * math.cos(q))) * r)
    go(out[-1], P[-1])
    return out


def net():
    """Centre line as nodes (x, y, z, s, tx, ty): the way in, then the loop. Also a grid to find the nearest one fast."""
    if _net:
        return _net
    lines = [rounded_line(ENTRY), rounded_line(LOOP)]
    whole = lines[0] + lines[1][1:]
    s, dist = [0], 0
    for a, b in zip(whole, whole[1:]):
        dist += (b - a).length
        s.append(dist)
    fork = len(lines[0]) - 1
    ks, i0 = [], 0
    for n, (p, z) in enumerate(KEYS):
        hi = len(whole) if n > 13 else round(len(whole) * .72)
        i0 = min(range(i0, hi), key=lambda i: (whole[i] - V(p)).length)
        ks.append((s[i0], z))
    ks[-1] = (s[-1], KEYS[-1][1])

    def raw(q):
        for (a, z0), (b, z1) in zip(ks, ks[1:]):
            if q <= b:
                return z0 + (z1 - z0) * max(0, q - a) / max(b - a, 1e-6)
        return ks[-1][1]
    w = [math.exp(-(k * .75 / 3.2) ** 2 / 2) for k in range(-12, 13)]
    zs = [sum(g * raw(q + (k - 12) * .75) for k, g in enumerate(w)) / sum(w) for q in s]
    zf = zs[fork]                                                         # both ways meet at one height
    d = zf - zs[-1]
    for i in range(fork + 1, len(s)):
        zs[i] += d * smooth(s[-1] - 14, s[-1], s[i])
    step = next(i for i in range(fork, len(s)) if s[i] >= s[fork] + SPLIT)
    for i in range(fork + 1, step):                                        # and stay at one height until they are apart
        j = min(range(step, len(s)), key=lambda k: abs(s[-1] - s[k] - (s[i] - s[fork])))
        m, w = (zs[i] + zs[j]) / 2, 1 - smooth(6, SPLIT, s[i] - s[fork])
        zs[i], zs[j] = zs[i] + (m - zs[i]) * w, zs[j] + (m - zs[j]) * w
    nodes = []
    for i, p in enumerate(whole):
        t = (whole[min(i + 1, len(whole) - 1)] - whole[max(i - 1, 0)]).normalized()
        nodes.append((p.x, p.y, zs[i], s[i], t.x, t.y))
    grid = {}
    for i, q in enumerate(nodes):
        grid.setdefault((math.floor(q[0] / 9), math.floor(q[1] / 9)), []).append(i)
    _net.update(nodes=nodes, grid=grid, fork=fork, length=s[-1], keys=ks)
    _net["bridge"], _net["shelter"], _net["kerb"], _net["sheet"] = (near(*q)[2] for q in (BRIDGE[0], (-147.9, 11.3), (-71.4, 4.83), (-102, -1.8)))
    return _net


def near(x, y):
    """(distance, side to the left, way along, height) of the nearest point of the path, or None more than 18 m from it."""
    g = net()
    i, j = math.floor(x / 9), math.floor(y / 9)
    best = None
    for a in range(i - 2, i + 3):
        for b in range(j - 2, j + 3):
            for k in g["grid"].get((a, b), ()):
                q = g["nodes"][k]
                d = (q[0] - x) ** 2 + (q[1] - y) ** 2
                if best is None or d < best[0]:
                    best = (d, k)
    if best is None:
        return None
    k, n = best[1], g["nodes"]
    q = n[k]
    al, side = (x - q[0]) * q[4] + (y - q[1]) * q[5], -(x - q[0]) * q[5] + (y - q[1]) * q[4]
    o = n[min(k + 1, len(n) - 1)] if al > 0 else n[max(k - 1, 0)]
    gap = abs(side) if 0 < k < len(n) - 1 else math.sqrt(best[0])
    return gap, side, q[3] + al, seam(x, y, gap, q[3] + al, q[2] + (o[2] - q[2]) * min(1, abs(al) / STEP))


def seam(x, y, gap, s, z):
    """Height z of the nearest way, led over to that of the other way where both are as near: no step between them beside the fork."""
    g = net()
    n, fork, L = g["nodes"], g["nodes"][g["fork"]][3], g["length"]
    if fork < s < fork + SPLIT + 8:
        other = [q for q in n if q[3] > L - SPLIT - 8]
    elif s > L - SPLIT - 8:
        other = [q for q in n if fork <= q[3] < fork + SPLIT + 8]
    else:
        return z
    i = min(range(len(other)), key=lambda k: (other[k][0] - x) ** 2 + (other[k][1] - y) ** 2)
    q = other[i]
    al = (x - q[0]) * q[4] + (y - q[1]) * q[5]
    o = other[max(0, min(i + (1 if al > 0 else -1), len(other) - 1))]
    far = math.hypot(x - q[0] - al * q[4], y - q[1] - al * q[5])
    return z + (q[2] + (o[2] - q[2]) * min(1, abs(al) / STEP) - z) * .5 * (1 - smooth(0, 1.6, far - gap))


def path_gap(x, y):
    q = near(x, y) if x < -68 else None
    return q[0] if q else 99


def on_line(s, side=0):
    """Point beside the path: s along it, side to the left. Returns x, y, height of the path there, heading."""
    n = net()["nodes"]
    lo, hi = 0, len(n) - 1
    while hi - lo > 1:
        m = (lo + hi) // 2
        lo, hi = (m, hi) if n[m][3] <= s else (lo, m)
    a, b = n[lo], n[hi]
    f = (s - a[3]) / max(b[3] - a[3], 1e-6)
    p = [a[i] + (b[i] - a[i]) * f for i in range(6)]
    return p[0] - p[5] * side, p[1] + p[4] * side, p[2], math.atan2(p[5], p[4])


def beside(a, side):
    """The same, with the way along counted from the middle of the shelter."""
    return on_line(net()["shelter"] + a, side)


# ---------------------------------------------------------------- the land
GREENS = [(-173.5, 21, 8.0, 6.6, .3), (-150.5, 67, 7.5, 6.2, -.2), (-203.5, 11.5, 6.0, 5.0, .4)]      # x, y, radii, turn
FLAGS = [(-175.5, 22.5), (-148.6, 68), (-204.8, 12.4)]
BUNKERS = [(-163.2, 18.5, 4.6, 2.6, 1.1), (-182.2, 11.4, 3.4, 2.1, 1.3), (-161.8, 62.4, 4.4, 2.6, 1.2), (-195.6, 3.2, 3.4, 2.0, .6)]
TEES = [(-164.5, 35, 3.4, 2.2, -.5), (-194.5, 64.5, 4.0, 2.4, 0), (-196.2, 18.2, 2.8, 1.8, 1.6)]
CLUB, CLUB_Z, CLUB_LOW, CLUB_STAIR = (-200.6, 32.0, 75), 5.6, 4.0, 5.2     # clubhouse: middle of its front wall and its turn; floor; foot of the stairs
POND, POND_Z = (-163.0, 5.2, 8.2, 4.4), .50
CREEK = ((-158.6, 2), (-157.4, -9.2), 1.7)


def oval(q, x, y, wob=0):
    """0 in the middle, 1 on the rim of a green, bunker or tee."""
    cx, cy, a, b, t = q
    u, w = x - cx, y - cy
    u, w = u * math.cos(t) + w * math.sin(t), -u * math.sin(t) + w * math.cos(t)
    r = math.hypot(u / a, w / b)
    if wob and r > 1e-6:
        an = math.atan2(w / b, u / a)
        r /= 1 + wob * (math.sin(2 * an + cx) * .6 + math.sin(3 * an + cy))
    return r


def pond_gap(x, y):
    if not (-174 < x < -146 and y < 16):
        return 99
    cx, cy, a, b = POND
    u, w = (x - cx) / a, (y - cy) / b
    an = math.atan2(w, u)
    d = (math.hypot(u, w) / (1 + .10 * math.sin(2 * an + 1) + .06 * math.sin(3 * an)) - 1) * min(a, b)
    (ax, ay), (bx, by), rad = CREEK
    t = max(0, min(1, ((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2)))
    d2 = math.hypot(x - ax - (bx - ax) * t, y - ay - (by - ay) * t) - rad
    k = max(0, 1 - abs(d - d2) / 2.0)
    return min(d, d2) - k * k * .5


def club_local(x, y):
    a = math.radians(CLUB[2])
    u, w = x - CLUB[0], y - CLUB[1]
    return u * math.cos(a) + w * math.sin(a), -u * math.sin(a) + w * math.cos(a)


def club_world(u, w):
    a = math.radians(CLUB[2])
    return CLUB[0] + u * math.cos(a) - w * math.sin(a), CLUB[1] + u * math.sin(a) + w * math.cos(a)


def rolling(x, y):
    h = .7 + 5.2 * smooth(-4, 50, y) + 2.4 * smooth(45, 84, y)
    h += (.40 * math.sin(x * .085 + .9) * math.sin(y * .10 + .5) + .20 * math.sin(x * .16 + y * .07)) * smooth(-6, 6, y)
    for cx, cy, r, up in ((-176, 32, 10, .9), (-186, 60, 12, .7), (-143, 72, 10, 1.2), (-172, 73, 12, .9), (-210, 6, 8, .7)):
        h += up * math.exp(-((x - cx) ** 2 + (y - cy) ** 2) / (r * r) * 1.6)
    u, w = club_local(x, y)                                               # the clubhouse stands on a level shelf
    k = (1 - smooth(0, 9, max(abs(u) - 12.5, w - 12.5, 0))) * smooth(-7.3, -5.4, w)
    h = h * (1 - k) + CLUB_Z * k
    k = (1 - smooth(-2, 6, abs(u) - 11)) * (smooth(-19, -11.0, w) - smooth(-7.3, -5.4, w))
    return h * (1 - k) + CLUB_LOW * k


def bank_top(a):
    """Height of the stone bank over the path; a is the way along it from the middle of the shelter."""
    return 2.6 * smooth(1.5, 5.2, a) * (1 - .14 * (1 - smooth(6.6, 9.6, a))) * (1 - smooth(14, 21, a))


def mask(x, y):
    """1 on the course, 0 on natural land. The hill with the pines of the level is natural."""
    if x > -135 or x < -248 or y > 114:
        return 0
    return smooth(-135, -145.5, x) * (1 if inside(x, y) else 1 - smooth(1, 30, edge_gap(x, y)))


def wild(x, y):
    """Share of the distant hills (osb_world.hills) that is left here: none under the path and the shelter."""
    if x > -98.6 or y > 200:
        return 1
    own, p = 1, near(x, y)
    if p and p[0] < 17:
        a = p[2] - net()["shelter"]
        own = smooth(2.3, 7.5, p[0])
        if -8.5 < a < 8.5 and p[1] < 0:
            own *= 1 - (1 - smooth(5.4, 8.5, abs(a))) * smooth(-14.0, -10.0, p[1])
        own = 1 - (1 - own) * smooth(-98.6, -103, x)
    if x > -135:
        return own
    k = smooth(-135, -145.5, x)
    return own * (1 - k * (1 if inside(x, y) else 1 - smooth(1, 130, edge_gap(x, y))) * (1 - smooth(120, 200, y)))


def shore(x):
    """South shore west of the town: straight beside the course, then a cove that lets the bay be seen from the fairways."""
    return -13.2 + 34 * smooth(-212, -272, x) * (1 - smooth(-292, -350, x)) - 128 * smooth(-300, -440, x) + 5 * math.sin(x * .05) * smooth(-225, -262, x)


_tops = {}


def shape(x, y, h):
    """Height of the ground where the natural land has the height h. East of x -98.6 nothing changes."""
    if x > -98.6 or x < -248 or y > 114:
        return h
    m = mask(x, y)
    if m > 0:
        c = rolling(x, y)
        for i, q in enumerate(GREENS):
            r = oval(q, x, y)
            if r < 2:
                if i not in _tops:
                    _tops[i] = rolling(q[0], q[1]) + .15
                k = 1 - smooth(1.05, 1.95, r)
                c = c * (1 - k) + (_tops[i] + .012 * (y - q[1]) + .02 * (x - q[0])) * k
        for q in TEES:
            r = oval(q, x, y)
            if r < 1.9:
                k = 1 - smooth(1.1, 1.9, r)
                c = c * (1 - k) + (rolling(q[0], q[1]) + .25) * k
        for q in BUNKERS:
            r = oval(q, x, y, .13)
            if r < 1.8:                                                   # a soft lip round a shallow bowl
                c += .16 * smooth(1.75, 1.15, r) - .62 * smooth(1.10, .35, r) - .10 * smooth(1.12, .98, r)
        h = h * (1 - m) + c * m
    d = pond_gap(x, y)
    if d < 3.2:
        k = smooth(3.2, -.2, d)
        h = h * (1 - k) + (POND_Z - .05 - .60 * smooth(.3, -1.6, d)) * k
    p = near(x, y)
    if p is None or p[0] > 17:
        return h
    gap, side, s, z = p
    a = s - net()["shelter"]
    if -8.5 < a < 8.5 and side < 0:                                       # level floor of the shelter
        k = (1 - smooth(5.4, 8.5, abs(a))) * smooth(-14.0, -10.0, side)
        h = h * (1 - k) + on_line(net()["shelter"])[2] * k
    over = smooth(BRIDGE[1] + .8, BRIDGE[1] - .3, math.hypot(x - BRIDGE[0][0], y - BRIDGE[0][1])) if y < 2 else 0
    k = (1 - smooth(2.3, 7.5, gap)) * (1 - over) * smooth(-.4, 2.6, d if gap > 2.3 else 9)
    h = h * (1 - k) + z * k
    if side > 2 and 0 < a < 22:
        h += bank_top(a) * smooth(2.45, 2.95, side) * (1 - smooth(5.0, 14.0, side))
    return h


def at(x, y):
    from osb_world import land
    return land(x, y) - GAP


# ---------------------------------------------------------------- the mown sheet
X0, Y0 = -225, -9                                                          # corner of the terrain grid of osb_world.terrain()
_cells = set()


def cells():
    """Squares of the terrain grid that sheet() draws finer. osb_world.terrain() leaves them out."""
    if not _cells:
        ok = {(X0 + 3 * i, Y0 + 3 * j): inside(X0 + 3 * i, Y0 + 3 * j) for i in range(44) for j in range(33)}
        _cells.update((x, y) for x, y in ok if x + 3 <= (-99 if y < 3 else -132) and all(ok.get(q) for q in ((x, y), (x + 3, y), (x, y + 3), (x + 3, y + 3))))
    return _cells


def closed(keys):
    k, out = [V(p) for p in keys], []
    for i in range(len(k)):
        a, b, c, d = k[i - 1], k[i], k[(i + 1) % len(k)], k[(i + 2) % len(k)]
        m = max(2, round((c - b).length / 1.6))
        for j in range(m):
            t = j / m
            out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out


FAIR = [closed([(-157, 33), (-155.5, 24), (-153.5, 15.5), (-158, 11.8), (-168, 10.4), (-174.5, 3), (-180, -.5), (-186, 6), (-186.4, 20), (-184, 33), (-176, 40), (-165, 40)]),
        closed([(-143, 76), (-141, 63), (-149, 55), (-163, 50.5), (-176, 50), (-188, 53), (-198, 56), (-204, 64), (-199, 71), (-186, 75), (-168, 78), (-153, 80)])]
WAY, WIDE = [math.radians(142), math.radians(118)], 2.7                    # direction and width of the stripes


def in_poly(p, poly):
    hit = False
    for a, b in zip(poly, poly[1:] + poly[:1]):
        if (a.y > p[1]) != (b.y > p[1]) and p[0] < (b.x - a.x) * (p[1] - a.y) / (b.y - a.y) + a.x:
            hit = not hit
    return hit


def ring_of(q, k, wob=0, n=36):
    cx, cy, a, b, t = q
    out = []
    for i in range(n):
        an = 2 * math.pi * i / n
        r = k * (1 + wob * (math.sin(2 * an + cx) * .6 + math.sin(3 * an + cy)))
        u, w = a * r * math.cos(an), b * r * math.sin(an)
        out.append(V((cx + u * math.cos(t) - w * math.sin(t), cy + u * math.sin(t) + w * math.cos(t))))
    return out


def sheet(c):
    """Grass, sand and path as one welded surface: every outline is an edge of the mesh, so nothing lies on top of anything."""
    cs, r = cells(), random.Random(3)
    pts, edges, seen = [], [], {}

    def free(p, gap):
        i, j = math.floor(p[0] / 3), math.floor(p[1] / 3)
        return all((pts[k][0] - p[0]) ** 2 + (pts[k][1] - p[1]) ** 2 > gap * gap for a in range(i - 1, i + 2) for b in range(j - 1, j + 2) for k in seen.get((a, b), ()))

    def put(p):
        pts.append(V((p[0], p[1])))
        seen.setdefault((math.floor(p[0] / 3), math.floor(p[1] / 3)), []).append(len(pts) - 1)
        return len(pts) - 1

    def in_cells(p, m=0.0):
        return all((X0 + 3 * math.floor((p[0] + a - X0) / 3), Y0 + 3 * math.floor((p[1] + b - Y0) / 3)) in cs for a in (-m, m) for b in (-m, m))
    node = {}
    for x, y in sorted(cs):
        for a, b, o in (((x, y), (x + 3, y), (x, y - 3)), ((x + 3, y), (x + 3, y + 3), (x + 3, y)), ((x, y + 3), (x + 3, y + 3), (x, y + 3)), ((x, y), (x, y + 3), (x - 3, y))):
            if o not in cs:
                for q in (a, b):
                    if q not in node:
                        node[q] = put(q)
                edges.append((node[a], node[b]))

    def line(ps, loop=False, keep=lambda p: True, thin=0):
        ps = [V((p[0], p[1])) for p in ps]
        good = lambda p: in_cells(p, .35) and keep(p)
        ok = [good(p) for p in ps]
        n, runs = len(ps), [[]]
        for i in range(n + 1 if loop else n):
            i %= n
            if ok[i]:
                runs[-1].append(ps[i])
            j = (i + 1) % n
            if thin and ok[i] != ok[j] and (loop or i + 1 < n):              # the very place where the line meets something else
                a, b = (ps[i], ps[j]) if ok[i] else (ps[j], ps[i])
                for _ in range(6):
                    m = (a + b) / 2
                    a, b = (m, b) if good(m) else (a, m)
                runs[-1].append(a)
            if ok[i] and not ok[j]:
                runs.append([])
        for q in runs:
            if thin:
                q = [p for i, p in enumerate(q) if i in (0, len(q) - 1) or i % thin == 0 and i < len(q) - 1 - thin // 2]
            ks = []
            for p in q:
                if not ks or (pts[ks[-1]] - p).length > 1e-3:
                    ks.append(put(p))
            edges.extend(zip(ks, ks[1:]))
    n = net()
    s0, br, fork, L = n["sheet"], n["bridge"], n["nodes"][n["fork"]][3], n["length"]
    N = 330
    for off in (HALF, 1.65, 1.78, LIP):
        for sg in (-1, 1):
            for lo, hi in ((s0, fork), (fork, br - BRIDGE[1] + .35), (br + BRIDGE[1] - .35, L)):
                k = max(2, round((hi - lo) / 1.0))
                line([V(on_line(lo + (hi - lo) * i / k, off * sg)[:2]) for i in range(k + 1)], False, lambda p: path_gap(p.x, p.y) > off - .012)
    for w in (-1, 1):                                                      # square ends at the bridge
        line([V(on_line(br + w * (BRIDGE[1] - .35), t)[:2]) for t in (-LIP, -HALF, -.8, 0, .8, HALF, LIP)])
    line([V(on_line(s0 + .02, t)[:2]) for t in (-LIP, -1.78, -1.65, -HALF, 0, HALF, 1.65, 1.78, LIP)])
    clear = lambda p: path_gap(p[0], p[1]) > LIP + .3
    for q in GREENS:
        for k in (.55, 1.0, 1.22, 1.6):
            line(ring_of(q, k, 0, 64 if k in (1.0, 1.22) else 36), True, clear)
    for q in TEES:
        for k in (1.0, 1.35):
            line(ring_of(q, k, 0, 24), True, clear)
    for q in BUNKERS:
        for k in (.35, .68, .92, 1.0, 1.09, 1.22, 1.5):
            line(ring_of(q, k, .13, 60 if .95 < k < 1.1 else 36 if k > .5 else 16), True, clear)
    for off in (2.42, 2.70, 2.98, 5.0):                                    # foot and top of the stone bank
        line([V(beside(a, off)[:2]) for a in range(0, 23)])
    in_hole = lambda p: any(oval(q, *p) < 1.22 for q in GREENS) or any(oval(q, *p, .13) < 1.09 for q in BUNKERS) or any(oval(q, *p) < 1 for q in TEES)
    for f, w in zip(FAIR, WAY):
        line(f, True, lambda p: clear(p) and not in_hole(p), 1)
        d, e = V((math.cos(w), math.sin(w))), V((-math.sin(w), math.cos(w)))
        lo, hi, a0, a1 = min(p.dot(e) for p in f), max(p.dot(e) for p in f), min(p.dot(d) for p in f), max(p.dot(d) for p in f)
        for k in range(math.floor(lo / WIDE), math.ceil(hi / WIDE) + 1):
            for t in (-.13, .13):
                line([d * (a0 + .55 * i) + e * (k * WIDE + t) for i in range(int((a1 - a0) / .55) + 2)], False, lambda p: in_poly(p, f) and clear(p) and not in_hole(p), 4)

    def fine(x, y):
        if any(oval(q, x, y) < 1.9 for q in GREENS + BUNKERS) or pond_gap(x, y) < 3.6:
            return True
        p = near(x, y)
        if p and (0 < p[1] < 15 and -1 < p[2] - n["shelter"] < 23 or -14 < p[1] < 0 and abs(p[2] - n["shelter"]) < 9):
            return True
        u, w = club_local(x, y)
        return abs(u) < 15 and -12 < w < -4
    for g in (1.5, 3.0):
        for j in range(int(99 / g)):
            for i in range(int(128 / g)):
                p = (X0 + g * (i + .5 * (j % 2)) + r.uniform(-.1, .1), Y0 + g * j * .95 + r.uniform(-.1, .1))
                if in_cells(p, .6) and (g > 2 or fine(*p)) and free(p, g * .52) and path_gap(*p) > LIP + .25:
                    put(p)
    for i in range(1, N, 3):                                               # the middle of the path
        s = s0 + (L - s0) * i / N
        p = on_line(s)[:2]
        if free(p, .7) and abs(s - br) > BRIDGE[1] and in_cells(p, .4):
            put(p)
    vs, _, fs, *_ = delaunay_2d_cdt(pts, edges, [], 0, 1e-4)
    on_path = lambda q, m=0: q and q[2] > s0 - m and abs(q[2] - br) > BRIDGE[1] - .35 - m
    b = B(1)
    for p in vs:
        q = near(p.x, p.y)
        z = at(p.x, p.y)
        if on_path(q, .01) and q[0] < LIP + .01:
            z = q[3] + (0 if q[0] < HALF + .02 else .045 if q[0] < 1.81 else -GAP - .02)
        b.v.append(V((p.x, p.y, z)))
    count = {}
    for f in fs:
        m = sum((vs[k] for k in f), V((0, 0))) / len(f)
        if not in_cells(m):
            continue
        x, y = m
        q = near(x, y)
        if on_path(q) and q[0] < LIP:
            t = "golf_path" if q[0] < HALF else "golf_edging"
        elif any(oval(o, x, y, .13) < 1 for o in BUNKERS):
            t = "golf_sand"
        elif any(oval(o, x, y, .13) < 1.09 for o in BUNKERS):
            t = "golf_fringe"
        elif any(oval(o, x, y) < 1 for o in GREENS):
            t = "golf_green"
        elif any(oval(o, x, y) < 1.22 for o in GREENS):
            t = "golf_fringe"
        elif any(oval(o, x, y) < 1 for o in TEES):
            t = "golf_stripe_light"
        elif pond_gap(x, y) < .1 and at(x, y) < POND_Z:
            t = "golf_mud"
        else:
            t = "grass"
            for fair, w in zip(FAIR, WAY):
                if in_poly(m, fair):
                    e = m.dot(V((-math.sin(w), math.cos(w)))) / WIDE
                    t = "golf_stripe_mid" if abs(e - math.floor(e + .5)) * WIDE < .13 else ("golf_stripe_light", "golf_stripe_dark")[math.floor(e) % 2]
        count[t] = count.get(t, 0) + 1
        i = b.mi(t)
        a, e, g = (b.v[k] for k in f[:3])
        b.f.append(list(f) if (e - a).cross(g - a).z > 0 else list(f)[::-1]); b.m.append(i); b.s.append(True)
    used = {}
    b.f = [[used.setdefault(k, len(used)) for k in f] for f in b.f]
    b.v = [b.v[k] for k in sorted(used, key=used.get)]
    low = {}                                                               # where path_east() takes over, the grass under its end stays down on the land
    for f, m in zip(b.f, b.m):
        q = near(*(sum((b.v[k].xy for k in f), V((0, 0))) / len(f))) if b.mats[m] == "grass" else None
        if q and q[2] < s0:
            for i, k in enumerate(f):
                p = b.v[k]
                q = near(p.x, p.y)
                if abs(q[2] - s0) < .05 and q[0] < LIP - .02:
                    if k not in low:
                        low[k] = len(b.v)
                        b.v.append(V((p.x, p.y, at(p.x, p.y))))
                    f[i] = low[k]
    b.make("GolfGround", c, recalc=False)
    return count


def path_east(c):
    """The path from the road past the park, up to where the sheet takes over. It begins level with the road: kerb and pavement
    dip down to it, see osb_ground.py."""
    b, edge, end = S(5), net()["kerb"], net()["sheet"] + .04
    first = edge - .8                                                      # under the asphalt
    n = round((end - first) / .7)
    prof = ((-LIP - .06, -.30, (-1, 0)), (-LIP, -.05, (-.8, .5)), (-1.78, .045, (-.4, 1)), (-1.65, .045, (.1, 1)), (-HALF, 0, (0, 1)), (HALF, 0, (0, 1)), (1.65, .045, (-.1, 1)), (1.78, .045, (.4, 1)), (LIP, -.05, (.8, .5)), (LIP + .06, -.30, (1, 0)))
    rings, nor = [], []
    for i in range(n + 1):
        s = first + (end - first) * i / n
        x, y, z, a = on_line(s)
        w = smooth(edge + .2, edge + 1.6, s)                              # no edging where the wheels come from the road
        t = V((-math.sin(a), math.cos(a), 0))
        rings.append([V((x, y, max(z, at(x, y) + GAP) + (h if h < 0 else h * w))) + t * d for d, h, q in prof])
        nor.append([t * q[0] + UP * q[1] for d, h, q in prof])
        rings[-1] = [p + UP * swell(s) for p in rings[-1]]
    for k in range(9):
        b.loft([[q[k], q[k + 1]] for q in rings], "golf_path" if k == 4 else "golf_edging", [[q[k], q[k + 1]] for q in nor], False)
    b.make("GolfPathEast", c)


def swell(s):
    """A finger's breadth more where the path cuts into the foot of the slope: the grass of the level came through beside the edging."""
    return .012 * max(0, 1 - abs(s - 27.5) / 4)


def joints(c):
    """Fine lines between the slabs of the path and the stones of its edging."""
    b, L, br, edge = B(1), net()["length"], net()["bridge"], net()["kerb"]

    def mark(s, t0, t1, up):
        if s >= 34 and t1 - t0 > 3:                                           # beside the fork the path is not flat across: there the line follows it in short pieces
            h = [near(*on_line(s, t)[:2])[3] for t in (t0, (t0 + t1) / 2, t1)]
            if abs(h[1] - (h[0] + h[2]) / 2) > .004:
                for i in range(4):
                    mark(s, t0 + (t1 - t0) * i / 4, t0 + (t1 - t0) * (i + 1) / 4, up + .011)
                return
        q = []
        z0 = on_line(s)
        z0 = max(z0[2], at(z0[0], z0[1]) + GAP) + swell(s) if s < 34 else z0[2]
        for ds, t in ((-.022, t0), (.022, t0), (.022, t1), (-.022, t1)):
            x, y, z, a = on_line(s + ds, t)
            q.append((x, y, (z0 if s < 34 else near(x, y)[3]) + up))
        b.add(q, [[0, 1, 2, 3] if t1 > t0 else [3, 2, 1, 0]], "golf_joint")
    s = edge + 6.8
    while s < L - .5:
        for k in (0, 1.6):
            if abs(s + k - br) > BRIDGE[1] + .1:
                if k == 0 and s < L - 16:
                    mark(s, -HALF, HALF, .008)
                for sg in (-1, 1):
                    x, y, z, a = on_line(s + k, 1.72 * sg)
                    if path_gap(x, y) > 1.70:
                        mark(s + k, 1.65 * sg, 1.785 * sg, .052)
        s += 3.2
    b.make("NC_GolfJoints", c, recalc=False)


# ---------------------------------------------------------------- stone, wood and water of the course
STONES = ("nature_rock", "nature_rock", "nature_rock_b")


def boulder(b, c, size, m=None, rz=0.0, n=4, flat=5):
    """A block worn round: flat faces that meet in broad soft edges. 10 n n triangles, open below."""
    r, c, h = b.r, V(c), [s / 2 for s in size]
    m = m or r.choice(STONES)
    R = Matrix.Rotation(rz, 3, 'Z') @ Matrix.Rotation(r.uniform(-.08, .08), 3, 'X') @ Matrix.Rotation(r.uniform(-.08, .08), 3, 'Y')
    cuts = [(V((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-.3, 1))).normalized(), r.uniform(.84, 1.02)) for _ in range(flat)]
    ix, vs, fs, g = {}, [], [], [math.tan(math.pi / 4 * (2 * i / n - 1)) for i in range(n + 1)]

    def point(p):
        k = tuple(round(q * 1000) for q in p)
        if k not in ix:
            v = V(p)
            v = v / (sum(abs(q) ** 5 for q in v) ** .2)
            for d, o in cuts:
                e = v.dot(d) - o
                if e > 0:
                    v = v - d * e * .85
            ix[k] = len(vs)
            vs.append(c + R @ V((v.x * h[0], v.y * h[1], v.z * h[2])))
        return ix[k]
    for a in range(3):
        for sg in (-1, 1):
            if a == 2 and sg < 0:
                continue                                                   # nobody sees it from below
            for i in range(n):
                for j in range(n):
                    q = []
                    for u, w in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)):
                        p = [0, 0, 0]
                        p[a], p[(a + 1) % 3], p[(a + 2) % 3] = sg, g[u], g[w]
                        q.append(point(p))
                    fs.append(q if sg > 0 else q[::-1])
    f0 = len(b.f)
    b.add(vs, fs, m, True)
    if hasattr(b, "keep"):
        b.keep.update(range(f0, len(b.f)))


def spread(line, step):
    """Points evenly along a line, near `step` apart, both ends included."""
    P, L = [V(p) for p in line], [0]
    for a, b in zip(P, P[1:]):
        L.append(L[-1] + (b - a).length)
    n, out = max(1, round(L[-1] / step)), []
    for i in range(n + 1):
        s = L[-1] * i / n
        k = next((j for j in range(1, len(L)) if L[j] >= s - 1e-6), len(L) - 1) - 1
        out.append(tuple(P[k].lerp(P[k + 1], (s - L[k]) / (L[k + 1] - L[k]))))
    return out


def rail_fence(b, pts, high=1.12, sink=0):
    """Split-rail fence: square posts with worn tops, two thick rails. pts: feet, 2D ones stand on the land."""
    P = [V(p) if len(p) > 2 else V((p[0], p[1], at(*p) - sink)) for p in pts]
    for i, p in enumerate(P):
        a = P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]
        b.rbox(p + UP * (high / 2 - .15), (.27, .27, high + .30), "cedar", .045, math.atan2(a.y, a.x), hide=(2, -1))
        if i + 1 < len(P):
            q = P[i + 1]
            d = q - p
            for h in (.42, .86):
                b.rbox((p + q) / 2 + UP * h, (d.length - .16, .115, .20), "cedar", .035, math.atan2(d.y, d.x), 0, -math.asin(d.z / d.length))


FENCE = (4.3, 6.7, 9.1, 11.5, 13.9, 16.3)                                  # posts on the stone bank, way along from the shelter


def fences(c):
    b = S(20)
    rail_fence(b, spread([(-94.5, 86.7), *WEST[:-1], (-98.4, -11.6)], 3.5))
    b.make("GolfFenceEdge", c)
    b = S(23)
    rail_fence(b, [(*beside(a, 3.05)[:2], at(*beside(a, 3.6)[:2])) for a in FENCE])       # on the stone bank
    for p, n, side in (((-187.6, 26), 4, 2.7), ((-164.5, -6.1), 0, 0), ((-150.6, -4.9), 3, -2.7), ((-168, 43), 4, -2.7), ((-188, 10), 3, -2.7), ((-122, -3.1), 4, -2.7)):
        s = near(*p)[2]
        if n:
            rail_fence(b, [on_line(s + 2.6 * k, side)[:2] for k in range(n + 1)])
    b.make("GolfFence", c)


LOOSE = [(-139.6, 21.0, 3), (-143.2, 27.0, 2), (-137.4, 33, 3), (-145.4, 38.5, 3), (-139, 45, 2), (-136.6, 54, 3), (-170.5, 47.6, 2), (-192.6, 45.6, 3), (-192.6, 21.4, 2), (-193.4, 12.6, 2), (-185, -5.2, 3), (-139, -7.8, 3), (-136, 3.4, 3), (-118, 2.2, 3),
         (-106.6, 3.0, 2), (-128, 3.6, 2), (-103.5, -7.4, 2), (-212, 17, 3), (-166, 83.5, 3), (-211, 66, 2), (-137, 78, 2), (-178, -8.4, 2)]


def stones(c):
    """The retaining bank: rows of big worn blocks beside the path. Then boulders in the planting and round the pond."""
    b, r = S(21), random.Random(4)
    b.r = r
    for row in range(4):
        a = 1.6 + row * .5
        while a < 21:
            L = r.uniform(1.15, 1.80)
            x, y, z, an = beside(a + L / 2, 2.66 + row * .13)
            top = bank_top(a + L / 2)
            if top > row * .78 + .18:
                up = min(row * .78 + .36, top - .34)
                boulder(b, (x, y, z - GAP + up), (L + .18, 1.0, 1.04), None, an + r.uniform(-.06, .06))
            a += L
    b.make("GolfBank", c)
    b = N.G(22)
    b.r = r
    for x, y, k in LOOSE:
        for j in range(k):
            q = r.uniform(.60, .95) * (1 if j == 0 else .6)
            u, w = x + (r.uniform(.9, 1.4) * (1 if j % 2 else -1) if j else 0), y + (r.uniform(-.7, .7) if j else 0)
            if path_gap(u, w) > 2.2 + q * 1.2:
                N.rock(b, u, w, at(u, w) + q * .30, q, r.choice(("rock", "rock_dark")), j == 0 and k > 2)
    for i in range(30):                                                    # the rim of the pond
        t = i / 30 * 2 * math.pi
        x, y = POND[0], POND[1]
        while pond_gap(x, y) < .35:
            x, y = x + math.cos(t) * .3, y + math.sin(t) * .3
        if (i * 7) % 10 < 6 and path_gap(x, y) > 3.2:
            N.rock(b, x, y, POND_Z + .02, r.uniform(.34, .62))
    X = CREEK[1][0]
    for dx, y, q in ((-2.4, -8.6, 1.2), (-1.1, -10.0, 1.3), (.5, -10.2, 1.5), (2.2, -9.0, 1.2), (-2.6, -2.0, .9), (1.6, -2.1, 1.0)):
        N.rock(b, X + dx, y, POND_Z + .05, q * .58)
    b.make("GolfStones", c)


def bridge(c):
    b = S(24)
    x, y, z, a = on_line(net()["bridge"])
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(a, 4, 'Z')
    p = lambda u, w, h: M @ V((u, w, h))
    L = BRIDGE[1]
    n = round(2 * L / .32)
    for i in range(n):
        b.rbox(p(-L + 2 * L * (i + .5) / n, 0, -.045), (2 * L / n - .016, 3.86, .12), "cedar", .022, a, hide=(2, -1))
    for w in (-1.55, 0, 1.55):
        b.rbox(p(0, w, -.27), (2 * L - .2, .24, .34), "timber", .04, a)
    for w in (-1.80, 1.80):
        b.rbox(p(0, w, .08), (2 * L, .20, .17), "cedar", .04, a)
        for k in range(4):
            u, st = -L + .35 + (2 * L - .7) * k / 3, (2 * L - .7) / 3
            b.rbox(p(u, w * 1.07, .25), (.26, .26, 1.5), "cedar", .045, a)
            if k < 3:
                for h in (.48, .84):
                    b.rbox(p(u + st / 2, w * 1.07, h), (st - .20, .11, .18), "cedar", .032, a)
    for sg in (-1, 1):
        for w in (-2.3, -.65, .65, 2.3):
            boulder(b, p(sg * (L - .25), w, -.50), (.8, 1.35, .62), None, a, 3)
    b.make("GolfBridge", c)
    w, g, ix, fs = B(25), .9, {}, []
    for i in range(int(28 / g)):
        for j in range(int(26 / g)):
            q = [(-174 + g * (i + u), -10.0 + g * (j + v)) for u, v in ((0, 0), (1, 0), (1, 1), (0, 1))]
            if min(pond_gap(*e) for e in q) < .55:
                fs.append([ix.setdefault(e, len(ix)) for e in q])
    w.add([(x, y, POND_Z - GAP) for x, y in ix], fs, "water", True)
    w.make("NC_PoolGolf", c, recalc=False)


# ---------------------------------------------------------------- planting
def shade(b, o, C, r, tips=None):
    """Light and wind for the leaves added since vertex o: dark in the heart of the clump C, bright at the tips."""
    s = b.__dict__.setdefault("shade", {})
    C = V(C)
    for i in range(o, len(b.v)):
        d = b.v[i] - C
        k = min(1, d.length / r)
        s[i] = (max(.42, min(1, .20 + .76 * k + .16 * d.z / r)), max(0, k - .45) / .55)


def planting(c):
    """Groups of shrubs, hydrangeas and ferns: four kinds, many turns and sizes, drawn as a few big meshes. The plants are those of the nature kit."""
    r, groups = random.Random(12), {}

    def put(k, x, y, s=1.0):
        s *= r.uniform(.9, 1.12)
        if path_gap(x, y) > LIP + .20 + s * (.70 if k == "Fern" else .95) and inside(x, y):
            b = groups.setdefault((x < -168, y > 40), N.G(50))
            z = at(x, y) - .06
            if k == "Fern":
                N.fern(b, x, y, z, s * 1.05)
            else:
                N.bush(b, x, y, z, s * (.72 if k == "Low" else .92), ["leaf_c"] if k == "Leafy" and r.random() < .4 else None, 15 if k == "Low" else 22, 7 if k == "Bloom" else 0)
    for k, a, d, s in (("Bloom", 3.0, 3.7, .9), ("Low", 1.0, 3.6, .8), ("Bloom", 18.8, 4.2, 1), ("Leafy", 20.6, 4.6, 1.1), ("Fern", 22.2, 3.5, .8), ("Bloom", 7.3, -3.9, .9), ("Leafy", 8.6, -5.4, 1.05), ("Bloom", 8.0, -8.0, 1), ("Leafy", 6.6, -11.4, 1.2), ("Bloom", 3.4, -11.6, 1),
                       ("Leafy", .2, -11.8, 1.15), ("Leafy", -3.4, -11.6, 1.2), ("Bloom", -6.4, -10.4, 1), ("Leafy", -7.8, -7.8, 1.1), ("Bloom", -7.6, -4.9, .9), ("Fern", -7.4, -3.4, .8), ("Low", 10.6, -3.6, .9)):
        put(k, *beside(a, d)[:2], s)
    for i, (x, y, n) in enumerate(LOOSE):                                   # a stone never lies alone
        for k, dx, dy, s in ((("Bloom", "Leafy")[i % 2], 1.7, 1.0, 1.05), ("Low", -1.8, .8, .9), ("Fern", .2, -1.6, .85))[:2 + i % 2]:
            put(k, x + dx, y + dy, s)
    for i in range(9):                                                      # under the terrace of the clubhouse, beside the stairs
        u = -10.6 + i * 2.6
        if abs(u - CLUB_STAIR) > 2.6:
            put(("Bloom", "Leafy", "Low")[i % 3], *club_world(u, -8.4 - .3 * (i % 2)), (1, 1.05, .95)[i % 3])
    for t in (.4, 1.0, 1.7, 2.4, 3.2, 5.4):
        put(("Fern", "Low")[int(t * 10) % 2], POND[0] + 10.4 * math.cos(t), POND[1] + 6.4 * math.sin(t), .8)
    for i, k in enumerate(sorted(groups)):
        groups[k].make("NC_GolfPlants_%d" % i, c)
    g, n = N.G(44), 0                                                       # rough grass where nobody mows
    for _ in range(9000):
        x, y = r.uniform(-216, -100), r.uniform(-9.6, 84)
        d = path_gap(x, y)
        if n > 340 or not inside(x, y) or d < 2.15 or x > -134 and y > 6 or any(in_poly((x, y), f) for f in FAIR) or any(oval(q, x, y) < 1.6 for q in GREENS + BUNKERS + TEES) or pond_gap(x, y) < .8:
            continue
        u, w = club_local(x, y)
        a = near(x, y)
        if abs(u) < 12.5 and w > -8 or a and abs(a[2] - net()["shelter"]) < 7 and -11 < a[1] < 0 or not (d < 3.2 or edge_gap(x, y) < 3.5) and r.random() < .72:
            continue
        n += 1
        N.grass_clump(g, x, y, at(x, y) - .02, r.uniform(.18, .34))
    g.make("NC_GrassGolf", c)


# proposal: where the conifers of the nature kit could frame the course. No trunk of the level is moved.
GROVE = [(-208, 56), (-214.5, 52), (-203, 60.5), (-212, 60), (-206, 69), (-196, 77.5), (-186, 80), (-176, 82), (-158, 83.5), (-147, 83), (-139.5, 81.5), (-217, 30), (-217.5, 38), (-216, 22), (-210, 2.5), (-203, -3.2), (-215.5, 13), (-141, 51), (-138, 61),
         (-140.5, 30.5), (-138.5, 25), (-192, 49.6), (-137.6, 69)]


def course(c):
    """All of the course that lies where it belongs in the world."""
    count = sheet(c)
    for f in (path_east, joints, fences, stones, bridge, planting):
        f(c)
    return count


# ---------------------------------------------------------------- single pieces: helpers
def beam(b, p, q, w, h, m="cedar", bev=.04):
    """Squared timber from p to q, w wide and h high, with its broad side upright."""
    p, q = V(p), V(q)
    d = q - p
    b.rbox((p + q) / 2, (d.length, w, h), m, bev, math.atan2(d.y, d.x), 0, -math.asin(max(-1, min(1, d.z / d.length))))


def plate(b, x, y, z, w, h, ny=-1, n=2):
    """Steel plate with round bolts on a timber; ny: the side it is seen from."""
    b.rbox((x, y, z), (w, .05, h), "golf_plate", .014)
    for i in range(n):
        for j in range(2):
            u, v = x + (i / (n - 1) - .5) * (w - .24), z + (j - .5) * (h - .24)
            b.lathe([(.052, 0, "golf_bolt"), (.045, .022, "golf_bolt"), (0, .034, "golf_bolt")], 8, Matrix.Translation((u, y + ny * .024, v)) @ Matrix.Rotation(math.pi / 2 * (1 if ny < 0 else -1), 4, 'X'), 60)


def lantern(b, x, y, z, up=0):
    """Hanging lamp, z is where its rod is fixed; up: how much further the rod goes, into the roof."""
    m = "golf_frame"
    b.tube([(x, y, z + up), (x, y, z - .34)], .014, m, 5, (False, False))
    T = Matrix.Translation((x, y, z - .78))
    b.lathe([(0, -.03, m), (.12, -.03, m), (.13, .0, m), (.10, .02, m)], 10, T)
    b.lathe([(.088, .02, "golf_lamp_glow"), (.112, .28, "golf_lamp_glow")], 10, T)
    b.lathe([(.115, .28, m), (.17, .285, m), (.165, .31, m), (.07, .40, m), (.03, .45, m), (0, .46, m)], 10, T)
    for i in range(4):
        a = i * math.pi / 2 + .4
        b.tube([(x + .10 * math.cos(a), y + .10 * math.sin(a), z - .77), (x + .122 * math.cos(a), y + .122 * math.sin(a), z - .49)], .010, m, 4, (False, False))


def slope(b, x0, x1, y0, y1, z0, z1, t, m, under, seams=0, along='y'):
    """Roof plane from (x0, z0) up to (x1, z1), thick t, between y0 and y1; along='x' swaps x and y."""
    L = math.hypot(x1 - x0, z1 - z0)
    d = V(((x1 - x0) / L, 0, (z1 - z0) / L))
    n = V((-d.z, 0, d.x)) * (1 if d.x > 0 else -1)
    f = (lambda p: V((p.y, p.x, p.z))) if along == 'x' else (lambda p: V(p))
    P = lambda u, y, h: V((x0, y, z0)) + d * u + n * h
    e = .045
    prof = [((0, 0), (-1, -.3)), ((0, t - e), (-1, .3)), ((e, t), (-.35, 1)), ((e + .06, t), (0, 1)), ((L, t), (0, 1))]
    rings = [[f(P(u, y, h)) for (u, h), q in prof] for y in (y0 + e, y1 - e)]
    nor = [[f(d * q[0] + n * q[1]) for _, q in prof]] * 2
    b.loft(rings, m, nor, False)
    b.quad([f(P(0, y0, 0)), f(P(L, y0, 0)), f(P(L, y1, 0)), f(P(0, y1, 0))], f(-n), under)
    for y, s in ((y0, -1), (y1, 1)):
        side = f(V((0, s, 0)))
        b.quad([f(P(0, y, 0)), f(P(L, y, 0)), f(P(L, y, t - e)), f(P(0, y, t - e))], side, m)
        b.quad([f(P(0, y, t - e)), f(P(L, y, t - e)), f(P(L, y - s * e, t)), f(P(0, y - s * e, t))], [side, side, f(n), f(n)], m)
    for i in range(seams):
        y = y0 + (y1 - y0) * (i + .5) / seams
        w = .028
        for q, nn in (([(-w, t), (-w * .5, t + .045)], (-1, .5)), ([(-w * .5, t + .045), (w * .5, t + .045)], (0, 1)), ([(w * .5, t + .045), (w, t)], (1, .5))):
            b.quad([f(P(.01, y + q[0][0], q[0][1])), f(P(L, y + q[0][0], q[0][1])), f(P(L, y + q[1][0], q[1][1])), f(P(.01, y + q[1][0], q[1][1]))], f(V((0, nn[0], 0)) + n * nn[1]), m)
    return n


def block_wall(b, x0, x1, y, z0, z1, ny=-1, step=.95, rows=.42, m="golf_block", deep=.30, rz=0, at0=(0, 0), back=False):
    """Face of a wall of big bevelled stones; rz turns it round at0. back: it can be seen from behind as well."""
    R = Matrix.Translation((*at0, 0)) @ Matrix.Rotation(rz, 4, 'Z')
    k = max(1, round((z1 - z0) / rows))
    h = (z1 - z0) / k
    for j in range(k):
        n = max(1, round((x1 - x0) / step))
        cuts = [x0] + [x0 + (x1 - x0) * (i + (.5 if j % 2 else 0) + b.r.uniform(-.12, .12)) / n for i in range(0 if j % 2 else 1, n)] + [x1]
        for a, c in zip(cuts, cuts[1:]):
            if c - a > .08:
                b.rbox(R @ V(((a + c) / 2, y - ny * deep / 2, z0 + h * (j + .5))), (c - a - .008, deep, h - .008), b.r.choice((m, m, m, "golf_stone_warm")), .030, rz, hide=None if back else (1, -ny))


# ---------------------------------------------------------------- cart shelter
BEAM_Z = 2.96                                                              # over the ground, 2.90 over the path


def shelter(c):
    """Open timber hall. Pivot: middle of the front beam, on the ground. The path runs along x in front of it (y < 0)."""
    b = S(60)
    W, D, Z = 4.8, 6.8, BEAM_Z
    rise = .50                                                             # of the roof
    ridge = Z + .27 + (W + .85) * rise
    b.soft((0, D / 2, -.03), (2 * W + 1.7, D + 1.5, .22), .035, "concrete", None, 1)
    posts = [(x, y) for y in (0, D) for x in (-W, 0, W)] + [(-W, D / 2), (W, D / 2)]
    for x, y in posts:
        b.soft((x, y, .36), (.86, .86, .72), .07, "golf_block", None, 2)
        top = ridge - .16 if x == 0 else Z + .27
        b.rbox((x, y, (.70 + top) / 2), (.44, .44, top - .70), "cedar", .045)
    for y, s in ((0, -1), (D, 1)):
        b.rbox((0, y, Z), (2 * W + 1.7, .36, .46), "cedar", .05)            # the beam to swing from
        for x in (-W, 0, W):
            plate(b, x, y + s * .235, Z, .60, .56, s)
        for x in (-W, 0, W):
            for q in (-1, 1):
                if abs(x + q) < W:
                    beam(b, (x + q * .18, y, Z - 1.18), (x + q * 1.14, y, Z - .22), .22, .24, "cedar", .035)
        for q in (-1, 1):                                                   # struts in the gable
            beam(b, (q * .15, y, Z + .55), (q * 1.45, y, ridge - 1.45 * rise - .22), .20, .22, "cedar", .035)
    for q in (-1, 1):
        beam(b, (q * W, .16, Z), (q * W, D - .16, Z), .34, .42, "cedar", .045)
        for y, e in ((0, 1), (D / 2, -1), (D / 2, 1), (D, -1)):
            beam(b, (q * W, y + e * .18, Z - 1.12), (q * W, y + e * 1.06, Z - .20), .22, .22, "cedar", .035)
        for y in (-.98, D / 3, D * 2 / 3, D + .98):                         # rafters
            beam(b, (q * (W + .95), y, ridge - (W + .95) * rise - .14), (q * .02, y, ridge - .14), .20, .26, "cedar", .035)
        slope(b, q * (W + 1.15), 0, -1.25, D + 1.25, ridge - (W + 1.15) * rise, ridge, .15, "golf_roof", "golf_soffit", 15)
        for k in (.36, .70):
            x = q * (W + .95) * k
            beam(b, (x, -1.05, ridge - abs(x) * rise - .07), (x, D + 1.05, ridge - abs(x) * rise - .07), .14, .12, "timber", .025)
    beam(b, (0, -1.05, ridge - .20), (0, D + 1.05, ridge - .20), .22, .30, "cedar", .04)
    b.tube([(0, -1.27, ridge + .155), (0, D + 1.27, ridge + .155)], .085, "golf_roof_dark", 8)
    for x in (-W / 2, W / 2):
        lantern(b, x, 1.1, ridge - W / 2 * rise - .30, .34)
        lantern(b, x, D - 1.4, ridge - W / 2 * rise - .30, .34)
    b.make("Golf_Shelter", c)
    k = S()
    k.hull((0, D / 2, -.03), (2 * W + 1.7, D + 1.5, .22))
    for x, y in posts:
        k.hull((x, y, .36), (.86, .86, .72))
        k.hull((x, y, 1.7), (.44, .44, 2.2))
    for y in (0, D):
        k.hull((0, y, Z), (2 * W + 1.7, .36, .46))
    for q in (-1, 1):
        k.hull((q * W, D / 2, Z), (.34, D, .42))
        n = V((-rise * -q, 0, 1)).normalized() * .15
        x = q * (W + 1.15)
        vs = [V((x, -1.25, ridge - abs(x) * rise)), V((0, -1.25, ridge)), V((0, D + 1.25, ridge)), V((x, D + 1.25, ridge - abs(x) * rise))]
        k.add(vs + [p + n for p in vs], [[0, 1, 2, 3], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], "golf_roof")
    k.make("COL_Golf_Shelter", c)


# ---------------------------------------------------------------- clubhouse
def gable_planks(b, at, out, z0, z1, ends, h=.285):
    """Planks that close a gable up to the slope of its roof. at(u, z, k): point u along the wall, z high, k behind its face;
    out: where it looks; ends(z): left and right end at a height, and the heights where these lines bend."""
    out, along = V(out), (at(1, 0, 0) - at(0, 0, 0)).normalized()

    def outline(lo, hi, k):
        zs = [lo, *(z for z in ends(lo)[2] if lo + .01 < z < hi - .01), hi]
        return [at(ends(z)[0], z, k) for z in zs] + [at(ends(z)[1], z, k) for z in zs[::-1]]

    def face(p, n):
        """Quads and the like, turned so that they look out."""
        if (p[1] - p[0]).cross(p[2] - p[0]).dot(out) < 0:
            p, n = p[::-1], n[::-1]
        b.quad(p, n, "cedar", uv)
    b.quad(outline(z0, z1, .022), out, "golf_frame")                          # dark, behind the gaps
    n = max(1, round((z1 - z0) / h))
    for i in range(n):
        lo, hi, e = z0 + (z1 - z0) * i / n + .003, z0 + (z1 - z0) * (i + 1) / n - .003, .018
        a, c = ends(lo)[:2]
        uv = b.place_uv("cedar", along, UP, at((a + c) / 2, (lo + hi) / 2, 0), c - a, hi - lo)
        p = outline(lo + e, hi - e, 0)
        face(p, [out] * len(p))
        for u, w, up in ((lo, lo + e, -UP), (hi, hi - e, UP)):
            face([at(ends(u)[0], u, e), at(ends(u)[1], u, e), at(ends(w)[1], w, 0), at(ends(w)[0], w, 0)], [up, up, out, out])


def glazing(b, x0, x1, y, z0, z1, cols, rows, lit=(), post=.12, glass="golf_glass"):
    """Window wall facing -y in a dark slate frame. rows: heights of the cross bars. lit: numbers of the panes with light behind."""
    n = V((0, -1, 0))
    zs, xs, k = [z0, *rows, z1], [x0 + (x1 - x0) * i / cols for i in range(cols + 1)], 0
    for j in range(len(zs) - 1):
        for i in range(cols):
            b.quad([(xs[i], y + .06, zs[j]), (xs[i + 1], y + .06, zs[j]), (xs[i + 1], y + .06, zs[j + 1]), (xs[i], y + .06, zs[j + 1])], n, "golf_window_glow" if k in lit else glass)
            k += 1
    for x in xs:
        b.rbox((x, y, (z0 + z1) / 2), (post if x in (x0, x1) else .09, .14, z1 - z0), "golf_frame", .018, hide=(1, 1))
    for z in zs:
        b.rbox(((x0 + x1) / 2, y - .005, z), (x1 - x0, .13, .11), "golf_frame", .018, hide=(1, 1))


def clubhouse(c):
    """Long, low house on a stone terrace. Pivot: middle of the front wall on the ground of its shelf; the terrace lies at -y."""
    b = S(70)
    X, D, T, F = 11.0, 10.0, 7.0, .12                                       # half length, depth, depth of the terrace, floor
    low = CLUB_LOW - CLUB_Z
    gx, gw, gy = 2.6, 4.5, -1.3                                             # the gable: middle, half width, front
    ry, rz, r1 = 5.2, 5.75, .27                                             # long roof: ridge and slope
    gz, r2 = 7.55, .62                                                      # gable roof
    roof = lambda y: rz - abs(y - ry) * r1
    # terrace: stone face, light coping, plank floor
    block_wall(b, -X - .3, CLUB_STAIR - 1.6, -T, low - .5, F - .12)
    block_wall(b, CLUB_STAIR + 1.6, X + .3, -T, low - .5, F - .12)
    for s in (-1, 1):
        block_wall(b, 0, T, 0, low - .5, F - .12, -1, rz=s * math.pi / 2, at0=(s * (X + .3), -T if s > 0 else 0))
    b.quad([(-X, -T, F), (X, -T, F), (X, 0, F), (-X, 0, F)], UP, "deck")
    for x0, x1 in ((-X - .42, CLUB_STAIR - 1.55), (CLUB_STAIR + 1.55, X + .42)):
        n = max(1, round((x1 - x0) / 1.5))
        for i in range(n):
            b.rbox((x0 + (x1 - x0) * (i + .5) / n, -T + .12, F - .02), ((x1 - x0) / n - .008, .52, .16), "golf_block", .035)
    for s in (-1, 1):
        for i in range(4):
            b.rbox((s * (X + .18), -T + .4 + 1.65 * (i + .5), F - .02), (.48, 1.64, .16), "golf_block", .035)
    N, tread = 10, .36                                                      # stairs
    b.quad([(CLUB_STAIR - 1.6, -T, F), (CLUB_STAIR + 1.6, -T, F), (CLUB_STAIR + 1.6, -T, F - .20), (CLUB_STAIR - 1.6, -T, F - .20)][::-1], (0, -1, 0), "golf_block")      # the last riser
    for i in range(N):
        z = F - (F - low) * (i + 1) / N
        b.rbox((CLUB_STAIR, -T - tread * (i + .5) + .03, z - .12), (3.1, tread + .10, .34), "golf_block", .030, hide=(2, -1))
    for s in (-1, 1):
        for i in range(3):
            y = -T - 1.25 * (i + .5)
            b.rbox((CLUB_STAIR + s * 1.75, y, F + .10 - (F - low) * i / 3 - 1.15), (.46, 1.24, 2.5), "golf_block", .045)
    # railing
    def railing(p, q):
        p, q = V(p), V(q)
        n = max(1, round((q - p).length / 2.1))
        for i in range(n + 1):
            b.rbox(p.lerp(q, i / n) + UP * .55, (.17, .17, 1.06), "cedar", .03)
        beam(b, p + UP * 1.06, q + UP * 1.06, .22, .10, "cedar", .03)
        for h in (.30, .54, .78):
            beam(b, p + UP * h, q + UP * h, .035, .045, "golf_frame", .008)
    e = F + .06
    railing((-X - .1, -T + .15, e), (CLUB_STAIR - 1.65, -T + .15, e))
    railing((CLUB_STAIR + 1.65, -T + .15, e), (X + .1, -T + .15, e))
    for s in (-1, 1):
        railing((s * (X + .1), -T + .15, e), (s * (X + .1), -.3, e))
    # wings: thick posts, window walls between them, planks over them
    cuts = [-X, -X + 3.0, -X + 6.0, gx - gw]
    for i, (x0, x1) in enumerate(zip(cuts, cuts[1:])):
        glazing(b, x0 + .18, x1 - .18, .05, F + .05, 2.85, 3, (2.15,), ((1, 4), (0, 2, 5), (3,))[i])
    glazing(b, gx + gw + .5, X - .18, .05, F + .05, 2.85, 3, (2.15,), (1,))
    for x in (*cuts[:3], X):
        b.rbox((x, .02, 2.1), (.38, .38, 4.2), "cedar", .04)
    for x0, x1 in ((-X, gx - gw), (gx + gw, X)):
        n = 5
        for j in range(n):
            b.rbox(((x0 + x1) / 2, .10, 2.92 + 1.30 * (j + .5) / n), (x1 - x0, .22, 1.30 / n - .006), "cedar", .018, hide=(1, 1))
    # ends and back: stone foot, planks, a few windows
    for s in (-1, 1):
        block_wall(b, 0, D, 0, -.5, .85, -1, 1.1, .45, rz=s * math.pi / 2, at0=(s * (X + .04), 0 if s > 0 else D))
        for j in range(12):
            z = .85 + .285 * (j + .5)
            u0, u1 = .1, D - .1
            if z > 4.15:
                k = (z - 4.15) / r1
                u0, u1 = max(u0, ry - (rz - z) / r1 + .1), min(u1, ry + (rz - z) / r1 - .1)
            if u1 - u0 > .3:
                b.rbox((s * (X - .06), (u0 + u1) / 2, z), (.18, u1 - u0, .279), "cedar", .018, hide=(0, -s))
        for y in (2.6, 7.2):
            b.rbox((s * (X + .03), y, 2.15), (.14, 2.0, 1.5), "golf_frame", .03, hide=(0, -s))
            for k in (-.47, .47):
                b.quad([(s * (X + .104), y + k + a, h) for a, h in ((-.40, 1.5), (.40, 1.5), (.40, 2.8), (-.40, 2.8))], (s, 0, 0), "golf_window_glow" if k * s > 0 and y < 5 else "golf_glass")
    block_wall(b, -X, X, D, -.5, .85, 1, 1.5, .45)
    for j in range(11):
        b.rbox((0, D - .05, .85 + .33 * (j + .5)), (2 * X, .18, .323), "cedar", .018, hide=(1, -1))
    # the gable: timber frame before a high window
    g0, g1 = gx - gw, gx + gw
    top = lambda x: gz - abs(x - gx) * r2 - .30
    n = V((0, -1, 0))
    xs = [g0 + .2 + (2 * gw - .4) * i / 6 for i in range(7)]
    for i in range(6):
        a, d = xs[i], xs[i + 1]
        for j, (z0, z1) in enumerate(((F, 2.35), (2.35, 3.55))):
            b.quad([(a, gy + .06, z0), (d, gy + .06, z0), (d, gy + .06, z1), (a, gy + .06, z1)], n, "golf_window_glow" if (i, j) in ((1, 0), (2, 0), (4, 0), (2, 1), (3, 1)) else "golf_glass")
        b.quad([(a, gy + .06, 3.55), (d, gy + .06, 3.55), (d, gy + .06, top(d)), (a, gy + .06, top(a))], n, "golf_glass")
    for x in xs[1:-1]:
        b.rbox((x, gy, (F + top(x)) / 2), (.10, .14, top(x) - F), "golf_frame", .02, hide=(1, 1))
    for z in (F + .06, 2.35):
        b.rbox((gx, gy, z), (2 * gw - .4, .14, .12), "golf_frame", .02, hide=(1, 1))
    for s in (-1, 1):
        x = gx + s * gw
        b.rbox((x, gy, (F + top(x)) / 2 + .1), (.44, .44, top(x) - F + .2), "cedar", .045)
        block_wall(b, x - .34, x + .34, gy - .34, F, 1.0, -1, .7, .44, deep=.68, back=True)
        b.rbox((x, (gy + .2) / 2, 2.2), (.20, 1.3, 4.0), "cedar", .02)
        beam(b, (gx + s * .10, gy - .10, 3.80), (gx + s * 2.0, gy - .10, top(gx + 2.0) - .02), .20, .24, "cedar", .035)
        beam(b, (x + s * .95, gy - 1.75, gz - (gw + .95) * r2 - .16), (gx, gy - 1.75, gz - .16), .20, .34, "cedar", .04)      # barge boards
        beam(b, (x, gy - 1.6, top(x) + .02), (x, D * .5, top(x) + .02), .30, .32, "cedar", .04)
        slope(b, gx + s * (gw + 1.15), gx, gy - 1.95, D - 1.2, gz - (gw + 1.15) * r2, gz, .17, "golf_slate", "golf_soffit", 0)
    b.rbox((gx, gy - .10, 3.60), (2 * gw + .5, .34, .40), "cedar", .045)
    b.rbox((gx, gy - .10, (3.7 + gz - .3) / 2), (.30, .30, gz - .3 - 3.7), "cedar", .04)
    plate(b, gx, gy - .29, 3.60, .5, .46)
    beam(b, (gx, gy - 1.8, gz - .24), (gx, D - 1.4, gz - .24), .24, .32, "cedar", .04)
    b.tube([(gx, gy - 1.97, gz + .165), (gx, D - 1.2, gz + .165)], .09, "golf_slate_dark", 8)
    # the long roof, whose front covers half of the terrace; in rows of slates with a thick lower edge
    rows = 6
    for y0, y1 in ((-3.35, ry), (D + 1.1, ry)):
        for i, (xa, xb) in [(i, q) for i in range(rows) for q in (((-X - 1.0, gx - gw - .15), (gx + gw + .15, X + 1.0)) if y0 < 0 else ((-X - 1.0, X + 1.0),))]:
            a, d = y0 + (y1 - y0) * i / rows, y0 + (y1 - y0) * (i + 1) / rows
            k = .035
            if y0 < 0 and i > 2:                                              # the upper rows go on until they meet the roof of the gable
                q = (gz - roof(d) - .17) / r2
                xa, xb = (xa, max(xb, gx - q)) if xa < 0 else (min(xa, gx + q), xb)
            slope(b, a, d, xa, xb, roof(a) + k, roof(d) - (.0 if i < rows - 1 else -k), .13, ("golf_slate", "golf_slate", "golf_slate_dark")[(i * 2) % 3 if y0 < 0 else 0], "golf_soffit", 0, 'x')
        for s in (-1, 1):
            beam(b, (s * (X + .92), y0 + .05 * (1 if y0 < 0 else -1), roof(y0) - .10), (s * (X + .92), y1, roof(y1) - .10), .16, .30, "cedar", .035)
    b.tube([(-X - 1.0, ry, rz + .15), (X + 1.0, ry, rz + .15)], .09, "golf_slate_dark", 8)
    # porch: beam to hang from, posts with stone feet
    bz = PORCH_Z
    for x0, x1, ps in ((-X - .6, g0 - .55, (-X + .1, -X + 4.0, g0 - .9)), (g1 + .75, X + .6, (X - .1,))):
        b.rbox(((x0 + x1) / 2, PORCH_Y, bz), (x1 - x0, .32, .38), "cedar", .045)
        for x in ps:
            b.rbox((x, PORCH_Y, (F + .6 + bz - .15) / 2), (.36, .36, bz - .75 - F), "cedar", .04)
            b.soft((x, PORCH_Y, F + .32), (.66, .66, .64), .06, "golf_block", None, 2)
            for q in (-1, 1):
                if x0 < x + q * .9 < x1:
                    beam(b, (x + q * .15, PORCH_Y, bz - .92), (x + q * .86, PORCH_Y, bz - .17), .18, .20, "cedar", .03)
        for i in range(round((x1 - x0) / 1.25) + 1):
            x = x0 + .15 + (x1 - x0 - .3) * i / round((x1 - x0) / 1.25)
            beam(b, (x, -3.3, roof(-3.3) - .10), (x, .1, roof(.1) - .10), .13, .20, "cedar", .025)
    for x in (-X + 2.05, -X + 5.6):
        lantern(b, x, -1.7, roof(-1.7) - .1, .17)
    # chimney
    cx, cy, cz = gx + gw + 1.05, -.2, 8.6
    for j in range(19):
        z = -.3 + (cz + .3) * (j + .5) / 19
        h = (cz + .3) / 19
        w, dp = (1.75, 1.35) if z < 3.2 else (1.45, 1.1)
        k = .5 + (.13 if j % 2 else -.13)
        for x0, x1 in ((-w / 2, -w / 2 + w * k), (-w / 2 + w * k, w / 2)):
            b.rbox((cx + (x0 + x1) / 2, cy, z), (x1 - x0 - .008, dp, h - .008), b.r.choice(("golf_block", "golf_block", "golf_stone_warm")), .03)
    b.rbox((cx, cy, cz + .07), (1.72, 1.36, .20), "golf_block", .05)
    b.rbox((cx, cy, cz + .30), (.90, .66, .30), "golf_frame", .04)
    # the triangles under the roofs: both ends of the house and the back of the gable
    e = lambda y: (rz + .03 - y) / r1
    for s in (-1, 1):
        gable_planks(b, lambda u, z, k: V((s * (X + .03 - k), u, z)), (s, 0, 0), .85 + .285 * 12, rz - .05,
                     lambda z: (max(.1, ry - e(z)), min(D - .1, ry + e(z)), [rz + .03 - (ry - .1) * r1, rz + .03 - (D - .1 - ry) * r1]))
    gable_planks(b, lambda u, z, k: V((u, D - 1.6 - k, z)), (0, 1, 0), roof(D - 1.6) - .02, gz - .10,
                 lambda z: (gx - (gz + .03 - z) / r2, gx + (gz + .03 - z) / r2, []))
    b.make("Golf_Clubhouse", c)
    k = S()
    k.hull((0, -T / 2, (low - .5 + F) / 2), (2 * X + .6, T, F - low + .5))
    k.hull((0, D / 2, 1.8), (2 * X, D, 4.4))
    k.hull((gx, gy / 2, 1.9), (2 * gw + .4, -gy + .4, 3.8))
    k.hull((cx, cy, cz / 2), (1.6, 1.25, cz))
    y0 = -T - N * tread
    k.add([(CLUB_STAIR + s * 1.55, y, z) for y, z in ((y0, low), (-T, F), (-T, low - .4), (y0, low - .4)) for s in (-1, 1)], [[0, 1, 3, 2], [4, 5, 7, 6], [2, 3, 5, 4], [6, 7, 1, 0], [0, 2, 4, 6], [1, 7, 5, 3]], "golf_block")
    for s in (-1, 1):
        for i in range(3):                                                  # as high as the stones one sees
            top = F + .20 - (F - low) * i / 3
            k.hull((CLUB_STAIR + s * 1.75, -T - 1.25 * (i + .5), (top + low - .5) / 2), (.46, 1.25, top - low + .5))
        k.hull((s * (X + .1), -T / 2, F + .6), (.17, T - .3, 1.15))
    for x0, x1 in ((-X, CLUB_STAIR - 1.65), (CLUB_STAIR + 1.65, X)):
        k.hull(((x0 + x1) / 2, -T + .15, F + .6), (x1 - x0, .17, 1.15))
    for x in (-X + .1, -X + 4.0, g0 - .9, X - .1):
        k.hull((x, PORCH_Y, bz / 2), (.40, .40, bz))
    k.hull(((-X - .6 + g0 - .55) / 2, PORCH_Y, bz), (g0 + X + .05, .32, .38))
    for y0 in (-3.35, D + 1.1):
        k.prism([(y0, roof(y0)), (ry, rz), (ry, rz + .15), (y0, roof(y0) + .15)], -X - 1, X + 1, "golf_slate")
    for s in (-1, 1):
        q = gx + s * (gw + 1.15)
        k.prism([(q, gz - (gw + 1.15) * r2), (gx, gz), (gx, gz + .2), (q, gz - (gw + 1.15) * r2 + .2)], gy - 1.95, D - 1.2, "golf_slate", 'y')
    # up to the roofs the house is solid: nobody climbs in over its walls
    k.prism([(0, 3.9), (D, 3.9), (D, roof(D)), (ry, rz), (0, roof(0))], -X, X, "golf_slate")
    q = gw + .2
    k.prism([(gx - q, 3.7), (gx + q, 3.7), (gx + q, gz - q * r2), (gx, gz), (gx - q, gz - q * r2)], gy - .2, D - 1.6, "golf_slate", 'y')
    k.make("COL_Golf_Clubhouse", c)


PORCH_Y, PORCH_Z = -2.9, 3.12


# ---------------------------------------------------------------- broad trees
BOUGH = (4.6, 0, 3.72)                                                     # middle of the bare stretch that can be held


def crown(b, C, r, low, high):
    o = len(b.v)
    bunch(b, C, r, r * .80, low, high)
    shade(b, o, C, r * 1.12)


def broad_tree(c, name, seed, bough=True):
    """Leaning broadleaf tree. The bough reaches along +x and is bare from 1.6 to 5.7 m, where it can be held."""
    b = S(seed)
    r = b.r
    trunk = [(-.28, 0, -.35), (-.20, 0, .05), (-.10, .02, .55), (.10, .04, 1.4), (.42, .04, 2.4), (.62, .02, 3.1), (.66, 0, 3.9), (.50, -.05, 4.7)]
    b.tube(trunk, [.92, .72, .56, .50, .49, .46, .36, .27], "bark", 12, (False, True), .92)
    for i in range(5):                                                      # roots
        a = i * 1.257 + .5
        e = V((math.cos(a), math.sin(a), 0))
        b.tube([V((-.18, 0, .52)) + e * .34, V((-.2, 0, .20)) + e * .72, V((-.2, 0, -.02)) + e * 1.12, V((-.2, 0, -.22)) + e * 1.5], [.20, .19, .13, .06], "bark", 7, (False, False))
    limbs = [((.5, .1, 3.5), (1.5, 1.5, 4.9), (2.2, 2.6, 5.9)), ((.55, -.1, 3.7), (1.3, -1.5, 5.0), (1.9, -2.6, 5.8)), ((.45, 0, 4.2), (-1.0, .7, 5.3), (-2.2, 1.2, 6.0)), ((.5, 0, 4.4), (-.6, -1.2, 5.7), (-1.3, -2.1, 6.3)), ((.5, -.05, 4.6), (1.0, .1, 5.9), (1.6, .1, 7.0))]
    if bough:
        pts = [(.55, 0, 2.62), (1.05, 0, 3.12), (1.8, 0, 3.52), (2.8, .02, 3.74), (3.8, .02, 3.78), BOUGH, (5.4, 0, 3.62), (6.2, 0, 3.60), (6.9, .05, 3.72)]
        b.tube(pts, [.34, .27, .205, .165, .145, .130, .115, .085, .045], "bark", 10, (False, True))
        b.tube([(6.0, 0, 3.60), (6.4, .35, 3.78), (6.7, .6, 3.98)], [.06, .045, .02], "bark", 6, (False, False))
    for p in limbs:
        b.tube([p[0], V(p[0]).lerp(V(p[1]), .5) + UP * .08, p[1], p[2]], [.23, .19, .15, .07], "bark", 8, (False, False))
    low, high = 4.6, 9.4
    for x, y, z, s in ((2.5, 2.6, 6.0, 1.45), (2.3, -2.7, 5.9, 1.45), (-2.5, 1.3, 6.1, 1.5), (-1.5, -2.3, 6.4, 1.45), (.1, 2.8, 6.8, 1.4), (3.3, .1, 6.6, 1.45), (1.7, 1.2, 7.8, 1.5), (-.7, .2, 7.7, 1.55), (1.0, -1.5, 7.4, 1.4)):
        crown(b, (x + r.uniform(-.15, .15), y + r.uniform(-.15, .15), z), s, low, high)
    if bough:
        for x, y, z, s in ((7.0, .1, 3.85, .82), (6.7, .75, 4.15, .62)):
            o = len(b.v)
            bunch(b, (x, y, z), s, s * .72, 3.2, 4.9, rows=((5, 8, 60, .90, 1.14), (8, 36, 92, .88, 1.22), (8, 74, 132, .74, 1.10)), keep=lambda p: p.x > 5.95)
            shade(b, o, (x, y, z), s * 1.12)
    b.make(name, c)
    k = S()
    k.cyl((-.2, 0, -.3), (.1, 0, 1.4), .62, .50, "bark", 8)
    k.cyl((.1, 0, 1.4), (.62, 0, 3.2), .50, .46, "bark", 8)
    k.cyl((.62, 0, 3.2), (.5, 0, 4.7), .44, .28, "bark", 8)
    if bough:
        for p, q, u, w in zip(pts, pts[1:-1], (.32, .26, .205, .165, .145, .130, .115), (.27, .205, .165, .145, .130, .115, .085)):
            k.cyl(p, q, u, w, "bark", 8)
    k.make("COL_" + name, c)


# ---------------------------------------------------------------- small things
def flag(c):
    b = S(80)
    b.lathe([(0, .012, "golf_cup"), (.085, .012, "golf_cup")][::-1], 14)
    b.lathe([(.075, .013, "golf_white"), (.09, .016, "golf_white"), (.10, .010, "golf_white")][::-1], 14)
    b.tube([(0, 0, 0), (0, 0, .55)], .016, "golf_white", 7, (False, False))
    b.tube([(0, 0, .55), (0, 0, .85)], .0162, "golf_frame", 7, (False, False))
    b.tube([(0, 0, .85), (0, 0, 2.30)], .016, "golf_white", 7, (False, False))
    b.ball((0, 0, 2.32), .034, "golf_white", 8, 5)
    n = 7
    P = lambda t, h: V((.016 + .66 * t, .06 * math.sin(t * 5.2) * t ** .6, 2.24 - .24 + h * (.23 * (1 - t) + .02) - .05 * t))
    for i in range(n):
        a, d = i / n, (i + 1) / n
        for s in (-1, 1):
            q = [P(a, -1), P(d, -1), P(d, 1), P(a, 1)]
            f = lambda t: V((-.45 * math.cos(t * 5.2) * s, s, .12))
            b.quad([p + V((0, s * .004, 0)) for p in q], [f(a), f(d), f(d), f(a)], "golf_flag")
    b.make("Golf_Flag", c)


def small(c):
    # tee sign: thick board between two posts, with a painted hole
    b = S(81)
    for s in (-1, 1):
        b.rbox((s * .62, 0, .62), (.17, .17, 1.42), "cedar", .035)
        b.rbox((s * .62, 0, 1.355), (.21, .21, .06), "timber", .02)
    b.rbox((0, 0, .92), (1.12, .10, .72), "cedar", .035)
    b.rbox((0, -.055, .92), (.98, .03, .58), "golf_roof_dark", .012)
    b.relief([(-.18 + .23 * math.cos(t) * (1 + .12 * math.sin(2 * t)), .97 + .15 * math.sin(t)) for t in [2 * math.pi * i / 18 for i in range(18)]], -.066, -.080, "golf_green", .005)
    b.relief([(.24 + .12 * math.cos(t), .80 + .06 * math.sin(t)) for t in [2 * math.pi * i / 12 for i in range(12)]], -.066, -.080, "golf_sand", .005)
    b.stroke([(-.18, .93), (-.18, 1.13)], .016, -.078, -.092, "golf_white")
    b.relief([(-.172, 1.13), (-.172, 1.05), (-.07, 1.09)], -.078, -.092, "golf_flag", .003)
    b.stroke([(.16, 1.03), (.16, 1.14), (.32, 1.14), (.32, 1.03)], .024, -.066, -.080, "golf_white")
    b.make("Golf_TeeSign", c)
    # ball washer
    b = S(82)
    m = "golf_roof"
    b.lathe([(0, 0, "concrete"), (.22, 0, "concrete"), (.22, .06, "concrete"), (.19, .09, "concrete"), (0, .09, "concrete")][::-1][::-1], 14)
    b.tube([(0, 0, .08), (0, 0, .86)], .042, "golf_frame", 10, (False, False))
    b.soft((0, 0, 1.02), (.24, .20, .36), .055, m, None, 2)
    b.soft((0, 0, 1.215), (.27, .23, .06), .025, "golf_frame", None, 2)
    b.tube([(0, 0, 1.24), (0, 0, 1.36)], .016, "golf_bolt", 7, (False, False))
    b.ball((0, 0, 1.385), .042, "golf_flag", 9, 6)
    b.ring((.17, 0, .80), (0, 0, 1), .06, .010, "golf_bolt", 12, 5)
    b.tube([(.03, 0, .80), (.115, 0, .80)], .013, "golf_bolt", 6, (False, False))      # the arm that holds the towel ring
    b.soft((.19, 0, .62), (.05, .20, .36), .02, "golf_white", None, 1)
    b.make("Golf_BallWasher", c)
    # stand with two golf bags
    from osb_cart import club
    b = S(83)
    for s in (-1, 1):
        b.rbox((s * .72, .0, .46), (.11, .46, .10), "cedar", .025)
        b.rbox((s * .72, .14, .26), (.11, .11, .52), "cedar", .025)
        b.rbox((s * .72, -.17, .05), (.11, .60, .10), "cedar", .025)
    b.rbox((0, .16, .64), (1.6, .09, .13), "cedar", .025)
    b.rbox((0, -.14, .10), (1.5, .34, .05), "cedar", .016)
    for x, m in ((-.36, "golf_frame"), (.34, "golf_roof")):
        T = Matrix.Translation((x, -.12, .12)) @ Matrix.Rotation(-.17, 4, 'X')
        b.lathe([(0, 0, m), (.125, 0, m), (.138, .02, m), (.138, .08, "golf_white"), (.138, .10, m), (.132, .72, "golf_white"), (.134, .75, m), (.150, .78, m), (.150, .87, m), (.140, .885, m), (.115, .88, "golf_frame"), (0, .80, "golf_frame")], 14, T)
        b.soft(T @ V((0, -.135, .36)), (.17, .07, .34), .03, m, Matrix.Rotation(-.17, 3, 'X'), 1)
        for u, w, lx, ly, t, L in ((-.05, .03, -.16, .1, 2.8, .34), (.05, .05, .10, .1, .3, .42), (.0, -.05, .02, -.02, .7, .50), (.06, -.03, .2, 0, -.3, .30)):
            club(b, T @ V((u, w, .80)), (lx, ly, 1), t, L)
    b.make("Golf_BagStand", c)
    # bench of thick timber
    b = S(84)
    for s in (-1, 1):
        b.soft((s * .72, 0, .19), (.30, .46, .40), .05, "golf_block", None, 2)
        b.rbox((s * .72, .22, .60), (.12, .10, .66), "cedar", .025, 0, -.16)
    for i in range(2):
        b.rbox((0, -.12 + .24 * i, .43), (1.9, .225, .09), "cedar", .028)
    for i in range(2):
        b.rbox((0, .225 + .028 * i, .66 + .19 * i), (1.9, .06, .165), "cedar", .022, 0, -.16)
    b.make("Golf_Bench", c)
    k = S()
    k.hull((0, .02, .24), (1.9, .5, .48))
    k.hull((0, .26, .72), (1.9, .12, .5))
    k.make("COL_Golf_Bench", c)
    # bin
    b = S(85)
    for i in range(12):
        t = 2 * math.pi * i / 12
        b.rbox((.235 * math.cos(t), .235 * math.sin(t), .42), (.055, .112, .74), "cedar", .016, t)
    b.lathe([(.21, .05, "golf_frame"), (.21, .80, "golf_frame"), (0, .80, "golf_frame")], 12)
    b.lathe([(.275, .77, "golf_frame"), (.285, .79, "golf_frame"), (.285, .82, "golf_frame"), (.26, .845, "golf_frame"), (.15, .85, "golf_frame"), (.14, .83, "golf_cup"), (0, .82, "golf_cup")], 14)
    b.make("Golf_Bin", c)
    # sand rake, lying
    b = S(86)
    b.tube([(-.95, 0, .035), (.75, 0, .055)], .017, "cedar", 7)
    b.rbox((.78, 0, .05), (.055, .62, .045), "golf_roof", .014)
    for i in range(9):
        b.rod((.78, -.27 + .0675 * i, .045), (.79, -.27 + .0675 * i, -.03), .010, "golf_frame", 5, .003, False)
    b.make("Golf_SandRake", c)
    # low wall of worn stone, 2.4 m
    b = S(87)
    for j in range(2):
        for i in range(3 - j):
            boulder(b, (-.80 + .80 * i + .40 * j + b.r.uniform(-.03, .03), 0, .16 + .34 * j), (.88, .60, .46), None, b.r.uniform(-.05, .05), 3)
    boulder(b, (-.92, .02, .50), (.56, .56, .42), None, .1, 3)
    boulder(b, (.93, -.01, .50), (.56, .56, .42), None, -.1, 3)
    b.rbox((0, 0, .27), (2.1, .30, .42), "nature_rock", .05)                 # the filling, seen in the joints: no daylight through the wall
    b.make("Golf_StoneWall", c)
    # planter box
    b = S(88)
    planter_piece(b, 1.5, .70, .55)
    N.lift(b)
    for x in (-.45, .02, .46):
        N.bush(b, x, 0, .44, .40, None, 15, 3)
    b.make("Golf_Planter", c)
    # table with an umbrella and stools
    b = S(89)
    y, m = "golf_canvas", "golf_frame"
    b.lathe([(.30, 0, m), (.30, .035, m), (.06, .07, m), (.045, .10, m), (.045, .70, m)], 12)
    b.lathe([(0, .70, "cedar"), (.56, .70, "cedar"), (.60, .715, "cedar"), (.60, .755, "cedar"), (.58, .77, "cedar"), (0, .77, "cedar")], 18)
    b.tube([(0, 0, .75), (0, 0, 2.95)], .030, "timber_light", 8, (False, False))
    R, zt, zr, n = 1.55, 2.95, 2.42, 8
    pt = lambda i, k: V((R * k * math.cos(2 * math.pi * i / n + .39), R * k * math.sin(2 * math.pi * i / n + .39), zt - (zt - zr) * k ** 1.15))
    for i in range(n):
        for sd in (1, -1):
            o = UP * (0 if sd > 0 else -.03)
            for k0, k1 in ((0, .5), (.5, 1)):
                q = [pt(i, k0) + o, pt(i, k1) + o, pt(i + 1, k1) + o, pt(i + 1, k0) + o]
                f = lambda p: (V((p.x, p.y, 0)).normalized() * .42 + UP) * sd if p.xy.length > .01 else UP * sd
                b.quad(q[1:] if k0 == 0 else q, [f(p) for p in (q[1:] if k0 == 0 else q)], y) if k0 else b.quad(q[:3], [f(p) for p in q[:3]], y)
        p, q = pt(i, 1), pt(i + 1, 1)
        d = V(((p + q).x, (p + q).y, 0)).normalized()
        b.quad([p, q, q - UP * .13, p - UP * .13], d, y)
        b.quad([v - d * .012 for v in (p, q, q - UP * .13, p - UP * .13)], -d, y)
    b.ball((0, 0, 2.98), .05, "cedar", 8, 5)
    for i in range(3):
        a = i * 2.094 + .4
        x, w = 1.0 * math.cos(a), 1.0 * math.sin(a)
        T = Matrix.Translation((x, w, 0)) @ Matrix.Rotation(a, 4, 'Z')
        b.soft(T @ V((0, 0, .46)), (.44, .46, .07), .03, y, Matrix.Rotation(a, 3, 'Z'), 1)
        b.soft(T @ V((.20, 0, .72)), (.06, .44, .34), .025, y, Matrix.Rotation(a, 3, 'Z'), 1)
        for u in (-.17, .19):
            for v in (-.18, .18):
                b.tube([T @ V((u, v, 0)), T @ V((u, v, .45 if u < 0 else .68))], .018, m, 5, (False, False))
    b.make("Golf_UmbrellaTable", c)
    k = S()
    k.cyl((0, 0, 0), (0, 0, .77), .58, None, "cedar", 8)
    for i in range(3):                                                      # chairs, as solid as those of the café
        a = i * 2.094 + .4
        T = Matrix.Translation((math.cos(a), math.sin(a), 0)) @ Matrix.Rotation(a, 4, 'Z')
        k.hull(T @ V((0, 0, .25)), (.44, .46, .50), "cedar", a)
        k.hull(T @ V((.20, 0, .45)), (.08, .44, .88), "cedar", a)
    k.make("COL_Golf_UmbrellaTable", c)


def gate(c):
    """Timber gate over the path: two thick posts on concrete, a head beam 3.6 m up, and leaves that stand open. Drive along y."""
    b = S(95)
    G, H = 2.55, 3.60
    for s in (-1, 1):
        b.soft((s * G, 0, .28), (.80, .80, .64), .07, "golf_block", None, 2)
        b.rbox((s * G, 0, 2.10), (.40, .40, 3.3), "cedar", .045)
        for q in (-1, 1):
            plate(b, s * G, q * .215, H - .02, .54, .50, q)
        beam(b, (s * (G - .17), 0, H - 1.05), (s * (G - .98), 0, H - .20), .20, .22, "cedar", .035)
        d = V((s * .30, -1, 0)).normalized()                                # an open leaf
        o = V((s * (G + .02), -.24, 0))
        for h in (.38, .72, 1.06):
            beam(b, o + d * .05 + UP * h, o + d * 1.75 + UP * h, .08, .17, "cedar", .028)
        for t in (.12, 1.70):
            b.rbox(o + d * t + UP * .72, (.13, .13, 1.06), "cedar", .03, math.atan2(d.y, d.x))
        beam(b, o + d * .20 + UP * .42 + d.cross(UP) * .07, o + d * 1.62 + UP * 1.02 + d.cross(UP) * .07, .06, .13, "cedar", .02)
    b.rbox((0, 0, H), (2 * G + 1.3, .34, .42), "cedar", .05)
    b.rbox((0, 0, H + .30), (2 * G + 1.7, .62, .10), "golf_roof", .035)
    for q in (-1, 1):                                                       # board with crossed clubs, seen from both sides
        b.rbox((0, q * .20, H), (1.7, .06, .56), "golf_roof_dark", .025)
        P = lambda u, w, k=0: V((u, q * (.234 + k), H + w))
        for s in (-1, 1):
            b.tube([P(s * .26, .19), P(-s * .20, -.15)], .014, "golf_white", 5)
            b.tube([P(-s * .20, -.15), P(-s * .30, -.17), P(-s * .34, -.12)], [.022, .026, .014], "golf_white", 6)
        b.ball(P(0, -.17), .038, "golf_white", 8, 6)
    b.make("Golf_Gate", c)
    k = S()
    for s in (-1, 1):
        k.hull((s * G, 0, .28), (.80, .80, .64))
        k.hull((s * G, 0, 1.9), (.40, .40, 3.0))
        k.hull((s * (G + .28), -1.1, .72), (.55, 1.8, 1.06))
    k.hull((0, 0, H), (2 * G + 1.3, .34, .42))
    k.make("COL_Golf_Gate", c)


def cart(c):
    """Parked cart, 2 200 triangles: the outline and colours of the one that drives, without its small parts. Faces -y."""
    import osb_cart as O
    b = S(96)
    P, D, C = "cart_paint", "cart_dark", "cart_cream"
    side = [(-1.150, .33), (-1.190, .50), (-1.150, .735), (-1.060, .805), (-.680, .895), (-.600, .895), (-.500, .345), (.100, .345), (.115, .625), (.470, .665), (1.090, .665), (1.180, .60), (1.180, .42), (1.150, .33)]
    side += O.arch(O.REAR, .285, 7) + O.arch(O.FRONT, .285, 7)
    me = osb_street.bevelled(side, -.505, .505, .036, 2)
    for v in me.vertices:
        y, z = v.co.y, v.co.z
        v.co.x *= 1 - (.17 if y < 0 else .09) * max(0, min(1, (abs(y) - 1) / .2)) ** 1.5 - .045 * max(0, min(1, (z - .45) / .45))
    b.solid(me, P)
    bpy.data.meshes.remove(me)
    for y in (O.FRONT, O.REAR):
        b.rbox((0, y, .40), (.60, .56, .30), D, .03)
        b.tube([(-O.TRACK + .06, y, O.WHEEL_R), (O.TRACK - .06, y, O.WHEEL_R)], .035, D, 6, (False, False))      # axle
        for s in (-1, 1):
            T = Matrix.Translation((s * O.TRACK, y, O.WHEEL_R)) @ Matrix.Rotation(s * math.pi / 2, 4, 'Y')
            b.lathe([(0, -.07, "tyre"), (.10, -.08, "tyre"), (.20, -.088, "tyre"), (.232, -.05, "tyre"), (.232, .05, "tyre"), (.20, .088, "tyre"), (.140, .080, "hull_white"), (.10, .05, "hull_white"), (.045, .066, "hull_white"), (0, .07, "hull_white")], 16, T, 50)
            n = 7
            sec = [((.283, .50), (-.7, .7)), ((.300, .552), (0, 1)), ((.335, .535), (.9, .5)), ((.340, .44), (1, 0))]
            rings, nor = [], []
            for i in range(n + 1):
                t = .16 + (math.pi - .32) * i / n
                rings.append([(s * x, y + r * math.cos(t), O.WHEEL_R + r * math.sin(t)) for (r, x), q in sec])
                nor.append([V((s * q[1], q[0] * math.cos(t), q[0] * math.sin(t))) for _, q in sec])
            b.loft(rings, D, nor, False)
    for y in (-1.195, 1.195):
        b.soft((0, y, .395), (1.04, .105, .150), .045, D, None, 2)
    for s in (-1, 1):
        b.soft((s * .492, -.01, .305), (.085, 1.00, .085), .026, D, None, 1)
        b.soft((s * .292, -1.180, .605), (.230, .060, .130), .022, "golf_white", None, 1)
        b.soft((s * .352, 1.186, .545), (.170, .050, .110), .018, "golf_flag", None, 1)
        b.tube([(s * .485, .625, .655), (s * .482, .610, .95), (s * .450, .535, 1.585)], .027, D, 6, (False, False))
        b.tube([(s * .462, -.690, .865), (s * .450, -.590, 1.35), (s * .442, -.545, 1.585)], .027, D, 6, (False, False))
    b.soft((0, .300, .690), (.955, .475, .120), .046, C, None, 2)
    b.soft((0, .565, .945), (.950, .135, .385), .055, C, O.RX(-.13), 2)
    b.soft((.155, .855, .705), (.560, .440, .095), .038, C, None, 1)
    b.soft((0, -.560, .745), (.84, .070, .235), .030, D, O.RX(-.20), 1)
    b.soft((0, .02, 1.612), (1.11, 1.61, .088), .040, C, None, 3)
    b.ring((.24, -.42, .98), (0, .75, .66), .135, .019, D, 14, 5)
    b.tube([(.24, -.42, .98), (.24, -.57, .83)], .022, D, 6, (False, False))
    o, d = V((.24, -.42, .98)), V((0, -.66, .75)).normalized()             # three spokes, as in the cart that drives
    for t in (-math.pi / 2, .35, math.pi - .35):
        b.tube([o, o + V((math.cos(t), 0, 0)) * .132 + d * math.sin(t) * .132], .013, D, 5, (False, False))
    T = Matrix.Translation((-.27, .900, .660)) @ Matrix.Rotation(-.06, 4, 'X')
    b.lathe([(0, 0, D), (.140, 0, D), (.136, .355, D), (.156, .375, D), (.156, .455, D), (.12, .45, "tyre"), (0, .44, "tyre")], 12, T)
    for x, y, lx, ly, t, L in ((-.05, .02, -.16, .03, 2.8, .30), (.045, .05, .05, .10, .3, .34), (.0, -.05, .02, -.05, .6, .43)):
        p = T @ V((x, y, .41))
        q = p + V((lx, ly, 1)).normalized() * L
        b.tube([p, q], .010, "hub", 5, (False, False))
        b.soft(q + V((.03 * math.cos(t), .03 * math.sin(t), .008)), (.125, .040, .062), .016, "hub", Matrix.Rotation(t, 3, 'Z'), 1)
    b.make("Golf_CartParked", c)
    k = S()
    k.hull((0, 0, .45), (1.06, 2.44, .72))
    k.hull((0, .02, 1.6), (1.08, 1.58, .11))
    k.make("COL_Golf_CartParked", c)


def pieces(c):
    for f in (shelter, clubhouse, flag, small, gate, cart):
        f(c)
    broad_tree(c, "Golf_TreeBough", 71)
    broad_tree(c, "Golf_TreeBroad", 78, False)


# ---------------------------------------------------------------- where everything stands
def turned(x, y, z, deg, p, s=1.0):
    a = math.radians(deg)
    return x + s * (p[0] * math.cos(a) - p[1] * math.sin(a)), y + s * (p[0] * math.sin(a) + p[1] * math.cos(a)), z + s * p[2]


def layout():
    """(put, holds) for place.json and holds.json."""
    put, holds = [], []

    def stand(k, x, y, turn=0.0, s=1.0, z=None):
        put.append([k, round(x, 3), round(y, 3), round(at(x, y) if z is None else z, 3), round(turn % 360, 2), round(s, 3)])
        return put[-1]

    def hold(name, kind, p):
        holds.append({"name": "golf_" + name, "x": round(p[0], 3), "y": round(p[1], 3), "z": round(p[2], 3), "kind": kind})
    # shelter with carts
    x, y, z, a = beside(0, -2.45)
    turn = math.degrees(a) + 180
    sh = stand("Shelter", x, y, turn, 1, z - GAP)
    for u, w, t in ((-3.3, 3.6, 4), (-1.3, 3.7, -3), (1.5, 3.6, 2)):
        p = turned(*sh[1:4], turn, (u, w, .06))
        stand("CartParked", p[0], p[1], turn + t, 1, p[2])
    p = turned(*sh[1:4], turn, (4.0, .95, .06))
    stand("BagStand", p[0], p[1], turn + 90, 1, p[2])
    # stone bank, fence on it, beam, two boughs over the path
    p = beside(9.2, 2.62)
    hold("bank", "ledge", (p[0], p[1], p[2] - GAP + bank_top(9.2) + .30))
    q0, q1 = ((*beside(a, 3.05)[:2], at(*beside(a, 3.6)[:2])) for a in FENCE[:2])
    hold("fence", "bar", [(q0[i] + q1[i]) / 2 + (.86 if i == 2 else 0) for i in range(3)])
    for n, u in (("beam_a", -3.3), ("beam_b", 2.6)):
        hold(n, "bar", turned(*sh[1:4], turn, (u, 0, BEAM_Z)))
    for n, a, off, lean in (("bough_a", -7.3, .2, -17), ("bough_b", -12.0, .2, -20)):          # trees on the left of the path
        x, y, z, h = beside(a, off)
        turn, s = math.degrees(h) - 90 + lean, 1.0
        d = turned(0, 0, 0, turn, BOUGH, s)
        foot = (x - d[0], y - d[1])
        t = stand("TreeBough", *foot, turn, s, at(*foot) - .10)
        hold(n, "branch", turned(*t[1:4], turn, BOUGH, s))
    # clubhouse and its terrace
    cl = stand("Clubhouse", CLUB[0], CLUB[1], CLUB[2], 1, CLUB_Z - GAP)
    w = lambda u, v, h=.12: turned(*cl[1:4], CLUB[2], (u, v, h))
    for u, v, t in ((-9.2, -5.0, 20), (-5.9, -5.1, 75), (-2.6, -5.0, 10), (.7, -5.1, 50), (9.2, -4.6, 30)):
        p = w(u, v)
        stand("UmbrellaTable", p[0], p[1], CLUB[2] + t, 1, p[2])
    for u, v, t in ((-10.4, -6.3, 0), (2.8, -6.3, 0), (7.6, -6.3, 0), (-1.0, -2.4, 0), (6.2, -2.4, 0)):
        p = w(u, v)
        stand("Planter", p[0], p[1], CLUB[2] + t, 1, p[2])
    p = w(3.0, -4.9)
    for n, u in (("terrace_a", -8.6), ("terrace_b", -4.4)):
        hold(n, "bar", w(u, PORCH_Y, PORCH_Z))
    # gate
    x, y, z, a = on_line(near(-97.1, -1.55)[2])
    g = stand("Gate", x, y, math.degrees(a) + 90, 1, z - GAP)
    hold("gate", "bar", turned(*g[1:4], g[4], (0, 0, 3.60)))
    # play
    def by(x, y, side):
        return on_line(near(x, y)[2], side)[:2]                             # beside the path: left is the inner side of the loop
    for i, (x, y) in enumerate(FLAGS):
        stand("Flag", x, y, (200, 160, 185)[i])
    for x, y, t in ((*by(-161.0, 40.2, 3.1), 150), (-191.0, 67.4, 200), (-194.0, 20.6, 60)):
        stand("TeeSign", x, y, t)
    for x, y, t in ((*by(-159.4, 38.6, 2.9), 0), (-190.6, 65.8, 0)):
        stand("BallWasher", x, y, t)
    for x, y, t in ((*by(-158.6, 38.4, -3.1), 132), (-190.2, 48.4, 175), (-168.0, -9.0, 180), (-141.8, 26.0, 285), (-127.5, .4, 175)):
        stand("Bench", x, y, t)
    for x, y in (by(-157.0, 36.6, -2.9), (-126.0, .6), (-191.8, 26.4)):
        stand("Bin", x, y)
    for (x, y, a, b, t), k in zip(BUNKERS, (1.0, .9, 1.1, .8)):
        stand("SandRake", x + a * .3 * k, y - b * .2, math.degrees(t) + 60, 1, at(x + a * .3 * k, y - b * .2) + .03)
    for x, y, t, s in ((-139.0, 6.0, 80, 1.1), (-138.6, 8.4, 95, 1.0), (-193.8, 36.6, 78, 1), (-194.4, 39.0, 85, .95), (-104.5, 1.4, 5, 1)):
        stand("StoneWall", x, y, t, s, at(x, y) - .06)
    for x, y, t, s in ((-190.8, 51.0, 40, 1.05), (-168.4, 47.8, 200, .95), (-193.0, -3.4, 120, .95)):
        stand("TreeBroad", x, y, t, s, at(x, y) - .12)
    return put, holds


NAMES = ("Shelter", "Clubhouse", "Flag", "TeeSign", "BallWasher", "BagStand", "Bench", "Bin", "SandRake", "StoneWall", "Planter", "UmbrellaTable", "Gate", "CartParked", "TreeBough", "TreeBroad")


def build():
    """Golf.fbx. The land under it is that of osb_world with golf_land.patch."""
    import osb_world
    if [tuple(p) for p in osb_world.EDGE] != OUTLINE:
        raise RuntimeError("osb_world.py has no golf land yet: apply golf_land.patch first, or the whole course lies at wrong heights")
    c = collection("Golf")
    course(c)
    pieces(c)
    export(c, "Golf.fbx", False)
    n = 0
    for o in c.objects:
        k = sum(len(p.vertices) - 2 for p in o.data.polygons)
        n += 0 if o.name.startswith("COL_") else k
        print("[build] %-24s %6d tris %2d materials" % (o.name, k, len(o.data.materials)))
    print("[build] golf total %d tris without COL_" % n)
