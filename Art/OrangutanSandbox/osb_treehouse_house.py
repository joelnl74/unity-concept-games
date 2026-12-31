"""The home of the orangutan as one building of its own: the giant cedar, the house round its trunk with round window, honey
canvas and luggage lift, the small room above it, the terrace, the slim stair, and the lookout behind the rope bridge.

    blender -b --factory-startup --python build_batch.py -- treehouse_house

One file, TreehouseHouse.fbx, for the prefab of the same name. The builder and the small pieces come from
osb_treehouse.py.
Origin: middle of the trunk at the height of the deck. The front faces -Y (south); x goes to the right for somebody who looks at the
front. The prefab is turned when it is put down, so that the front looks at the end of the track, the low deck and the afternoon sun.
Names: COL_ is collision only, _LOD0 and _LOD1 are near and far. Everything of a plain colour shares one material, treehouse_colours.
"""
import math
import os

import numpy as np
from mathutils import Matrix
import osb_shops
from osb_core import PALETTE, ROOT, UP, B, V, collection, export, hexv, save_tex
from osb_treehouse import (BARK, DARK, GREENS, GROUND, IRON, LANTERN, SAIL, WOOD, _between, _dir, buttress, canvas, chair, crate, crown,
                           flower_box, frame, lantern, rail, table, tip, trunk_r)
from osb_treehouse import T as Timber

MODELS = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Art", "Models", "Treehouse")

# ---------------------------------------------------------------- one material for everything plain
PLAIN = ("treehouse_iron", "treehouse_bolt", "treehouse_dark", "treehouse_cut", "treehouse_ring", "treehouse_canvas", "treehouse_yellow", "treehouse_rope",
         "treehouse_shingle_a", "treehouse_shingle_b", "treehouse_shingle_c", "treehouse_stone", "treehouse_stone_b")
CHART = {**osb_shops.CHART, **{n: PALETTE[n][0] for n in PLAIN}, "treehouse_canvas": "FBA91E", "treehouse_shingle_a": "7E6A64", "treehouse_shingle_b": "685756", "treehouse_shingle_c": "93807A"}
COLS, ROWS, LOW, HIGH = 16, 5, .60, 1.12
COLOURS, ROOM, BULB = "treehouse_colours", "treehouse_room_warm", "treehouse_bulb"
PALETTE.update({COLOURS: ("FFFFFF", .75, 0, 0, "treehouse_colours", 1), ROOM: ("F0AC4A", .9, 0, .62), BULB: ("FFD27A", .3, 0, 1.3)})


def make_chart(cell=16, h=64):
    """One column per colour, from dark below to light above."""
    px = np.ones((ROWS * h, COLS * cell, 3), np.float32)
    k = LOW + (HIGH - LOW) * np.clip((np.arange(h) - 4) / (h - 9), 0, 1)
    for i, c in enumerate(CHART.values()):
        r, q = divmod(i, COLS)
        px[r * h:(r + 1) * h, q * cell:(q + 1) * cell] = hexv(c)[None, None, :] * k[:, None, None]
    save_tex(COLOURS, px)


class T(Timber):
    """The builder of the treehouse, with all plain colours in one material."""

    def make(self, name, coll, at=(0, 0, 0)):
        pick = {}
        for i, k in enumerate(self.m):
            n, _, t = self.mats[k].lstrip("@").partition(":")
            if self.mats[k][0] == "@" or n in PLAIN:
                pick[i] = (list(CHART).index(n), float(t or 1))
        slots = []
        self.m = [slots.index(m) if m in slots else slots.append(m) or len(slots) - 1 for m in (COLOURS if i in pick else self.mats[k] for i, k in enumerate(self.m))]
        self.mats = slots
        self.uv = {f: q for f, q in self.uv.items() if f not in pick}
        ob = super().make(name, coll, at)
        uv = ob.data.uv_layers[0].data
        for i, (c, t) in pick.items():
            p = ob.data.polygons[i]
            z = p.normal.z
            r, q = divmod(c, COLS)
            t = max(0, min(1, (t * (1.05 if z > .6 else .80 if z < -.6 else 1) - LOW) / (HIGH - LOW)))
            for j in p.loop_indices:
                uv[j].uv = ((q + .5) / COLS, (r + (4 + t * 55) / 64) / ROWS)
        return ob


# ---------------------------------------------------------------- measures
STAND = -1.90                                              # the low deck, where the stair begins
DECK = [(-5.0, 3.5), (-5.0, -4.5), (-.05, -4.5), (.60, -3.25), (2.60, -3.25), (3.05, -2.70), (3.05, -1.50), (3.70, -.80), (3.70, 3.5)]
HX0, HX1, HY0, HY1 = -3.10, 2.30, -2.40, 2.40              # the house; the trunk goes up through it
WALL, RIDGE, MID, OVER = 2.75, 4.90, -.40, .55
SLOPE = math.atan2(RIDGE - WALL, MID - HX0)
ROOF_Y = HY0 - .50, HY1 + .55
DOORS, ROUND, RR = (-2.85, -.45, .06, 2.24), (1.02, 1.66), .72
STAIR_X, STAIR_W, STAIR_Y = -1.62, .52, -7.25              # the slim stair from the low deck: middle, half its width, its foot
LOOK, LOOK_W = V((11.6, -1.7, .40)), 1.75                  # the lookout and half its width
GATE = V((3.70, .75, 0))                                   # where the bridge leaves
ROOTS = [(math.radians(a), .17 + .03 * (i % 3), 2.15) for i, a in enumerate((52, 88, 126, 166, 210, 252))]
UX0, UX1, UY0, UY1, UZ = 1.40, 3.45, .55, 2.75, 4.10      # the small room above, and its floor
BOUGHS = [math.radians(a) for a in (-62, -8, 52, 110, 168, 232)]


def bough_line(i, u):
    """Middle of a big bough u metres out."""
    return _dir(BOUGHS[i]) * u + UP * (6.0 + .52 * u)


def ends(y):
    """Left and right end of the deck at y."""
    xs = [ax + (bx - ax) * (y - ay) / (by - ay) for (ax, ay), (bx, by) in zip(DECK, DECK[1:] + DECK[:1]) if ay != by and min(ay, by) - 1e-6 <= y <= max(ay, by) + 1e-6]
    return min(xs), max(xs)


def reach_of(d):
    """How far the deck goes from the trunk in direction d."""
    best = 99
    for (ax, ay), (bx, by) in zip(DECK, DECK[1:] + DECK[:1]):
        c = (bx - ax) * d.y - (by - ay) * d.x
        if abs(c) < 1e-6:
            continue
        t, s = ((bx - ax) * ay - (by - ay) * ax) / c, (ay * d.x - ax * d.y) / c
        if t > 0 and -1e-6 <= s <= 1 + 1e-6:
            best = min(best, t)
    return best


