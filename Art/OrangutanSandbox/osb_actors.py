"""Orangutan, golf cart and props. The townspeople and the gull are in osb_people.py. Parts pivot at their joints, so Unity can pose them in code."""
import math
from osb_core import *
from osb_cart import golf_cart
from osb_props import props

SOFT = .46                       # how far tufts are shaded like the body under them


def front(t):
    """How far an angle round the body is from straight ahead (-Y), 0 to pi."""
    return abs((t + math.pi / 2 + math.pi) % (2 * math.pi) - math.pi)


def dome(c, r):
    """Profile for Path of the upper half of a ball."""
    return [(c[2] + r * math.cos(a), max(r * math.sin(a), .01), max(r * math.sin(a), .01), 0) for a in (0, .3, .6, .9, 1.2, 1.5, 1.8, 2.1)]


class Path:
    """The skin of a lathe profile [(z, rx, ry, cy)], from the top down, smoothed. Fur grows along it: at(t, s) is the point
    at angle t and s metres down from the top. Below the last point it goes straight on, so cuffs can hang free."""

    def __init__(self, profile, axis=(0, 0)):
        p = np.array(profile, float)
        p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
        out = []
        for i in range(1, len(p) - 2):
            for f in np.arange(6) / 6:
                a, b, c, d = p[i - 1:i + 3]
                out.append(.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3))
        out = np.array(out + [p[-2]])
        self.p, self.axis = out, axis
        self.s = np.concatenate([[0], np.cumsum(np.hypot(np.diff(out[:, 0]), np.diff((out[:, 1] + out[:, 2]) / 2)))])

    def row(self, s):
        """(z, rx, ry, cy) of the body s metres down."""
        s0 = min(max(s, 0), self.s[-1])
        z, rx, ry, cy = (np.interp(s0, self.s, self.p[:, k]) for k in range(4))
        return z - max(s - self.s[-1], 0), max(rx, .01), max(ry, .01), cy

    def at(self, t, s):
        z, rx, ry, cy = self.row(s)
        return V((self.axis[0] + rx * math.cos(t), self.axis[1] + cy + ry * math.sin(t), z))

    def normal(self, t, s):
        across = self.at(t + .02, s) - self.at(t - .02, s)
        down = self.at(t, s + .006) - self.at(t, max(s - .006, 0))
        return down.cross(across).normalized()

    def around(self, s):
        z, rx, ry, cy = self.row(s)
        return math.pi * (rx + ry)


class Belly(Path):
    """The torso with the round belly in front, so that fur runs over the belly instead of into it."""
    C, R = V((0, -.080, .560)), V((.176, .186, .205))

    def at(self, t, s):
        p = Path.at(self, t, s)
        h = 1 - ((p.z - self.C.z) / self.R.z) ** 2
        if h <= 0 or math.sin(t) > .2:
            return p
        # how far the belly reaches from the middle of the body in this direction
        z, rx, ry, cy = self.row(s)
        o = V((self.axis[0], self.axis[1] + cy))
        d = V((p.x - o.x, p.y - o.y))
        near = d.length
        d = d / near
        rx, ry = self.R.x * math.sqrt(h), self.R.y * math.sqrt(h)
        q = (o - V((self.C.x, self.C.y)))
        a, b, c = (d.x / rx) ** 2 + (d.y / ry) ** 2, q.x * d.x / rx ** 2 + q.y * d.y / ry ** 2, (q.x / rx) ** 2 + (q.y / ry) ** 2 - 1
        root = b * b - a * c
        if root <= 0:
            return p
        r = -float(soft_min(np.float64(-near), np.float64(-(math.sqrt(root) - b) / a), .03))
        return V((o.x + d.x * r, o.y + d.y * r, p.z))


def bareness(p):
    """Skin of the belly: an egg in front, 1 in the middle, with a soft lower edge."""
    e = math.hypot(p.x / .182, (p.z - .580) / (.185 if p.z > .58 else .190)) if p.y < -.04 else 9
    soft = .10 if p.z > .58 else .16
    k = min(max((1.02 - e) / soft, 0), 1)
    return k * k * (3 - 2 * k)


def opening(z):
    """Half the angle in front that has no fur roots at height z of the middle of a tuft."""
    return 1.04 * math.sqrt(max(0, 1 - ((z - .555) / (.195 if z > .555 else .17)) ** 2))


