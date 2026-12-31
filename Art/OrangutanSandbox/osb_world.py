"""Everything around and between the gameplay pieces of osb_level.py: the land and its shores, forest, islands, mountains,
clouds, the edge of the play area, and the small things that make the town look lived in.

Extra naming rules, next to those in osb_level.py:
  EDGE_nnn     corner of the play area, anticlockwise. Unity puts an unseen wall on this line; a fence or quay stands on it here
  NC_Far*      background only: no collision, no shadow              NC_Grass*  ground cover: no collision, no shadow
  NC_Float_*   bobs on the water where it is                         NC_Craft_* sails along a BoatRoute in the scene
  NC_Pool*     water that fills a basin                              LIB_*      part of a prefab, hidden in the block
  MARK_smoke_* chimney that smokes
"""
import math
import random
import osb_golf as G
import osb_level as L
from osb_core import *

KERB, X1, LEAF, FLOWERS = L.KERB, L.X1, L.LEAF, L.FLOWERS
ground = L.ground
SEA = -1.55
smooth = L.smooth

YARD_WALL = [(97, 46), (97, 60), (84, 77), (-16, 77)]                       # of stone, with shrubs close behind it
EDGE = [(-93, -46), (122.4, -46), (122.4, 46), (97, 46), (97, 60), (84, 77), (-16, 77), (-12, 90), (-14, 110), (-26, 119), (-46, 119),
        (-60, 106), (-76, 99), (-94, 87), *G.WEST, (-93, -14.5)]


# ---------------------------------------------------------------- helpers
def inside(x, y, poly=EDGE):
    hit = False
    for (ax, ay), (bx, by) in zip(poly, poly[1:] + poly[:1]):
        if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax:
            hit = not hit
    return hit


def edge_gap(x, y, pts=EDGE):
    best = 1e9
    for (ax, ay), (bx, by) in zip(pts, pts[1:] + pts[:1]):
        dx, dy = bx - ax, by - ay
        t = max(0, min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)))
        best = min(best, math.hypot(ax + dx * t - x, ay + dy * t - y))
    return best


def along(pts, step, start=0.0):
    """Points every `step` metres along a line: x, y, heading, and the way out to the right of it."""
    left = start
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        n = math.hypot(bx - ax, by - ay)
        ux, uy = (bx - ax) / n, (by - ay) / n
        d = left
        while d < n:
            yield ax + ux * d, ay + uy * d, math.atan2(uy, ux), (uy, -ux)
            d += step
        left = d - n


def trail_gap(x, y):
    return min(G.path_gap(x, y), min(math.hypot(x - p.x, y - p.y) for p in L.TRAIL))


class Chunks:
    """Spreads many small things over one object per square, so what is out of view is not drawn."""

    def __init__(self, name, c, size=50, seed=1):
        self.name, self.c, self.size, self.seed, self.b = name, c, size, seed, {}

    def at(self, x, y):
        k = (math.floor(x / self.size), math.floor(y / self.size))
        if k not in self.b:
            self.b[k] = B(self.seed + len(self.b))
        return self.b[k]

    def make(self, recalc=False):
        for i, k in enumerate(sorted(self.b)):
            self.b[k].make("%s_%d" % (self.name, i), self.c, recalc=recalc)


# ---------------------------------------------------------------- land
def shore_south(x):
    if x > -77:
        return -8.8 - 4.4 * smooth(93, 97, x)
    return G.shore(x)


def shore_east(y):
    return 125 + 330 * smooth(185, 330, y) + 3 * math.sin(y * .09) * smooth(50, 70, y)


def hills(x, y):
    """Height of the wooded country behind the town."""
    n = math.sin(x * .021 + 1.3) * math.cos(y * .017) + .6 * math.sin(x * .043 - y * .031) + .35 * math.sin(x * .09 + 2) * math.sin(y * .08)
    north, west = smooth(125, 430, y), smooth(-120, -420, x) * smooth(-150, 20, y)
    return (north * (74 + 20 * n) + west * (56 + 17 * n) * (1 - north * .5)) * G.wild(x, y)


def land(x, y):
    """Height everywhere, from the hills down to the bottom of the bay. Inside the play area this is ground()."""
    h = ground(x, max(y, -8.9)) + hills(x, y)
    s = min(y - shore_south(x), shore_east(y) - x)
    k = smooth(-15, 3, s)
    return h * k - 9.2 * (1 - k)


