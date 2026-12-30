"""Street kit as single pieces: trees, lamps, planters, bollards, promenade railing, bench and canopies. Each piece is its own
object at the origin of the file; the coordinator turns them into prefabs and places them by hand in the Unity Editor. Nothing
here lays out a street.

Names: Street_* are the visible pieces, COL_* are collision only. Pivots are at ground level (promenade railing: at the foot of
its first post), canopies hang from the wall like Cafe_Awning. Parts that carry a hold keep the place the hold had in Level.fbx:
the arm of the lamp ends at y 1.1, z 4.6, the limb of the tree runs from (0, -.1, 3.16) to (0, 1.7, 3.71).
"""
import math
import random

import bpy
from mathutils import Matrix
from osb_core import UP, V, collection, export, world
from osb_cafe import K, awning_piece, planter_piece

LEAVES = ("leaf_lime", "leaf_b", "leaf_a", "leaf_c")             # from sunlit to shaded


class S(K):
    """The café's builder with round shapes added, and with a parent and a pivot for parts of a vehicle or prop."""

    def loft(self, rings, m, normals, closed=True, smooth=True):
        """Skin over rings of equally many points. normals has the same shape."""
        o, n = len(self.v), len(rings[0])
        self.v += [V(p) for r in rings for p in r]
        for i, q in enumerate(q for r in normals for q in r):
            self.nv[o + i] = V(q).normalized()
        k = self.mi(m)
        for a in range(len(rings) - 1):
            for j in range(n if closed else n - 1):
                b = (j + 1) % n
                self.f.append([o + a * n + j, o + a * n + b, o + (a + 1) * n + b, o + (a + 1) * n + j])
                self.m.append(k)
                self.s.append(smooth)

    def tube(self, pts, rs, m, n=8, caps=(True, True), flat=1.0):
        """Round bar along a path, with a radius per point. flat < 1 squeezes it."""
        P = [V(p) for p in pts]
        rs = rs if hasattr(rs, "__len__") else [rs] * len(P)
        tan = [(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized() for i in range(len(P))]
        a = tan[0].orthogonal().normalized()
        rings, nor = [], []
        for p, t, r in zip(P, tan, rs):
            a = (a - t * a.dot(t)).normalized()
            b = t.cross(a)
            d = [a * math.cos(2 * math.pi * i / n) + b * math.sin(2 * math.pi * i / n) * flat for i in range(n)]
            rings.append([p + q * r for q in d])
            nor.append(d)
        self.loft(rings, m, nor)
        for on, ring, t in ((caps[0], rings[0], -tan[0]), (caps[1], rings[-1], tan[-1])):
            if on:
                self.quad(ring, t, m)

    def soft(self, c, size, r, m, rot=None, n=2):
        """Box with truly round edges (radius r, n steps), for cushions and moulded plastic. 12n + ... triangles."""
        h = [max(s / 2 - r, 0) for s in size]
        r3 = [min(r, s / 2) for s in size]
        rot = rot or Matrix.Identity(3)
        c = V(c)
        rings, nor = [], []
        for half in (-1, 1):
            for i in range(n + 1):
                e = math.pi / 2 * (i / n - 1 if half < 0 else i / n)
                R, N = [], []
                for q in range(4):
                    for j in range(n + 1):
                        t = math.pi / 2 * (q + j / n)
                        d = V((math.cos(e) * math.cos(t), math.cos(e) * math.sin(t), math.sin(e)))
                        s = (1 if q in (0, 3) else -1, 1 if q in (0, 1) else -1, half)
                        R.append(c + rot @ V([s[k] * h[k] + d[k] * r3[k] for k in range(3)]))
                        N.append(rot @ d)
                rings.append(R)
                nor.append(N)
        rings, nor = rings[1:-1], nor[1:-1]                                  # the two poles are the flat top and bottom
        self.loft(rings, m, nor)
        for i, s in ((0, -1), (-1, 1)):
            top = []
            for q in range(4):
                sx, sy = (1 if q in (0, 3) else -1), (1 if q in (0, 1) else -1)
                top.append(c + rot @ V((sx * h[0], sy * h[1], s * size[2] / 2)))
            up = rot @ V((0, 0, s))
            k = n + 1
            for q in range(4):                                               # corner fan and the slope beside it
                ring, nn = rings[i], nor[i]
                for j in range(n):
                    self.quad([ring[q * k + j], ring[q * k + j + 1], top[q]], [nn[q * k + j], nn[q * k + j + 1], up], m)
                a, b = q * k + n, (q + 1) % 4 * k
                self.quad([ring[a], ring[b], top[(q + 1) % 4], top[q]], [nn[a], nn[b], up, up], m)
            self.quad(top, up, m)

    def broad(self, b, tip, n, W, m, under, soft=None, arch=.12, fold=.20):
        """Broad pointed leaf from b to tip with a smooth outline: 12 triangles. n is the side the light falls on; soft is
        the direction the whole bunch faces, so that a crown is lit as one round shape and not leaf by leaf."""
        b, tip, n = V(b), V(tip), V(n)
        d = tip - b
        L = d.length
        d /= L
        s = d.cross(n)
        if s.length < 1e-3:
            s = d.orthogonal()
        s.normalize()
        n = s.cross(d).normalized()
        w = W / 2
        mid = lambda t: b + d * L * t + n * L * arch * 4 * t * (1 - t)
        M, side = mid(.5), ((.17, .70), (.44, 1), (.76, .62))
        bow = lambda t: n * L * arch * (2 - 4 * t)                           # slope of the arch, for the normals
        for sg in (-1, 1):
            E = [mid(t) + s * sg * w * k + n * w * fold * k * .5 for t, k in side]
            o = len(self.v)
            self.add([b, M, tip, *E], [[0, 3, 1], [1, 3, 4], [1, 4, 5], [1, 5, 2]], m, True)
            for i, (t, k) in enumerate(((0, 0), (.5, 0), (1, 0), *side)):
                q = (n - s * sg * (fold * 1.6 if k == 0 else fold * .7) + s * sg * k * .30 - d * (bow(t).length if t < .5 else -bow(t).length) / L * 1.2).normalized()
                self.nv[o + i] = (q + V(soft) * 1.1).normalized() if soft else q
        o = len(self.v)
        E = [mid(.44) + s * sg * w * .97 + n * w * fold * .5 for sg in (-1, 1)]
        self.add([b, E[0], tip, E[1], M], [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4]], under, True)
        for i in range(5):
            self.nv[o + i] = (-n + (V(soft) * .5 if soft else V((0, 0, 0)))).normalized()

    def solid(self, me, m, xf=None):
        """Adds a finished mesh with its normals."""
        xf = xf or Matrix.Identity(4)
        R = xf.to_3x3()
        o = len(self.v)
        self.add([v.co for v in me.vertices], [list(p.vertices) for p in me.polygons], m, True, xf)
        acc = [V((0, 0, 0)) for _ in me.vertices]
        for p in me.polygons:
            for l in p.loop_indices:
                acc[me.loops[l].vertex_index] += me.corner_normals[l].vector
        for i, q in enumerate(acc):
            self.nv[o + i] = (R @ q).normalized()

    def make(self, name, coll, parent=None, origin=(0, 0, 0), **kw):
        ob = super().make(name, coll)
        o = V(origin)
        if o.length:
            ob.data.transform(Matrix.Translation(-o))
        if parent:
            ob.parent = parent
        ob.location = o - (world(parent) if parent else V((0, 0, 0)))
        return ob


