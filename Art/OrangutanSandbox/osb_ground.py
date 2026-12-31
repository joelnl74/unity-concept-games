"""The ground where road, pavement, track, lawn and beach meet, as one surface: every outline is an edge of the mesh, so
nothing lies on top of anything and there is no step to drive over.

osb_world.terrain() leaves out the squares of cells() and takes the finer faces of sheet() instead. The earth of the track and of
the park path are faces of the same sheet, kept in meshes of their own (TrailSurface, ParkPath). A narrow strip with a painted
edge (materials edge_dirt and edge_sand) leads from lawn to earth and from lawn to sand.

Heights near the road: the asphalt lies at .02, the pavement at .13, the lawn under both at -.06. Where a path joins the road the
kerb and the pavement dip down to it and the kerb stones lie flat.
"""
import math

from mathutils.geometry import delaunay_2d_cdt, tessellate_polygon

import osb_golf as G
import osb_level as L
from osb_core import *

ROAD_Z, PAVE_Z, BED = .02, .13, -.06
WALK = 2.9                                                                 # outer edge of the pavement, metres from the kerb line
DIP = 1.5                                                                  # length of the slope at the end of a pavement
TRACK, TRACK_EDGE = 1.95, 2.45                                             # half widths of the track: earth, and with its ragged edge
PATH, PATH_EDGE = .80, 1.22                                                # the same of the path in the park
PARK_KEYS = [(-75.0, 6.9), (-77.6, 8), (-83, 10.5), (-87.5, 16), (-88.5, 23), (-85.5, 30), (-80, 33.5), (-75.6, 35.4)]     # from pavement to pavement
YARD_S, YARD_N = 2.0, 40.0                                                 # the way into the yard lies between these
DRY, WET = -.32, -.92                                                      # height of the land where the lawn ends and where the sand begins


def smooth(a, b, x):
    return L.smooth(a, b, x)


# ---------------------------------------------------------------- lines
class Line:
    """A line with the way along it. nearest() gives distance, way along and the share of the piece it falls on."""

    def __init__(self, pts, closed=False):
        self.p = [V((p[0], p[1])) for p in pts] + ([V((pts[0][0], pts[0][1]))] if closed else [])
        self.z = [p[2] if len(p) > 2 else 0 for p in pts] + ([0] if closed else [])
        self.s = [0.0]
        for a, b in zip(self.p, self.p[1:]):
            self.s.append(self.s[-1] + (b - a).length)
        self.closed, self.length = closed, self.s[-1]
        n, self.m = len(self.p), []
        for i in range(n):                                                 # to the right of the line, long enough for a mitred corner
            a = self.p[i] - self.p[i - 1] if i else (self.p[-1] - self.p[-2] if closed else self.p[1] - self.p[0])
            b = self.p[i + 1] - self.p[i] if i < n - 1 else (self.p[1] - self.p[0] if closed else a)
            t = (a.normalized() + b.normalized()).normalized()
            self.m.append(V((t.y, -t.x)) / max(.3, t.dot(b.normalized())))

    def nearest(self, x, y):
        q, best = V((x, y)), None
        for i in range(len(self.p) - 1):
            a, d = self.p[i], self.p[i + 1] - self.p[i]
            t = max(0, min(1, (q - a).dot(d) / d.length_squared))
            g = (q - a - d * t).length
            if best is None or g < best[0]:
                best = (g, self.s[i] + d.length * t, self.z[i] + (self.z[i + 1] - self.z[i]) * t)
        return best

    def at(self, s, off=0.0):
        """Point at way s, off metres to the right of the line."""
        s = s % self.length if self.closed else s
        i = max(0, min(len(self.p) - 2, next((k for k in range(len(self.s) - 1) if s <= self.s[k + 1]), len(self.p) - 2)))
        t = (s - self.s[i]) / (self.s[i + 1] - self.s[i])
        return (self.p[i] + self.m[i] * off).lerp(self.p[i + 1] + self.m[i + 1] * off, t)

    def outline(self, off):
        """Both sides and round ends, as one closed ring."""
        def cap(c, t):
            a = math.atan2(t.y, t.x)
            return [c + V((math.cos(a - math.pi / 2 + k * math.pi / 8), math.sin(a - math.pi / 2 + k * math.pi / 8))) * off for k in range(1, 8)]
        right, left = [p + m * off for p, m in zip(self.p, self.m)], [p - m * off for p, m in zip(self.p, self.m)]
        return right + cap(self.p[-1], self.p[-1] - self.p[-2]) + left[::-1] + cap(self.p[0], self.p[0] - self.p[1])