def grow(v, end, step, k=1.17):
    out = []
    while (v < end) if step > 0 else (v > end):
        v += step
        out.append(v)
        step *= k
    return out


def _numbers(faces, used):
    """The faces with the numbers of the points in the whole grid again."""
    back = {i: k for k, i in used.items()}
    return [[back[i] for i in f] for fs in faces.values() for f in fs]


def terrain(c):
    """One sheet of land. The near part is solid; the rest shares its corners, so there is no seam to see."""
    xs = [-225 + 3.0 * i for i in range(122)]
    ys = [-10.4] + [-9 + 3.0 * i for i in range(54)]
    x0, x1, y1 = xs[0], xs[-1], ys[-1]
    xs = grow(x0, -640, -4)[::-1] + xs + grow(x1, 470, 4)
    ys = grow(-10.4, -190, -2.4)[::-1] + ys + grow(y1, 520, 4)
    zs = [[land(x, y) - .06 for x in xs] for y in ys]
    near, far = B(1), B(2)
    n = len(xs)
    vs = [(x, y, zs[j][i]) for j, y in enumerate(ys) for i, x in enumerate(xs)]
    import osb_ground as N
    inner = lambda i, j: x0 <= xs[i] and xs[i + 1] <= x1 and -10.4 <= ys[j] and ys[j + 1] <= y1
    beach = lambda i, j: x0 <= xs[i] and xs[i + 1] <= x1 and -20 < ys[j] < -10.4 and not -72 < xs[i] < 90
    fine, extra = N.sheet(N.Grid(xs, ys, zs, [(i, j) for j in range(len(ys) - 1) for i in range(n - 1) if beach(i, j) or inner(i, j) and (xs[i], ys[j]) not in G.cells()], -10.4), vs)
    points, ground_faces = {}, [f for fs in extra.values() for f in fs]
    for b, solid in ((near, True), (far, False)):
        used, faces = {}, {}
        for j in range(len(ys) - 1):
            for i in range(n - 1):
                if inner(i, j) != solid:
                    continue
                if (i, j) in fine or solid and (xs[i], ys[j]) in G.cells():
                    continue                                             # drawn by the mown sheet of Golf.fbx, or by the finer faces below
                q = (j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i)
                z = [vs[k][2] for k in q]
                if max(z) < -8.6 and not solid:
                    continue
                m = "sand" if sum(z) / 4 < (-.75 if xs[i] > -230 else -2.2) else "grass" if xs[i] > -250 and ys[j] < 190 else "hill_a"
                faces.setdefault(m, []).append([used.setdefault(k, len(used)) for k in q])
        ground_faces += _numbers(faces, used)
        for m in ("grass", "sand", "edge_sand"):
            faces.setdefault(m, []).extend([used.setdefault(k, len(used)) for k in f] for f in extra.get(m if solid else "far_" + m, ()))
        points[solid] = order = sorted(used, key=used.get)
        base = len(b.v)
        b.v += [V(vs[k]) for k in order]
        for m, fs in faces.items():
            i = b.mi(m)
            for f in fs:
                b.f.append([base + k for k in f]); b.m.append(i); b.s.append(True)
    N.normals(ground_faces)
    N.finish(near.make("Terrain", c, recalc=False), points[True], "edge_sand")
    N.finish(far.make("NC_FarLand", c, recalc=False), points[False], "edge_sand")
    b = B(3)
    b.box((8, -60, -5.2), (420, 100, 1), "sand", 0, .1)
    b.make("COL_Seabed", c)


# ---------------------------------------------------------------- forest
def far_pine(b, x, y, z, h, detail=True):
    """A cheap conifer with the same jagged skirts as the near ones."""
    import osb_nature as N
    N.far_pine(b, x, y, z, h, detail)


def forest(c, taken):
    """Trees on all the land that cannot be reached, thick beside the town and thinner towards the mountains."""
    import osb_nature as N
    return N.forest(c, taken, land, inside, edge_gap, head_height)