def bevelled(outline, x0, x1, width, segments=3, axis='x'):
    """A 2D outline (y, z) pulled along x, with rounded edges and the normals of a moulded part. Returns a mesh."""
    n = len(outline)
    me = bpy.data.meshes.new("tmp")
    me.from_pydata([(x, y, z) for x in (x0, x1) for y, z in outline], [], [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n))[::-1], list(range(n, 2 * n))])
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("tmp", me)
    bpy.context.scene.collection.objects.link(ob)
    md = ob.modifiers.new("b", 'BEVEL')
    md.width, md.segments, md.limit_method, md.angle_limit, md.harden_normals = width, segments, 'ANGLE', math.radians(32), True
    bpy.context.view_layer.update()
    out = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(ob)
    bpy.data.meshes.remove(me)
    return out


# ---------------------------------------------------------------- trees
# rows of leaves from the top down: number, angle from straight up at the root and at the tip, distance from the middle there
ROWS = ((6, 6, 54, .92, 1.12), (9, 30, 77, .92, 1.20), (10, 56, 104, .88, 1.22), (9, 80, 130, .80, 1.12), (5, 108, 160, .64, .94))
def bunch(b, C, r, rz, low, high, lean=(0, 0, 0), rows=ROWS, keep=None):
    """Dome of drooping leaves, laid like shingles. low and high: height of the whole crown, for the shades of green.
    keep(p): False where no leaf may hang, such as in front of a hold."""
    C = V(C)
    b.ball(C + UP * rz * .16, (r * .44, r * .44, rz * .44), "leaf_c", 7, 4)
    E = lambda th, ph: V((r * math.sin(th) * math.cos(ph), r * math.sin(th) * math.sin(ph), rz * math.cos(th)))
    off = b.r.random() * 6
    out = V((C.x, C.y, 0))
    for k, (n, t0, t1, k0, k1) in enumerate(rows):
        for i in range(n):
            ph = off + k * 2.4 + 2 * math.pi * (i + b.r.uniform(-.16, .16)) / n
            a, e = math.radians(t0 + b.r.uniform(-4, 4)), math.radians(t1 + b.r.uniform(-7, 7))
            p, q = C + E(a, ph) * k0, C + E(e, ph + b.r.uniform(-.12, .12)) * (k1 * b.r.uniform(.94, 1.06))
            if keep and not (keep(p) and keep(q) and keep((p + q) / 2)):
                continue
            m = (p + q) / 2
            face = V((m.x - C.x, m.y - C.y, (m.z - C.z) * r / rz * 1.0)).normalized()
            h = (m.z - low) / (high - low)
            v = .80 * math.cos((a + e) / 2) + .55 * (h - .5) + .10 * (1 if out.length > .3 and face.dot(out.normalized()) > .3 else 0) + b.r.uniform(-.20, .20)
            c = 0 if v > .34 else 1 if v > -.06 else 2 if v > -.55 else 3
            L = (q - p).length
            b.broad(p, q, face, L * b.r.uniform(.68, .80), LEAVES[c], LEAVES[min(c + 1, 3)], (face + UP * .25).normalized() * .5, .13, .34)


