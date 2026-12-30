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
import osb_level as L
from osb_core import *

KERB, X1, LEAF, FLOWERS = L.KERB, L.X1, L.LEAF, L.FLOWERS
ground = L.ground
SEA = -1.55
smooth = L.smooth

EDGE = [(-93, -46), (122.4, -46), (122.4, 46), (97, 46), (97, 60), (84, 77), (-16, 77), (-12, 90), (-14, 110), (-26, 119), (-46, 119),
        (-60, 106), (-76, 99), (-94, 87), (-98, 66), (-96, 46), (-98, 20), (-97, -12.5), (-93, -14.5)]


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
    return min(math.hypot(x - p.x, y - p.y) for p in L.TRAIL)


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
    return -13.2 - 128 * smooth(-125, -330, x) + 5 * math.sin(x * .05) * smooth(-100, -140, x)


def shore_east(y):
    return 125 + 330 * smooth(185, 330, y) + 3 * math.sin(y * .09) * smooth(50, 70, y)


def hills(x, y):
    """Height of the wooded country behind the town."""
    n = math.sin(x * .021 + 1.3) * math.cos(y * .017) + .6 * math.sin(x * .043 - y * .031) + .35 * math.sin(x * .09 + 2) * math.sin(y * .08)
    north, west = smooth(125, 430, y), smooth(-120, -420, x) * smooth(-150, 20, y)
    return north * (74 + 20 * n) + west * (56 + 17 * n) * (1 - north * .5)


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


def terrain(c):
    """One sheet of land. The near part is solid; the rest shares its corners, so there is no seam to see."""
    xs = [-150 + 3.0 * i for i in range(97)]
    ys = [-10.4] + [-9 + 3.0 * i for i in range(54)]
    x0, x1, y1 = xs[0], xs[-1], ys[-1]
    xs = grow(x0, -640, -4)[::-1] + xs + grow(x1, 470, 4)
    ys = grow(-10.4, -190, -2.4)[::-1] + ys + grow(y1, 520, 4)
    zs = [[land(x, y) - .06 for x in xs] for y in ys]
    near, far = B(1), B(2)
    n = len(xs)
    vs = [(x, y, zs[j][i]) for j, y in enumerate(ys) for i, x in enumerate(xs)]
    for b, solid in ((near, True), (far, False)):
        used, faces = {}, {}
        for j in range(len(ys) - 1):
            for i in range(n - 1):
                if (x0 <= xs[i] and xs[i + 1] <= x1 and -10.4 <= ys[j] and ys[j + 1] <= y1) != solid:
                    continue
                q = (j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i)
                z = [vs[k][2] for k in q]
                if max(z) < -8.6 and not solid:
                    continue
                m = "sand" if sum(z) / 4 < (-.75 if xs[i] > -110 else -2.2) else "grass" if xs[i] > -190 and ys[j] < 190 else "hill_a"
                faces.setdefault(m, []).append([used.setdefault(k, len(used)) for k in q])
        order = sorted(used, key=used.get)
        base = len(b.v)
        b.v += [V(vs[k]) for k in order]
        for m, fs in faces.items():
            i = b.mi(m)
            for f in fs:
                b.f.append([base + k for k in f]); b.m.append(i); b.s.append(True)
    near.make("Terrain", c, recalc=False)
    far.make("NC_FarLand", c, recalc=False)
    b = B(3)
    b.box((8, -60, -5.2), (420, 100, 1), "sand", 0, .1)
    b.make("COL_Seabed", c)


# ---------------------------------------------------------------- forest
def far_pine(b, x, y, z, h, detail=True):
    """A cheap conifer with the same jagged skirts as the near ones."""
    r = b.r
    m = r.choice(("pine_a", "pine_b", "pine_c", "pine_c"))
    if detail:
        b.add([(x - .02 * h, y - .02 * h, z - 1), (x + .02 * h, y - .02 * h, z - 1), (x, y + .025 * h, z - 1), (x, y, z + h * .3)], [[0, 1, 3], [1, 2, 3], [2, 0, 3]], "bark")
    a0 = r.uniform(0, 6)
    n = 6 if detail else 5
    for t, (k0, k1, w) in enumerate(((.13, .60, .225), (.36, .82, .17), (.62, 1.03, .11))):
        vs = [(x, y, z + h * k1)]
        for j in range(n * 2):
            a = a0 + t + math.pi * j / n
            q = h * w * (r.uniform(.95, 1.15) if j % 2 == 0 else .66)
            vs.append((x + q * math.cos(a), y + q * math.sin(a), z + h * (k0 - (.035 if j % 2 == 0 else -.02))))
        k = n * 2
        b.add(vs, [[1 + j, 1 + (j + 1) % k, 0] for j in range(k)] + ([list(range(1, k + 1))[::-1]] if detail else []), m)


def forest(c, taken):
    """Trees on all the land that cannot be reached, thick beside the town and thinner towards the mountains."""
    r = random.Random(501)
    grid = {}

    def free(x, y, gap):
        i, j = math.floor(x / 14), math.floor(y / 14)
        for a in range(i - 1, i + 2):
            for q in range(j - 1, j + 2):
                for px, py in grid.get((a, q), ()):
                    if math.hypot(px - x, py - y) < gap:
                        return False
        grid.setdefault((i, j), []).append((x, y))
        return True
    for x, y in taken:
        free(x, y, 0)
    trees = Chunks("NC_FarForest", c, 90, 500)
    count = 0
    for want, x0, x1, y0, y1, gap, near, h0, h1 in ((760, -165, 128, -30, 175, 4.6, 4.5, 9, 17), (1000, -330, 190, -110, 300, 7.5, 60, 12, 20), (1100, -600, 440, -150, 500, 11, 150, 15, 25)):
        done = tries = 0
        while done < want and tries < want * 14:
            tries += 1
            x, y = r.uniform(x0, x1), r.uniform(y0, y1)
            if inside(x, y) or edge_gap(x, y) < near or (y < 58 and x > 90):
                continue
            z = land(x, y)
            if z < -.3 or x > 165 and head_height(x, y) > z - 1 or not free(x, y, gap):
                continue
            far_pine(trees.at(x, y), x, y, z - .3, r.uniform(h0, h1), near < 100)
            done += 1
        count += done
    trees.make()
    return count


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
    w, d, h = r.uniform(8, 11), r.uniform(7, 8.5), r.choice((4.5, 5, 7.5))
    L.house(b, x, y, z, w, d, h, r.choice(["house_cream", "white", "house_blue", "cedar", "house_cream"]), r.choice(["roof_red", "roof_grey", "roof_grey"]))


# ---------------------------------------------------------------- the bay and what lies beyond it
def isle(c, name, cx, cy, rx, ry, h, seed, trees, homes=0):
    """A wooded island: a mound with a rocky foot rather than a cut-out."""
    r = random.Random(seed)
    p = [r.uniform(0, 6) for _ in range(5)]

    def z(x, y):
        u, w = (x - cx) / rx, (y - cy) / ry
        a = math.atan2(w, u)
        d = math.hypot(u, w) * (1 + .12 * math.sin(a * 3 + p[0]) + .07 * math.sin(a * 5 + p[1]))
        k = max(0, 1 - d)
        return -5 + (h + 5) * (k ** .62) * (.78 + .22 * math.sin(u * 5 + p[2]) * math.cos(w * 3 + p[3])) + 1.2 * math.sin(u * 17 + p[4]) * k
    b = B(seed)
    nx, ny = 34, 16
    vs = [(cx + rx * 1.12 * (2 * i / nx - 1), cy + ry * 1.12 * (2 * j / ny - 1)) for j in range(ny + 1) for i in range(nx + 1)]
    vs = [(x, y, z(x, y)) for x, y in vs]
    for j in range(ny):
        for i in range(nx):
            q = [j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i]
            top = sum(vs[k][2] for k in q) / 4
            if max(vs[k][2] for k in q) > -4.6:
                b.add([vs[k] for k in q], [[0, 1, 2, 3]], "rock" if top < min(2.2, h * .16) else "hill_a", False)
    for _ in range(homes * 8):
        if homes == 0:
            break
        x, y = cx + r.uniform(-.7, .7) * rx, cy + r.uniform(.25, .75) * ry
        if 2 < z(x, y) < h * .5:
            homes -= 1
            far_house(b, x, y, z(x, y), r)
    done = tries = 0
    while done < trees and tries < trees * 12:
        tries += 1
        a, k = r.uniform(0, 6.283), math.sqrt(r.random())
        x, y = cx + rx * k * math.cos(a), cy + ry * k * math.sin(a)
        if z(x, y) > min(2.4, h * .2):
            done += 1
            far_pine(b, x, y, z(x, y) - .5, r.uniform(9, 15) if h < 20 else r.uniform(13, 21), h < 20)
    b.make("NC_FarIsle_" + name, c, recalc=False)
    return z


def peak(b, x, y, R, h, seed):
    """A mountain with ribs and gullies; the snow comes down further between the ribs."""
    r = random.Random(seed)
    n = 36
    ph = [r.uniform(0, 6.3) for _ in range(6)]
    prof = ((1.25, -.06), (1.0, .06), (.80, .19), (.62, .33), (.46, .49), (.32, .65), (.20, .80), (.09, .93))
    rings = []
    for k, (q, t) in enumerate(prof):
        ring = []
        for i in range(n):
            a = 2 * math.pi * i / n
            rib = .55 * math.sin(a * 5 + ph[0] + k * .22) + .35 * math.sin(a * 9 + ph[1] - k * .3) + (.35 if i % 2 else -.35)
            wide = q * R * (1 + .10 * rib + .08 * math.sin(a * 2 + ph[2])) * r.uniform(.97, 1.03)
            up = h * t * (1 + .13 * rib * (1 - t) + r.uniform(-.02, .02))
            ring.append((x + wide * math.cos(a), y + wide * math.sin(a), max(up, -4) if t > 0 else -9))
        rings.append(ring)
    for lo, hi in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            for tri in ((lo[i], lo[j], hi[j]), (lo[i], hi[j], hi[i])):
                z = sum(p[2] for p in tri) / 3
                m = "snow" if z > h * (.56 + .10 * math.sin(i * 1.7 + ph[3]) + .05 * math.sin(i * 3.1)) else "hill_a" if z < h * .17 else "mountain"
                b.add(list(tri), [[0, 1, 2]], m)
    b.add(rings[-1] + [(x, y, h)], [[i, (i + 1) % n, n] for i in range(n)], "snow")