def village(c, taken):
    """Homes up the valley and along the western shore, standing on the land instead of over it."""
    r = random.Random(77)
    b = B(502)
    spots = []
    for _ in range(3000):
        if len(spots) == 42:
            break
        x, y = (r.uniform(-150, 90), r.uniform(150, 235)) if len(spots) < 26 else (r.uniform(-300, -135), 0)
        if y == 0:
            y = shore_south(x) + r.uniform(14, 60)
        z = land(x, y)
        if z < 1 or inside(x, y) or edge_gap(x, y) < 34 or any(math.hypot(x - a, y - q) < 15 for a, q in spots):
            continue
        spots.append((x, y))
        far_house(b, x, y, z, r)
    b.make("NC_FarVillage", c)
    taken += [(x + dx, y + dy) for x, y in spots for dx in (-5, 0, 5) for dy in (-9, -3, 4)]


def far_house(b, x, y, z, r, rz=0):
    import osb_nature as N
    N.far_house(b, x, y, z, r, rz)


# ---------------------------------------------------------------- the bay and what lies beyond it
def isle(c, name, cx, cy, rx, ry, h, seed, trees, homes=0):
    """A wooded island: a mound with a rocky foot rather than a cut-out."""
    import osb_nature as N
    return N.isle(c, name, cx, cy, rx, ry, h, seed, trees, homes)


def peak(b, x, y, R, h, seed):
    """A mountain with ribs and gullies; the snow comes down further between the ribs."""
    import osb_nature as N
    N.snow_mountain(b, x, y, R, h, seed)


def head_shore(y):
    return 182 + max(0, -y) * .95 + 9 * math.sin(y * .045)


def head_height(x, y):
    d = x - head_shore(y)
    top = 52 * smooth(-260, 60, y) + 14
    h = -7 + top * smooth(-6, 170, d) + 8 * smooth(-6, 10, d)
    return h + (5 * math.sin(x * .045 + y * .03) + 3.5 * math.sin(y * .083)) * smooth(10, 70, d)


def headland(c):
    """Wooded far shore that closes the view east along Main Street: hills, a hillside town and a conifer skyline."""
    import osb_nature as N
    N.headland(c, head_shore, head_height, SEA)


def horizon(c):
    import osb_nature as N
    import osb_world as W
    N.horizon(c, W)


def clouds(c):
    """Heaped summer clouds with a level base. They drift round the town."""
    import osb_nature as N
    N.clouds(c)


def motorboat(seed, L0, hull, top="white"):
    import osb_marina
    return osb_marina.motorboat(seed, L0, hull, top)


def rowboat(seed, hull):
    import osb_marina
    return osb_marina.rowboat(seed, hull)


def ferry(b):
    import osb_marina
    osb_marina.ferry(b)


def gull(c):
    b = B(5)
    b.ball((0, 0, 0), (.13, .36, .12), "white", 10, 7)
    b.ball((0, .33, .07), (.085, .11, .085), "white", 8, 6)
    b.cyl((0, .42, .06), (0, .54, .03), .028, .008, "awning_yellow", 6)
    b.prism([(-.09, -.30), (.09, -.30), (.14, -.56), (-.14, -.56)], -.015, .02, "steel", 'z')
    for s in (-1, 1):
        b.ball((s * .06, .37, .09), .014, "eye", 5, 4)
        b.cyl((s * .05, -.02, -.10), (s * .05, .02, -.24), .012, None, "awning_yellow", 5)
    b.make("LIB_GullBody", c)
    b = B(6)        # one wing, pointing to +X from the shoulder
    b.prism([(0, .13), (.38, .19), (.60, .10), (.38, -.06), (0, -.13)], -.012, .018, "steel", 'z')
    b.make("LIB_GullWing", c)
    b = B(7)
    b.prism([(0, .10), (.36, -.03), (.52, -.16), (.30, -.14), (0, -.06)], -.012, .012, "white", 'z')
    b.prism([(.34, -.02), (.52, -.16), (.36, -.12)], -.014, .015, "sign_dark", 'z')
    b.make("LIB_GullTip", c)
    b = B(8)        # salmon, nose towards +Y
    b.ball((0, 0, 0), (.10, .42, .15), "steel", 10, 8)
    b.ball((0, .02, -.045), (.085, .36, .10), "flower_pink", 10, 7)
    b.prism([(-.36, 0), (-.62, .20), (-.55, 0), (-.62, -.20)], -.012, .012, "rock_dark")
    b.prism([(.10, .13), (-.10, .13), (-.12, .24)], -.010, .010, "rock_dark")
    b.make("LIB_Salmon", c)