def close(b):
    """Closes the tuft made last below as far as its root. lock() leaves that half open, which nobody sees where the next row covers
    it; but on a tuft that stands free the open half is gone from below and beside, and its tip hangs in the air. 6 triangles, with
    points of their own, so the upper side is lit as before."""
    b.exact = getattr(b, "exact", {})
    o = len(b.v)
    for r in range(4):
        for i in (o - 19 + r * 3, o - 17 + r * 3):                  # the two edges
            b.exact[len(b.v)], b.paint[len(b.v)] = b.grain[i], b.paint[i]
            b.v.append(b.v[i])
    for q in (o, o + 2, o + 4):
        b.f.append([q, q + 2, q + 3, q + 1]); b.m.append(b.m[-1]); b.s.append(True)


def pelt(b, path, s, L, W, lift, thick, phase=0, skip=None, wild=.12, first=False, short=None, bare=None, swirl=None, closed=False):
    """One row of tufts round a body, s metres down from its top, each half a tuft further round than the row above. Nothing covers
    the roots of the first row, so those are not darker. short(t) can make tufts shorter on one side, bare(t, z) gives the share of
    skin colour at root and tip, swirl(t) turns tufts sideways. closed is for rows that can be looked under, see close()."""
    n = max(4, round(max(path.around(s), path.around(s + L * .5)) / (W * .80)))
    for i in range(n):
        t = 2 * math.pi * (i + phase + b.r.uniform(-.07, .07)) / n
        z = path.row(s)[0]
        if skip and skip(t, z):
            continue
        lean, k = b.r.uniform(-wild, wild) + (swirl(t) if swirl else 0), b.r.uniform(.90, 1.10) * (short(t) if short else 1)

        def at(u, d):
            z, rx, ry, cy = path.row(s + d)
            r = max(math.hypot(rx * math.sin(t), ry * math.cos(t)), W * .55)
            a = t - (u + lean * d) / r
            return path.at(a, s + d), path.normal(a, s + d)
        b.lock(at, L * k, W * b.r.uniform(.92, 1.08), lift * b.r.uniform(.8, 1.2), thick, "fur", (.66 if first else .42, b.r.uniform(.86, 1)), b.r.random(), bare(t, z) if bare else (0, 0))
        if closed:
            close(b)


def free_lock(b, p, tip, n, W, lift, thick, curl=0):
    """A tuft in the air from p to tip, with its back to n."""
    d = tip - p
    L = d.length
    d = d / L
    side = d.cross(n).normalized()
    n = side.cross(d).normalized()

    def at(u, s):
        return p + d * s + side * u - n * (curl * (s / L) ** 2 + u * u * 4), (n + side * (u * 8)).normalized()
    b.lock(at, L, W, lift, thick, "fur", (.55, b.r.uniform(.88, 1)), b.r.random())
    close(b)


def settle(b):
    """Turns the faces so far outwards. Fur is added afterwards and comes with the right side out, being open underneath."""
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in b.v]
    tag = bm.faces.layers.int.new("i")
    for i, f in enumerate(b.f):
        try:
            bm.faces.new([vs[k] for k in f])[tag] = i
        except ValueError:                                       # the same face twice
            pass
    bm.verts.index_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        b.f[f[tag]] = [v.index for v in f.verts]
    bm.free()


def lathe(b, profile, m, n=14, axis=(0, 0)):
    vs, fs = [], []
    for z, rx, ry, cy in profile:
        for i in range(n):
            t = 2 * math.pi * i / n
            vs.append((axis[0] + rx * math.cos(t), axis[1] + cy + ry * math.sin(t), z))
    for r in range(len(profile) - 1):
        for i in range(n):
            a, c = r * n + i, r * n + (i + 1) % n
            fs.append([a, c, c + n, a + n])
    fs += [list(range(n))[::-1], [len(vs) - n + i for i in range(n)]]
    b.add(vs, fs, m, True)