def head_shore(y):
    return 182 + max(0, -y) * .95 + 9 * math.sin(y * .045)


def head_height(x, y):
    d = x - head_shore(y)
    top = 52 * smooth(-260, 60, y) + 14
    h = -7 + top * smooth(-6, 170, d) + 8 * smooth(-6, 10, d)
    return h + (5 * math.sin(x * .045 + y * .03) + 3.5 * math.sin(y * .083)) * smooth(10, 70, d)


def headland(c):
    """Wooded far shore that closes the view east along Main Street: hills, a hillside town and a conifer skyline."""
    r = random.Random(23)
    b = B(95)
    st = 13
    xs, ys = [163 + st * i for i in range(33)], [-320 + st * i for i in range(56)]
    vs = [(x, y, head_height(x, y)) for y in ys for x in xs]
    n = len(xs)
    for j in range(len(ys) - 1):
        for i in range(n - 1):
            q = [j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i]
            if max(vs[k][2] for k in q) > -6.5:
                b.add([vs[k] for k in q], [[0, 1, 2, 3]], "hill_a", False)
    for y in [-300 + 4.5 * i for i in range(130)]:
        for k in range(2):
            rock(b, head_shore(y) + r.uniform(-1, 3) + k * 2, y + r.uniform(-2, 2), SEA + .3 + k * .8, r.uniform(1.2, 2.6), r.choice(("rock", "rock", "rock_dark")))
    b.make("NC_FarHeadland", c, recalc=False)
    b = B(96)
    town = []
    for _ in range(700):
        y = r.uniform(-170, 190)
        x = head_shore(y) + r.uniform(9, 95)
        if len(town) < 48 and all(math.hypot(x - a, y - q) > 13 for a, q in town):
            town.append((x, y))
            w, dp, h = r.uniform(8, 12), r.uniform(7, 9), r.choice((5, 6, 8.5))
            z = head_height(x, y)
            b.box((x, y, z + h / 2 - 1), (dp, w, h + 2), r.choice(["house_cream", "white", "house_blue", "cedar", "house_cream"]), 0, .05)
            b.prism([(y - w / 2 - .5, z + h - .1), (y + w / 2 + .5, z + h - .1), (y, z + h + w * .32)], x - dp / 2 - .5, x + dp / 2 + .5, r.choice(["roof_grey", "roof_red", "roof_grey"]))
            for i in (-1, 0, 1):                                 # windows face the town
                b.box((x - dp / 2 - .05, y + i * w * .29, z + h * .58), (.2, w * .17, h * .28), pane(x, y + i * w, z), 0, .01)
    b.make("NC_FarHeadlandTown", c)
    trees = Chunks("NC_FarHeadlandPines", c, 130, 97)
    placed = 0
    while placed < 1150:
        y = r.uniform(-300, 390)
        x = head_shore(y) + r.uniform(5, 215) * r.uniform(.6, 1)
        if any(math.hypot(x - a, y - q) < 8 for a, q in town):
            continue
        placed += 1
        far_pine(trees.at(x, y), x, y, head_height(x, y) - .5, r.uniform(12, 22), False)
    trees.make()


def horizon(c):
    headland(c)
    b = B(92)
    for p in ((430, 470, 180, 185, 1), (215, 590, 180, 150, 2), (-60, 560, 210, 150, 7), (-420, 420, 200, 138, 3), (-600, 160, 190, 112, 8), (-640, -140, 170, 84, 9),
              (640, -330, 170, 130, 4), (-70, -640, 190, 126, 5), (210, -720, 190, 96, 6), (-420, -560, 170, 88, 10)):
        peak(b, *p)
    b.make("NC_FarPeaks", c, recalc=False)
    isle(c, "West", -245, -330, 120, 46, 40, 21, 210, 5)
    isle(c, "Middle", 20, -440, 215, 58, 52, 22, 330, 6)
    isle(c, "East", 330, -430, 160, 60, 46, 23, 260, 4)
    isle(c, "Cape", 520, -300, 150, 80, 44, 24, 200)
    isle(c, "Rock", -118, -128, 15, 9, 5.5, 25, 9)
    z = isle(c, "Light", 42, -152, 30, 15, 6.5, 26, 16)
    # lighthouse
    b = B(93)
    x, y = 36, -150
    g = z(x, y) - .4
    b.cyl((x, y, g - 1), (x, y, g + 1), 3.6, 3.3, "rock", 14)
    for i in range(5):
        k0, k1 = i / 5, (i + 1) / 5
        b.cyl((x, y, g + 1 + 15 * k0), (x, y, g + 1 + 15 * k1), 2.5 - 1.0 * k0, 2.5 - 1.0 * k1, "white" if i % 2 == 0 else "plastic_red", 16)
    b.cyl((x, y, g + 16), (x, y, g + 16.4), 2.3, None, "black_metal", 16)
    b.cyl((x, y, g + 16.4), (x, y, g + 18.4), 1.15, None, "lamp_white", 12)
    for i in range(8):
        a = i * math.pi / 4
        b.cyl((x + 1.2 * math.cos(a), y + 1.2 * math.sin(a), g + 16.4), (x + 1.2 * math.cos(a), y + 1.2 * math.sin(a), g + 18.4), .07, None, "black_metal", 5)
    b.cyl((x, y, g + 18.4), (x, y, g + 20.2), 1.7, .1, "plastic_red", 14)
    L.house(b, x + 9, y + 1, z(x + 9, y + 1) - .3, 7, 6, 3.6, "white", "roof_red")
    b.make("NC_FarLighthouse", c)


def clouds(c):
    """Heaped summer clouds with a level base. They drift round the town."""
    r = random.Random(12)
    b = B(94)
    for i in range(13):
        a = 2 * math.pi * i / 13 + r.uniform(-.15, .15)
        R = r.uniform(400, 560)
        z, s = r.uniform(120, 215), r.uniform(.8, 1.5)
        x, y = R * math.cos(a), R * math.sin(a)
        n = r.randint(9, 13)
        for j in range(n):
            t = 2 * j / (n - 1) - 1
            tall = (1 - abs(t) ** 1.7) * r.uniform(.7, 1.1)
            q = V((14 + 9 * tall, 12 + 7 * tall, 7 + 14 * tall)) * s
            side = r.uniform(-9, 9) * s
            start = len(b.v)
            b.ball((x - math.sin(a) * t * 46 * s + math.cos(a) * side, y + math.cos(a) * t * 46 * s + math.sin(a) * side, z + q.z * .35), q, "cloud", 14, 9)
            for v in b.v[start:]:
                if v.z < z:
                    v.z = z - (z - v.z) * .10
    b.make("NC_Clouds", c, recalc=False)


def motorboat(seed, L0, hull, top="white"):
    b = B(seed)
    n = 9
    vs, fs = [], []
    for i in range(n):
        t = i / (n - 1)
        w = L0 * .17 * min(1, (1.03 - t) * 2.6) ** .55
        y, up = -L0 / 2 + L0 * t, .72 + .42 * t * t
        vs += [(-w, y, up), (-w * .82, y, .05), (0, y, -.40 + .5 * t ** 3), (w * .82, y, .05), (w, y, up)]
    for i in range(n - 1):
        for j in range(5):
            a, k = i * 5 + j, i * 5 + (j + 1) % 5
            fs.append([a, k, k + 5, a + 5])
    fs += [[4, 3, 2, 1, 0], [len(vs) - 5 + j for j in range(5)]]
    b.add(vs, fs, hull)
    b.box((0, L0 * .06, 1.18), (L0 * .22, L0 * .30, .72), top, 0, .1)
    b.box((0, L0 * .07, 1.45), (L0 * .226, L0 * .26, .30), "glass_dark", 0, .04)
    b.box((0, L0 * .04, 1.86), (L0 * .25, L0 * .36, .10), top, 0, .04)
    b.box((0, -L0 * .30, .92), (L0 * .24, L0 * .10, .26), "awning_red", 0, .05)
    b.box((0, -L0 * .52, .55), (.40, .34, 1.0), "black_metal", 0, .08)
    b.cyl((0, L0 * .02, 1.9), (0, -L0 * .03, 2.9), .025, None, "steel", 5)
    for s in (-1, 1):
        b.cyl((s * L0 * .172, -L0 * .4, .62), (s * L0 * .172, L0 * .12, .66), .07, None, "white", 6)
    return b


def rowboat(seed, hull):
    b = B(seed)
    for s in (-1, 1):
        b.prism([(-1.7, .42), (1.5, .48), (1.9, .62), (1.3, .0), (-1.6, -.05)], s * .62 - .04, s * .62 + .04, hull)
    b.prism([(-1.65, -.06), (1.35, -.06), (1.45, .06), (-1.65, .06)], -.62, .62, "timber")
    b.box((0, -1.68, .2), (1.3, .08, .5), hull, 0, .02)
    b.prism([(-.66, 1.45), (.66, 1.45), (0, 2.2)], -.05, .62, hull, 'z')
    for y in (-.8, .5):
        b.box((0, y, .34), (1.2, .28, .06), "timber_light", 0, .02)
    b.cyl((-1.1, -.2, .5), (.9, .6, .52), .03, None, "timber_light", 6)
    return b