def on_the_water(c):
    import osb_marina
    osb_marina.on_the_water(c)


# ---------------------------------------------------------------- the edge of the play area
def rock(b, x, y, z, s, m="rock"):
    import osb_nature as N
    N.rock(b, x, y, z, s, m)


def fence_line(b, pts, kind, last=True):
    """A fence that follows the ground. kinds: log, stone, mesh, picket. last: False where another fence has its post at the end."""
    step = {"log": 2.6, "stone": 1.3, "mesh": 2.5, "picket": 2.4}[kind]
    p = [(x, y, land(x, y) - .06) for x, y, a, o in along(pts, step)] + [(*pts[-1], land(*pts[-1]) - .06)]
    for i, (x, y, z) in enumerate(p if last else p[:-1]):
        if kind == "log":
            b.cyl((x, y, z - .4), (x, y, z + 1.25), .13, .11, "timber", 7)
        elif kind == "mesh":
            b.cyl((x, y, z - .2), (x, y, z + 2.5), .05, None, "steel", 7)
        elif kind == "picket":
            b.box((x, y, z + .5), (.12, .12, 1.2), "white", 0, .02)
    for i, (a, q) in enumerate(zip(p, p[1:])):
        a, q = V(a), V(q)
        rz = math.atan2(q.y - a.y, q.x - a.x)
        n = (q - a).length
        pitch = -math.asin(max(-1, min(1, (q.z - a.z) / max(n, .01))))
        mid = (a + q) / 2
        if n < .05:
            continue
        if kind == "log":
            for h in (.50, .98):
                b.cyl(a + UP * (h + b.r.uniform(-.05, .05)), q + UP * (h + b.r.uniform(-.05, .05)), .075, None, "timber_light", 6)
        elif kind == "stone":
            for j in range(2):
                b.box((mid.x, mid.y, mid.z + .22 + j * .42), (n * b.r.uniform(.98, 1.06), b.r.uniform(.46, .58), .46), "rock" if (i + j) % 3 else "rock_dark", rz + b.r.uniform(-.03, .03), .09, 0, pitch)
            b.box((mid.x, mid.y, mid.z + .98), (n * 1.02, .62, .16), "concrete_dark", rz, .04, 0, pitch)
        elif kind == "mesh":
            for h in (.12, .85, 1.65, 2.42):
                b.cyl(a + UP * h, q + UP * h, .025, None, "steel", 5)
            for j in range(6):
                k = a.lerp(q, (j + .5) / 6)
                b.cyl(k + UP * .1, k + UP * 2.4, .012, None, "steel", 4)
        else:
            for h in (.32, .82):
                b.box((mid.x, mid.y, mid.z + h), (n, .05, .09), "white", rz, .01, 0, pitch)
            for j in range(7):
                k = a.lerp(q, (j + .5) / 7)
                b.box((k.x, k.y, k.z + .55), (.13, .035, .98), "white", rz, .015)


def bush(b, x, y, z, s, m=None, tufts=22, bloom=0):
    import osb_nature as N
    N.bush(b, x, y, z, s, m, tufts, bloom)