def soft_min(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


class Soft:
    """Clay for hands and feet: tapered sausages that melt into each other, turned into one smooth skin at the end."""

    def __init__(self, lo, hi, cell=.0055, size=1):
        self.lo, self.cell, self.size = np.array(lo, float), cell, size
        n = np.ceil((np.array(hi) - self.lo) / cell).astype(int) + 1
        self.p = np.stack(np.meshgrid(*[self.lo[i] + np.arange(n[i]) * cell for i in range(3)], indexing='ij'), -1)

    def tube(self, pts, radii, k=.0015, flat=1):
        """One sausage through pts. flat < 1 makes it thinner along y."""
        d = None
        for a, b, ra, rb in zip(pts, pts[1:], radii, radii[1:]):
            s = np.array((1, 1 / flat, 1))
            a, b, p = np.array(a, float) * s, np.array(b, float) * s, self.p * s
            t = np.clip(((p - a) @ (b - a)) / max((b - a) @ (b - a), 1e-9), 0, 1)
            e = (np.linalg.norm(p - a - t[..., None] * (b - a), axis=-1) - ra - (rb - ra) * t) * (1 if flat == 1 else (1 + flat) / 2)
            d = e if d is None else soft_min(d, e, k)
        return d

    def egg(self, c, r):
        r = np.array(r, float)
        q = (self.p - np.array(c, float)) / r
        k0, k1 = np.linalg.norm(q, axis=-1), np.linalg.norm(q / r, axis=-1)
        return k0 * (k0 - 1) / np.maximum(k1, 1e-6)

    def way(self, d, p):
        """The way out of the surface at p, from the clay itself."""
        i = (np.array(p) / self.size - self.lo) / self.cell
        j = np.clip(i.astype(int), 1, np.array(d.shape) - 3)
        f, g = i - j, np.zeros(3)
        for k in np.ndindex(2, 2, 2):
            q = j + k
            g += np.prod(np.where(k, f, 1 - f)) * np.array([d[tuple(q + e)] - d[tuple(q - e)] for e in np.eye(3, dtype=int)])
        return V(g).normalized()

    def skin(self, b, d, m, place, tris=2800):
        """Adds the surface to b, thinned out to about tris triangles; place turns a point of the clay's own space into one of the model."""
        import openvdb
        g = openvdb.FloatGrid(1.0)
        g.copyFromArray(d.astype(np.float32))
        vs, _, quads = g.convertToPolygons(0.0, 0.0)
        me = bpy.data.meshes.new("clay")
        me.from_pydata([tuple((self.lo + v * self.cell) * self.size) for v in vs], [], [[int(i) for i in q] for q in quads])
        ob = bpy.data.objects.new("clay", me)
        bpy.context.scene.collection.objects.link(ob)
        thin = ob.modifiers.new("Thin", "DECIMATE")
        best = None
        for attempt in range(6):                                    # now and then a triangle folds over and shows as a dark notch: take the cleanest try
            thin.ratio = tris * (1 - .013 * attempt) / (2 * len(quads))
            me2 = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
            ways = [self.way(d, v.co) for v in me2.vertices]
            turned = sum(p.normal.dot(ways[p.vertices[0]] + ways[p.vertices[1]] + ways[p.vertices[2]]) < 0 for p in me2.polygons)
            folded = min(turned, len(me2.polygons) - turned)
            if best is None or folded < best[0]:
                best = folded, me2, ways
            if not folded:
                break
        folded, done, ways = best
        if folded:
            print("[note] clay with %d folded triangles" % folded)
        # thinning leaves long triangles, which look like dents when they are shaded by their own normals: take those of the clay
        b.exact = getattr(b, "exact", {})
        for v, way in zip(done.vertices, ways):
            b.exact[len(b.v) + v.index] = (place(*(v.co + way * .01)) - place(*v.co)).normalized()
        b.add([place(*v.co) for v in done.vertices], [list(p.vertices) for p in done.polygons], m, True)
        bpy.data.objects.remove(ob)
        bpy.data.meshes.remove(me)


# Hand space: the wrist is the origin, x towards the thumb, y out of the back of the hand, z towards the fingers.
# The bar runs along x through (0, -.054, .100) times HAND. OrangutanPose has the same numbers.
HAND = 1.12                       # hands are drawn at 1 and grow by this
WRIST, ANKLE = .190, .085       # heights of the two joints in the rest pose
FINGERS = (.056, .0195, -.0175, -.053)


def hand(b, curled, place):
    """A big soft hand. Curled: the fingers wrap a bar of up to 4 cm and the knuckles carry the walk. Open: splayed and nearly flat."""
    c = Soft((-.12, -.15, -.12), (.15, .07, .245), size=HAND)
    palm = c.tube([(0, 0, -.070), (0, 0, 0), (0, 0, .03)], (.040, .043, .047), .01, .88)      # wrist, reaches up into the fur
    for x in FINGERS:
        palm = soft_min(palm, c.tube([(x * .62, -.004, .028), (x, -.006, .096)], (.034, .030)), .022)
    fingers = None
    for i, x in enumerate(FINGERS):
        r = (.0250, .0260, .0255, .0235)[i]
        if curled:
            # an arc around the bar, from the big knuckle to the tip against the palm
            R = .020 + r
            pts = [(x * (1 - .10 * n / 6), -.054 + R * math.cos(math.radians(a)), .100 + R * math.sin(math.radians(a))) for n, a in enumerate((8, 42, 76, 110, 144, 176, 202 - 8 * (i == 3)))]
            radii = (r * 1.03, r, r * 1.05, r, r * .99, r * .95, r * .88)
        else:
            L, out = (.098, .108, .102, .084)[i], (.30, .09, -.11, -.34)[i]
            pts = [(x + math.sin(out) * L * t, y, .096 + math.cos(out) * L * t) for t, y in ((0, -.002), (.36, .006), (.68, -.007), (1, -.0215))]
            radii = (r * 1.03, r, r * .97, r * .86)
        f = c.tube(pts, radii)
        fingers = f if fingers is None else soft_min(fingers, f, .0045)
    if curled:                                                      # filled up inside: a bar goes into the hand, an empty fist shows no window
        palm = soft_min(palm, c.tube([(FINGERS[0] - .003, -.054, .094), (FINGERS[-1] * .9 + .001, -.054, .094)], (.033, .031)), .008)
        thumb = c.tube([(.030, -.012, .022), (.066, -.030, .036), (.074, -.064, .052), (.056, -.092, .062)], (.030, .028, .025, .021))
    else:
        thumb = c.tube([(.030, -.010, .022), (.072, -.014, .046), (.106, -.012, .082), (.120, -.016, .112)], (.031, .028, .0245, .021))
    c.skin(b, soft_min(soft_min(palm, thumb, .014), fingers, .008), "skin_dark", place)


def foot(b, place):
    """A long flat foot. Foot space: the ankle is the origin, x towards the big toe, y up, z towards the toes; the sole is flat at -.085."""
    c = Soft((-.11, -.11, -.12), (.11, .07, .24))
    d = c.tube([(0, .045, .004), (0, -.005, 0), (0, -.046, -.026)], (.040, .042, .043), .012)                      # ankle and heel
    for x in (.030, -.002, -.034):                                                                               # sole and instep
        d = soft_min(d, c.tube([(x * .45, -.046, -.020), (x * 1.15, -.056, .098)], (.038, .031)), .020)
    d = soft_min(d, c.tube([(0, -.006, .008), (.004, -.046, .092)], (.040, .030)), .024)
    toes = None
    for i, (x, r, L) in enumerate(((.052, .0275, .064), (.020, .0235, .084), (-.009, .0225, .082), (-.036, .0215, .072), (-.060, .0200, .054))):
        t = c.tube([(x * .92, -.056, .096), (x, -.052, .096 + L * .55), (x * 1.04, -.0625 + (r - .0225) * .8, .096 + L)], (r, r, r * .98))
        toes = t if toes is None else soft_min(toes, t, .0045)
    d = soft_min(d, toes, .010)
    d = -soft_min(-d, c.p[..., 1] + .085, .008)                                                                  # cut flat
    c.skin(b, d, "skin_dark", place)


def rounded(w, h, r, n=4):
    """Outline of a rounded rectangle, counter-clockwise."""
    return [(sx * (w / 2 - r) + r * math.cos(a), sy * (h / 2 - r) + r * math.sin(a)) for sx, sy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270))
            for a in (math.radians(a0 + 90 * i / n) for i in range(n + 1))]


