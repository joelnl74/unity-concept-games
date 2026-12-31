"""Everything that grows, and the land far away: conifers, broadleaf trees, bushes, ferns, grass, boulders, clouds, the snow
mountain, ridges and islands. osb_world.py, osb_level.py and osb_street.py call this module; it exports no file of its own.

G is a mesh builder with given normals (K, S) and with stamps: a plant is modelled once, frozen and then set down many times in
one mesh, which is fast. Shading is stored per corner, b.shade[i] = (open, sway). open tells how deep a corner lies in the plant,
never where the sun is, so it holds at night too. sway is 0 where a leaf joins its twig and 1 at a free tip; wood, stone and
everything far away stay at 0. The foliage shader draws both sides, so leaves are single sheets.
Trunks keep the places and radii they always had: the climbing surfaces are made on them.
"""
import math
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector, noise as mnoise
from osb_core import B, PALETTE, UP, V, mat, pane, world
from osb_street import S

PALETTE.update({
    "pine_nature_tip": ("8CB53E", .85), "pine_nature_mid": ("5F9C3C", .88), "pine_nature_deep": ("336B40", .9),
    "pine_nature_bark": ("8E5E3E", .95), "pine_nature_far": ("4E8B40", .95), "pine_nature_far_b": ("3A7544", .95),
    "leaf_nature_sun": ("BADB40", .7), "leaf_nature_lime": ("A2D33A", .72), "leaf_nature_mid": ("6DB433", .78), "leaf_nature_deep": ("3E842C", .85),
    "fern_nature_a": ("9BCB3C", .75), "fern_nature_b": ("6DB038", .8),
    "leaf_nature_grass": ("82BC45", .95), "leaf_nature_grass_b": ("6CA83C", .95), "moss_nature": ("7C9A3A", .95),
    "flower_nature_pink": ("F58FBE", .7), "flower_nature_eye": ("FFD75E", .7),
    "nature_rock": ("AFABA4", .9), "nature_rock_b": ("9A9793", .9), "nature_floor": ("3F7238", 1),
    "nature_roof": ("C4584A", .85), "nature_wall": ("F3EBDD", .9), "nature_wall_b": ("E6DCC8", .9),
    "lighthouse_glow": ("FFF1C8", .3, 0, .3), "lighthouse_beam": ("FFFFFF", 1),          # the lamps of the town switch both on (Lamps_Lighthouse)
    # names that begin with far_, mountain or snow take less of the haze in Unity
    "far_nature_hill": ("2E5A42", 1), "far_nature_pine": ("55905F", 1), "far_nature_hill_b": ("477A72", 1), "far_nature_pine_b": ("6BA391", 1),
    "mountain_nature": ("7391BE", 1), "mountain_nature_low": ("6C9BAA", 1), "snow_nature": ("F6FAFF", .95),
})
SUN, LIME, MID, DEEP = "leaf_nature_sun", "leaf_nature_lime", "leaf_nature_mid", "leaf_nature_deep"
BARK = "pine_nature_bark"
SHADED = ("leaf", "pine", "vine", "needle", "fern", "moss", "hydrangea", "flower", "far_", "mountain", "snow", "cloud", "lighthouse_beam")
TAU = 2 * math.pi
GOLD = math.pi * (3 - math.sqrt(5))


# ---------------------------------------------------------------- builder
class Stamp:
    """A finished piece as arrays: points, normals (zero: take the one of the surface), shade, faces."""

    def __init__(self, v, n, c, loops, total, m, s, mats):
        self.v, self.n, self.c, self.loops, self.total, self.m, self.s, self.mats = v, n, c, loops, total, m, s, mats
        self.tris = int((total - 2).sum())