_made = {}


def once(f):
    def g():
        if f not in _made:
            _made[f] = f()
        return _made[f]
    return g


@once
def track():
    return Line([(p.x, p.y, p.z + .03) for p in L.catmull(L.TRAIL_KEYS, 14)])


@once
def park():
    return Line(L.catmull(PARK_KEYS, 7))


@once
def kerb():
    """The outer kerb line of the ring road."""
    return Line(L.rounded(L.X0 - L.HALF, L.X1 + L.HALF, L.Y0 - L.HALF, L.Y1 + L.HALF, L.RAD + L.HALF), True)


@once
def asphalt():
    """The outer edge of the road as it is drawn."""
    loop = L.rounded(L.X0, L.X1, L.Y0, L.Y1, L.RAD)
    b = B(1)
    b.strip(loop + [loop[0]], L.HALF, 0, "asphalt")
    return Line([(p.x, p.y) for p in b.v[:-2] if L.X0 - 3.9 > p.x or p.x > L.X1 + 3.9 or p.y < L.Y0 - 3.9 or p.y > L.Y1 + 3.9 or _corner(p) > L.RAD + 3.5], True)


def _corner(p):
    """Distance from the middle of the nearest corner, or 0 beside a straight."""
    cx, cy = min(max(p.x, L.X0 + L.RAD), L.X1 - L.RAD), min(max(p.y, L.Y0 + L.RAD), L.Y1 - L.RAD)
    return math.hypot(p.x - cx, p.y - cy)


def off_road(x, y):
    """Metres outside the edge of the road, negative on it or in the block."""
    q = V((x, y))
    if not (L.X0 - 30 < x < L.X1 + 30 and L.Y0 - 30 < y < L.Y1 + 60):
        return 30
    g = asphalt().nearest(x, y)[0]
    return -g if _corner(q) < L.RAD + L.HALF and L.X0 - 3.98 < x < L.X1 + 3.98 and L.Y0 - 3.98 < y < L.Y1 + 3.98 else g


# ---------------------------------------------------------------- heights
def verge(e):
    """The highest the lawn may be, e metres from the road: under the pavement, then a bank."""
    return BED + .15 * smooth(WALK, WALK + .7, e) + .28 * max(0, e - WALK - .7)


def track_z(z, e):
    """Height of the track: level with the road at its edge, on its own height from 7.5 m on."""
    return ROAD_Z + (z - ROAD_Z) * smooth(1.5, 7.5, e)


def height(x, y, land):
    if y < 40 or x > -30:
        return land
    e = off_road(x, y) if x < -45 and y < 75 else 30
    lawn = min(land, verge(max(e, 0))) if x < -58 and e < 9 else land
    d, s, z = track().nearest(x, y)
    if d >= 4:
        return lawn
    k = smooth(2.9, 4.5, e)
    return track_z(z, e) + (lawn - track_z(z, e)) * smooth(TRACK_EDGE, 2.75 + 1.25 * k, d)


def beach(x, z):
    """Height that decides between lawn and sand: the land with a little unrest, so that the edge does not run along a ruler."""
    return z + .09 * math.sin(x * .55 + 1) + .05 * math.sin(x * 1.37 + z)