def glasses(b, hc):
    """Chunky black frame with an inset, slightly bowed lens on each side and thick arms back to the ears."""
    for s in (-1, 1):
        turn = Matrix.Translation(hc + V((s * .063, -.184, .046))) @ Matrix.Rotation(s * .20, 4, 'Z') @ Matrix.Rotation(-.10, 4, 'X')
        w, h, depth = .114, .076, .032
        rings = [(rounded(w, h, .018), -.004), (rounded(w, h, .018), depth), (rounded(w - .007, h - .007, .015), -.0085), (rounded(w - .022, h - .022, .012), -.0085), (rounded(w - .026, h - .026, .011), .002)]
        order, n = (1, 0, 2, 3, 4), len(rings[0][0])
        vs = [(x, y, z) for k in order for (x, z), y in [((px, pz), rings[k][1]) for px, pz in rings[k][0]]]
        fs = [[k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i] for k in range(4) for i in range(n)]
        b.add(vs, fs + [list(range(n))[::-1]], "frame", True, turn)
        lens = [(px, .001 - .004 * (1 - (px / (w / 2)) ** 2), pz) for px, pz in rounded(w - .024, h - .024, .011)]
        b.add(lens + [(0, -.004, 0)], [[i, (i + 1) % n, n] for i in range(n)], "shades", True, turn)
        b.box(hc + V((s * .152, -.100, .054)), (.016, .170, .022), "frame", -s * .16, .006, -.09)
        b.box(hc + V((s * .128, -.172, .061)), (.028, .030, .028), "frame", s * .45, .007)      # hinge
    b.box(hc + V((0, -.191, .056)), (.036, .024, .022), "frame", 0, .008)