def tree(c, name, seed, limb=False):
    """Street tree, 6.6 m. The bark is no wider than the collision that COL_TreeTrunks of the level gives every trunk."""
    b = S(seed)
    fork = 2.35
    b.tube([(0, 0, -.12), (0, 0, .05), (.01, 0, .35), (.03, .01, 1.3), (.03, .01, fork), (.03, 0, fork + .5)], [.25, .215, .175, .155, .160, .10], "bark", 10, (False, True))
    low, high = 3.3, 6.75
    # lower ring, upper ring, top: (angle, distance from the trunk, height, size)
    turn = b.r.random() * 1.2 if not limb else math.radians(90 + 36)
    dome = [(turn + i * 1.2566 + b.r.uniform(-.10, .10), 1.58 + b.r.uniform(-.12, .12), 4.18 + b.r.uniform(-.16, .16), .86 + b.r.uniform(-.05, .05)) for i in range(5)]
    dome += [(turn + .6 + i * 1.571 + b.r.uniform(-.15, .15), .88 + b.r.uniform(-.08, .08), 5.12 + b.r.uniform(-.14, .18), .80 + b.r.uniform(-.05, .05)) for i in range(4)]
    dome += [(b.r.random() * 6, .12, 6.00, .78)]
    keep = None
    if limb:                                                                # nothing hangs where the hands and the arms go
        dome = [(a, d, z + (.36 if i in (0, 4) else 0), s) for i, (a, d, z, s) in enumerate(dome)]
        keep = lambda p: not (abs(p.x) < .55 and p.y > .25 and p.z < 3.95) and not (abs(p.x) < 1.0 and p.y > .1 and p.z < 3.62)
    for i, (a, d, z, s) in enumerate(dome):
        C = V((d * math.cos(a), d * math.sin(a), z))
        if i < 9:
            base = fork - .10 + (.12 * (i % 3) if i < 5 else .45)
            knee = V((C.x * .42, C.y * .42, base + (z - base) * .52))
            b.tube([(.03 + C.x * .02, C.y * .02, base), (C.x * .16 + .02, C.y * .16, base + (z - base) * .22), knee, C - UP * .15], [.095, .080, .058, .030] if i < 5 else [.070, .060, .045, .025], "bark", 6, (False, False))
        bunch(b, C, s, s * .84, low, high, keep=keep)
    if limb:
        b.tube([(0, -.1, 3.16), (0, .5, 3.343), (0, 1.1, 3.527), (0, 1.7, 3.71), (0, 1.98, 3.84)], [.10, .083, .067, .05, .022], "bark", 8, (False, True))
        bunch(b, (0, 1.95, 3.86), .52, .42, low, high, rows=((5, 6, 62, .88, 1.14), (6, 40, 100, .84, 1.22), (6, 78, 140, .70, 1.05)), keep=lambda p: not (p.y < 1.45 and p.z < 3.85))
    b.make(name, c)
    k = S()
    k.cyl((0, 0, -.1), (0, 0, 3), .2, None, "bark", 6)
    if limb:
        k.cyl((0, -.1, 3.16), (0, 1.7, 3.71), .10, .05, "bark", 6)
        k.make("COL_Street_TreeLimb", c) if name.endswith("A") else None
    elif name.endswith("A"):
        k.make("COL_Street_Tree", c)


