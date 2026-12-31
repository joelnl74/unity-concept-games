"""Townspeople, what they carry and wear, and the gulls. Run it inside Blender, or without a window:

    blender -b --factory-startup --python osb_people.py

Writes People.fbx, Gull.fbx and Textures/osb_people.png. It opens no .blend and touches no other model.

Everything here is painted from one small picture (osb_people.png): a grid of plain colours plus a few cloth patterns. So a
person costs one material per part, and a colour is changed in COLOURS below. Parts pivot at their joints and hang directly
under their root; the prefabs in Prefabs/People join them. A changed shape comes through by itself, a new part has to be
added to the prefab.

Blender space: characters face -Y, X is to their left, Z is up, metres. Unity shows that as facing +Z with -X on their left.
"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from osb_core import MODELS, PALETTE, TEX, collection, empty, export, hexv, mat, noise, save_tex, world  # noqa: E402

V = Vector
PIC, CELL, GRID = 512, 32, 16        # osb_people.png: 16 by 16 cells; the upper half holds colours, the lower half patterns

# ---------------------------------------------------------------- colours, in the order they are painted
COLOURS = {
    # skin: base, shaded (ears, nose, knuckles), lips
    "skin1": "F2BC96", "skin1d": "E3A07C", "lip1": "C46A58", "skin2": "8E5638", "skin2d": "784530", "lip2": "6B3028",
    "skin3": "F0B08C", "skin3d": "E2927A", "lip3": "B8604F", "skin4": "D9966B", "skin4d": "C47E55", "lip4": "94503C",
    "skin5": "F6CBAE", "skin5d": "EBAE96", "lip5": "CC6C6A", "skin6": "EDBB8C", "skin6d": "DCA173", "lip6": "BC6452",
    # face
    "eye": "1B1A20", "eye_white": "FFFFFF", "mouth_in": "6A2430", "tongue": "E0706C", "teeth": "FFF9EE",
    # hair
    "hair_brown": "5A3626", "hair_dark": "2A1D1C", "hair_grey": "B9BCC2", "hair_white": "ECEDEE", "hair_ginger": "B5541F", "hair_black": "20212B",
    # clothes
    "teal": "2FA79B", "teal_d": "23857D", "khaki": "B99B66", "khaki_d": "9C804F", "cap_blue": "2F6FD0", "cap_blue_d": "2458AB",
    "navy": "2C4672", "navy_d": "20345A", "mustard": "F2B233", "mustard_d": "D6931F", "denim": "44689F", "denim_d": "355285", "denim_l": "7E9CC7",
    "tan": "B77B45", "tan_d": "8F5B30", "pink": "EF6F92", "pink_d": "D25478", "cream": "F4EAD6", "cream_d": "DCCFB6", "sand": "D8C49C",
    "bucket": "FFC63B", "bucket_d": "E2A21F", "plaid_red": "C8402F", "beanie": "27406B", "beanie_d": "1B2F52", "rubber": "3E5C44", "rubber_d": "2F4735",
    "sage": "7FA37D", "sage_d": "678A66", "lilac": "B79BD6", "straw": "EBCB82", "straw_d": "CFA95C", "ribbon": "E4503E",
    "coral": "FF7A52", "coral_d": "E05D38", "black": "2B2E38", "black_d": "1E2028", "white": "FBF8F0", "white_d": "DEDAD0", "mint": "8EE0C4",
    "shoe_red": "E5493A", "grey": "9AA0AA", "grey_d": "6E7580", "metal": "C6CBD2", "brown": "6A4630",
    # things
    "case_red": "E5493A", "case_blue": "3C7FD8", "case_pink": "F08BB0", "screen": "243750", "screen_on": "9FE0F5", "lens": "11131A", "lens_ring": "6D7684",
    "crack": "F4FBFF", "dead": "12141A", "flash": "FFF7DC", "dough": "E0A45C", "icing": "FF8FB8", "sprinkle": "FFE05A", "cup": "FBF6EA", "sleeve": "A8713F",
    "lid": "3B3F49", "wafer": "D9A050", "wafer_d": "B97F38", "ice": "FFF3DC", "ice2": "F7A6BE",
    # gull
    "gull_white": "FFFDF7", "gull_shade": "DCE4EC", "gull_grey": "A9B7C6", "gull_grey_d": "8C9BAC", "gull_tip": "2E333D", "beak": "FFB02E", "beak_d": "E88F1A", "beak_red": "E4503E",
    "leg": "FF9F4A",
}
PATTERNS = {"plaid": (0, 0), "knit": (4, 0), "stripes": (8, 0), "weave": (12, 0)}      # four cells wide and high each, column and row of the lower left one
LOOK = {"matte": ("FFFFFF", .82, 0, 0, "people", 1), "gloss": ("FFFFFF", .22, 0, 0, "people", 1), "glow": ("FFFFFF", .5, 0, 1.6, "people", 1)}
for look, entry in LOOK.items():
    PALETTE["people_" + look] = entry


def paint():
    n = PIC
    img = np.ones((n, n, 3))
    for i, h in enumerate(COLOURS.values()):
        x, y = i % GRID * CELL, (i // GRID + 8) * CELL
        img[y:y + CELL, x:x + CELL] = hexv(h)
    size = 4 * CELL
    y, x = np.mgrid[0:size, 0:size] / size

    def put(name, rgb):
        c, r = PATTERNS[name]
        img[r * CELL:r * CELL + size, c * CELL:c * CELL + size] = rgb

    def mix(a, b, k): return a * (1 - k[..., None]) + b * k[..., None]
    band = lambda t, n, w, o=0: ((t * n + o) % 1 < w).astype(float)
    red, dark, pale = hexv("C8402F"), hexv("2B2530"), hexv("F2D9B0")
    c = np.ones((size, size, 3)) * red
    c = mix(c, dark, .55 * band(x, 4, .38))
    c = mix(c, dark, .55 * band(y, 4, .38))
    c = mix(c, pale, .75 * band(x, 4, .06, .30))
    put("plaid", mix(c, pale, .75 * band(y, 4, .06, .30)))
    rib = .5 + .5 * np.cos(x * 2 * math.pi * 16)
    put("knit", hexv("F2B233") * (.84 + .16 * rib)[..., None] * (.96 + .04 * band(y, 14, .5))[..., None])
    put("stripes", mix(np.ones((size, size, 3)) * hexv("FBF8F0"), hexv("2C4672"), band(y, 6, .42)))
    put("weave", hexv("EBCB82") * (.86 + .14 * np.abs(band(x, 16, .5) - band(y, 16, .5)))[..., None])
    save_tex("people", img)


def cell(name):
    i = list(COLOURS).index(name)
    return ((i % GRID + .5) / GRID, (i // GRID + 8.5) / GRID)


def tile(name, u, v):
    c, r = PATTERNS[name]
    return ((c + .04 + 3.92 * min(max(u, 0), 1)) / GRID, (r + .04 + 3.92 * min(max(v, 0), 1)) / GRID)


# ---------------------------------------------------------------- building
def curve(pts, steps):
    """Catmull-Rom through tuples of numbers: a few control rows become a smooth outline."""
    out, n = [], len(pts)
    for i in range(n - 1):
        p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, n - 1)]
        for s in range(steps):
            t = s / steps
            out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3) for a, b, c, d in zip(p0, p1, p2, p3)))
    return out + [tuple(pts[-1])]


class P:
    """Collects closed shapes, each with a colour from the picture, then makes one object of them."""

    def __init__(self):
        self.v, self.f, self.uv, self.m, self.s = [], [], [], [], []
        self.flat = []                                           # (first face, end, normal) of open sheets, which make() would turn either way

    def add(self, vs, fs, col, smooth=True, look="matte", uvs=None):
        """col is a colour or a pattern; for a pattern uvs gives (u, v) from 0 to 1 per corner of each face."""
        o = len(self.v)
        self.v += [V(p) for p in vs]
        for k, f in enumerate(fs):
            self.f.append([o + i for i in f])
            self.uv.append([tile(col, *q) for q in uvs[k]] if col in PATTERNS else [cell(col)] * len(f))
            self.m.append(look)
            self.s.append(smooth)

    def loft(self, rings, col, look="matte", smooth=True):
        """Skin over rings of the same number of points, closed at both ends."""
        n, r = len(rings[0]), len(rings)
        vs = [p for ring in rings for p in ring]
        fs, uvs = [], []
        for i in range(r - 1):
            for j in range(n):
                k = (j + 1) % n
                fs.append([i * n + j, i * n + k, (i + 1) * n + k, (i + 1) * n + j])
                uvs.append([(j / n, i / (r - 1)), ((j + 1) / n, i / (r - 1)), ((j + 1) / n, (i + 1) / (r - 1)), (j / n, (i + 1) / (r - 1))])
        for base, order in ((0, -1), ((r - 1) * n, 1)):
            fs.append([base + j for j in range(n)][::order])
            uvs.append([(.5, 0 if base == 0 else 1)] * n)
        self.add(vs, fs, col, smooth, look, uvs)

    def body(self, rows, col, n=22, steps=3, look="matte", power=2.0, wave=None):
        """An upright shape from rows (z, half width, half depth[, y of the middle[, x of the middle]]). power above 2 makes it squarer."""
        rows = [tuple(r) + (0,) * (5 - len(r)) for r in rows]
        rings = []
        for z, rx, ry, cy, cx in curve(rows, steps) if steps > 1 else rows:
            ring = []
            for j in range(n):
                t = 2 * math.pi * j / n
                c, s = math.cos(t), math.sin(t)
                k = (abs(c) ** power + abs(s) ** power) ** (-1 / power)
                w = wave(t, z) if wave else 1
                ring.append((cx + max(rx, .001) * c * k * w, cy + max(ry, .001) * s * k * w, z))
            rings.append(ring)
        self.loft(rings, col, look)

    def tube(self, pts, radii, col, n=10, steps=2, look="matte", flat=1.0, up=None):
        """A bent rod through pts, one radius each. flat squashes it towards "up" (which way its flat side faces)."""
        rows = curve([tuple(p) + (r,) for p, r in zip(pts, radii)], steps) if steps > 1 else [tuple(p) + (r,) for p, r in zip(pts, radii)]
        at = [V(r[:3]) for r in rows]
        a, rings = None, []
        for i, p in enumerate(at):
            d = (at[min(i + 1, len(at) - 1)] - at[max(i - 1, 0)]).normalized()
            if up is not None:
                a = V(up) - d * V(up).dot(d)
            elif a is None:
                a = d.orthogonal()
            else:
                a = a - d * a.dot(d)
            a = a.normalized()
            b = d.cross(a)
            r = max(rows[i][3], .0008)
            rings.append([p + a * math.cos(2 * math.pi * j / n) * r * flat + b * math.sin(2 * math.pi * j / n) * r for j in range(n)])
        self.loft(rings, col, look)

    def ball(self, c, rad, col, seg=12, rings=8, look="matte", rot=None):
        rad = rad if hasattr(rad, "__len__") else (rad,) * 3
        vs, fs = [V((0, 0, -rad[2]))], []
        for i in range(1, rings):
            p = -math.pi / 2 + math.pi * i / rings
            vs += [V((rad[0] * math.cos(p) * math.cos(t), rad[1] * math.cos(p) * math.sin(t), rad[2] * math.sin(p))) for t in (2 * math.pi * j / seg for j in range(seg))]
        vs.append(V((0, 0, rad[2])))
        fs += [[0, 1 + (j + 1) % seg, 1 + j] for j in range(seg)]
        for i in range(rings - 2):
            fs += [[1 + i * seg + j, 1 + i * seg + (j + 1) % seg, 1 + (i + 1) * seg + (j + 1) % seg, 1 + (i + 1) * seg + j] for j in range(seg)]
        t = 1 + (rings - 2) * seg
        fs += [[t + j, t + (j + 1) % seg, len(vs) - 1] for j in range(seg)]
        self.add([V(c) + (rot @ v if rot else v) for v in vs], fs, col, True, look)

    def box(self, c, size, col, bev=.01, look="matte", rot=None):
        """A box with rounded edges."""
        h = [s / 2 for s in size]
        bev = min(bev, min(h) * .95)
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        for v in bm.verts:
            v.co = V([v.co[i] * size[i] for i in range(3)])
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bev, segments=2, profile=.6, affect='EDGES')
        bm.verts.index_update()
        self.add([V(c) + (rot @ v.co if rot else v.co) for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces], col, False, look)
        bm.free()

    def ring(self, c, axis, R, r, col, n=22, k=8, look="matte", squash=1.0, stretch=None):
        """A torus round the axis. stretch scales it in world directions, for an oval hem."""
        axis = V(axis).normalized()
        a = axis.orthogonal().normalized()
        b = axis.cross(a)
        s = V(stretch) if stretch else V((1, 1, 1))
        vs, fs = [], []
        for i in range(n):
            d = a * math.cos(2 * math.pi * i / n) + b * math.sin(2 * math.pi * i / n)
            for j in range(k):
                u = 2 * math.pi * j / k
                p = d * (R + r * math.cos(u)) + axis * r * squash * math.sin(u)
                vs.append(V(c) + V((p.x * s.x, p.y * s.y, p.z * s.z)))
                fs.append([i * k + j, (i + 1) % n * k + j, (i + 1) % n * k + (j + 1) % k, i * k + (j + 1) % k])
        self.add(vs, fs, col, True, look)

    def make(self, name, coll, parent, origin=(0, 0, 0)):
        o = V(origin)
        me = bpy.data.meshes.new(name)
        me.from_pydata([p - o for p in self.v], [], self.f)
        looks = sorted(set(self.m), key=list(LOOK).index)
        for look in looks:
            me.materials.append(mat("people_" + look))
        me.polygons.foreach_set("material_index", [looks.index(m) for m in self.m])
        me.polygons.foreach_set("use_smooth", self.s)
        me.uv_layers.new(name="UVMap").data.foreach_set("uv", np.array([q for f in self.uv for q in f], np.float32).ravel())
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.faces.ensure_lookup_table()
        for first, end, n in self.flat:
            for f in bm.faces[first:end]:
                if f.normal.dot(n) < 0:
                    f.normal_flip()
        bm.to_mesh(me)
        bm.free()
        me.update()
        ob = bpy.data.objects.new(name, me)
        coll.objects.link(ob)
        ob.parent = parent
        ob.location = o - world(parent)
        return ob


# ---------------------------------------------------------------- people
class Look:
    """One person: size, build and colours. Every length below is for a height of 1.66 m and is scaled by tall."""

    def __init__(self, tall=1.0, wide=1.0, belly=0.0, head=1.0, jaw=1.0, skin="1"):
        self.k, self.w, self.belly, self.h, self.jaw = tall, wide, belly, head, jaw
        self.skin, self.skin_d, self.lip = "skin" + skin, "skin" + skin + "d", "lip" + skin

    def p(self, x, y, z): return V((x * self.k * (self.w * .7 + .3), y * self.k, z * self.k))


HIP, KNEE, ANKLE = .74, .42, .10
SHOULDER, SHOULDER_X, ELBOW, WRIST = 1.205, .176, .975, .760
NECK = 1.30


def head_rows(L):
    """Outline of the head as (z, half width, half depth, y): a soft egg, wide at the cheeks."""
    h = L.h
    z = lambda t: NECK + .035 + t * .335 * h
    return [(z(0), .040 * h, .045 * h, -.012), (z(.05), .088 * h * L.jaw, .086 * h, -.018), (z(.20), .128 * h * L.jaw, .124 * h, -.014), (z(.42), .150 * h, .146 * h, -.004),
            (z(.64), .152 * h, .152 * h, .004), (z(.84), .118 * h, .124 * h, .010), (z(.96), .062 * h, .068 * h, .012), (z(1), .012, .012, .012)]


def on_head(L, turn, height, out=0.0):
    """A spot on the face. turn: degrees from the nose towards their left; height: 0 at the chin, 1 at the crown. Returns the spot and what faces out."""
    rows = curve(head_rows(L), 8)
    z = NECK + .035 + height * .335 * L.h
    for a, b in zip(rows, rows[1:]):
        if a[0] <= z <= b[0]:
            t = (z - a[0]) / (b[0] - a[0])
            r = [x + (y - x) * t for x, y in zip(a, b)]
            slope = (b[1] - a[1]) / (b[0] - a[0])
            break
    c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    n = V((s, -c, -slope)).normalized()
    return L.k * (V((r[1] * s, r[3] - r[2] * c, z)) + n * out), n


def facing(n, roll=0.0):
    """Turns a flat shape in the XZ plane (thin in Y) so that it lies on a surface facing n."""
    y = -n
    x = V((0, 0, 1)).cross(-y).normalized() if abs(n.z) < .99 else V((1, 0, 0))
    z = x.cross(y)
    return Matrix((x, y, z)).transposed() @ Matrix.Rotation(roll, 3, 'Y')


def head(L, c, root, hair, glasses=None, beard=None):
    """The head without a face: the four faces are separate, so an expression is a matter of showing another one."""
    b, k = P(), L.k
    b.tube([(0, .004, 1.235 * k), (0, 0, (NECK + .09) * k)], [.060 * k, .056 * k], L.skin, 14, 1)
    b.body([tuple(x * k for x in r) for r in head_rows(L)], L.skin, 22, 3)
    p, n = on_head(L, 0, .37, .004)
    b.ball(p, (.024 * k, .026 * k, .021 * k), L.skin_d, 12, 8)
    for s in (-1, 1):
        p, n = on_head(L, 92 * s, .42, .004)
        r = facing(n)
        b.ball(p, (.030 * k, .016 * k, .040 * k), L.skin, 12, 8, rot=r)
        b.ball(p + n * .009 * k, (.017 * k, .010 * k, .024 * k), L.skin_d, 10, 6, rot=r)
    hair(L, b)
    if beard:
        beard(L, b)
    if glasses:
        for s in (-1, 1):
            p, n = on_head(L, 25 * s, .49, .022)
            r = facing(n)
            b.ring(p, n, .041 * k, .0065 * k, glasses, 18, 6)
            q, m = on_head(L, 80 * s, .50, .010)
            e = p + r @ V((.040 * k * s, 0, .010 * k))
            b.tube([e, (e + q) / 2 + V((s * .012 * k, -.004, .003)), q], [.0055 * k] * 3, glasses, 6, 2)
        p, n = on_head(L, 0, .50, .020)
        b.tube([on_head(L, 9, .50, .024)[0], p + V((0, -.004, .006)), on_head(L, -9, .50, .024)[0]], [.0055 * k] * 3, glasses, 6, 2)
    b.make("Head", c, root, (0, 0, NECK * k))


def faces(L, c, root, brow, brow_w=1.0, lashes=False):
    """Calm, Oh, Cross and Happy. Simple and large, so they read across the street."""
    k = L.k

    def eye(b, s, size=1.0, high=.485):
        p, n = on_head(L, 25 * s, high, .001)
        r = facing(n)
        b.ball(p, (.0185 * size * k, .009 * k, .0265 * size * k), "eye", 14, 8, rot=r)
        b.ball(p + r @ V((.006 * k, -.0075 * k, .010 * size * k)), (.0062 * k, .003 * k, .0072 * k), "eye_white", 8, 6, rot=r)
        if lashes:
            for i in (0, 1):
                q = p + r @ V((s * (.014 + .005 * i) * k, -.003 * k, (.020 - .010 * i) * k))
                b.tube([q, q + r @ V((s * .014 * k, -.004 * k, .008 * k))], [.0040 * k, .0012 * k], "eye", 6, 1)

    def arc(b, s, high):
        """A closed, smiling eye."""
        pts = [on_head(L, 25 * s + a * 9, high + .040 * (1 - a * a), .003)[0] for a in (-1, -.5, 0, .5, 1)]
        b.tube(pts, [.003 * k, .0058 * k, .0066 * k, .0058 * k, .003 * k], "eye", 8, 2)

    def brows(b, high, inner, outer):
        for s in (-1, 1):
            pts = [on_head(L, s * a, high + h, .006)[0] for a, h in ((13, inner), (24, (inner + outer) / 2 + .018), (37, outer))]
            b.tube(pts, [.0070 * k * brow_w, .0085 * k * brow_w, .0045 * k], brow, 8, 2, flat=.7)

    def line(b, pts, col, r=.0058):
        b.tube([on_head(L, t, h, .002)[0] for t, h in pts], [r * .5 * k] + [r * k] * (len(pts) - 2) + [r * .5 * k], col, 8, 2)

    def hole(b, high, w, h, col="mouth_in", out=.0):
        p, n = on_head(L, 0, high, out)
        b.ball(p, (w * k, .010 * k, h * k), col, 16, 8, rot=facing(n))

    b = P()
    for s in (-1, 1):
        eye(b, s)
    brows(b, .635, 0, -.004)
    line(b, [(-17, .235), (-9, .212), (0, .205), (9, .212), (17, .235)], L.lip)
    b.make("FaceCalm", c, root, (0, 0, NECK * k))
    b = P()
    for s in (-1, 1):
        eye(b, s, 1.22, .495)
    brows(b, .700, .010, -.012)
    hole(b, .185, .029, .038)
    hole(b, .150, .017, .016, "tongue", .004)
    b.make("FaceOh", c, root, (0, 0, NECK * k))
    b = P()
    for s in (-1, 1):
        eye(b, s, .92, .47)
    brows(b, .615, -.055, .042)
    line(b, [(-18, .165), (-9, .202), (0, .213), (9, .202), (18, .165)], L.lip, .0068)
    b.make("FaceCross", c, root, (0, 0, NECK * k))
    b = P()
    for s in (-1, 1):
        arc(b, s, .455)
    brows(b, .690, .004, .0)
    hole(b, .205, .043, .026)
    hole(b, .235, .034, .010, "teeth", .003)
    b.make("FaceHappy", c, root, (0, 0, NECK * k))


def hand(L, b, s, base):
    """Palm, four fingers and a thumb, a little curled. base is the wrist."""
    k = L.k * 1.04
    b.ball(base + V((0, -.006, -.040)) * k, (.026 * k, .042 * k, .046 * k), L.skin, 14, 9)
    for i in range(4):
        y = (-.032 + i * .0205) * k
        a = base + V((0, y - .004 * k, -.070 * k))
        ln = (.036, .044, .043, .034)[i] * k
        b.tube([a, a + V((-s * .004 * k, 0, -ln * .6)), a + V((-s * .016 * k, 0, -ln * 1.12))], [.0122 * k, .0118 * k, .0082 * k], L.skin, 7, 1)
        b.ball(a + V((-s * .016 * k, 0, -ln * 1.12)), .0088 * k, L.skin, 7, 4)
    a = base + V((-s * .006, -.036, -.026)) * k
    b.tube([a, a + V((-s * .010, -.024, -.024)) * k, a + V((-s * .014, -.028, -.048)) * k], [.0150 * k, .0128 * k, .0092 * k], L.skin, 7, 1)
    b.ball(a + V((-s * .014, -.028, -.048)) * k, .0098 * k, L.skin, 7, 4)


def arms(L, c, root, sleeve, long_sleeve, cuff, pattern=None, puff=1.0, rolled=False):
    """Upper arm and forearm with the hand. A short sleeve ends above the elbow."""
    k = L.k
    for s, g in ((1, "L"), (-1, "R")):
        sh, el, wr = L.p(s * SHOULDER_X, 0, SHOULDER), L.p(s * .214, .004, ELBOW), L.p(s * .228, -.012, WRIST)
        fat = .3 + .7 * L.w
        b, col = P(), pattern or sleeve
        r = lambda x: x * k * fat
        top = lambda q: [sh + (sh - el).normalized() * r(q * a) for a in (1, .86, .5, 0)]          # a round shoulder that runs into the sleeve
        if long_sleeve:
            q = .062 * puff
            b.tube(top(q) + [sh.lerp(el, .4), sh.lerp(el, .75), el, el + (el - sh) * .14, el + (el - sh) * .22], [r(.004), r(q * .52), r(q * .87), r(q), r(q * .97), r(.057 * puff), r(.055 * puff), r(.046 * puff), r(.004)], col, 14, 2)
        else:
            end = sh.lerp(el, .60)
            q = .062
            b.tube(top(q) + [sh.lerp(el, .3), end], [r(.004), r(q * .52), r(q * .87), r(q), r(.065), r(.069)], col, 14, 2)
            b.ring(end, el - sh, r(.066), .0065 * k, cuff, 18, 6)
            b.tube([sh.lerp(el, .45), sh.lerp(el, .8), el, el + (el - sh) * .10], [r(.046), r(.046), r(.043), r(.022)], L.skin, 12, 2)
        b.make("Arm" + g, c, root, sh)
        b = P()
        if long_sleeve and not rolled:
            end = el.lerp(wr, .90)
            b.tube([el + (el - wr) * .10, el.lerp(wr, .06), el.lerp(wr, .5), end], [r(.030), r(.054 * puff), r(.053 * puff), r(.045 * puff)], col, 14, 2)
            b.ring(end, wr - el, r(.040 * puff), .010 * k, cuff, 16, 6)
        elif long_sleeve:
            end = el.lerp(wr, .24)
            b.tube([el + (el - wr) * .10, el.lerp(wr, .04), end], [r(.030), r(.055), r(.058)], col, 14, 2)
            b.ring(end, wr - el, r(.052), .013 * k, cuff, 16, 6)
        b.tube([el + (el - wr) * .10, el, el.lerp(wr, .3), wr, wr + (wr - el) * .10], [r(.022), r(.042), r(.044), .029 * k, .026 * k], L.skin, 12, 2)
        hand(L, b, s, wr)
        b.make("Forearm" + g, c, root, el)


def shoe(L, b, s, x, upper, sole, high=0.0):
    k = L.k
    f = lambda y, z, w, h: [(x + (w * math.copysign(abs(math.cos(t)) ** .8, math.cos(t)) + s * .006) * k, y * k, max(.0, z + h * math.copysign(abs(math.sin(t)) ** .8, math.sin(t))) * k) for t in (2 * math.pi * j / 14 for j in range(14))]
    rows = curve([(.066, .050, .020, .034), (.060, .056, .036, .046), (.020, .058, .043, .054), (-.050, .050, .047, .048), (-.110, .042, .052, .040), (-.152, .036, .046, .032), (-.172, .032, .022, .016)], 2)
    b.loft([f(y, z, w, h) for y, z, w, h in rows], upper)
    b.loft([f(y, .013, w, .0135) for y, w in ((.078, .020), (.072, .040), (.030, .050), (-.050, .054), (-.115, .059), (-.160, .052), (-.182, .026))], sole)
    b.tube([(x, .018 * k, .070 * k), (x, .016 * k, (.120 + high) * k)], [.050 * k, (.046 + high * .12) * k], upper, 14, 1)
    b.ring((x, .016 * k, (.118 + high) * k), (0, 0, 1), (.045 + high * .12) * k, .008 * k, sole if high else upper, 16, 6)


def legs(L, c, root, cloth, hem, shoes, sole, short=False, cuff=None, slim=1.0, sock=None, boot=0.0):
    """Thigh and shin. Shorts stop above the knee."""
    k = L.k
    for s, g in ((1, "L"), (-1, "R")):
        hip, kn, an = L.p(s * .080, 0, HIP), L.p(s * .088, .002, KNEE), L.p(s * .090, .008, ANKLE)
        r = lambda x: x * k * (.35 + .65 * L.w) * slim
        b = P()
        if short:
            end = hip.lerp(kn, .82)
            b.tube([hip + V((0, 0, .05 * k)), hip + V((0, 0, .02 * k)), hip.lerp(kn, .2), hip.lerp(kn, .5), end], [r(.05), r(.084), r(.093), r(.094), r(.096)], cloth, 16, 2)
            b.ring(end, kn - hip, r(.091), .008 * k, hem, 18, 6)
            b.tube([hip.lerp(kn, .5), kn, kn + (kn - hip) * .10], [r(.056), r(.052), r(.026)], L.skin, 12, 2)
        else:
            b.tube([hip + V((0, 0, .05 * k)), hip + V((0, 0, .02 * k)), hip.lerp(kn, .2), hip.lerp(kn, .6), kn, kn + (kn - hip) * .13, kn + (kn - hip) * .19], [r(.05), r(.084), r(.091), r(.081), r(.069), r(.056), r(.004)], cloth, 16, 2)
        b.make("Leg" + g, c, root, hip)
        b = P()
        if short:
            b.tube([kn + (kn - an) * .10, kn, kn.lerp(an, .35), an], [r(.026), r(.050), r(.054), .036 * k], L.skin, 12, 2)
            if sock:
                b.tube([kn.lerp(an, .52), an], [r(.053), .043 * k], sock, 14, 1)
                b.ring(kn.lerp(an, .52), an - kn, r(.050), .007 * k, sock, 16, 6)
        else:
            end = kn.lerp(an, .90 if not boot else .75)
            b.tube([kn + (kn - an) * .10, kn, kn.lerp(an, .4), end], [r(.034), r(.069), r(.066), r(.063 if slim > .9 else .050)], cloth, 16, 2)
            b.ring(end, an - kn, r(.058 if slim > .9 else .046), (.017 if cuff else .007) * k, cuff or hem, 18, 6, squash=1.5 if cuff else 1)
            b.tube([kn.lerp(an, .7), an], [.036 * k, .034 * k], sock or L.skin, 12, 1)
        shoe(L, b, s, an.x, shoes, sole, boot)
        b.make("Shin" + g, c, root, kn)


def torso_rows(L, grow=1.0, low=.70):
    """The trunk from the hips to the neck. belly pushes the middle forward."""
    w, k, g = .3 + .7 * L.w, L.k, L.belly
    return [tuple(x * k for x in r) for r in (
        (low, .148 * w * grow, .108 * w * grow, -.004), (.79, .164 * w * grow, (.118 + g * .5) * w * grow, -.004 - g * .4), (.92, (.152 + g * .7) * w * grow, (.112 + g) * w * grow, -.004 - g * .8),
        (1.06, (.170 + g * .2) * w * grow, (.118 + g * .4) * w * grow, -g * .4), (1.16, .186 * w * grow, .108 * w * grow, .004), (1.215, .178 * w * grow, .092 * w * grow, .006), (1.252, .128 * w * grow, .076 * w * grow, .006), (1.282, .072 * w, .062 * w, .006), (1.296, .056, .054, .004))]


def trunk(L, b, top, pants, hem, belt=None, grow=1.0, low=.755):
    k, w = L.k, .3 + .7 * L.w
    b.body([(.672 * k, .070 * w * k, .064 * w * k), (.70 * k, .138 * w * k, .104 * w * k), (.76 * k, .158 * w * k, .117 * w * k), (.83 * k, .150 * w * k, .110 * w * k)], pants, 22, 3)
    b.body(torso_rows(L, grow, low), top, 26, 4, power=2.25)
    r = torso_rows(L, grow, low)[0]
    b.ring((0, r[3], r[0]), (0, 0, 1), r[1] * .985, .010 * k, belt or hem, 28, 8, stretch=(1, r[2] / r[1], 1))


def collar(L, b, col, r=.066, thick=.016, z=1.278, squash=1.3):
    b.ring((0, .004 * L.k, z * L.k), (0, -.10, 1), r * L.k, thick * L.k, col, 20, 8, squash=squash)


def front(L, x, z, out=.004, grow=1.0, low=.755, back=False):
    """A spot on the chest (or the back) and what faces out there."""
    rows = curve(torso_rows(L, grow, low), 8)
    z *= L.k
    for a, b in zip(rows, rows[1:]):
        if a[0] <= z <= b[0]:
            t = (z - a[0]) / (b[0] - a[0])
            rx, ry, cy = (a[i] + (b[i] - a[i]) * t for i in (1, 2, 3))
            break
    u = min(.96, abs(x * L.k) / rx)
    y = ry * (1 - u ** 2.25) ** (1 / 2.25)
    n = V((x * L.k / rx ** 2, (1 if back else -1) * y / ry ** 2, 0)).normalized()
    return V((x * L.k, cy + (y if back else -y), z)) + n * out * L.k, n


# ---- hair: few large locks, like the leaves of the orangutan's fur
def cap_of_hair(L, b, col, low=.55, back=.30, grow=1.06):
    """The mass of the hair: a shell over the skull that comes further down at the back."""
    k, h = L.k, L.h
    z0 = NECK + .035
    rows = [(z0 + t * .335 * h, rx * h * grow, ry * h * grow, y) for t, rx, ry, y in ((back, .118, .096, .046), (.42, .146, .118, .036), (low + .06, .153, .136, .022), (.78, .134, .132, .014), (.95, .080, .084, .014), (1.03, .020, .022, .014))]
    b.body([tuple(x * k for x in r) for r in rows], col, 20, 3)


def lock(L, b, col, spots, wide, thick=.45):
    """One lock along spots (turn, height, stand-off) on the head."""
    pts = [on_head(L, t, h, o)[0] if h <= 1 else L.k * V((0, .012 - (h - 1) * math.cos(math.radians(t)), NECK + .035 + .335 * L.h + o)) for t, h, o in spots]
    mid, n = on_head(L, spots[1][0], min(spots[1][1], .97))
    b.tube(pts, [wide * .55 * L.k, wide * L.k, wide * .85 * L.k, wide * .18 * L.k][:len(pts)] if len(pts) == 4 else [wide * .6 * L.k, wide * L.k, wide * .2 * L.k], col, 8, 2, flat=thick, up=n)


def hair_short(L, b):
    cap_of_hair(L, b, "hair_brown", .60, .34)
    for t in range(-60, 61, 24):
        lock(L, b, "hair_brown", [(t * .5, .97, .012), (t * .8, .86, .022), (t + 14, .70, .020)], .040)
    for t in (-150, -115, -80, 80, 115, 150, 180):
        lock(L, b, "hair_brown", [(t, .78, .010), (t, .56, .016), (t, .36, .012)], .044)


def hair_puff(L, b):
    """A round cloud of curls."""
    k = L.k
    top = V((0, .050, NECK + .30 * L.h)) * k
    b.ball(top + V((0, .012, .030)) * k, (.172 * k, .150 * k, .150 * k), "hair_dark", 18, 12)
    for el, n, r in ((-.50, 9, .056), (-.05, 11, .058), (.45, 10, .056), (.95, 6, .054)):
        for i in range(n):
            t = 2 * math.pi * (i + .5 * (el > 0)) / n
            d = V((math.cos(el) * math.cos(t), math.cos(el) * math.sin(t), math.sin(el)))
            if d.y < -.35 and el < .3:
                continue
            b.ball(top + V((d.x * .150, .012 + d.y * .130, .030 + d.z * .128)) * k, r * k, "hair_dark", 8, 6)


def hair_ring(L, b):
    """Bald on top, white all round."""
    for t in range(75, 286, 21):
        lock(L, b, "hair_white", [(t, .66, .004), (t, .50, .018), (t + 5, .28, .014)], .038)
    for t in (-10, 12):
        lock(L, b, "hair_white", [(t, .965, .0), (t, .93, .014), (t + 20, .85, .016)], .016)


def moustache(L, b):
    for s in (-1, 1):
        pts = [on_head(L, s * t, h, o)[0] for t, h, o in ((1, .285, .012), (13, .262, .016), (27, .215, .012))]
        b.tube(pts, [.017 * L.k, .019 * L.k, .005 * L.k], "hair_white", 10, 3, flat=.7)


def hair_docker(L, b):
    cap_of_hair(L, b, "hair_ginger", .58, .32, 1.03)
    for t in (-150, -118, -86, 86, 118, 150, 180):
        lock(L, b, "hair_ginger", [(t, .72, .006), (t, .52, .014), (t, .32, .010)], .042)
    for t in (-36, -12, 12, 36):
        lock(L, b, "hair_ginger", [(t * .4, .98, .006), (t * .8, .88, .016), (t + 10, .74, .012)], .036)


def beard(L, b):
    """A full beard in three rows of locks."""
    k = L.k
    b.ball(on_head(L, 0, .06, -.030)[0] + V((0, .0, .004)) * k, (.098 * k, .082 * k, .064 * k), "hair_ginger", 16, 10)
    for turns, h0, h1, w in ((range(-84, 85, 21), .30, .03, .036), (range(-63, 64, 21), .17, -.05, .036)):
        for t in turns:
            p, n = on_head(L, t, h0, .004)
            q, m = on_head(L, t * .92, max(h1, .02), .020)
            q = q + V((0, -.004, min(0, h1) * .30)) * k
            b.tube([p, (p + q) / 2 + n * .012 * k, q + V((0, 0, -.022)) * k], [.022 * k, w * k, .006 * k], "hair_ginger", 8, 2, flat=.5, up=n)
    for s in (-1, 1):
        pts = [on_head(L, s * t, h, o)[0] for t, h, o in ((1, .295, .010), (14, .275, .015), (30, .215, .012))]
        b.tube(pts, [.015 * k, .017 * k, .005 * k], "hair_ginger", 10, 3, flat=.7)


def hair_bob(L, b):
    cap_of_hair(L, b, "hair_grey", .56, .20, 1.09)
    for t in (-172, -145, -118, -92, 92, 118, 145, 172):
        lock(L, b, "hair_grey", [(t, .82, .014), (t, .52, .030), (t * .97, .16, .020), (t * .93, .05, .004)], .046)
    for t, e in ((-6, -62), (-2, -36), (4, 34), (10, 60)):
        lock(L, b, "hair_grey", [(t, .97, .006), ((t + e) / 2, .86, .018), (e, .66, .020)], .040)


def hair_tail(L, b):
    k = L.k
    cap_of_hair(L, b, "hair_black", .62, .30, 1.045)
    for t in range(-75, 76, 25):
        lock(L, b, "hair_black", [(t * .9, .72, .006), (t * .8, .88, .014), (t * .5, 1.0, .010)], .040, .35)
    for s in (-1, 1):                                            # a strand down each side
        lock(L, b, "hair_black", [(s * 58, .76, .010), (s * 72, .52, .016), (s * 74, .24, .008)], .017)
    a = V((0, .150, NECK + .265)) * k
    b.ring(a, (0, .8, .35), .024 * k, .012 * k, "coral", 14, 6)
    for dx, ln in ((-.026, .22), (0, .27), (.026, .21)):
        b.tube([a, a + V((dx * .6, .062, .010)) * k, a + V((dx * 1.3, .085, -.10)) * k, a + V((dx, .050, -ln)) * k], [.024 * k, .040 * k, .038 * k, .006 * k], "hair_black", 12, 4)


# ---- hats, each with its origin where it sits on the head
SIT = .755      # how far up the head a hat sits


def hat_origin(L): return V((0, .010, NECK + .035 + SIT * .335 * L.h)) * L.k


def shell(L, b, col, z0, high, grow, n=24, front_dip=0.0):
    """Crown of a hat round the skull and the hair under it."""
    k, h, o = L.k, L.h, NECK + .035
    rows = [(o + (z0 + (1 + high - z0) * t) * .335 * h, .156 * h * grow * r, .158 * h * grow * r, .010) for t, r in ((0, 1.0), (.25, 1.01), (.55, .93), (.80, .70), (.95, .36), (1, .04))]
    b.body([tuple(x * k for x in r) for r in rows], col, n, 4)
    return rows[0]


def cap(L, c, root, col, dark, button=True, crown=True, name="Hat"):
    b, k = P(), L.k
    z, rx, ry, cy = shell(L, b, col, SIT, .20, 1.11) if crown else (NECK + .035 + .72 * .335 * L.h, .168 * L.h, .170 * L.h, .010)
    if not crown:                                                # a visor: only the band
        b.body([((z - .004) * k, rx * k, ry * k, cy * k), ((z + .022) * k, (rx + .003) * k, (ry + .003) * k, cy * k), ((z + .050) * k, (rx - .006) * k, (ry - .006) * k, cy * k)], col, 26, 3)
    b.ring((0, cy * k, (z + .004) * k), (0, 0, 1), rx * k, .0075 * k, dark, 26, 6, stretch=(1, ry / rx, 1))
    rows = []
    for t in (0, .2, .4, .6, .8, 1):                             # the peak: a tongue that droops to the sides
        w, y = rx * .93 * math.sqrt(max(.0, 1 - (t * .97) ** 2.6)), cy - ry * .55 - t * .165
        rows.append([(math.sin(a) * w * k, (y - .10 * math.cos(a) * (1 - t)) * k, (z + .016 - .026 * math.sin(a) ** 2 - .012 * t + e) * k) for a, e in
                     [(-math.pi / 2 + math.pi * j / 10, .006) for j in range(11)] + [(math.pi / 2 - math.pi * j / 10, -.006) for j in range(11)]])
    b.loft(rows, dark)
    if button and crown:
        b.ball((0, .010 * k, (NECK + .035 + 1.195 * .335 * L.h) * k), (.014 * k, .014 * k, .010 * k), dark, 10, 6)
    b.make(name, c, root, hat_origin(L))


def bucket_hat(L, c, root):
    b, k = P(), L.k
    o, h = NECK + .035, L.h
    z = o + SIT * .335 * h
    b.body([(z * k, .166 * k, .168 * k, .010 * k), ((z + .06) * k, .158 * k, .160 * k, .010 * k), ((z + .120) * k, .140 * k, .142 * k, .010 * k), ((z + .148) * k, .118 * k, .120 * k, .010 * k), ((z + .156) * k, .060 * k, .060 * k, .010 * k), ((z + .157) * k, .004, .004, .010 * k)], "bucket", 26, 3)
    b.ring((0, .010 * k, (z + .012) * k), (0, 0, 1), .166 * k, .009 * k, "bucket_d", 28, 6)
    brim(b, k, z, .166, .240, .030, "bucket", "bucket_d")
    b.make("Hat", c, root, hat_origin(L))


def brim(b, k, z, r0, r1, drop, col, edge, n=30, wobble=.0, cy=.010):
    ring = lambda r, dz: [(r * k * math.cos(t), (cy + r * math.sin(t)) * k, (z + dz + wobble * math.sin(3 * t)) * k) for t in (2 * math.pi * j / n for j in range(n))]
    b.loft([ring(r0 * .97, .012), ring((r0 + r1) / 2, .006 - drop * .45), ring(r1, .004 - drop), ring(r1, -.006 - drop), ring((r0 + r1) / 2, -.006 - drop * .45), ring(r0 * .97, .0)], col)
    b.ring((0, cy * k, (z - drop - .001) * k), (0, 0, 1), r1 * k, .006 * k, edge, n, 6)


def beanie(L, c, root):
    b, k = P(), L.k
    shell(L, b, "beanie", .70, .22, 1.10)
    z = NECK + .035 + .70 * .335 * L.h
    b.body([((z - .012) * k, .172 * L.h * k, .174 * L.h * k, .010 * k), ((z + .000) * k, .184 * L.h * k, .186 * L.h * k, .010 * k), ((z + .040) * k, .184 * L.h * k, .186 * L.h * k, .010 * k), ((z + .056) * k, .168 * L.h * k, .170 * L.h * k, .010 * k)], "beanie_d", 40, 3,
           wave=lambda t, z: 1 + .018 * math.cos(20 * t))
    b.make("Hat", c, root, hat_origin(L))


def sun_hat(L, c, root):
    b, k = P(), L.k
    h = L.h
    z = NECK + .035 + SIT * .335 * h
    rows = [((z + dz) * k, r * h * k, r * h * k, .010 * k) for dz, r in ((0, .176), (.05, .174), (.100, .164), (.128, .124), (.140, .060), (.142, .004))]
    b.body(rows, "weave", 26, 3)
    b.body([((z + dz) * k, r * h * k, r * h * k, .010 * k) for dz, r in ((.006, .178), (.022, .180), (.040, .177))], "ribbon", 26, 2)
    brim(b, k, z, .172 * h, .290 * h, .016, "straw", "straw_d", 34, .010)
    b.make("Hat", c, root, hat_origin(L))


# ---- the cast
def person_a(c):
    """Student: teal T-shirt, cargo shorts, blue cap, backpack."""
    L = Look(.985, .92, 0, 1.03, .97, "1")
    root = empty("PersonA", (0, 0, 0), c)
    b, k = P(), L.k
    trunk(L, b, "teal", "khaki", "teal_d")
    collar(L, b, "teal_d", .060, .009, 1.282)
    for s in (-1, 1):                                            # straps of the backpack
        pts = [front(L, s * x, z, o, back=y)[0] for x, z, o, y in ((.105, .93, .006, False), (.112, 1.04, .010, False), (.108, 1.16, .012, False))]
        pts += [V((s * .100, -.010, 1.262)) * k, front(L, s * .085, 1.19, .014, back=True)[0]]
        b.tube(pts, [.017 * k] * 5, "navy_d", 10, 4, flat=.45, up=(0, -1, .3))
    b.make("Torso", c, root, (0, 0, .72 * k))
    b = P()
    y = .130
    b.body([(.845 * k, .118 * k, .060 * k, (y + .045) * k), (.870 * k, .140 * k, .078 * k, (y + .050) * k), (1.00 * k, .146 * k, .084 * k, (y + .050) * k), (1.12 * k, .136 * k, .074 * k, (y + .042) * k), (1.20 * k, .100 * k, .056 * k, (y + .032) * k), (1.222 * k, .040 * k, .026 * k, (y + .028) * k)], "navy", 24, 4, power=2.8)
    b.body([(.870 * k, .096 * k, .024 * k, (y + .124) * k), (.890 * k, .108 * k, .034 * k, (y + .126) * k), (.975 * k, .108 * k, .034 * k, (y + .126) * k), (1.005 * k, .092 * k, .020 * k, (y + .120) * k)], "navy_d", 20, 3, power=3)
    b.tube([V((-.100, y + .160, .985)) * k, V((0, y + .165, .990)) * k, V((.100, y + .160, .985)) * k], [.005 * k] * 3, "bucket", 6, 2)
    b.tube([V((-.030, y + .02, 1.21)) * k, V((-.022, y + .02, 1.25)) * k, V((.022, y + .02, 1.25)) * k, V((.030, y + .02, 1.21)) * k], [.009 * k] * 4, "navy_d", 8, 3)
    b.make("Backpack", c, root, V((0, .10, 1.05)) * k)
    head(L, c, root, hair_short)
    faces(L, c, root, "hair_brown")
    cap(L, c, root, "cap_blue", "cap_blue_d")
    arms(L, c, root, "teal", False, "teal_d")
    legs(L, c, root, "khaki", "khaki_d", "navy", "white", True, sock="white")


def person_b(c):
    """Regular at the cafe: chunky mustard sweater, turned-up jeans, a cloud of curls."""
    L = Look(1.0, .90, 0, .98, .92, "2")
    root = empty("PersonB", (0, 0, 0), c)
    b, k = P(), L.k
    trunk(L, b, "knit", "denim", "mustard_d", grow=1.06)
    for i in range(3):
        b.ring((0, .004 * k, (1.268 + .017 * i) * k), (0, -.08, 1), (.072 - .004 * i) * k, .014 * k, "mustard" if i % 2 else "mustard_d", 20, 8)
    b.make("Torso", c, root, (0, 0, .72 * k))
    head(L, c, root, hair_puff)
    b = P()
    faces(L, c, root, "hair_dark", 1.0, True)
    arms(L, c, root, "mustard", True, "mustard_d", "knit", 1.05)
    legs(L, c, root, "denim", "denim_d", "tan", "cream", cuff="denim_l", slim=.94, sock="cream")


def person_c(c):
    """Tourist: puffer vest, bucket hat, socks in sandals, camera on a strap."""
    L = Look(.975, 1.12, .038, 1.02, 1.08, "3")
    root = empty("PersonC", (0, 0, 0), c)
    b, k = P(), L.k
    trunk(L, b, "cream", "sand", "cream_d")
    grow = 1.13
    rows = curve(torso_rows(L, grow, .80)[:6], 1)
    rings, n = [], 26
    fine = curve(rows, 10)
    for i, (z, rx, ry, cy) in enumerate(fine):                   # puffs: the vest bulges between its seams
        s = 1 + .040 * abs(math.sin(i / (len(fine) - 1) * math.pi * 5)) - .020
        rings.append([(rx * s * math.copysign(abs(math.cos(t)) ** .89, math.cos(t)), cy + ry * s * math.copysign(abs(math.sin(t)) ** .89, math.sin(t)), z) for t in (2 * math.pi * j / n for j in range(n))])
    b.loft(rings, "pink")
    b.ring((0, .004 * k, 1.262 * k), (0, -.10, 1), .082 * k, .022 * k, "pink_d", 22, 8, squash=1.5)
    b.tube([front(L, 0, z, .012, grow, .80)[0] for z in (.815, .92, 1.03, 1.13, 1.215)], [.010 * k] * 5, "cream", 8, 3, flat=.6, up=(0, -1, 0))
    for s in (-1, 1):
        p, nn = front(L, s * .100, .90, .010, grow, .80)
        b.box(p, (.075 * k, .016 * k, .010 * k), "pink_d", .004 * k, rot=facing(nn))
    b.make("Torso", c, root, (0, 0, .72 * k))
    head(L, c, root, hair_ring, "brown", moustache)
    faces(L, c, root, "hair_white", 1.35)
    bucket_hat(L, c, root)
    arms(L, c, root, "cream", True, "cream_d", puff=1.02)
    legs(L, c, root, "sand", "khaki", "brown", "tan_d", True, sock="white")


def person_d(c):
    """Dock worker: plaid shirt, dungarees, rubber boots, beanie and a beard to match."""
    L = Look(1.045, 1.20, .022, 1.0, 1.10, "4")
    root = empty("PersonD", (0, 0, 0), c)
    b, k = P(), L.k
    trunk(L, b, "plaid", "denim", "denim_d")
    collar(L, b, "plaid_red", .070, .017, 1.276)
    grow = 1.045
    w = .3 + .7 * L.w
    b.body([r for r in torso_rows(L, grow, .70)][:2] + [tuple(x * k for x in (.875, (.160 + .012) * w * grow, (.118 + .022) * w * grow, -.020))], "denim", 26, 3, power=2.25)
    bib = []                                                     # the bib follows the chest
    for z, half in ((.86, .125), (.95, .120), (1.04, .114), (1.115, .106)):
        xs = [half * (i / 6 - 1) for i in range(13)]
        bib.append([front(L, x, z, .020, 1.0)[0] for x in xs] + [front(L, x, z, .004, 1.0)[0] for x in xs[::-1]])
    b.loft(bib, "denim")
    p, nn = front(L, 0, 1.015, .024, 1.0)
    b.box(p, (.115 * k, .012 * k, .085 * k), "denim_d", .005 * k, rot=facing(nn))
    for s in (-1, 1):
        pts = [front(L, s * .088, 1.10, .024, 1.0)[0], front(L, s * .094, 1.18, .016, 1.0)[0], V((s * .096, 0, 1.268)) * k, front(L, s * .080, 1.17, .014, 1.0, back=True)[0], front(L, s * .055, 1.02, .012, 1.0, back=True)[0], front(L, s * .030, .88, .014, 1.0, back=True)[0]]
        b.tube(pts, [.019 * k] * 6, "denim_d", 10, 4, flat=.4, up=(0, -1, .2))
        p, nn = front(L, s * .088, 1.10, .034, 1.0)
        b.ball(p, (.013 * k, .006 * k, .013 * k), "bucket", 12, 6, rot=facing(nn))
    b.make("Torso", c, root, (0, 0, .72 * k))
    head(L, c, root, hair_docker, None, beard)
    faces(L, c, root, "hair_ginger", 1.5)
    beanie(L, c, root)
    arms(L, c, root, "plaid_red", True, "plaid_red", "plaid", 1.0, True)
    legs(L, c, root, "denim", "denim_d", "rubber", "bucket", boot=.13)


def person_e(c):
    """Retired and seen it all: long sage coat, straw hat, round glasses."""
    L = Look(.915, 1.04, .012, 1.10, 1.0, "5")
    root = empty("PersonE", (0, 0, 0), c)
    b, k = P(), L.k
    rows = torso_rows(L, 1.06, .76)
    skirt = [tuple(x * k for x in r) for r in ((.455, .212, .182, 0), (.475, .216, .186, 0), (.62, .196, .160, 0))]
    b.body(skirt + rows[1:], "sage", 28, 4)
    b.ring((0, 0, .462 * k), (0, 0, 1), .211 * k, .009 * k, "sage_d", 30, 6, stretch=(1, .182 / .212, 1))
    b.ring((0, -.006 * k, .93 * k), (0, 0, 1), .184 * k, .012 * k, "sage_d", 28, 6, squash=1.9, stretch=(1, .80, 1))
    collar(L, b, "lilac", .070, .022, 1.276, 1.4)
    for i, z in enumerate((1.17, 1.07, .97, .80, .68)):
        p, nn = (front(L, .0, z, .012, 1.06, .76)) if z > .79 else (V((0, (-.128, -.158)[i - 3] if i > 2 else 0, z)) * k, V((0, -1, .1)).normalized())
        b.ball(p, (.012 * k, .008 * k, .012 * k), "cream", 10, 6, rot=facing(nn))
    b.make("Torso", c, root, (0, 0, .72 * k))
    head(L, c, root, hair_bob, "ribbon")
    faces(L, c, root, "hair_grey", .9, True)
    sun_hat(L, c, root)
    arms(L, c, root, "sage", True, "sage_d", puff=1.05)
    legs(L, c, root, "lilac", "lilac", "brown", "tan_d", slim=.80, sock="cream")


def person_f(c):
    """On a run, mostly for the snack afterwards: coral windbreaker, leggings, visor and ponytail."""
    L = Look(1.03, .86, 0, .97, .94, "6")
    root = empty("PersonF", (0, 0, 0), c)
    b, k = P(), L.k
    trunk(L, b, "coral", "black", "coral_d", grow=1.05)
    rows = curve(torso_rows(L, 1.075, .755), 6)
    b.body([r for r in rows if 1.045 * k < r[0] < 1.125 * k], "white", 26, 1, power=2.25)
    collar(L, b, "coral_d", .064, .018, 1.282, 1.6)
    b.tube([front(L, 0, z, .012, 1.06)[0] for z in (.775, .90, 1.02, 1.13, 1.23)], [.006 * k] * 5, "black", 8, 3)
    b.make("Torso", c, root, (0, 0, .72 * k))
    head(L, c, root, hair_tail)
    faces(L, c, root, "hair_black", .9, True)
    cap(L, c, root, "white", "coral", False, False)
    arms(L, c, root, "coral", True, "black", puff=1.0)
    legs(L, c, root, "black", "black_d", "shoe_red", "white", slim=.80, sock="white")


# ---------------------------------------------------------------- what they carry
def picture(b, y, z, w, h):
    """What is being filmed, lit, on a screen that faces +Y: sky, a hill, the sun going down behind it and a bar with a red button.
    One plane without overlaps, so nothing flickers. The glow makes every colour far brighter, so these are the dark ones."""
    first, bar, n = len(b.f), .15, 14
    def cell_(u0, u1, low, high, col):
        """From u0 to u1 of the width; low and high are the heights at both ends."""
        if max(high[0] - low[0], high[1] - low[1]) > 1e-4:
            b.add([(w * (u - .5), y, z + h * (v - .5)) for u, v in ((u0, low[0]), (u0, high[0]), (u1, high[1]), (u1, low[1]))], [[0, 1, 2, 3]], col, False, "glow")
    hill = lambda u: .34 + .16 * math.sin(u * 5.2 + .4)
    sun = lambda u: max(hill(u), .42 + .34 * math.sqrt(max(0, 1 - ((u - .66) / .15) ** 2)) if abs(u - .66) < .15 else 0)
    us = sorted({bar + (1 - bar) * i / n for i in range(n + 1)} | {.51, .53, .66, .79, .81})
    for a, c in zip(us, us[1:]):
        cell_(a, c, (0, 0), (hill(a), hill(c)), "rubber")
        cell_(a, c, (hill(a), hill(c)), (sun(a), sun(c)), "mustard_d")
        cell_(a, c, (sun(a), sun(c)), (1, 1), "cap_blue_d")
    for low, high, col in ((0, .38, "dead"), (.38, .62, "case_red"), (.62, 1, "dead")):
        cell_(0, bar, (low, low), (high, high), col)
    b.flat.append((first, len(b.f), V((0, 1, 0))))


def phone(c, name, case):
    """Origin in the middle, screen towards the holder (+Y), lens away from them (-Y). Wide side along X, as when filming."""
    root = empty(name, (0, 0, 0), c)
    b = P()
    b.box((0, 0, 0), (.196, .020, .104), case, .009)
    b.box((0, .0105, 0), (.178, .004, .088), "dead", .0018, "gloss")
    picture(b, .0135, 0, .166, .078)
    b.box((.062, -.012, .022), (.046, .008, .042), "dead", .004)
    for z in (.032, .012):
        b.ball((.062, -.016, z), (.0085, .004, .0085), "lens", 10, 6, "gloss")
    b.make(name + "_Body", c, root)
    b = P()                                                      # shown instead of a lit screen once it is broken
    b.box((0, .0132, 0), (.168, .0024, .080), "dead", .0008, "gloss")
    crack(b, (-.030, .0148, .008), .080, .036)
    b.make(name + "_Broken", c, root)


def crack(b, c, w, h, n=7):
    """A star of thin, crooked lines round the point of impact, in the XZ plane."""
    c = V(c)
    for i in range(n):
        t = 2 * math.pi * i / n + .4
        ln = .55 + .45 * ((i * 37) % 10) / 10
        p, q = V((math.cos(t) * w * .5 * ln, 0, math.sin(t) * h * .5 * ln)), V((math.cos(t + .35) * w * ln, 0, math.sin(t + .35) * h * ln))
        b.tube([c, c + p, c + q], [.0024, .0020, .0008], "crack", 5, 1, "glow")
    for r in (.38, .70):
        pts = [c + V((math.cos(t) * w * .5 * r, 0, math.sin(t) * h * .5 * r)) for t in (2 * math.pi * i / 7 + .4 for i in range(5))]
        b.tube(pts, [.0012] * 5, "crack", 5, 1, "glow")


def camera(c):
    root = empty("Camera", (0, 0, 0), c)
    b = P()
    b.box((0, 0, 0), (.190, .078, .118), "black", .014)
    b.box((0, -.002, .010), (.194, .070, .050), "grey_d", .010)
    b.box((0, -.006, .072), (.076, .066, .044), "black", .012)
    b.box((0, -.040, .078), (.058, .006, .026), "flash", .002, "glow")
    b.box((-.082, -.044, 0), (.030, .020, .100), "black_d", .008)
    b.tube([(.010, -.036, -.004), (.010, -.072, -.004)], [.052, .051], "black_d", 22, 1)
    b.tube([(.010, -.070, -.004), (.010, -.112, -.004)], [.046, .049], "black", 22, 1)
    b.ring((.010, -.110, -.004), (0, 1, 0), .046, .005, "lens_ring", 24, 6)
    b.ball((.010, -.104, -.004), (.041, .014, .041), "lens", 18, 8, "gloss")
    b.ball((-.006, -.114, .012), (.010, .003, .008), "eye_white", 8, 6, "glow")
    b.tube([(-.068, .004, .060), (-.068, .004, .072)], [.012, .012], "shoe_red", 12, 1)
    b.tube([(.066, .004, .058), (.066, .004, .074)], [.016, .015], "metal", 14, 1)
    picture(b, .042, -.004, .108, .070)
    b.make("Camera_Body", c, root)
    b = P()
    b.box((0, .0415, -.004), (.110, .004, .072), "dead", .0015, "gloss")
    crack(b, (.016, .0440, .006), .056, .034)
    b.ball((.010, -.1155, -.004), (.040, .006, .040), "dead", 16, 6, "gloss")
    crack(b, (.018, -.1225, .004), .044, .040)
    b.make("Camera_Broken", c, root)
    b = P()                                                      # hangs round the neck; stays behind when the camera goes
    pts = [V((-.092, -.262, 1.005)), V((-.104, -.236, 1.08)), V((-.108, -.170, 1.175)), V((-.098, -.070, 1.262)), V((-.062, .062, 1.292)), V((0, .086, 1.300)), V((.062, .062, 1.292)), V((.098, -.070, 1.262)), V((.108, -.170, 1.175)), V((.104, -.236, 1.08)), V((.092, -.262, 1.005))]
    b.tube([p * .975 for p in pts], [.013] * 11, "black", 8, 4, flat=.35, up=(0, -1, .4))
    b.make("Camera_Strap", c, root)


def things(c):
    phone(c, "PhoneRed", "case_red")
    phone(c, "PhoneBlue", "case_blue")
    phone(c, "PhonePink", "case_pink")
    camera(c)
    root = empty("Donut", (0, 0, 0), c)                          # hole along Y, a bite out of the top
    b = P()
    n, gap = 22, 3
    ring = lambda R, r, i, y0, sq: [(math.cos(a) * (R + r * math.cos(u)), y0 + r * sq * math.sin(u), math.sin(a) * (R + r * math.cos(u))) for a in (2 * math.pi * i / n + math.pi / 2,) for u in (2 * math.pi * j / 12 for j in range(12))]
    b.loft([ring(.045, .027, i, 0, .82) for i in range(gap, n - gap + 1)], "dough")
    b.loft([ring(.045, .0285, i, -.006, .72) for i in range(gap, n - gap + 1)], "icing")
    for i in range(11):
        a = 2 * math.pi * (gap + 1 + i * (n - 2 * gap - 1) / 11) / n + math.pi / 2
        p = V((math.cos(a) * (.045 + .010 * (-1) ** i), -.0265, math.sin(a) * (.045 + .010 * (-1) ** i)))
        d = V((math.cos(i * 2.2), 0, math.sin(i * 2.2))) * .006
        b.tube([p - d, p + d], [.0026, .0026], ("sprinkle", "white", "mint")[i % 3], 6, 1)
    b.make("Donut_Body", c, root)
    root = empty("IceCream", (0, 0, 0), c)
    b = P()
    b.tube([(0, 0, -.085), (0, 0, -.02), (0, 0, .030)], [.007, .024, .036], "wafer", 14, 1)
    b.ring((0, 0, .028), (0, 0, 1), .034, .006, "wafer_d", 16, 6)
    b.ball((0, 0, .055), (.043, .043, .040), "ice", 16, 10)
    b.ball((.004, 0, .100), (.036, .036, .034), "ice2", 16, 10)
    b.ball((.004, -.004, .137), .010, "ribbon", 10, 7)
    b.make("IceCream_Body", c, root)
    root = empty("Coffee", (0, 0, 0), c)
    b = P()
    b.tube([(0, 0, -.060), (0, 0, .052)], [.029, .039], "cup", 18, 1)
    b.tube([(0, 0, -.028), (0, 0, .024)], [.0345, .0390], "sleeve", 18, 1)
    b.ring((0, 0, .053), (0, 0, 1), .039, .0052, "lid", 18, 6)
    b.tube([(0, 0, .052), (0, 0, .066)], [.036, .032], "lid", 18, 1)
    b.make("Coffee_Body", c, root)
    root = empty("Handbag", (0, 0, 0), c)                        # origin at the handle
    b = P()
    b.body([(-.250, .100, .036), (-.238, .118, .050), (-.170, .118, .050), (-.105, .098, .038), (-.090, .080, .026)], "ribbon", 20, 3, power=3)
    b.body([(-.165, .112, .056), (-.130, .110, .050), (-.092, .086, .034)], "coral_d", 20, 2, power=3)
    b.ball((0, -.056, -.155), (.014, .008, .014), "bucket", 12, 7)
    b.tube([(-.066, 0, -.100), (-.060, 0, -.030), (-.026, 0, .004), (.026, 0, .004), (.060, 0, -.030), (.066, 0, -.100)], [.0085] * 6, "coral_d", 8, 4)
    b.make("Handbag_Body", c, root)


# ---------------------------------------------------------------- gulls
def gull(c):
    """Round, front-heavy and far too sure of itself. Origin between the feet; like people it faces -Y."""
    root = empty("Gull", (0, 0, 0), c)
    b = P()
    # a pear on its side: full chest, tail pinched
    rows = [(.235, .012, .012, .205), (.215, .060, .050, .200), (.160, .118, .104, .205), (.060, .152, .140, .215), (-.050, .150, .138, .215), (-.160, .108, .098, .215), (-.250, .058, .046, .225), (-.300, .030, .018, .232)]
    rings = []
    for y, rx, rz, z in curve([(-r[0], r[1], r[2], r[3]) for r in rows], 4):
        rings.append([(rx * math.cos(t), y, z + rz * math.sin(t)) for t in (2 * math.pi * j / 20 for j in range(20))])
    b.loft(rings, "gull_white")
    b.body([(.262, .010, .030, .02), (.285, .080, .105, .02), (.318, .090, .130, .02), (.345, .030, .060, .02)], "gull_grey", 18, 3)       # the mantle between the wings
    b.make("GullBody", c, root, (0, 0, .20))
    b = P()                                                      # tail: a fan of three
    for a, w in ((-.30, .040), (.30, .040), (0, .046)):
        d = V((math.sin(a), math.cos(a), .06))
        b.tube([V((0, .22, .232)), V((0, .22, .232)) + d * .10, V((0, .22, .232)) + d * .20], [.026, w, w * .55], "gull_white", 10, 3, flat=.22, up=(0, 0, 1))
        b.tube([V((0, .22, .234)) + d * .155, V((0, .22, .234)) + d * .208], [w * .80, w * .42], "gull_tip", 10, 1, flat=.24, up=(0, 0, 1))
    b.make("GullTail", c, root, (0, .22, .232))
    b = P()
    b.tube([(0, -.085, .235), (0, -.125, .290), (0, -.155, .345), (0, -.168, .395)], [.108, .100, .090, .084], "gull_white", 18, 4)
    b.ball((0, -.172, .398), (.088, .094, .086), "gull_white", 18, 12)
    b.tube([(0, -.245, .392), (0, -.290, .394), (0, -.325, .386), (0, -.344, .362)], [.031, .026, .020, .006], "beak", 12, 3, flat=1.05, up=(0, 0, 1))
    b.ball((0, -.312, .366), (.011, .014, .008), "beak_red", 8, 6)
    for s in (-1, 1):
        n = V((s * .80, -.55, .20)).normalized()
        p = V((0, -.172, .398)) + V((n.x * .088, n.y * .094, n.z * .086))
        r = facing(n)
        b.ball(p, (.0235, .007, .0265), "eye_white", 14, 8, rot=r)
        b.ball(p + n * .0045 + V((0, -.003, 0)), (.0125, .005, .0150), "eye", 12, 7, rot=r)
        b.tube([p + r @ V((-.026, -.006, .018 - .009 * s)), p + r @ V((.026, -.006, .018 + .009 * s))], [.0075, .0075], "gull_shade", 8, 1)      # a lid that makes it look cross
    b.make("GullHead", c, root, (0, -.125, .285))
    b = P()
    b.tube([(0, -.240, .376), (0, -.285, .372), (0, -.318, .364)], [.024, .019, .008], "beak_d", 12, 3, flat=.6, up=(0, 0, 1))
    b.make("GullJaw", c, root, (0, -.232, .378))
    for s, g in ((1, "L"), (-1, "R")):
        # spread wing: inner half and hand, flat, pointing sideways. Three layers of feathers that end in points
        b = P()
        o = V((s * .095, -.02, .275))
        plate(b, [(0, .11), (.10, .135), (.22, .125), (.32, .105), (.32, -.045), (.20, -.075), (.08, -.085), (0, -.07)], o, s, .016, "gull_grey")
        for i in range(5):
            x = .035 + i * .066
            feather(b, o, s, (x, .070), (x + .012, .215 - .010 * i), .046, "gull_white")
        b.make("Wing" + g, c, root, o)
        b = P()
        o2 = o + V((s * .31, 0, 0))
        plate(b, [(-.012, .105), (.10, .075), (.20, .025), (.255, -.020), (.13, -.055), (-.012, -.046)], o2, s, .013, "gull_grey")
        for i in range(5):
            a = .15 + i * .24
            base = (.010 + i * .048, .060 - i * .022)
            tip = (base[0] + .165 * math.sin(a) + .02 * i, base[1] + .165 * math.cos(a) * 1.0)
            feather(b, o2, s, base, tip, .040, "gull_grey" if i < 2 else "gull_tip")
        b.make("WingTip" + g, c, root, o2)
        # folded wing, shown while it sits: a drop against the side that crosses over the tail
        b = P()
        q = V((s * .128, 0, .245))
        up = V((s, 0, .22)).normalized()
        b.tube([q + V((-s * .030, -.150, .010)), q + V((s * .004, -.095, .014)), q + V((s * .018, .000, .010)), q + V((s * .000, .110, .004)), q + V((-s * .050, .210, .004)), q + V((-s * .082, .285, .010))], [.020, .078, .098, .080, .046, .010], "gull_grey", 14, 3, flat=.30, up=up)
        b.tube([q + V((s * .020, .010, -.052)), q + V((s * .004, .120, -.040)), q + V((-s * .050, .235, -.012))], [.034, .044, .012], "gull_white", 12, 3, flat=.36, up=up)
        for i in range(2):
            b.tube([q + V((-s * (.046 + .010 * i), .195, .004 + .010 * i)), q + V((-s * (.092 + .012 * i), .335 + .020 * i, .012 + .012 * i))], [.026, .005], "gull_tip", 10, 1, flat=.30, up=up)
        b.make("Folded" + g, c, root, q)
        b = P()
        a = V((s * .055, .010, .115))
        b.tube([a + V((0, 0, .02)), a + V((0, .010, -.045)), V((s * .055, .0, .012))], [.018, .0105, .0095], "leg", 10, 2)
        for t in (-.55, 0, .55):
            b.tube([V((s * .055, .004, .010)), V((s * .055 + math.sin(t) * .055, -math.cos(t) * .062, .006))], [.0085, .0060], "leg", 8, 1)
        vs = [V((s * .055, .004, .009))] + [V((s * .055 + math.sin(t) * .052, -math.cos(t) * .058, .006)) for t in (-.55, 0, .55)]
        b.add(vs + [v - V((0, 0, .004)) for v in vs], [[0, 1, 2], [0, 2, 3], [4, 6, 5], [4, 7, 6], [1, 5, 6, 2], [2, 6, 7, 3], [0, 4, 5, 1], [3, 7, 4, 0]], "beak_d", False)
        b.make("Leg" + g, c, root, a)


def plate(b, pts, o, s, thick, col):
    vs = [o + V((s * x, y, dz)) for dz in (-thick * .5, thick * .5) for x, y in pts]
    n = len(pts)
    b.add(vs, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n))[::-1], list(range(n, 2 * n))], col, False)


def feather(b, o, s, p, q, w, col):
    p, q = o + V((s * p[0], p[1], -.004)), o + V((s * q[0], q[1], -.010))
    b.tube([p, p.lerp(q, .55), q], [w * .7, w, w * .16], col, 8, 3, flat=.16, up=(0, 0, 1))


def build():
    paint()
    c = collection("People")
    for fn in (person_a, person_b, person_c, person_d, person_e, person_f, things):
        fn(c)
    export(c, "People.fbx", True)
    c = collection("Gull")
    gull(c)
    export(c, "Gull.fbx", True)


if __name__ == "__main__" and "--no-build" not in sys.argv:
    if not hasattr(bpy.ops.export_scene, "fbx"):
        import addon_utils
        addon_utils.enable("io_scene_fbx")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build()
    print("[osb_people] done")
