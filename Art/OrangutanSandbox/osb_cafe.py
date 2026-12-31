"""The café block as single pieces. Each piece is its own object at the origin of the file, with a pivot that makes sense for
that piece; the coordinator turns them into prefabs and places them by hand in the Unity Editor. Nothing here lays out a scene.

Names: Cafe_* and Roof_* are the visible pieces, COL_* (and Cafe_AwningHit) are collision only.
Building pieces share one pivot: the middle of the front face at ground level. x is along the street, y+ goes into the building.
"""
import math
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.geometry import tessellate_polygon
from osb_core import B, PALETTE, UP, V, collection, export, mat

HX, DEPTH = 8.5, 15.0                # half the width, and the depth of the house
GF, ROOF = 3.75, 7.84                # top of the ground floor, walking height of the roof
BEV = .018                           # block and plank edges
STONE = "paving"                     # cream, and one slab of its texture fits a block
WIN0, WIN1 = -6.9, 7.5               # the shop window between the two piers
DOOR = (3.05, 4.40)
GLASS_Y = .20
AW_OUT, AW_DROP, BAR_R = 3.0, .72, .057
PLANK = .24                          # height of a plank, the same as a row of the cedar texture
ROWS = 10                            # plank rows in one tile of the cedar texture
VINE = ["leaf_lime", "leaf_lime", "leaf_b", "leaf_b", "leaf_a"]
BUSH = ["leaf_b", "leaf_a", "leaf_b", "leaf_a", "leaf_lime"]


# ---------------------------------------------------------------- builder with soft edges
def wood_joints(name="cedar"):
    """Where the butt joint sits in every plank row of the texture, so that short boards can be cut from between two joints."""
    m = mat(name)
    img = next(n.image for n in m.node_tree.nodes if n.type == 'TEX_IMAGE')
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    lum = px.reshape(h, w, 4)[..., :3].mean(2)
    out = []
    for r in range(ROWS):
        a, b = int((r + .25) * h / ROWS), int((r + .75) * h / ROWS)
        out.append(float(np.argmin(lum[a:b].mean(0))) / w)
    return out


def stone_cells(name="paving", keep=7):
    """The slabs of the paving texture (4 x 4, odd rows shifted by half) that are closest in tone, so a wall stays quiet."""
    img = next(n.image for n in mat(name).node_tree.nodes if n.type == 'TEX_IMAGE')
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    lum = px.reshape(h, w, 4)[..., :3].mean(2)
    out = []
    for r in range(4):
        for k in range(4):
            u, v = k * .25 + (0 if r % 2 else .125), r * .25 + .125
            xs = np.arange(int((u - .1) * w), int((u + .1) * w)) % w
            out.append((float(lum[int((v - .1) * h):int((v + .1) * h)][:, xs].mean()), u, v))
    out.sort()
    i = min(range(len(out) - keep), key=lambda i: out[i + keep - 1][0] - out[i][0] - .15 * out[i][0])
    return out[i:i + keep]


