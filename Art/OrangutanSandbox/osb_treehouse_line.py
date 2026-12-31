"""The playable line round the treehouse, as single pieces for prefabs: boards and shelves on the trunk, the low deck with its
ladder, and the neighbour tree with two boughs to swing from, a broad one to walk on and a fork to come back by.

    blender -b --factory-startup --python build_batch.py -- treehouse_line

Everything is measured from the middle of the home tree with z = 0 on the planks of its deck, as in osb_treehouse.py, which also
gives the builder and the materials. Pivots: boards and shelves have theirs in the middle of the trunk, at the height one stands on,
towards +X; the ladder at its foot against the wall; low deck and neighbour tree are drawn round AT[...], where they are put down.
Nothing here places anything: prefabs are put together and set down by hand in the Unity Editor.
Every piece is a file of its own. Names: COL_ is collision only, _LOD1 the leaves of the tree from afar.
"""
import math
import os

from mathutils import Matrix
from osb_core import ROOT, UP, B, V, collection, export
from osb_treehouse import DARK, GREENS, GROUND, IRON, WOOD, T, _between, _dir, crown, flower_box, lantern, rail, tip

MODELS = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Art", "Models", "Treehouse")
STAND = -1.90                                              # low deck, shelves and the end of the broad branch, below the home deck
AT = {"deck": V((-6.8, -1.6, STAND)), "tree": V((-19.0, -5.0, -4.95))}
TREE = V((AT["tree"].x, AT["tree"].y, 0))
PAD = [(-5.0, -3.1), (-5.0, .4), (-8.6, .4), (-8.6, -3.6), (-5.5, -3.6)]
WALK = (V((-1.13, -.65, 0)), V((-5.15, -2.97, 0)), 1.2)    # gangway from the trunk under the home deck: from, to, width

# boughs of the neighbour tree: points of the middle line and thickness there. The hands go to the bare part, leaves start beyond it
HIGH = ([(-19, -5, 1.9), (-17.9, -4.3, 2.72), (-16.2, -3.1, 3.0), (-14.6, -2.2, 3.08), (-13.0, -1.5, 3.25)], [.36, .22, .145, .11, .05])
LOW = ([(-19, -5, .7), (-17.7, -5.8, 1.62), (-15.4, -6.25, 2.05), (-13.0, -6.1, 2.18), (-11.5, -6.7, 2.30), (-10.3, -7.5, 2.42)], [.38, .24, .16, .125, .09, .04])
BROAD = ([(-19, -5, -2.05), (-17.6, -4.68, -1.98), (-14.6, -4.0, -2.02), (-11.4, -3.3, -2.20), (-8.7, -2.72, -2.27), (-7.2, -2.40, -2.42)], [.66, .52, .44, .385, .35, .30])
FORK = ([(-19, -5, -3.3), (-18.35, -5.95, -2.95), (-17.75, -6.85, -2.55), (-17.35, -7.5, -2.1)], [.44, .33, .27, .23])


def trunk_n(z):
    """Neighbour tree: thickness at z."""
    return _between((-5.6, -4.3, -1.5, 2.5, 6.0, 8.6), (1.02, .84, .64, .50, .30, .12), z)


def moved(b, at):
    """The same piece measured from its pivot."""
    b.v = [p - at for p in b.v]
    return b


def step(c):
    """Board on the trunk. It covers the drawn board of the same place, which is a hand smaller."""
    b = T(1)
    b.rbox((.12, 0, -.11), (.70, 1.02, .22), WOOD, .04)
    for y in (-.36, .36):
        b.bolt((.47, y, -.11), (1, 0, 0), .042)
    b.make("TreehouseStep", c)