# ---------------------------------------------------------------- the tree
def tree(b, n, l, far, k):
    zs = [GROUND - .6 + .26 * i for i in range(13)] + [GROUND + 3.2 + .7 * i for i in range(8)] + [5.0 + 2.0 * i for i in range(10)]
    slim = lambda z: _between((GROUND - 1, GROUND + 1.4, 6.8, 14, 24.0), (2.0, 1.45, .92, .60, .08), z)
    b.trunk(zs, slim, 3, 64, 16, .062, ROOTS)
    from osb_treehouse import bough
    for i, a in enumerate(BOUGHS):                                            # six big boughs, high enough to leave the house in the light
        d = _dir(a)
        R = 8.4 + .5 * (i % 2)
        keys = [bough_line(i, .5), bough_line(i, 2.5), bough_line(i, 4.8), d * (R * .80) + UP * 9.3, d * R + UP * 8.5]
        bough(b, l, keys, [.48, .36, .22, .12, .05], R * .86, .46, 6, .15, True, .32, 3, 12, 4, .22)
        bough(Timber(1), far, keys, [.4, .3, .2, .1, .05], R * .86, .46, 4, .15, False, .44, 2, 6, 2, .60)
        P = [bough_line(i, u) for u in (.6, 2.6, 5.0)]
        for p, q, r0, r1 in ((P[0], P[1], .48, .36), (P[1], P[2], .36, .21)):
            k.cyl(p, q, r0, r1, "bark", 8)
    reach = lambda z: _between((9, 11, 15, 20, 24), (7.4, 6.8, 4.8, 2.6, .9), z)
    crown(b, l, [9.4, 11.2], reach, slim, 19, (7, 7), None, 5, .30, .10, .12, .34, .34, -.2, n=6, web=.34)
    crown(b, l, [13.0, 14.8, 16.5, 18.2, 19.8, 21.3, 22.6], reach, slim, 12, (7, 5), None, 3, .30, .10, .12, .48, .34, -.2, n=5)
    crown(Timber(1), far, [9.4, 11.2, 13.0, 15.0, 17.0, 19.0, 21.0, 22.6], reach, slim, 19, (7, 5), None, 2, .30, .10, .12, .60, .34, -.2, pairs=2, n=4, web=.62)
    for g in (l, far):
        tip(g, (0, 0, 23.6), 1.5)
        for z, r in ((11.4, 2.2), (14.6, 1.6), (18, 1.0)):
            g.blob((0, 0, z), (r, r, 1.7))
    # a sawn limb beside the boards, a hand to hold on to
    d = _dir(math.radians(22))
    limb = [d * .9 - UP * 2.50, d * 2.4 - UP * 2.16, d * 4.5 - UP * 1.66]
    b.limb(limb, [.50, .38, .33], 14, True)
    # collision: the trunk is one smooth skin without floors inside
    rows = [[_dir(2 * math.pi * j / 14) * trunk_r(z) + UP * z for j in range(14)] for z in (GROUND - 1, GROUND + 1.4, 1, 6.8, 13)]
    k.add([p for r in rows for p in r], [[i * 14 + j, i * 14 + (j + 1) % 14, (i + 1) * 14 + (j + 1) % 14, (i + 1) * 14 + j] for i in range(4) for j in range(14)]
          + [list(range(14))[::-1], [56 + j for j in range(14)]], "bark")
    for a, _, _ in ROOTS:
        q = _dir(a)
        k.cyl(q * 1.2 + UP * (GROUND + .9), q * 3.3 + UP * (GROUND - .5), .5, .18, "bark", 8)
    k.cyl(d * 1.25 - UP * 2.42, limb[1], .42, .36, "bark", 8)
    k.cyl(limb[1], limb[2], .36, .32, "bark", 8)


# ---------------------------------------------------------------- the deck
def deck(b, n, k):
    y, w = -4.5, .305
    while y < 3.49:                                                           # planks from side to side
        y1 = min(y + w, 3.5)
        (a0, c0), (a1, c1) = ends(min(y + .001, 3.49)), ends(y1 - .001)
        cuts = [0, b.r.uniform(.15, .45), b.r.uniform(.55, .85), 1]
        for s, t in zip(cuts, cuts[1:]):
            p = [V((a0 + (c0 - a0) * s, y, 0)), V((a0 + (c0 - a0) * t, y, 0)), V((a1 + (c1 - a1) * t, y1, 0)), V((a1 + (c1 - a1) * s, y1, 0))]
            mid, e = sum(p, V((0, 0, 0))) / 4, .012
            i = [p[0] + V((e, e, 0)), p[1] + V((-e, e, 0)), p[2] + V((-e, -e, 0)), p[3] + V((e, -e, 0))]
            uv = b.place_uv(WOOD, V((1, 0, 0)), V((0, 1, 0)), mid, 2 * max(abs(q.x - mid.x) for q in p) + .04, y1 - y)
            if not all(HX0 + .1 < q.x < HX1 - .1 and HY0 + .1 < q.y < HY1 - .1 for q in p):
                b.quad(i, UP, WOOD, uv)                                       # not under the house
            b.quad([q - UP * .10 for q in i], -UP, WOOD, uv)
        y = y1
    b.quad([V((*q, -.02)) for q in DECK], UP, DARK)                           # the gaps between the planks
    b.quad([V((*q, -.085)) for q in DECK][::-1], -UP, DARK)
    for p, q in zip(DECK, DECK[1:] + DECK[:1]):                               # the rim: a thick beam with a nosing board on top
        p, q = V((*p, 0)), V((*q, 0))
        u, L = (q - p).normalized(), (q - p).length
        out = V((u.y, -u.x, 0))
        b.beam(p - UP * .21 - out * .06 - u * .03, q - UP * .21 - out * .06 + u * .03, .17, .36, WOOD, .03)
        b.beam(p - UP * .028 - out * .06 - u * .035, q - UP * .028 - out * .06 + u * .035, .34, .095, WOOD, .03)
        m = max(2, round(L / 1.2))
        for j in range(m):
            n.bolt(p + u * (.24 + (L - .48) * j / (m - 1)) - UP * .22 + out * .027, out, .050)
    # joists all round. The big bolted braces start low, so whoever walks round the trunk passes behind them; the side of the boards stays open to the light
    for a, r, z in ((-90, 0, 0), (-66, 0, 0), (-42, 0, 0), (-16, 0, 0), (14, 3.55, -4.0), (44, 4.6, -4.0), (74, 3.5, -4.0), (104, 3.5, -4.0), (134, 4.7, -4.0), (160, 4.8, -4.0), (184, 4.8, -4.0), (208, 5.0, -4.0), (236, 4.6, -3.0)):
        d = _dir(math.radians(a))
        b.beam(d * 1.0 - UP * .27, d * (reach_of(d) - .12) - UP * .27, .19, .28, WOOD, .025)
        if r:
            A, E, s = d * (trunk_r(z) - .10) + UP * z, d * r - UP * .42, V((-d.y, d.x, 0))
            b.beam(A, E, .27, .34, WOOD, .045)
            for t in (.16, .88):
                for sg in (-1, 1):
                    n.bolt(A.lerp(E, t) + s * sg * .137, s * sg, .07)
            k.cyl(A, E, .16, None, "deck", 6)
    # railings, open at the stair, the bridge and the rim under the round window
    e = .10
    X0, Y0, X1, Y1 = -5.0 + e, -4.5 + e, 3.70 - e, 3.5 - e
    d, s = bridge_way()
    for p, q, posts in (((X0, Y1), (X0, Y0), (True, True)), ((X0, Y0), (STAIR_X - STAIR_W - .16, Y0), (False, True)), ((STAIR_X + STAIR_W + .16, Y0), (-.10, Y0), (True, True)), ((-.10, Y0), (.46, -3.32), (False, True)),
                        ((3.05 - e, -2.60), (3.05 - e, -1.50), (True, False)), ((3.05 - e, -1.50), (X1, -.80), (True, True)), ((X1, -.80), (X1, GATE.y - .68), (False, True)), ((X1, GATE.y + .68), (X1, Y1), (True, True)), ((X1, Y1), (X0, Y1), (False, False))):
        rail(b, n, k, p, q, posts)
    for q in ([(-5.0, -4.5), (-.05, -4.5), (.60, -3.25), (-5.0, -3.25)], [(-5.0, -3.25), (2.60, -3.25), (3.05, -2.70), (3.05, -1.50), (-5.0, -1.50)], [(-5.0, -1.5), (3.05, -1.5), (3.70, -.80), (3.70, 3.5), (-5.0, 3.5)]):
        k.prism(q, -.39, 0, "deck", 'z')