class G(S):
    def __init__(self, seed=1):
        super().__init__(seed)
        self.shade, self.stamps = {}, []

    def put(self, p, n, open_=1.0, sway=0.0):
        """One corner with its normal and shade; returns its number."""
        i = len(self.v)
        self.v.append(V(p))
        self.nv[i] = V(n).normalized()
        self.shade[i] = (open_, sway)
        return i

    def face(self, f, m):
        self.f.append(list(f)); self.m.append(self.mi(m)); self.s.append(True)

    def freeze(self):
        n = len(self.v)
        v = np.array([tuple(p) for p in self.v], np.float32).reshape(-1, 3)
        N = np.zeros((n, 3), np.float32)
        for i, q in self.nv.items():
            N[i] = q
        c = np.zeros((n, 2), np.float32) + (1, 0)
        for i, q in self.shade.items():
            c[i] = q
        loops = []
        for f in self.f:
            q = N[f].sum(0)
            if q.any():
                a = np.cross(v[f[1]] - v[f[0]], v[f[2]] - v[f[0]])
                if len(f) > 3:
                    a = a + np.cross(v[f[2]] - v[f[0]], v[f[3]] - v[f[0]])
                if a.dot(q) < 0:
                    f = f[::-1]
            loops += f
        total = np.array([len(f) for f in self.f], np.int32)
        return Stamp(v, N, c, np.array(loops, np.int32), total, np.array(self.m, np.int32), np.array(self.s, bool), list(self.mats))

    def stamp(self, T, at, turn=0.0, scale=1.0, dim=1.0, mats=None, tilt=None):
        """Sets the piece down. scale: a number or (x, y, z); dim multiplies the shade; mats renames materials."""
        self.stamps.append((T, tuple(at), turn, scale if hasattr(scale, "__len__") else (scale,) * 3, dim, mats, tilt))

    def make(self, name, coll, parent=None, origin=(0, 0, 0), recalc=True, bevel=0):
        mats = list(self.mats)
        out = [[] for _ in range(7)]
        o = 0
        own = self.freeze() if self.v else None

        def add(v, n, c, T, names):
            nonlocal o
            mats.extend(q for q in dict.fromkeys(names) if q not in mats)
            ix = np.array([mats.index(q) for q in names] or [0], np.int32)
            for a, q in zip(out, (v, n, c, T.loops + o, T.total, ix[T.m], T.s)):
                a.append(q)
            o += len(v)
        if own:
            add(own.v, own.n, own.c, own, own.mats)
        for T, at, turn, sc, dim, ren, tilt in self.stamps:
            R = Matrix.Rotation(turn, 3, 'Z')
            R = np.array(tilt.to_3x3() @ R if tilt else R, np.float32)
            sc = np.array(sc, np.float32)
            n = (T.n / sc) @ R.T
            k = np.linalg.norm(n, axis=1, keepdims=True)
            add((T.v * sc) @ R.T + np.array(at, np.float32), np.where(k > 0, n / np.maximum(k, 1e-9), 0), np.clip(T.c * np.array([dim, 1], np.float32), 0, 1), T, [ren.get(q, q) for q in T.mats] if ren else T.mats)
        me = bpy.data.meshes.new(name)
        ob = bpy.data.objects.new(name, me)
        coll.objects.link(ob)
        ob.location = V(origin) - (world(parent) if parent else V((0, 0, 0)))
        if parent:
            ob.parent = parent
        for q in mats:
            me.materials.append(mat(q))
        if not o:
            return ob
        v, n, c, loops, total, mi, sm = (np.concatenate(q) for q in out)
        first = np.concatenate([[0], np.cumsum(total)[:-1]]).astype(np.int32)
        me.vertices.add(len(v)); me.loops.add(len(loops)); me.polygons.add(len(total))
        me.vertices.foreach_set("co", (v - np.array(origin, np.float32)).astype(np.float32).ravel())
        me.loops.foreach_set("vertex_index", loops.astype(np.int32))
        me.polygons.foreach_set("loop_start", first)
        me.polygons.foreach_set("material_index", mi.astype(np.int32))
        me.polygons.foreach_set("use_smooth", sm)
        me.update(calc_edges=True)
        has = np.linalg.norm(n, axis=1) > 0
        loose = [i for i in range(len(self.f)) if not has[loops[first[i]]]] if recalc else []
        if loose:                                                             # solids without normals of their own
            bm = bmesh.new()
            bm.from_mesh(me)
            bm.faces.ensure_lookup_table()
            bmesh.ops.recalc_face_normals(bm, faces=[bm.faces[i] for i in loose])
            bm.to_mesh(me)
            bm.free()
            loops = np.empty(len(loops), np.int32)
            me.loops.foreach_get("vertex_index", loops)
        co, pn = v[loops], np.empty(len(total) * 3, np.float32)               # box UVs in world metres, as in osb_core
        me.polygons.foreach_get("normal", pn)
        ax = np.argmax(np.abs(np.repeat(pn.reshape(-1, 3), total, axis=0)), axis=1)[:, None]
        tile = np.array([(list(PALETTE[m]) + [None] * 7)[5] or 1 for m in mats], np.float32)[np.repeat(mi, total)][:, None]
        uv = np.where(ax == 2, co[:, [0, 1]], np.where(ax == 1, co[:, [0, 2]], co[:, [1, 2]])) / tile
        me.uv_layers.new(name="UVMap").data.foreach_set("uv", uv.astype(np.float32).ravel())
        if any(q.startswith(SHADED) for q in mats):
            px = np.ones((len(v), 4), np.float32)
            px[:, :2] = c
            me.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT').data.foreach_set("color", px.ravel())
        me.normals_split_custom_set(n[loops].tolist())                         # zero keeps the normal of the surface
        if bevel:
            md = ob.modifiers.new("Bevel", 'BEVEL')
            md.width, md.segments, md.limit_method, md.angle_limit = bevel, 2, 'ANGLE', math.radians(35)
        return ob

    # -- shapes
    def leaf_sheet(self, root, tip, up, W, m, dark=.6, light=1.0, soft=None, arch=.10, fold=.22, sway=1.0, fine=True):
        """Broad pointed leaf with a crease, one sheet: 12 triangles, or 4 when not fine. up is the lit side; soft leans the normals
        towards the shape the leaf belongs to."""
        root, tip, up = V(root), V(tip), V(up)
        d = tip - root
        L = d.length
        if L < 1e-5:
            return
        d /= L
        s = d.cross(up)
        s = s.normalized() if s.length > 1e-4 else d.orthogonal().normalized()
        n = s.cross(d).normalized()
        soft = V(soft).normalized() * .9 if soft else n * .9
        w = W / 2
        sh = lambda t: (dark + (light - dark) * min(1, t * 1.25), sway * t)
        o = self.put(root, n - d * .2 + soft, *sh(0))
        rows = ((.16, .64), (.46, 1.0), (.77, .74)) if fine else ((.24, .82), (.62, .88))
        for t, h in rows:
            c, tilt = root + d * L * t + n * L * arch * 4 * t * (1 - t), d * (t - .5) * arch * 5
            for sg in (-1, 0, 1) if fine else (-1, 1):
                self.put(c + s * sg * w * h - n * W * .5 * fold * h * abs(sg), n + s * sg * .75 + tilt + soft, *sh(t))
        self.put(tip, n + d * .45 + soft, *sh(1))
        e = o + 1
        fs = [[o, o + 2, o + 1], [o, o + 3, o + 2]]
        if not fine:                                                          # each half is a fan from the root, creased along the middle
            for f in ([o, e + 2, e], [o, e + 4, e + 2], [o, e + 1, e + 3], [o, e + 3, e + 4]):
                self.face(f, m)
            return
        for _ in range(2):
            fs += [[e, e + 1, e + 4, e + 3], [e + 1, e + 2, e + 5, e + 4]]
            e += 3
        for f in fs + [[e, e + 1, e + 3], [e + 1, e + 2, e + 3]]:
            self.face(f, m)

    def finger(self, root, tip, up, W, m, dark, light, soft, fat=False, sway=(0, .8)):
        """Pointed finger of a conifer bough, a small tent of 2 triangles; when fat a hand of three fingers in 4 triangles."""
        root, tip = V(root), V(tip)
        d = tip - root
        L = d.length
        d /= L
        s = d.cross(V(up)).normalized()
        n = s.cross(d)
        soft = V(soft)
        # share of the length, share of the width, how deep it lies below the ridge, openness on the way from dark to light
        rows = ((.66, .62, .34, .90), (.52, .20, .10, .42)) if fat else ((.42, .5, .20, .42),)
        o = self.put(root, n * .8 + soft, dark, sway[0])
        for t, h, low, sh in rows:
            c = root + d * L * t - n * W * low
            for sg in (-1, 1):
                self.put(c + s * sg * W * h, (n + s * sg * (.8 if h > .3 else .35)) * .8 + soft, dark + (light - dark) * sh, sway[0] + (sway[1] - sway[0]) * sh)
        e = self.put(tip, (n + d * .3) * .8 + soft, light, sway[1])
        for f in ([[o, e, o + 1], [o, o + 2, e]] if not fat else [[o, o + 3, o + 1], [o, e, o + 3], [o, o + 4, e], [o, o + 2, o + 4]]):
            self.face(f, m)

    def trunk(self, pts, rs, m=BARK, n=12, ridge=.10, cap=False, dark=.62, seed=0):
        """Round stem with soft ridges of bark along it. The ridges stand at the given radius, the furrows lie deeper and darker."""
        P = [V(p) for p in pts]
        tan = [(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized() for i in range(len(P))]
        a = tan[0].orthogonal().normalized()
        o = len(self.v)
        for i, (p, t, r) in enumerate(zip(P, tan, rs)):
            a = (a - t * a.dot(t)).normalized()
            c = t.cross(a)
            for j in range(n):
                h = TAU * j / n + (.10 * math.sin(i * 1.9 + j) if ridge else 0)
                q = a * math.cos(h) + c * math.sin(h)
                low = ridge * (0 if j % 2 else .75 + .5 * mnoise.noise((j * 1.7 + seed, i * .8, seed)))
                self.put(p + q * r * (1 - low), q, min(1, (1.0 if j % 2 or not ridge else dark) + .16 * mnoise.noise((j * 3.1, i * 1.3, seed + 5))))
        for i in range(len(P) - 1):
            for j in range(n):
                q = (j + 1) % n
                self.face([o + i * n + j, o + i * n + q, o + (i + 1) * n + q, o + (i + 1) * n + j], m)
        if cap:
            e = o + (len(P) - 1) * n
            self.face([self.put(self.v[e + j], tan[-1]) for j in range(n)], m)


def lift(b):
    """Turns a plain builder of another module into one that takes given normals, so that plants can be put into it."""
    if not isinstance(b, G):
        b.__class__ = G
        b.nv, b.uv, b.keep, b.stamps = getattr(b, "nv", {}), {}, set(), []
        b.shade = getattr(b, "shade", None) or {}
    return b


CACHE = {}


def cached(key, f):
    if key not in CACHE:
        CACHE[key] = f().freeze()
    return CACHE[key]


# ---------------------------------------------------------------- conifers
PINES = ("pine_nature_deep", "pine_nature_mid", "pine_nature_tip")


def bough(b, at, a, R, fall, wide, pairs, fat=False, tone=0.0, rise=.10, core=.46, keep=None):
    """A drooping conifer branch: a ridge with pointed fingers that fan out and hang. R length, fall how far its end hangs down,
    wide the width of the fan as a share of R. tone shifts from dark (-1) to light (1)."""
    r = b.r
    at = V(at)
    d = V((math.cos(a), math.sin(a), 0))
    s = V((-d.y, d.x, 0))
    bend = r.uniform(-.10, .10)
    line = lambda t: at + d * R * (1.12 * t - .16 * t * t) + s * R * bend * t * t + UP * (rise * R * math.sin(min(t, 1) * 2.4) - fall * t ** 1.7)
    soft = (UP * .85 + d * .55).normalized()
    pick = lambda x: PINES[max(0, min(2, int(x)))]
    for i in range(pairs):
        t = (i + .55) / (pairs + .35)
        reach = wide * R * (.62 + .38 * math.sin(min(1, t * 1.25) * math.pi)) * (1 if t < .75 else .84)
        ang = math.radians(62 - 30 * t)
        for sg in (-1, 1):
            root = line(max(0, t - .16))
            L = reach * r.uniform(.88, 1.12)
            tip = line(t) + (d * math.cos(ang) + s * sg * math.sin(ang)) * L - UP * (L * (.42 + .42 * fall / max(R, .1)) * r.uniform(.8, 1.25))
            if keep and not (keep(tip) and keep(root)):
                continue
            c = .55 + 1.75 * t + tone + r.uniform(-.35, .35)
            b.finger(root, tip, UP + d * .25 - s * sg * .15, L * (.62 if fat else .66), pick(c), core + .30 * t, min(1, .80 + .28 * t), soft + s * sg * .35, fat)
    end, root = line(1.0), line(.60)
    end = end + (end - root) * .30
    if not keep or keep(end) and keep(root):
        b.finger(root, end, UP + d * .3, wide * R * .52, pick(1.7 + tone + r.uniform(-.3, .3)), .75, 1.0, soft, fat)


def fir(seed, h, whorls, count, pairs, stem, fat=False, spread=.20, bare=.13, n=10, squat=.85, drop=.80):
    """A conifer: boughs in uneven rows round a bark trunk, dark inside, light at the tips. stem: (height, radius) from the foot
    to where the crown hides it, straight and exactly as wide as the climbing surface expects."""
    b = G(seed)
    r = b.r
    top = h * .94
    (z1, r1) = stem[-1]
    rows = [(z0 + (z2 - z0) * k, q0 + (q2 - q0) * k) for (z0, q0), (z2, q2) in zip(stem, stem[1:]) for k in ((0, .33, .66) if fat else (0,))] + [(z1, r1), (h * .97, .012 * h ** .5)]
    b.trunk([(0, 0, z) for z, q in rows], [q for z, q in rows], BARK, 18 if fat else n, .13 if fat else .10, False, .50, seed)
    z0 = h * bare
    hearts = ((bare + .12, .03), (bare + .22, .18), (.62, .095), (.90, .010))  # a dark heart: the sky does not show between the rows
    o, k = len(b.v), 6
    for t, w in hearts:
        for j in range(k):
            g = TAU * j / k + t * 3
            q = V((math.cos(g), math.sin(g), 0))
            b.put(q * spread * h * w + UP * h * t, q + UP * .3, .46)
    for i in range(len(hearts) - 1):
        for j in range(k):
            b.face([o + i * k + j, o + i * k + (j + 1) % k, o + (i + 1) * k + (j + 1) % k, o + (i + 1) * k + j], PINES[0])
    off = r.random() * 6
    for i in range(whorls):
        t = i / (whorls - 1)
        u = t ** .88
        z = z0 + (top - z0) * u
        R = h * spread * ((1 - u) ** squat * (1 if i else .82) + .075) * (1.10 if i % 2 else .93)
        num = max(5, round(count * (1 - .38 * t)))
        off += 2.4
        for j in range(num):
            a = off + TAU * (j + r.uniform(-.18, .18)) / num
            Rj = R * r.uniform(.84, 1.16)
            zj = z + r.uniform(-.018, .018) * h * (1 - t)
            fall = min(Rj * drop * (1.15 - .55 * t), max(.2, zj - .8) * .66)     # the lowest tips stay off the ground
            bough(b, V((math.cos(a), math.sin(a), 0)) * r1 * .5 * (1 - t) + UP * (zj + .02 * h), a, Rj, fall, .56 + .10 * t, max(2, round(pairs * (1 - .45 * t))), fat, -.10 + .55 * t + r.uniform(-.3, .3), .12 + .22 * t)
    for j in range(4):                                                       # the leader
        q = V((math.cos(off + j * TAU / 4), math.sin(off + j * TAU / 4), 0))
        b.finger(UP * h * .955, UP * h * .925 + q * h * .030, UP, h * .022, PINES[2], .8, 1, UP + q)
    b.finger(UP * h * .93, UP * h * 1.01, V((0, -1, 0)), h * .020, PINES[2], .8, 1, V((0, -.5, .8)))
    b.finger(UP * h * .93, UP * h * 1.01, V((1, 0, 0)), h * .020, PINES[1], .8, 1, V((.5, 0, .8)))
    return b


SHAPES = (dict(whorls=12, count=8, bare=.17), dict(whorls=13, count=8, spread=.185, bare=.17), dict(whorls=10, count=9, spread=.22, bare=.19), dict(whorls=14, count=8, spread=.175, bare=.21))


def conifer(seed, h, fat=False):
    """The conifers of the hillside, 9 to 17 m. Trunk as before: radius .035 h at the foot, .018 h half way up. fat: for the ones the
    player walks past, four times as fine."""
    p = dict(SHAPES[seed % 4])
    if not fat:
        p["whorls"], p["count"] = round(p["whorls"] * .78), p["count"] - 1
    return fir(seed, h, pairs=4 if fat else 2, stem=[(-.6, .035 * h), (h * .5, .018 * h)], fat=fat, **p)


def big_cedar(seed, h):
    """Tall foreground conifer, 23 to 29 m, its lowest boughs above the roofs. Trunk as before: radius .022 h to .010 h."""
    return fir(seed, h, 15, 9, 4, [(-.6, .022 * h), (h * .7, .010 * h)], True, .145, .34, 11, .75, .80)


def loose_mesh(name, f):
    """A mesh without an object of its own, for instances."""
    if name not in CACHE:
        t = bpy.data.collections.new("tmp")
        ob = f().make(name, t)
        CACHE[name] = ob.data
        bpy.data.objects.remove(ob)
        bpy.data.collections.remove(t)
    return CACHE[name]


def near_pine(k, x, y):
    """The fine version of conifer k where the player comes close, else None."""
    from osb_level import TRAIL, TREEHOUSE
    if y > 60 and min(math.hypot(x - p.x, y - p.y) for p in TRAIL) > 11 and math.hypot(x - TREEHOUSE[0], y - TREEHOUSE[1]) > 21 or x < -100:
        return None
    return loose_mesh("NC_PineNear_%d" % k, lambda: conifer(70 + k, (11, 14, 9, 17)[k], True))


def street_tree(seed, h):
    """The street tree of the old block; the scene shows osb_street.tree() in its place."""
    t = lambda z: ((z + .2) / (h * .42 + .2))
    zs = (-.2, .05, .35, 1.3, h * .42 - .25, h * .42)
    return broadleaf(seed, stem=([(.08 * t(z), 0, z) for z in zs], [.17 - .05 * t(z) for z in zs]), fine=False)


def star_fir(seed, tiers, boughs, prongs):
    """The conifer of the far forest, 1 m tall: rings of drooping branches with one or three pointed fingers each."""
    b = G(seed)
    r, m = b.r, "pine_nature_far"
    if prongs == 3:
        b.trunk([(0, 0, -.06), (0, 0, .30)], [.020, .014], BARK, 4, 0)
    off = r.random() * 6
    for i in range(tiers):
        t = i / (tiers - 1)
        z, R, rise = .15 + .72 * t ** .92, .205 * (1 - t) ** .85 + .035, {3: .50, 5: .235}.get(tiers, .165) - .05 * t
        off += 2.4
        nb = max(4, boughs - (i * 2 // tiers))
        for j in range(nb):
            a = off + TAU * (j + r.uniform(-.12, .12)) / nb
            Rj, half, drop = R * r.uniform(.86, 1.16), math.pi / nb, -.055 * (1 - .5 * t)
            dz = r.uniform(-.022, .022) * (1 - t)
            rows = ((0, 0, rise, .42), (-1.12, .56, .020 + dz, .72), (0, 1.12, drop + dz, 1), (1.12, .56, .020 + dz, .72)) if prongs == 1 else \
                ((0, 0, rise, .42), (-1.05, .84, drop * .45, .95), (-.42, .62, .020, .74), (0, 1.08, drop, 1), (.42, .62, .020, .74), (1.05, .84, drop * .45, .95))
            o = len(b.v)
            for g, q, up, sh in rows:
                e = V((math.cos(a + g * half), math.sin(a + g * half), 0))
                b.put(e * Rj * q + UP * (z + up), e * (.75 if q else 0) + UP * .75, sh * (.86 + .14 * t))
            for k in range(1, len(rows) - 1):
                b.face([o, o + k, o + k + 1], m)
    o = len(b.v)
    for p, q in (((0, 0, 1.03), 1), ((.028, 0, .86), .8), ((-.014, .024, .86), .8), ((-.014, -.024, .86), .8)):
        b.put(p, (p[0] * 20, p[1] * 20, .6), q)
    for f in ((0, 1, 2), (0, 2, 3), (0, 3, 1)):
        b.face([o + e for e in f], m)
    return b


def far_pine(b, x, y, z, h, detail=True, far=None):
    """detail: True beside the town, False further off, 'speck' at the horizon. far: another material, for the horizon."""
    lift(b)
    r = b.r
    kind = (5, 6, 3) if detail is True else (3, 4, 1) if detail == "speck" else (5, 6, 1)
    k = r.randrange(3)
    T = cached(("fir", kind, k), lambda: star_fir(900 + k, *kind))
    w = h * r.uniform(.86, 1.18)
    z -= 0 if detail is True else h * .12                                    # these have no trunk
    b.stamp(T, (x, y, z), r.uniform(0, 6.28), (w, w, h), r.uniform(.72, 1.0), {"pine_nature_far": far or ("pine_nature_far" if r.random() < .5 else "pine_nature_far_b")})


# ---------------------------------------------------------------- broadleaf trees
def rosette(b, C, face, r, n0, n1, tone, keep=None, W=.66, fine=True, sag=.5, sway=1.0):
    """A cluster of big leaves that spring from one twig and hang over like an umbrella. face: where it looks; tone 0 to 1."""
    C, face = V(C), V(face).normalized()
    a = face.orthogonal().normalized()
    c = face.cross(a)
    off = b.r.random() * 6
    for ring, (n, th0, th1, k0, k1) in enumerate(((n0, 14, 58, .08, .98), (n1, 50, 102, .40, 1.10))):
        for i in range(n):
            ph = off + ring * .5 + TAU * (i + b.r.uniform(-.17, .17)) / n
            side = a * math.cos(ph) + c * math.sin(ph)
            u0, u1 = math.radians(th0), math.radians(th1 + b.r.uniform(-9, 9))
            p = C + (face * math.cos(u0) + side * math.sin(u0)) * r * k0
            q = C + (face * math.cos(u1) + side * math.sin(u1)) * r * k1 * b.r.uniform(.90, 1.10) - UP * r * sag * (.18 + .22 * ring)
            if keep and not (keep(p) and keep(q) and keep((p + q) / 2)):
                continue
            up = (face * .9 + side * (.35 + .5 * ring) + UP * .35).normalized()
            v = tone * 2.9 + .55 * (side.z + face.z * .4) - .85 * ring + b.r.uniform(-.45, .45)
            b.leaf_sheet(p, q, up, (q - p).length * W * b.r.uniform(.92, 1.08), (DEEP, MID, LIME, SUN)[max(0, min(3, int(v + .75)))], .50 - .10 * ring, 1.0 - .10 * ring, up, .13, .26, sway, fine)


STREET = ([(0, 0, -.12), (0, 0, .05), (.01, 0, .35), (.03, .01, 1.3), (.03, .01, 2.35), (.03, 0, 2.85)], [.25, .215, .175, .155, .160, .10])


def broadleaf(seed, limb=False, H=6.7, R=2.05, stem=STREET, fine=True):
    """Street tree with a wide crown in clear clusters."""
    b = G(seed)
    r, fork = b.r, stem[0][4][2]
    # where hands and arms go while somebody hangs on the limb
    keep = (lambda p: not (abs(p.x) < .55 and p.y > .25 and p.z < 3.95) and not (abs(p.x) < 1.0 and p.y > .1 and p.z < 3.62)) if limb else None
    b.trunk(*stem, BARK, 12, .06, False, .74, seed)
    turn = math.radians(90 + 36) if limb else r.random() * 1.2
    limbs = []
    for i in range(5):                                                       # main limbs flow out of the trunk
        a = turn + i * TAU / 5 + r.uniform(-.12, .12)
        q = V((math.cos(a), math.sin(a), 0))
        reach, z = R * r.uniform(.56, .64), r.uniform(4.25, 4.65) + (.3 if limb and i in (0, 4) else 0)
        pts = [V((.03, 0, fork - .34)) + q * .02, V((.03, 0, fork + .06)) + q * .09, V((0, 0, fork + .62)) + q * reach * .30, V((0, 0, fork + 1.25)) + q * reach * .62, V((0, 0, z)) + q * reach]
        b.trunk(pts, [.110, .105, .078, .058, .036], BARK, 6, .04, False, .8, seed + i)
        limbs.append(pts)
    b.trunk([(.03, 0, fork + .1), (.02, .02, 3.6), (0, 0, 4.7), (.05, .03, 5.6)], [.115, .085, .055, .03], BARK, 6, .04, False, .8, seed + 9)
    spots = [(turn + (i + .5) * TAU / 8 + r.uniform(-.11, .11), .90 + r.uniform(-.07, .07), 4.00 + r.uniform(-.18, .20), .72, 0) for i in range(8)]
    spots += [(turn + i * TAU / 6 + r.uniform(-.16, .16), .74 + r.uniform(-.06, .06), 4.84 + r.uniform(-.16, .16), .76, 1) for i in range(6)]
    spots += [(turn + .5 + i * TAU / 4 + r.uniform(-.2, .2), .42 + r.uniform(-.05, .05), 5.60 + r.uniform(-.12, .14), .76, 2) for i in range(4)] + [(0, .04, H - .42, .74, 3)]
    for a, k, z, s, tier in spots:                                           # angle, share of R, height, size
        out = V((math.cos(a), math.sin(a), 0))
        C = out * R * k + UP * z
        if limb and tier == 0 and math.sin(a) > .55:
            C.z += .42
        face = (out * (1.05 - .3 * tier) + UP * (.75 + .5 * tier)).normalized()
        rosette(b, C, face, s, 6, 9, .50 + .48 * (z - 3.6) / (H - 3.6), keep, fine=fine)
        if tier < 2:
            p = min(limbs, key=lambda q: (q[-1] - C).length)[-1 if tier else -2]
            q = C - face * .12
            b.trunk([p, p.lerp(q, .55) + UP * .08, q], [.036, .028, .016], BARK, 4, 0)
        inner = V((C.x * .62, C.y * .62, C.z - .10))                         # leaves deep inside close the crown from below
        for _ in range(3 if tier < 3 else 0):
            g = r.random() * TAU
            q = V((math.cos(g), math.sin(g), 0)) * s * .80
            p = inner + UP * .12
            if not keep or keep(p) and keep(p + q):
                b.leaf_sheet(p, inner + q - UP * r.uniform(.1, .3), UP + q * .4, s * .50, DEEP, .45, .72, UP + q, .1, .2, .6, False)
    if limb:                                                                 # the hold: exactly the bar it always was, and nothing at it moves
        b.trunk([(0, -.1, 3.16), (0, .5, 3.343), (0, 1.1, 3.527), (0, 1.7, 3.71), (0, 1.98, 3.84)], [.10, .083, .067, .05, .022], BARK, 8, 0, True)
        rosette(b, (0, 1.98, 3.90), (0, .45, 1), .50, 5, 7, .62, lambda p: not (p.y < 1.45 and p.z < 3.85), sway=0)
    return b


# ---------------------------------------------------------------- low plants
def bush_piece(seed, leaves=30, tone=0.0):
    """Round bush of separate leaves, radius 1 m."""
    b = G(seed)
    r = b.r
    o = len(b.v)
    b.ball((0, 0, .28), (.62, .62, .54), DEEP, 8, 5)
    for i in range(o, len(b.v)):
        q = b.v[i] - V((0, 0, .30))
        b.nv[i], b.shade[i] = q.normalized(), (.52 + .2 * max(0, q.z), 0)
    for i in range(leaves):
        z = 1 - 1.12 * (i + .5) / leaves
        k = math.sqrt(max(0, 1 - z * z))
        a = i * GOLD + r.uniform(-.2, .2)
        out = V((math.cos(a), math.sin(a), 0))
        n = out * k + UP * z
        p = V((n.x * .58, n.y * .58, .44 + n.z * .46))
        q = p + (out * (.34 + .40 * z) + UP * (.32 * z - .72 * k) + n * .28).normalized() * r.uniform(.56, .70)
        m = (DEEP, MID, LIME, SUN)[max(0, min(3, int(1.15 + 1.6 * z + tone + r.uniform(-.35, .5))))]
        b.leaf_sheet(p, q, n + UP * .5, .46 * r.uniform(.9, 1.1), m, .50, .92 + .08 * z, n + UP * .35, .14, .3, .8, False)
    return b


def bloom_piece(seed, petals=6):
    """Flower head of round petals, radius 1 m, facing up."""
    b = G(seed)
    for ring, (n, th, size, z) in enumerate(((petals, 58, .62, .0), (3, 20, .55, .22))):
        for i in range(n):
            a, t = TAU * (i + ring * .4 + b.r.uniform(-.1, .1)) / n, math.radians(th)
            d = V((math.cos(a) * math.sin(t), math.sin(a) * math.sin(t), math.cos(t)))
            side = UP.cross(d).normalized()
            up = d.cross(side)
            C = d * .78 + UP * (z * .3 - .25)
            o = b.put(C + d * .18, d, 1)
            for j in range(5):
                h = TAU * j / 5 + .3
                q = side * math.cos(h) + up * math.sin(h)
                b.put(C + q * size - d * .16, d * .6 + q * .8, .84)
            for j in range(5):
                b.face([o, o + 1 + j, o + 1 + (j + 1) % 5], "flower_nature_pink")
    return b


def daisy_piece(m):
    b = G(3)
    for i in range(5):
        a = TAU * i / 5
        b.face([b.put((math.cos(a + g) * k, math.sin(a + g) * k, z), UP, sh) for g, k, z, sh in ((0, 0, .05, .82), (-.55, .95, .16, 1), (0, 1.08, .02, 1), (.55, .95, .16, 1))], m)
    o = [b.put(p, UP + V(p)) for p in ((0, 0, .24), (.3, 0, .10), (-.15, .26, .10), (-.15, -.26, .10))]
    for f in ((0, 1, 2), (0, 2, 3), (0, 3, 1)):
        b.face([o[q] for q in f], "flower_nature_eye" if m != "flower_yellow" else "flower_white")
    return b


def bush(b, x, y, z, s, m=None, tufts=22, bloom=0):
    lift(b)
    r = b.r
    dark = bool(m) and any(q in ("pine_b", "leaf_c") for q in m)
    n, k = 24 if tufts <= 16 else 34, r.randrange(3)
    T = cached(("bush", n, k), lambda: bush_piece(40 + k, n, (k - 1) * .22))
    w, sz = s * 1.02, s * r.uniform(.92, 1.15)
    b.stamp(T, (x, y, z), r.uniform(0, 6.28), (w * r.uniform(.9, 1.1), w * r.uniform(.9, 1.1), sz), .92 if dark else r.uniform(.92, 1), {SUN: LIME, LIME: MID, MID: DEEP} if dark else None)
    if bloom:
        off = r.random() * 6
        for i in range(bloom + 2):
            q = 1 - .80 * (i + .4) / (bloom + 2)
            k = math.sqrt(1 - q * q)
            d = V((k * math.cos(off + i * GOLD), k * math.sin(off + i * GOLD), q))
            p = V((x + d.x * w, y + d.y * w, z + sz * (.32 + d.z * .84)))
            F = cached(("bloom", i % 2), lambda: bloom_piece(60 + i % 2, 6 - i % 2))
            b.stamp(F, p, r.uniform(0, 6), min(.16, s * .20) * r.uniform(.85, 1.15), 1, None, UP.rotation_difference(d + UP * .3).to_matrix())


def fern_piece(seed, fronds=9, pairs=7):
    """Fern 1 m wide: arching fronds with a pointed leaflet on either side of the rib."""
    b = G(seed)
    r = b.r
    for f in range(fronds):
        a = TAU * (f + r.uniform(-.22, .22)) / fronds
        d = V((math.cos(a), math.sin(a), 0))
        s = V((-d.y, d.x, 0))
        inner = f % 3 == 0
        L = r.uniform(.82, 1.08) * (.60 if inner else 1)
        high = r.uniform(.36, .48) * (1.7 if inner else 1)
        line = lambda t: d * L * (t * .92 + .06) + UP * (high * math.sin(t * 2.55) + .02)
        m = "fern_nature_b" if f % 3 == 1 else "fern_nature_a"
        for i in range(pairs):
            t = .18 + .74 * i / (pairs - 1)
            w = L * .34 * math.sin((.18 + .76 * t) * math.pi) ** .7
            p = line(t)
            T = (line(t + .04) - line(t - .04)).normalized()
            n = s.cross(T).normalized()
            n = n if n.z > 0 else -n
            for sg in (-1, 1):
                b.finger(p - T * .012, p + (s * sg * .92 + T * .55).normalized() * w - UP * w * .28, n, w * .44, m, .62 + .25 * t, 1.0, n * .9 + UP * .4, False, (t * .6, t * .8 + .1))
        b.finger(line(.86), line(1.04), UP + d, L * .09, m, .9, 1, UP, False, (.5, .9))
        o = len(b.v)                                                        # rib
        for t in (0, .35, .68, .95):
            for sg in (-1, 1):
                b.put(line(t) + s * sg * .014 * (1.2 - t) + UP * .004, UP, .55 + .4 * t, t * .6)
        for i in range(3):
            b.face([o + 2 * i, o + 2 * i + 1, o + 2 * i + 3, o + 2 * i + 2], "fern_nature_b")
    return b


def fern(b, x, y, z, s):
    lift(b)
    k = b.r.randrange(3)
    T = cached(("fern", k), lambda: fern_piece(20 + k, 8 + k % 2, 9))
    b.stamp(T, (x, y, z), b.r.uniform(0, 6.28), (s, s, s * b.r.uniform(.9, 1.15)), b.r.uniform(.88, 1))


def grass_piece(seed, blades):
    """Soft tuft, 1 m tall. Lit as the lawn is, straight from above, and nearly as dark as the lawn at its foot."""
    b = G(seed)
    r = b.r
    for i in range(blades):
        a = TAU * (i + r.uniform(-.3, .3)) / blades
        d, s = V((math.cos(a), math.sin(a), 0)), V((-math.sin(a), math.cos(a), 0))
        h, out, w = r.uniform(.62, 1.05), r.uniform(.30, .75), r.uniform(.085, .12)
        p = d * r.uniform(.05, .30)
        o = [b.put(q + s * sg * e, UP + d * .15, sh, sw) for q, e, sh, sw in ((p, w, .86, 0), (p + d * out * .35 + UP * h * .62, w * .8, .95, .4)) for sg in (-1, 1)]
        o.append(b.put(p + d * out + UP * h * .96, UP + d * .3, 1, .8))
        b.face([o[0], o[1], o[3], o[2]], "leaf_nature_grass"); b.face(o[2:], "leaf_nature_grass")
    return b


def grass_clump(b, x, y, z, h, m=None):
    lift(b)
    k = b.r.randrange(4)
    own = {"leaf_nature_grass": MID} if m == "leaf_a" else {"leaf_nature_grass": "leaf_nature_grass_b"} if b.r.random() < .45 else None
    b.stamp(cached(("grass", k), lambda: grass_piece(10 + k, 5 + k % 2)), (x, y, z), b.r.uniform(0, 6.28), (h, h, h * b.r.uniform(.85, 1.1)), 1, own)


def meadow_flower(b, x, y, z, h, m):
    lift(b)
    b.face([b.put((x + u, y, z + w), UP, .9) for u, w in ((-.012, 0), (.012, 0), (0, h))], "leaf_nature_grass_b")
    b.stamp(cached(("daisy", m), lambda: daisy_piece(m)), (x, y, z + h), b.r.uniform(0, 6), b.r.uniform(.06, .085), 1, None, Matrix.Rotation(b.r.uniform(-.3, .3), 3, 'X'))


def vines(b, x, y, ztop, length, w=1.0, ny=-1):
    """A curtain of hanging strands with pairs of pointed leaves, on a wall that faces ny."""
    lift(b)
    r = b.r
    strands = max(3, round(4.2 * w))
    for i in range(strands):
        u = (i + .5) / strands - .5
        L = length * (1 - 1.1 * abs(u)) * r.uniform(.72, 1.05)
        n, bend = max(3, round(L / .17)), r.uniform(-.12, .12)
        for j in range(n):
            t = j / n
            p = V((x + u * w * .95 + bend * math.sin(t * 3) + r.uniform(-.03, .03), y + ny * (.07 + .10 * math.sin(math.pi * min(1, t * 1.6 + .15))), ztop - t * L))
            for sg in (-1, 1):
                q = p + V((sg * r.uniform(.12, .24), ny * r.uniform(.03, .10), -r.uniform(.16, .26)))
                b.leaf_sheet(p, q, V((sg * .25, ny, .55)), r.uniform(.15, .20), (DEEP, MID, LIME, SUN)[max(0, min(3, int(2.1 - t + r.uniform(-.5, .9))))], .58, 1.0, V((sg * .3, ny, .5)), .12, .3, .8, False)


# ---------------------------------------------------------------- stone
def boulder_piece(seed, n=4, moss=False):
    """Rounded boulder, about 1 m in radius: a ball cut by soft planes. n: rows of faces on each of its sides."""
    r = random.Random(seed)
    cuts = [V((0, 0, 1))]
    while len(cuts) < 9:
        q = V((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-.5, .8))).normalized()
        if all(q.dot(c) < .72 for c in cuts):
            cuts.append(q)
    far = [r.uniform(.74, .92) for _ in cuts]
    point = lambda d: d * min(1.10, sum(max(0, d.dot(c) / f) ** 10.0 for c, f in zip(cuts, far)) ** (-1 / 10.0))
    b = G(seed)
    ids = {}

    def vert(p):
        key = tuple(round(q, 4) for q in p)
        if key not in ids:
            d = V(p).normalized()
            a = d.orthogonal().normalized() * .06
            c = d.cross(a)
            nn = (point((d + a).normalized()) - point((d - a).normalized())).cross(point((d + c).normalized()) - point((d - c).normalized()))
            ids[key] = b.put(point(d), nn if nn.dot(d) > 0 else -nn)
        return ids[key]
    warp = lambda t: math.tan(t * math.pi / 4)
    for ax in range(3):
        for sg in (-1, 1):
            if ax == 2 and sg < 0:
                continue                                                    # nobody sees the underside
            for i in range(n):
                for j in range(n):
                    q = []
                    for u, w in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)):
                        p = [0, 0, 0]
                        p[ax], p[(ax + 1) % 3], p[(ax + 2) % 3] = sg, warp(2 * u / n - 1), warp(2 * w / n - 1)
                        q.append(vert(p))
                    b.face(q, "nature_rock")
    if moss:                                                                 # a cushion of moss that thins out over the edge
        cover, count = {}, {}
        for f in list(b.f):
            c = sum((b.v[i] for i in f), V((0, 0, 0))) / 4
            q = sum((b.nv[i] for i in f), V((0, 0, 0))).normalized()
            if c.z > 0 and mnoise.noise(c * 2.1 + V((seed, 0, 0))) * 1.1 + q.z * .8 > .42:
                for i in f:
                    count[i] = count.get(i, 0) + 1
                    if i not in cover:
                        cover[i] = b.put(b.v[i] + b.nv[i] * (.04 + .04 * mnoise.noise(b.v[i] * 3.7)), b.nv[i], .92)
                b.face([cover[i] for i in f], "moss_nature")
        for i, k in count.items():
            if k < 4:                                                        # rim: sinks into the stone
                q = cover[i]
                b.v[q] = b.v[q] - b.nv[q] * .075
                b.shade[q] = (.72, 0)
    return b