def shelf(c):
    """An eighth of a ring of planks round the trunk, with a rim, on two brackets."""
    b, r0, r1, half = T(2), 1.30, 2.16, math.radians(22.4)
    m = 9
    for i in range(m):
        a = -half + 2 * half * (i + .5) / m
        w0, w1 = r0 * 2 * half / m - .012, r1 * 2 * half / m - .014
        d, s = _dir(a), _dir(a + math.pi / 2)
        top = [d * r0 - s * w0 / 2, d * r1 - s * w1 / 2, d * r1 + s * w1 / 2, d * r0 + s * w0 / 2]
        uv = b.place_uv(WOOD, d, s, (d * (r0 + r1) / 2), r1 - r0, w1)
        b.quad(top, UP, WOOD, uv)
        b.quad([p - UP * .08 for p in top][::-1], -UP, WOOD, uv)
        for p, q, n in ((top[0], top[1], -s), (top[2], top[3], s)):
            b.quad([p - UP * .08, q - UP * .08, q, p], n, WOOD, uv)
    n = 4
    for i in range(n):
        p, q = (_dir(-half + 2 * half * k / n) * r1 for k in (i, i + 1))
        b.beam(p - UP * .10, q - UP * .10, .10, .22, WOOD, .025)
    for a in (-.26, .26):
        d = _dir(a)
        b.beam(d * 1.25 - UP * .17, d * (r1 - .04) - UP * .17, .15, .17, WOOD, .025)
        b.beam(d * 1.22 - UP * .95, d * (r1 - .22) - UP * .24, .14, .17, WOOD, .025)
        b.bolt(d * (r1 + .055) - UP * .11, d, .045)
    b.make("TreehouseShelf", c)
    k = B(3)                                                                  # it ends at the bark: nothing to stand on inside the trunk
    for i in range(3):
        a0, a1 = -half + 2 * half * i / 3, -half + 2 * half * (i + 1) / 3
        ring = [_dir(a0) * (r0 + .04), _dir(a0) * (r1 + .05), _dir(a1) * (r1 + .05), _dir(a1) * (r0 + .04)]
        k.add([p + UP * z for z in (-.22, 0) for p in ring], [[3, 2, 1, 0], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], "deck")
    k.make("COL_TreehouseShelf", c)


def ladder(c):
    """Boards on two posts, from the low deck to the rim of the home deck. The wall is towards +X."""
    b, h = T(4), -STAND - .02
    for y in (-.29, .29):
        b.rbox((-.07, y, h / 2), (.13, .13, h), WOOD, .025)
    for i in range(6):
        z = .24 + .30 * i
        b.rbox((-.10, 0, z), (.17, .74, .15), WOOD, .03)
        for y in (-.29, .29):
            b.bolt((-.187, y, z), (-1, 0, 0), .034)
    b.make("TreehouseLadder", c)