def stair(b, n, k, foot, top, half, sides=(-1, 1)):
    """Slim stair with open boards and a railing of its own; for the feet it is a smooth ramp."""
    foot, top = V(foot), V(top)
    flat = V((top.x - foot.x, top.y - foot.y, 0))
    run, rz = flat.length, math.atan2(flat.y, flat.x)
    u, d = flat / run, (top - foot).normalized()
    side = V((-u.y, u.x, 0))
    m = max(3, round((top.z - foot.z) / .24))
    for i in range(m):
        q = foot.lerp(top, (i + .62) / m)
        b.rbox((q.x, q.y, foot.z + (top.z - foot.z) * (i + 1) / m - .06 - .02 * (i == m - 1)), (run / m + .07, 2 * half, .11), WOOD, .028, rz)
    for s in (-1, 1):
        o = side * s * (half + .05)
        b.beam(foot + o - UP * .10 - d * .05, top + o - UP * .14, .13, .32, WOOD, .03)
        for t in (.12, .5, .88):
            n.bolt(foot.lerp(top, t) + o + side * s * .068 - UP * .12, side * s, .042)
        if s not in sides:
            continue
        for t in (.04, .5, .965):
            c = foot.lerp(top, t) + o
            b.rbox((c.x, c.y, c.z + .42), (.14, .14, 1.16), WOOD, .025, rz)
        b.beam(foot + o + UP * .99, foot.lerp(top, .985) + o + UP * .99, .20, .10, WOOD, .03)
        for h in (.34, .64):
            n.tube([foot.lerp(top, .04) + o + UP * h, foot.lerp(top, .965) + o + UP * h], .025, IRON, 6, (False, False))
        k.add([foot + o + side * w + UP * z + (top - foot) * t for t in (0, 1) for w, z in ((-.05, -.2), (.05, -.2), (.05, 1.02), (-.05, 1.02))],
              [[3, 2, 1, 0], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], "deck")
    a, e = foot - u * .10 - UP * .10, top + u * .04
    k.add([p + side * w * half + UP * z for z in (-.3, 0) for p, w in ((a, -1), (a, 1), (e, 1), (e, -1))], [[3, 2, 1, 0], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], "deck")


# ---------------------------------------------------------------- the house
def lamp(n, x, y, z, top, r=.24):
    """Yellow enamel lamp that is always on."""
    n.tube([(x, y, top), (x, y, z + .20)], .014, IRON, 5, (False, False))
    xf, m = Matrix.Translation((x, y, z)), "treehouse_yellow"
    n.lathe([(r, 0, m), (r * .74, .11, m), (r * .30, .19, m), (.03, .24, m)], 12, xf, 80)
    n.lathe([(0, .02, BULB), (r, 0, BULB)], 12, xf)
    n.ball((x, y, z - .01), r * .42, BULB, 8, 5)