HITS = None                                                                  # while set, every rock also puts a coarse copy here, for the collision


def rock(b, x, y, z, s, m="rock", moss=False):
    lift(b)
    r = b.r
    n, k = (2 if s > 1.25 else 4 if s > .5 else 3), r.randrange(5)
    own = "nature_rock_b" if m == "rock_dark" else r.choice(("nature_rock", "nature_rock_b"))
    turn, size, tilt = r.uniform(0, 6.28), (s * r.uniform(.95, 1.35), s * r.uniform(.9, 1.2), s * r.uniform(.80, 1.05)), Matrix.Rotation(r.uniform(-.14, .14), 3, 'X')
    b.stamp(cached(("rock", n, k, moss), lambda: boulder_piece(200 + k, n, moss)), (x, y, z), turn, size, 1, {"nature_rock": own}, tilt)
    if HITS is not None:
        HITS.stamp(cached(("rock", 2, k, False), lambda: boulder_piece(200 + k, 2)), (x, y, z), turn, size, 1, None, tilt)


# ---------------------------------------------------------------- homes far away
def far_house(b, x, y, z, r, turn=0.0, big=False):
    """White house with a red roof that stands over on all sides; its windows face -Y before turning. About 90 triangles."""
    lift(b)
    c, q = math.cos(turn), math.sin(turn)
    P = lambda u, v, w: V((x + u * c - v * q, y + u * q + v * c, z + w))
    N = lambda u, v, w: V((u * c - v * q, u * q + v * c, w))
    wall, roof, trim = r.choice(("nature_wall", "nature_wall", "nature_wall_b")), "nature_roof", "nature_wall"

    def block(u0, u1, v0, v1, w0, w1, m):
        for a, d, n in (((u0, v0), (u1, v0), (0, -1)), ((u1, v0), (u1, v1), (1, 0)), ((u1, v1), (u0, v1), (0, 1)), ((u0, v1), (u0, v0), (-1, 0))):
            b.face([b.put(P(*a, w0), N(*n, 0)), b.put(P(*d, w0), N(*n, 0)), b.put(P(*d, w1), N(*n, 0)), b.put(P(*a, w1), N(*n, 0))], m)

    def hip(u0, u1, v0, v1, w, up, o, ridge):
        """Hipped roof with an overhang o and a thick edge."""
        a0, a1, e0, e1 = u0 - o, u1 + o, v0 - o, v1 + o
        block(a0, a1, e0, e1, w - .14, w + .22, trim)
        m, l = (e0 + e1) / 2, (a1 - a0) / 2 * ridge
        A, D, E, F = (a0, e0, w + .22), (a1, e0, w + .22), (a1, e1, w + .22), (a0, e1, w + .22)
        R0, R1 = ((a0 + a1) / 2 - l, m, w + .22 + up), ((a0 + a1) / 2 + l, m, w + .22 + up)
        g = (e1 - e0) / 2
        for f, n in (([A, D, R1, R0], (0, -up, g)), ([E, F, R0, R1], (0, up, g)), ([D, E, R1], (up, 0, g)), ([F, A, R0], (-up, 0, g))):
            b.face([b.put(P(*p), N(*n)) for p in f], roof)
        b.face([b.put(P(*p[:2], w - .14), N(0, 0, -1)) for p in (A, D, E, F)], trim)

    def windows(us, v, w, wide, tall, side=0):
        """side: quarter turns; the wall lies -v away from the middle of the house."""
        k, s = ((1, 0), (0, 1), (-1, 0), (0, -1))[side]
        for u in us:
            b.face([b.put(P((u + sx * wide / 2) * k - (v - .05) * s, (u + sx * wide / 2) * s + (v - .05) * k, w + sz * tall / 2), N(s, -k, 0)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))], pane(round(x + u + 3 * side, 1), round(y, 1), round(z + w, 1)))
    w, d, h = r.uniform(7.5, 10.5), r.uniform(6.2, 7.6), r.choice((3.6, 5.8, 5.8))
    block(-w / 2, w / 2, -d / 2, d / 2, -2.0, h, wall)
    hip(-w / 2, w / 2, -d / 2, d / 2, h, r.uniform(1.9, 2.5), .75, .55)
    for k in range(2 if h > 5 else 1):
        windows((-w * .32, 0, w * .32), -d / 2, h - 1.4 - 2.5 * k, 1.25, 1.5)
        windows((-w * .30, w * .30), -d / 2, h - 1.4 - 2.5 * k, 1.25, 1.5, 2)   # the golf course looks at their backs
        for side in (1, 3):
            windows((-d * .22, d * .22), -w / 2, h - 1.4 - 2.5 * k, 1.15, 1.5, side)
    if r.random() < .55:                                                     # lower wing, or a tower as in the picture
        s = r.choice((-1, 1))
        if r.random() < .5:
            u = s * (w / 2 + 1.5)
            block(u - 2.2, u + 2.2, -d * .28, d * .42, -2.0, 3.0, wall); hip(u - 2.2, u + 2.2, -d * .28, d * .42, 3.0, 1.3, .55, .3)
            windows((u,), -d * .28, 1.7, 1.5, 1.4)
        else:
            u = s * w * .30
            block(u - 1.7, u + 1.7, -d / 2 - .7, -d / 2 + 2.7, -2.0, h + 2.6, wall); hip(u - 1.7, u + 1.7, -d / 2 - .7, -d / 2 + 2.7, h + 2.6, 1.5, .5, .1)
            windows((u,), -d / 2 - .7, h + 1.4, 1.2, 1.3); windows((u,), -d / 2 - .7, h - 1.5, 1.2, 1.5)
    u = r.choice((-1, 1)) * w * .24
    block(u - .45, u + .45, .3, 1.2, h, h + 2.9, trim)