def eyes(b, hc):
    """Warm brown eyes under heavy, calm lids. They stay behind the lenses, so with glasses on nothing of them shows."""
    for s in (-1, 1):
        turn = Matrix.Translation(hc + V((s * .056, -.138, .046))) @ Matrix.Rotation(s * .16, 4, 'Z')
        b.ball((0, 0, 0), (.0275, .0275, .0235), "white", 20, 14, 0, True, turn)
        b.ball((-s * .002, -.0165, -.001), (.0165, .0125, .0165), "mouth", 18, 10, 0, True, turn)
        b.ball((-s * .002, -.0225, -.001), (.0095, .0075, .0098), "eye", 14, 8, 0, True, turn)
        b.ball((-s * .002 - .0045, -.0288, .0045), (.0026, .0016, .0026), "white", 8, 6, 0, True, turn)
        n, rows = 20, 6                                             # lids: the upper one covers a good third of the eye, the lower one a rim
        for up, low, rx, ry, rz in ((1, .30, .0312, .0312, .0272), (-1, .66, .0302, .0298, .0258)):
            vs = []
            for i in range(rows + 1):
                h = low + (1 - low) * i / rows
                r = math.sqrt(max(0, 1 - h * h))
                vs += [(rx * r * math.cos(2 * math.pi * j / n), ry * r * math.sin(2 * math.pi * j / n), up * rz * h) for j in range(n)]
            fs = [[i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j] for i in range(rows) for j in range(n)] + [list(range(n))]
            b.add(vs, fs, "skin_tan", True, turn @ Matrix.Rotation(s * -.10 * up, 4, 'Y'))


def face(b, hc):
    """The face as in 04_Design/02_Hero: a big round muzzle that stands out in front, skin round the eyes with two soft brows above
    the glasses, a small nose under the bridge, a long calm smile and round ears. The eyes are a part of their own, see eyes()."""
    from mathutils.bvhtree import BVHTree
    c = Soft((-.17, -.32, -.20), (.17, .03, .15), .006)
    d = c.egg((0, -.090, .040), (.120, .074, .082))
    for s in (-1, 1):
        d = soft_min(d, c.egg((s * .046, -.114, .090), (.054, .038, .026)), .016)                   # brows
    d = soft_min(d, c.egg((0, -.165, -.082), (.134, .120, .090)), .012)
    nose = soft_min(c.egg((-.019, -.240, .006), (.023, .022, .017)), c.egg((.019, -.240, .006), (.023, .022, .017)), .014)
    d = soft_min(d, soft_min(nose, c.egg((0, -.200, .014), (.020, .040, .022)), .014), .018)
    start = len(b.v), len(b.f)
    c.skin(b, d, "skin_tan", lambda x, y, z: hc + V((x, y, z)), 3000)
    shell = BVHTree.FromPolygons(b.v[start[0]:], [[k - start[0] for k in f] for f in b.f[start[1]:]])

    def on(x, z):
        hit, n, _, _ = shell.ray_cast(hc + V((x, -.5, z)), V((0, 1, 0)))
        return hit, n if n.y < 0 else -n
    # the mouth: one thin line that follows the muzzle, corners up
    count, wide = 32, .102
    raw = [on(x, -.092 + .016 * abs(x / wide) ** 2.4) for x in ((2 * i / count - 1) * wide for i in range(count + 1))]
    pts = []
    for i in range(count + 1):                                      # evened out, the skin below is made of triangles
        near = [raw[min(max(i + k, 0), count)] for k in (-2, -1, 0, 1, 2)] if 1 < i < count - 1 else [raw[i]]
        n = sum((q[1] for q in near), V((0, 0, 0))).normalized()
        pts.append((sum((q[0] for q in near), V((0, 0, 0))) / len(near), n, .0056 * (1 - .6 * abs(2 * i / count - 1) ** 4)))
    vs, fs = [], []
    for i, (p, n, r) in enumerate(pts):
        along = (pts[min(i + 1, count)][0] - pts[max(i - 1, 0)][0]).normalized()
        up = n.cross(along).normalized()
        vs += [p + n * (r * .4 * math.cos(a)) + up * (r * math.sin(a)) for a in (0, 1.05, 2.09, 3.14, 4.19, 5.24)]
    for i in range(count):
        fs += [[i * 6 + k, i * 6 + (k + 1) % 6, i * 6 + 6 + (k + 1) % 6, i * 6 + 6 + k] for k in range(6)]
    b.add(vs, fs, "mouth", True)
    for s in (-1, 1):
        p, n = on(s * .016, .001)
        b.ball(p - n * .001, (.0092, .005, .0066), "mouth", 10, 6)
        # ears: a round shell with a hollow, a little forward and out of the hair
        turn = Matrix.Translation(hc + V((s * .171, -.008, -.010))) @ Matrix.Rotation(s * -.50, 4, 'Z') @ Matrix.Rotation(s * -.10, 4, 'Y')
        ear = [(0, .002, .010), (.016, .004, .010), (.028, .012, .012), (.036, .018, .014), (.043, .016, .014), (.047, .006, .012), (.042, -.012, .010), (.020, -.026, .010)]
        n, vs, fs = 18, [], []
        for r, out, _ in ear[1:]:
            vs += [(s * out, r * .98 * math.cos(2 * math.pi * i / n), r * 1.12 * math.sin(2 * math.pi * i / n)) for i in range(n)]
        m = len(ear) - 1
        for k in range(m - 1):
            fs += [[k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i] for i in range(n)]
        fs += [list(range(n)), list(range((m - 1) * n, m * n))]
        b.add(vs, fs, "skin_tan", True, turn)


