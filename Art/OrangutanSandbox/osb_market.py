"""The supermarket as single pieces: the hall and everything that stands in it. Every piece is a model of its own with the pivot at
its foot and its front towards -Y; the coordinator turns them into prefabs and places them by hand in the Unity Editor. Nothing here
lays out the shop.

    blender -b --factory-startup --python build_batch.py -- market

The builder, the colours and the two textures are here, the building is in osb_market_hall.py and what stands in it in
osb_market_stock.py. Almost everything shares one material, market_colours: a chart of colours in which every face picks its place.
Wood is market_wood, the floor market_floor. What glows is on materials of its own, for the lamp group Lamps_Market.

Pivot of the hall: middle of its front face at ground level, x along the street, y+ into the building. *_Far meshes are the same thing
with less detail, for LOD 1. Collision is boxes on the prefabs; COL_ meshes are for
the few parts that are no box.
"""
import math
import os

import bpy
import numpy as np
from mathutils import Matrix
from osb_core import PALETTE, ROOT, UP, V, collection, export, hexv, mat, noise
from osb_shops import Q

ART = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Art")
MODELS, PICTURES = [os.path.join(ART, d, "Supermarket") for d in ("Models", "Textures")]

PALETTE.update({
    "market_colours": ("FFFFFF", .62, 0, 0, None, 1), "market_wood": ("D2904F", .72, 0, 0, None, 2.4), "market_floor": ("C8B5A4", .42, 0, 0, None, 2.4),
    "market_lamp_glow": ("FFF0C2", .4, 0, 1.0), "market_panel_glow": ("FFF3D6", .4, 0, .8), "market_cold_glow": ("DDF3FF", .4, 0, .45), "market_sign_glow": ("FFF4DC", .6, 0, .2),
})

# ---------------------------------------------------------------- chart of colours
CHART = {
    # shelves, frames and walls
    "teal": "2C6168", "teal_light": "3A7A81", "teal_dark": "1D444B", "cream": "F0E4D2", "stone": "DDD5CA", "bolt": "D3D6D8", "iron": "2B3138", "plaster": "FFD59A",
    "plaster_light": "F4E2C4", "seam": "50606A", "seam_light": "667984", "taupe": "8A7B70", "kerb": "CFC5B8", "black": "1D2125", "wire": "B9C1C8", "wire_dark": "8A949D",
    # packaging
    "yellow": "F2B632", "amber": "DD9324", "red": "DA4A3C", "coral": "EE7A54", "green": "86A62F", "green_dark": "5D8030", "blue": "5C88C4", "blue_light": "9BBEDF",
    "label": "FBF4E6", "can": "ECE7DC", "band": "CC6A3C", "tin": "BAC2C8", "jar": "C78A4A", "card": "CFA067", "card_dark": "A87A48", "tape": "E4C798",
    # fruit and greens
    "apple": "E63A33", "apple_dark": "B4252B", "lime": "A2D645", "orange": "FFB030", "lemon": "FFDC45", "banana": "FFD437", "banana_tip": "A98A2E", "plum": "7B4893",
    "lettuce": "78B833", "lettuce_dark": "4C8A2A", "stalk": "6B4A2B", "leaf_lime": "A5CC35", "leaf_a": "7DBB34", "leaf_b": "5BA12E", "leaf_c": "3F7F26", "pine": "E2962C",
    # trolleys, bottles, lamps
    "shade": "F6C02C", "shade_dark": "C98F1C", "handle": "2F62B8", "handle_green": "4F9A3D", "tyre": "2A2B2F", "aqua": "49B5B0", "wine": "8F2D46", "milk": "FFFDF6",
}
COLS, ROWS, LOW, HIGH = 16, 4, .60, 1.12                                      # every colour runs from dark to light, bottom to top


def save(name, px):
    os.makedirs(PICTURES, exist_ok=True)
    h, w = px.shape[:2]
    img = bpy.data.images.new("tmp", w, h)
    full = np.ones((h, w, 4), np.float32)
    full[..., :3] = np.clip(px, 0, 1)
    img.pixels.foreach_set(full.ravel())
    img.filepath_raw = os.path.join(PICTURES, name + ".png")
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