def ferry(b):
    """Green and white harbour ferry, bow towards +Y."""
    hull = [(-6, -20), (6, -20), (7, -12), (7, 12), (4.4, 19), (0, 22), (-4.4, 19), (-7, 12), (-7, -12)]
    b.prism(hull, -.6, 2.2, "cart_green", 'z')
    b.prism([(x * 1.02, y * 1.01) for x, y in hull], 2.0, 2.5, "white", 'z')
    b.box((0, -.5, 4.2), (12.4, 33, 3.6), "white", 0, .2)
    b.box((0, -.5, 4.4), (12.6, 29, 1.2), "window_lit_a", 0, .05)
    b.box((0, -.5, 6.2), (13.4, 35, .3), "cart_green", 0, .05)
    b.box((0, -.5, 7.6), (10.4, 26, 2.6), "white", 0, .2)
    b.box((0, -.5, 7.9), (10.6, 23, .9), "window_lit_b", 0, .05)
    b.box((0, -.5, 9.0), (11.2, 27, .25), "cart_green", 0, .05)
    b.box((0, 9, 10.2), (6, 4, 2.2), "white", 0, .15)
    b.box((0, 9.1, 10.5), (6.2, 4.1, .9), "window_lit_a", 0, .05)
    b.box((0, 9, 11.4), (6.6, 4.6, .2), "cart_green", 0, .05)
    b.cyl((0, -5, 9), (0, -5.6, 13), 1.5, 1.3, "cart_green", 14)
    b.cyl((0, -5.45, 12), (0, -5.6, 13.05), 1.36, 1.32, "white", 14)
    for x in (-4.6, 4.6):
        for y in (-11, -6, 0, 5):
            b.ball((x, y, 9.5), (.45, 1.5, .45), "plastic_red", 8, 6)
    b.cyl((0, 13, 9), (0, 13, 15), .1, None, "white", 6)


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
    b = B(600)
    ferry(b)
    b.make("NC_Craft_Ferry", c)
    motorboat(601, 7.5, "plastic_red").make("NC_Craft_Motor", c)
    for i, hull in enumerate(("hull_white", "hull_blue")):
        s = L.boat(602 + i, 10.5, hull)
        # under sail
        for tri in (((.03, .4, 2.3), (.75, -3.9, 2.3), (.03, .35, 11.8)), ((0, .8, 11.2), (.6, .9, 1.7), (0, 5.0, 1.35))):
            s.add(list(tri), [[0, 1, 2], [2, 1, 0]], "sail" if i else "white")
        s.make("NC_Craft_Sail%d" % i, c)
    boats = [(-35.4, -33.5, 0, "motor", "hull_blue"), (-45.2, -17.5, math.pi, "motor", "hull_white"), (-3.2, -16.8, math.pi, "motor", "plastic_red"), (7.0, -33.0, 0, "motor", "hull_white"),
             (49.0, -34.0, 0, "motor", "cart_green"), (39.2, -15.8, 0, "motor", "hull_white"), (-37.6, -14.6, .1, "row", "plastic_red"), (4.6, -13.8, .05, "row", "awning_yellow"),
             (46.6, -14.4, -.1, "row", "shop_blue"), (-1.0, -36.0, math.pi, "row", "cart_green"), (-68, -30, .5, "sail", "hull_white"), (-82, -52, .7, "motor", "hull_blue"),
             (88, -28, 2.7, "sail", "hull_blue"), (104, -20, 1.6, "motor", "plastic_red"), (116, -58, 2.2, "sail", "hull_white"), (-12, -53, 1.0, "sail", "hull_blue"), (52, -72, 2.4, "sail", "hull_white")]
    for i, (x, y, rz, kind, hull) in enumerate(boats):
        s = motorboat(620 + i, 6.4, hull) if kind == "motor" else rowboat(620 + i, hull) if kind == "row" else L.boat(620 + i, 9 + i % 3, hull)
        o = s.make("NC_Float_%d" % i, c)
        o.location, o.rotation_euler = (x, y, SEA + (.42 if kind != "row" else .10)), (0, 0, rz)
    for i, (x, y) in enumerate(((-20, -44), (20, -44), (60, -40), (-60, -44), (92, -44), (-58, -18), (22, -19), (64, -17))):
        s = B(640 + i)
        m = "plastic_red" if i % 2 else "cart_green"
        s.cyl((0, 0, -.5), (0, 0, .35), .55, .48, m, 12)
        s.cyl((0, 0, .35), (0, 0, 1.35), .30, .10, m, 10)
        s.cyl((0, 0, .75), (0, 0, .92), .215, .185, "white", 10)
        s.ball((0, 0, 1.45), .12, "lamp_white", 8, 6)
        o = s.make("NC_Float_Buoy%d" % i, c)
        o.location = (x, y, SEA)


# ---------------------------------------------------------------- the edge of the play area
def rock(b, x, y, z, s, m="rock"):
    b.ball((x, y, z), V((s * b.r.uniform(.8, 1.25), s * b.r.uniform(.8, 1.25), s * b.r.uniform(.6, .95))), m, 8, 6, .14, False)


def fence_line(b, pts, kind):
    """A fence that follows the ground. kinds: log, stone, mesh, picket."""
    step = {"log": 2.6, "stone": 1.3, "mesh": 2.5, "picket": 2.4}[kind]
    p = [(x, y, land(x, y) - .06) for x, y, a, o in along(pts, step)] + [(*pts[-1], land(*pts[-1]) - .06)]
    for i, (x, y, z) in enumerate(p):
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
    b.leaves((x, y, z + s * .42), (s, s * b.r.uniform(.8, 1.1), s * b.r.uniform(.72, .95)), tufts, m or LEAF, s * .62)
    for _ in range(bloom):
        a, k = b.r.uniform(0, 6.28), b.r.uniform(.2, .95)
        b.ball((x + s * k * math.cos(a), y + s * k * math.sin(a), z + s * (.42 + .82 * math.sqrt(1 - k * k * .9))), s * .10, b.r.choice(FLOWERS), 6, 4, 0, False)


def edge(c, pines, placed):
    """Fences and quays on the edge of the play area, with a thicket close behind them. Returns the trees it added."""
    r = random.Random(31)
    for i, p in enumerate(EDGE):
        empty("EDGE_%03d" % i, (*p, 0), c)
    b = B(700)
    fence_line(b, [(121.4, 45.4), (97.2, 45.6)], "mesh")
    fence_line(b, [(97, 46), (97, 60), (84, 77), (-16, 77)], "stone")
    fence_line(b, EDGE[6:16], "log")
    fence_line(b, EDGE[15:19], "stone")
    b.make("EdgeFences", c)
    # quay round the marina yard
    b = B(701)
    L.rail(b, (93.4, -8.3), (121, -8.3), .02, 2.0, 1.05, 3)
    L.rail(b, (121, -8.3), (121, 45.4), .02, 2.0, 1.05, 3)
    b.box((107.2, -8.6, -.9), (28.4, .7, 1.9), "concrete_dark", 0, .06)
    b.box((121.3, 18.4, -.9), (.7, 54.6, 1.9), "concrete_dark", 0, .06)
    b.make("Quay", c)
    b = B(702)
    for x, y, a, o in along([(94, -9.6), (122.6, -9.6), (122.6, 60)], 1.5):
        for k in range(2):
            rock(b, x + o[0] * (k * 1.3 + r.uniform(.2, .8)), y + o[1] * (k * 1.3 + r.uniform(.2, .8)), -.9 - k * .6 + r.uniform(-.2, .2), r.uniform(.6, 1.05), r.choice(("rock", "rock", "rock_dark")))
    for x in [-78 - 1.7 * i for i in range(60)]:
        y = shore_south(x)
        for k in range(2):
            rock(b, x + r.uniform(-.8, .8), y - .4 - k * 1.6 + r.uniform(-.6, .6), -1.0 - k * .5, r.uniform(.45, 1.15), r.choice(("rock", "rock", "rock_dark")))
    for i in range(95):                                          # bigger ones further along the western shore
        x = -180 - 1.9 * i
        for k in range(2):
            rock(b, x + r.uniform(-1, 1), shore_south(x) + 2.5 - k * 3.2 + r.uniform(-1, 1), SEA + .7 - k * .5, r.uniform(1.3, 2.9), r.choice(("rock", "rock", "rock_dark")))
    b.make("NC_ShoreRocks", c)
    # thicket: shrubs shoulder to shoulder, then conifers of the near kind, then the forest takes over
    land_edge = EDGE[4:18]
    shrubs = Chunks("NC_FarShrubs", c, 45, 710)
    for x, y, a, o in along(land_edge, 2.1):
        for d0, d1, s0, s1 in ((1.2, 2.0, 1.0, 1.5), (3.0, 4.6, 1.3, 2.1)):
            d = r.uniform(d0, d1)
            px, py = x + o[0] * d + r.uniform(-.5, .5), y + o[1] * d + r.uniform(-.5, .5)
            if inside(px, py) or edge_gap(px, py) < .9:
                continue
            bush(shrubs.at(px, py), px, py, land(px, py) - .2, r.uniform(s0, s1), r.choice((LEAF, LEAF, ["leaf_c", "leaf_a"], ["pine_b", "leaf_c"])), 15, 4 if r.random() < .25 else 0)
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
    """Small rounded parked car or van; its nose points along rz."""
    ux, uy = math.cos(rz), math.sin(rz)

    def at(f, s):
        return x + ux * f - uy * s, y + uy * f + ux * s
    n, w, h = (4.6, 1.95, 1.0) if van else (3.7, 1.72, .72)
    b.box((*at(0, 0), z + .28 + h / 2), (n, w, h), m, rz, .16)
    b.box((*at(0, 0), z + .34), (n * 1.02, w * 1.03, .2), "black_metal", rz, .05)
    if van:
        b.box((*at(-.35, 0), z + 1.72), (3.7, 1.86, .98), m, rz, .18)
        b.box((*at(1.18, 0), z + 1.66), (.70, 1.62, .62), "glass_dark", rz, .08)
        b.box((*at(.85, 0), z + 1.66), (.7, 1.90, .52), "glass_dark", rz, .05)
        b.box((*at(-1.0, 0), z + 1.45), (1.9, 1.98, .34), "white", rz, .03)
    else:
        b.box((*at(-.2, 0), z + 1.28), (1.95, 1.50, .62), "glass_dark", rz, .16)
        b.box((*at(-.22, 0), z + 1.60), (1.6, 1.46, .12), m, rz, .05)
        for f in (-.24,):
            b.box((*at(f, 0), z + 1.28), (.12, 1.54, .62), m, rz, .02)
    for f in (-n * .31, n * .31):
        for s in (-1, 1):
            p, q = at(f, s * w * .36), at(f, s * w * .52)
            b.cyl((*p, z + .33), (*q, z + .33), .33, None, "tyre", 14)
            b.cyl((*q, z + .33), (*at(f, s * w * .535), z + .33), .18, None, "hub", 10)
    for s in (-1, 1):
        b.box((*at(n * .497, s * w * .33), z + .72), (.08, .30, .18), "lamp_white", rz, .03)
        b.box((*at(-n * .497, s * w * .35), z + .72), (.08, .24, .16), "lamp_red", rz, .03)