def room(n):
    """What can be seen through the panes: warm walls, the trunk in the middle, lamps, books, a table."""
    x0, x1, y0, y1, h, q = HX0 + .10, HX1 - .10, HY0 + .10, 1.55, WALL - .05, n.quad
    xt, yt = -1.30, -1.34                                                     # the trunk is behind a wall of planks
    q([(x0, y1, 0), (xt, y1, 0), (xt, y1, h), (x0, y1, h)], (0, -1, 0), ROOM)
    q([(xt, yt, 0), (x1, yt, 0), (x1, yt, h), (xt, yt, h)], (0, -1, 0), ROOM)
    q([(xt, y1, 0), (xt, yt, 0), (xt, yt, h), (xt, y1, h)], (-1, 0, 0), ROOM)
    q([(x0, y0, 0), (x0, y1, 0), (x0, y1, h), (x0, y0, h)], (1, 0, 0), ROOM)
    q([(x1, yt, 0), (x1, y0, 0), (x1, y0, h), (x1, yt, h)], (-1, 0, 0), ROOM)
    for x in (-1.0, .1, 1.9):
        n.rbox((x, yt - .03, h / 2), (.10, .08, h), WOOD, .012)                # in front of the wall, towards the window
    n.rbox((1.0, yt - .13, 1.02), (1.7, .26, .06), "@oak_dark", .01)          # a shelf with pots under the lamps
    for i, (x, m, z) in enumerate(((.42, "@teal", .20), (.74, "@cream", .13), (1.05, "@tomato", .24), (1.62, "@navy_light", .17))):
        n.lathe([(.07, 1.05, m), (.10, 1.05 + z * .5, m), (.06, 1.05 + z, m), (0, 1.05 + z, m)], 10, Matrix.Translation((x, yt - .14, 0)), 60)
    q([(x0, y0, .012), (x1, y0, .012), (x1, y1, .012), (x0, y1, .012)], UP, WOOD)
    q([(x0, y0, h), (x1, y0, h), (x1, y1, h), (x0, y1, h)][::-1], -UP, ROOM)
    for z in (.95, 1.40, 1.85):                                               # books on the back wall, left of the trunk
        n.rbox((-2.0, y1 - .16, z), (1.9, .28, .05), "@oak_dark", .01)
        x = -2.85
        while x < -1.15:
            w, t = n.r.uniform(.07, .13), n.r.uniform(.20, .32)
            if n.r.random() < .75:
                n.slab((x, y1 - .17, z + .025 + t / 2), (w * .92, .18, t), n.r.choice(("@teal", "@cream", "@tomato", "@sun", "@leaf", "@navy_light", "@paper")), "FLRT")
            x += w
    for x, y, z in ((.62, -1.95, 1.98), (1.12, -1.72, 1.62), (1.62, -1.90, 1.92), (-1.05, -1.75, 1.95), (-1.85, -1.35, 1.75), (-2.45, -.5, 1.95)):
        lamp(n, x, y, z, h)
    n.lathe([(0, .70, "@oak"), (.52, .70, "@oak"), (.52, .76, "@oak"), (0, .76, "@oak")], 14, Matrix.Translation((-2.05, -.6, 0)))
    n.tube([(-2.05, -.6, 0), (-2.05, -.6, .7)], .06, "@oak_dark", 7)


def house(b, n, g, k):
    rows = [0, *[.24 * i for i in range(1, 12)], WALL]
    cx, cz = ROUND
    b.wall((0, HY0, 0), (1, 0, 0), (0, -1, 0), HX0, HX1, 0, WALL, WOOD, rows, 1.9, ((cx - RR, cx + RR, cz - RR, cz + RR), DOORS), "ff", DARK)
    b.wall((HX0, 0, 0), (0, -1, 0), (-1, 0, 0), -HY1, -HY0, 0, WALL, WOOD, rows, 2.0, (), "ff", DARK)
    b.wall((HX1, 0, 0), (0, 1, 0), (1, 0, 0), HY0, HY1, 0, WALL, WOOD, rows, 2.0, (), "ff", DARK)
    b.wall((0, HY1, 0), (-1, 0, 0), (0, 1, 0), -HX1, -HX0, 0, WALL, WOOD, rows, 2.0, (), "ff", DARK)
    half = MID - HX0
    for y, N in ((HY0, V((0, -1, 0))), (HY1, V((0, 1, 0)))):                  # gables: planks cut to the slope
        for i in range(10):
            z0, z1, e = WALL + i * .24, min(WALL + (i + 1) * .24, RIDGE), .012
            if z1 - z0 < .03:
                break
            w0, w1 = half * (RIDGE - z0 - e) / (RIDGE - WALL), half * (RIDGE - z1 + e) / (RIDGE - WALL)
            b.quad([V((MID - w0, y, z0 + e)), V((MID + w0, y, z0 + e)), V((MID + w1, y, z1 - e)), V((MID - w1, y, z1 - e))], N, WOOD,
                   b.place_uv(WOOD, V((1, 0, 0)), UP, V((MID, y, (z0 + z1) / 2)), 2 * w0, z1 - z0))
        b.quad([V((HX0, y - N.y * .02, WALL)), V((HX1, y - N.y * .02, WALL)), V((MID, y - N.y * .02, RIDGE))], N, DARK)
    room(n)
    # the round window: a thick dark ring with a cross
    ri, ro = RR - .06, RR + .16
    for i in range(24):                                                       # what the ring leaves open of the square hole
        a0, a1 = i * math.pi / 12, (i + 1) * math.pi / 12
        c = [RR * 1.03 / max(abs(math.cos(a)), abs(math.sin(a))) for a in (a0, a1)]
        b.quad([(cx + ri * math.cos(a0), HY0 - .004, cz + ri * math.sin(a0)), (cx + c[0] * math.cos(a0), HY0 - .004, cz + c[0] * math.sin(a0)),
                (cx + c[1] * math.cos(a1), HY0 - .004, cz + c[1] * math.sin(a1)), (cx + ri * math.cos(a1), HY0 - .004, cz + ri * math.sin(a1))], (0, -1, 0), WOOD)
    b.lathe([(ro, -.02, IRON), (ro, .09, IRON), (ro - .04, .13, IRON), (ri + .04, .13, IRON), (ri, .09, IRON), (ri, -.10, IRON)], 32,
            Matrix.Translation((cx, HY0, cz)) @ Matrix.Rotation(math.pi / 2, 4, 'X'), 50)
    for w, h in ((.10, 2 * RR), (2 * RR, .10)):
        b.rbox((cx, HY0 - .035, cz), (w, .10, h - .08), IRON, .02)
    for i in range(8):
        a = i * math.pi / 4 + .39
        n.bolt((cx + (ri + ro) / 2 * math.cos(a), HY0 - .13, cz + (ri + ro) / 2 * math.sin(a)), (0, -1, 0), .026)
    g.quad([(cx + ri * 1.02 * math.cos(i * math.pi / 12), HY0 + .015, cz + ri * 1.02 * math.sin(i * math.pi / 12)) for i in range(24)], (0, -1, 0), "glass")
    # glass doors: dark frame, three leaves
    u0, u1, w0, w1 = DOORS
    frame(b, (0, HY0, 0), "S", u0, u1, w0 + .02, w1, (0, 0), .12, False)
    for i in range(3):
        a, c = u0 + (u1 - u0) * i / 3, u0 + (u1 - u0) * (i + 1) / 3
        for u in (a + .05, c - .05):
            b.rbox((u, HY0 + .05, (w0 + w1) / 2), (.09, .06, w1 - w0), IRON, .01)
        for w, t in ((w0 + .12, .12), (w1 - .08, .09), (1.10, .05)):
            b.rbox(((a + c) / 2, HY0 + .05, w), (c - a, .06, t), IRON, .01)
    g.quad([(u0, HY0 + .06, w0), (u1, HY0 + .06, w0), (u1, HY0 + .06, w1), (u0, HY0 + .06, w1)], (0, -1, 0), "glass")
    # windows with lit panes to the sides, the back and in the gable
    for O, side, a, c, w0, w1 in (((HX1, 0, 0), "E", -1.75, -.55, .95, 2.05), ((HX1, 0, 0), "E", .15, 1.05, .95, 2.05), ((HX0, 0, 0), "W", -2.1, -1.35, 1.95, 2.45), ((0, HY1, 0), "N", .4, 1.9, .95, 2.05), ((0, HY0, 0), "S", MID - .36, MID + .36, 3.05, 3.78)):
        frame(b, O, side, a, c, w0, w1, (1, 1), .10, False)
        U, N = {"S": ((1, 0, 0), (0, -1, 0)), "W": ((0, -1, 0), (-1, 0, 0)), "E": ((0, 1, 0), (1, 0, 0)), "N": ((-1, 0, 0), (0, 1, 0))}[side]
        p = lambda u, w: V(O) + V(U) * u + UP * w + V(N) * .012
        b.quad([p(a, w0), p(c, w0), p(c, w1), p(a, w1)], N, ROOM)
    # posts and plates
    for x, y in ((HX0, HY0), (HX1, HY0), (HX1, HY1), (HX0, HY1)):
        b.rbox((x, y, WALL / 2), (.26, .26, WALL), WOOD, .035)
    b.rbox((-.16, HY0 - .03, WALL / 2), (.22, .20, WALL), WOOD, .03)
    for y in (HY0 - .03, HY1 + .03):
        b.beam((HX0 - .14, y, WALL), (HX1 + .14, y, WALL), .24, .26, WOOD, .03)
    for x in (HX0 - .03, HX1 + .03):
        b.beam((x, HY0, .10), (x, HY1, .10), .12, .20, WOOD, .025)
    k.box(((HX0 + HX1) / 2, (HY0 + HY1) / 2, WALL / 2), (HX1 - HX0, HY1 - HY0, WALL), "deck", 0, .01)
    k.prism([(HX0, WALL - .02), (HX1, WALL - .02), (MID, RIDGE)], HY0, HY1, "deck", 'y')