# ---------------------------------------------------------------- lamp and banner
def waves(b, P, N, m, w=.40, gap=.135, t=.045):
    """The town's sign: three zigzag waves with round corners. P(u, v) gives the point of the surface u right, v up of the middle."""
    line = []
    for i in range(5):                                                       # up, down, up, down with a soft turn at each corner
        u, v = (i / 4 - .5) * w, (.040 if i % 2 else -.040) * w / .40
        if 0 < i < 4:
            line += [(u - w * .035, v * .72), (u, v), (u + w * .035, v * .72)]
        else:
            line.append((u, v))
    for j in (-1, 0, 1):
        for (u0, v0), (u1, v1) in zip(line, line[1:]):
            v2, v3 = v0 + j * gap * w / .40, v1 + j * gap * w / .40
            h = t * w / .40 * .74
            b.quad([P(u0, v2 - h), P(u1, v3 - h), P(u1, v3 + h), P(u0, v2 + h)], N, m)


def lamp(c):
    m = "black_metal"
    b = S(40)
    b.lathe([(.20, .08, m), (.205, .16, m), (.205, .21, m), (.185, .24, m), (.150, .74, m), (.140, .78, m), (.098, .805, m), (.092, .84, m), (.090, 2.10, m), (.082, 2.14, m), (.074, 2.18, m), (.066, 4.05, m)], 12)
    # the arm: the same half circle as before, 1.1 m to the shade
    arc = [V((0, .55 * (1 - math.cos(t)), 4.6 + .55 * math.sin(t))) for t in [math.pi * i / 13 for i in range(14)]]
    b.tube([(0, 0, 4.0)] + arc, [.064] + [.064 - .016 * i / 13 for i in range(14)], m, 9, (False, False))
    for z in (4.02, 2.68):                                                   # rings that carry the banner
        b.lathe([(.07, z - .035, m), (.086, z - .035, m), (.090, z - .028, m), (.090, z + .028, m), (.086, z + .035, m), (.06, z + .035, m)], 10)
    x = Matrix.Translation((0, 1.1, 0))
    g = "lamp_glow"
    b.lathe([(.262, 4.365, m), (.12, 4.45, m), (0, 4.46, m)][::-1], 14, x)                 # inside of the shade
    b.lathe([(.262, 4.365, m), (.290, 4.350, m), (.298, 4.365, m), (.278, 4.425, m), (.225, 4.485, m), (.150, 4.525, m), (.082, 4.545, m), (.072, 4.60, m), (.080, 4.605, m), (.080, 4.635, m), (.045, 4.650, m)], 16, x)
    b.lathe([(0, 4.185, g), (.085, 4.205, g), (.145, 4.255, g), (.170, 4.325, g), (.155, 4.40, g)], 12, x, 95)
    b.make("Street_Lamp", c)
    k = S()
    k.cyl((0, 0, 0), (0, 0, .78), .19, .15, m, 8)
    k.cyl((0, 0, .7), (0, 0, 4.6), .085, .066, m, 8)
    k.pipe(arc[::3][:4] + [arc[-1]], .05, m, 6)
    k.cyl((0, 1.1, 4.60), (0, 1.1, 4.365), .08, .265, m, 10)
    k.make("COL_Street_Lamp", c)

    b = S(41)                                                                # banner on the arm's side, readable from both ends of the street
    y0, y1, z0, z1, f = .115, .745, 2.70, 4.0, "banner_navy"
    for s in (-1, 1):
        n = 4
        for i in range(n):                                                   # hangs a little hollow
            a, d = i / n, (i + 1) / n
            X = lambda t: s * .008 + .020 * math.sin(math.pi * t)
            P = lambda t, z: (X(t), y0 + (y1 - y0) * t, z)
            nn = lambda t: V((s, -s * .10 * math.cos(math.pi * t), 0))
            b.quad([P(a, z0), P(d, z0), P(d, z1), P(a, z1)], [nn(a), nn(d), nn(d), nn(a)], f)
        waves(b, lambda u, v: (s * .013 + .020 * math.sin(math.pi * (u / (y1 - y0) + .5)), (y0 + y1) / 2 + u, 3.36 + v), (s, 0, 0), "white", .43)
    for y, q in ((y0, -1), (y1, 1)):
        b.quad([(-.008, y, z0), (.008, y, z0), (.008, y, z1), (-.008, y, z1)], (0, q, 0), f)
    for z in (z0, z1):
        b.tube([(0, y0 - .005, z), (0, y1 + .005, z)], .026, f, 8)
        b.tube([(0, .05, z), (0, y1 + .035, z)], .013, "black_metal", 6)
        b.ball((0, y1 + .04, z), .022, "black_metal", 6, 4)
    b.make("Street_LampBanner", c)