# ---------------------------------------------------------------- the sheet
class Grid:
    """The points of the terrain. near: the squares that may get finer faces; south of the line `far` they belong to NC_FarLand."""

    def __init__(self, xs, ys, zs, near, far):
        self.x, self.y, self.z, self.near, self.far = xs, ys, zs, near, far

    def find(self, x, y):
        i = next(k for k in range(len(self.x) - 1) if x <= self.x[k + 1])
        j = next(k for k in range(len(self.y) - 1) if y <= self.y[k + 1])
        return i, j

    def land(self, i, j, u, v):
        z = self.z
        return (z[j][i] * (1 - u) + z[j][i + 1] * u) * (1 - v) + (z[j + 1][i] * (1 - u) + z[j + 1][i + 1] * u) * v

    def point(self, i, j, u, v):
        return self.x[i] + (self.x[i + 1] - self.x[i]) * u, self.y[j] + (self.y[j + 1] - self.y[j]) * v

    def at(self, x, y):
        i, j = self.find(x, y)
        return self.land(i, j, (x - self.x[i]) / (self.x[i + 1] - self.x[i]), (y - self.y[j]) / (self.y[j + 1] - self.y[j]))


def cells(g):
    """Squares of the terrain that need finer faces: something is flattened, crossed by a path or by the edge of the beach."""
    out, n = {}, 6
    for i, j in g.near:
        near_path = near_beach = moved = False
        for a in range(n + 1):
            for b in range(n + 1):
                x, y = g.point(i, j, a / n, b / n)
                z = g.land(i, j, a / n, b / n)
                near_beach |= WET - .02 < beach(x, z) < DRY + .02
                if -92 < x < -40 and 0 < y < 100:
                    near_path |= y < 42 and park().nearest(x, y)[0] < PATH_EDGE + .3 or y > 40 and track().nearest(x, y)[0] < TRACK_EDGE + .3
                    moved |= abs(height(x, y, z) - z) > 1e-4
        if not near_beach:                                                 # a step between two rows of points, steeper than the samples
            q = [beach(g.point(i, j, u, v)[0], g.land(i, j, u, v)) for u in (0, 1) for v in (0, 1)]
            near_beach = min(q) < WET and max(q) > DRY
        if near_path or near_beach or moved:
            out[i, j] = near_beach
    return out


def contour(g, cs, level):
    """Pieces of the line where beach() has this value."""
    n, out = 4, []
    for (i, j), wet in cs.items():
        if not wet:
            continue
        q = {}
        for a in range(n + 1):
            for b in range(n + 1):
                x, y = g.point(i, j, a / n, b / n)
                q[a, b] = (x, y, beach(x, g.land(i, j, a / n, b / n)) - level)
        for a in range(n):
            for b in range(n):
                for tri in (((a, b), (a + 1, b), (a + 1, b + 1)), ((a, b), (a + 1, b + 1), (a, b + 1))):
                    cut = []
                    for k in range(3):
                        p, r = sorted((tri[k], tri[(k + 1) % 3]))
                        p, r = q[p], q[r]
                        if (p[2] < 0) != (r[2] < 0):
                            t = p[2] / (p[2] - r[2])
                            cut.append((round(p[0] + (r[0] - p[0]) * t, 5), round(p[1] + (r[1] - p[1]) * t, 5)))
                    if len(cut) == 2 and cut[0] != cut[1]:
                        out.append(tuple(cut))
    return out


def chains(pieces):
    """The pieces of a contour in order, as lines."""
    at = {}
    for a, b in pieces:
        at.setdefault(a, []).append(b)
        at.setdefault(b, []).append(a)
    seen, out = set(), []
    for first in sorted(at, key=lambda p: (len(at[p]) != 1, p)):
        if first in seen:
            continue
        run = [first]
        seen.add(first)
        while True:
            p = next((q for q in sorted(at[run[-1]]) if q not in seen), None)
            if p is None:
                break
            run.append(p)
            seen.add(p)
        if len(run) > 1:
            out.append(Line(run))
    return out