def gable_roof(b, n, k, far, x0, x1, y0, y1, wall, ridge, over, rows, clear=None):
    """Shingled roof with its ridge from front to back and thick boards at the gables."""
    mid = (x0 + x1) / 2
    slope = math.atan2(ridge - wall, mid - x0)
    c, s = math.cos(slope), math.sin(slope)
    L = (mid - x0 + over) / c
    top = V((mid, 0, ridge + .16))
    gone = clear or (lambda p: False)
    tones = ("treehouse_shingle_a", "treehouse_shingle_a", "treehouse_shingle_b", "treehouse_shingle_c")
    for sg in (-1, 1):
        d, N = V((sg * c, 0, -s)), V((sg * s, 0, c))
        b.rbox(top + d * L / 2 + V((0, (y0 + y1) / 2, 0)), (L, y1 - y0, .10), WOOD, .02, 0, 0, sg * slope)
        m = max(3, round((y1 - y0) / .8))
        for i in range(m + 1):                                                # rafters; the outer two are the thick boards of the gable
            edge = i in (0, m)
            w, h = (.18, .32) if edge else (.13, .18)
            base = top - N * (.05 + h / 2) + V((0, y0 + .10 + (y1 - y0 - .20) * i / m, 0))
            a, e = base + d * (.02 if edge else L * .66), base + d * (L - (0 if edge else .06))
            b.beam(a, e, w, h, WOOD, .04 if edge else .025)
            if edge:
                o = V((0, -1 if i == 0 else 1, 0))
                for t in (.40, L * .5, L - .3):
                    n.bolt(base + d * t + o * w / 2, o, .045)
        p = lambda t, yy, h: top + d * t + N * h + V((0, yy, 0))
        far.quad([p(-.02, y0 - .05, .12), p(-.02, y1 + .05, .12), p(L + .06, y1 + .05, .12), p(L + .06, y0 - .05, .12)], N, "treehouse_shingle_a")
        far.quad([p(L + .06, y0 - .05, .12), p(L + .06, y1 + .05, .12), p(L + .06, y1 + .05, .04), p(L + .06, y0 - .05, .04)], d, "treehouse_shingle_b")
        step = (L + .05) / rows
        for i in range(rows):
            y = y0 - .05 - (b.r.uniform(0, .22) if i % 2 else 0)
            while y < y1 + .05:
                w = b.r.uniform(.34, .56)
                a, e = max(y, y0 - .05) + .008, min(y + w, y1 + .05) - .008
                y += w
                t0, t1 = i * step - .02, (i + 1) * step + .07 + b.r.uniform(-.02, .02)
                h1, bev = .118 + b.r.uniform(-.008, .012), .022
                if e - a < .08 or gone(p(t0, a, 0)) and gone(p(t1, e, 0)):
                    continue
                t = b.r.choice(tones)
                n.quad([p(t0, a, .058), p(t0, e, .058), p(t1 - bev, e, h1), p(t1 - bev, a, h1)], N, t)
                n.quad([p(t1 - bev, a, h1), p(t1 - bev, e, h1), p(t1, e, h1 - bev), p(t1, a, h1 - bev)], [N, N, N + d, N + d], t)
                n.quad([p(t1, a, h1 - bev), p(t1, e, h1 - bev), p(t1, e, .05), p(t1, a, .05)], d, t)
                for yy, o in ((a, -1), (e, 1)):
                    n.quad([p(t0, yy, .04), p(t1, yy, .04), p(t1, yy, h1 - bev), p(t0, yy, .058)], V((0, o, 0)), t)
        P = [(mid, ridge + .28), (mid + sg * c * (L + .05), ridge + .28 - s * (L + .05)), (mid + sg * c * (L + .05), ridge + .02 - s * (L + .05)), (mid, ridge + .02)]
        k.prism(P if sg > 0 else P[::-1], y0 - .03, y1 + .03, "deck", 'y')
    y = y0 - .06
    while y < y1:                                                             # ridge caps
        e = min(y + .46, y1 + .06)
        for sg in (-1, 1):
            d, N = V((sg * c, 0, -s)), V((sg * s, 0, c))
            r = top + UP * .19
            q = [r + V((0, y, 0)), r + V((0, e, 0)), top + d * .26 + N * .15 + V((0, e, 0)), top + d * .26 + N * .15 + V((0, y, 0))]
            if not (gone(q[0] - UP * .2) and gone(q[1] - UP * .2)):
                n.quad(q, [N + UP, N + UP, N, N], "treehouse_shingle_b")
                n.quad([q[3], q[2], q[2] - N * .06, q[3] - N * .06], d, "treehouse_shingle_b")
                n.quad([q[0], q[3], q[3] - N * .08, q[0] - UP * .14], (0, -1, 0), "treehouse_shingle_b")
        y += .44
    b.beam((mid, y0 - .08, ridge - .10), (mid, y0 + .7, ridge - .10), .20, .28, WOOD, .035)