# ---------------------------------------------------------------- planters
def blossom(b, c, r, up, m="hydrangea", deep="hydrangea_deep"):
    """Hydrangea head of thick round petals: one on top, six round it, seven that hang. Every petal is shaded as a cushion."""
    c, up = V(c), V(up).normalized()
    b.ball(c - up * r * .10, r * .80, deep, 7, 4)
    a = up.orthogonal().normalized()
    t = up.cross(a)
    off = b.r.random() * 6
    for n, th, size, lift in ((1, 0, .37, 1.00), (6, 50, .43, .96), (7, 92, .47, .88)):
        for i in range(n):
            ph = off * (n % 5) + 2 * math.pi * i / n
            th2 = math.radians(th + b.r.uniform(-5, 5))
            side = a * math.cos(ph) + t * math.sin(ph)
            d = up * math.cos(th2) + side * math.sin(th2)
            down = -up * math.sin(th2) + side * math.cos(th2) if n > 1 else side
            w = d.cross(down)
            C, R = c + d * r * lift, r * size * b.r.uniform(.95, 1.05)
            o = len(b.v)
            k = 7
            ring = []
            for j in range(k):
                h = 2 * math.pi * j / k
                u, v = math.cos(h), math.sin(h)
                wide = 1 if u > -.3 else .80                                 # narrower where the petals meet
                ring.append((down * u * 1.05 + w * v * wide, u))
            b.add([C + d * R * .26] + [C + q * R - d * R * .38 for q, u in ring], [[0, j + 1, (j + 1) % k + 1] for j in range(k)], m, True)
            b.nv[o] = d
            for j, (q, u) in enumerate(ring):
                b.nv[o + 1 + j] = (d * .36 + q.normalized() * .93).normalized()