def sheet(g, vs):
    """Finer faces for the squares of cells(). vs: the points of the terrain, row by row; new ones are added at its end.
    Returns the squares and the faces by kind: grass, sand, edge_sand (with far_ in front: south of
    the solid ground), track and path with their edges."""
    cs, nx = cells(g), len(g.x)
    pts, edges, known, node = [], [], {}, {}

    def put(p, gap=0.0):
        k = (round(p[0], 3), round(p[1], 3))
        if k in known:
            return known[k]
        if gap and any((pts[i] - V((p[0], p[1]))).length < gap for a in (-1, 0, 1) for b in (-1, 0, 1) for i in near.get((math.floor(p[0]) + a, math.floor(p[1]) + b), ())):
            return None
        pts.append(V((p[0], p[1])))
        near.setdefault((math.floor(p[0]), math.floor(p[1])), []).append(len(pts) - 1)
        known[k] = len(pts) - 1
        return known[k]

    def line(ps, keep=lambda p: True):
        for a, b in zip(ps, ps[1:]):
            if keep(a) or keep(b):
                i, j = put(a), put(b)
                if i != j:
                    edges.append((i, j))
    near = {}
    for i, j in cs:                                                        # the rim, on the points of the coarse squares
        for a, b, o in (((i, j), (i + 1, j), (i, j - 1)), ((i + 1, j), (i + 1, j + 1), (i + 1, j)), ((i, j + 1), (i + 1, j + 1), (i, j + 1)), ((i, j), (i, j + 1), (i - 1, j))):
            if o not in cs:
                q = [put((g.x[u], g.y[v])) for u, v in (a, b)]
                for k, (u, v) in zip(q, (a, b)):
                    node[k] = v * nx + u
                edges.append(tuple(q))
    row = g.y.index(g.far)
    for i, j in cs:
        if j == row and (i, row - 1) in cs:
            edges.append((put((g.x[i], g.far)), put((g.x[i + 1], g.far))))
    out = lambda p: off_road(p[0], p[1]) > -.4
    for w in (TRACK, TRACK_EDGE):
        ring = track().outline(w)
        line(ring + ring[:1], out)
    for w in (PATH, PATH_EDGE):
        ring = park().outline(w)
        line(ring + ring[:1])
    a = asphalt()                                                          # the edge of the road across the mouth of the track
    wide = [s for s in (k * .5 for k in range(int(a.length * 2))) if track().nearest(*a.at(s))[0] < 3.6]
    ways = sorted({*wide[::2], wide[-1], *(s for s in a.s if wide[0] < s < wide[-1])})
    line([a.at(s) for s in ways])
    for level in (DRY, WET):
        for p, q in contour(g, cs, level):
            line([p, q])
    for s in (k * .8 for k in range(int(a.length / .8))):                  # the bank beside the pavement
        for e in (WALK, WALK + .7, WALK + 1.7, WALK + 3):
            p = a.at(s, e)
            if p.x < -58 and p.y > 40 and g.find(*p) in cs:
                put(p, .35)
    for i, j in cs:
        x, y = g.x[i], g.y[j]
        n = 3 if x < -58 and y > 40 and off_road(x + 1.5, y + 1.5) < 9 or y > 40 and x < -40 and track().nearest(x + 1.5, y + 1.5)[0] < 5 else 1
        for u in range(n + 1):
            for v in range(n + 1):
                k = put(g.point(i, j, u / n, v / n), .30) if 0 < u < n and 0 < v < n or all((i + a, j + b) in cs for a in ((-1, 0) if u == 0 else (0, 1) if u == n else (0,)) for b in ((-1, 0) if v == 0 else (0, 1) if v == n else (0,))) else None
    cv, ce, cf, ov, oe, of = delaunay_2d_cdt(pts, edges, [], 0, 1e-5)
    index, uv, faces = {}, {}, {}
    shore = chains(contour(g, cs, (DRY + WET) / 2))

    def number(k):
        if k not in index:
            n = next((node[o] for o in ov[k] if o in node), None)
            if n is None:
                x, y = pts[ov[k][0]] if ov[k] else cv[k]
                n = len(vs)
                vs.append((x, y, height(x, y, g.at(x, y))))
            index[k] = n
        return index[k]

    def along(ln, x, y, inner, outer):
        d, s, z = ln.nearest(x, y)
        end = ln.p[-1] if s > ln.length - 1e-4 else ln.p[0] if s < 1e-4 else None
        if end is not None:                                                # round the end
            t = (ln.p[-1] - ln.p[-2]) if s > 1 else (ln.p[0] - ln.p[1])
            r = V((x, y)) - end
            s += outer * math.atan2(t.x * r.y - t.y * r.x, t.dot(r)) * (1 if s > 1 else -1)
        return s / 4, .01 + .98 * max(0, min(1, (d - inner) / (outer - inner)))

    for f in cf:
        c = (cv[f[0]] + cv[f[1]] + cv[f[2]]) / 3
        i, j = g.find(c.x, c.y)
        if (i, j) not in cs or abs((cv[f[1]] - cv[f[0]]).cross(cv[f[2]] - cv[f[0]])) < 1e-6:
            continue
        kind = "grass"
        if c.y > 40 and c.x < -38:
            d, e = track().nearest(c.x, c.y)[0], off_road(c.x, c.y)
            if e < 0 and d < 3.4:
                continue                                                   # the road itself lies here
            if d < TRACK_EDGE:
                kind = "track" if d < TRACK or e < WALK - .1 else "track_edge"
        elif c.x < -70 and 3 < c.y < 40:
            d = park().nearest(c.x, c.y)[0]
            kind = "path" if d < PATH else "path_edge" if d < PATH_EDGE else kind
        z = g.at(c.x, c.y)
        if beach(c.x, z) < DRY:
            kind = "sand" if sum(beach(cv[k].x, g.at(*cv[k])) for k in f) / 3 < WET else "edge_sand"
        q = [number(k) for k in f]
        faces.setdefault("far_" + kind if c.y < g.far else kind, []).append(q)
        for k in f:
            if kind == "edge_sand":
                ln = min(shore, key=lambda l: l.nearest(cv[k].x, cv[k].y)[0])
                uv[index[k]] = (ln.nearest(cv[k].x, cv[k].y)[1] / 4, .01 + .98 * max(0, min(1, (beach(cv[k].x, g.at(*cv[k])) - WET) / (DRY - WET))))
            elif kind == "track_edge":
                uv[index[k]] = along(track(), cv[k].x, cv[k].y, TRACK, TRACK_EDGE)
            elif kind == "path_edge":
                uv[index[k]] = along(park(), cv[k].x, cv[k].y, PATH, PATH_EDGE)
    _made["uv"], _made["points"], _made["faces"] = uv, vs, faces
    return cs, faces