def bench(b, x, y, z, rz):
    c, s = math.cos(rz), math.sin(rz)
    for i in range(3):
        o = -.18 + i * .18
        b.box((x - s * o, y + c * o, z + .46), (1.8, .14, .05), "timber_light", rz, .015)
    for i in range(2):
        b.box((x - s * .32, y + c * .32, z + .66 + i * .2), (1.8, .05, .15), "timber_light", rz, .015)
    for k in (-.7, .7):
        b.box((x + c * k, y + s * k, z + .24), (.07, .5, .46), "black_metal", rz, .02)


def picnic(b, x, y, z, rz, cloth=None):
    c, s = math.cos(rz), math.sin(rz)
    b.box((x, y, z + .76), (1.9, .80, .07), "timber_light", rz, .02)
    if cloth:
        b.box((x, y, z + .80), (1.1, .84, .02), cloth, rz, .005)
    for o in (-.72, .72):
        b.box((x - s * o, y + c * o, z + .44), (1.9, .26, .06), "timber_light", rz, .02)
    for k in (-.65, .65):
        b.box((x + c * k, y + s * k, z + .40), (.09, 1.5, .08), "timber", rz, .01)
        b.box((x + c * k, y + s * k, z + .38), (.09, .5, .72), "timber", rz, .01)


def stall(b, x, y, z, rz, m, goods):
    """Market stall with a striped roof, open towards -Y before turning."""
    c, s = math.cos(rz), math.sin(rz)

    def at(u, w):
        return x + c * u - s * w, y + s * u + c * w
    b.box((*at(0, -.35), z + .48), (2.7, .9, .92), "timber_light", rz, .04)
    b.box((*at(0, -.35), z + .97), (2.9, 1.1, .07), "timber", rz, .02)
    for u in (-1.35, 1.35):
        for w in (-.95, .85):
            b.box((*at(u, w), z + 1.2), (.09, .09, 2.4), "timber", rz, .01)
    n = 6
    for i in range(n):
        u = -1.5 + 3.0 * (i + .5) / n
        b.box((*at(u, -.05), z + 2.52), (3.0 / n, 2.5, .07), m if i % 2 else "white", rz, .01, .20)
        b.box((*at(u, -1.27), z + 2.14), (3.0 / n, .05, .30), m if i % 2 else "white", rz, .01)
    for i in range(4):
        u = -1.02 + i * .68
        b.box((*at(u, -.42), z + 1.09), (.58, .72, .20), "crate", rz, .02)
        for _ in range(9):
            b.ball((*at(u + b.r.uniform(-.2, .2), -.42 + b.r.uniform(-.27, .27)), z + 1.20 + b.r.uniform(0, .05)), .075, goods[i % len(goods)], 7, 5)