def chimney(b, k):
    x, y = -1.75, -.70
    z = RIDGE - math.tan(SLOPE) * abs(x - MID)
    b.rbox((x, y, z + .80), (.50, .50, 2.0), IRON, .05)
    for h, w, t in ((1.38, .60, .12), (1.80, .40, .22), (1.96, .66, .13)):
        b.rbox((x, y, z + h), (w, w, t), IRON, .035)
    k.box((x, y, z + .95), (.56, .56, 2.1), "deck", 0, .01)


def upper_room(b, n, l, k, far):
    """The small room beside the trunk above the roof, with dark windows and a balcony of its own."""
    x0, x1, y0, y1, z, h = UX0, UX1, UY0, UY1, UZ, 1.85
    f0, fx0, fx1 = y0 - 1.15, x0 - .15, x1 + .30                               # floor: in front of the room it is a balcony
    xm = (fx0 + fx1) / 2
    for i in range(12):
        y = f0 + (y1 + .1 - f0) * (i + .5) / 12
        b.rbox((xm, y, z - .05), (fx1 - fx0, (y1 + .1 - f0) / 12 - .012, .09), WOOD, .014)
    for p, q in (((fx0, f0), (fx1, f0)), ((fx1, f0), (fx1, y1 + .1)), ((fx1, y1 + .1), (fx0, y1 + .1)), ((fx0, y1 + .1), (fx0, f0))):
        p, q = V((*p, z)), V((*q, z))
        u = (q - p).normalized()
        o = V((u.y, -u.x, 0))
        b.beam(p - UP * .19 - u * .03, q - UP * .19 + u * .03, .15, .30, WOOD, .03)
        b.beam(p - UP * .02 - u * .04, q - UP * .02 + u * .04, .26, .08, WOOD, .025)
        for t in (.15, .85):
            n.bolt(p.lerp(q, t) - UP * .20 + o * .08, o, .045)
    for y in (f0 + .35, y1 - .3):                                             # struts back to the trunk
        A, E = V((.35 if y < 0 else .60, .25 if y < 0 else .75, z - 1.45)), V((fx1 - .35, y, z - .34))
        b.beam(A, E, .20, .26, WOOD, .035)
    rows = [z + .235 * i for i in range(8)] + [z + h]
    b.wall((0, y0, 0), (1, 0, 0), (0, -1, 0), x0, x1, z, z + h, WOOD, rows, 1.6, (), "ff", DARK)
    b.wall((x0, 0, 0), (0, -1, 0), (-1, 0, 0), -y1, -y0, z, z + h, WOOD, rows, 1.6, (), "ff", DARK)
    b.wall((x1, 0, 0), (0, 1, 0), (1, 0, 0), y0, y1, z, z + h, WOOD, rows, 1.6, (), "ff", DARK)
    b.wall((0, y1, 0), (-1, 0, 0), (0, 1, 0), -x1, -x0, z, z + h, WOOD, rows, 1.6, (), "ff", DARK)
    for x in (x0, x1):
        for y in (y0, y1):
            b.rbox((x, y, z + h / 2), (.18, .18, h), WOOD, .03)
    for side, O, U, N, a, c in (("S", (0, y0, 0), (1, 0, 0), (0, -1, 0), x0 + .22, x0 + .92), ("S", (0, y0, 0), (1, 0, 0), (0, -1, 0), x0 + 1.14, x0 + 1.84), ("E", (x1, 0, 0), (0, 1, 0), (1, 0, 0), y0 + .5, y0 + 1.6), ("W", (x0, 0, 0), (0, -1, 0), (-1, 0, 0), -y1 + .35, -y1 + .95)):
        w0, w1 = z + (.12 if side == "S" else .70), z + 1.52
        frame(b, O, side, a, c, w0, w1, (0, 1) if side == "S" else (1, 1), .09, False)
        p = lambda u, w: V(O) + V(U) * u + UP * w + V(N) * .012
        b.quad([p(a, w0), p(c, w0), p(c, w1), p(a, w1)], N, ROOM)
    # a low roof that falls to the outside
    r0, r1 = V((x0 - .30, 0, z + h + .62)), V((x1 + .50, 0, z + h + .16))
    ya, ye, d = y0 - .55, y1 + .30, (r1 - r0).normalized()
    N = V((-d.z, 0, d.x))
    tilt = math.atan2(-d.z, d.x)
    c = (r0 + r1) / 2 + V((0, (ya + ye) / 2, 0))
    b.rbox(c, ((r1 - r0).length, ye - ya, .20), WOOD, .04, 0, 0, tilt)
    b.rbox(c + N * .13, ((r1 - r0).length + .10, ye - ya + .10, .09), "treehouse_shingle_b", .025, 0, 0, tilt)
    b.prism([(x0, z + h), (x1, z + h), (x1, z + h + .16), (x0, z + h + .50)], y0 + .01, y1 - .01, WOOD, 'y')
    # its railing
    t = T(41), T(42), B(43)
    rail(*t, (fx0 + .08, f0 + .08), (fx1 - .08, f0 + .08), (True, True), .92, 1.1)
    rail(*t, (fx1 - .08, f0 + .08), (fx1 - .08, y0 - .1), (False, True), .92, 1.1)
    for o in t:
        o.v = [p + UP * z for p in o.v]
    b.join(t[0])
    n.join(t[1])
    collide(k, t[2])
    flower_box(n, l, (xm + .3, f0 - .20, z + .12), (1, 0, 0), (0, -1, 0), 1.15, 5, 6)
    k.box((xm, (f0 + y1 + .1) / 2, z - .17), (fx1 - fx0, y1 + .1 - f0, .34), "deck", 0, .01)
    k.box(((x0 + x1) / 2, (y0 + y1) / 2, z + h / 2), (x1 - x0, y1 - y0, h), "deck", 0, .01)
    k.box(c + N * .04, ((r1 - r0).length + .06, ye - ya + .06, .30), "deck", 0, .01, 0, tilt)


def collide(k, o):
    """Adds boxes another builder made to the collision."""
    v0, i = len(k.v), k.mi("deck")
    k.v += o.v
    for f in o.f:
        k.f.append([v0 + q for q in f])
        k.m.append(i)
        k.s.append(False)