# ---------------------------------------------------------------- land far away
def cone_map(b, cx, cy, rays, rows, point, bands, arc=(0, TAU)):
    """A hill as rays from its middle. point(a, k) gives (distance, height) at row k; bands[k] is the material between row k and the
    next, or a function of the ray. Smooth all over, and a band ends exactly on a row, so its edge is a clean line."""
    whole = arc == (0, TAU)
    n = rays if whole else rays + 1
    grid = [[None] * n for _ in range(rows)]
    for i in range(n):
        a = arc[0] + (arc[1] - arc[0]) * i / rays
        for k in range(rows):
            d, z, sh = point(a, k)
            grid[k][i] = (V((cx + d * math.cos(a), cy + d * math.sin(a), z)), sh)
    at = lambda k, i: grid[max(0, min(rows - 1, k))][i % n if whole else max(0, min(n - 1, i))][0]
    num = {}
    for k in range(rows):
        for i in range(n):
            u, w = at(k, i + 1) - at(k, i - 1), at(k + 1, i) - at(k - 1, i)
            q = u.cross(w)
            num[k, i] = b.put(grid[k][i][0], (q if q.z > 0 else -q) if q.length > 1e-6 else UP, grid[k][i][1])
    for k in range(rows - 1):
        for i in range(rays):
            j = (i + 1) % n
            m = bands[k](i) if callable(bands[k]) else bands[k]
            f = [num[k, i], num[k, j], num[k + 1, j], num[k + 1, i]]
            b.face(f if (at(k + 1, i) - at(k + 1, j)).length > 1e-4 else f[:3], m)
    return b