def finish(ob, points, edge):
    """Smooth shading as if all the ground were one mesh, and the painted edge along the strips. points: number of each vertex."""
    ob.data.normals_split_custom_set_from_vertices([_made["normals"][k] for k in points])
    names, layer, uv = [m.name for m in ob.data.materials], ob.data.uv_layers[0].data, _made["uv"]
    for p in ob.data.polygons:
        if names[p.material_index] == "OS_" + edge:
            for l in p.loop_indices:
                layer[l].uv = uv[points[ob.data.loops[l].vertex_index]]


def normals(faces):
    """One normal for every point of the ground, from all the faces round it."""
    me = bpy.data.meshes.new("ground")
    me.from_pydata([tuple(p) for p in _made["points"]], [], faces)
    _made["normals"] = [v.normal.copy() for v in me.vertices]
    bpy.data.meshes.remove(me)


def earth(c, name, kind):
    """TrailSurface or ParkPath: the faces of the sheet that are trodden earth."""
    b, used = B(1), {}
    for k, m in ((kind, "dirt"), (kind + "_edge", "edge_dirt")):
        for f in _made["faces"][k]:
            b.f.append([used.setdefault(i, len(used)) for i in f])
            b.m.append(b.mi(m))
            b.s.append(True)
    order = list(used)
    b.v = [V(_made["points"][i]) for i in order]
    ob = b.make(name, c, recalc=False)
    finish(ob, order, "edge_dirt")
    return ob