def orangutan(c):
    """Big round belly, heavy sleeves, large hands and feet: readable from behind while hanging. The torso is two parts that
    overlap by a hand's width, so OrangutanPose can lengthen and bend the spine between them without a gap."""
    root = empty("Orangutan", (0, 0, 0), c)

    def limb(name, seed, profile, axis, origin, rows, cuff, lift=.030, thick=.0075):
        """An arm or leg section: undercoat with a round top, and rows of fur (start, length, width) measured from the top down."""
        b = B(seed)
        wide = max(p[1] for p in profile)
        low = [p[0] for p in profile if p[1] == wide][-1]
        path = Path([(z, max(rx, wide * cuff) if z < low else rx, max(ry, wide * cuff) if z < low else ry, cy) for z, rx, ry, cy in profile], axis)     # sleeves hang, they do not follow the wrist inwards
        lathe(b, [(z, rx * .97, ry * .97, cy) for z, rx, ry, cy in reversed(profile)], "fur", 14, axis)
        settle(b)
        for r, (s, L, W) in enumerate(rows):
            pelt(b, path, s, L, W, lift, thick, .5 * (r % 2), first=r == 0)
        b.soften(b.make(name, c, root, origin, recalc=False), SOFT)

    # ---- pelvis: seat, belly, and an inner body that reaches up inside the chest
    b = B(3)
    seat = [(.690, .140, .118, .000), (.640, .172, .146, -.006), (.580, .194, .168, -.010), (.520, .202, .180, -.008), (.460, .196, .176, -.002), (.410, .168, .150, .000), (.370, .112, .104, .000), (.350, .045, .042, .000)]
    lathe(b, [(z, rx * .97, ry * .97, cy) for z, rx, ry, cy in reversed(seat)] + [(.74, .125, .110, 0), (.82, .080, .070, 0)], "fur", 22)
    o = len(b.v)
    b.ball(Belly.C, Belly.R, "fur", 32, 24)
    b.paint = {i: fur_uv(.62 + .3 * bareness(b.v[i]), .5, bareness(b.v[i])) for i in range(o, len(b.v))}
    for k in range(2):                                              # navel: a small soft cross
        b.ball((0, -.2655, .528), ((.0085, .003, .0035), (.0035, .003, .0095))[k], "mouth", 8, 6)
    settle(b)
    path = Belly([(z, max(rx, .118) if z < .5 else rx, max(ry, .108) if z < .5 else ry, cy) for z, rx, ry, cy in seat])      # rounds off under the seat without the tips running together

    def inwards(t):                                                 # beside the belly the tips turn over its edge
        return .48 * math.copysign(1, math.cos(t)) * max(0, 1 - max(front(t) - .8, 0) / .8)
    for r, (s, L, W) in enumerate(((.330, .080, .070), (.292, .090, .072))):     # the lower edge of the belly
        pelt(b, path, s, L, W, .010, .005, .5 * (r % 2), lambda t, z: front(t) > 1.1, .06)
    for r, (s, L, W) in enumerate(((.005, .230, .130), (.080, .240, .136), (.158, .225, .134), (.232, .170, .118))):
        pelt(b, path if r < 3 else Belly(seat), s, L, W, .026 - .003 * r, .008, .5 * (r % 2), lambda t, z: front(t) < max(opening(z - .10), .98 if z < .62 else 0), swirl=inwards)
    pelt(b, Path(seat), .290, .110, .085, .010, .005, 0, lambda t, z: front(t) < 1.0)                    # closes the seat from below
    b.soften(b.make("Pelvis", c, root, (0, 0, .46), recalc=False), SOFT)
    # ---- chest: shoulders, mane and the upper back, down over the waist
    b = B(4)
    trunk = [(.930, .060, .058, .012), (.905, .118, .100, .014), (.870, .186, .138, .016), (.820, .228, .160, .014), (.760, .234, .178, .006), (.690, .226, .190, -.002), (.620, .214, .192, -.006), (.560, .196, .180, -.006), (.510, .160, .150, -.004)]
    lathe(b, [(z, rx * .97, ry * .97, cy) for z, rx, ry, cy in reversed(trunk)], "fur", 22)
    for s in (-1, 1):                                               # rounded shoulders fill the joint when an arm goes up
        b.ball((s * .205, .005, .785), (.092, .088, .092), "fur", 14, 10)
    settle(b)
    path = Belly([(z, max(rx, .226) if z < .70 else rx, max(ry, .204) if z < .70 else ry, cy) for z, rx, ry, cy in trunk])     # hangs over the pelvis like a jacket, it does not follow the waist in
    for r, (s, L, W) in enumerate(((.005, .215, .118), (.078, .235, .132), (.158, .240, .138), (.240, .225, .136), (.315, .185, .126))):
        pelt(b, path, s, L, W, .029 - .004 * r, .008, .5 * (r % 2), lambda t, z: front(t) < opening(z - .05), first=r == 0, short=lambda t: .64 if front(t) < .5 else .85 if front(t) < .9 else 1, swirl=inwards)
    for s in (-1, 1):
        cap = Path(dome((s * .205, .005, .785), .094), (s * .205, .005))
        pelt(b, cap, .055, .220, .128, .022, .006, 0, lambda t, z: math.cos(t) * s < -.30, first=True)
        for y, out, back, w in ((-.045, .195, -.050, .110), (.012, .215, .006, .122), (.070, .200, .058, .116)):      # from the neck over the shoulder
            p = V((s * .085, y, .905 - .6 * abs(y - .012)))
            free_lock(b, p, V((s * (.085 + out), y + back * .4, .885 - .5 * abs(back))), V((s * .35, back * 3, 1)), w, .012, .006, .045)
    b.soften(b.make("Chest", c, root, (0, 0, .63), recalc=False), SOFT)

    head(c, root)
    empty("Ends", (0, 0, 0), c, root)                                # carries hands and feet, so a stretched arm cannot deform them
    # ---- limbs
    for s, tag in ((1, "L"), (-1, "R")):
        sx, hx = s * .245, s * .115
        limb("UpperArm" + tag, 11 + s, [(.884, .012, .012, 0), (.876, .044, .042, 0), (.852, .074, .071, 0), (.800, .091, .089, 0), (.730, .094, .092, 0), (.650, .090, .088, 0), (.570, .085, .083, 0), (.500, .078, .076, 0), (.455, .056, .054, 0)],
             (sx, 0), (sx, 0, .80), ((.008, .205, .108), (.085, .225, .116), (.172, .220, .116), (.258, .195, .108)), .92)
        limb("Forearm" + tag, 21 + s, [(.580, .012, .012, 0), (.570, .046, .044, 0), (.540, .072, .070, 0), (.480, .090, .088, 0), (.400, .096, .093, 0), (.310, .090, .087, 0), (.262, .074, .071, 0), (.236, .046, .044, 0)],
             (sx, 0), (sx, 0, .50), ((.020, .205, .108), (.100, .220, .116), (.184, .205, .114), (.264, .160, .098)), .90)
        limb("Thigh" + tag, 31 + s, [(.550, .012, .012, 0), (.541, .050, .052, 0), (.508, .084, .088, 0), (.450, .100, .105, 0), (.380, .101, .106, 0), (.310, .092, .096, 0), (.240, .080, .082, 0), (.205, .056, .058, 0)],
             (hx, 0), (hx, 0, .45), ((.028, .210, .116), (.108, .225, .122), (.190, .205, .118), (.264, .155, .102)), .92)
        limb("Shin" + tag, 41 + s, [(.318, .012, .012, 0), (.310, .046, .048, 0), (.284, .070, .074, 0), (.230, .083, .087, 0), (.170, .078, .082, 0), (.125, .064, .066, 0), (.095, .048, .050, 0)],
             (hx, 0), (hx, 0, .245), ((.020, .165, .102), (.085, .165, .106), (.152, .130, .096)), .94)
        for name, curled in (("Hand", True), ("HandOpen", False)):  # two hands on one wrist, Unity shows one of them
            b = B(1)
            hand(b, curled, lambda x, y, z: V((sx + s * y, -x, WRIST - z)))
            b.soften(b.make(name + tag, c, root, (sx, 0, WRIST)), 0)
        b = B(1)
        foot(b, lambda x, y, z: V((hx - s * x, -z, ANKLE + y)))
        b.soften(b.make("Foot" + tag, c, root, (hx, 0, ANKLE)), 0)