def snow_mountain(b, cx, cy, R, h, seed):
    """The one big mountain: broad and soft, a worn round top, and snow that runs down the gullies in long and short tongues."""
    r = random.Random(seed)
    ph = [r.uniform(0, TAU) for _ in range(8)]
    rays, body = 330, 14
    snow = 6
    wave = lambda x: abs((x / math.pi) % 2 - 1)                              # 0..1..0 with sharp turns: pointed tongues, pointed rock

    def rib(a, t):                                                           # 1 on a ridge, 0 in a gully
        k = .5 + .5 * math.sin(a * 19 + ph[0] + 1.6 * math.sin(a * 3 + ph[1]) + .6 * t)
        f = .5 + .5 * math.sin(a * 47 + ph[2] + 2.0 * math.sin(a * 5 + ph[3]) - .7 * t)
        return .62 * k + .38 * f

    def shape(a, t):                                                         # t 0 at the foot, 1 at the top
        side = 1 + .12 * math.sin(a + ph[4]) + .07 * math.sin(a * 3 + ph[5])
        d = R * side * ((1 - t) ** 1.75 * .84 + .16 * (1 - t) ** .5)
        up = h * (t - .10 * t ** 7) + h * .05 * math.sin(a * 2 + ph[5]) * math.sin(t * math.pi) ** 2
        g = math.sin(min(1, t * 1.05) * math.pi) ** .7
        return d * (1 + .05 * g * (rib(a, t) - .5)), up + h * .040 * g * (rib(a, t) - .5)

    def line(a):                                                             # height of the snow line on this ray
        big = wave(a * 19 + ph[0] + 1.6 * math.sin(a * 3 + ph[1]) + math.pi / 2)
        small = wave(a * 47 + ph[2] + 2.0 * math.sin(a * 5 + ph[3]) + math.pi / 2)
        return .40 + .20 * big + .15 * small + .22 * mnoise.noise((math.cos(a) * 4.5, math.sin(a) * 4.5, seed))

    def point(a, k):
        s = line(a)
        n = body - snow
        t = s * (k / n) ** .9 if k <= n else s + (1 - s) * ((k - n) / (snow - 1)) ** .85
        d, z = shape(a, min(t, .9999))
        return d, z - 12 * (1 - t) ** 3, .84 + .16 * rib(a, t) if t < .93 else 1
    cone_map(b, cx, cy, rays, body, point, ["mountain_nature_low"] * 2 + ["mountain_nature"] * (body - snow - 2) + ["snow_nature"] * snow)