def make_chart(cell=16, h=64):
    px = np.ones((ROWS * h, COLS * cell, 3), np.float32)
    k = LOW + (HIGH - LOW) * np.clip((np.arange(h) - 4) / (h - 9), 0, 1)
    for i, c in enumerate(CHART.values()):
        r, q = divmod(i, COLS)
        px[r * h:(r + 1) * h, q * cell:(q + 1) * cell] = hexv(c)[None, None, :] * k[:, None, None]
    save("market_colours", px)


def make_wood(n=1024, rows=10):
    """Calm, warm boards, one row of the picture each. No joints: a beam is one piece."""
    r = np.random.default_rng(12)
    y, x = np.mgrid[0:n, 0:n]
    row = y * rows // n
    tone = r.uniform(.93, 1.06, rows)[row]
    shift = r.integers(0, n, rows)[row]
    grain = noise(n, 4, 41)[(y * 6) % n, (x // 4 + shift) % n]
    fine = noise(n, 16, 42, 3)[(y * 5 + shift) % n, (x // 6 + shift) % n]
    edge = np.minimum(y * rows % n, n - y * rows % n) / rows
    k = tone * (.88 + .20 * grain + .05 * fine) * np.where(edge < 2.5, .74, 1)
    warm = np.stack([k, k ** 1.12, k ** 1.3], -1)
    save("market_wood", hexv("DB9753")[None, None, :] * warm)


def make_floor(n=1024, tiles=4):
    """Polished stone tiles of 60 cm, a quiet picture so that fruit and shadows show."""
    r = np.random.default_rng(5)
    y, x = np.mgrid[0:n, 0:n]
    a, b = y * tiles // n, x * tiles // n
    tone = r.uniform(.965, 1.03, (tiles, tiles))[a, b]
    ex, ey = [np.minimum(q * tiles % n, n - q * tiles % n) / tiles for q in (x, y)]
    e = np.minimum(ex, ey)
    k = tone * (.955 + .07 * noise(n, 6, 51) + .03 * noise(n, 40, 52, 2))
    k = k * np.where(e < 2.2, .80, np.where(e < 4.2, 1.035, 1))
    save("market_floor", hexv("CBB8A7")[None, None, :] * k[..., None])


def materials():
    """The three with a picture. Everything else comes from osb_core.mat()."""
    for name in ("market_colours", "market_wood", "market_floor"):
        m = mat(name)
        b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        t = m.node_tree.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(os.path.join(PICTURES, name + ".png"), check_existing=True)
        m.node_tree.links.new(t.outputs[0], b.inputs["Base Color"])


def chart_uv(name, tone):
    r, q = divmod(list(CHART).index(name), COLS)
    t = (min(max(tone, LOW), HIGH) - LOW) / (HIGH - LOW)
    return (q + .5) / COLS, (r + (4 + t * 55) / 64) / ROWS


# ---------------------------------------------------------------- builder
WOOD = "market_wood"


class M(Q):
    """The builder of the shops with the colours of this one. "@teal" is a colour of the chart, "@teal:.8" a darker one."""

    def tex(self, m):
        return "wood" if m == WOOD else super().tex(m)

    def place_uv(self, m, u, v, c, L, H):
        """Every board lies within one row of the picture, somewhere else along it each time."""
        if m != WOOD:
            return super().place_uv(m, u, v, c, L, H)
        u, v, c = V(u), V(v), V(c)
        k, q, row, u0 = 1 / 2.4, min(1 / 2.4, .80 / 10 / H), self.r.randrange(10), self.r.random()
        return u * k, u0 - u.dot(c) * k, v * q, (row + .5) / 10 - v.dot(c) * q

    def dome(self, p, n, r, h, m, seg=8):
        """Bolt head or button."""
        xf = Matrix.Translation(V(p)) @ V(n).to_track_quat('Z', 'Y').to_matrix().to_4x4()
        self.lathe([(r, 0, m), (r * .96, h * .5, m), (r * .62, h * .92, m), (0, h, m)], seg, xf, 95)

    def fruit(self, c, r, m, seg=8, flat=.94, turn=0):
        """Upper two thirds of a round fruit; nobody sees the rest of it in a heap."""
        rows = [(-.35, .80), (.25, 1), (.72, .74)] if seg > 6 else [(-.2, .9), (.5, .85)]
        o, c = len(self.v), V(c)
        vs, ns = [], []
        for z, k in rows:
            for j in range(seg):
                a = turn + 2 * math.pi * j / seg
                d = V((math.cos(a) * k, math.sin(a) * k, z * flat))
                vs.append(c + d * r)
                ns.append(d.normalized())
        vs.append(c + UP * r * flat)
        ns.append(UP)
        fs = [[i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j] for i in range(len(rows) - 1) for j in range(seg)]
        t = (len(rows) - 1) * seg
        fs += [[t + j, t + (j + 1) % seg, len(vs) - 1] for j in range(seg)]
        self.add(vs, fs, m, True)
        for i, n in enumerate(ns):
            self.nv[o + i] = n

    def make(self, name, coll, **kw):
        """Gives all chart colours one material. Round things keep their soft light because only their normals say that they are round."""
        pick = {}
        for i, k in enumerate(self.m):
            if self.mats[k][0] == "@":
                n, _, t = self.mats[k][1:].partition(":")
                pick[i] = (n, float(t or 1))
        slots = []
        self.m = [slots.index(m) if m in slots else slots.append(m) or len(slots) - 1 for m in ("market_colours" if self.mats[k][0] == "@" else self.mats[k] for k in self.m)]
        self.mats = slots
        ob = super(Q, self).make(name, coll, **kw)
        uv = ob.data.uv_layers[0].data
        for i, (n, t) in pick.items():
            p = ob.data.polygons[i]
            for l in p.loop_indices:
                z = ob.data.vertices[ob.data.loops[l].vertex_index].co.z
                q = self.shade.get(ob.data.loops[l].vertex_index, 1)
                uv[l].uv = chart_uv(n, t * q * (1.04 if p.normal.z > .6 else .80 if p.normal.z < -.6 else 1))
        return ob

    def __init__(self, seed=1):
        super().__init__(seed)
        self.shade = {}                                                       # darker or lighter corners, by vertex


def bolt(b, p, n, r=.036, m="@bolt"):
    b.dome(p, n, r, r * .55, m)


def post(b, x, y, h, w=.15, cap=.24, bolts=(), m="@teal", foot=True):
    """Upright of the reinforced racks: a square post with a clamp round its head and a bolt on the sides that are named."""
    b.rbox((x, y, h / 2), (w, w, h - .01), m, .014)
    b.rbox((x, y, h - cap / 2), (w + .045, w + .045, cap), m, .02)
    if foot:
        b.rbox((x, y, .04), (w + .05, w + .05, .08), "@teal_dark", .012)
    for n in bolts:
        bolt(b, V((x, y, h - cap / 2)) + V(n) * (w / 2 + .022), n)


FILES = {}


def piece(name):
    """Marks a function that makes one model file."""
    def note(fn):
        FILES[name] = fn
        return fn
    return note


def build(only=None):
    import osb_market_hall, osb_market_stock                                  # noqa: they add their pieces to FILES
    pictures = [os.path.join(PICTURES, n + ".png") for n in ("market_colours", "market_wood", "market_floor")]
    make_chart()
    if not all(os.path.exists(p) for p in pictures):
        make_wood()
        make_floor()
    materials()
    os.makedirs(MODELS, exist_ok=True)
    for name, fn in FILES.items():
        if only and name not in only:
            continue
        c = collection(name)
        fn(c)
        export(c, os.path.join(MODELS, name + ".fbx"), True)
        for o in c.objects:
            if o.type == 'MESH':
                lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 2) for i in range(3)] for f in (min, max)]
                print("[build] %-24s %6d tris  %s to %s  %s" % (o.name, sum(len(q.vertices) - 2 for q in o.data.polygons), lo, hi, [m.name[3:] for m in o.data.materials]))