def crates(b, x, y, z, n, s=.62):
    for i in range(n):
        k = i % 3
        b.box((x + (k % 2) * s * 1.12 + b.r.uniform(-.05, .05), y + (k // 2) * s * 1.1, z + s / 2 + (i // 3) * s), (s, s, s), b.r.choice(("crate", "crate", "timber_light", "plastic_blue")), b.r.uniform(-.15, .15), .03)


def pots(b, x, y, z, n):
    """Crab pots with rope and floats."""
    for i in range(n):
        px, py, pz = x + (i % 2) * .95 + b.r.uniform(-.06, .06), y + b.r.uniform(-.08, .08), z + (i // 2) * .46
        for h in (.03, .42):
            b.ring((px, py, pz + h), UP, .42, .025, "steel", 12, 5)
        for k in range(7):
            a = k * .9
            b.cyl((px + .42 * math.cos(a), py + .42 * math.sin(a), pz + .03), (px + .42 * math.cos(a), py + .42 * math.sin(a), pz + .42), .018, None, "steel", 4)
        b.cyl((px, py, pz + .02), (px, py, pz + .05), .40, None, "cart_green", 10)
    b.ball((x + .45, y - .55, z + .12), .13, "awning_red", 8, 6)
    b.ball((x + .72, y - .5, z + .12), .13, "white", 8, 6)
    b.ring((x + .1, y - .62, z + .05), UP, .22, .05, "timber_light", 14, 6)


def ring_buoy(b, x, y, z, ny=-1):
    b.ring((x, y, z), (0, 1, 0), .27, .075, "white", 16, 7)
    for i in range(4):
        a = i * math.pi / 2 + .78
        b.ball((x + .27 * math.cos(a), y, z + .27 * math.sin(a)), .092, "plastic_red", 7, 5)


def bunting(b, p, q, sag, step=.75):
    p, q = V(p), V(q)
    n = max(4, int((q - p).length / step))
    pts = [p.lerp(q, i / n) - UP * (sag * 4 * (i / n) * (1 - i / n)) for i in range(n + 1)]
    b.pipe(pts, .012, "white", 4)
    d = (q - p).normalized() * .20
    for i, m in enumerate(pts[1:-1]):
        t = [m - d, m + d, m - UP * .42]
        b.add([tuple(v) for v in t], [[0, 1, 2], [2, 1, 0]], ("plastic_red", "awning_yellow", "plastic_blue", "white", "cart_green")[i % 5])


def flower_bed(b, x, y, z, w, d, rz=0, n=26):
    b.box((x, y, z + .10), (w + .3, d + .3, .24), "curb", rz, .05)
    b.box((x, y, z + .18), (w, d, .16), "timber", rz, .03)
    c, s = math.cos(rz), math.sin(rz)
    for _ in range(n):
        u, v = b.r.uniform(-.46, .46) * w, b.r.uniform(-.46, .46) * d
        px, py = x + c * u - s * v, y + s * u + c * v
        for k in range(3):
            a = b.r.uniform(0, 6.28)
            b.tuft((px, py, z + .22), (math.cos(a) * .6, math.sin(a) * .6, 1), (math.cos(a), math.sin(a), .4), .34, .16, .08, b.r.choice(LEAF))
        b.ball((px, py, z + b.r.uniform(.48, .62)), b.r.uniform(.07, .11), b.r.choice(FLOWERS), 6, 4, 0, False)


def grass_clump(b, x, y, z, h, m=None):
    for k in range(5):
        a = b.r.uniform(0, 6.28)
        o, w = V((math.cos(a), math.sin(a), 0)), V((-math.sin(a), math.cos(a), 0)) * .05
        p = V((x, y, z)) + o * b.r.uniform(.02, .12)
        t = p + o * h * b.r.uniform(.25, .6) + UP * h * b.r.uniform(.75, 1.1)
        b.add([p - w, p + w, t], [[0, 1, 2], [2, 1, 0]], m or b.r.choice(("leaf_b", "leaf_a", "leaf_b", "grass")))


def fern(b, x, y, z, s):
    for k in range(8):
        a = k * .785 + b.r.uniform(-.2, .2)
        d = V((math.cos(a), math.sin(a), .75))
        b.leaf((x, y, z), V((x, y, z)) + V((d.x * s, d.y * s, s * .42)), (-d.x * .4, -d.y * .4, 1), s * .30, s * .12, "leaf_c", b.r.choice(("leaf_a", "leaf_b", "leaf_c")), .15)


# ---------------------------------------------------------------- the town
def town(c):
    r = random.Random(41)
    G = KERB + .03
    # --- west square: fountain, market, benches
    b = B(800)
    fx, fy = -54.6, 19.5
    b.cyl((fx, fy, 0), (fx, fy, .17), 4.7, None, "curb", 28, False)
    b.cyl((fx, fy, .16), (fx, fy, .20), 4.4, None, "brick", 28, False)
    n = 24
    for i in range(n):
        a = 2 * math.pi * (i + .5) / n
        b.box((fx + 2.9 * math.cos(a), fy + 2.9 * math.sin(a), .48), (.46, .80, .62), "concrete", a, .05)
        b.box((fx + 2.9 * math.cos(a), fy + 2.9 * math.sin(a), .82), (.60, .82, .10), "curb", a, .03)
    b.cyl((fx, fy, .2), (fx, fy, .30), 2.8, None, "shop_blue", 24, False)
    b.cyl((fx, fy, .3), (fx, fy, 1.5), .42, .30, "concrete", 14)
    b.cyl((fx, fy, 1.45), (fx, fy, 1.75), .35, 1.25, "curb", 20)
    b.cyl((fx, fy, 1.75), (fx, fy, 2.5), .20, .15, "concrete", 12)
    # a bronze salmon leaping out of the bowl
    for t in range(9):
        k = t / 8
        p = V((fx - .55 + 1.25 * k, fy, 2.35 + 1.05 * math.sin(k * 2.2)))
        b.ball(p, V((.26, .16, .24)) * (math.sin(.5 + 2.4 * k) * 1.05), "awning_yellow", 9, 7)
    b.prism([(fx - .55, 2.40), (fx - 1.10, 2.72), (fx - .92, 2.32), (fx - 1.12, 1.98)], fy - .05, fy + .05, "awning_yellow", 'y')
    b.prism([(fx + .05, 3.45), (fx + .42, 3.62), (fx + .40, 3.35)], fy - .04, fy + .04, "awning_yellow", 'y')
    b.make("Fountain", c)
    w = B(801)
    w.cyl((fx, fy, .30), (fx, fy, .70), 2.72, None, "water", 28, False)
    w.f, w.m, w.s = w.f[-1:], w.m[-1:], w.s[-1:]
    w.make("NC_PoolFountain", c, recalc=False)
    empty("MARK_fountain", (fx, fy, 3.2), c)
    empty("MARK_fountainrim", (fx, fy, 1.72), c)
    b = B(802)
    for a in (.4, 1.5, 2.7, 3.9, 5.1):
        bench(b, fx + 6.0 * math.cos(a), fy + 6.0 * math.sin(a), G - .03, a - math.pi / 2)
    for a in (-.1, 2.1, 3.3, 4.5):
        x, y = fx + 6.3 * math.cos(a), fy + 6.3 * math.sin(a)
        flower_bed(b, x, y, KERB, 2.3, 1.0, a + math.pi / 2, 16)
    for x, y, rz, m, goods in ((-63.3, 26.4, math.pi / 2, "awning_red", ("apple", "flower_yellow", "awning_yellow")), (-54.5, 30.0, 0, "cart_green", ("leaf_b", "awning_yellow", "apple")),
                               (-50.0, 30.0, 0, "awning_yellow", ("flower_pink", "flower_white", "flower_yellow")), (-63.3, 14.6, math.pi / 2, "awning_blue", ("banana", "apple", "leaf_a"))):
        stall(b, x, y, KERB, rz, m, goods)
        crates(b, x + (1.9 if rz == 0 else -.2), y + (.3 if rz == 0 else 2.0), KERB, 4, .5)
    b.make("WestSquare", c)
    b = B(803)
    for p, q in (((-62.0, 13, 3.6), (-55, 27, 3.9)), ((-47.0, 12, 4.4), (-55, 27, 3.9)), ((-62, 28, 3.4), (-55, 27, 3.9))):
        bunting(b, p, q, .5)
    b.cyl((-55, 27, 0), (-55, 27, 4.0), .06, None, "white", 7)
    b.cyl((-62, 12.8, 0), (-62, 12.8, 3.7), .06, None, "white", 7)
    b.cyl((-62, 28.2, 0), (-62, 28.2, 3.5), .06, None, "white", 7)
    for i, x in enumerate((-54, -32, -11, 13, 35)):
        bunting(b, (x, -5.0, 4.35), ((-32, -11, 13, 35, 62)[i], -5.0, 4.35), 1.0, .85)
    b.make("NC_Bunting", c)

    # --- town green in the east half: lawn, path, bandstand, playground
    b = B(810)
    b.box((66, 24, .07), (27, 22.5, .26), "grass", 0, .06)
    for s in (-1, 1):
        b.box((66 + s * 13.55, 24, .12), (.22, 22.9, .30), "curb", 0, .04)
        b.box((66, 24 + s * 11.3, .12), (27.3, .22, .30), "curb", 0, .04)
    b.strip([(52.6, 17.8), (58, 18.6), (63.5, 18), (68, 20), (72, 24.5), (75.5, 26.6), (79.6, 27)], 1.0, .215, "paving")
    b.strip([(68, 12.8), (67.8, 16), (68, 20)], .9, .213, "paving")
    b.make("Green", c)
    b = B(811)
    bx, by, z = 74.5, 30.8, .2
    b.cyl((bx, by, z - .1), (bx, by, z + .55), 3.0, 2.9, "brick", 8, False)
    b.cyl((bx, by, z + .55), (bx, by, z + .65), 3.05, None, "deck", 8, False)
    for i in range(8):
        a = i * math.pi / 4
        p, q = (bx + 2.65 * math.cos(a), by + 2.65 * math.sin(a)), (bx + 2.65 * math.cos(a + math.pi / 4), by + 2.65 * math.sin(a + math.pi / 4))
        b.cyl((*p, z + .6), (*p, z + 3.2), .09, None, "white", 8)
        if i not in (4, 5):
            L.rail(b, p, q, z + .62, 1.0, .75, 2, "white", "white")
    b.cyl((bx, by, z + 3.15), (bx, by, z + 3.35), 3.2, None, "white", 8, False)
    b.cyl((bx, by, z + 3.35), (bx, by, z + 5.0), 3.35, .35, "roof_red", 8, False)
    b.ball((bx, by, z + 5.15), .24, "awning_yellow", 8, 6)
    b.box((bx - 2.85, by - 1.2, z + .2), (.7, 1.6, .36), "brick", .4, .03)
    b.make("Bandstand", c)
    b = B(812)
    # swings
    sx, sy = 56.8, 27.6
    for s in (-2.2, 2.2):
        for k in (-.9, .9):
            b.cyl((sx + s, sy + k, .2), (sx + s, sy, 2.9), .07, None, "plastic_red", 8)
    b.cyl((sx - 2.4, sy, 2.9), (sx + 2.4, sy, 2.9), .07, None, "plastic_yellow", 8)
    for k in (-1.05, 1.05):
        for e in (-.24, .24):
            b.cyl((sx + k + e, sy, 2.9), (sx + k + e, sy, .85), .015, None, "steel", 4)
        b.box((sx + k, sy, .82), (.62, .26, .06), "plastic_blue", 0, .02)
    # slide
    x, y = 63.4, 27.6
    for s in (-.45, .45):
        b.cyl((x + s, y + 1.3, .2), (x + s, y + 1.3, 2.7), .05, None, "plastic_yellow", 7)
        b.cyl((x + s, y + 2.1, .2), (x + s, y + 1.3, 1.85), .05, None, "plastic_yellow", 7)
    for i in range(5):
        b.cyl((x - .45, y + 2.03 - i * .15, .48 + i * .32), (x + .45, y + 2.03 - i * .15, .48 + i * .32), .035, None, "plastic_yellow", 6)
    b.box((x, y + 1.0, 1.82), (1.0, .8, .08), "plastic_blue", 0, .02)
    b.prism([(y + .7, 1.86), (y + .7, 1.78), (y - 1.6, .38), (y - 2.4, .32), (y - 2.4, .40), (y - 1.55, .47)], x - .42, x + .42, "plastic_red")
    for s in (-.45, .45):
        b.prism([(y + .7, 2.12), (y + .7, 1.78), (y - 1.6, .38), (y - 2.4, .32), (y - 2.4, .58), (y - 1.55, .70)], x + s - .03, x + s + .03, "plastic_blue")
    # spring horses and sandpit
    b.cyl((59.6, 31.6, .1), (59.6, 31.6, .34), 1.7, None, "timber_light", 10, False)
    b.cyl((59.6, 31.6, .34), (59.6, 31.6, .37), 1.52, None, "sand", 10, False)
    b.ball((59.9, 31.4, .37), (.4, .4, .3), "sand", 8, 6)
    for x, y, m in ((66.6, 30.6, "plastic_blue"), (68.2, 32.2, "plastic_yellow")):
        b.cyl((x, y, .2), (x, y, .62), .14, None, "black_metal", 8)
        b.ball((x, y, .78), (.44, .17, .20), m, 9, 6)
        b.ball((x + .40, y, 1.06), (.17, .11, .15), m, 8, 6)
        b.cyl((x + .24, y - .24, 1.04), (x + .24, y + .24, 1.04), .03, None, "white", 6)
    picnic(b, 59.0, 21.6, .2, .3, "awning_red")
    picnic(b, 68.8, 15.2, .2, -.4, "awning_blue")
    picnic(b, 76.6, 20.6, .2, 1.2)
    bench(b, 63.2, 20.2, .2, 0)
    bench(b, 72.6, 27.4, .2, .8)
    b.make("GreenThings", c)
    b = B(813)
    for x, y in ((53.4, 34.2), (56.5, 34.4), (78.4, 14.0), (78.2, 17.2), (53.6, 14.0), (70.6, 34.3), (62.8, 13.8)):
        bush(b, x, y, .2, b.r.uniform(.55, .85), None, 26, 9)
    for x, y, w, d in ((60.5, 13.6, 3, 1), (74, 13.6, 3.2, 1), (66, 33.6, 3.4, 1)):
        flower_bed(b, x, y, .14, w, d, 0, 24)
    b.make("NC_GreenPlants", c)

    # --- lane behind the shops
    b = B(820)
    for x, m in ((-21.6, "cart_green"), (21.4, "plastic_blue")):
        b.box((x, 25.2, .80), (2.3, 1.2, 1.15), m, 0, .06)
        b.box((x, 25.2, 1.42), (2.4, 1.3, .10), "black_metal", 0, .03, -.12)
        for s in (-.9, .9):
            b.cyl((x + s, 24.8, .24), (x + s, 25.5, .24), .1, None, "tyre", 8)
    crates(b, -42.6, 25.2, KERB, 6); crates(b, -14.6, 24.9, KERB, 4); crates(b, 13.6, 24.8, KERB, 7); crates(b, 33.0, 25.0, KERB, 5)
    for x in (-30.8, 9.6, 45.8):                             # bins
        for i, m in enumerate(("cart_green", "plastic_blue", "awning_yellow")):
            b.box((x + i * .72, 24.95, .70), (.58, .62, 1.0), m, 0, .05)
            b.box((x + i * .72, 24.92, 1.24), (.62, .70, .09), "black_metal", 0, .03)
    car(b, 7.4, 27.0, KERB, 0, "white", True)
    car(b, 51.5, 31.2, KERB, math.pi, "shop_blue", True)
    for i, x in enumerate((-45, -11, 27)):                   # stacked timber, kegs, bicycles
        for j in range(5):
            b.cyl((x + (j % 3) * .52 + (j // 3) * .26, 31.6, .42 + (j // 3) * .46), (x + (j % 3) * .52 + (j // 3) * .26, 32.2, .42 + (j // 3) * .46), .25, None, ("steel", "timber_light", "steel")[i], 12)
    for x, m in ((-33.5, "plastic_red"), (-32.7, "plastic_blue"), (16.6, "awning_yellow")):
        for d in (-.5, .5):
            b.ring((x, 31.9 + d, .50), (1, 0, 0), .33, .025, "tyre", 16, 5)
        b.pipe([(x, 31.4, .5), (x, 31.75, .92), (x, 32.25, .92), (x, 32.4, .5), (x, 31.85, .5), (x, 31.75, .92)], .022, m, 6)
        b.cyl((x - .24, 32.3, 1.1), (x + .24, 32.3, 1.1), .02, None, "black_metal", 6)
        b.box((x, 31.72, 1.02), (.12, .24, .06), "black_metal", 0, .02)
    b.make("BackLane", c)
    b = B(821)
    cloth = ("white", "shirt_teal", "shirt_yellow", "shirt_pink", "denim", "awning_red")
    for i, (x0, x1, y0, y1) in enumerate(((-49, -44.6, 42.4, 43.2), (-33.0, -27.4, 40.4, 41.0), (-15.6, -9.8, 42.0, 41.2), (2.4, 8.6, 41.6, 41.6), (20.0, 26.4, 40.6, 41.6), (38.6, 45.6, 41.4, 41.0))):
        if i % 2:                                            # washing on the line
            a, q = V((x0, y0, 2.0)), V((x1, y1, 2.0))
            for p in (a, q):
                b.cyl((p.x, p.y, .1), p, .05, None, "timber", 6)
            b.cyl(a, q, .012, None, "white", 4)
            for k in range(6):
                p = a.lerp(q, (k + .7) / 7)
                h = b.r.uniform(.55, .95)
                b.box((p.x, p.y, 2.0 - h / 2), (.55, .03, h), b.r.choice(cloth), math.atan2(q.y - a.y, q.x - a.x), .01)
        else:                                                # vegetable beds and a shed
            for k in range(2):
                x = x0 + .9 + k * 2.4
                b.box((x, y0 - .4, .28), (1.8, 3.0, .24), "timber", 0, .03)
                b.box((x, y0 - .4, .36), (1.6, 2.8, .16), "dirt", 0, .02)
                for u in range(3):
                    for v in range(5):
                        b.leaves((x - .52 + u * .52, y0 - 1.5 + v * .56, .55), (.20, .20, .16), 7, LEAF, .22, "leaf_c")
                        if b.r.random() < .4:
                            b.ball((x - .40 + u * .52, y0 - 1.42 + v * .56, .58), .09, b.r.choice(("apple", "awning_yellow", "cone_orange")), 7, 5)
            sx2 = (x0 + x1) / 2 + .2
            b.box((sx2, 46.4, 1.15), (2.2, 1.9, 2.0), "cedar", 0, .04)
            b.prism([(sx2 - 1.35, 2.1), (sx2 + 1.35, 2.1), (sx2, 2.95)], 45.2, 47.6, "roof_grey", 'y')
            b.box((sx2, 45.42, .95), (.8, .06, 1.6), "timber", 0, .02)
    b.make("Gardens", c)

    # --- homes on the back street: drives, front gardens, cars
    b = B(830)
    p = B(831)
    colours = ("plastic_red", "shop_blue", "awning_yellow", "cart_green", "white")
    for i, x in enumerate((-60, -30, 4, 38, 66)):
        yb = 67 + (i % 2) * 2
        front = yb - 4
        dx = x + 8.4
        b.prism([(dx - 1.5, 60.8), (dx + 1.5, 60.8), (dx + 1.5, 71), (dx - 1.5, 71)], -.3, .10, "concrete", 'z')
        b.prism([(x - .8, 60.8), (x + .8, 60.8), (x + .8, front), (x - .8, front)], -.3, .11, "paving", 'z')
        car(b, dx, 65.6 + (i % 2), .10, -math.pi / 2, colours[i])
        for x0, x1 in ((x - 9, x - 1.1), (x + 1.1, x + 6.6)):
            fence_line(b, [(x0, 61.6), (x1, 61.6)], "picket")
        b.box((x + 1.5, 61.3, .72), (.09, .09, 1.2), "timber", 0, .01)
        b.box((x + 1.5, 61.25, 1.38), (.28, .52, .30), colours[(i + 2) % 5], 0, .08)
        for k in range(6):
            bush(p, x + (-4.6 + k * 1.5 if k != 3 else -6.6), front - .7, ground(x, front) - .05, p.r.uniform(.42, .66), None, 18, 7 if k % 2 else 0)
        for k in range(3):
            flower_bed(p, x - 3.2 - k * 2.0, 62.6, .0, 1.3, .7, 0, 10)
        if i in (0, 2, 4):                                   # wood pile, trampoline, swing seat
            for j in range(12):
                b.cyl((x - 7.0 + (j % 4) * .34, 70.4, .55 + ground(x - 7, 70) + (j // 4) * .3), (x - 7.0 + (j % 4) * .34, 71.4, .55 + ground(x - 7, 70) + (j // 4) * .3), .16, None, "timber_light", 8)
        else:
            z = ground(x - 8, 69)
            b.ring((x - 8, 69, z + .8), UP, 1.5, .07, "plastic_blue", 20, 6)
            b.cyl((x - 8, 69, z + .77), (x - 8, 69, z + .81), 1.45, None, "tyre", 18, False)
            for k in range(5):
                a = k * 1.257
                b.cyl((x - 8 + 1.45 * math.cos(a), 69 + 1.45 * math.sin(a), z - .2), (x - 8 + 1.45 * math.cos(a), 69 + 1.45 * math.sin(a), z + .8), .04, None, "steel", 6)
    b.make("HomeGardens", c)
    p.make("NC_HomePlants", c)
    # poles and wires along the back street
    b, w = B(832), B(833)
    poles = [(-47, 61.0), (-14.5, 61.0), (20, 61.0), (52.5, 61.0), (80, 57.5)]
    for x, y in poles:
        b.cyl((x, y, -.3), (x, y, 7.6), .15, .11, "bark", 9)
        b.box((x, y, 7.0), (.12, 1.8, .12), "timber", 0, .02)
        b.cyl((x + .24, y + .1, 5.7), (x + .24, y + .1, 6.4), .2, None, "steel", 10)
        for s in (-.8, 0, .8):
            b.cyl((x, y + s, 7.05), (x, y + s, 7.22), .05, None, "white", 6)
    b.make("Poles", c)
    for p0, p1 in zip(poles, poles[1:]):
        for s in (-.8, 0, .8):
            a, q = V((p0[0], p0[1] + s, 7.22)), V((p1[0], p1[1] + s, 7.22))
            w.pipe([a.lerp(q, i / 8) - UP * (3.2 * (i / 8) * (1 - i / 8)) for i in range(9)], .016, "black_metal", 4)
    w.make("NC_Wires", c)


def waterfront(c):
    """Promenade, docks and the marina yard."""
    b = B(850)
    # ice-cream kiosk
    x, y, z = 8.5, -8.35, KERB
    b.box((x, y, z + .58), (2.7, 1.9, 1.16), "awning_red", 0, .06)
    b.box((x, y, z + 1.2), (2.9, 2.1, .08), "white", 0, .02)
    b.box((x, y - .5, z + 1.75), (2.5, .8, 1.1), "white", 0, .03)
    b.box((x, y + .97, z + .62), (2.0, .05, .62), "cream", 0, .03)
    for i, m in enumerate(("flower_pink", "white", "warm_wall", "sign_dark", "leaf_b")):       # cones on the front, tubs behind the counter
        u = x - .72 + i * .36
        b.cyl((u, y + 1.01, z + .42), (u, y + 1.01, z + .62), .02, .075, "cardboard", 8)
        b.ball((u, y + 1.01, z + .68), .085, m, 8, 6)
        b.cyl((u, y + .30, z + 1.24), (u, y + .30, z + 1.42), .13, None, m, 12)
    b.box((x - .55, y - .08, z + 1.86), (1.0, .05, .72), "sign_dark", 0, .02)
    for i in range(4):
        b.box((x - .62, y - .04, z + 2.10 - i * .15), (.62 - .1 * (i % 2), .03, .05), "white", 0, .005)
    b.box((x + .62, y - .06, z + 1.70), (.9, .08, .05), "timber_light", 0, .01)
    for i in range(4):
        b.cyl((x + .30 + i * .21, y - .02, z + 1.73), (x + .30 + i * .21, y - .02, z + 1.95), .07, None, ("awning_red", "awning_yellow", "shop_blue", "leaf_b")[i], 9)
    for u in (-1.28, 1.28):
        for v in (-.88, .88):
            b.box((x + u, y + v, z + 1.75), (.09, .09, 1.1), "white", 0, .01)
    for i in range(8):
        a, q = i * math.pi / 4 + math.pi / 8, (i + 1) * math.pi / 4 + math.pi / 8
        b.add([(x + 1.95 * math.cos(a), y + 1.45 * math.sin(a), z + 2.28), (x + 1.95 * math.cos(q), y + 1.45 * math.sin(q), z + 2.28), (x, y, z + 3.05), (x, y, z + 2.28)], [[0, 1, 2], [1, 0, 3], [1, 3, 2], [3, 0, 2]], "awning_red" if i % 2 else "white")
    b.cyl((x, y, z + 3.0), (x, y, z + 3.55), .10, .26, "cardboard", 10)
    for k, m in ((3.62, "flower_pink"), (3.86, "white"), (4.06, "warm_wall")):
        b.ball((x, y, z + k), .27 - (k - 3.62) * .25, m, 10, 7)
    # telescopes, lifebuoys, fishing gear
    for x in (-15.5, 27.5, 55):
        b.cyl((x, -9.15, .14), (x, -9.15, 1.15), .07, None, "black_metal", 8)
        b.cyl((x, -8.85, 1.24), (x, -9.65, 1.42), .13, .17, "shop_blue", 12)
    for x in (-60.5, -27.5, 17, 58.5, 81):
        b.box((x, -9.55, .95), (.12, .12, 1.7), "white", 0, .02)
        b.box((x, -9.50, 1.55), (.78, .06, .78), "awning_blue", 0, .03)
        ring_buoy(b, x, -9.43, 1.55)
    for x in (-49, 13.5, 40.5, 74):
        b.cyl((x, -9.35, .2), (x + .15, -11.6, 3.1), .025, .010, "timber_light", 5)
        b.cyl((x + .15, -11.6, 3.1), (x + .15, -11.7, -1.4), .005, None, "white", 3)
        b.cyl((x + .5, -9.2, .14), (x + .5, -9.2, .46), .17, .20, ("plastic_blue", "plastic_red")[int(x) % 2], 10)
    pots(b, -70.5, -8.6, KERB, 5); pots(b, 78, -8.7, KERB, 6); crates(b, -67.6, -8.9, KERB, 5, .55); crates(b, 84, -8.8, KERB, 7, .6)
    b.make("PromenadeThings", c)
    b = B(851)
    for i, x in enumerate((-40, 2, 44)):
        z = -.63
        crates(b, x - 1.0, -36.8, z, 4, .5); pots(b, x + .3, -35.4, z, 4); pots(b, x - 1.0, -29.6, z, 2)
        crates(b, x + .7, -21.4 - i, z, 3, .45)
        for y in (-16, -25.5, -31):
            for s in (-1.36, 1.36):
                b.box((x + s, y, z + .10), (.12, .34, .10), "steel", 0, .02)
                b.ring((x + s * .72, y + .4, z + .05), UP, .20, .045, "timber_light", 12, 5)
        b.box((x + 1.2, -12.9, z + .55), (.3, .3, 1.1), "white", 0, .04)
        b.box((x + 1.2, -12.9, z + 1.16), (.36, .36, .12), "lamp_white", 0, .03)
        ring_buoy(b, x + 1.25, -28.0, z + .85)
        b.box((x + 1.3, -28.0, z + .5), (.1, .1, 1.0), "white", 0, .02)
    b.make("DockThings", c)

    # --- marina yard
    b = B(860)
    for (x, y, zz, m, rz) in ((102.2, 43.2, 0, "plastic_red", 0), (109.0, 43.3, 0, "hull_blue", 0), (115.8, 43.2, 0, "cart_green", 0), (105.4, 43.3, 2.5, "awning_yellow", .03), (112.6, 43.2, 2.5, "steel", 0)):
        b.box((x, y, zz + 1.27), (6.1, 2.4, 2.45), m, rz, .05)
        for i in range(12):
            for s in (-1, 1):
                b.box((x - 2.7 + i * .49, y + s * 1.2, zz + 1.27), (.17, .09, 2.1), m, rz, .02)
    # forklift
    x, y = 108.6, 26.6
    b.box((x, y, .72), (1.9, 1.15, .72), "awning_yellow", 0, .1)
    b.box((x - .75, y, 1.1), (.5, 1.1, .5), "black_metal", 0, .08)
    for u in (-.25, .7):
        for s in (-.5, .5):
            b.box((x + u, y + s, 1.7), (.07, .07, 1.3), "black_metal", 0, .01)
    b.box((x + .2, y, 2.36), (1.15, 1.16, .07), "awning_yellow", 0, .02)
    for s in (-.36, .36):
        b.box((x + 1.05, y + s, 1.25), (.10, .10, 2.4), "steel", 0, .01)
        b.box((x + 1.65, y + s, .20), (1.2, .12, .06), "steel", 0, .01)
    for u in (-.6, .6):
        b.cyl((x + u, y - .62, .28), (x + u, y + .62, .28), .28, None, "tyre", 12)
    # pallets, drums, lockers
    for x, y, n in ((111.8, 26.5, 5), (93.0, 41.5, 6), (119.2, 25.6, 4)):
        for i in range(n):
            for s in range(4):
                b.box((x, y - .48 + s * .32, .16 + i * .17), (1.2, .22, .04), "timber_light", 0, .01)
            for s in (-.5, 0, .5):
                b.box((x + s, y, .09 + i * .17), (.10, 1.1, .10), "timber", 0, .01)
    for i, (x, y) in enumerate(((102.9, 24.2), (103.6, 24.3), (103.2, 24.95), (93.6, 38.6), (94.3, 38.9))):
        b.cyl((x, y, .02), (x, y, .92), .30, None, ("plastic_blue", "awning_red", "cart_green")[i % 3], 14)
        b.cyl((x, y, .92), (x, y, .95), .27, None, "steel", 14)
    pots(b, 100.8, -5.4, .02, 8); pots(b, 103.2, -6.6, .02, 6); pots(b, 98.4, -6.8, .02, 6)
    # fuel pump under a little roof
    x, y = 92.4, -5.6
    b.box((x, y, .12), (2.6, 1.6, .22), "concrete", 0, .04)
    b.box((x, y, 1.0), (.8, .5, 1.6), "plastic_red", 0, .06)
    b.box((x, y + .26, 1.35), (.56, .04, .5), "white", 0, .02)
    for u in (-1.1, 1.1):
        b.cyl((x + u, y, .2), (x + u, y, 2.9), .07, None, "white", 8)
    b.box((x, y, 3.0), (3.0, 2.0, .24), "awning_red", 0, .06)
    # kayaks on a rack against the shed's north wall
    for i, m in enumerate(("plastic_red", "awning_yellow", "cart_green", "plastic_blue")):
        b.ball((110.6, 23.5, .7 + i * .62), (2.1, .32, .22), m, 14, 8)
        b.ball((110.6, 23.42, .86 + i * .62), (.5, .2, .10), "black_metal", 8, 6)
    for x in (109.4, 111.8):
        b.box((x, 23.1, 1.5), (.1, .1, 3.0), "steel", 0, .02)
        for i in range(4):
            b.box((x, 23.4, .48 + i * .62), (.08, .8, .06), "steel", 0, .01)
    for x, m in ((110.2, "shop_blue"), (113.4, "plastic_red"), (116.6, "white")):
        car(b, x, 33, .02, math.pi / 2, m, m == "white")
    # floodlights
    for x, y in ((99.2, 24.6), (119.8, 39.5), (93.2, 45.0)):
        b.cyl((x, y, 0), (x, y, 7), .11, .07, "steel", 9)
        b.box((x, y, 7.05), (1.3, .3, .16), "black_metal", .6, .03)
        for s in (-.4, .4):
            b.box((x + s * .8, y + s * .55, 6.92), (.42, .32, .12), "lamp_white", .6, .03)
    b.make("YardThings", c)
    for i, (x, y, rz, kind) in enumerate(((112.4, -2.0, math.pi / 2, 0), (117.4, 28.6, 0, 1))):       # boats out of the water, on stands
        s = L.boat(870 + i, 9, "hull_blue") if kind == 0 else motorboat(870 + i, 6.2, "hull_white", "shop_blue")
        for u in (-2.2, 0, 2.2):
            for e in (-1, 1):
                s.cyl((e * 1.5, u, -1.25), (e * .75, u, .15), .06, None, "awning_yellow", 6)
            s.box((0, u, -.86), (.5, .3, .8), "timber", 0, .03)
        o = s.make("CradleBoat_%d" % i, c)
        o.location, o.rotation_euler = (x, y, 1.27), (0, 0, rz)


def west_park(c):
    """The strip between the road and the wood on the west side."""
    b, p = B(880), B(881)
    path = [(-77.6, 8), (-83, 10.5), (-87.5, 16), (-88.5, 23), (-85.5, 30), (-80, 33.5)]
    q = [(x, y, land(x, y) - .06) for x, y in path]
    b.strip(q, 1.0, 0, "dirt", .05)
    b.make("ParkPath", c, recalc=False)
    b = B(882)
    # pond with a stone rim
    px, py = -82.4, 21.5
    g = land(px, py) - .06
    b.cyl((px, py, g - .3), (px, py, g + .06), 3.3, None, "sand", 20, False)
    for i in range(22):
        a = i * 2 * math.pi / 22
        rock(b, px + 3.35 * math.cos(a), py + 2.75 * math.sin(a), g + .10, b.r.uniform(.34, .54), ("rock", "rock", "rock_dark")[i % 3])
    # town sign
    x, y = -79.6, -1.5
    z = land(x, y) - .06
    for s in (-1.5, 1.5):
        b.box((x, y + s, z + 1.1), (.24, .24, 2.6), "timber", 0, .04)
    b.box((x, y, z + 1.6), (.16, 3.3, 1.3), "cedar", 0, .05)
    b.box((x + .06, y, z + 1.6), (.10, 3.0, 1.05), "banner_blue", 0, .03)
    for i in range(2):
        for j in range(6):
            b.box((x + .12, y - 1.1 + j * .44, z + 1.42 - i * .24 + (.05 if j % 2 else -.05)), (.05, .50, .10), "white", 0, .02, .35 if j % 2 else -.35)
    b.ball((x + .12, y + .7, z + 1.86), (.04, .22, .22), "awning_yellow", 12, 8)
    picnic(b, -84.6, 3.6, land(-84.6, 3.6) - .06, .5, "awning_red")
    picnic(b, -91.0, 12.0, land(-91, 12) - .06, 1.4)
    picnic(b, -91.6, 30.5, land(-91.6, 30.5) - .06, -.3, "awning_yellow")
    bench(b, -86.0, 24.6, land(-86, 24.6) - .06, 1.8)
    bench(b, -80.6, 14.6, land(-80.6, 14.6) - .06, .5 + math.pi)
    b.cyl((-88.6, 4.6, land(-88.6, 4.6)), (-88.6, 4.6, land(-88.6, 4.6) + .3), .75, .8, "rock_dark", 12)      # fire pit
    for i in range(3):
        b.cyl((-88.6 + .5 * math.cos(i * 2.1), 4.6 + .5 * math.sin(i * 2.1), .35), (-88.6 - .2 * math.cos(i * 2.1), 4.6 - .2 * math.sin(i * 2.1), .75), .08, None, "timber", 6)
    for i in range(4):
        a = i * 1.5 + .4
        b.cyl((-88.6 + 2.1 * math.cos(a), 4.6 + 2.1 * math.sin(a), 0), (-88.6 + 2.1 * math.cos(a), 4.6 + 2.1 * math.sin(a), .5), .32, None, "bark", 9)
    b.make("WestPark", c)
    w = B(883)
    w.cyl((px, py, 0), (px, py, g + .20), 3.05, None, "water", 24, False)
    w.f, w.m, w.s = w.f[-1:], w.m[-1:], w.s[-1:]
    o = w.make("NC_PoolPond", c, origin=(px, py, 0), recalc=False)
    o.scale = (1, .82, 1)
    for i in range(16):
        a = b.r.uniform(0, 6.28)
        x, y = px + 2.7 * math.cos(a), py + 2.2 * math.sin(a)
        for k in range(3):
            u, v = x + p.r.uniform(-.25, .25), y + p.r.uniform(-.25, .25)
            h = p.r.uniform(.8, 1.4)
            p.cyl((u, v, g), (u + .05, v, g + h), .018, .010, "leaf_c", 4)
            p.cyl((u + .05, v, g + h), (u + .05, v, g + h + .22), .045, None, "timber", 6)
        grass_clump(p, x, y, g, .7, "leaf_a")
    for i in range(7):
        a, k = p.r.uniform(0, 6.28), p.r.uniform(.2, .75)
        u, v = px + 3 * k * math.cos(a), py + 2.4 * k * math.sin(a)
        p.cyl((u, v, g + .19), (u, v, g + .225), p.r.uniform(.22, .36), None, "leaf_b", 10, False)
        if i % 2:
            p.ball((u, v, g + .30), (.13, .13, .10), "flower_pink", 7, 5)
    p.make("NC_ParkPlants", c)


def hillside(c):
    """The track and the treehouse clearing: camp, logs, lanterns."""
    tx, ty = L.TREEHOUSE
    g = 10.34
    b = B(890)
    cx, cy = tx + 9.4, ty - 6.2
    for i in range(9):
        a = i * .698
        rock(b, cx + .8 * math.cos(a), cy + .8 * math.sin(a), g + .08, .24, "rock_dark")
    for i in range(4):
        a = i * 1.571
        b.cyl((cx + .5 * math.cos(a), cy + .5 * math.sin(a), g + .05), (cx, cy, g + .6), .07, None, "timber", 6)
    for a in (.4, 2.3, 4.3):
        u, v = cx + 2.4 * math.cos(a), cy + 2.4 * math.sin(a)
        b.cyl((u - math.sin(a) * 1.1, v + math.cos(a) * 1.1, g + .28), (u + math.sin(a) * 1.1, v - math.cos(a) * 1.1, g + .28), .30, None, "bark", 10)
    # tent
    x, y = tx + 10.5, ty + 2.6
    b.prism([(x - 1.6, g), (x + 1.6, g), (x, g + 2.0)], y - 1.7, y + 1.7, "awning_yellow", 'y')
    b.prism([(x - .7, g), (x + .7, g), (x, g + 1.5)], y - 1.75, y - 1.68, "sign_dark", 'y')
    # hammock
    p, q = V((tx - 6.4, ty + 9.2, g)), V((tx - 1.6, ty + 10.6, g))
    for e in (p, q):
        b.cyl(e - UP * .4, e + UP * 2.2, .14, .12, "bark", 8)
    b.pipe([p.lerp(q, i / 8) + UP * (1.6 - 2.8 * (i / 8) * (1 - i / 8)) for i in range(9)], .16, "shirt_teal", 8)
    crates(b, tx - 11.2, ty + .6, g, 4, .6)
    for i, t in enumerate(range(8, len(L.TRAIL) - 3, 6)):                       # lanterns on posts beside the track
        a, d = L.TRAIL[t], L.TRAIL[t + 1] - L.TRAIL[t]
        n = V((-d.y, d.x, 0)).normalized() * (2.9 if i % 2 else -2.9)
        x, y = a.x + n.x, a.y + n.y
        z = ground(x, y)
        b.cyl((x, y, z - .4), (x, y, z + 1.7), .08, None, "timber", 7)
        b.box((x, y, z + 1.84), (.26, .26, .30), "lamp_white", 0, .03)
        b.box((x, y, z + 2.03), (.36, .36, .08), "black_metal", 0, .02)
    for x, y, rz, n in ((-24, 84, .5, 4.5), (-62, 78, 1.9, 5), (-48, 77, .2, 4), (-88, 58, 1.2, 4), (-23, 108, 2.2, 5)):       # fallen logs
        z = ground(x, y)
        d = V((math.cos(rz), math.sin(rz), 0)) * n / 2
        b.cyl(V((x, y, ground(x - d.x, y - d.y) + .25)) - d, V((x, y, ground(x + d.x, y + d.y) + .25)) + d, .38, .30, "bark", 10)
    b.make("HillThings", c)


def ground_cover(c):
    """Grass, flowers, ferns, bushes and stones on every lawn and slope inside the fence."""
    r = random.Random(61)
    grass = Chunks("NC_Grass", c, 40, 900)
    plants = Chunks("NC_Plants", c, 50, 930)
    stones = B(960)
    houses = [(x, 67 + (i % 2) * 2) for i, x in enumerate((-60, -30, 4, 38, 66))]
    tx, ty = L.TREEHOUSE

    def open_ground(x, y, gap=2.7):
        if not inside(x, y) or edge_gap(x, y) < .5 or trail_gap(x, y) < gap:
            return False
        if y > 61.4:
            if y < 74 and any(abs(x - a) < 6 and abs(y - q) < 5 or abs(x - a - 8.4) < 2 or abs(x - a) < 1.2 and y < q for a, q in houses):
                return False
            return True
        if x < -77.6:
            return y > -11 and math.hypot(x + 82.4, y - 21.5) > 3.8 and min(math.hypot(x - a, y - q) for a, q in ((-77.6, 8), (-80.3, 9.2), (-83, 10.5), (-85.2, 13.2), (-87.5, 16), (-88, 19.5), (-88.5, 23), (-87, 26.5), (-85.5, 30), (-83, 32), (-80, 33.5))) > 1.7
        return False
    # tufts gather in patches and against the fence
    n = tries = 0
    while n < 4600 and tries < 60000:
        tries += 1
        x, y = r.uniform(-98, 96), r.uniform(-12, 119)
        if not open_ground(x, y):
            continue
        patch = math.sin(x * .31 + 1) * math.cos(y * .27) + .5 * math.sin(x * .13 - y * .19)
        if r.random() > .35 + .5 * patch + (.5 if edge_gap(x, y) < 3 else 0):
            continue
        n += 1
        z = land(x, y) - .08
        grass_clump(grass.at(x, y), x, y, z, r.uniform(.20, .46))
        if r.random() < .12:
            b, m = grass.at(x, y), r.choice(FLOWERS)
            for _ in range(4):
                u, v, h = x + r.uniform(-.5, .5), y + r.uniform(-.5, .5), r.uniform(.22, .42)
                b.add([(u - .012, v, z), (u + .012, v, z), (u, v, z + h)], [[0, 1, 2], [2, 1, 0]], "leaf_c")
                b.ball((u, v, z + h), (.075, .075, .05), m, 5, 4, 0, False)
    for i in range(420):                                         # tufts on the lawns inside the loop
        x, y = (r.uniform(53, 79), r.uniform(13, 35)) if i % 2 else (r.uniform(-57, 65), r.choice((r.uniform(35, 37), r.uniform(45.4, 48.4))))
        if i % 2 and (math.hypot(x - 74.5, y - 30.8) < 3.4 or abs(y - 18.4) < 1.4 or math.hypot(x - 70, y - 23) < 3):
            continue
        grass_clump(grass.at(x, y), x, y, .17, r.uniform(.14, .28))
    grass.make()
    n = tries = 0
    while n < 230 and tries < 9000:
        tries += 1
        x, y = r.uniform(-98, 90), r.uniform(-12, 119)
        if not open_ground(x, y, 3.8) or math.hypot(x - tx, y - ty) < 12.5 or 58 < y < 76 and r.random() < .6 or x < -77 and y < 40 and edge_gap(x, y) > 4 and r.random() < .75:
            continue
        n += 1
        z = land(x, y) - .10
        k = r.random()
        if k < .52:
            fern(plants.at(x, y), x, y, z, r.uniform(.55, 1.0))
        elif k < .80:
            bush(plants.at(x, y), x, y, z, r.uniform(.45, .95), None, 18, 6 if r.random() < .5 else 0)
        elif k < .95:
            for j in range(r.randint(1, 3)):
                rock(stones, x + j * .7 + r.uniform(-.2, .2), y + r.uniform(-.5, .5), z + .12, r.uniform(.25, .75), r.choice(("rock", "rock_dark")))
        else:
            b = plants.at(x, y)
            for j in range(4):
                u, v, h = x + r.uniform(-.4, .4), y + r.uniform(-.4, .4), r.uniform(.14, .26)
                b.cyl((u, v, z), (u, v, z + h), .035, None, "cream", 7)
                b.ball((u, v, z + h), (.12, .12, .08), "plastic_red", 8, 5)
    plants.make(True)
    stones.make("NC_Stones", c)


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