def ridge(b, pts, h, depth, seed, hill, pine, step=9.0, base=-6):
    """A long wooded ridge along pts [(x, y)]: a soft back with small pointed trees that break its skyline."""
    r = random.Random(seed)
    P = [V((*p, 0)) for p in pts]
    L = sum((q - p).length for p, q in zip(P, P[1:]))
    n = max(8, int(L / 26))
    ph = [r.uniform(0, 6) for _ in range(4)]

    def spine(s):
        s *= L
        for p, q in zip(P, P[1:]):
            l = (q - p).length
            if s <= l or q is P[-1]:
                t = (q - p) / l
                return p + t * min(s, l), V((-t.y, t.x, 0))
            s -= l

    def top(s):
        return h * (math.sin(math.pi * min(1, max(0, s))) ** .45) * (.76 + .16 * math.sin(s * 7 + ph[0]) + .10 * math.sin(s * 17 + ph[1]) + .04 * math.sin(s * 41 + ph[2]))
    rows = (-1, -.72, -.40, 0, .5, 1)
    shape = lambda v: max(0, 1 - abs(v) ** 1.8)

    def ground(s, v):
        p, q = spine(s)
        return p + q * depth * (v + .10 * math.sin(s * 23 + ph[3])) + UP * (base + (top(s) - base) * shape(v))
    num = {}
    for i in range(n + 1):
        s = i / n
        for k, v in enumerate(rows):
            u = ground(min(1, s + .01), v) - ground(max(0, s - .01), v)
            w = ground(s, min(1, v + .05)) - ground(s, max(-1, v - .05))
            q = u.cross(w)
            num[i, k] = b.put(ground(s, v), q if q.z > 0 else -q, .92)
    for i in range(n):
        for k in range(len(rows) - 1):
            b.face([num[i, k], num[i + 1, k], num[i + 1, k + 1], num[i, k + 1]], hill)
    for v0, v1, gap in ((-.06, .04, .8), (-.24, -.08, .8), (-.44, -.26, .95), (-.66, -.46, 1.15), (-.90, -.70, 1.4)):   # trees: close together on the skyline
        s = r.random() * .01
        while s < 1:
            v = r.uniform(v0, v1)
            p = ground(s, v)
            if p.z > 1:
                k = r.uniform(.62, 1.30)
                far_pine(b, p.x, p.y, p.z - (3 if v0 == -.05 else 1), 25 * k, "speck", pine)
            s += step * gap * r.uniform(.7, 1.3) / L
    return b


def cloud_piece(seed):
    """Heaped summer cloud on a level base, about 1 across to each side of its middle: puffs that melt together."""
    r = random.Random(seed)
    puffs = [(V((0, 0, .06)), .34)]
    for i in range(11):
        t = -1 + 2 * (i + r.uniform(.2, .8)) / 11
        q = (1 - abs(t) ** 1.8)
        puffs.append((V((t * .86, r.uniform(-.16, .16), .02 + .36 * q * r.uniform(.35, 1.1))), (.12 + .13 * q) * r.uniform(.85, 1.25)))
    b = G(seed)
    n, m = 54, 15

    def reach(d):                                                            # where a ray from the middle leaves the heap, blended
        far = [0.05]
        for c, R in puffs:
            k = d.dot(c)
            q = k * k - c.length_squared + R * R
            if q > 0 and k + math.sqrt(q) > 0:
                far.append(k + math.sqrt(q))
        return sum(f ** 26 for f in far) ** (1 / 26)

    def point(a, e):
        d = V((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)))
        return d * reach(d)
    num = {}
    for k in range(m):
        e = math.pi / 2 * (k / (m - 1)) ** 1.15
        for i in range(n if k < m - 1 else 1):
            a = TAU * i / n
            q = (point(a + .05, e) - point(a - .05, e)).cross(point(a, min(e + .05, 1.56)) - point(a, e - .05)) if k < m - 1 else UP
            p = point(a, e)
            num[k, i] = b.put(p, (q if q.dot(p) > 0 else -q) if k else q.normalized() + UP * -.3)
    for k in range(m - 1):
        for i in range(n):
            j = (i + 1) % n
            b.face([num[k, i], num[k, j], num[k + 1, j], num[k + 1, i]] if k < m - 2 else [num[k, i], num[k, j], num[k + 1, 0]], "cloud")
    c = b.put((0, 0, .02), -UP)
    ring = [b.put(b.v[num[0, i]], -UP + b.v[num[0, i]].normalized() * .35) for i in range(n)]
    for i in range(n):
        b.face([c, ring[(i + 1) % n], ring[i]], "cloud")
    return b