def lift(b, n, k):
    """Luggage lift at the front corner: a tall post outside the rim, a long beam with its strut, pulley, rope and crate."""
    x, y, top = 2.30, -3.42, 4.15
    b.rbox((x, y, (top - .75) / 2), (.30, .30, top + .85), WOOD, .045)
    b.beam((x - .55, y, top), (x + 3.05, y, top), .27, .30, WOOD, .045)
    b.beam((x + .06, y, top - 1.60), (x + 1.75, y, top - .10), .21, .25, WOOD, .04)
    for p in ((x, y - .155, top), (x + .28, y - .11, top - 1.38), (x + 1.50, y - .11, top - .33), (x, y - .155, -.20), (x, y - .155, .55)):
        n.bolt(p, (0, -1, 0), .06)
    px, pz = x + 2.60, top - .52
    n.rbox((px, y, top - .27), (.12, .22, .30), IRON, .02)
    b.lathe([(0, -.06, IRON), (.21, -.06, IRON), (.245, -.035, IRON), (.18, 0, IRON), (.245, .035, IRON), (.21, .06, IRON), (0, .06, IRON)], 16, Matrix.Translation((px, y, pz)) @ Matrix.Rotation(math.pi / 2, 4, 'X'), 40)
    for sg in (-1, 1):
        n.bolt((px, y + sg * .06, pz), (0, sg, 0), .06)
    c = V((px + .21, y, 1.55))
    knot = c + UP * .98
    b.rope([(px + .21, y, pz), knot], .036)
    b.rope([(px - .21, y, pz), (px - .8, y - .10, top - 1.05), (x + .9, y - .16, top - 2.0), (x + .10, y - .18, 1.35)], .030)
    for i in range(3):
        n.ring((x, y, 1.18 + .08 * i), UP, .22, .036, "treehouse_rope", 10, 4)
    n.ball(knot, .09, "treehouse_rope", 8, 6)
    n.ball(knot + UP * .15, .065, "treehouse_rope", 8, 6)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.rope([knot, knot + V((sx * .18, sy * .18, -.28)), c + V((sx * .38, sy * .38, .34))], .028, 5)
    crate(b, n, c, .95)
    k.box((x, y, (top - .75) / 2), (.30, .30, top + .85), "deck", 0, .01)
    k.box((x + 1.25, y, top), (3.6, .27, .30), "deck", 0, .01)
    k.box(c, (.92, .92, .70), "deck", 0, .01)


def on_the_terrace(b, n, l, k):
    for x, y, h in ((-4.80, -4.32, 2.16), (-.16, -4.34, 1.96)):               # honey canvas over the terrace
        b.rbox((x, y, h / 2), (.14, .14, h), IRON, .02)
        b.rbox((x, y, h), (.19, .19, .08), IRON, .02)
        k.box((x, y, h / 2), (.16, .16, h), "deck", 0, .01)
    canvas(b, (-3.35, HY0 - .16, 2.80), (-.30, HY0 - .16, 2.84), (-.18, -4.30, 1.94), (-4.76, -4.28, 2.13), .30)
    table(b, n, -4.15, -3.80)
    chair(b, -4.60, -3.06, math.radians(-25))
    chair(b, -3.32, -4.05, math.radians(120))
    k.box((-4.15, -3.80, .39), (.95, .95, .78), "deck", 0, .01)
    for p, u, out, w, heads in (((-.52, -4.72, .22), (1, 0, 0), (0, -1, 0), .95, 6), ((-3.35, -4.72, .22), (1, 0, 0), (0, -1, 0), 1.7, 9), ((-5.22, -2.6, .22), (0, 1, 0), (-1, 0, 0), 1.6, 8), ((-5.22, 1.9, .22), (0, 1, 0), (-1, 0, 0), 1.4, 6),
                               ((3.27, -2.05, .22), (0, 1, 0), (1, 0, 0), .85, 5), ((3.92, 2.45, .22), (0, 1, 0), (1, 0, 0), 1.4, 6)):
        flower_box(b, l, p, u, out, w, heads, max(4, int(w * 5)))
    n.tube([(-3.02, HY0 - .10, 2.34), (-3.02, HY0 - .30, 2.37), (-3.02, HY0 - .30, 2.24)], .016, IRON, 6)      # lanterns
    for p in ((-3.02, HY0 - .30, 2.04), (STAIR_X - STAIR_W - .16, -4.40, 1.22), (3.60, GATE.y - .68, 1.22)):
        lantern(b, p, .85)
    for x, y, z in ((2.72, -2.25, -.98), (-3.4, -2.6, -.98)):                 # and two that hang under the deck, for the climb and for the gangway
        b.rope([(x, y, -.09), (x, y, z + .20)], .016, 5)                     # from the planks
        lantern(b, (x, y, z), .9)
    n.rbox((-1.65, -2.86, .025), (1.3, .62, .035), "@rug", .015)


# ---------------------------------------------------------------- lookout and bridge
def bridge_way():
    d = V((LOOK.x - GATE.x, LOOK.y - GATE.y, 0)).normalized()
    return d, V((-d.y, d.x, 0))


def lookout(b, n, l, far, k, ground):
    """The small platform round a slim cedar on the side of the bay."""
    C, g, R = LOOK, ground - LOOK.z, LOOK_W
    lr = lambda z: _between((g - .4, g + .5, 0, 5, 14), (.86, .74, .60, .44, .07), z)
    w, f, f1 = T(31), T(32), T(33)
    w.trunk([g - .4 + .32 * i for i in range(6)] + [g + 1.7 + .8 * i for i in range(int((3.5 - g) / .8))] + [3.4 + 1.2 * i for i in range(10)], lr, 8, 32, 9, .05, [(i * 1.05 + .3, .3, .55) for i in range(6)], tile=1.8)
    crown(w, f, [4.6, 5.8, 7.0, 8.2, 9.4, 10.6, 11.8, 12.8], lambda z: _between((4, 6, 10, 14), (3.2, 3.1, 2.0, .7), z), lr, 44, (5, 4), None, 2, .24, .08, .16, .68, .24, n=4, pairs=2)
    crown(Timber(1), f1, [4.6, 6.4, 8.2, 10.0, 11.8], lambda z: _between((4, 6, 10, 14), (3.2, 3.1, 2.0, .7), z), lr, 44, (5, 4), None, 2, .24, .08, .16, .80, .24, n=4, pairs=1, web=.7)
    for q in (f, f1):
        tip(q, (0, 0, 13.6), 1.1)
    b.join(w, C)
    l.join(f, C)
    far.join(f1, C)
    d, s = bridge_way()
    d = -d                                                                    # towards the house
    s = V((-d.y, d.x, 0))
    rz = math.atan2(d.y, d.x)
    a0, corner = rz - math.pi / 8, math.tan(math.pi / 8)                      # eight sides, one of them faces the bridge
    pts = [C + _dir(a0 + i * math.pi / 4) * R / math.cos(math.pi / 8) for i in range(8)]
    m = 12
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
        b.beam(C + e * .5 - UP * 1.35, C + e * (R - .3) - UP * .26, .14, .18, WOOD, .028)
    o = _dir(a0 + 4.5 * math.pi / 4)
    for q in (_dir(a0 + 2.5 * math.pi / 4), _dir(a0 + 6.5 * math.pi / 4)):
        flower_box(b, l, C + q * (R + .16) + UP * .20, (-q.y, q.x, 0), q, 1.1, 6, 4)
    e = C + _dir(a0 + 5.5 * math.pi / 4) * 1.12                               # a brass telescope that looks over the bay
    for a in range(3):
        n.tube([e + UP * 1.02, e + _dir(a * 2.09) * .26], .020, "@oak_dark", 6)
    e, v = e + UP * 1.10, (_dir(a0 + 5.5 * math.pi / 4) + UP * .1).normalized()
    for a, c, r, q in ((-.42, -.12, .042, "@brass"), (-.12, .42, .058, "@brass"), (.40, .48, .070, IRON)):
        n.tube([e + v * a, e + v * c], r, q, 10)
    k.prism([(p.x, p.y) for p in pts], C.z - .31, C.z, "deck", 'z')
    k.cyl(C + UP * (g - .4), C - UP * .3, .86, .60, "bark", 10)
    k.cyl(C - UP * .3, C + UP * 9, .60, .25, "bark", 10)
    bridge(b, n, k)