def edge(c, pines, placed):
    """Fences and quays on the edge of the play area, with a thicket close behind them. Returns the trees it added."""
    r = random.Random(31)
    for i, p in enumerate(EDGE):
        empty("EDGE_%03d" % i, (*p, 0), c)
    b = B(700)
    fence_line(b, [(121.4, 45.4), (97.2, 45.6)], "mesh")
    fence_line(b, YARD_WALL, "stone")
    fence_line(b, EDGE[6:13] + [(-94.5, 86.7)], "log", False)                   # to the first post of GolfFenceEdge
    fence_line(b, [(-96, 46), (-98, 20), (-97.2, 1.7)], "stone")              # the wall of the park, open where the cart path goes through
    fence_line(b, [(-97, -4.8), (-97, -12.5), (-93, -14.5)], "stone")
    b.make("EdgeFences", c)
    # quay round the marina yard
    b = B(701)
    L.rail(b, (93.4, -8.3), (121, -8.3), .02, 2.0, 1.05, 3)
    L.rail(b, (121, -8.3), (121, 45.4), .02, 2.0, 1.05, 3)
    b.box((107.2, -8.6, -.9), (28.4, .7, 1.9), "concrete_dark", 0, .06)
    b.box((121.3, 18.4, -.9), (.7, 54.6, 1.9), "concrete_dark", 0, .06)
    b.make("Quay", c)
    b = B(702)
    import osb_nature as N
    N.HITS = N.G(703)                                            # those the player can reach are solid
    for x, y, a, o in along([(94, -9.6), (122.6, -9.6), (122.6, 60)], 1.5):
        for k in range(2):
            rock(b, x + o[0] * (k * 1.3 + r.uniform(.2, .8)), y + o[1] * (k * 1.3 + r.uniform(.2, .8)), -.9 - k * .6 + r.uniform(-.2, .2), r.uniform(.6, 1.05), r.choice(("rock", "rock", "rock_dark")))
    for x in [-78 - 1.7 * i for i in range(90)]:
        y = shore_south(x)
        for k in range(2):
            rock(b, x + r.uniform(-.8, .8), y - .4 - k * 1.6 + r.uniform(-.6, .6), -1.0 - k * .5, r.uniform(.45, 1.15), r.choice(("rock", "rock", "rock_dark")))
    hits, N.HITS = N.HITS, None
    hits.make("COL_ShoreRocks", c, recalc=False)
    for i in range(95):                                          # bigger ones further along the western shore
        x = -231 - 1.9 * i
        for k in range(2):
            rock(b, x + r.uniform(-1, 1), shore_south(x) + 2.5 - k * 3.2 + r.uniform(-1, 1), SEA + .7 - k * .5, r.uniform(1.3, 2.9), r.choice(("rock", "rock", "rock_dark")))
    b.make("NC_ShoreRocks", c)
    # thicket: shrubs shoulder to shoulder, then conifers of the near kind, then the forest takes over
    land_edge = EDGE[4:len(EDGE) - 4]
    shrubs = Chunks("NC_FarShrubs", c, 45, 710)
    for x, y, a, o in along(land_edge, 2.1):
        for d0, d1, s0, s1 in ((1.2, 2.0, 1.0, 1.5), (3.0, 4.6, 1.3, 2.1)):
            d = r.uniform(d0, d1)
            px, py = x + o[0] * d + r.uniform(-.5, .5), y + o[1] * d + r.uniform(-.5, .5)
            if inside(px, py) or edge_gap(px, py) < .9:
                continue
            b, s = shrubs.at(px, py), r.uniform(s0, s1)
            out = max(0, s * 1.1 + .35 - edge_gap(px, py, YARD_WALL))        # its leaves stay on their side of the wall
            px, py = px + o[0] * out, py + o[1] * out
            bush(b, px, py, land(px, py) - .2, s, r.choice((LEAF, LEAF, ["leaf_c", "leaf_a"], ["pine_b", "leaf_c"])), 15, 4 if r.random() < .25 else 0)
    for x, y, a, o in along([(121, 48), (99.5, 48)], 2.0):
        bush(shrubs.at(x, y), x, y, land(x, y) - .2, r.uniform(1.1, 1.7), None, 15)
    shrubs.make(True)
    added = []
    for row, step in ((6.2, 4.4), (11.0, 5.2)):
        for x, y, a, o in along(land_edge, step, row * .3):
            px, py = x + o[0] * row + r.uniform(-1.2, 1.2), y + o[1] * row + r.uniform(-1.2, 1.2)
            if inside(px, py) or edge_gap(px, py) < 4.4 or any(math.hypot(px - u, py - w) < 3.6 for u, w in placed + added):
                continue
            k = r.randrange(4)
            o2 = bpy.data.objects.new("NC_EdgePine_%d" % len(added), pines[k].data)
            c.objects.link(o2)
            s = r.uniform(.9, 1.3)
            o2.location, o2.rotation_euler, o2.scale = (px, py, land(px, py) - .2), (0, 0, r.uniform(0, 6.28)), (s, s, s)
            added.append((px, py))
    return added


# ---------------------------------------------------------------- things people leave about
def car(b, x, y, z, rz, m, van=False):
    import osb_marina
    osb_marina.car(b, x, y, z, rz, m, van)


def bench(b, x, y, z, rz):
    import osb_town; osb_town.bench(b, x, y, z, rz)