def clouds(c):
    """Heaped clouds with a level base. They drift round the town."""
    r = random.Random(12)
    b = G(94)
    for i in range(11):
        a = TAU * i / 11 + r.uniform(-.15, .15)
        R, s = r.uniform(420, 580), r.uniform(36, 74)
        T = cached(("cloud", i % 4), lambda: cloud_piece(300 + i % 4))
        b.stamp(T, (R * math.cos(a), R * math.sin(a), r.uniform(105, 190)), a + math.pi / 2 + r.uniform(-.2, .2), (s, s * .8, s * r.uniform(.75, .95)))
    b.make("NC_Clouds", c, recalc=False)


def isle(c, name, cx, cy, rx, ry, h, seed, trees, homes=0):
    """A wooded island: a soft mound on a foot of smooth rock. Returns its height at x, y."""
    r = random.Random(seed)
    p = [r.uniform(0, 6) for _ in range(5)]

    def z(x, y):
        u, w = (x - cx) / rx, (y - cy) / ry
        a = math.atan2(w, u)
        d = math.hypot(u, w) * (1 + .12 * math.sin(a * 3 + p[0]) + .07 * math.sin(a * 5 + p[1]))
        k = max(0, 1 - d)
        return -5 + (h + 5) * (k ** .62) * (.78 + .22 * math.sin(u * 5 + p[2]) * math.cos(w * 3 + p[3])) + 1.2 * math.sin(u * 17 + p[4]) * k
    b = G(seed)
    b.r = random.Random(seed)
    near = math.hypot(cx, cy) < 220
    rays, foot = 64 if rx > 60 else 40, min(2.6, h * .3)

    def edge(a, level):                                                      # how far out the ground reaches this height
        lo, hi = 0.0, 1.35
        for _ in range(16):
            q = (lo + hi) / 2
            lo, hi = (q, hi) if z(cx + rx * q * math.cos(a), cy + ry * q * math.sin(a)) > level else (lo, q)
        return lo

    def point(a, k):
        e, g = edge(a, -4.0), edge(a, foot + .8 * math.sin(a * 11 + p[2]))
        q = (e, g + (e - g) * .35, g, g * .86, g * .66, g * .42, g * .2, 0)[k]
        x, y = rx * q * math.cos(a), ry * q * math.sin(a)
        return math.hypot(x, y), z(cx + x, cy + y) + (.6 if k == 1 else 0), 1
    # rays are taken in the angle of the ellipse, so ask for the true direction
    grid = []
    for k in range(8):
        row = []
        for i in range(rays):
            a = TAU * i / rays
            q = point(a, k)
            d = V((rx * math.cos(a), ry * math.sin(a), 0)).normalized() * q[0]
            row.append(V((cx + d.x, cy + d.y, q[1])))
        grid.append(row)
    num = {}
    for k in range(8):
        for i in range(rays):
            q = (grid[k][(i + 1) % rays] - grid[k][i - 1]).cross(grid[min(7, k + 1)][i] - grid[max(0, k - 1)][i])
            num[k, i] = b.put(grid[k][i], (q if q.z > 0 else -q) if q.length > 1e-6 and k < 7 else UP)
    for k in range(7):
        for i in range(rays):
            j = (i + 1) % rays
            f = [num[k, i], num[k, j], num[k + 1, j], num[k + 1, i]]
            b.face(f if k < 6 else f[:3], "nature_rock_b" if k < 2 else "nature_floor")
    for i in range(int(rays * (.8 if near else .5))):                        # boulders along the foot
        a = r.uniform(0, TAU)
        e = edge(a, r.uniform(-2.2, foot * .5))
        s = r.uniform(.8, 1.7) if near else r.uniform(1.6, 3.6)
        x, y = cx + rx * e * math.cos(a), cy + ry * e * math.sin(a)
        rock(b, x, y, max(z(x, y), -2.2) + s * .15, s)
    put, tries = [], 0
    while len(put) < homes and tries < 400:
        tries += 1
        x, y = cx + r.uniform(-.7, .7) * rx, cy + r.uniform(.25, .75) * ry
        if 2 < z(x, y) < h * .55 and all(math.hypot(x - u, y - w) > 15 for u, w in put):
            put.append((x, y))
            far_house(b, x, y, z(x, y), r, math.pi + r.uniform(-.3, .3))     # windows face the town
    done = tries = 0
    while done < trees and tries < trees * 12:
        tries += 1
        a, k = r.uniform(0, 6.283), math.sqrt(r.random())
        x, y = cx + rx * k * math.cos(a), cy + ry * k * math.sin(a)
        if z(x, y) > min(2.4, h * .2) + .4 and all(math.hypot(x - u, (y - w) * .6) > 7 for u, w in put):
            done += 1
            far_pine(b, x, y, z(x, y) - .5, r.uniform(9, 15) if h < 20 else r.uniform(13, 21), True if near else "speck")
    b.make("NC_FarIsle_" + name, c, recalc=False)
    return z


def headland(c, shore, height, sea):
    """Wooded far shore that closes the view east along Main Street: hills, small groups of white homes, a conifer skyline."""
    r = random.Random(23)
    b = G(95)
    ys = [-320 + 11 * i for i in range(66)]
    ds = (-9, -4, 1, 5, 10, 20, 34, 52, 74, 100, 130, 165, 205, 250, 300, 360, 420)
    at = lambda y, d: V((shore(y) + d, y, height(shore(y) + d, y) + (1.4 * math.sin(y * .31) if -5 < d < 4 else 0)))
    num = {}
    for i, y in enumerate(ys):
        for k, d in enumerate(ds):
            e = .8 + abs(d) * .05
            q = (at(y, d + e) - at(y, d - e)).cross(at(y + e, d) - at(y - e, d))
            num[i, k] = b.put(at(y, d), q if q.z > 0 else -q)
    for i in range(len(ys) - 1):
        for k in range(len(ds) - 1):
            b.face([num[i, k], num[i, k + 1], num[i + 1, k + 1], num[i + 1, k]], "nature_rock_b" if k < 3 else "nature_floor")
    for y in [-300 + 7.5 * i for i in range(78)]:
        s = r.uniform(1.5, 3.4)
        rock(b, shore(y) + r.uniform(-2, 4), y + r.uniform(-3, 3), sea + s * .25, s)
    b.make("NC_FarHeadland", c, recalc=False)
    b = G(96)
    town = []
    for _ in range(26):                                                      # groups of two to four, open wood between them
        y0, d0 = r.uniform(-165, 190), r.uniform(12, 80)
        for _ in range(r.randint(2, 4)):
            y, x = y0 + r.uniform(-19, 19), shore(y0) + d0 + r.uniform(-10, 14)
            if len(town) < 48 and x > shore(y) + 9 and all(math.hypot(x - a, y - q) > 14 for a, q in town):
                town.append((x, y))
                far_house(b, x, y, height(x, y), r, -math.pi / 2 + r.uniform(-.25, .25))
    b.make("NC_FarHeadlandTown", c, recalc=False)
    from osb_world import Chunks
    trees = Chunks("NC_FarHeadlandPines", c, 130, 97)
    placed = 0
    while placed < 1150:
        y = r.uniform(-300, 390)
        x = shore(y) + r.uniform(7, 215) * r.uniform(.6, 1)
        if any(math.hypot((x - a) * (1 if x > a else .55), y - q) < 9 for a, q in town):    # the view down to the water stays open
            continue
        placed += 1
        far_pine(trees.at(x, y), x, y, height(x, y) - .5, r.uniform(12, 22), False if x < 330 else "speck")
    trees.make()


def peaks(c):
    """One snow mountain across the bay, and wooded ridges that overlap behind each other all round."""
    b = G(92)
    snow_mountain(b, 790, -400, 370, 178, 4)
    ridge(b, [(700, 260), (760, 0), (700, -300), (560, -560)], 62, 90, 11, "far_nature_hill_b", "far_nature_pine_b", 9.5)
    ridge(b, [(-760, -430), (-640, -160), (-660, 160), (-560, 420)], 105, 95, 12, "far_nature_hill", "far_nature_pine", 9.5)
    ridge(b, [(-560, 430), (-330, 610), (-40, 660), (260, 640), (520, 470)], 128, 100, 13, "far_nature_hill", "far_nature_pine", 9.5)
    ridge(b, [(560, -600), (330, -720), (0, -730), (-330, -690), (-620, -520)], 74, 80, 14, "far_nature_hill_b", "far_nature_pine_b", 9.5)
    b.make("NC_FarPeaks", c, recalc=False)


def forest(c, taken, land, inside, edge_gap, head_height):
    """Trees on all the land that cannot be reached, thick beside the town and thinner towards the mountains."""
    from osb_world import Chunks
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
            g = edge_gap(x, y)
            far_pine(trees.at(x, y), x, y, z - .3, r.uniform(h0, h1), True if g < 45 else False if g < 190 else "speck")
            done += 1
        count += done
    trees.make()
    return count