def bed(b, w, d, z, heads, counts, r, hh):
    """Hydrangeas over a planter w by d with the soil at z. heads: rows of (number, y share, height), counts: leaves per tier."""
    rx, ry = w / 2 - .10, d / 2 - .09
    o = len(b.v)
    b.ball((0, 0, 0), 1, "leaf_c", 12, 5)
    for i in range(o, len(b.v)):
        p = b.v[i]
        b.v[i] = V((math.copysign(abs(p.x) ** .55, p.x) * rx * .95, math.copysign(abs(p.y) ** .7, p.y) * ry * .95, z - .02 + p.z * hh * .60))
    rim = lambda t: V((math.copysign(abs(math.cos(t)) ** .5, math.cos(t)), math.copysign(abs(math.sin(t)) ** .5, math.sin(t)), 0))
    for lvl, n in enumerate(counts):
        for i in range(n):
            t = 2 * math.pi * (i + .5 * (lvl % 2) + b.r.uniform(-.22, .22)) / n
            e = rim(t)
            if n > 8 and abs(e.x) < .98:                                     # leaves spread along the long sides evenly
                e.x = -1 + 2 * ((i + .5 * (lvl % 2)) % (n / 2) + b.r.uniform(-.2, .2)) / (n / 2)
                e.x = max(-1, min(1, e.x))
            k = (1.0, .80, .50)[lvl]
            p = V((e.x * rx * k * .84, e.y * ry * k * .70, z + hh * (.30, .56, .84)[lvl]))
            out = V((e.x * .55 * (abs(e.x) ** 3 + .15), e.y, 0)).normalized()
            out = Matrix.Rotation(b.r.uniform(-.45, .45), 3, 'Z') @ out
            L = b.r.uniform(.27, .35) * (1.0, 1.0, .85)[lvl]
            rise = (-.12, .20, .55)[lvl] + b.r.uniform(-.12, .16)
            q = p + (out + UP * rise).normalized() * L
            face = (UP * 1.0 + out * (.75, .35, .1)[lvl]).normalized()
            m = LEAVES[b.r.choice(((1, 2, 2, 3), (1, 1, 2, 2), (0, 1, 1, 2))[lvl])]
            b.broad(p, q, face, L * .72, m, "leaf_c", (out * .5 + UP).normalized(), .16, .26)
    for n, fy, fz in heads:
        for i in range(n):
            x = (-1 + 2 * (i + .5) / n) * (rx + .02) + b.r.uniform(-.04, .04)
            y = fy * ry + b.r.uniform(-.03, .03)
            p = V((x, y, z + hh * fz * (1 - .22 * abs(x / rx) ** 2.5) + b.r.uniform(-.03, .03)))
            blossom(b, p, r * b.r.uniform(.88, 1.10), V((x / rx * .35, y / ry * .45, 1)))


def planters(c):
    """The same width, depth and height as the ones in the level's StreetFurniture, so walking and driving round them stays the same."""
    for name, w, d, heads, counts, seed in (("Long", 1.74, .76, ((4, -.62, .92), (3, .05, 1.26), (4, .68, .92)), (28, 22, 14), 50), ("Square", .92, .76, ((2, -.55, .95), (2, .02, 1.28), (2, .62, .95)), (18, 14, 8), 51)):
        b = S(seed)
        planter_piece(b, w - .06, d - .06, .52)
        bed(b, w - .06, d - .06, .44, heads, counts, .135, .40)
        b.make("Street_Planter" + name, c)
        k = S()
        k.hull((0, 0, .26), (w, d, .52))
        k.hull((0, 0, .66), (w - .22, d - .22, .28))
        k.make("COL_Street_Planter" + name, c)


# ---------------------------------------------------------------- wood along the promenade
def bollards(c):
    b = S(60)                                                                # with the yellow cap that marks the cart lane
    b.rbox((0, 0, .435), (.27, .27, .87), "cedar", .022)
    b.soft((0, 0, .895), (.30, .30, .085), .028, "grip", None, 2)
    b.make("Street_Bollard", c)
    b = S(61)
    b.rbox((0, 0, .47), (.27, .27, .94), "cedar", .030)
    b.make("Street_BollardPlain", c)


def railing(c):
    """Three planks, posts every 3 m. The top plank keeps its height and place: z 1.295 to 1.425 over the deck line, 12 cm deep."""
    def post(b, x):
        b.rbox((x, 0, .765), (.21, .21, 1.37), "cedar", .022)
        b.rbox((x, 0, 1.462), (.245, .245, .05), "cedar", .016)
    for name, n in (("Rail3", 1), ("Rail12", 4)):
        b = S(62)
        for i in range(n):
            post(b, i * 3)
            for z, h in ((.62, .135), (1.02, .135), (1.36, .13)):
                b.rbox((i * 3 + 1.5, 0, z), (2.80, .10 if z < 1.3 else .12, h), "cedar", .018)
        b.make("Street_" + name, c)
        k = S()
        for i in range(n):
            k.hull((i * 3, 0, .75), (.21, .21, 1.42))
        for z in (.62, 1.02, 1.36):
            k.hull((n * 1.5, 0, z), (n * 3, .12, .13))
        k.make("COL_Street_" + name, c)
    b = S(63)
    post(b, 0)
    b.make("Street_RailPost", c)