def picnic(b, x, y, z, rz, cloth=None):
    import osb_town; osb_town.picnic(b, x, y, z, rz, cloth)


def stall(b, x, y, z, rz, m, goods):
    """Market stall with a striped roof, open towards -Y before turning."""
    import osb_town; osb_town.stall(b, x, y, z, rz, m, goods)


def crates(b, x, y, z, n, s=.62):
    import osb_marina
    osb_marina.crates(b, x, y, z, n, s)


def pots(b, x, y, z, n):
    import osb_marina
    osb_marina.pots(b, x, y, z, n)


def ring_buoy(b, x, y, z, ny=-1):
    import osb_marina
    osb_marina.ring_buoy(b, x, y, z, ny)


def bunting(b, p, q, sag, step=.75):
    import osb_town; osb_town.bunting(b, p, q, sag, step)


def flower_bed(b, x, y, z, w, d, rz=0, n=26):
    import osb_town; osb_town.flower_bed(b, x, y, z, w, d, rz, n)


def grass_clump(b, x, y, z, h, m=None):
    import osb_nature as N
    N.grass_clump(b, x, y, z, h, m)


def fern(b, x, y, z, s):
    import osb_nature as N
    N.fern(b, x, y, z, s)


# ---------------------------------------------------------------- the town
def town(c):
    import osb_town; osb_town.town(c)


def waterfront(c):
    import osb_marina
    osb_marina.waterfront(c, KERB)


def west_park(c):
    """The strip between the road and the wood on the west side."""
    import osb_town; osb_town.west_park(c)


def hillside(c):
    """The track and the treehouse clearing: camp, logs, lanterns."""
    import osb_treehouse as H
    H.clearing(c)


def ground_cover(c):
    """Grass, flowers, ferns, bushes and stones on every lawn and slope inside the fence."""
    import osb_nature as N
    import osb_world as W
    N.ground_cover(c, W)


def people(c):
    """Extra townspeople, each with a thing or two to look after. All live more than 13 m from the props outside the shops,
    which keep their own caretakers, and too far apart to see what happens to a neighbour. Things stand over a metre from the east-west line people stroll along,
    or they would kick them over and tidy up all day."""
    G, D = KERB + .03, -.60
    spots = [("PersonB", -40, -31, D, (("Chair", -40.5, -33.3), ("Bucket", -39.6, -33.6))),                    # fishing off the docks
             ("PersonC", 2, -27.5, D, (("Chair", 1.5, -23.6), ("Bucket", 2.3, -24.0))),
             ("PersonA", 44, -33, D, (("Chair", 43.6, -27.2), ("Bucket", 44.4, -27.6))),
             ("PersonA", -58.4, 28.0, G, (("Box", -60.0, 29.3), ("Bucket", -57.4, 29.4))),                     # the market
             ("PersonC", 58.5, 23.5, .24, (("Chair", 60.4, 24.7), ("Bucket", 57.2, 22.2))),                    # the green
             ("PersonB", 64, 59.2, G, (("Box", 62.4, 60.6), ("Banana", 65.8, 60.6))),                          # the back street
             ("PersonA", -22, 59.2, G, (("Box", -23.6, 60.6), ("Bin", -20.2, 60.6))),
             ("PersonC", 28, 59.2, G, (("Box", 26.4, 60.6), ("Bucket", 29.6, 60.6))),
             ("PersonB", -86, 8.2, .1, (("Chair", -87.7, 6.9), ("Bucket", -84.7, 9.4)))]                       # the park
    n = 100
    for i, (k, x, y, z, things) in enumerate(spots):
        empty("NPC_%s_%03d" % (k, 10 + i), (x, y, z), c)
        for m, u, v in things:
            empty("PROP_%s_%03d" % (m, n), (u, v, land(u, v) + .05 if x < -80 else z), c)
            n += 1


def build(c, pines, placed):
    """Called near the end of osb_level.build()."""
    added = edge(c, pines, placed)
    taken = list(placed) + added
    village(c, taken)
    trees = forest(c, taken)
    horizon(c)
    clouds(c)
    on_the_water(c)
    gull(c)
    town(c)
    waterfront(c)
    west_park(c)
    hillside(c)
    ground_cover(c)
    people(c)
    return trees