class K(B):
    """The shared builder, plus given vertex normals (soft edges at the cost of one bevel) and a texture placement per board or
    block, so that no plank or slab line of the texture runs across a piece."""
    joints = stones = None

    def __init__(self, seed=1):
        super().__init__(seed)
        self.nv, self.uv, self.keep = {}, {}, set()

    # -- textures
    def tex(self, m):
        return (list(PALETTE[m]) + [None] * 7)[4]

    def place_uv(self, m, u, v, c, L, H):
        """Texture placement for a face with its long side L along u and H along v, centred on c."""
        t = self.tex(m)
        u, v, c = V(u), V(v), V(c)
        if t == "cedar":
            if K.joints is None:
                K.joints = wood_joints()
            # a clean stretch lies between a butt joint and the edge of the texture, where the grain starts anew
            free = [(row, a, b) for row, j in enumerate(K.joints) for a, b in ((0, j - .008), (j + .008, 1)) if b - a > .1]
            fits = [q for q in free if q[2] - q[1] >= L / 2.4]
            if L > 3.0:                                                      # long planks show their joints
                k, row, u0 = 1 / 2.4, self.r.randrange(ROWS), self.r.random()
            else:
                row, a, b = self.r.choice(fits) if fits else max(free, key=lambda q: q[2] - q[1])
                k = min(1 / 2.4, (b - a) / L)
                u0 = self.r.uniform(a, b - L * k)
            return u * k, u0 + L * k / 2 - u.dot(c) * k, v * (.86 / ROWS / H), (row + .5) / ROWS - v.dot(c) * .86 / ROWS / H
        if t == "paving":                                                    # one slab of the texture per stone
            K.stones = K.stones or stone_cells()
            k, q = min(.25, .225 / L), min(.25, .225 / H)
            _, cx, cy = self.r.choice(K.stones)
            return u * k, cx - u.dot(c) * k, v * q, cy - v.dot(c) * q
        if t in ("concrete", "concrete_dark"):
            k, q = min(.25, .47 / L), min(.25, .29 / H)
            cx, cy = self.r.randrange(2) * .5 + .25, self.r.randrange(2) * .5 + .25 if t == "concrete" else .1666
            cx += self.r.uniform(-1, 1) * max(0, .235 - L * k / 2)
            return u * k, cx - u.dot(c) * k, v * q, cy - v.dot(c) * q
        return None

    def quad(self, p, n, m, uv=None, smooth=True):
        i = len(self.v)
        self.uv[len(self.f)] = uv
        self.add(p, [list(range(len(p)))], m, smooth)
        n = n if isinstance(n, (list, tuple)) and not isinstance(n[0], (int, float)) else [n] * len(p)
        for j, q in enumerate(n):
            self.nv[i + j] = V(q).normalized()

    # -- solids
    def rbox(self, c, size, m, bev=.02, rz=0, rx=0, ry=0, hide=None):
        """Box whose bevels are shaded as rounded edges. hide = (axis, sign) of a side that nobody can see."""
        v0, f0 = len(self.v), len(self.f)
        B.box(self, c, size, m, rz, bev, rx, ry)
        R = Matrix.Rotation(rz, 3, 'Z') @ Matrix.Rotation(ry, 3, 'Y') @ Matrix.Rotation(rx, 3, 'X')
        i = v0
        for a in range(3):
            for sx in (-1, 1):
                for sy in (-1, 1):
                    for sz in (-1, 1):
                        n = V((0, 0, 0))
                        n[a] = (sx, sy, sz)[a]
                        self.nv[i] = R @ n
                        i += 1
        for f in range(f0, len(self.f)):
            self.s[f] = True
        if self.tex(m):
            maps = []
            for a in range(3):
                p, q = [k for k in range(3) if k != a]
                if size[p] < size[q]:
                    p, q = q, p
                maps.append(self.place_uv(m, R.col[p], R.col[q], c, size[p], size[q]))
            for f in range(f0, len(self.f)):
                axes = [(k - v0) // 8 for k in self.f[f]]
                self.uv[f] = maps[max(set(axes), key=axes.count)]
        if hide:
            gone = {v0 + hide[0] * 8 + k for k in range(8) if (k >> (2 - hide[0]) & 1) == (hide[1] > 0)}
            left = [f for f in range(f0, len(self.f)) if not gone & set(self.f[f])]
            uv = [self.uv.get(f) for f in left]
            for a in (self.f, self.m, self.s):
                a[f0:] = [a[f] for f in left]
            for i in range(f0, max(self.uv, default=0) + 1):
                self.uv.pop(i, None)
            self.uv.update({f0 + i: q for i, q in enumerate(uv) if q})

    def hull(self, c, size, m=STONE, rz=0):
        """Plain twelve-triangle box for collision."""
        h = [s / 2 for s in size]
        xf = Matrix.Translation(V(c)) @ Matrix.Rotation(rz, 4, 'Z')
        vs = [(x * h[0], y * h[1], z * h[2]) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
        self.add(vs, [[0, 1, 3, 2], [4, 6, 7, 5], [0, 4, 5, 1], [2, 3, 7, 6], [0, 2, 6, 4], [1, 5, 7, 3]], m, False, xf)

    def lathe(self, profile, n=16, xf=None, sharp=50):
        """Revolve [(r, z, material of the part that starts here)]; the outline runs with the outside on its right hand."""
        xf = xf or Matrix.Identity(4)
        R = xf.to_3x3()
        seg = []
        for a, b in zip(profile, profile[1:]):
            d = V((b[0] - a[0], b[1] - a[1]))
            seg.append(V((d.y, -d.x)).normalized())
        cs = [(math.cos(2 * math.pi * i / n), math.sin(2 * math.pi * i / n)) for i in range(n)]
        lim = math.cos(math.radians(sharp))
        for i, (a, b) in enumerate(zip(profile, profile[1:])):
            na = (seg[i] + seg[i - 1]).normalized() if i and seg[i].dot(seg[i - 1]) > lim else seg[i]
            nb = (seg[i] + seg[i + 1]).normalized() if i + 1 < len(seg) and seg[i].dot(seg[i + 1]) > lim else seg[i]
            o = len(self.v)
            vs, ns = [], []
            for (r, z), q in ((a[:2], na), (b[:2], nb)):
                for c, s in (cs if r > 1e-6 else [(0, 0)]):
                    vs.append((r * c, r * s, z))
                    ns.append(V((q.x * c, q.x * s, q.y)) if r > 1e-6 else V((0, 0, q.y)))
            ka = n if a[0] > 1e-6 else 1
            fs = []
            for j in range(n):
                k = (j + 1) % n
                if a[0] <= 1e-6:
                    fs.append([0, 1 + k, 1 + j])
                elif b[0] <= 1e-6:
                    fs.append([j, k, ka])
                else:
                    fs.append([j, k, ka + k, ka + j])
            self.add(vs, fs, a[2], True, xf)
            for j, q in enumerate(ns):
                self.nv[o + j] = (R @ q).normalized()

    def rod(self, p0, p1, r, m, n=8, bev=.006, caps=True, r1=None):
        p0, p1 = V(p0), V(p1)
        r1 = r if r1 is None else r1
        d = p1 - p0
        L = d.length
        xf = Matrix.Translation(p0) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        self.lathe([(0, 0, m), (r - bev, 0, m), (r, bev, m), (r1, L - bev, m), (r1 - bev, L, m), (0, L, m)] if caps else [(r, 0, m), (r1, L, m)], n, xf, 95 if caps else 50)

    def relief(self, outline, y0, y1, m, bev=.012):
        """Raised flat shape: outline [(x, z)] anticlockwise seen from the street, from y0 (back) to y1 (front, smaller)."""
        n = len(outline)
        P = [V(p) for p in outline]
        nor = []
        for i in range(n):
            t = (P[(i + 1) % n] - P[i - 1]).normalized()
            nor.append(V((t.y, -t.x)))
        inner = [p - q * bev for p, q in zip(P, nor)]
        o = len(self.v)
        ring = [(p.x, y0, p.y) for p in P] + [(p.x, y1 + bev, p.y) for p in P] + [(p.x, y1, p.y) for p in inner]
        self.add(ring, [[a + i, a + (i + 1) % n, b + (i + 1) % n, b + i] for a, b in ((0, n), (n, 2 * n)) for i in range(n)], m, True)
        for i, q in enumerate(nor):
            self.nv[o + i] = self.nv[o + n + i] = V((q.x, 0, q.y))
            self.nv[o + 2 * n + i] = V((0, -1, 0))
        o = len(self.v)
        self.add([(p.x, y1, p.y) for p in inner], [list(t) for t in tessellate_polygon([[V((p.x, p.y, 0)) for p in inner]])], m, True)
        for i in range(n):
            self.nv[o + i] = V((0, -1, 0))

    def stroke(self, pts, w, y0, y1, m):
        """A line drawn in relief with round ends."""
        P = [V(p) for p in pts]
        left, right = [], []
        for i, p in enumerate(P):
            t = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized()
            s = V((-t.y, t.x)) * w / 2
            left.append(p + s); right.append(p - s)
        t0, t1 = (P[1] - P[0]).normalized(), (P[-1] - P[-2]).normalized()
        ends = []
        for p, t in ((P[-1], t1), (P[0], -t0)):
            q = V((t.y, -t.x))
            ends.append([p + (t * math.sin(a) + q * math.cos(a)) * w / 2 for a in (math.pi / 4, math.pi / 2, math.pi * 3 / 4)])
        self.relief(right + ends[0] + left[::-1] + ends[1], y0, y1, m, min(.008, w * .2))

    # -- walls made of blocks or planks
    def tile(self, O, U, N, u0, u1, w0, w1, m, edges, bev=BEV):
        """Front of one block or plank with bevelled edges. edges = left, right, bottom, top: 'j' joint, 'c' outside corner,
        'i' the neighbour round the corner already made the bevel, 'f' flush."""
        O, U, N = V(O), V(U), V(N)
        d = [bev if e in "jci" else 0 for e in edges]
        p = lambda u, w, k: O + U * u + UP * w - N * k
        uv = self.place_uv(m, U, UP, O + U * (u0 + u1) / 2 + UP * (w0 + w1) / 2, u1 - u0, w1 - w0)
        a0, a1, b0, b1 = u0 + d[0], u1 - d[1], w0 + d[2], w1 - d[3]
        self.quad([p(a0, b0, 0), p(a1, b0, 0), p(a1, b1, 0), p(a0, b1, 0)], N, m, uv)
        outer = [(u0 if edges[0] in "jc" else a0, w0 if edges[2] in "jc" else b0), (u1 if edges[1] in "jc" else a1, w1 if edges[3] in "jc" else b1)]
        (x0, y0), (x1, y1) = outer
        for e, q, s in ((edges[0], [p(x0, y0, bev), p(a0, b0, 0), p(a0, b1, 0), p(x0, y1, bev)], -U), (edges[1], [p(x1, y1, bev), p(a1, b1, 0), p(a1, b0, 0), p(x1, y0, bev)], U),
                        (edges[2], [p(x1, y0, bev), p(a1, b0, 0), p(a0, b0, 0), p(x0, y0, bev)], -UP), (edges[3], [p(x0, y1, bev), p(a0, b1, 0), p(a1, b1, 0), p(x1, y1, bev)], UP)):
            if e in "jc":
                o = s if e == "c" else N * .45 + s
                self.quad(q, [o, N, N, o], m, uv)

    def wall(self, O, U, N, u0, u1, w0, w1, m, rows, length, holes=(), ends="jj", back="concrete_dark", stagger=True):
        """Courses of blocks or planks over a rectangle, left out where the holes (u0, u1, w0, w1) are."""
        U, N = V(U), V(N)
        for i, (a, b) in enumerate(zip(rows, rows[1:])):
            a, b = max(a, w0), min(b, w1)
            if b - a < .02:
                continue
            cuts = sorted({a, b, *[h for q in holes for h in q[2:] if a < h < b and q[0] < u1 and q[1] > u0]})
            for lo, hi in zip(cuts, cuts[1:]):
                if hi - lo < .012:
                    continue
                spans = [(u0, u1)]
                for q in holes:
                    if q[2] < hi - 1e-4 and q[3] > lo + 1e-4:
                        spans = [s for x, y in spans for s in ((x, min(y, q[0])), (max(x, q[1]), y)) if s[1] - s[0] > .01]
                for x, y in spans:
                    n = max(1, round((y - x) / length))
                    L = (y - x) / n
                    if stagger == "bond" and n >= 1:
                        joints = [x + L * k for k in range(n + 1)] if i % 2 == 0 else [x] + [x + L * (k + .5) for k in range(n)] + [y]
                    else:
                        joints = [x] + sorted(x + L * k + self.r.uniform(-.3, .3) * L for k in range(1, n)) + [y]
                    for p, q in zip(joints, joints[1:]):
                        e0 = ends[0] if abs(p - u0) < 1e-4 else "j"
                        e1 = ends[1] if abs(q - u1) < 1e-4 else "j"
                        self.tile(O, U, N, p, q, lo, hi, m, e0 + e1 + "jj")
        xs = sorted({u0, u1, *[min(max(h, u0), u1) for q in holes for h in q[:2]]})
        zs = sorted({w0, w1, *[min(max(h, w0), w1) for q in holes for h in q[2:]]})
        for a, b in zip(xs, xs[1:]):
            for c, d in zip(zs, zs[1:]):
                if any(q[0] <= a + 1e-4 and q[1] >= b - 1e-4 and q[2] <= c + 1e-4 and q[3] >= d - 1e-4 for q in holes):
                    continue
                a2, b2 = a + (BEV if a == u0 and ends[0] in "ci" else 0), b - (BEV if b == u1 and ends[1] in "ci" else 0)
                p = lambda u, w: V(O) + U * u + UP * w - N * BEV * .98
                self.quad([p(a2, c), p(b2, c), p(b2, d), p(a2, d)], N, back)

    # -- plants
    def leafy(self, b, d, n, L, W, m, fold=.35, arch=.16, soft=None):
        """Thick leaf folded along its middle: each half is lit as one plane, so the fold reads from far away."""
        b, d, n = V(b), V(d).normalized(), V(n)
        s = d.cross(n)
        if s.length < 1e-3:
            s = d.orthogonal()
        s.normalize()
        n = s.cross(d).normalized()
        w = W / 2
        mid = lambda t: b + d * L * t + n * L * arch * (1.6 * t - 1.9 * t * t)
        M1, M2, T = mid(.26), mid(.60), mid(1)
        side = ((.15, .66), (.45, 1), (.78, .66))
        edge = lambda sg, t, k: mid(t) + s * sg * w * k + n * w * fold * k
        for sg in (-1, 1):
            o = len(self.v)
            self.add([b, M1, M2, T, *[edge(sg, *q) for q in side]], [[0, 4, 1], [1, 4, 5], [1, 5, 2], [2, 5, 6], [2, 6, 3]], m, True)
            q = (n - s * sg * fold * .9).normalized()
            if soft:
                q = (q + V(soft).normalized() * .55).normalized()
            for i, k in enumerate((q - d * .30, q - d * .12, q + d * .12, q + d * .42, q - d * .22 + s * sg * .25, q + s * sg * .34, q + d * .30 + s * sg * .25)):
                self.nv[o + i] = k.normalized()
        o = len(self.v)                                                      # underside with the same outline
        self.add([b] + [edge(-1, *q) for q in side] + [T] + [edge(1, *q) for q in side[::-1]], [[0, 1, 7], [1, 2, 6, 7], [2, 3, 5, 6], [3, 4, 5]], m, True)
        for i in range(8):
            self.nv[o + i] = -n

    def bloom(self, c, r, m="hydrangea", deep="hydrangea_deep", count=8, low=-.08):
        """Hydrangea head: a ball of five-petal florets, every petal shaded as a small cushion."""
        c = V(c)
        self.ball(c, r * .88, deep, 7, 4)
        ga = math.pi * (3 - math.sqrt(5))
        off = self.r.random() * 6
        for i in range(count):
            z = 1 - (1 - low) * (i + .30) / count
            k = math.sqrt(max(0, 1 - z * z))
            n = V((k * math.cos(off + i * ga), k * math.sin(off + i * ga), z))
            a = n.orthogonal().normalized()
            a = Matrix.Rotation(self.r.random() * 6, 3, n) @ a
            t = n.cross(a)
            R = r * self.r.uniform(.58, .62)
            C = c + n * r * .98
            for p in range(5):
                h = 2 * math.pi * p / 5
                rd = lambda x: a * math.cos(h + x) + t * math.sin(h + x)
                tg = t * math.cos(h) - a * math.sin(h)
                o = len(self.v)
                pts = [C + rd(0) * R * .62 + n * R * .02, C - n * R * .08, C + rd(-.628) * R * .50 - n * R * .22, C + rd(-.44) * R * .92 - n * R * .30, C + rd(0) * R * 1.06 - n * R * .36,
                       C + rd(.44) * R * .92 - n * R * .30, C + rd(.628) * R * .50 - n * R * .22]
                self.add(pts, [[0, i, i % 6 + 1] for i in range(1, 7)], m, True)
                for j, q in enumerate((n, n * .8 - rd(0) * .5, n * .7 - tg * .8, n * .6 - tg * .7 + rd(0) * .45, n * .55 + rd(0) * .85, n * .6 + tg * .7 + rd(0) * .45, n * .7 + tg * .8)):
                    self.nv[o + j] = q.normalized()

    # -- result
    def make(self, name, coll, **kw):
        ob = super().make(name, coll, recalc=False)
        me = ob.data
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.faces.ensure_lookup_table()
        loose = []
        for i, f in enumerate(bm.faces):
            ns = [self.nv[k] for k in self.f[i] if k in self.nv]
            if ns:
                f.normal_update()
                if f.normal.dot(sum(ns, V((0, 0, 0)))) < 0:
                    f.normal_flip()
            elif i not in self.keep:
                loose.append(f)
        if loose:
            bmesh.ops.recalc_face_normals(bm, faces=loose)
        bm.to_mesh(me)
        bm.free()
        uv = me.uv_layers[0].data
        for p in me.polygons:
            q = self.uv.get(p.index)
            if q:
                for l in p.loop_indices:
                    c = me.vertices[me.loops[l].vertex_index].co
                    uv[l].uv = (q[0].dot(c) + q[1], q[2].dot(c) + q[3])
        base = np.empty(len(me.loops) * 3, np.float32)
        me.corner_normals.foreach_get("vector", base)
        base = base.reshape(-1, 3)
        for l in me.loops:
            q = self.nv.get(l.vertex_index)
            if q is not None:
                base[l.index] = q
        me.normals_split_custom_set(base.tolist())
        return ob


FRONT, LEFT, RIGHT, BACK = ((1, 0, 0), (0, -1, 0)), ((0, -1, 0), (-1, 0, 0)), ((0, 1, 0), (1, 0, 0)), ((-1, 0, 0), (0, 1, 0))


def around(b, w0, w1, m, rows, length, holes, back, stagger=True, front=True):
    """The four outside walls. Holes per side are given in x (front, back) or y (left, right)."""
    if front:
        b.wall((0, 0, 0), *FRONT, -HX, HX, w0, w1, m, rows, length, holes.get("front", ()), "cc", back, stagger)
    b.wall((-HX, 0, 0), *LEFT, -DEPTH, 0, w0, w1, m, rows, length, [(-q[1], -q[0], *q[2:]) for q in holes.get("left", ())], "ii", back, stagger)
    b.wall((HX, 0, 0), *RIGHT, 0, DEPTH, w0, w1, m, rows, length, holes.get("right", ()), "ii", back, stagger)
    b.wall((0, DEPTH, 0), *BACK, -HX, HX, w0, w1, m, rows, length, [(-q[1], -q[0], *q[2:]) for q in holes.get("back", ())], "cc", back, stagger)


def window(b, side, u, z0, z1, w, mull=1, sill=True, door=False):
    """Framed window in the outside wall `side`; u is the middle in x or y. Returns the hole it needs."""
    P = {"front": lambda x, y: (x, y), "back": lambda x, y: (x, DEPTH - y), "left": lambda x, y: (-HX + y, x)}[side]
    turn = math.pi / 2 if side == "left" else 0

    def box(x, y, z, sx, sy, sz, m, bev=.015):
        p = P(x, y)
        b.rbox((p[0], p[1], z), (sx, sy, sz), m, bev, turn)
    h, zc = z1 - z0, (z0 + z1) / 2
    for s in (-1, 1):
        box(u + s * (w / 2 - .06), .05, zc, .13, .24, h + .02, "black_metal")
        box(u, .05, zc + s * (h / 2 - .06), w - .22, .23, .13, "black_metal")
    n = V({"front": (0, -1, 0), "back": (0, 1, 0), "left": (-1, 0, 0)}[side])
    q = [(*P(u + a * w / 2, .11), z) for a, z in ((-1, z0), (1, z0), (1, z1), (-1, z1))]
    b.quad(q, n, "glass_dark")
    for i in range(mull):
        box(u + w * ((i + 1) / (mull + 1) - .5), .07, zc, .07, .11, h - .2, "black_metal", .012)
    box(u, .07, z0 + h * .66, w - .2, .10, .06, "black_metal", .012)
    if door:
        box(u, .07, z0 + .30, w - .2, .10, .36, "black_metal", .012)
        for s in (-1, 1):
            box(u + s * .10, -.03, z0 + h * .44, .03, .05, .34, "hub", .01)
            for e in (-.12, .12):                                             # what the handle is held by
                box(u + s * .10, .05, z0 + h * .44 + e, .02, .13, .02, "hub", .004)
    if sill:
        box(u, -.05, z0 - .05, w + .22, .30, .11, STONE, .025)
    return (u - w / 2 + .02, u + w / 2 - .02, z0 + .02, z1 - .02)


# ---------------------------------------------------------------- the house
COURSE = [i * .625 for i in range(7)]


def cup(b, c, s=1.0, m="white", drink=True, saucer=True, n=12):
    xf = Matrix.Translation(V(c)) @ Matrix.Scale(s, 4)
    if saucer:
        b.lathe([(0, 0, m), (.055, 0, m), (.092, .013, m), (.088, .020, m), (.045, .012, m), (0, .012, m)], n, xf)
    b.lathe([(.028, .012, m), (.046, .045, m), (.050, .092, m), (.044, .092, m), (.041, .078, "sign_dark" if drink else m), (0, .078, m)], n, xf)
    b.ring(V(c) + V((.056 * s, 0, .054 * s)), (0, 1, 0), .022 * s, .007 * s, m, 7, 4)


def mug(b, x, y, z, m):
    """Cheap cup for a shelf."""
    b.lathe([(.032, 0, m), (.048, .09, m), (.040, .088, "sign_dark"), (0, .07, "sign_dark")], 7, Matrix.Translation((x, y, z)))
    b.hull((x + .058, y, z + .048), (.028, .012, .045), m)


def base(c):
    b = K(3)
    wins = [window(b, "back", x, 1.23, 2.52, 1.6) for x in (3.6, 6.4)]
    holes = {"back": wins + [(-5.2, -3.8, 0, 2.5)]}
    around(b, 0, GF, STONE, COURSE, 1.35, holes, "concrete_dark", "bond", False)
    # back door
    b.rbox((-4.5, DEPTH - .03, 1.26), (1.22, .10, 2.34), "cedar", .02)
    for x in (-5.16, -3.84):
        b.rbox((x, DEPTH - .02, 1.25), (.13, .20, 2.52), "black_metal", .015)
    b.rbox((-4.5, DEPTH - .02, 2.47), (1.24, .20, .13), "black_metal", .015)
    b.rbox((-4.5, DEPTH + .14, .07), (1.7, .44, .16), STONE, .03)
    # piers: front and the sides that turn in towards the window
    for x0, x1, inner in ((-HX, WIN0, 1), (WIN1, HX, -1)):
        b.wall((0, 0, 0), *FRONT, x0, x1, 0, GF, STONE, COURSE, 1.7 if inner > 0 else 1.4, (), "cc", "concrete_dark", "bond" if inner > 0 else True)
        if inner > 0:
            b.wall((x1, 0, 0), *RIGHT, 0, .36, 0, GF, STONE, COURSE, .5, (), "if", "concrete_dark")
        else:
            b.wall((x0, 0, 0), *LEFT, -.36, 0, 0, GF, STONE, COURSE, .5, (), "fi", "concrete_dark")
    # lintel over the window and the step under it
    n = 7
    for i in range(n):
        L = (WIN1 - WIN0) / n
        b.rbox((WIN0 + L * (i + .5), .20, 3.585), (L - .004, .40, .33), STONE, BEV)
    for i in range(n):
        b.rbox((WIN0 + L * (i + .5), .21, .06), (L - .004, .42, .24), STONE, BEV, hide=(2, -1))

    # the room: 6.2 m deep, warm all round
    x0, x1, y0, y1, z0, z1 = -8.2, 8.2, .36, 6.6, .18, 3.52
    b.quad([(x0, .1, z0), (x1, .1, z0), (x1, y1, z0), (x0, y1, z0)], UP, "deck")
    b.quad([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], -UP, "warm_wall")
    b.quad([(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)], (0, -1, 0), "warm_wall")
    b.quad([(x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)], (1, 0, 0), "warm_wall")
    b.quad([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], (-1, 0, 0), "warm_wall")
    for a, e in ((x0, WIN0), (WIN1, x1)):
        b.quad([(a, y0, z0), (e, y0, z0), (e, y0, z1), (a, y0, z1)], (0, 1, 0), "warm_wall")
    b.wall((0, y1 - .03, 0), *FRONT, x0, x1, z0, 1.38, "cedar", [z0 + .3 * i for i in range(5)], 3.0, (), "ff", "timber")
    b.wall((x0 + .03, 0, 0), *RIGHT, y0, y1, z0, 1.38, "cedar", [z0 + .3 * i for i in range(5)], 3.0, (), "ff", "timber")
    b.wall((x1 - .03, 0, 0), *LEFT, -y1, -y0, z0, 1.38, "cedar", [z0 + .3 * i for i in range(5)], 3.0, (), "ff", "timber")
    b.rbox((0, y1 - .05, 1.41), (16.3, .10, .07), "timber", .015)
    for x in (x0 + .05, x1 - .05):
        b.rbox((x, 3.5, 1.41), (.10, 6.2, .07), "timber", .015)
    for y in (1.9, 3.5, 5.1):
        b.rbox((0, y, 3.44), (16.3, .20, .18), "cedar", .02)
    # counter
    b.rbox((.9, 4.70, .71), (6.6, .66, 1.06), "timber", .03)
    b.wall((0, 4.36, 0), *FRONT, -2.4, 4.2, .24, 1.22, "cedar", [.24 + .245 * i for i in range(5)], 1.65, (), "cc", "timber")
    b.rbox((.9, 4.68, 1.28), (6.86, .86, .08), "curb", .025)
    # coffee machine
    b.rbox((2.9, 4.76, 1.385), (1.10, .52, .13), "black_metal", .02)
    b.rbox((2.9, 4.86, 1.66), (1.06, .34, .46), "steel", .05)
    b.rbox((2.9, 4.74, 1.86), (1.10, .56, .20), "steel", .06)
    b.rbox((2.9, 4.78, 1.98), (1.00, .46, .05), "black_metal", .015)
    for x in (2.6, 3.2):
        b.rod((x, 4.62, 1.76), (x, 4.62, 1.66), .055, "black_metal", 10)
        b.rod((x, 4.60, 1.66), (x, 4.38, 1.63), .018, "sign_dark", 6)
        mug(b, x, 4.62, 1.45, "white")
    for i in range(5):
        mug(b, 2.52 + i * .19, 4.76, 2.0, "white" if i % 2 else "awning_yellow")
    b.lathe([(0, 0, "black_metal"), (.09, 0, "black_metal"), (.09, .30, "sign_dark"), (.13, .50, "sign_dark"), (.12, .53, "black_metal"), (0, .54, "black_metal")], 10, Matrix.Translation((1.95, 4.75, 1.32)))
    # pastry case (its pane belongs to Cafe_Glass), till and a cake stand
    b.rbox((-.9, 4.72, 1.35), (1.9, .60, .07), "black_metal", .015)
    b.rbox((-.9, 4.72, 1.93), (1.9, .50, .05), "black_metal", .015)
    b.rbox((-.9, 4.99, 1.64), (1.84, .04, .54), "warm_wall", .01)
    b.rbox((-.9, 4.78, 1.65), (1.8, .36, .025), "white", .006)
    for x in (-1.83, .03):
        b.rbox((x, 4.72, 1.64), (.04, .54, .56), "black_metal", .01)
    for i in range(7):
        for lv, z in ((0, 1.43), (1, 1.70)):
            x = -1.62 + i * .24
            if (i + lv) % 3 == 0:
                b.ball((x, 4.68, z), (.095, .075, .055), "crate", 7, 4)
            elif (i + lv) % 3 == 1:
                b.ball((x, 4.68, z), (.075, .075, .060), "timber_light", 7, 4)
                b.ball((x, 4.68, z + .04), (.06, .06, .04), "hydrangea" if lv else "sign_dark", 6, 4)
            else:
                b.ring((x, 4.68, z - .01), (0, .25, 1), .052, .030, "crate" if lv else "awning_yellow", 8, 4)
    b.rbox((.85, 4.76, 1.405), (.34, .30, .19), "sign_dark", .03)
    b.rbox((.85, 4.82, 1.62), (.38, .05, .26), "black_metal", .015, 0, -.25)
    # shelves behind the counter
    for z in (1.72, 2.16):
        b.rbox((.6, y1 - .20, z), (7.6, .34, .06), "cedar", .012)
        for x in (-3.0, -.6, 1.8, 4.2):
            b.rbox((x, y1 - .12, z - .10), (.04, .22, .14), "black_metal", .008)
        x = -3.0
        i = 0
        while x < 4.2:
            k = (i * 5 + int(z * 10)) % 7
            top = z + .03
            if k in (0, 3):
                for j in range(3):
                    mug(b, x + j * .15, y1 - .22, top, ("white", "awning_yellow", "white")[(j + i) % 3])
                x += .56
            elif k in (1, 5):
                b.lathe([(0, 0, "crate"), (.075, 0, "crate"), (.075, .19, "timber"), (.080, .20, "timber"), (.080, .24, "timber"), (0, .245, "timber")], 9, Matrix.Translation((x, y1 - .22, top)))
                x += .24
            elif k == 2:
                b.rbox((x + .10, y1 - .20, top + .14), (.22, .16, .28), "sign_dark" if z < 2 else "awning_yellow", .02)
                x += .36
            elif k == 4:
                b.lathe([(0, 0, "white"), (.07, 0, "white"), (.09, .13, "white"), (0, .13, "dirt")], 9, Matrix.Translation((x + .05, y1 - .22, top)))
                for j in range(7):
                    a = j * .9
                    b.leafy((x + .05, y1 - .22, top + .11), (math.cos(a), math.sin(a) - .2, .9), (-math.cos(a), -math.sin(a), .7), .20, .10, BUSH[j % 4])
                x += .32
            else:
                b.lathe([(0, 0, "leaf_dark"), (.045, 0, "leaf_dark"), (.045, .17, "leaf_dark"), (.018, .23, "leaf_dark"), (.018, .30, "crate"), (0, .30, "crate")], 8, Matrix.Translation((x, y1 - .22, top)))
                x += .19
            i += 1
    # menu board
    for i, x in enumerate((-1.55, .6, 2.75)):
        b.rbox((x, y1 - .06, 2.86), (2.02, .08, .92), "cedar", .02)
        b.rbox((x, y1 - .10, 2.86), (1.86, .05, .76), "cart_dark", .01)
        chalk = lambda u, z, L, h, m: b.quad([(u - L / 2, y1 - .128, z - h / 2), (u + L / 2, y1 - .128, z - h / 2), (u + L / 2, y1 - .128, z + h / 2), (u - L / 2, y1 - .128, z + h / 2)], (0, -1, 0), m)
        chalk(x - .30, 3.12, .86, .085, "awning_yellow")
        for j in range(4):
            L = (.95, .72, 1.05, .80)[(i + j) % 4]
            chalk(x - .73 + L / 2, 2.96 - j * .13, L, .042, "curb")
            chalk(x + .68, 2.96 - j * .13, .20, .042, "curb")
    # stools at the counter, pictures on the side walls
    for x in (-1.7, -.6, .5):
        b.lathe([(0, .16, "black_metal"), (.17, .18, "black_metal"), (.17, .20, "black_metal"), (.028, .225, "black_metal"), (.028, .80, "awning_yellow"), (.17, .80, "awning_yellow"), (.19, .83, "awning_yellow"),
                 (.18, .87, "awning_yellow"), (0, .885, "awning_yellow")], 12, Matrix.Translation((x, 3.86, 0)))
    for s in (-1, 1):
        for y, m in ((2.0, "banner_blue"), (4.0, "sign_red")):
            b.rbox((s * 8.17, y, 2.25), (.06, 1.05, .80), "timber", .015)
            b.rbox((s * 8.14, y, 2.25), (.04, .88, .62), m, .01)
            b.rbox((s * 8.12, y, 2.12), (.03, .88, .16), "awning_yellow", .01)
    b.make("Cafe_Base", c)
    k = K()
    k.hull((-HX + .8, .2, GF / 2), (1.6, .4, GF))
    k.hull((HX - .5, .2, GF / 2), (1.0, .4, GF))
    k.hull(((WIN0 + WIN1) / 2, .2, (3.42 + GF) / 2), (WIN1 - WIN0, .4, GF - 3.42))
    # the room can be walked into: walls, floor and ceiling round it, the shop window as one pane on each side of the door
    k.hull((0, (6.6 + DEPTH) / 2, GF / 2), (2 * HX, DEPTH - 6.6, GF))
    for s in (-1, 1):
        k.hull((s * (HX + 8.2) / 2, 3.4, GF / 2), (HX - 8.2, 6.6, GF))
    k.hull((0, 3.35, .09), (2 * HX - .2, 6.5, .18))
    k.hull((0, 3.35, (3.52 + GF) / 2), (2 * HX - .2, 6.5, GF - 3.52))
    for a, d in ((WIN0, DOOR[0] + .08), (DOOR[1] - .08, WIN1)):
        k.hull(((a + d) / 2, GLASS_Y, 1.80), (d - a, .20, 3.24))
    k.hull((sum(DOOR) / 2, GLASS_Y, 3.02), (DOOR[1] - DOOR[0], .20, .80))
    k.hull((.9, 4.70, .75), (6.86, .86, 1.14))                                # counter, and what stands on it
    k.hull((-.9, 4.72, 1.64), (1.94, .60, .64))
    k.hull((2.75, 4.76, 1.66), (1.75, .56, .70))
    for x in (-1.7, -.6, .5):
        k.hull((x, 3.86, .53), (.30, .30, .70))
    k.hull((.6, 6.45, 2.0), (7.6, .34, .9))
    k.hull(((WIN0 + WIN1) / 2, .20, .09), (WIN1 - WIN0, .42, .18))
    k.make("COL_Cafe_Base", c)


def front(c):
    b, g = K(5), K(6)
    xs = [WIN0 + (DOOR[0] - WIN0) * i / 5 for i in range(6)] + [DOOR[1] + (WIN1 - DOOR[1]) * i / 2 for i in range(3)]
    y, z0, z1 = GLASS_Y, .18, 3.42
    zs = [.56, 1.24, 2.62, z1 - .10]
    for i, x in enumerate(xs):
        wide = .17 if x in (WIN0, WIN1, *DOOR) else .12
        x = x + (wide / 2 if x == WIN0 else -wide / 2 if x == WIN1 else 0)
        b.rbox((x, y, (z0 + z1) / 2), (wide, .24, z1 - z0), "black_metal", .02)
    b.rbox(((WIN0 + WIN1) / 2, y, z1 - .06), (WIN1 - WIN0 - .02, .25, .13), "black_metal", .02)
    for a, d in ((WIN0, DOOR[0]), (DOOR[1], WIN1)):
        L, m = d - a, (a + d) / 2
        b.rbox((m, y, .35), (L, .20, .36), "black_metal", .02)
        b.rbox((m, y - .03, .55), (L, .36, .09), "black_metal", .025)
        for z in zs[1:3]:
            b.rbox((m, y, z), (L - .1, .17, .095), "black_metal", .018)
    b.rbox((sum(DOOR) / 2, y, zs[2]), (DOOR[1] - DOOR[0], .22, .13), "black_metal", .02)

    def pane(u0, u1, w0, w1, yy=y):
        g.quad([(u0, yy, w0), (u1, yy, w0), (u1, yy, w1), (u0, yy, w1)], (0, -1, 0), "glass")
    for i, (a, d) in enumerate(zip(xs, xs[1:])):
        if a == DOOR[0]:
            pane(a, d, zs[2], z1)
            continue
        for lo, hi in ((zs[0], zs[1]), (zs[1], zs[2]), (zs[2], z1)):
            pane(a, d, lo, hi)
    # door: cedar frame round a tall pane. A piece of its own, because it swings: its pivot is the hinge, on the left
    house, panes = b, g
    b = g = K(7)
    dx, w = sum(DOOR) / 2, DOOR[1] - DOOR[0] - .19
    lo, hi, yd = .20, zs[2] - .07, y - .03
    for s in (-1, 1):
        b.rbox((dx + s * (w / 2 - .09), yd, (lo + hi) / 2), (.18, .11, hi - lo), "cedar", .02)
    b.rbox((dx, yd, hi - .09), (w - .35, .10, .18), "cedar", .02)
    b.rbox((dx, yd, lo + .17), (w - .35, .10, .34), "cedar", .02)
    b.rbox((dx, yd, 1.02), (w - .35, .08, .10), "cedar", .018)
    pane(dx - w / 2 + .1, dx + w / 2 - .1, lo + .3, hi - .1, yd)
    for s in (-1, 1):
        b.rod((dx + w / 2 - .11, yd - .05, 1.25 + s * .20), (dx + w / 2 - .11, yd - .11, 1.25 + s * .20), .012, "hub", 6, .003)
    b.rod((dx + w / 2 - .11, yd - .11, .98), (dx + w / 2 - .11, yd - .11, 1.52), .018, "hub", 8)
    b.v = [p - V((dx - w / 2, yd, 0)) for p in b.v]
    print("[note] hinge of Cafe: %.3f %.3f" % (dx - w / 2, yd))
    b.make("Cafe_Door", c)
    b, g = house, panes
    b.rbox((dx, y - .02, .20), (DOOR[1] - DOOR[0] - .1, .42, .04), "steel", .01)
    # pane of the pastry case on the counter
    g.quad([(-1.81, 4.42, 1.39), (.01, 4.42, 1.39), (.01, 4.47, 1.91), (-1.81, 4.47, 1.91)], (0, -1, .1), "glass")
    b.make("Cafe_Front", c)
    g.make("Cafe_Glass", c)


BELT, CORN0, CORN1, CAP0, CAP1 = (3.755, 4.06), 7.57, 7.84, 8.34, 8.44


def ringed(b, z0, z1, out_front, out_side, inn, m, step, bev, closed=True):
    """Concrete band round the house in pieces of about `step` metres with quiet joints. inn is how far it reaches inwards."""
    z, h = (z0 + z1) / 2, z1 - z0
    for y0, y1 in ((-out_front, inn), (DEPTH - inn, DEPTH + out_side)):
        X = HX + out_side
        n = round(2 * X / step)
        for i in range(n):
            L = 2 * X / n
            b.rbox((-X + L * (i + .5), (y0 + y1) / 2, z), (L - .003, y1 - y0, h), m, bev, hide=(1, 1 if y0 < 1 else -1) if closed else None)
    n = round((DEPTH - 2 * inn) / step)
    for s in (-1, 1):
        for i in range(n):
            L = (DEPTH - 2 * inn) / n
            b.rbox((s * (HX + (out_side - inn) / 2), inn + L * (i + .5), z), (out_side + inn, L - .003, h), m, bev, hide=(0, -s) if closed else None)


def upper(c):
    b = K(7)
    rows = [BELT[1] - .02 + (PLANK + .001) * i for i in range(17)]
    lo, hi = rows[4] - .02, rows[12] + .02                                   # openings end on a plank edge, so no slivers are left
    holes = {"front": [window(b, "front", 3.5, rows[2] - .02, hi, 2.1, 1, False, True), window(b, "front", .85, lo, hi, 1.7), window(b, "front", 6.35, lo, hi, 1.7)],
             "back": [window(b, "back", x, lo, rows[10] + .02, 1.6) for x in (-6.0, -2.4, 2.4, 6.0)], "left": [window(b, "left", y, lo, rows[11] + .02, 1.7) for y in (3.6, 10.8)]}
    around(b, BELT[1] - .02, CORN0 + .02, "cedar", rows, 4.2, holes, "timber")
    b.quad([(-HX, 0, GF), (HX, 0, GF), (HX, DEPTH, GF), (-HX, DEPTH, GF)], -UP, "concrete_dark")
    for (U, N), O, a, e in ((FRONT, (0, .01, 0), -HX, HX), (LEFT, (-HX + .01, 0, 0), -DEPTH, 0), (RIGHT, (HX - .01, 0, 0), 0, DEPTH), (BACK, (0, DEPTH - .01, 0), -HX, HX)):
        p = lambda u, w: V(O) + V(U) * u + UP * w
        b.quad([p(a, GF), p(e, GF), p(e, BELT[0] + .1), p(a, BELT[0] + .1)], N, "concrete_dark")
    ringed(b, *BELT, .12, .07, .10, STONE, 2.1, .03)
    ringed(b, CORN0, CORN1 - .01, .31, .12, .11, STONE, 1.9, .035)
    # parapet: blocks outside and inside, cap on top
    around(b, CORN1 - .02, CAP0 + .02, STONE, [CORN1 - .02, CAP0 + .02], 1.9, {}, "concrete_dark")
    t, rr = .30, [ROOF, CAP0 + .02]
    b.wall((0, t, 0), *BACK, -HX + t, HX - t, *rr, STONE, rr, 1.9, (), "ff", "concrete_dark")
    b.wall((0, DEPTH - t, 0), *FRONT, -HX + t, HX - t, *rr, STONE, rr, 1.9, (), "ff", "concrete_dark")
    b.wall((-HX + t, 0, 0), *RIGHT, t, DEPTH - t, *rr, STONE, rr, 1.9, (), "ff", "concrete_dark")
    b.wall((HX - t, 0, 0), *LEFT, -DEPTH + t, -t, *rr, STONE, rr, 1.9, (), "ff", "concrete_dark")
    ringed(b, CAP0, CAP1, .06, .06, .36, STONE, 1.7, .022, False)
    e = t - .04                                                              # reaches under the bevel of the parapet stones
    b.quad([(-HX + e, e, ROOF), (HX - e, e, ROOF), (HX - e, DEPTH - e, ROOF), (-HX + e, DEPTH - e, ROOF)], UP, STONE, (V((.125, 0, 0)), .01, V((0, .125, 0)), .02))
    b.make("Cafe_Upper", c)
    k = K()
    k.hull((0, DEPTH / 2, (GF + ROOF) / 2), (2 * HX, DEPTH, ROOF - GF))
    k.hull((0, -.01, sum(BELT) / 2), (2 * HX + .14, .22, BELT[1] - BELT[0]))
    k.hull((0, -.10, (CORN0 + CORN1 - .01) / 2), (2 * HX + .24, .42, CORN1 - .01 - CORN0))
    for y in (.15, DEPTH - .15):
        k.hull((0, y, (ROOF + CAP1) / 2 - .05), (2 * HX + .12, .42, CAP1 - ROOF + .1))
    for x in (-HX + .15, HX - .15):
        k.hull((x, DEPTH / 2, (ROOF + CAP1) / 2 - .05), (.42, DEPTH - .7, CAP1 - ROOF + .1))
    k.make("COL_Cafe_Upper", c)


# ---------------------------------------------------------------- awning
def awning_piece(c, name="Cafe_Awning", hit="Cafe_AwningHit", half=8, bays=8, cloth="awning_yellow", emblem=None):
    """Canvas on a bar, 2 half wide. The pivot is at the wall; the bar, which carries the holds, is 3.06 out and .72 down.
    emblem(b, P, N, m, w) draws a sign on the middle of the canvas."""
    b = K(8)
    sx, sy, W = 4, 6, half - .02
    top = lambda t: .06 - AW_DROP * t                                       # canvas top from the wall to the bar

    def sag(i, t):
        s = i / sx
        return .12 * math.sin(math.pi * s) ** .8 * math.sin(math.pi * min(1, t * 1.02)) ** .8 if 0 < t < 1 else 0
    ts = [j / sy for j in range(sy + 1)]
    for side, off in ((1, 0), (-1, -.045)):
        for bay in range(bays):                                              # every bay on its own, so the seam over a rib shows as a soft crease
            P = lambda i, j: V((-W + 2 * W * (bay + i / sx) / bays, -(AW_OUT - .005) * ts[j], top(ts[j]) - sag(i, ts[j]) + off))
            o = len(b.v)
            b.add([P(i, j) for i in range(sx + 1) for j in range(sy + 1)], [[i * (sy + 1) + j, i * (sy + 1) + j + 1, (i + 1) * (sy + 1) + j + 1, (i + 1) * (sy + 1) + j] for i in range(sx) for j in range(sy)], cloth, True)
            for i in range(sx + 1):
                for j in range(sy + 1):
                    du, dv = P(min(i + 1, sx), j) - P(max(i - 1, 0), j), P(i, min(j + 1, sy)) - P(i, max(j - 1, 0))
                    n = dv.cross(du).normalized()
                    b.nv[o + i * (sy + 1) + j] = n * (side if n.z > 0 else -side)
    for x in (-W, W):                                                        # hems at the ends: a thick rolled edge
        b.rod((x, -.02, top(0) - .022), (x, -AW_OUT + .03, top(.99) - .022), .034, cloth, 8, .01)
    b.rod((-W, -AW_OUT + .036, top(1) - .026), (W, -AW_OUT + .036, top(1) - .026), .032, cloth, 8, .01)
    # valance behind the bar: straight, with a soft scallop in every half bay
    m, yv = bays * 2, -(AW_OUT - .046)
    k = 4
    line = []
    for i in range(m * k + 1):
        s = (i % k) / k
        line.append((-W + 2 * W * i / (m * k), -AW_DROP - .255 - .035 * math.sin(math.pi * s) ** .7, .012 * math.sin(math.pi * s)))
    for i in range(m * k):
        (xa, za, ya), (xb, zb, yb) = line[i], line[i + 1]
        na, nb = V((-.35 * math.cos(math.pi * (i % k) / k), -1, 0)), V((-.35 * math.cos(math.pi * ((i % k) + 1) / k), -1, 0))
        zt = -AW_DROP + .01
        b.quad([(xa, yv - ya, za), (xb, yv - yb, zb), (xb, yv, zt), (xa, yv, zt)], [na, nb, nb, na], cloth)
        b.quad([(xa, yv + .03 - ya, za), (xb, yv + .03 - yb, zb), (xb, yv + .03, zt), (xa, yv + .03, zt)], [-na, -nb, -nb, -na], cloth)
        b.quad([(xa, yv - ya, za), (xb, yv - yb, zb), (xb, yv + .03 - yb, zb), (xa, yv + .03 - ya, za)], -UP, cloth)
    # front bar and its end pieces
    z = -AW_DROP
    b.rod((-half - .15, -AW_OUT - .06, z), (half + .15, -AW_OUT - .06, z), BAR_R, "black_metal", 14, .012)
    for s in (-1, 1):
        b.rbox((s * (half + .06), -AW_OUT - .05, z), (.13, .17, .17), "steel", .03)
        b.rod((s * (half + .11), -AW_OUT - .05, z), (s * (half + .15), -AW_OUT - .05, z), .038, "hub", 8, .01)
        # wall bracket and the flat side rail along the hem
        b.rbox((s * (half + .03), .02, -.10), (.16, .22, .34), "steel", .035)
        b.rod((s * (half + .10), .02, -.04), (s * (half + .135), .02, -.04), .045, "hub", 8, .01)
        a, d = V((s * (half + .055), -.05, -.06)), V((s * (half + .055), -AW_OUT, z - .005))
        q = (a + d) / 2
        b.rbox(q, (.045, (d - a).length, .085), "steel", .015, 0, math.atan2(d.z - a.z, d.y - a.y) + math.pi)
    # wall rail and folding arms
    b.rbox((0, .045, -.075), (2 * half - .1, .16, .19), "black_metal", .025)
    for x, s in ((1.4 - half, 1), (-2.2, 1), (2.2, -1), (half - 1.4, -1)):
        sh, el, tip = V((x, -.02, -.24)), V((x + s * .62, -1.52, -.60)), V((x, -AW_OUT + .02, z - .07))
        b.rbox((x, .03, -.22), (.18, .16, .20), "black_metal", .03)
        for p, q in ((sh, el), (el, tip)):
            d = q - p
            L = d.length
            b.rbox((p + q) / 2, (.050, L, .075), "steel", .015, math.atan2(-d.x, d.y), math.asin(d.z / L))
        b.rod(el - UP * .055, el + UP * .055, .058, "black_metal", 10, .012)
        b.rbox((x, -AW_OUT + .02, z - .06), (.14, .10, .10), "black_metal", .02)
    if emblem:
        t = V((0, -AW_OUT, -AW_DROP)).normalized()
        n = V((0, -AW_DROP, AW_OUT)).normalized()

        def on(u, v):                                                        # follows the sag of the canvas
            s = .5 - v / (AW_OUT / -t.y)
            i = (u + W) / (2 * W) * bays % 1 * sx
            return V((u, -AW_OUT * s, top(s) - sag(i, s) + .010))
        emblem(b, lambda x, y: on(W / bays + x, y), n, "white", 1.15)          # in the bay beside the middle seam
    b.make(name, c)
    # the same canvas slope, bar and valance that osb_level.awning() gives the collision
    h, n = K(), round(2 * half / .75)
    h.prism([(0, 0), (0, .06), (-AW_OUT, -AW_DROP + .06), (-AW_OUT, -AW_DROP)], -half, half, cloth)
    for i in range(n):
        a, e = -half + 2 * half * i / n, -half + 2 * half * (i + 1) / n
        h.prism([(a, z + .02), (e, z + .02), (e, z - .24), ((a + e) / 2, z - .34), (a, z - .24)], -AW_OUT - .025, -AW_OUT + .015, cloth, 'y')
    h.cyl((-half - .15, -AW_OUT - .06, z), (half + .15, -AW_OUT - .06, z), .05, None, "black_metal", 10)
    h.make(hit, c)


# ---------------------------------------------------------------- balcony
def balcony(c):
    b, k = K(9), K()
    b.rbox((0, -.90, -.14), (9, 1.9, .28), STONE, .045)
    b.rbox((0, -1.50, -.37), (8.7, .16, .20), "black_metal", .02)
    for x in (-4, 0, 4):
        b.rbox((x, -.03, -.46), (.18, .07, .40), "black_metal", .02)
        b.rbox((x, -.80, -.33), (.11, 1.56, .10), "black_metal", .02)
        a, d = V((x, -.04, -.62)), V((x, -1.30, -.36))
        b.rbox((a + d) / 2, (.09, (d - a).length, .08), "black_metal", .018, 0, math.atan2(d.z - a.z, d.y - a.y) + math.pi)
    h, y, X = 1.05, -1.8, 4.4
    runs = [((-X, y), (X, y), 7), ((-X, y), (-X, -.06), 1), ((X, y), (X, -.06), 1)]
    for (x0, y0), (x1, y1), n in runs:
        a, d = V((x0, y0)), V((x1, y1))
        L, rz, mid = (d - a).length, math.atan2(y1 - y0, x1 - x0), (a + d) / 2
        for i in range(0 if n > 1 else 1, n + 1):
            p = a.lerp(d, i / n)
            b.rbox((p.x, p.y, h / 2), (.075, .075, h), "black_metal", .014, rz)
            b.rbox((p.x, p.y, .015), (.16, .16, .03), "black_metal", .01, rz)
            k.hull((p.x, p.y, h / 2), (.06, .06, h), rz=rz)
        for i in range(4):
            z = h * (i + .6) / 4.4
            b.rod((*a, z), (*d, z), .02, "black_metal", 8, caps=False)
            k.hull((mid.x, mid.y, z), (L, .028, .028), rz=rz)
        long = n > 1
        b.rbox((mid.x, mid.y + (0 if long else .04), h + .03), (L + (.15 if long else -.09), .14, .08), "cedar", .022, rz)
        k.hull((mid.x, mid.y, h + .03), (L + .1, .13, .07), rz=rz)
    # what the hands close round in front of the railing: holds balcony_cafe_0 and _2. Only drawn, so it pushes nobody away
    for x in (-2.5, 4.1):
        b.rod((x - .42, -2.15, 1.06), (x + .42, -2.15, 1.06), .034, "cedar", 12)
        for s in (-1, 1):
            b.rbox((x + s * .30, -2.0, 1.06), (.05, .34, .045), "black_metal", .01)
            b.rod((x + s * .30 - .03, -2.15, 1.06), (x + s * .30 + .03, -2.15, 1.06), .046, "black_metal", 12)
    b.make("Cafe_Balcony", c)
    k.hull((0, -.90, -.14), (9, 1.9, .28))
    k.hull((0, -1.50, -.37), (8.7, .16, .20))
    for x in (-4, 0, 4):
        k.prism([(0, -.64), (0, -.28), (-1.4, -.28), (-1.4, -.38)], x - .06, x + .06, STONE)
    k.make("COL_Cafe_Balcony", c)


# ---------------------------------------------------------------- signs, lamps, furniture
def signs(c):
    b = K(10)
    w, h = 1.10, 1.70
    b.rbox((0, -.03, 0), (w - .1, .06, h - .1), "cart_dark", .01)
    for s in (-1, 1):
        b.rbox((s * (w / 2 - .045), -.05, 0), (.09, .10, h), "black_metal", .02)
        b.rbox((0, -.05, s * (h / 2 - .045)), (w - .16, .10, .09), "black_metal", .02)
        for t in (-1, 1):
            b.rod((s * (w / 2 - .045), -.095, t * (h / 2 - .045)), (s * (w / 2 - .045), -.108, t * (h / 2 - .045)), .016, "steel", 6, .004)
    y0, y1 = -.058, -.088
    body = []
    for i in range(13):                                                      # rounded bottom, from left to right
        a = math.pi * (1 + i / 12)
        body.append((-.03 + .20 * math.cos(a), -.20 + .10 * math.sin(a)))
    body = [(-.255, .06)] + [(-.245, -.10)] + body + [(.185, -.10), (.195, .06)]
    b.relief(body, y0, y1, "white", .012)
    b.stroke([(.18 + .115 * math.sin(a), -.075 + .095 * math.cos(a)) for a in [i * math.pi / 8 for i in range(-1, 10)]], .048, y0, y1 + .004, "white")
    b.stroke([(-.27, -.40), (-.03, -.40), (.21, -.40)], .062, y0, y1, "white")
    for i, x in enumerate((-.15, -.03, .09)):
        b.stroke([(x + .030 * math.sin(t * 2 * math.pi), .17 + .29 * t + (.03 if i == 1 else 0)) for t in [j / 8 for j in range(9)]], .042, y0, y1, "white")
    b.make("Cafe_SignCup", c)

    b = K(11)
    w, h = 5.2, 1.35
    b.rbox((0, -.04, 0), (w - .1, .08, h - .1), "timber", .01)
    for i in range(4):
        b.rbox((0, -.075, -.435 + .29 * i), (w - .16, .07, .286), "sign_dark", .016)
    for s in (-1, 1):
        b.rbox((0, -.09, s * (h / 2 - .045)), (w, .16, .09), "cedar", .022)
        b.rbox((s * (w / 2 - .045), -.09, 0), (.09, .16, h - .17), "cedar", .022)
    cu = bpy.data.curves.new("txt", 'FONT')
    cu.body, cu.size, cu.extrude, cu.align_x, cu.align_y, cu.resolution_u = "CAF\u00c9", 1.02, .018, 'CENTER', 'CENTER', 5
    cu.offset, cu.bevel_depth, cu.bevel_resolution, cu.space_character = .018, .012, 0, 1.12
    o = bpy.data.objects.new("txt", cu)
    c.objects.link(o)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(o)
    bpy.data.curves.remove(cu)
    vs = [v.co for v in me.vertices]
    mx, my = [(min(p[i] for p in vs) + max(p[i] for p in vs)) / 2 for i in (0, 1)]
    f0 = len(b.f)
    b.add([(p.x - mx, -.135 - p.z, p.y - my) for p in vs], [list(f.vertices) for f in me.polygons], "curb")
    b.keep = set(range(f0, len(b.f)))                                        # letters keep their own winding
    bpy.data.meshes.remove(me)
    b.make("Cafe_SignName", c)


def lamps(c):
    b = K(12)
    m, y = "black_metal", "plastic_yellow"
    b.lathe([(.055, -.035, m), (.06, -.01, m), (.06, 0, m), (0, 0, m)], 10)
    b.lathe([(.055, -.035, m), (0, -.04, m)][::-1], 10)
    b.rod((0, 0, -.86), (0, 0, -.02), .010, m, 6, caps=False)
    zb = -1.17                                                              # rim of the dome
    b.lathe([(0, zb + .19, "lamp_white"), (.10, zb + .175, "lamp_white"), (.22, zb + .115, "lamp_white"), (.305, zb + .012, y), (.335, zb, y), (.345, zb + .012, y), (.325, zb + .075, y), (.255, zb + .165, y),
             (.15, zb + .222, y), (.075, zb + .24, m), (.07, zb + .30, m), (.045, zb + .325, m), (0, zb + .33, m)], 20)
    b.ball((0, 0, zb + .085), .062, "lamp_white", 10, 6)
    b.make("Cafe_Pendant", c)

    b = K(13)
    b.rbox((0, -.02, 0), (.13, .04, .30), m, .012)
    b.rbox((0, -.07, .02), (.05, .10, .06), m, .012)
    xf = Matrix.Translation((0, -.185, 0))
    b.lathe([(0, -.245, "lamp_white"), (.075, -.24, "lamp_white"), (.080, -.225, "lamp_white"), (.080, -.15, m), (.098, -.15, m), (.105, -.14, m), (.105, .235, m), (.092, .25, m), (0, .25, m)], 16, xf)
    b.make("Cafe_WallLamp", c)


def chair(b, x, y, a):
    """Chair on the floor at x, y; its back is on the side a points to."""
    R = Matrix.Rotation(a, 3, 'Z')
    P = lambda u, v, z: V((x, y, 0)) + R @ V((u, v, z))
    legs, m = .175, "timber"
    for s in (-1, 1):
        b.rod(P(-.19, s * .20, 0), P(-.165, s * legs, .43), .016, m, 6, .003, r1=.021)
        b.rod(P(.225, s * .20, 0), P(.175, s * legs, .43), .016, m, 6, .003, r1=.021)
        b.rod(P(.18, s * .165, .42), P(.275, s * .165, .93), .018, m, 6, .004)
    b.rbox(P(0, 0, .43), (.42, .42, .035), m, .012, a)
    b.rbox(P(-.005, 0, .478), (.43, .43, .075), "awning_yellow", .032, a)
    b.rbox(P(.237, 0, .775), (.065, .43, .36), "awning_yellow", .028, a, 0, .185)


def table_set(c):
    b, k = K(14), K()
    m = "black_metal"
    b.lathe([(0, 0, m), (.245, 0, m), (.255, .012, m), (.245, .03, m), (.06, .055, m), (.034, .09, m), (.034, .66, m), (.10, .70, m), (.10, .715, m), (0, .715, m)], 16)
    uv = b.place_uv("cedar", (1, 0, 0), (0, 1, 0), (0, 0, .7), .96, .96)
    f0 = len(b.f)
    t = "cedar"
    b.lathe([(0, .705, t), (.435, .705, t), (.462, .72, t), (.462, .742, t), (.445, .757, t), (0, .757, t)], 24, None, 95)
    for f in range(f0, len(b.f)):
        b.uv[f] = uv
    chair(b, -.80, .02, math.pi + .10)
    chair(b, .80, -.02, -.12)
    cup(b, (-.24, -.06, .757), 1.05)
    cup(b, (.25, .10, .757), 1.05)
    b.lathe([(0, 0, "white"), (.032, 0, "white"), (.040, .09, "white"), (.030, .10, "white"), (0, .10, "white")], 8, Matrix.Translation((.02, .20, .757)))
    for j in range(3):
        b.leafy((.02, .20, .85), (math.cos(j * 2.1), math.sin(j * 2.1), 1.2), (-math.cos(j * 2.1), -math.sin(j * 2.1), .6), .12, .06, "leaf_b")
    b.make("Cafe_TableSet", c)
    k.cyl((0, 0, 0), (0, 0, .757), .46, None, STONE, 8)
    for s, a in ((-1, math.pi + .10), (1, -.12)):
        k.hull((s * .80, -s * .02, .26), (.44, .44, .52), rz=a)
        k.hull((s * 1.05, -s * .05, .48), (.12, .44, .96), rz=a)
    k.make("COL_Cafe_TableSet", c)


# ---------------------------------------------------------------- plants
def planter_piece(b, w, d, h):
    p = .10
    n = max(2, round(h / .24))
    bh = (h - .10) / n
    b.rbox((0, 0, .03), (w - .16, d - .16, .06), "timber", .01)
    for i in range(n):
        z = .05 + bh * (i + .5)
        for s in (-1, 1):
            b.rbox((0, s * (d / 2 - .045), z), (w - .12, .05, bh - .004), "cedar", .014)
            b.rbox((s * (w / 2 - .045), 0, z), (d - .12, .05, bh - .004), "cedar", .014, math.pi / 2)
    for s in (-1, 1):
        for t in (-1, 1):
            b.rbox((s * (w / 2 - p / 2), t * (d / 2 - p / 2), (h - .04) / 2), (p, p, h - .04), "cedar", .018)
        b.rbox((0, s * (d / 2 - .045), h - .035), (w + .06, .13, .07), "cedar", .020)
        b.rbox((s * (w / 2 - .045), 0, h - .035), (d - .155, .13, .07), "cedar", .020, math.pi / 2)
    b.quad([(-w / 2 + .1, -d / 2 + .1, h - .08), (w / 2 - .1, -d / 2 + .1, h - .08), (w / 2 - .1, d / 2 - .1, h - .08), (-w / 2 + .1, d / 2 - .1, h - .08)], UP, "sign_dark")


def bed(b, w, d, z, heads, leaves, r, hh):
    """Hydrangea bed over a planter w x d whose soil is at z. heads = rows of (count, y share, height share)."""
    rx, ry = w / 2 - .08, d / 2 - .07
    o = len(b.v)
    b.ball((0, 0, 0), 1, "leaf_c", 14, 6)
    for i in range(o, len(b.v)):                                             # squared off so that it fills the corners
        p = b.v[i]
        b.v[i] = V((math.copysign(abs(p.x) ** .55, p.x) * rx, math.copysign(abs(p.y) ** .7, p.y) * ry, z - .02 + p.z * hh * .62))
    pts = []
    for n, fy, fz in heads:
        for i in range(n):
            x = (-1 + 2 * (i + .5) / n) * (rx + .06) + b.r.uniform(-.03, .03)
            edge = 1 - .30 * abs(x / rx) ** 2.5
            pts.append(V((x, fy * ry + b.r.uniform(-.03, .03), z + hh * fz * edge + b.r.uniform(-.02, .03))))
    for p in pts:
        b.bloom(p, r * b.r.uniform(.90, 1.10))
    rings = [round(leaves * k) for k in (.46, .32, .22)]                     # rim, middle, between the heads
    for lvl, i, n in [(k, i, n) for k, n in enumerate(rings) for i in range(n)]:
        w2, d2 = rx, ry
        t = (i + .5 + b.r.uniform(-.25, .25)) / n * 4 * (w2 + d2)            # walk round the edge of the box
        for x, y, u, v, L in ((-w2, -d2, 1, 0, 2 * w2), (w2, -d2, 0, 1, 2 * d2), (w2, d2, -1, 0, 2 * w2), (-w2, d2, 0, -1, 2 * d2)):
            if t <= L or v < 0:
                x, y = x + u * min(t, L), y + v * min(t, L)
                break
            t -= L
        f = (.97, .74, .42)[lvl] * b.r.uniform(.94, 1.06)
        x, y = x * (f if lvl else .97), y * f
        out = V((x / rx ** 1.6, y / ry ** 1.3, 0)).normalized()
        L = b.r.uniform(.26, .34) * (1.0, 1.0, .9)[lvl]
        up = (-.10, .40, .9)[lvl] + b.r.uniform(-.15, .2)
        turn = Matrix.Rotation(b.r.uniform(-.5, .5), 3, 'Z')
        b.leafy((x * .88, y * .80, z + hh * (.40, .52, .66)[lvl]), turn @ (out + UP * up), UP * 1.0 + out * (.55, .2, -.2)[lvl], L, L * .62, b.r.choice(BUSH), .32, .22, out * .4 + UP)


def vine(b, length, seed, count, w=.52):
    """Hanging vine: one long strand and two or three shorter ones, leaves overlapping like shingles, tips down."""
    b.r = random.Random(seed)
    strands = [(0, 1.0, .03), (-w * .55, .70, .05), (w * .60, .55, .04), (-w * .05, .86, .11)]
    share = [s[1] for s in strands]
    for (x0, k, y0), part in zip(strands, share):
        L, ph = length * k - .10, b.r.random() * 6
        path = lambda t: V((x0 * (1 - .45 * t) + .05 * math.sin(ph + t * 5) * t, -y0 - .05 - .05 * math.sin(t * 3.0) * (1 if t < .5 else 1), -L * t))
        n = max(3, round(L / .5))
        pts = [path(i / n) for i in range(n + 1)]
        for p, q in zip(pts, pts[1:]):
            b.rod(p, q, .011, "leaf_a", 4, caps=False)
        cnt = round(count * part / sum(share))
        for i in range(cnt):
            t = (i + .3) / cnt
            t = t ** 1.15
            s = -1 if i % 2 else 1
            sz = b.r.uniform(.24, .32) * (1.0 - .34 * t)
            spread = (.62 - .30 * t) * s + b.r.uniform(-.25, .25)
            d = V((spread, -.42 + b.r.uniform(-.15, .12), -.78))
            nn = V((spread * .25 + b.r.uniform(-.2, .2), -.85, .50))
            p = path(t) + V((s * .025, -.01 - .02 * b.r.random(), .03))
            b.leafy(p, d, nn, sz, sz * .66, b.r.choice(VINE), .30, .20, V((spread * .3, -.6, .6)))


def plants(c):
    b = K(15)
    planter_piece(b, 1.9, .75, .55)
    b.make("Cafe_Planter", c)
    k = K()
    k.hull((0, 0, .31), (1.96, .81, .62))
    k.make("COL_Cafe_Planter", c)
    b = K(16)
    bed(b, 1.9, .75, .47, ((4, -.70, .76), (3, .02, 1.12), (4, .72, .76)), 75, .15, .34)
    b.make("Cafe_Hydrangea", c)
    b = K(17)
    planter_piece(b, 1.8, .5, .42)
    b.make("Cafe_PlanterSmall", c)
    b = K(18)
    bed(b, 1.8, .5, .34, ((4, -.45, .86), (4, .50, .98)), 57, .13, .27)
    b.make("Cafe_HydrangeaSmall", c)
    for n, L, count in (("A", 1.6, 62), ("B", 2.4, 92), ("C", 3.2, 116)):
        b = K(20)
        vine(b, L, 30 + ord(n), count)
        b.make("Cafe_Vine_" + n, c)


def build():
    c = collection("Cafe")
    base(c)
    front(c)
    upper(c)
    awning_piece(c)
    balcony(c)
    signs(c)
    lamps(c)
    table_set(c)
    plants(c)
    export(c, "Cafe.fbx", True)
    return {"objects": len(c.objects), "tris": sum(len(p.vertices) - 2 for o in c.objects for p in o.data.polygons)}