def head(c, root):
    """Skull, face and ears with the side locks and the nape. What can be covered or taken off is a part of its own: HeadCrown is
    everything under a cap, HeadGlasses the sunglasses, HeadEyes what is behind them."""
    hc = V((0, -.03, 1.0))
    b = B(5)
    b.ball(hc, (.150, .145, .160), "fur", 24, 16)
    face(b, hc)
    settle(b)
    hair = Path([(hc.z + z, rx, ry, hc.y) for z, rx, ry in ((.168, .012, .012), (.160, .050, .048), (.135, .092, .089), (.090, .131, .127), (.035, .153, .149), (-.025, .156, .152), (-.080, .144, .140), (-.125, .122, .118), (-.160, .096, .094))])
    full = Path([(hc.z + z, rx, ry, hc.y + .004) for z, rx, ry in ((.178, .012, .012), (.171, .054, .052), (.145, .101, .098), (.095, .143, .139), (.035, .164, .160), (-.025, .162, .158), (-.080, .146, .142))])      # the hair a cap covers is thicker
    # side locks and nape, below the line of a cap; they stay clear of the muzzle and the glasses and part round the ears
    def hole(t, z):
        f = front(t)
        return f < 1.15 or (f < 1.45 and z > hc.z + .045) or (1.15 < f < 1.76 and z < hc.z + .07)
    for r, (s, L, W) in enumerate(((.180, .200, .096), (.250, .205, .104), (.325, .185, .102))):
        pelt(b, hair, s, L, W, .024, .008, .5 * (r % 2), hole, closed=True)
    for s in (-1, 1):                                               # cheeks: short locks from under the glasses down and back, below the ear
        for y, z, L, w, back in ((-.088, .012, .105, .056, .030), (-.066, -.030, .125, .062, .045), (-.086, -.070, .100, .056, .030), (-.030, -.055, .130, .066, .050)):
            k = math.sqrt(max(.05, 1 - (y / .150) ** 2 - (z / .165) ** 2))
            p = hc + V((s * .150 * k, y, z))
            n = V((p.x / .0225, (p.y - hc.y) / .0225, (p.z - hc.z) / .0272)).normalized()
            free_lock(b, p + n * .004, p + V((s * .022, back, -L)), n, w, .012, .006)
    b.soften(b.make("Head", c, root, (0, 0, .89), recalc=False), SOFT)
    # the hair a cap covers: fringe, crown and tufts that stand up
    b = B(6)
    top = [(z, rx * .965, ry * .965, cy) for z, rx, ry, cy in (full.row(s) for s in (.128, .110, .090, .068, .045, .022, .004))]
    lathe(b, top, "fur", 20)
    settle(b)
    pelt(b, full, .125, .190, .096, .020, .007, 0, lambda t, z: front(t) < 1.78, closed=True)
    pelt(b, full, .092, .132, .062, .024, .006, 0, lambda t, z: front(t) > 1.0, short=lambda t: .76 + .30 * min(front(t) / .8, 1), swirl=lambda t: .42 * math.copysign(min(front(t) / .4, 1), -math.cos(t)), closed=True)      # fringe, parted in the middle
    pelt(b, full, .088, .175, .088, .026, .006, .5, lambda t, z: not .70 < front(t) < 1.60, closed=True)
    pelt(b, full, .060, .185, .096, .030, .007, .5, lambda t, z: front(t) < 1.40, closed=True)
    # the whorl: tufts from one point that fall over the head, and a few short ones that stand up
    pelt(b, full, .022, .175, .098, .034, .007, .3, first=True, short=lambda t: .70 if front(t) < .9 else 1, closed=True)
    for n, out, rise, start, w, curl in ((9, .188, .018, .010, .102, .046), (6, .125, .072, .006, .086, .026)):
        for i in range(n):
            t = 2 * math.pi * (i + .5 * (n == 5)) / n + .35
            o = V((math.cos(t), math.sin(t), 0))
            k = b.r.uniform(.85, 1.15) * (1 if o.y > -.3 else .75)
            p = hc + V((0, .004, .168)) + o * start
            free_lock(b, p, p + o * out * k + V((0, .012, rise * k + b.r.uniform(-.012, .015))), V((0, 0, 1)) + o * .25, w, .006, .006, curl)
    b.soften(b.make("HeadCrown", c, root, (0, 0, .89), recalc=False), SOFT)
    for name, make in (("HeadGlasses", glasses), ("HeadEyes", eyes)):
        b = B(7)
        make(b, hc)
        settle(b)
        b.make(name, c, root, (0, 0, .89), recalc=False)
    empty("HeadSocket", hc + V((0, 0, .055)), c, root)               # middle of the skull at the line of a cap, up out of the crown




# Every part hangs directly under its root: the FBX axis conversion misplaces deeper children.
# SandboxModelImport joins the parts into a skeleton when Unity imports them.
def build():
    c = collection("Orangutan")
    orangutan(c)
    export(c, "Orangutan.fbx", True)
    c = collection("GolfCart")
    golf_cart(c)
    export(c, "GolfCart.fbx", True)
    c = collection("Props")
    props(c)
    export(c, "Props.fbx", True)