def bridge(b, n, k):
    """Boards on ropes, a rope rail with thick knots. The collision is one smooth strip with sides."""
    d, s = bridge_way()
    rz = math.atan2(d.y, d.x)
    A = GATE + d * .03 - UP * .02
    E = LOOK - d * (LOOK_W + .02) - UP * .02
    at = lambda t: A.lerp(E, t) - UP * .60 * 4 * t * (1 - t)
    m = round((E - A).length / .36)
    for i in range(m):
        t = (i + .5) / m
        q = at(t + .5 / m) - at(t - .5 / m)
        b.rbox(at(t) + s * b.r.uniform(-.02, .02) - UP * .04, (.30, 1.12, .085), WOOD, .022, rz + b.r.uniform(-.02, .02), 0, -math.asin(q.z / q.length))
    posts = 8
    for sg in (-1, 1):
        o = s * sg * .52
        high = lambda t: at(t) + o * 1.06 + UP * (.92 + .10 * abs(2 * t - 1))
        low = lambda i, z: at((i + .5) / posts) + o + UP * z
        b.rope([at(i / 14) + o - UP * .09 for i in range(15)], .042)
        b.rope([high(i / 14) for i in range(15)], .046)
        for i in range(posts):
            p, q = low(i, 0), high((i + .5) / posts)
            b.rope([p, q], .032, 5)
            n.ball(q, .075, "treehouse_rope", 7, 5)
            n.ball(p + UP * .03, .06, "treehouse_rope", 7, 5)
            if i < posts - 1:
                n.rope([low(i, .47), low(i, .47).lerp(low(i + 1, .47), .5) - UP * .04, low(i + 1, .47)], .022, 4)
        for e in (0, 1):
            p = at(e) + o * 1.08 + d * (-.13 if e == 0 else .13)
            b.rbox((p.x, p.y, p.z + .56), (.18, .18, 1.22), WOOD, .03, rz)
            for j in range(3):
                n.ring((p.x, p.y, p.z + .92 + .07 * j), UP, .13, .032, "treehouse_rope", 9, 4)
    for i in range(10):
        p, q = at(i / 10) - d * (.25 if i == 0 else 0), at((i + 1) / 10) + d * (.25 if i == 9 else 0)
        for w0, w1, z0, z1 in ((-.60, .60, -.10, .012), (.58, .66, 0, .95), (-.66, -.58, 0, .95)):
            k.add([e + s * w + UP * z for z in (z0, z1) for e, w in ((p, w0), (q, w0), (q, w1), (p, w1))],
                  [[3, 2, 1, 0], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], "deck")


# ---------------------------------------------------------------- called by build_batch.py
YAW = math.radians(-60)                                    # how the prefab is turned in the town, seen from above against the clock


def ground_at(p):
    from osb_level import TREEHOUSE, ground
    return ground(TREEHOUSE[0] + p.x * math.cos(YAW) - p.y * math.sin(YAW), TREEHOUSE[1] + p.x * math.sin(YAW) + p.y * math.cos(YAW)) - (10.35 - GROUND)


def report(c):
    for o in c.objects:
        if o.type == 'MESH':
            lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 2) for i in range(3)] for f in (min, max)]
            print("[build] %-30s %6d tris  %s to %s  %s" % (o.name, sum(len(q.vertices) - 2 for q in o.data.polygons), lo, hi, [m.name[3:] for m in o.data.materials]))


def build():
    os.makedirs(MODELS, exist_ok=True)
    make_chart()
    c = collection("TreehouseHouse")
    b, n, l, far, g, roofs, k = T(55), T(56), T(57), T(58), T(59), T(60), B(61)    # solid parts, small parts, leaves near and far, panes, plain roofs, collision
    tree(b, n, l, far, k)
    deck(b, n, k)
    stair(b, n, k, (STAIR_X, STAIR_Y, STAND), (STAIR_X, -4.5, 0), STAIR_W, (-1,))
    house(b, n, g, k)
    in_trunk = lambda p: math.hypot(p.x, p.y) < trunk_r(p.z) - .12
    gable_roof(b, n, k, roofs, HX0, HX1, *ROOF_Y, WALL, RIDGE, OVER, 10, in_trunk)
    chimney(b, k)
    upper_room(b, n, l, k, roofs)
    lift(b, n, k)
    on_the_terrace(b, n, l, k)
    lookout(b, n, l, far, k, ground_at(LOOK))
    near, plain = T(70), T(71)
    for o, parts in ((near, (b, n)), (plain, (b, roofs))):
        for p in parts:
            o.join(p)
    near.make("TreehouseHouse_LOD0", c)
    plain.make("TreehouseHouse_LOD1", c)
    l.make("TreehouseHouseLeaves_LOD0", c)
    far.make("TreehouseHouseLeaves_LOD1", c)
    g.make("TreehouseHouseGlass_LOD0", c)
    k.make("COL_TreehouseHouse", c)
    export(c, os.path.join(MODELS, "TreehouseHouse.fbx"), True)
    report(c)