def low_deck(c):
    b, n, l, k, up = T(5), T(6), T(7), B(8), UP * STAND
    xs = lambda y: (-8.6, min(-5.0, -5.0 - (-3.1 - y)) if y < -3.1 else -5.0)
    y, w = -3.6, .29
    while y < .39:                                                            # planks from west to east
        y1 = min(y + w, .4)
        (a0, c0), (a1, c1) = xs(y + .001), xs(y1 - .001)
        cut = b.r.uniform(.3, .7)
        for s, t in ((0, cut), (cut, 1)):
            e = .010
            p = [V((a0 + (c0 - a0) * s + e, y + e, 0)), V((a0 + (c0 - a0) * t - e, y + e, 0)), V((a1 + (c1 - a1) * t - e, y1 - e, 0)), V((a1 + (c1 - a1) * s + e, y1 - e, 0))]
            uv = b.place_uv(WOOD, V((1, 0, 0)), V((0, 1, 0)), sum(p, V((0, 0, 0))) / 4, p[1].x - p[0].x, y1 - y)
            b.quad([q + up for q in p], UP, WOOD, uv)
        y = y1
    b.quad([V((*q, -.02)) + up for q in PAD][::-1], UP, DARK)                 # the gaps between the planks
    b.quad([V((*q, -.10)) + up for q in PAD], -UP, WOOD)
    A, E, wide = WALK
    d = (E - A).normalized()
    s, rz, L = V((-d.y, d.x, 0)), math.atan2(d.y, d.x), (E - A).length
    m = 14
    for i in range(m):                                                        # gangway: boards across
        q = A + d * L * (i + .5) / m + up
        b.rbox(q - UP * (.045 + .004 * (i % 2)), (L / m - .014, wide, .08), WOOD, .014, rz)
    for sg in (-1, 1):
        b.beam(A + s * sg * .48 + up - UP * .20, E + s * sg * .48 + up - UP * .20, .13, .22, WOOD, .025)
    for p, q in zip(PAD, PAD[1:] + PAD[:1]):                                  # rim, as on the home deck
        p, q = V((*p, 0)) + up, V((*q, 0)) + up
        u, L = (q - p).normalized(), (q - p).length
        out = V((-u.y, u.x, 0)) * (1 if (V((-u.y, u.x, 0))).dot((p + q) / 2 - AT["deck"]) > 0 else -1)
        b.beam(p - UP * .21 - out * .06 - u * .03, q - UP * .21 - out * .06 + u * .03, .17, .36, WOOD, .03)
        b.beam(p - UP * .028 - out * .06 - u * .035, q - UP * .028 - out * .06 + u * .035, .30, .06, WOOD, .02)
        m = max(2, round(L / 1.1))
        for j in range(m):
            n.bolt(p + u * (.22 + (L - .44) * j / (m - 1)) - UP * .22 + out * .027, out, .046)
    for x in (-8.0, -6.8, -5.6):
        b.beam((x, -3.5, STAND - .24), (x, .3, STAND - .24), .15, .24, WOOD, .025)
    for x, y in ((-8.3, .1), (-8.3, -3.3), (-5.5, .1)):                       # posts with braces down to the clearing
        b.rbox((x, y, (GROUND + STAND) / 2 - .25), (.26, .26, STAND - GROUND + .15), WOOD, .04)
        b.stone((x, y, GROUND + .06), (.40, .40, .26), 60 + int(x * 3 + y), "treehouse_stone", 2)
        for ex, ey in ((1 if x < -7 else -1, 0), (0, -1 if y > -1 else 1)):
            b.beam((x + ex * .05, y + ey * .05, STAND - 1.25), (x + ex * .95, y + ey * .95, STAND - .30), .14, .18, WOOD, .025)
    # railings, open to the broad branch, the ladder and the gangway
    r = [T(9), T(10), B(11)]
    rail(r[0], r[1], r[2], (-8.5, -1.85), (-8.5, .3), (True, True))
    rail(r[0], r[1], r[2], (-8.5, .3), (-5.35, .3), (False, True))
    rail(r[0], r[1], r[2], (-8.5, -3.5), (-5.75, -3.5), (True, True))
    for q in r:
        q.v = [p + up for p in q.v]
    b.join(r[0]); n.join(r[1])
    flower_box(b, l, V((-7.0, .56, STAND + .22)), (1, 0, 0), (0, 1, 0), 1.35, 7, 6)
    flower_box(b, l, V((-7.0, -3.76, STAND + .22)), (1, 0, 0), (0, -1, 0), 1.35, 7, 6)
    lantern(n, (-8.5, .3, STAND + 1.22), .9)
    # collision: boxes
    z0 = STAND - .39
    k.prism(PAD, z0, STAND, "deck", 'z')
    c0 = [A - s * wide / 2, E - s * wide / 2, E + s * wide / 2, A + s * wide / 2]
    k.prism([(q.x, q.y) for q in c0], STAND - .20, STAND, "deck", 'z')
    for x, y in ((-8.3, .1), (-8.3, -3.3), (-5.5, .1)):
        k.box((x, y, (GROUND + STAND) / 2 - .3), (.28, .28, STAND - GROUND + .1), "deck", 0, .02)
    k.v += r[2].v
    o = len(k.v) - len(r[2].v)
    i = k.mi("deck")
    for f in r[2].f:
        k.f.append([o + q for q in f]); k.m.append(i); k.s.append(False)
    for q, name in ((b, "TreehouseLowDeck"), (n, "TreehouseLowDeckDetail"), (l, "TreehouseLowDeckLeaves"), (k, "COL_TreehouseLowDeck")):
        moved(q, AT["deck"]).make(name, c)


def spray(l, p, d, L, tone, n=5):
    """Leaves at the end of a bough: a fan of sprays like those of the big tree."""
    s = V((-d.y, d.x, 0)).normalized()
    for i in range(n):
        a = (i - (n - 1) / 2) / max(1, n - 1) * 2.2
        l.frond(p + UP * .03 * (i % 2), d * math.cos(a) + s * math.sin(a) + UP * .22, UP, L * (1 - .10 * abs(a)), GREENS[(tone + i % 2) % 4], UP, (.55, 1), 3, .30, web=.20)