# ---------------------------------------------------------------- pavement and kerb of the outer side
def mouth(gap, lo, hi, off):
    """The two ways along the kerb line between which gap(x, y) is negative, off metres outside it."""
    k = kerb()
    ws = [lo + (hi - lo) * i / 400 for i in range(401)]
    bad = [s for s in ws if gap(*k.at(s, off)) < 0]

    def edge(a, b):                                                        # a inside the gap, b outside
        for _ in range(24):
            m = (a + b) / 2
            a, b = (m, b) if gap(*k.at(m, off)) < 0 else (a, m)
        return b
    step = (hi - lo) / 400
    return edge(bad[0], bad[0] - step), edge(bad[-1], bad[-1] + step)


@once
def mouths():
    """Yard, track and golf path in the order of the kerb line: the ways where they open for each distance, and the height there."""
    k = kerb()
    way = lambda x, y: k.nearest(x, y)[1]
    yard = lambda x, y: -1 if YARD_S < y < YARD_N else 1
    return ((lambda o: mouth(yard, way(80, -2), way(80, 56), o), lambda e: ROAD_Z + .008),
            (lambda o: mouth(lambda x, y: track().nearest(x, y)[0] - 2.25, way(-60, 58), way(-74, 36), o), lambda e: track_z(track().nearest(*k.at(way(-72, 48), e))[2], e) + .012),
            (lambda o: mouth(lambda x, y: G.path_gap(x, y) - 1.80, way(-74, 12), way(-66, -1), o), lambda e: ROAD_Z + .010))


def runs():
    """The pavements between the mouths: first and last way for each distance, and the height at either end (None: it goes on)."""
    m, n = mouths(), kerb().length
    ends = [(lambda o: 0.0, None)] + [q for a, z in m for q in ((lambda o, a=a: a(o)[0], z), (lambda o, a=a: a(o)[1], z))] + [(lambda o: n, None)]
    return [(ends[i], ends[i + 1]) for i in range(0, len(ends), 2)]


def low(d):
    """How far a kerb or a pavement has come down, d metres from its end: 1 at the end, 0 from DIP on."""
    return 1 - smooth(0, DIP, d)


def solid(b, rings, m):
    """A closed bar through rings of points, all with the same number of them."""
    n, o = len(rings[0]), [p for r in rings for p in r]
    fs = [[k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i] for k in range(len(rings) - 1) for i in range(n)]
    b.add(o, fs + [list(range(n))[::-1], list(range(len(o) - n, len(o)))], m)


def stations(a, z, lo, hi):
    """Ways along the kerb line from lo to hi: its own corners and, where it dips, some more."""
    k = kerb()
    own = [s for s in k.s if lo + .05 < s < hi - .05]
    more = [lo + DIP * i / 4 for i in range(1, 5)] * (a is not None) + [hi - DIP * i / 4 for i in range(1, 5)] * (z is not None)
    return [lo] + sorted(own + [s for s in more if lo < s < hi]) + [hi]