def ground_cover(c, W):
    global HITS
    HITS = G(961)
    try:
        _ground_cover(c, W)
    finally:
        hits, HITS = HITS, None
    hits.make("COL_Stones", c, recalc=False)


def _ground_cover(c, W):
    """Grass, flowers, ferns, bushes and stones on every lawn and slope inside the fence. W is osb_world."""
    r = random.Random(61)
    land, inside, edge_gap = W.land, W.inside, W.edge_gap
    grass, plants, stones = W.Chunks("NC_Grass", c, 40, 900), W.Chunks("NC_Plants", c, 50, 930), G(960)
    houses = [(x, 67 + (i % 2) * 2) for i, x in enumerate((-60, -30, 4, 38, 66))]
    tx, ty = W.L.TREEHOUSE
    path = ((-77.6, 8), (-80.3, 9.2), (-83, 10.5), (-85.2, 13.2), (-87.5, 16), (-88, 19.5), (-88.5, 23), (-87, 26.5), (-85.5, 30), (-83, 32), (-80, 33.5))

    def open_ground(x, y, gap=2.7):
        if not inside(x, y) or edge_gap(x, y) < .5 or W.trail_gap(x, y) < gap:
            return False
        if y > 61.4:
            return not (y < 74 and any(abs(x - a) < 6 and abs(y - q) < 5 or abs(x - a - 8.4) < 2 or abs(x - a) < 1.2 and y < q for a, q in houses))
        return x < -77.6 and y > -11 and math.hypot(x + 82.4, y - 21.5) > 3.8 and min(math.hypot(x - a, y - q) for a, q in path) > 1.7
    n = tries = 0                                                            # tufts gather in patches and against the fence
    while n < 3000 and tries < 60000:
        tries += 1
        x, y = r.uniform(-98, 96), r.uniform(-12, 119)
        if not open_ground(x, y):
            continue
        patch = math.sin(x * .31 + 1) * math.cos(y * .27) + .5 * math.sin(x * .13 - y * .19)
        if r.random() > .22 + .62 * patch + (.5 if edge_gap(x, y) < 3 else 0):
            continue
        n += 1
        z = land(x, y) - .08
        grass_clump(grass.at(x, y), x, y, z, r.uniform(.18, .40))
        if r.random() < .16:
            m = r.choice(("flower_nature_pink", "flower_white", "flower_yellow", "flower_white"))
            for _ in range(4):
                meadow_flower(grass.at(x, y), x + r.uniform(-.5, .5), y + r.uniform(-.5, .5), z, r.uniform(.22, .40), m)
    for i in range(420):                                                     # tufts on the lawns inside the loop
        x, y = (r.uniform(53, 79), r.uniform(13, 35)) if i % 2 else (r.uniform(-57, 65), r.choice((r.uniform(35, 37), r.uniform(45.4, 48.4))))
        if i % 2 and (math.hypot(x - 74.5, y - 30.8) < 3.4 or abs(y - 18.4) < 1.4 or math.hypot(x - 70, y - 23) < 3):
            continue
        if i % 4 == 1:                                                       # beside the supermarket
            x, y = 77.2 + (x - 53) / 26 * 2.2, 13 + (y - 13) / 22 * 13
        elif i % 4 == 3:                                                     # and behind it
            y = 28.4 + (y - 13) / 22 * 6.5
        grass_clump(grass.at(x, y), x, y, .17, r.uniform(.12, .22))
    grass.make()
    n = tries = 0
    while n < 230 and tries < 9000:
        tries += 1
        x, y = r.uniform(-98, 90), r.uniform(-12, 119)
        if not open_ground(x, y, 3.8) or math.hypot(x - tx, y - ty) < 12.5 or 58 < y < 76 and r.random() < .6 or x < -77 and y < 40 and edge_gap(x, y) > 4 and r.random() < .75:
            continue
        n += 1
        z, k, b = land(x, y) - .10, r.random(), plants.at(x, y)
        wood = edge_gap(x, y) < 7 or W.trail_gap(x, y) < 9
        if k < .46:
            for j in range(r.randint(1, 2)):
                fern(b, x + j * r.uniform(.7, 1.1), y + j * r.uniform(-.6, .6), z, r.uniform(.75, 1.25) * (1 - .3 * j))
        elif k < .74:
            pink = r.random() < .5
            bush(b, x, y, z, r.uniform(.5, .95), None, 22, 7 if pink else 0)
        elif k < .95:                                                        # a big stone with small ones and a fern at its foot
            s = r.uniform(.40, .90)
            group = [(0, 0, s * .25, s, r.choice(("rock", "rock_dark")), wood)]
            for j in range(r.randint(1, 3)):
                a, q = r.uniform(0, 6.28), s * r.uniform(1.2, 1.7)
                group.append((q * math.cos(a), q * math.sin(a), .12, s * r.uniform(.3, .55), "rock", wood and j == 0))
            for drive in (a + 8.4 for a, q in houses if 60 < y < 74 and abs(x - a - 8.4) < 4):      # none on a drive, where a car stands
                side = 1 if x > drive else -1
                x += side * max(0, max(1.7 + g[3] * 1.3 - side * (x + g[0] - drive) for g in group))
                z = land(x, y) - .10
            for u, v, up, *g in group:
                rock(stones, x + u, y + v, z + up, *g)
            if wood:
                a = r.uniform(0, 6.28)
                fern(b, x + s * 1.3 * math.cos(a), y + s * 1.3 * math.sin(a), z, r.uniform(.5, .8))
        else:
            lift(b)
            for j in range(4):                                               # mushrooms
                u, v, h = x + r.uniform(-.4, .4), y + r.uniform(-.4, .4), r.uniform(.14, .26)
                b.lathe([(.030, 0, "cream"), (.036, h, "cream"), (.12, h - .015, "plastic_red"), (.105, h + .05, "plastic_red"), (0, h + .09, "plastic_red")], 9, Matrix.Translation((u, v, z)), 95)
    plants.make()
    stones.make("NC_Stones", c)


def light_beam(c, at, L=105.0, wide=5.5, n=14):
    """Two cones of light from the lamp, turned by LightBeam.shader round the origin of the object. The shade is how strong it is. Without
    the four flat specks at the ends the camera would lose it when it points away from where it was made."""
    b = G(94)
    for s in (-1, 1):
        ring = lambda q, r: [(s * q, r * math.cos(TAU * i / n), r * math.sin(TAU * i / n)) for i in range(n)]
        rows = [[b.put(V(at) + V(p), (0, p[1], p[2]), sh) for p in ring(L * t, .55 + (wide - .55) * t)] for t, sh in ((.011, 1), (.12, .72), (.35, .36), (.65, .12), (1, 0))]
        for p, q in zip(rows, rows[1:]):
            for i in range(n):
                b.face([p[i], p[(i + 1) % n], q[(i + 1) % n], q[i]], "lighthouse_beam")
        o = [b.put(V(at) + V((0, s * L, h)), (0, 0, 1), 0) for h in (-.01, 0, .01)]
        b.face(o, "lighthouse_beam")
    b.make("NC_FarLightBeam", c, origin=at, recalc=False)


def horizon(c, W):
    """Everything across the water."""
    headland(c, W.head_shore, W.head_height, W.SEA)
    peaks(c)
    isle(c, "West", -245, -330, 120, 46, 40, 21, 190, 5)
    isle(c, "Middle", 20, -440, 215, 58, 52, 22, 300, 6)
    isle(c, "East", 330, -430, 160, 60, 46, 23, 230, 4)
    isle(c, "Cape", 520, -300, 150, 80, 44, 24, 180)
    isle(c, "Rock", -118, -128, 15, 9, 5.5, 25, 9)
    z = isle(c, "Light", 42, -152, 30, 15, 6.5, 26, 16)
    b = G(93)                                                                # lighthouse
    x, y = 36, -150
    g = z(x, y) - .4
    at = Matrix.Translation((x, y, g))
    b.lathe([(3.9, -1, "nature_rock"), (3.7, .8, "nature_rock"), (3.3, 1.05, "nature_rock"), (0, 1.06, "nature_rock")], 18, at)
    tower = [(2.55 - .95 * (k / 10) ** .8, 1 + 15 * k / 10, "nature_wall" if k // 2 % 2 == 0 else "plastic_red") for k in range(11)]
    b.lathe(tower + [(1.7, 16.0, "nature_wall"), (2.35, 16.25, "black_metal"), (2.35, 16.5, "black_metal"), (1.1, 16.52, "black_metal")], 18, at, 40)
    b.lathe([(1.15, 16.5, "lighthouse_glow"), (1.15, 18.4, "lighthouse_glow")], 12, at)
    b.lathe([(1.2, 18.35, "plastic_red"), (1.85, 18.4, "plastic_red"), (1.7, 18.75, "plastic_red"), (.9, 19.7, "plastic_red"), (.22, 20.1, "plastic_red"), (.22, 20.5, "plastic_red"), (0, 20.6, "plastic_red")], 16, at)
    for i in range(8):
        a = i * math.pi / 4
        p = V((x + 1.22 * math.cos(a), y + 1.22 * math.sin(a), g))
        b.rod(p + UP * 16.4, p + UP * 18.4, .07, "black_metal", 5, caps=False)
        p = V((x + 2.2 * math.cos(a), y + 2.2 * math.sin(a), g))
        b.rod(p + UP * 16.5, p + UP * 17.5, .05, "nature_wall", 5, caps=False)
    b.ring((x, y, g + 17.5), UP, 2.2, .06, "nature_wall", 20, 5)
    far_house(b, x + 9, y + 1, z(x + 9, y + 1) - .3, random.Random(4), math.pi)
    b.make("NC_FarLighthouse", c)
    light_beam(c, (x, y, g + 17.45))