def neighbour(c):
    b, l, far, k, at = T(12), T(13), T(14), B(15), AT["tree"]
    lean = lambda z: (TREE.x + .10 * math.sin(z * .4), TREE.y + .08 * math.cos(z * .3))
    zs = [-5.6 + .28 * i for i in range(9)] + [-2.9 + .7 * i for i in range(16)]
    b.trunk(zs, trunk_n, 21, 40, 11, .055, [(i * 1.1 + .4, .27, .75) for i in range(6)], lean, 1.9)
    for keys, rs, cut, n in ((*HIGH, False, 12), (*LOW, False, 12), (*BROAD, False, 18), (*FORK, True, 14)):
        b.limb(keys, rs, n, cut, 5, .035)
    # leaves at the ends of the two boughs, where no hand and no flying body comes, and small sprigs beside the walk
    for keys, tail in ((HIGH[0], 1), (LOW[0], 2)):
        p, q = V(keys[-2]), V(keys[-1])
        d = (q - p).normalized()
        for g in (l, far):
            spray(g, p.lerp(q, .55), d, 1.15, 0, 5 if g is l else 3)
            spray(g, q, d, 1.05, 1, 5 if g is l else 3)
    for t, sg in ((-13.4, 1), (-10.6, -1), (-16.9, 1)):                       # low on the flanks of the broad branch, clear of the feet
        P = [V(p) for p in BROAD[0]]
        i = next(i for i in range(len(P) - 1) if P[i + 1].x >= t)
        q = P[i].lerp(P[i + 1], (t - P[i].x) / (P[i + 1].x - P[i].x))
        s = V((.22, -.97, 0)) * sg
        for g in (l, far):
            spray(g, q + s * .36 - UP * .06, s, .62, 1, 4 if g is l else 3)
    # the crown, built like that of the big tree
    reach = lambda z: _between((3.6, 5.2, 7.0, 8.2), (4.7, 4.3, 2.7, 1.0), z)
    slim = lambda z: trunk_n(z) * .9
    crown(b, l, [4.0, 4.9, 5.8, 6.7, 7.5], reach, slim, 23, (8, 5), lean, 4, .30, .10, .12, .40, .34, -.1, n=6, web=.34)
    crown(T(16), far, [4.0, 5.2, 6.4, 7.5], reach, slim, 23, (7, 4), lean, 2, .30, .10, .12, .55, .34, -.1, pairs=2, n=4, web=.60)
    for g in (l, far):
        tip(g, (*lean(7.6), 7.7), 1.5)
    for i in range(3):                                                        # boards at the foot, from the side of the track
        a, z = math.radians(292 + 17 * i), -4.25 + .62 * i
        d = _dir(a)
        R = trunk_n(z) + .10
        b.rbox(TREE + d * (R + .12) + UP * z, (.56, .78, .18), WOOD, .035, a)
        for e in (-.26, .26):
            b.bolt(TREE + d * (R + .40) + _dir(a + math.pi / 2) * e + UP * z, d, .036)
        k.box(TREE + d * (R + .12) + UP * z, (.56, .78, .18), "deck", a, .02)
    # the shelf from which both boughs are in reach, on two brackets
    a = math.radians(12)
    d, s, top = _dir(a), _dir(a + math.pi / 2), .42
    for i in range(4):
        b.rbox(TREE + d * (.62 + .25 * i) + UP * (top - .05), (.238, 1.5, .10), WOOD, .02, a)
    b.beam(TREE + d * 1.52 - s * .77 + UP * (top - .10), TREE + d * 1.52 + s * .77 + UP * (top - .10), .10, .24, WOOD, .025)
    for e in (-.5, .5):
        b.beam(TREE + d * .3 + s * e * .6 + UP * (top - .19), TREE + d * 1.46 + s * e + UP * (top - .19), .14, .17, WOOD, .025)
        b.beam(TREE + d * .45 + s * e * .5 + UP * (top - 1.0), TREE + d * 1.30 + s * e + UP * (top - .26), .13, .16, WOOD, .025)
        b.bolt(TREE + d * 1.575 + s * e + UP * (top - .11), d, .045)
    k.box(TREE + d * 1.02 + UP * (top - .11), (1.10, 1.54, .22), "deck", a, .02)
    # boards from the walk up to that shelf
    for i, z in enumerate((-.98, -.36)):
        a = math.radians(52 + 14 * i)
        R = trunk_n(z)
        b.rbox(TREE + _dir(a) * (R + .16) + UP * z, (.52, .74, .17), WOOD, .035, a)
        for e in (-.24, .24):
            b.bolt(TREE + _dir(a) * (R + .42) + _dir(a + math.pi / 2) * e + UP * z, _dir(a), .036)
        k.box(TREE + _dir(a) * (R + .16) + UP * z, (.52, .74, .17), "deck", a, .02)
    # an iron strap where the broad branch lies on the low deck
    p = V((-8.78, -2.74, -2.27))
    b.tube([p + V((0, .40 * math.cos(q), .39 * math.sin(q))) for q in [i * math.pi / 8 for i in range(17)]], .030, IRON, 6)
    # collision: plain shapes; the broad branch has a flat back as wide as two hands, so that feet stay on it
    for z0, z1 in ((-5.7, -4.3), (-4.3, -1.5), (-1.5, 2.5), (2.5, 6.0)):
        k.cyl((*lean(z0), z0), (*lean(z1), z1), trunk_n(z0) * (1.1 if z0 < -5 else 1), trunk_n(z1), "bark", 12)
    from osb_treehouse import _spline
    for (keys, rs), last in ((HIGH, 3.4), (LOW, 3.4), (FORK, 9)):
        P = _spline(keys, 3)
        R = [_between(range(len(keys)), rs, i / 3) for i in range(len(P))]
        for i in range(min(len(P) - 1, int(last * 3))):
            k.cyl(P[i], P[i + 1], R[i], R[i + 1], "bark", 8)
    P = _spline(BROAD[0], 3)
    R = [_between(range(len(BROAD[1])), BROAD[1], i / 3) for i in range(len(P))]
    rows = []
    for p, q, rr in zip(P, [*P[1:], P[-1] * 2 - P[-2]], R):
        d = (q - p).normalized()
        s = V((-d.y, d.x, 0)).normalized()
        rows.append([p + s * rr * x + UP * rr * y for x, y in ((-.62, .97), (-1, .30), (-.75, -.62), (0, -1), (.75, -.62), (1, .30), (.62, .97))])
    n = len(rows[0])
    k.add([p for q in rows for p in q], [[i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j] for i in range(len(rows) - 1) for j in range(n)]
          + [list(range(n))[::-1], [(len(rows) - 1) * n + j for j in range(n)]], "bark")
    moved(b, at).make("TreehouseNeighbour", c)
    moved(k, at).make("COL_TreehouseNeighbour", c)
    for g, name in ((l, "TreehouseNeighbourLeaves_LOD0"), (far, "TreehouseNeighbourLeaves_LOD1")):
        moved(g, at).make(name, c)