def kerb_lines():
    """Every kerb of the outer side as [(point, how far it has come down 0..1)]: along the road, flat across the mouths, and along
    the pavement where the yard touches it."""
    k, out = kerb(), []
    for (a, az), (z, zz) in runs():
        lo, hi = a(0), z(0)
        out.append([(k.at(s), max(low(s - lo) if az else 0, low(hi - s) if zz else 0)) for s in stations(az, zz, lo, hi)])
    for a, _ in mouths():
        lo, hi = a(0)
        out.append([(k.at(s), 1.0) for s in stations(None, None, lo, hi)])
    lo, hi = mouths()[0][0](WALK)
    own = lambda p, q: [s for s in k.s if p < s < q]
    south = min((s for s in own(lo - 40, lo) if k.at(s, WALK).y > -4.1), default=lo)
    north = max((s for s in own(hi, hi + 40) if k.at(s, WALK).y < 44), default=hi)
    south -= (k.at(south, WALK).y + 4.15) / max(.2, abs((k.at(south, WALK) - k.at(south - .5, WALK)).y) * 2)
    north += (44 - k.at(north, WALK).y) / max(.2, abs((k.at(north + .5, WALK) - k.at(north, WALK)).y) * 2)
    for p, q, end in ((south, lo, lo), (hi, north, hi)):
        ws = sorted({p, q, *own(p, q), *(s for s in (end + (DIP * i / 4) * (1 if end == hi else -1) for i in range(5)) if p < s < q)})
        out.append([(k.at(s, WALK), low(abs(s - end))) for s in ws])
    return out


def pavement(b):
    """Kerb and paving outside the ring road. They dip to every mouth, and the paving runs under the boards of the promenade."""
    for ln in kerb_lines():
        if all(d == 1 for p, d in ln):
            continue                                                       # flat stones: drawn only, see osb_town.kerbs()
        line = Line([p for p, d in ln])
        solid(b, [[(*(p + m * u), z - .13 * d) for u, z in ((-.14, -.18), (-.14, .13), (-.11, .16), (.11, .16), (.14, .13), (.14, -.18))] for (p, d), m in zip(ln, line.m)], "curb")
    k, off = kerb(), (.10, .8, 1.5, 2.2, WALK)
    under = lambda p: V((p.x, max(p.y, -4.4)))
    for (a, az), (z, zz) in runs():
        lo, hi = [a(o) for o in off], [z(o) for o in off]
        rows = [[(l, 1.0) for l in lo]] if az else [[(l, 0.0) for l in lo]]
        first, last = max(lo) + (DIP if az else 0), min(hi) - (DIP if zz else 0)
        if az:
            rows += [[(l + DIP * i / 4, low(DIP * i / 4)) for l in lo] for i in range(1, 5)]
        rows += [[(s, 0.0)] * len(off) for s in k.s if first + .05 < s < last - .05]
        if zz:
            rows += [[(h - DIP * i / 4, low(DIP * i / 4)) for h in hi] for i in range(4, 0, -1)]
        rows.append([(h, 1.0 if zz else 0.0) for h in hi])
        end = az if az else zz
        rings = []
        for i, r in enumerate(rows):
            ps = [under(k.at(s, o)) for (s, d), o in zip(r, off)]
            if max(p.y for p in ps) < -4.3:
                continue
            ez = (az if i < len(rows) / 2 and az else zz) or end
            top = [(p.x, p.y, PAVE_Z + ((ez(o) if ez else 0) - PAVE_Z) * d) for p, (s, d), o in zip(ps, r, off)]
            rings.append(top + [(p.x, p.y, -.23) for p in ps[::-1]])
        solid(b, rings, "paving")


def yard(g):
    """The asphalt of the yard, from the edge of the road to the shed. South of the way in it goes on under the end of the pavement."""
    a = asphalt()
    s0, s1 = a.nearest(76, -4)[1], a.nearest(L.X1 + L.HALF, 20)[1]
    rim = [a.at(s, -.35) for s in [s0] + [s for s in a.s if s0 < s < s1] + [s1]]
    ring = rim + [V((89.65, 44)), V((L.X1 + 34, 44)), V((L.X1 + 34, -8)), V((89.5, -8)), V((89.5, -4.6)), V((rim[0].x, -4.6))]
    ps = [(p.x, p.y, .015) for p in ring]
    fs = [list(t) for t in tessellate_polygon([[V(p) for p in ps]])]
    up = lambda t: (V(ps[t[1]]) - V(ps[t[0]])).cross(V(ps[t[2]]) - V(ps[t[0]])).z > 0
    g.add(ps, [t if up(t) else t[::-1] for t in fs], "asphalt")