def bench(c):
    b, k = S(64), S()
    for i in range(3):
        b.rbox((0, -.05 + i * .165, .46), (2.0, .150, .055), "cedar", .016)
    tilt = -.16
    for i in range(3):
        b.rbox((0, -.225 - i * .022, .64 + i * .145), (2.0, .045, .130), "cedar", .014, 0, tilt)
    for s in (-.80, .80):
        b.rbox((s, .29, .215), (.09, .09, .43), "timber", .016)
        b.rbox((s, -.20, .215), (.09, .09, .43), "timber", .016)
        b.rbox((s, -.245, .68), (.09, .055, .56), "timber", .014, 0, tilt)
        b.rbox((s, .05, .405), (.07, .52, .06), "timber", .014)
    b.make("Street_Bench", c)
    k.hull((0, .11, .245), (2.0, .52, .49))
    k.hull((0, -.25, .74), (2.0, .12, .56))
    k.make("COL_Street_Bench", c)


# ---------------------------------------------------------------- canopies
def canopies(c):
    """Awnings on the café's pattern: bar 3.06 m from the wall and 0.72 m below the pivot, which is where the holds are."""
    awning_piece(c, "Street_Awning15Navy", "COL_Street_Awning15", 7.5, 8, "banner_navy", waves)
    awning_piece(c, "Street_Awning16Navy", "COL_Street_Awning16", 8.0, 8, "banner_navy", waves)
    # small canopy over a door: slope, straight front, closed sides
    b, k, m = S(72), S(), "banner_navy"
    X, out, drop, lip = 1.35, 1.10, .62, .24
    a0, a1, a2, w1 = (0, 0), (-out, -drop), (-out, -drop - lip), (0, -drop - lip)
    ns, nf = V((0, -drop, out)).normalized(), V((0, -1, 0))
    e = .035                                                                 # soft edge between slope and front
    p = lambda q, x: (x, q[0], q[1])
    d = (V(a1) - V(a0)).normalized()
    b1, b2 = V(a1) - d * e, V(a1) - V((0, 1)) * e
    for i in range(4):
        x0, x1 = -X + 2 * X * i / 4, -X + 2 * X * (i + 1) / 4
        b.quad([p(a0, x0), p(a0, x1), p(b1, x1), p(b1, x0)], ns, m)
        b.quad([p(b1, x0), p(b1, x1), p(b2, x1), p(b2, x0)], [ns, ns, nf, nf], m)
        b.quad([p(b2, x0), p(b2, x1), p(a2, x1), p(a2, x0)], nf, m)
    for s in (-1, 1):
        b.quad([p(q, s * X) for q in (a0, b1, b2, a2, w1)], (s, 0, 0), m)
        b.quad([p(q, s * (X - .012)) for q in (a0, b1, b2, a2, w1)], (-s, 0, 0), m)
        b.tube([p(a0, s * X), p(b1, s * X), p(b2, s * X), p(a2, s * X)], .014, m, 6)
        b.rbox((s * (X - .05), -out / 2, -drop - lip + .02), (.03, out - .06, .035), "black_metal", .008)
    i1 = (-out + .02, -drop * (out - .02) / out - .03)                        # inside: under the slope, then down behind the front
    b.quad([p((0, -.03), -X), p((0, -.03), X), p(i1, X), p(i1, -X)], -ns, m)
    b.quad([p(i1, -X), p(i1, X), p((-out + .02, a2[1]), X), p((-out + .02, a2[1]), -X)], -nf, m)
    b.tube([p(a2, -X), p(a2, X)], .016, m, 6)
    b.rbox((0, -.03, -.02), (2 * X + .06, .08, .07), "black_metal", .015)
    o, up = V((0, (a0[0] + b1[0]) / 2, (a0[1] + b1[1]) / 2)) + ns * .008, V((0, -d.x, -d.y))
    waves(b, lambda u, v: o + V((u, 0, 0)) + up * v * 1.15, ns, "white", .82)
    b.make("Street_DoorCanopy", c)
    k.prism([a0, a1, a2, w1], -X, X, m)
    k.make("COL_Street_DoorCanopy", c)


def build():
    c = collection("Street")
    tree(c, "Street_TreeA", 81)
    tree(c, "Street_TreeB", 86)
    tree(c, "Street_TreeLimbA", 83, True)
    tree(c, "Street_TreeLimbB", 88, True)
    lamp(c)
    planters(c)
    bollards(c)
    railing(c)
    bench(c)
    canopies(c)
    export(c, "Street.fbx", True)
    for o in c.objects:
        lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 2) for i in range(3)] for f in (min, max)]
        print("[build] %-22s %5d tris  %s to %s" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), lo, hi))
    return {"objects": len(c.objects), "tris": sum(len(p.vertices) - 2 for o in c.objects for p in o.data.polygons)}