def holds():
    """Where the holds go, on the middle line of the bare wood: x, height, y from the pivot of the tree, as the Inspector wants them."""
    from osb_treehouse import _spline
    for name, keys, a, e in (("high bough", HIGH[0], 1.25, 2.05), ("low bough", LOW[0], 2.8, 3.4), ("fork", FORK[0], 1.7, 2.8)):
        P = _spline(keys, 20)
        print("[build] hold on the %-10s %s" % (name, " to ".join("%.2f, %.2f, %.2f" % (q.x, q.z, q.y) for q in (P[round(t * 20)] - AT["tree"] for t in (a, e)))))


def build():
    os.makedirs(MODELS, exist_ok=True)
    for name, piece in (("Step", step), ("Shelf", shelf), ("Ladder", ladder), ("LowDeck", low_deck), ("Neighbour", neighbour)):
        c = collection("Treehouse" + name)
        piece(c)
        export(c, os.path.join(MODELS, "Treehouse%s.fbx" % name), True)
        for o in c.objects:
            if o.type == 'MESH':
                lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 2) for i in range(3)] for f in (min, max)]
                print("[build] %-30s %6d tris  %s to %s  %s" % (o.name, sum(len(q.vertices) - 2 for q in o.data.polygons), lo, hi, [m.name[3:] for m in o.data.materials]))
    holds()
