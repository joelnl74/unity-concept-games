"""The four shops of Main Street as single pieces, on the pattern of the café (osb_cafe.py): bookstore, outfitter, bakery and
boathouse. Each piece is its own object at the origin of the file; the coordinator turns them into prefabs and places them by
hand in the Unity Editor. Nothing here lays out a street.

Names: Shop_<shop>_House is the building with its front, _Inside what stands in the room (no shadows needed), _Glass the panes,
_Sign the board over the awning, _Blade the hanging sign; COL_* is collision only. The buildings themselves bring no collision:
the shells of the old shops in Level.fbx stay in charge of that, so every wall, ledge, roof and hold is where it was.
Pivot of a building: middle of its front face at ground level, x along the street, y+ into the building.

What glows at night is on materials of its own: shop_lamp_glow, shop_window_glow, shop_sign_glow. All other plain colours of a
shop share one material, shop_colours: a chart of colours (osb_shop.png) in which every face picks its place.
"""
import math
import os
import random

import bpy
from mathutils import Matrix
from mathutils.bvhtree import BVHTree
from osb_core import PALETTE, TEX, UP, V, collection, export, hexv, save_tex
from osb_cafe import STONE
from osb_street import S
import numpy as np

GF, PATH = 3.75, .14                 # top of the ground floor, height of the pavement
LAMP, WINDOW, SIGN = "shop_lamp_glow", "shop_window_glow", "shop_sign_glow"

# ---------------------------------------------------------------- chart of colours
CHART = {
    # painted fronts and metal
    "navy": "24468C", "navy_light": "3563B4", "green": "2F6B45", "green_light": "438F5C", "red": "C8402F", "red_light": "E0604A",
    "teal": "1F7F8C", "teal_light": "3AA6B0", "iron": "2C3036", "iron_light": "474D56", "brass": "E8AE3C", "steel": "9AA3AB",
    # wood and room
    "oak": "DE8C3F", "oak_light": "F2AC5A", "oak_dark": "9A5529", "walnut": "7A4424", "cream": "FFF1D6", "paper": "FBE9C6", "slate": "3A3D48", "dusk": "3B4A66",
    "plaster": "FFE7B8", "boards": "6FAFCB", "terracotta": "C96F45", "brick": "C48467", "brick_red": "C0643F", "tile": "F4EBDD", "charcoal": "24262C", "rug": "A8323A", "sand": "E9CE96",
    # bright things
    "tomato": "E5483A", "orange": "F58A2C", "sun": "FFC533", "lime": "A5CC3A", "leaf": "5FA62F", "leaf_deep": "3F7F2C", "mint": "7FD0A8", "aqua": "37B3B8", "sky": "5DB4E8", "blue": "2F6FD6",
    "indigo": "3A3F96", "violet": "8A57B8", "pink": "F48DB4", "rose": "DE5583", "wine": "8E2B3E", "ocean": "2E86C8", "white": "FFFBF0", "grey": "B9B6B0",
    # bread and cake
    "crust": "D98A3A", "crust_dark": "A85E26", "crust_light": "F2B765", "choc": "5B3322", "icing": "FFE3EC", "berry": "C9284A", "ember": "FF8A2A",
    # rope, canvas
    "rope": "E3C48A", "canvas": "D9B77A", "buoy": "FF5A2B", "denim": "3C64A0",
}
COLS, ROWS, LOW, HIGH = 16, 4, .60, 1.12                                      # every colour runs from dark to light, bottom to top


def make_chart(cell=16):
    """One column per colour and its shades above each other, so that undersides and far corners can be darker."""
    h = 64
    px = np.ones((ROWS * h, COLS * cell, 3), np.float32)
    k = LOW + (HIGH - LOW) * np.clip((np.arange(h) - 4) / (h - 9), 0, 1)
    for i, c in enumerate(CHART.values()):
        r, q = divmod(i, COLS)
        px[r * h:(r + 1) * h, q * cell:(q + 1) * cell] = hexv(c)[None, None, :] * k[:, None, None]
    save_tex("shop", px)


def chart_uv(name, tone):
    r, q = divmod(list(CHART).index(name), COLS)
    t = (min(max(tone, LOW), HIGH) - LOW) / (HIGH - LOW)
    return (q + .5) / COLS, (r + (4 + t * 55) / 64) / ROWS


# ---------------------------------------------------------------- builder
FACES = {"F": (0, -1, 0), "K": (0, 1, 0), "L": (-1, 0, 0), "R": (1, 0, 0), "T": (0, 0, 1), "B": (0, 0, -1)}


class Q(S):
    """The builder of the street kit. A material that starts with @ is a colour of the chart, "@navy" or darker "@navy:.8"."""

    def tex(self, m):
        return None if m[0] == "@" else super().tex(m)

    def slab(self, c, size, m, faces="FTLR", rz=0, rx=0):
        """Box without bevels and only with the named sides: front, back (K), left, right, top, bottom."""
        h, c = V(size) / 2, V(c)
        R = Matrix.Rotation(rz, 3, 'Z') @ Matrix.Rotation(rx, 3, 'X')
        for f in faces:
            n = V(FACES[f])
            a = V((0, 0, 1)) if f in "FKLR" else V((0, 1, 0))
            u = a.cross(n)
            p = [n + s * u + t * a for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            self.quad([c + R @ V((q.x * h.x, q.y * h.y, q.z * h.z)) for q in p], R @ n, m)

    def panel(self, O, U, N, u0, u1, w0, w1, m, holes=(), step=99):
        """Flat wall with rectangular holes (u0, u1, w0, w1)."""
        xs = sorted({u0, u1, *[min(max(h, u0), u1) for q in holes for h in q[:2]]})
        zs = sorted({w0, w1, *[min(max(h, w0), w1) for q in holes for h in q[2:]]})
        p = lambda u, w: V(O) + V(U) * u + UP * w
        for c, d in zip(zs, zs[1:]):
            run = None
            for a, b in list(zip(xs, xs[1:])) + [(None, None)]:
                solid = a is not None and not any(q[0] <= a + 1e-4 and q[1] >= b - 1e-4 and q[2] <= c + 1e-4 and q[3] >= d - 1e-4 for q in holes)
                if solid:
                    run = (run[0], b) if run else (a, b)
                elif run:
                    self.quad([p(run[0], c), p(run[1], c), p(run[1], d), p(run[0], d)], N, m)
                    run = None

    def soft(self, c, size, r, m, rot=None, n=1):
        """Rounded box; one step round the edge is enough for things behind glass, 44 triangles."""
        super().soft(c, size, r, m, rot, n)

    def merge(self, o, xf):
        """Adds everything another builder made."""
        R = xf.to_3x3()
        v0, f0 = len(self.v), len(self.f)
        self.v += [xf @ p for p in o.v]
        self.f += [[v0 + i for i in f] for f in o.f]
        self.m += [self.mi(o.mats[i]) for i in o.m]
        self.s += o.s
        self.nv.update({v0 + i: R @ n for i, n in o.nv.items()})
        self.keep |= {f0 + i for i in o.keep}

    def text(self, s, size, c, m, depth=.05, bold=.018, bevel=.012, res=4, space=1.10):
        """Raised letters that face the street. c is the middle of the back of the letters. Returns their width."""
        cu = bpy.data.curves.new("txt", 'FONT')
        cu.body, cu.size, cu.extrude, cu.align_x, cu.align_y, cu.resolution_u = s, size, depth / 2, 'CENTER', 'CENTER', res
        cu.offset, cu.bevel_depth, cu.bevel_resolution, cu.space_character = bold, bevel, 0, space
        o = bpy.data.objects.new("txt", cu)
        bpy.context.scene.collection.objects.link(o)
        bpy.context.view_layer.update()
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(o)
        bpy.data.curves.remove(cu)
        vs = [v.co for v in me.vertices]
        lo, hi = [[f(p[i] for p in vs) for i in range(3)] for f in (min, max)]
        f0 = len(self.f)
        self.add([(c[0] + p.x - (lo[0] + hi[0]) / 2, c[1] - (p.z - lo[2]), c[2] + p.y - (lo[1] + hi[1]) / 2) for p in vs],
                 [list(f.vertices) for f in me.polygons if f.normal.z > -.9], m)
        self.keep |= set(range(f0, len(self.f)))                              # letters keep their own winding
        bpy.data.meshes.remove(me)
        return hi[0] - lo[0]

    def make(self, name, coll, **kw):
        """Gives all chart colours one material."""
        pick = {}
        for i, k in enumerate(self.m):
            if self.mats[k][0] == "@":
                n, _, t = self.mats[k][1:].partition(":")
                pick[i] = (n, float(t or 1))
        slots = []
        self.m = [slots.index(m) if m in slots else slots.append(m) or len(slots) - 1 for m in ("shop_colours" if self.mats[k][0] == "@" else self.mats[k] for k in self.m)]
        self.mats = slots
        ob = super().make(name, coll, **kw)
        uv = ob.data.uv_layers[0].data
        for i, (n, t) in pick.items():
            p = ob.data.polygons[i]
            z = p.normal.z
            q = chart_uv(n, t * (1.05 if z > .6 else .78 if z < -.6 else 1))
            for l in p.loop_indices:
                uv[l].uv = q
        return ob


def at(x, y, z, rz=0, rx=0, ry=0, s=1):
    return Matrix.Translation((x, y, z)) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Rotation(ry, 4, 'Y') @ Matrix.Rotation(rx, 4, 'X') @ Matrix.Scale(s, 4)


# ---------------------------------------------------------------- the building
FRONT, LEFT, RIGHT, BACK = ((1, 0, 0), (0, -1, 0)), ((0, -1, 0), (-1, 0, 0)), ((0, 1, 0), (1, 0, 0)), ((-1, 0, 0), (0, 1, 0))
PIER, RECESS = .70, .17


class Shop:
    """Sizes of one shop. w, depth, h: as in osb_level.shop(). hide: height below which a neighbour covers the left and right wall."""

    def __init__(self, name, w, depth, h, wall, paint, light, trim=STONE, side=None, hide=(0, 0), wins=4, seed=1, open=(0, 0), belt=-.02):
        self.name, self.X, self.D, self.H, self.wall, self.paint, self.light, self.trim = name, w / 2, depth, h, wall, paint, light, trim
        self.side, self.hide, self.seed = side or wall, hide, seed
        self.open = open                                                      # how much of a covered wall shows at the street and at the back
        self.belt = belt                                                      # where plinth and belt of the left wall begin
        self.base = None                                                      # another material for the ground floor
        self.winx = [-w / 2 + w * (i + .5) / wins for i in range(wins)]
        self.winz = GF + (h - GF) * .52
        self.W0, self.W1 = -w / 2 + PIER, w / 2 - PIER                         # the shop window between the piers
        self.roof = h + .04


def courses(b, x0, x1, y0, y1, z0, z1, m, step, bev=.03, hide=(1, 1)):
    n = max(1, round((x1 - x0) / step))
    L = (x1 - x0) / n
    for i in range(n):
        b.rbox((x0 + L * (i + .5), (y0 + y1) / 2, (z0 + z1) / 2), (L - .004, y1 - y0, z1 - z0), m, bev, hide=hide)


def drape(b, x0, x1, z0, z1, y, m, folds=4, deep=.035):
    """Curtain with soft folds."""
    n = folds * 2
    for i in range(n):
        xa, xb = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
        ya, yb = y + (deep if i % 2 else 0), y + (0 if i % 2 else deep)
        s = 1 if i % 2 else -1
        b.quad([(xa, ya, z0), (xb, yb, z0), (xb, yb, z1), (xa, ya, z1)], [V((s * .45 * (deep > 0), -1, 0))] * 4, m)


def upper_window(b, g, x, z, w, h, frame, lit, curtain, blind=False):
    """Window set back in the wall: sash, sill, curtains and a room behind the pane. Returns the hole it needs."""
    x0, x1, z0, z1, y = x - w / 2, x + w / 2, z - h / 2, z + h / 2, RECESS
    for s in (-1, 1):
        b.rbox((x + s * (w / 2 - .055), y - .06, z), (.11, .13, h), frame, .018, hide=(1, 1))
        b.rbox((x, y - .06, z + s * (h / 2 - .055)), (w - .2, .13, .11), frame, .018, hide=(1, 1))
    b.rbox((x, y - .05, z), (.07, .10, h - .2), frame, .014, hide=(1, 1))
    b.rbox((x, y - .05, z + h * .18), (w - .2, .10, .07), frame, .014, hide=(1, 1))
    b.quad([(x0, y + .14, z0), (x1, y + .14, z0), (x1, y + .14, z1), (x0, y + .14, z1)], (0, -1, 0), WINDOW if lit else "@dusk:.9")
    i0, i1, top = x0 + .10, x1 - .10, z1 - .09
    for a, c in ((i0, i0 + w * .24), (i1 - w * .24, i1)):
        drape(b, a, c, z0 + .06, top, y + .05, curtain)
    for k in range(3):                                                        # gathered along the top
        a = i0 + (i1 - i0) * k / 3
        L = (i1 - i0) / 3
        ps = [(a + L * j / 4, y + .03 - .02 * math.sin(math.pi * j / 4), top - .17 - .09 * math.sin(math.pi * j / 4)) for j in range(5)]
        for p, q in zip(ps, ps[1:]):
            b.quad([p, q, (q[0], q[1], top), (p[0], p[1], top)], (0, -1, .1), curtain + ":1.08")
    g.quad([(x0 + .1, y - .045, z0 + .1), (x1 - .1, y - .045, z0 + .1), (x1 - .1, y - .045, z1 - .1), (x0 + .1, y - .045, z1 - .1)], (0, -1, 0), "glass")
    return (x0, x1, z0, z1)


def reveal(b, hole, m):
    """The cut edges of the wall round a window."""
    x0, x1, z0, z1 = hole
    r = RECESS
    b.quad([(x0, 0, z0), (x0, r, z0), (x0, r, z1), (x0, 0, z1)], (1, 0, 0), m)
    b.quad([(x1, 0, z0), (x1, r, z0), (x1, r, z1), (x1, 0, z1)], (-1, 0, 0), m)
    b.quad([(x0, 0, z1), (x1, 0, z1), (x1, r, z1), (x0, r, z1)], (0, 0, -1), m)


def shell(b, g, s, lit, curtain, room, floor="deck", frame=None, planks=False, quoins=True):
    """Walls, upper windows, cornice, parapet, roof and the empty room behind the shop window."""
    X, D, H, frame = s.X, s.D, s.H, frame or s.paint
    top = H + .56
    # front above the shop window
    holes = [upper_window(b, g, x, s.winz, 1.92, 1.97, frame, i in lit, curtain[i % len(curtain)]) for i, x in enumerate(s.winx)]
    if planks:
        n = round((H - .15 - 3.95) / .24)
        b.wall((0, 0, 0), *FRONT, -X, X, 3.95, H - .15, s.wall, [3.95 + (H - 4.10) * i / n for i in range(n + 1)], 4.2, holes, "cc", "timber")
        b.panel((0, 0, 0), *FRONT, -X, X, H - .16, top, s.wall)
    else:
        b.panel((0, 0, 0), *FRONT, -X, X, 3.9, top, s.wall, holes)
    for q, x in zip(holes, s.winx):
        reveal(b, q, s.trim if not planks else "@" + s.paint)
        b.rbox((x, -.09, q[2] - .06), (2.24, .30, .12), s.trim, .025)          # sill, where the old one was
    # sides and back
    for sg, (U, N), cover in ((-1, LEFT, s.hide[0]), (1, RIGHT, s.hide[1])):
        u0, u1 = (-D, 0) if sg < 0 else (0, D)
        for z0, z1, m in ((0, 3.8, s.base or s.side), (3.8, top, s.side)):
            if z1 > cover:
                b.panel((sg * X, 0, 0), U, N, u0, u1, max(cover, z0), z1, m)
            if cover > z0:
                for a, e in ((0, s.open[0]), (D - s.open[1], D)):
                    if e > a:
                        b.panel((sg * X, 0, 0), U, N, *sorted((sg * a, sg * e)), z0, min(cover, z1), m)
        if not cover:
            y0 = s.belt if sg < 0 else -.02
            b.rbox((sg * (X + .02), (y0 + D + .02) / 2, .30), (.10, D + .02 - y0, .60), s.trim, .03, hide=(0, -sg))
            b.rbox((sg * (X + .02), (y0 + D + .02) / 2, 3.80), (.10, D + .02 - y0, .30), s.trim, .03, hide=(0, -sg))
    k = len(s.winx)
    zb = GF + (H - GF) * .5
    b.panel((0, D, 0), *BACK, -X, X, 0, 3.8, s.base or s.side)
    b.panel((0, D, 0), *BACK, -X, X, 3.8, top, s.side)
    for x in s.winx:
        for z, w, h, m in ((zb, 1.72, 1.72, "@dusk:.9"), (1.6, 1.6, 2.2, "@oak_dark")):
            b.rbox((x, D + .03, z), (w, .14, h), frame if z == zb else "@iron", .03, hide=(1, -1))
            b.slab((x, D + .10, z), (w - .24, .02, h - .24), m, "K")
            b.slab((x, D + .115, z), (.07, .03, h - .24), frame if z == zb else "@oak_dark:.7", "KLR")
        b.rbox((x, D + .10, zb - .94), (2.0, .26, .09), s.trim, .02, hide=(1, -1))
    # belt over the shop window, cornice and parapet: the sizes of the old shop
    courses(b, -X - .08, X + .08, -.21, .09, 3.63, 3.97, s.trim, 2.1)
    courses(b, -X - .15, X + .15, -.31, .11, H - .23, H + .03, s.trim, 2.0, .04)
    courses(b, -X - .15, X + .15, D - .11, D + .31, H - .23, H + .03, s.trim, 4.0, .04, (1, -1))
    n = round(2 * X / .52)
    for i in range(n):                                                        # teeth under the cornice
        b.slab((-X + 2 * X * (i + .5) / n, -.10, H - .31), (.20, .20, .17), s.trim, "FLRB")
    t = .30
    for O, (U, N), a, c in (((0, t, 0), BACK, -X + t, X - t), ((0, D - t, 0), FRONT, -X + t, X - t), ((-X + t, 0, 0), RIGHT, t, D - t), ((X - t, 0, 0), LEFT, -D + t, -t)):
        b.panel(O, U, N, a, c, H, top, s.side)
    for y0, y1 in ((-.06, .36), (D - .36, D + .06)):
        courses(b, -X - .07, X + .07, y0, y1, H + .55, H + .63, s.trim, 2.1, .02, None)
    m = round((D - .72) / 2.3)
    for sg in (-1, 1):
        for i in range(m):
            L = (D - .72) / m
            b.rbox((sg * (X - .15), .36 + L * (i + .5), H + .59), (.42, L - .004, .08), s.trim, .02)
    b.quad([(-X + t, t, s.roof), (X - t, t, s.roof), (X - t, D - t, s.roof), (-X + t, D - t, s.roof)], UP, "roof")
    if quoins:                                                                # stones up both corners
        z, i = 3.98, 0
        while z < H - .45:
            h = min(.44, H - .40 - z)
            for sg in (-1, 1):
                w = .62 if i % 2 else .40
                b.rbox((sg * (X - w / 2 + .03), .0, z + h / 2), (w, .09, h - .03), s.trim, .025, hide=(1, 1))
            z, i = z + h, i + 1
    # piers beside the shop window
    for sg in (-1, 1):
        x0, x1 = sorted((sg * X, sg * (X - PIER)))
        b.panel((0, 0, 0), *FRONT, x0, x1, 0, GF, s.base or s.wall)
        b.panel((sg * (X - PIER), 0, 0), *(RIGHT if sg < 0 else LEFT), *((0, .5) if sg < 0 else (-.5, 0)), 0, GF, s.base or s.wall)
        b.rbox(((x0 + x1) / 2, .01, .36), (PIER + .06, .16, .72), s.trim, .03, hide=(1, 1))
        b.rbox(((x0 + x1) / 2, .01, 3.30), (PIER + .06, .16, .26), s.trim, .03, hide=(1, 1))
    # the room
    x0, x1, y0, y1, z0, z1 = -X + .15, X - .15, .30, s.room, .18, 3.50
    b.quad([(x0, .1, z0), (x1, .1, z0), (x1, y1, z0), (x0, y1, z0)], UP, floor)
    b.quad([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], -UP, room)
    b.quad([(-X, .02, z1 + .03), (X, .02, z1 + .03), (X, D, z1 + .03), (-X, D, z1 + .03)], UP, room)   # keeps the sun out of the shop
    b.quad([(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)], (0, -1, 0), room)
    b.quad([(x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)], (1, 0, 0), room)
    b.quad([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], (-1, 0, 0), room)
    for a, e in ((x0, s.W0 + .05), (s.W1 - .05, x1)):
        b.quad([(a, .5, z0), (e, .5, z0), (e, .5, z1), (a, .5, z1)], (0, 1, 0), room)
    a, e = s.W0, s.W1                                                         # closes the slit between the head of the shop window and the ceiling
    b.quad([(a, y0, 3.36), (e, y0, 3.36), (e, y0, z1), (a, y0, z1)], (0, 1, 0), room)
    b.quad([(a, .20, 3.368), (e, .20, 3.368), (e, y0, 3.368), (a, y0, 3.368)], -UP, room)


def column(b, s, x, w, y=.10, d=.40):
    """Painted pilaster of the shop front: foot, shaft with a raised panel, head."""
    P, F = "@" + s.paint, "@" + s.light
    b.rbox((x, y, 1.80), (w, d, 3.30), P, .025)                               # with a back: one looks out past it from the room
    b.rbox((x, y - .03, .42), (w + .08, d, .62), P, .03)
    b.rbox((x, y - .03, 3.24), (w + .08, d, .20), P, .03)
    b.rbox((x, y - .03, 3.08), (w + .04, d, .05), "@brass", .015)
    b.rbox((x, y - d / 2 - .005, 1.88), (w * .55, .05, 2.10), F, .018, hide=(1, 1))


def bay(b, g, s, x0, x1, n, glaze=("glass",)):
    """One shop window between two pilasters: stone foot, panelled wall, sill, panes and a row of small panes over them."""
    P, F, y, L, m = "@" + s.paint, "@" + s.light, .12, x1 - x0, (x0 + x1) / 2
    b.rbox((m, .06, .21), (L, .30, .22), s.trim, .03)                          # both with a back: over a low display one sees them from the room
    b.rbox((m, .10, .47), (L, .20, .34), P, .012)
    for i in range(n):
        w = L / n
        b.rbox((x0 + w * (i + .5), .0, .47), (w - .22, .045, .20), F, .018, hide=(1, 1))
    b.rbox((m, .05, .69), (L, .36, .10), P, .03)
    b.rbox((m, y, 2.66), (L, .20, .13), P, .022)
    b.rbox((m, y, 3.30), (L, .20, .14), P, .022, hide=(2, 1))
    for i in range(1, n):
        b.rbox((x0 + L * i / n, y, 1.98), (.13, .19, 2.52), P, .024)
    for i in range(2 * n):
        if i % 2:
            b.rbox((x0 + L * (i + 0) / (2 * n), y, 2.98), (.07, .12, .52), P, .016)
    for a, c, k in ((.74, 2.60, n), (2.72, 3.24, 2 * n)):
        for i in range(k):
            u0, u1 = x0 + L * i / k, x0 + L * (i + 1) / k
            g.quad([(u0, y, a), (u1, y, a), (u1, y, c), (u0, y, c)], (0, -1, 0), glaze[i % len(glaze)] if k > n else "glass")


def entrance(b, g, s, x, leaf, w=1.24, back=.62, sign=True):
    """Door set back between slanted panes, with a canopy lamp's place, mat and handle. The front is 2 * half wide."""
    P, half = "@" + s.paint, w / 2 + .42
    y0, y1 = .12, .12 + back
    for sg in (-1, 1):
        a, c = V((x + sg * half, y0)), V((x + sg * (w / 2 + .10), y1))
        q, d = (a + c) / 2, c - a
        rz = math.atan2(d.y, d.x)
        for z, h in ((.42, .62), (2.66, .13), (3.30, .14)):
            b.rbox((q.x, q.y, z), (d.length, .10, h), P, .018, rz)
        n = V((-sg * abs(d.y), -abs(d.x), 0)).normalized()
        for z0, z1 in ((.72, 2.6), (2.72, 3.24)):
            g.quad([(a.x, a.y, z0), (c.x, c.y, z0), (c.x, c.y, z1), (a.x, a.y, z1)], n, "glass")
        b.rbox((x + sg * (w / 2 + .06), y1, 1.76), (.14, .16, 3.20), P, .022)
    b.quad([(x - half, y0 - .1, 3.36), (x + half, y0 - .1, 3.36), (x + half, y1, 3.36), (x - half, y1, 3.36)], -UP, "@" + s.light)
    b.rbox((x, y0, 3.35), (2 * half, .24, .10), P, .02)
    b.rbox((x, y1, 2.70), (w, .14, .13), P, .022)
    b.rbox((x, y1, 3.31), (w, .14, .12), P, .022)
    g.quad([(x - w / 2, y1, 2.76), (x + w / 2, y1, 2.76), (x + w / 2, y1, 3.26), (x - w / 2, y1, 3.26)], (0, -1, 0), "glass")
    b.rbox((x, (y0 + y1) / 2 - .10, .19), (2 * half, back + .34, .10), s.trim, .03)  # threshold
    b.slab((x, y0 + .22, .245), (1.0, .50, .03), "@slate", "FTLR")
    # the leaf: wide stiles, a tall pane, a panel below. A piece of its own, because it swings: its pivot is the hinge, on the right
    lo, hi, lw, y = .25, 2.63, w - .03, y1 + .02
    b = g = Q(1)
    for sg in (-1, 1):
        b.rbox((x + sg * (lw / 2 - .085), y, (lo + hi) / 2), (.17, .10, hi - lo), leaf, .02)
    b.rbox((x, y, hi - .09), (lw - .30, .09, .18), leaf, .02)
    b.rbox((x, y, lo + .38), (lw - .30, .09, .76), leaf, .02)
    b.rbox((x, y - .045, lo + .40), (lw - .56, .04, .48), leaf + ":1.1", .016, hide=(1, 1))
    g.quad([(x - lw / 2 + .1, y, lo + .7), (x + lw / 2 - .1, y, lo + .7), (x + lw / 2 - .1, y, hi - .1), (x - lw / 2 + .1, y, hi - .1)], (0, -1, 0), "glass")
    hx = x - lw / 2 + .10
    b.tube([(hx, y - .05, 1.10), (hx, y - .13, 1.14), (hx, y - .13, 1.56), (hx, y - .05, 1.60)], .020, "@brass", 6)
    b.rbox((x, y - .052, lo + .10), (lw - .10, .015, .14), "@brass", .004, hide=(1, 1))
    if sign:
        b.rbox((x, y - .06, 1.86), (.50, .03, .24), "@cream", .010, hide=(1, 1))
        b.text("OPEN", .16, (x, y - .075, 1.86), "@" + (s.light if s.paint == "white" else s.paint), .01, .006, 0, 2)
        for sg in (-1, 1):
            b.rod((x + sg * .18, y - .06, 1.98), (x, y - .06, 2.16), .006, "@iron", 4, caps=False)
        o = Q(1)                                                              # the same on its back: one also reads it from the room
        o.slab((0, .014, 0), (.48, .002, .22), "@cream", "F")
        o.text("OPEN", .16, (0, .013, 0), "@" + (s.light if s.paint == "white" else s.paint), .01, .006, 0, 2)
        b.merge(o, at(x, y - .031, 1.86, math.pi))
    door = Q(1)
    door.merge(b, at(-(x + lw / 2), -y, 0))
    s.door = door
    print("[note] hinge of %s: %.3f %.3f" % (s.name, x + lw / 2, y))


def sign_board(c, s, name, w, h, size, board, border, space=1.12):
    """Name over the awning, like the sign of the café: planks in a frame, thick letters that light up at night."""
    b = Q(40)
    b.rbox((0, -.03, 0), (w - .1, .06, h - .1), "@" + border + ":.7", .01, hide=(1, 1))
    for i in range(4):
        L = (h - .16) / 4
        b.rbox((0, -.065, -h / 2 + .08 + L * (i + .5)), (w - .16, .06, L - .004), "@%s:%s" % (board, (.92, 1.04, .97, 1.08)[i]), .014, hide=(1, 1))
    for sg in (-1, 1):
        b.rbox((0, -.085, sg * (h / 2 - .055)), (w, .17, .11), "@" + border, .026, hide=(1, 1))
        b.rbox((sg * (w / 2 - .055), -.085, 0), (.11, .17, h - .2), "@" + border, .026, hide=(1, 1))
        for t in (-1, 1):
            b.lathe([(.034, -.02, "@iron"), (.026, .016, "@iron"), (0, .022, "@iron")], 8, at(sg * (w / 2 - .055), -.17, t * (h / 2 - .055), 0, math.pi / 2))
    tw = b.text(name, size, (0, -.092, 0), SIGN, .07, .020, .013, 5, space)
    return b, tw


def bracket(b, out, low=-.02, top=.62):
    """Iron arm for a hanging sign; the wall is at y 0. low: where its two rods end, inside the sign."""
    m = "@iron"
    b.rbox((0, -.02, .02 + top * .3), (.10, .05, .46), m, .012, hide=(1, 1))
    b.rod((0, 0, .16), (0, -out - .10, .16), .026, m, 8)
    b.ball((0, -out - .12, .16), .045, "@brass", 8, 5)
    pts = [(0, -.04, .42), (0, -.24, .40), (0, -.48, .30), (0, -.62, .18)]
    b.tube(pts, .016, m, 6)
    for y in (-out * .28, -out * .86):
        b.rod((0, y, .15), (0, y, low), .010, m, 5, caps=False)


def flower_box(c, name, blooms, deep):
    """Window box that fits on a sill. Pivot: the wall, in the middle of the sill's top."""
    b = Q(41)
    w, d, h, y = 1.84, .30, .25, -.27
    b.rbox((0, y, h / 2), (w, d, h), "cedar", .028)
    b.rbox((0, y, h - .02), (w + .07, d + .06, .06), "@oak_light", .018)
    for sg in (-1, 1):
        b.rbox((sg * .72, y - d / 2 - .012, h / 2 - .01), (.07, .03, h), "@oak_dark", .010, hide=(1, 1))
    b.quad([(-w / 2 + .04, y - d / 2 + .04, h + .018), (w / 2 - .04, y - d / 2 + .04, h + .018), (w / 2 - .04, y + d / 2 - .04, h + .018), (-w / 2 + .04, y + d / 2 - .04, h + .018)], UP, "@walnut")
    n = 7
    for i in range(n):
        x = -w / 2 + .12 + (w - .24) * i / (n - 1)
        b.ball((x, y - .06 + .10 * (i % 2), h + .15 + .05 * (i % 2)), b.r.uniform(.11, .135), blooms[i % len(blooms)], 8, 5, .10)
    for i in range(30):                                                       # leaves over the rim and between the flowers
        x = -w / 2 + w * (i + .5) / 30
        front = i % 3
        o = V((b.r.uniform(-.5, .5), -1 if front else .7, (-.55, .25, .5)[front] if front else .6))
        L = b.r.uniform(.19, .27)
        b.leafy((x, y - (.12 if front else -.05), h + .02), o, UP + V((0, -.5, 0)), L, L * .62, "@" + ("leaf", "lime", "leaf", "leaf_deep")[i % 4], .3, .2, V((0, -.5, 1)))
    b.make(name, c)


# ---------------------------------------------------------------- books
SPINES = ["tomato", "sun", "blue", "leaf", "cream", "orange", "aqua", "wine", "sun", "navy_light", "rose", "teal_light", "paper", "red", "lime", "orange", "indigo", "green_light"]


def book_row(b, x0, x1, y, z, h, deep=.20, r=None):
    """Books on a shelf, backs to the front at y: chunky, in groups, some lying down, some leaning."""
    r = r or b.r
    x, last, low = x0 + .01, None, 0
    while x < x1 - .11:
        k = r.random()
        col = r.choice([q for q in SPINES if q != last])
        last = col
        if k < .10 and x1 - x > .40:                                          # a small pile
            zz, w = z, .36
            for i in range(r.randint(2, 4)):
                t = r.uniform(.075, .11)
                if zz + t > z + h * .95:
                    break
                ww = w - .03 * i
                b.slab((x + w / 2, y + deep / 2, zz + t / 2), (ww, deep, t - .006), "@" + r.choice(SPINES), "FTLR")
                zz += t
            x, low = x + w + .02, 0
            continue
        w, hh = min(r.uniform(.105, .175), x1 - x), h * r.uniform(.68, .93)
        if k > .94 and x1 - x > .34:                                          # one leans on its neighbour
            a = .20
            b.merge(_one(w, hh * .96, deep, col), at(x + w * .5 + .10, y + deep / 2, z + .012, 0, 0, -a))
            x, low = x + w + .17, 0
            continue
        for i in range(1 if k > .4 else r.randint(2, 3)):                      # volumes of one series
            if x + w > x1 + 1e-6:
                break
            b.slab((x + w / 2, y + deep / 2, z + hh / 2), (w - .006, deep, hh), "@%s:%.2f" % (col, r.choice((.92, 1, 1.08))), "FT" + ("L" if hh > low + .02 or i == 0 else "") + "R")
            if k > .62:
                q = "@" + ("sun" if col not in ("sun", "cream", "paper") else "tomato")
                zb = z + hh * .72
                b.quad([(x + .004, y - .003, zb), (x + w - .010, y - .003, zb), (x + w - .010, y - .003, zb + .035), (x + .004, y - .003, zb + .035)], (0, -1, 0), q)
            x, low = x + w, hh


def _one(w, h, d, col):
    o = Q(1)
    o.slab((0, 0, h / 2), (w - .006, d, h), "@" + col, "FTLR")
    return o


def lying(b, x, y, z, w, d, t, rz, col):
    """A closed book on its side: cover, pages and back. w along the spine."""
    o = Q(1)
    o.slab((0, 0, t / 2), (w - .03, d - .03, t - .02), "@paper", "KLR")
    for k in (.008, t - .008):
        o.rbox((0, 0, k), (w, d, .018), "@" + col, .005)
    o.rbox((0, -d / 2 + .010, t / 2), (w, .022, t), "@" + col, .006)
    b.merge(o, at(x, y, z, rz))


def cover(b, x, y, z, w, h, col, icon, rz=0, lean=.20, second="cream"):
    """A book that stands on show, its cover to the street with a large simple picture on it."""
    o, t = Q(1), .075
    o.rbox((0, 0, h / 2), (w, .02, h), "@" + col, .006)
    o.rbox((0, t, h / 2), (w, .02, h), "@" + col, .006)
    o.slab((.01, t / 2, h / 2), (w - .04, t - .02, h - .03), "@paper", "TRB")
    o.rbox((-w / 2 + .012, t / 2, h / 2), (.024, t + .02, h), "@%s:.85" % col, .008)
    y0, y1, u, zc = -.009, -.022, w * .5, h * .56
    if icon == "star":
        o.relief([(.0 + u * .62 * (1 if i % 2 == 0 else .45) * math.sin(-i * math.pi / 5), zc + u * .62 * (1 if i % 2 == 0 else .45) * math.cos(i * math.pi / 5)) for i in range(10)], y0, y1, "@" + second, .004)
    elif icon == "moon":
        p = [(u * .58 * math.cos(a), zc + u * .58 * math.sin(a)) for a in [math.pi * (.35 + 1.5 * i / 12) for i in range(13)]]
        q = [(u * .16 + u * .46 * math.cos(a), zc + u * .06 + u * .46 * math.sin(a)) for a in [math.pi * (1.72 - 1.24 * i / 10) for i in range(1, 10)]]
        o.relief(p + q, y0, y1, "@" + second, .004)
    elif icon == "peak":
        o.relief([(-u * .75, zc - u * .5), (u * .75, zc - u * .5), (u * .30, zc + u * .25), (u * .12, zc - u * .02), (-u * .18, zc + u * .62)], y0, y1, "@" + second, .004)
        o.relief([(-u * .40, zc + u * .20), (-u * .20, zc + u * .06), (-u * .02, zc + u * .24), (-u * .18, zc + u * .62)], y1, y1 - .008, "@white", .002)
    elif icon == "wave":
        for j in range(3):
            o.stroke([(-u * .62 + u * 1.24 * i / 8, zc + u * (.42 - .42 * j) + u * .12 * math.sin(i * math.pi / 2)) for i in range(9)], u * .17, y0, y1, "@" + second)
    elif icon == "tree":
        o.relief([(-u * .52, zc - u * .35), (u * .52, zc - u * .35), (0, zc + u * .75)], y0, y1, "@" + second, .004)
        o.relief([(-u * .10, zc - u * .62), (u * .10, zc - u * .62), (u * .10, zc - u * .33), (-u * .10, zc - u * .33)], y0, y1, "@oak_dark", .003)
    elif icon == "banana":
        p = [(u * .72 * math.cos(a), zc + u * .42 + u * .72 * math.sin(a)) for a in [math.pi * (1.08 + .80 * i / 9) for i in range(10)]]
        q = [(u * .40 * math.cos(a), zc + u * .56 + u * .50 * math.sin(a)) for a in [math.pi * (1.84 - .72 * i / 8) for i in range(9)]]
        o.relief(p + q, y0, y1, "@" + second, .004)
    o.slab((0, y0 - .004, h * .12), (w * .62, .006, h * .055), "@" + second, "F")
    b.merge(o, at(x, y, z, rz, -lean))


def open_book(b, xf, w=.62, h=.46, col="navy"):
    """Open book lying on the plane of xf, spine along its y."""
    o = Q(1)
    o.rbox((0, 0, .012), (w + .05, h + .04, .024), "@" + col, .008)
    n = 5
    for sg in (-1, 1):
        prof = [(w / 2 * i / n, .035 + .075 * math.sin(math.pi * min(1, .12 + i / n * .80)) ** .7) for i in range(n + 1)]
        for (xa, za), (xc, zc) in zip(prof, prof[1:]):
            nn = V((-(zc - za), 0, xc - xa)).normalized()
            o.quad([(sg * xa, -h / 2, za), (sg * xc, -h / 2, zc), (sg * xc, h / 2, zc), (sg * xa, h / 2, za)], (sg * nn.x, 0, nn.z), "@cream")
            for e in (-1, 1):
                o.quad([(sg * xa, e * h / 2, .02), (sg * xc, e * h / 2, .02), (sg * xc, e * h / 2, zc), (sg * xa, e * h / 2, za)], (0, e, 0), "@paper:.9")
        o.quad([(sg * w / 2, -h / 2, .02), (sg * w / 2, h / 2, .02), (sg * w / 2, h / 2, prof[-1][1]), (sg * w / 2, -h / 2, prof[-1][1])], (sg, 0, 0), "@paper:.9")
        for i in range(5):
            L = (.20, .22, .17, .22, .14)[i] * w / .62
            y = h * (.34 - .16 * i)
            o.slab((sg * w * .26, y, .122), (L, h * .05, .010), "@slate:.95" if i else "@tomato", "T")
    b.merge(o, xf)


def globe(b, x, y, z, r=.24):
    """Globe on a brass stand; land and sea are faces of one ball."""
    xf = at(x, y, z + r + .16, 0, 0, .41)
    f0 = len(b.f)
    b.ball((0, 0, 0), r, "@ocean", 16, 10, 0, True, xf)
    for i in range(f0, len(b.f)):
        p = xf.inverted() @ (sum((b.v[k] for k in b.f[i]), V((0, 0, 0))) / len(b.f[i])) / r
        if math.sin(p.x * 3.1 + 1) + math.sin(p.y * 3.7 + p.z * 2 + .6) + math.sin(p.z * 4.1 - p.x * 2.2) > .72:
            b.m[i] = b.mi("@leaf" if p.z < .5 else "@lime")
    b.ring((x, y, z + r + .16), (0, 1, 0), r + .035, .014, "@brass", 18, 5)
    b.lathe([(0, 0, "@oak_dark"), (.15, 0, "@oak_dark"), (.15, .03, "@oak_dark"), (.05, .06, "@brass"), (.022, .08, "@brass"), (.022, .14, "@brass"), (0, .15, "@brass")], 12, at(x, y, z))


def desk_lamp(b, x, y, z, rz=0, s=1.0, shade="green_light"):
    """Reading lamp: brass foot, glass shade, the bulb glows at night."""
    o = Q(1)
    o.lathe([(0, 0, "@brass"), (.11, 0, "@brass"), (.11, .025, "@brass"), (.025, .05, "@brass"), (.018, .07, "@brass"), (.018, .36, "@brass"), (0, .37, "@brass")], 10)
    n, L = 8, .21
    for i in range(n):
        a, c = math.pi * i / n, math.pi * (i + 1) / n
        p, q = (-.11 * math.cos(a) * 1.0, .30 + .13 * math.sin(a)), (-.11 * math.cos(c), .30 + .13 * math.sin(c))
        na, nc = V((0, -math.cos(a), math.sin(a))), V((0, -math.cos(c), math.sin(c)))
        o.quad([(-L, p[0], p[1]), (L, p[0], p[1]), (L, q[0], q[1]), (-L, q[0], q[1])], [na, na, nc, nc], "@" + shade)
        for sg in (-1, 1):
            o.quad([(sg * L, 0, .30), (sg * L, p[0], p[1]), (sg * L, q[0], q[1])], (sg, 0, 0), "@" + shade)
    o.quad([(-L + .01, -.10, .302), (L - .01, -.10, .302), (L - .01, .10, .302), (-L + .01, .10, .302)], -UP, LAMP)
    o.rod((-L * .7, 0, .285), (L * .7, 0, .285), .030, LAMP, 8, .008)
    b.merge(o, at(x, y, z, rz, 0, 0, s))


def pendant(b, x, y, z, top=3.5, r=.17, cap="@brass"):
    """Opal globe on a rod."""
    b.rod((x, y, z + r), (x, y, top), .011, "@iron", 5, caps=False)
    b.lathe([(r * .62, r * .74, cap), (r * .50, r * 1.05, cap), (.03, r * 1.25, cap), (0, r * 1.3, cap)], 12, at(x, y, z))
    b.ball((x, y, z), r, LAMP, 12, 8)


def bookcase(w, h=2.95, seed=1, rows=5, deep=.30):
    """Full bookcase w wide; pivot at the middle of its front on the floor, it faces -y."""
    b = Q(seed)
    b.quad([(-w / 2, deep - .02, 0), (w / 2, deep - .02, 0), (w / 2, deep - .02, h), (-w / 2, deep - .02, h)], (0, -1, 0), "@oak_dark:.86")
    for sg in (-1, 1):
        b.rbox((sg * (w / 2 - .035), deep / 2, h / 2), (.07, deep, h), "@oak", .012, hide=(1, 1))
    b.rbox((0, deep / 2 - .02, h + .03), (w + .08, deep + .06, .12), "@oak_light", .025, hide=(1, 1))
    b.rbox((0, deep / 2, .09), (w - .1, deep, .18), "@oak_dark", .012, hide=(1, 1))
    H = (h - .20) / rows
    for i in range(rows):
        z = .18 + H * i
        b.slab((0, deep / 2, z + .02), (w - .12, deep - .01, .045), "@oak", "FTB")
        book_row(b, -w / 2 + .08, w / 2 - .08, .045, z + .045, H - .06)
    return b


def armchair(b, x, y, z, rz, m="@teal_light", legs="@oak_dark"):
    o = Q(1)
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.rod((sx * .30, sy * .28, 0), (sx * .28, sy * .26, .18), .025, legs, 6)
        o.soft((sx * .37, -.02, .42), (.18, .74, .44), .08, m)
    o.soft((0, -.04, .34), (.62, .70, .26), .07, m + ":.95")
    o.soft((0, -.08, .47), (.58, .62, .16), .07, m + ":1.08")
    o.soft((0, .30, .70), (.74, .22, .72), .10, m, Matrix.Rotation(-.16, 3, 'X'))
    o.soft((.05, .13, .66), (.36, .14, .32), .06, "@sun", Matrix.Rotation(-.22, 3, 'X'))
    b.merge(o, at(x, y, z, rz))


def rug(b, x, y, w, d, m, edge, z=.186):
    ring = lambda k: [(x - w / 2 + k, y - d / 2 + k, z), (x + w / 2 - k, y - d / 2 + k, z), (x + w / 2 - k, y + d / 2 - k, z), (x - w / 2 + k, y + d / 2 - k, z)]
    for k0, k1, c in ((0, .12, edge), (.12, .26, m), (.26, .32, edge)):         # frames side by side: nothing lies on anything
        p, q = ring(k0), ring(k1)
        for i in range(4):
            j = (i + 1) % 4
            b.quad([p[i], p[j], q[j], q[i]], UP, c)
    b.quad(ring(.32), UP, m)


# ---------------------------------------------------------------- bookstore
def bookstore(c):
    s = Shop("Books", 16, 14, 8.8, "brick", "navy", "navy_light", hide=(7.8, 0), seed=12)
    s.room = 5.2
    b, g = Q(51), Q(52)
    shell(b, g, s, (1, 3), ("@tomato", "@cream"), "warm_wall", frame="@navy")
    X, H = s.X, s.H
    for x in s.winx:                                                          # flat brick arch with a keystone over every window
        z = s.winz + .985
        for i in range(9):
            if i != 4:
                k = (i - 4) / 4
                b.rbox((x + k * 1.06, -.015, z + .13), (.215, .07, .30), "@brick_red:%s" % (.94 if i % 2 else 1.08), .012, 0, 0, -k * .16, hide=(1, 1))
        b.rbox((x, -.03, z + .16), (.25, .13, .40), STONE, .025, hide=(1, 1))
    r = random.Random(5)
    done = set()
    for _ in range(70):                                                       # single bricks that stand out, on the joints of the texture
        row, k = r.randint(34, 70), r.randint(-25, 24)
        x, z = k * .3 + (.15 if row % 2 == 0 else 0) + (.15 if row % 2 else .0), (row + .5) * .12
        x = k * .3 + (.15 if row % 2 == 0 else 0)
        if (row, k) in done or abs(x) > X - .8 or z > H - .5 or any(abs(x - q) < 1.4 and abs(z - s.winz) < 1.5 for q in s.winx) or (abs(x) < 3.2 and z < 5.3):
            continue
        done.add((row, k))
        b.rbox((x, 0, z), (.28, .06, .104), "@brick:%s" % r.choice((.84, .96, 1.10)), .012, hide=(1, 1))
    dx = 2.35
    half = 1.04
    ends = (s.W0, dx - half, dx + half, s.W1)
    for x, w in ((ends[0] + .19, .38), (ends[1] - .15, .30), (ends[2] + .15, .30), (ends[3] - .19, .38)):
        column(b, s, x, w)
    bay(b, g, s, ends[0] + .38, ends[1] - .30, 4)
    bay(b, g, s, ends[2] + .30, ends[3] - .38, 2)
    entrance(b, g, s, dx, "@red")
    s.door.make("Shop_Books_Door", c)
    b.rbox(((s.W0 + s.W1) / 2, .08, 3.50), (s.W1 - s.W0, .34, .26), "@navy", .03, hide=(1, 1))
    b.rbox(((s.W0 + s.W1) / 2, -.09, 3.42), (s.W1 - s.W0, .05, .05), "@brass", .014, hide=(1, 1))
    for x in (-X + .35, X - .35):                                             # lanterns on the piers
        lantern(b, x, 0, 2.42)
    b.make("Shop_Books_House", c)

    i = Q(53)
    # display: a step of oak behind the glass, books as large shapes
    for x0, x1 in ((s.W0 + .34, dx - half - .34), (dx + half + .34, s.W1 - .34)):
        m, L = (x0 + x1) / 2, x1 - x0
        i.rbox((m, .70, .60), (L, .84, .12), "@oak", .02)
        i.slab((m, 1.10, .36), (L, .03, .40), "@oak_dark", "K")
        i.rbox((m, .93, .76), (L - .1, .34, .22), "@oak_light", .02)
    show = [(-6.75, "tomato", "banana", "sun", .50, .68), (-5.55, "aqua", "wave", "white", .46, .62), (-3.75, "indigo", "moon", "sun", .52, .72), (-2.55, "leaf", "peak", "cream", .48, .64),
            (-.55, "orange", "tree", "leaf_deep", .50, .68), (.50, "sky", "star", "white", .44, .60), (4.35, "violet", "star", "sun", .48, .66), (6.35, "sun", "wave", "blue", .48, .66)]
    for k, (x, col, icon, sec, w, h) in enumerate(show):
        cover(i, x, .84, .87, w, h, col, icon, (-.16, .14)[k % 2], .20, sec)
    for x, y, piles in ((-6.15, .52, 4), (-3.15, .50, 5), (-.02, .54, 4), (5.35, .52, 5)):
        z = .66
        for k in range(piles):
            t = i.r.uniform(.07, .10)
            lying(i, x + i.r.uniform(-.03, .03), y, z, .46 - .03 * k, .32 - .015 * k, t, i.r.uniform(-.25, .25), SPINES[(k * 5 + int(x * 3)) % len(SPINES)])
            z += t
    globe(i, -4.65, .66, .87, .25)
    i.rbox((-1.55, .74, .92), (.60, .30, .10), "@oak_dark", .02)
    open_book(i, at(-1.55, .66, .90, 0, .62), .70, .50, "wine")
    desk_lamp(i, .95 - .05, .52, .66, .3, 1.15)
    desk_lamp(i, 5.35, .92, .87, -.2, 1.25, "tomato")
    # bookcases along the back and both sides
    y1 = s.room
    for k, x in enumerate((-6.55, -4.10, -1.65, .80)):
        i.merge(bookcase(2.36, 2.95, 60 + k), at(x, y1 - .31, .18))
    for k, y in enumerate((1.95, 3.75)):
        i.merge(bookcase(1.72, 2.95, 70 + k), at(-X + .15 + .31, y, .18, math.pi / 2))
        i.merge(bookcase(1.72, 2.95, 80 + k), at(X - .15 - .31, y, .18, -math.pi / 2))
    # ladder on a brass rail
    i.rod((-7.6, y1 - .40, 2.72), (2.0, y1 - .40, 2.72), .022, "@brass", 6)
    a, e = V((-2.9, y1 - 1.05, .20)), V((-2.9, y1 - .42, 2.80))
    for sg in (-1, 1):
        o = V((sg * .24, 0, 0))
        d = e - a
        i.rbox((a + e) / 2 + o, (.055, .08, d.length), "@oak_light", .014, 0, -math.atan2(d.y, d.z))
        i.rod(a + o + V((-.03, 0, -.01)), a + o + V((.03, 0, -.01)), .05, "@iron", 8)
    for k in range(8):
        p = a.lerp(e, (k + .8) / 8.4)
        i.rbox(p, (.46, .085, .03), "@oak", .008)
    # low cases in the room, ends to the window
    for x, sd in ((-4.9, 91), (-1.4, 92)):
        for sg in (-1, 1):
            i.merge(bookcase(1.5, .98, sd + sg * 4, 2, .24), at(x + sg * .25, 2.65, .18, sg * math.pi / 2))
        i.rbox((x, 2.65, 1.25), (.62, 1.62, .06), "@oak_light", .016)
        i.rbox((x, 1.86, .70), (.50, .05, 1.02), "@oak", .012)
        cover(i, x, 1.98, 1.28, .34, .46, ("rose", "blue")[x > -2], ("star", "tree")[x > -2], 0, .2, ("cream", "lime")[x > -2])
        z = 1.28
        for k in range(3):
            lying(i, x, 2.75, z, .42 - .03 * k, .30, .075, .3 * k, ("teal", "orange", "cream")[k])
            z += .075
    # counter with a till, on the right at the back
    i.rbox((4.75, 3.55, .68), (3.2, .62, 1.0), "@oak", .025)
    for k in range(4):
        i.rbox((3.55 + .80 * k, 3.23, .68), (.66, .04, .72), "@oak_light", .016, hide=(1, 1))
    i.rbox((4.75, 3.53, 1.22), (3.4, .78, .08), "@walnut", .022)
    i.rbox((5.7, 3.55, 1.36), (.42, .36, .20), "@red", .04)
    i.rbox((5.7, 3.63, 1.58), (.38, .10, .28), "@red_light", .03, 0, -.25)
    i.slab((5.7, 3.56, 1.60), (.28, .02, .16), "@mint", "F", 0, -.25)
    z = 1.26
    for k in range(5):
        lying(i, 5.05, 3.5, z, .40 - .02 * k, .29, .075, .2 * k - .3, SPINES[k * 3 % 17])
        z += .075
    i.merge(bookcase(3.1, 2.35, 88, 4), at(4.75, y1 - .31, .18))
    # reading corner by the window
    rug(i, 5.4, 2.2, 2.5, 1.7, "@rug", "@sun")
    armchair(i, 5.95, 2.45, .19, .75)
    i.lathe([(0, 0, "@iron"), (.17, 0, "@iron"), (.17, .03, "@iron"), (.02, .05, "@brass"), (.02, 1.42, "@brass"), (0, 1.43, "@brass")], 10, at(6.75, 2.85, .19))
    i.lathe([(.13, 1.72, "@sun"), (.24, 1.36, LAMP), (0, 1.40, LAMP)][::-1], 12, at(6.75, 2.85, .19))
    i.lathe([(0, .47, "@oak"), (.24, .47, "@oak"), (.24, .51, "@oak"), (0, .51, "@oak")], 12, at(4.95, 2.05, .19))
    i.rod((4.95, 2.05, .19), (4.95, 2.05, .68), .03, "@oak_dark", 6)
    lying(i, 4.95, 2.05, .70, .30, .22, .06, .5, "blue")
    for x, y in ((-6.2, 1.75), (-3.2, 1.75), (-.1, 1.75), (2.4, 2.4), (5.0, 1.75), (-4.7, 3.7), (-1.5, 3.7), (4.8, 3.6)):
        pendant(i, x, y, 2.82)
    for y in (1.5, 3.2):
        i.rbox((0, y, 3.42), (2 * X - .3, .18, .16), "@oak_dark", .02, hide=(2, 1))
    i.make("Shop_Books_Inside", c)
    g.make("Shop_Books_Glass", c)

    b, tw = sign_board(c, s, "BOOKS", 6.0, 1.22, .98, "navy", "oak_light")
    for sg in (-1, 1):                                                        # an open book on both sides of the name
        open_book(b, at(sg * (tw / 2 + .55), -.095, -.02, 0, math.pi / 2), .58, .40, "red")
    b.make("Shop_Books_Sign", c)

    b = Q(55)                                                                 # hanging sign: a thick open book seen from both sides
    bracket(b, 1.15, -.20)
    yc, zc = -.66, -.40
    for sg in (-1, 1):
        o = Q(1)
        page = [(.0, -.30), (.14, -.24), (.30, -.23), (.47, -.29), (.47, .20), (.30, .27), (.14, .26), (.0, .19)]
        for k in (-1, 1):
            q = [(k * x, z) for x, z in page]
            q = q if k > 0 else q[::-1]
            o.relief(q, 0, -.085, "@cream" if k > 0 else "@paper", .015)
            cov = [(-.02 * k, -.36), (k * .53, -.35), (k * .53, .16), (-.02 * k, .14)]
            o.relief(cov if k > 0 else cov[::-1], 0, -.045, "@navy", .012)
            for j in range(4):
                o.stroke([(k * .10, .14 - .10 * j), (k * .25, .16 - .10 * j), (k * (.39 if j < 3 else .30), .12 - .10 * j)], .030, -.084, -.094, "@slate" if j else "@tomato")
        o.rbox((0, -.06, -.06), (.035, .06, .50), "@navy", .010, hide=(1, 1))
        o.relief([(.20, -.23), (.28, -.23), (.28, -.52), (.24, -.46), (.20, -.52)], 0, -.095, "@tomato", .006)
        b.merge(o, at(0, yc, zc, sg * math.pi / 2))
    b.make("Shop_Books_Blade", c)

    # cart with cheap books for the pavement
    b = Q(56)
    L, W = 1.36, .46
    for sg in (-1, 1):
        b.rbox((sg * (L / 2 - .03), 0, .74), (.06, W, .82), "@red", .016)
        for y in (-.16, .16):
            b.ring((sg * (L / 2 - .16), y, .15), (0, 1, 0), .115, .026, "@iron", 12, 5)
            b.rod((sg * (L / 2 - .16), y - .02, .15), (sg * (L / 2 - .16), y + .02, .15), .04, "@brass", 6)
        b.rbox((sg * (L / 2 - .16), 0, .28), (.08, .30, .20), "@red", .014)
    b.rod((-L / 2 - .02, .0, 1.20), (L / 2 + .02, 0, 1.20), .024, "@brass", 8)
    b.rbox((0, .20, .74), (L - .08, .03, .80), "@red:.85", .01)
    for k, z in enumerate((.38, .76)):
        o = Q(57 + k)
        o.rbox((0, 0, -.02), (L - .10, .34, .04), "@oak_light", .010)
        o.rbox((0, -.17, .03), (L - .10, .025, .09), "@oak", .008)
        book_row(o, -L / 2 + .09, L / 2 - .09, -.13, 0, .33, .22)
        b.merge(o, at(0, -.03, z, 0, -.24))
    b.rbox((0, -.20, 1.31), (.62, .03, .26), "@slate", .010, 0, -.12)
    b.text("SALE", .19, (0, -.215, 1.31), "@sun", .012, .006, 0, 2)
    for sg in (-1, 1):
        b.rod((sg * .24, -.192, .81), (sg * .24, -.207, 1.27), .012, "@iron", 5)     # from the lip of the upper shelf
    b.make("Shop_Books_Cart", c)
    k = Q()
    k.hull((0, 0, .62), (L, W, 1.24), STONE)
    k.make("COL_Shop_Books_Cart", c)


# ---------------------------------------------------------------- the front of the other three shops
def front(b, g, s, dx, n1, n2, leaf, half=1.04):
    """Pilasters, two shop windows, the door set back between them, and the band under the awning."""
    ends = (s.W0, dx - half, dx + half, s.W1)
    for x, w in ((ends[0] + .19, .38), (ends[1] - .15, .30), (ends[2] + .15, .30), (ends[3] - .19, .38)):
        column(b, s, x, w)
    bay(b, g, s, ends[0] + .38, ends[1] - .30, n1)
    bay(b, g, s, ends[2] + .30, ends[3] - .38, n2)
    entrance(b, g, s, dx, leaf)
    b.rbox(((s.W0 + s.W1) / 2, .08, 3.50), (s.W1 - s.W0, .34, .26), "@" + s.paint, .03, hide=(1, 1))
    b.rbox(((s.W0 + s.W1) / 2, -.09, 3.42), (s.W1 - s.W0, .05, .05), "@brass", .014, hide=(1, 1))
    for sg in (-1, 1):
        if not s.hide[sg > 0]:                                                # one lamp is enough where two shops meet
            lantern(b, sg * (s.X - .35), 0, 2.42)
    return (ends[0] + .40, ends[1] - .32), (ends[2] + .32, ends[3] - .40)


def steps(i, x0, x1, tops, m="@oak", face="@oak_dark", y=.30, d=.42):
    """Display steps behind the glass, the lowest in front."""
    for k, z in enumerate(tops):
        yy = y + d * (k + .5)
        i.rbox(((x0 + x1) / 2, yy, (z + .30) / 2), (x1 - x0, d, z - .30), m if k % 2 == 0 else "@oak_light", .018)
    i.slab(((x0 + x1) / 2, y + d * len(tops) + .01, .5), (x1 - x0, .02, .6), face, "K")


def counter(i, x, y, L, front_m="@oak_light", body="@oak", top="@walnut", till=None):
    i.rbox((x, y, .68), (L, .62, 1.0), body, .025)
    n = max(2, round(L / .8))
    for k in range(n):
        i.rbox((x - L / 2 + L * (k + .5) / n, y - .32, .68), (L / n - .14, .04, .72), front_m, .016, hide=(1, 1))
    i.rbox((x, y - .02, 1.22), (L + .2, .78, .08), top, .022)
    if till is not None:
        i.rbox((x + till, y, 1.36), (.42, .36, .20), "@red", .04)
        i.rbox((x + till, y + .08, 1.58), (.38, .10, .28), "@red_light", .03, 0, -.25)
        i.slab((x + till, y + .01, 1.60), (.28, .02, .16), "@mint", "F", 0, -.25)


def shelf(i, x0, x1, y, z, d=.32, m="@oak"):
    """Wall shelf on iron brackets; y is the wall."""
    i.rbox(((x0 + x1) / 2, y - d / 2, z), (x1 - x0, d, .055), m, .012)
    for x in (x0 + .25, (x0 + x1) / 2, x1 - .25):
        i.slab((x, y - d * .35, z - .09), (.04, d * .7, .12), "@iron", "FLRB")


def beams(i, s, m="@oak_dark", ys=(1.5, 3.2)):
    for y in ys:
        i.rbox((0, y, 3.42), (2 * s.X - .3, .18, .16), m, .02, hide=(2, 1))


# ---------------------------------------------------------------- outfitter
def jacket(b, x, y, z, m, trim, rz=0, s=1.0, hood=False, stand=True):
    """Padded jacket on a stand. z is the foot of the stand."""
    o = Q(1)
    lift = 0
    if stand:
        o.lathe([(0, 0, "@iron"), (.17, 0, "@iron"), (.17, .025, "@iron"), (.02, .04, "@iron"), (.02, .40, "@iron"), (0, .41, "@iron")], 10)
        lift = .36
    for k, (w, h) in enumerate(((.46, .20), (.47, .20), (.50, .20), (.46, .16))):   # quilted rings, wider at the chest
        o.soft((0, 0, lift + .10 + .175 * k), (w, .30 - .01 * k, h), .075, m if k % 2 == 0 else m + ":1.07", None, 2)
    for sg in (-1, 1):
        o.tube([(sg * .21, 0, lift + .66), (sg * .32, -.01, lift + .52), (sg * .36, -.05, lift + .30), (sg * .35, -.09, lift + .12)], (.085, .085, .078, .070), m, 8)
        o.tube([(sg * .35, -.09, lift + .125), (sg * .348, -.095, lift + .08)], .076, trim, 8)
        o.rbox((sg * .13, -.150, lift + .20), (.13, .03, .10), trim, .010)
    o.rbox((0, -.150, lift + .37), (.030, .03, .66), trim, .008)
    o.tube([(0, .0, lift + .70), (0, .0, lift + .80)], (.13, .115), trim, 10)
    if hood:
        o.soft((0, .09, lift + .80), (.30, .22, .24), .10, m)
    else:
        o.ball((0, 0, lift + .88), (.10, .11, .13), "@oak_light", 8, 6)
        o.ball((0, 0, lift + .96), (.125, .135, .09), trim, 10, 5)
        o.lathe([(.12, 0, trim), (.137, .0, trim), (.137, .045, trim), (.12, .045, trim)], 10, at(0, 0, lift + .925))
    b.merge(o, at(x, y, z, rz, 0, 0, s))


def backpack(b, x, y, z, m, flap, rz=0, s=1.0):
    """Hiking pack with a rolled mat on top."""
    o = Q(1)
    o.soft((0, 0, .27), (.42, .26, .52), .09, m)
    o.soft((0, -.13, .18), (.30, .14, .26), .05, m + ":1.08")
    o.rbox((0, -.205, .24), (.24, .02, .035), flap, .006)
    o.soft((0, -.02, .53), (.44, .32, .14), .06, flap)
    for sg in (-1, 1):
        o.soft((sg * .23, -.01, .19), (.11, .19, .24), .045, flap)
        o.rbox((sg * .10, -.185, .44), (.035, .02, .20), "@oak_dark", .006)
        o.tube([(sg * .13, .12, .48), (sg * .15, .22, .36), (sg * .15, .20, .16), (sg * .13, .12, .08)], .022, "@oak_dark", 6)
    o.rod((-.25, .0, .66), (.25, 0, .66), .075, "@sun", 10, .012)
    for sg in (-1, 1):
        o.rod((sg * .13 - .015, 0, .66), (sg * .13 + .015, 0, .66), .081, "@oak_dark", 10, .004)
    b.merge(o, at(x, y, z, rz, 0, 0, s))


def boots(b, x, y, z, m, sole="@cream", rz=0, s=1.0, laces=True):
    o = Q(1)
    for sg in (-1, 1):
        u = sg * .085
        o.slab((u, -.03, .025), (.130, .35, .05), sole, "FTLRK")
        o.soft((u, -.10, .085), (.12, .20, .11), .05, m)
        o.soft((u, .055, .165), (.125, .16, .27), .05, m)
        o.tube([(u, .055, .28), (u, .055, .325)], .067, "@cream", 8)
        for k in range(3 if laces else 0):
            o.slab((u, -.030 - .012 * k, .235 - .045 * k), (.075, .024, .016), "@sun", "FT")
    b.merge(o, at(x, y, z, rz, 0, 0, s))


def paddle(b, xf, m="@sun", L=1.75, both=False):
    """Paddle along z, its blade at the foot."""
    o = Q(1)
    o.rod((0, 0, .30), (0, 0, L), .022, "@oak_light", 7)
    for flip in ((False, True) if both else (False,)):
        pts = [(-.03, .52), (-.095, .36), (-.105, .12), (-.06, .01), (.06, .01), (.105, .12), (.095, .36), (.03, .52)]
        r = Q(1)
        r.relief(pts, .0, -.016, m, .008)
        o.merge(r, at(0, 0, L + .3 if flip else 0, 0, math.pi if flip else 0))
        r = Q(1)
        r.relief(pts, .0, -.016, m, .008)
        o.merge(r, at(0, 0, L + .3 if flip else 0, math.pi, math.pi if flip else 0))
        o.rbox((0, 0, L + .3 - .16 if flip else .16), (.195, .036, .05), "@white", .006)
    if not both:
        o.rod((-.07, 0, L), (.07, 0, L), .024, "@oak_dark", 7)
    b.merge(o, xf)


def tent(b, x, y, z, w=1.5, d=1.3, h=1.12, m="@orange", rz=0):
    """Ridge tent with the door tied open and a light inside."""
    o = Q(1)
    A, D, C = V((-w / 2, 0, 0)), V((w / 2, 0, 0)), V((0, 0, h))
    dv = V((0, d, 0))
    for p, q, n in ((A, C, (-h, 0, w / 2)), (C, D, (h, 0, w / 2))):
        o.quad([p, q, q + dv, p + dv], n, m)
        o.quad([p, q, q + dv, p + dv], V(n) * -1, LAMP)                        # the cloth glows from inside
    o.quad([A + dv, D + dv, C + dv], (0, 1, 0), m + ":.9")
    o.quad([A + dv * .97, D + dv * .97, C + dv * .97], (0, -1, 0), LAMP)
    for sg in (-1, 1):                                                        # door leaves
        e = V((sg * w / 2, 0, 0))
        o.quad([e, C, C + V((sg * .02, -.01, -.30)), V((sg * w * .27, -.01, 0))], (0, -1, 0), "@sun")
        o.rod(e + V((0, -.012, 0)), C + V((0, -.012, 0)), .022, "@cream", 6)
        o.rod(e + V((0, d, 0)), C + V((0, d, 0)), .018, "@cream", 6, caps=False)
    o.rod(C + V((0, -.08, 0)), C + dv, .022, "@cream", 6)
    o.soft((0, d * .45, .07), (.50, .90, .12), .05, "@blue")
    o.soft((0, d * .75, .14), (.36, .20, .12), .05, "@white")
    b.merge(o, at(x, y, z, rz))


def camp_lamp(b, x, y, z, s=1.0, m="@green_light"):
    """Storm lantern."""
    b.lathe([(0, 0, m), (.085, 0, m), (.085, .05, m), (.055, .07, LAMP), (.070, .12, LAMP), (.055, .20, m), (.065, .21, m), (.03, .27, m), (0, .28, m)], 10, at(x, y, z, 0, 0, 0, s))
    b.ring((x, y, z + .25 * s), (0, 1, 0), .085 * s, .008 * s, "@iron", 12, 4)


def peaks(b, W, H, y0, y1, night=False):
    """Mountains, pines and a sun in relief: the badge of the outfitter. Centred, W x H."""
    b.relief([(-W * .48, -H * .30), (W * .48, -H * .30), (W * .22, H * .16), (W * .10, H * .02), (-W * .10, H * .40), (-W * .28, H * .08)], y0, y1, "@slate:1.1", .008)
    b.relief([(-W * .215, H * .195), (-W * .13, H * .12), (-W * .08, H * .20), (-W * .01, H * .13), (.018 * W, H * .185), (-W * .10, H * .40)], y1, y1 - .012, "@white", .004)
    b.relief([(W * .15, H * .072), (W * .22, H * .035), (W * .272, H * .07), (W * .22, H * .16)], y1, y1 - .012, "@white", .004)
    for x, h in ((-W * .36, .34), (-W * .23, .26), (W * .12, .24), (W * .34, .36)):
        for k in range(2):
            z = -H * .32 + H * h * .32 * k
            b.relief([(x - W * (.085 - .02 * k), z), (x + W * (.085 - .02 * k), z), (x, z + H * h * .70)], y1 - .004, y1 - .022 - .006 * k, "@leaf" if k else "@leaf_deep", .004)


def folded(i, x0, x1, y, z, r, d=.26):
    """Folded clothes on a shelf, in piles."""
    x = x0
    while x + .34 < x1:
        zz = z
        c = r.choice(("orange", "sun", "aqua", "leaf", "tomato", "blue", "cream", "violet"))
        for k in range(r.randint(3, 5)):
            i.slab((x + .17, y, zz + .034), (.31 - r.uniform(0, .02), d, .060), "@%s:%s" % (c, (1.04, .86)[k % 2]), "FTLR")
            zz += .066
        x += .41


def outfitter(c):
    s = Shop("Outfitter", 17, 16, 8.2, "cedar", "green", "green_light", hide=(0, 8.2), seed=13, open=(.9, 1.3), belt=1.14)     # the trellis stands at y .1 to 1.1
    s.room, s.base = 5.2, STONE
    b, g = Q(151), Q(152)
    shell(b, g, s, (0, 2), ("@sun", "@cream"), "warm_wall", frame="@green", planks=True, quoins=False)
    for x in s.winx:                                                          # board over every window, posts at the corners
        b.rbox((x, -.04, s.winz + 1.09), (2.26, .13, .20), "@green", .025, hide=(1, 1))
        for sg in (-1, 1):                                                    # shutters with a cut-out pine
            b.rbox((x + sg * 1.22, -.035, s.winz), (.44, .08, 1.95), "@green_light", .018, hide=(1, 1))
            for z in (-.62, .62):
                b.rbox((x + sg * 1.22, -.085, s.winz + z), (.36, .03, .12), "@green", .010, hide=(1, 1))
            b.relief([(x + sg * 1.22 - .13, s.winz - .22), (x + sg * 1.22 + .13, s.winz - .22), (x + sg * 1.22, s.winz + .28)], -.07, -.09, "@sun", .006)
    for sg in (-1, 1):
        b.rbox((sg * (s.X - .13), -.02, 6.0), (.30, .14, 4.0), "@oak_dark", .03, hide=(1, 1))
    L, R = front(b, g, s, 1.2, 4, 3, "@orange")
    s.door.make("Shop_Outfitter_Door", c)
    b.make("Shop_Outfitter_House", c)

    i, r = Q(153), random.Random(8)
    steps(i, L[0], L[1], (.66, .92))
    i.rbox(((R[0] + R[1]) / 2, 1.05, .255), (R[1] - R[0], 1.5, .17), "@oak", .018)     # the camp: low enough to walk onto (StepHeight .20)
    for k, (x, m, t, hood) in enumerate(((-6.55, "@orange", "@slate", False), (-4.55, "@sun", "@blue", True), (-2.55, "@tomato", "@cream", False), (-.72, "@aqua", "@sun", True))):
        jacket(i, x, .88, .92, m, t, (-.12, .10)[k % 2], 1.12, hood)
    for x, m, f, z in ((-5.55, "@green_light", "@orange", .92), (-3.55, "@blue", "@sun", .92), (-1.65, "@violet", "@lime", .92)):
        backpack(i, x, .90, z, m, f, .15, 1.10)
    for k, x in enumerate((-7.05, -5.95, -5.05, -4.0, -3.05, -2.05, -1.15)):
        boots(i, x, .52, .66, ("@oak_dark", "@orange", "@wine", "@denim")[k % 4], ("@cream", "@sun")[k % 2], (.35, -.3, .2)[k % 3], 1.05)
    # a small camp in the right window
    i.quad([(R[0], .30, .345), (R[1], .30, .345), (R[1], 1.80, .345), (R[0], 1.80, .345)], UP, "@leaf")
    tent(i, 5.35, .55, .35, 1.95, 1.15, 1.45, "@orange", .10)
    for k in range(5):
        a = k * 1.257
        i.rod((3.62 + .13 * math.cos(a), .80 + .13 * math.sin(a), .37), (3.62 - .02 * math.cos(a), .80 - .02 * math.sin(a), .56), .030, "@oak_dark", 6)
    i.lathe([(0, .44, "@orange"), (.085, .50, "@orange"), (.07, .62, "@ember"), (.038, .74, LAMP), (0, .84, LAMP)], 7, at(3.62, .80, -.06))
    for k in range(7):
        a = k * .9
        i.ball((3.62 + .25 * math.cos(a), .80 + .25 * math.sin(a), .39), (.065, .060, .05), "@grey:%s" % (.85, 1)[k % 2], 6, 4)
    backpack(i, 6.85, .85, .35, "@tomato", "@slate", -.3, 1.15)
    camp_lamp(i, 4.25, .62, .35, 1.25)
    boots(i, 4.3, 1.02, .35, "@wine", "@cream", .5)
    # back wall: shelves of folded clothes, a big mountain picture, paddles
    y1 = s.room
    for x0, x1 in ((-7.9, -3.7), (3.9, 7.9)):
        for sg in (x0, (x0 + x1) / 2, x1):
            i.rbox((sg, y1 - .20, 1.60), (.08, .40, 2.90), "@oak", .012, hide=(1, 1))
        i.quad([(x0, y1 - .02, .2), (x1, y1 - .02, .2), (x1, y1 - .02, 3.05), (x0, y1 - .02, 3.05)], (0, -1, 0), "@oak_dark:.9")
        i.rbox(((x0 + x1) / 2, y1 - .20, 3.08), (x1 - x0 + .1, .46, .10), "@oak_light", .02)
        for k in range(5):
            z = .32 + .55 * k
            i.slab(((x0 + x1) / 2, y1 - .20, z), (x1 - x0, .38, .05), "@oak", "FTB")
            for a in (x0 + .10, (x0 + x1) / 2 + .10):
                if (k + int(a * 3)) % 4 == 1:
                    for j in range(4):
                        boots(i, a + .25 + j * .46, y1 - .20, z + .025, r.choice(("@oak_dark", "@orange", "@denim", "@leaf_deep")), "@cream", .2, 1, False)
                else:
                    folded(i, a, a + (x1 - x0) / 2 - .16, y1 - .22, z + .025, r)
    q = Q(1)
    q.rbox((0, .02, 0), (3.7, .06, 1.75), "@oak_light", .02, hide=(1, 1))
    q.slab((0, -.015, 0), (3.5, .02, 1.55), "@sky", "F")
    peaks(q, 3.3, 1.75, -.02, -.05)
    q.lathe([(0, 0, "@sun"), (.24, 0, "@sun"), (.24, .02, "@sun"), (0, .02, "@sun")], 16, at(1.15, -.025, .48, 0, math.pi / 2))
    i.merge(q, at(-.15, y1 - .06, 2.30))
    for x, a, m in ((-3.25, .16, "@tomato"), (-2.75, -.16, "@sun"), (2.55, .16, "@aqua"), (3.05, -.16, "@orange")):
        paddle(i, at(x, y1 - .12, .75, 0, 0, a), m)
    counter(i, -.2, 4.1, 3.6, till=-.9)
    camp_lamp(i, .35, 4.05, 1.26, 1.2, "@tomato")
    backpack(i, 1.0, 4.1, 1.26, "@sun", "@green", .2, .9)
    # clothes rails across the room
    for x, sd in ((-5.6, 3), (-2.4, 4), (4.6, 5)):
        q, rr = Q(1), random.Random(sd)
        for sg in (-1, 1):
            q.rod((sg * .95, 0, 0), (sg * .95, 0, 1.55), .024, "@iron", 6)
            q.rbox((sg * .95, 0, .03), (.07, .60, .05), "@iron", .012)
        q.rod((-1.0, 0, 1.55), (1.0, 0, 1.55), .024, "@brass", 6)
        for k in range(8):
            m = rr.choice(("@orange", "@sun", "@aqua", "@tomato", "@blue", "@lime", "@violet", "@cream"))
            u = -.80 + .228 * k
            q.soft((u, 0, 1.12), (.15, .46, .66), .06, m)
            q.soft((u, -.25, 1.18), (.11, .13, .50), .05, m + ":.92")
            q.rod((u, 0, 1.43), (u, 0, 1.55), .010, "@iron", 4, caps=False)
        i.merge(q, at(x, 2.75, .18, .12))
    for sg, m in ((-1, "@red"), (1, "@blue")):                                 # paddles that lean against the side walls
        for k in range(3):
            paddle(i, at(sg * (s.X - .40), 2.2 + .5 * k, .18, math.pi / 2, sg * .11), (m, "@sun", "@white")[k], 1.9)
    beams(i, s)
    for x, y in ((-6.0, 1.75), (-3.4, 1.75), (-.8, 1.75), (1.3, 2.6), (3.6, 1.95), (6.6, 1.95), (-4.4, 3.8), (4.4, 3.8)):
        pendant_dome(i, x, y, 2.70, "@green_light")
    rug(i, 1.2, 2.3, 2.2, 1.6, "@orange", "@cream")
    i.make("Shop_Outfitter_Inside", c)
    g.make("Shop_Outfitter_Glass", c)

    b, tw = sign_board(c, s, "OUTFITTER", 7.4, .96, .68, "green", "oak_light", 1.26)
    for sg in (-1, 1):
        q = Q(1)
        q.lathe([(0, 0, "@sky"), (.36, 0, "@sky"), (.36, .03, "@sky"), (0, .03, "@sky")], 20, at(0, -.092, 0, 0, math.pi / 2))
        peaks(q, .66, .74, -.12, -.14)
        b.merge(q, at(sg * (tw / 2 + .52), 0, 0))
    b.make("Shop_Outfitter_Sign", c)

    b = Q(155)
    bracket(b, 1.10, -.17)
    for sg in (-1, 1):
        q = Q(1)
        q.lathe([(0, 0, "@oak_light"), (.50, 0, "@oak_light"), (.50, .05, "@oak_light"), (.44, .065, "@oak_light"), (.44, .045, "@sky"), (0, .045, "@sky")], 24, at(0, 0, 0, 0, math.pi / 2))
        peaks(q, .84, .92, -.045, -.075)
        b.merge(q, at(0, -.63, -.52, sg * math.pi / 2))
    b.make("Shop_Outfitter_Blade", c)

    # barrel of paddles and sticks, a pack and boots on a crate
    b = Q(156)
    barrel(b, -.42, 0, 0, .25, .66)
    for k, (dx, dy, a, e, m) in enumerate(((-.08, .02, .10, .06, "@tomato"), (.07, .06, -.12, .04, "@sun"), (.0, -.08, .02, -.10, "@aqua"))):
        paddle(b, at(-.42 + dx, dy, 1.95, 0, math.pi + e, a), m, 1.6)
    b.rbox((.30, .0, .22), (.74, .48, .44), "cedar", .02)
    for sg in (-1, 1):
        b.rbox((.30 + sg * .33, -.245, .22), (.08, .03, .44), "@oak_dark", .010)
    backpack(b, .14, .04, .44, "@orange", "@slate", .15, .95)
    boots(b, .50, .02, .44, "@oak_dark", "@cream", -.3, 1.0)
    b.make("Shop_Outfitter_Rack", c)
    k = Q()
    k.hull((.0, 0, .40), (1.36, .52, .80), STONE)
    k.make("COL_Shop_Outfitter_Rack", c)


def barrel(b, x, y, z, r, h, m="@oak"):
    n = 12
    prof = [(0, 0), (r * .84, 0), (r * .97, h * .25), (r, h * .5), (r * .97, h * .75), (r * .84, h), (r * .76, h), (r * .76, h - .06), (0, h - .06)]
    b.lathe([(p, q, m if k < 5 else "@oak_dark") for k, (p, q) in enumerate(prof)], n, at(x, y, z))
    for k in (.14, .36, .64, .86):
        rr = r * (.905 if k in (.14, .86) else .992)
        b.lathe([(rr, -.02, "@iron"), (rr + .014, -.02, "@iron"), (rr + .014, .02, "@iron"), (rr, .02, "@iron")], n, at(x, y, z + h * k))


def pendant_dome(b, x, y, z, m, top=3.5, r=.30):
    """Enamel shade with a glowing bulb, as in the café but in the colour of the shop."""
    b.rod((x, y, z + .30), (x, y, top), .011, "@iron", 5, caps=False)
    b.lathe([(0, .16, LAMP), (r * .60, .12, LAMP), (r * .92, .015, "@cream"), (r, 0, m), (r * 1.02, .02, m), (r * .80, .14, m), (r * .45, .22, m), (.06, .25, "@iron"), (.05, .31, "@iron"), (0, .32, "@iron")], 14, at(x, y, z))
    b.ball((x, y, z + .05), .065, LAMP, 8, 5)


# ---------------------------------------------------------------- bakery
def scored(o, marks, m, n=2):
    """Cuts in the crust: strips that follow what is in o already. marks: (x, y, length, width, direction)."""
    tree = BVHTree.FromPolygons(o.v, o.f)
    for x, y, L, w, a in marks:
        d, s, rows = V((math.cos(a), math.sin(a), 0)), V((-math.sin(a), math.cos(a), 0)), []
        for i in range(n + 1):
            c = V((x, y, 5)) + d * L * (i / n - .5)
            hits = [tree.ray_cast(c + s * w * e, -UP)[0] for e in (-.5, .5)]
            if all(hits):
                rows.append([h + UP * .007 for h in hits])
        for p, q in zip(rows, rows[1:]):
            o.quad([p[0], q[0], q[1], p[1]], UP, m)


def loaf(b, x, y, z, L=.34, w=.17, h=.13, m="@crust", rz=0, cuts=3):
    """Loaf with pale cuts across the crust."""
    o = Q(1)
    o.ball((0, 0, h * .42), (L / 2, w / 2, h * .58), m, 7, 4)
    marks = []
    for k in range(cuts):
        u = L * (.62 * (k + .5) / cuts - .31)
        t = math.sqrt(max(0, 1 - (u / (L / 2)) ** 2))
        marks.append((u, 0, w * .55 * t, .034, .5 + math.pi / 2))
    scored(o, marks, "@crust_light")
    b.merge(o, at(x, y, z, rz))


def baguette(b, xf, L=.62, m="@crust"):
    o = Q(1)
    o.tube([(-L / 2, 0, 0), (-L * .42, 0, 0), (0, 0, .012), (L * .42, 0, 0), (L / 2, 0, 0)], (.012, .042, .050, .042, .012), m, 5)
    scored(o, [(L * (-.30 + .2 * k), 0, .080, .024, .55) for k in range(4)], "@crust_light")
    b.merge(o, xf)


def croissant(b, x, y, z, rz=0, s=1.0):
    o = Q(1)
    n = 8
    pts = [(.12 * math.cos(math.pi * (1.02 + .96 * i / n)) * 1.05, .09 + .115 * math.sin(math.pi * (1.02 + .96 * i / n)), .045) for i in range(n + 1)]
    o.tube(pts, [(.012, .030, .034, .050, .046, .050, .034, .030, .012)[i] for i in range(n + 1)], "@crust", 6)
    b.merge(o, at(x, y, z, rz, 0, 0, s))


def basket(b, x, y, z, r=.24, h=.14):
    b.lathe([(0, .01, "@rope"), (r * .82, 0, "@rope"), (r, h, "@rope"), (r * 1.06, h + .015, "@canvas"), (r * .94, h + .02, "@canvas"), (r * .78, .05, "@canvas"), (0, .05, "@canvas")], 14, at(x, y, z))


def cake(b, x, y, z, tiers, icing, sponge="@icing", top="@berry", s=1.0, stand=True):
    """Cake on a stand. tiers: (radius, height) from below."""
    o, zz = Q(1), 0
    if stand:
        o.lathe([(0, 0, "@white"), (.11, 0, "@white"), (.025, .03, "@white"), (.025, .12, "@white"), (tiers[0][0] + .06, .13, "@white"), (tiers[0][0] + .06, .15, "@white"), (0, .15, "@white")], 16)
        zz = .15
    for k, (r, h) in enumerate(tiers):
        o.lathe([(r, 0, sponge), (r, h * .45, "@cream"), (r + .004, h * .55, sponge), (r, h * .70, icing), (r + .012, h * .74, icing), (r + .008, h * .95, icing), (r - .02, h, icing), (0, h, icing)], 14, at(0, 0, zz))
        n = max(5, round(r * 34))
        for j in range(n):                                                    # icing that runs down, and a ring of dots
            a = 2 * math.pi * j / n
            o.ball(((r + .004) * math.cos(a), (r + .004) * math.sin(a), zz + h * (.66 if j % 2 else .58)), (.030, .030, h * .17), icing, 5, 3)
            if k == len(tiers) - 1 and j % 2 == 0:
                o.ball(((r - .045) * math.cos(a), (r - .045) * math.sin(a), zz + h + .018), .030, top, 5, 3)
        zz += h
    o.ball((0, 0, zz + .035), .040, top, 7, 5)
    b.merge(o, at(x, y, z, 0, 0, 0, s))


def ring_cake(b, x, y, z, m, dots="@white", R=.075, lean=0, rz=0):
    """Doughnut: dough below, glaze above."""
    o = Q(1)
    f0 = len(o.f)
    o.ring((0, 0, .038), (0, 0, 1), R, .040, "@crust", 11, 6)
    for f in range(f0, len(o.f)):
        if sum(o.v[k].z for k in o.f[f]) / 4 > .042:
            o.m[f] = o.mi(m)
    for k in range(5):
        a = k * 1.257
        o.slab((R * math.cos(a), R * math.sin(a), .080), (.012, .028, .008), dots, "FTLR", a)
    b.merge(o, at(x, y, z, rz, lean))


def pretzel(b, xf, r=.042, S=1.0, m="@crust", salt=True):
    """Pretzel in the x-z plane, about 1 x .8 at S = 1."""
    keys = [(-.16, -.36), (-.05, -.20), (.10, -.02), (.33, .22), (.45, .10), (.42, -.14), (.22, -.31), (0, -.36)]
    left = [(-x, z) for x, z in keys]
    path = keys[:-1] + [keys[-1]] + left[:-1][::-1]
    P = []
    for i in range(len(path) - 1):                                            # rounded path through the keys
        p0, p1, p2, p3 = (V(path[max(i - 1, 0)]), V(path[i]), V(path[i + 1]), V(path[min(i + 2, len(path) - 1)]))
        for k in range(4):
            t = k / 4
            P.append(.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    P.append(V(path[-1]))
    n = len(P) - 1
    pts, rs = [], []
    for i, p in enumerate(P):
        u = i / n
        over = -.045 if u < .30 else .045 if u > .70 else 0                    # the ends lie over the loop
        pts.append((p.x * S, over * S, p.y * S))
        rs.append(r * (1.45 - .75 * abs(2 * u - 1)) * S / .5 * .55)
    o = Q(1)
    o.tube(pts, rs, m, 8)
    if salt:
        for i in range(8, n - 6, 4):
            for sg in (-1, 1):
                o.rbox((pts[i][0], pts[i][1] + sg * rs[i] * .92, pts[i][2]), (.035 * S,) * 3, "@white", .006 * S, i, i)
    b.merge(o, xf)


def bread_shelf(i, x0, x1, y, zs, r):
    """Slanted wooden shelves full of bread. y: the wall behind."""
    for x in (x0, x1):
        i.rbox((x, y - .22, (zs[-1] + .75) / 2), (.08, .44, zs[-1] + .35), "@oak", .012, hide=(1, 1))
    i.quad([(x0, y - .02, .2), (x1, y - .02, .2), (x1, y - .02, zs[-1] + .5), (x0, y - .02, zs[-1] + .5)], (0, -1, 0), "@oak_dark:.95")
    i.rbox(((x0 + x1) / 2, y - .22, zs[-1] + .52), (x1 - x0 + .14, .50, .09), "@oak_light", .02)
    for k, z in enumerate(zs):
        i.rbox(((x0 + x1) / 2, y - .22, z), (x1 - x0 - .06, .42, .04), "@oak", .010, 0, .22)
        i.rbox(((x0 + x1) / 2, y - .43, z - .015), (x1 - x0 - .06, .03, .09), "@oak_light", .010)
        x, kind = x0 + .14, k % 3
        while x < x1 - .22:
            if kind == 0:
                loaf(i, x + .20, y - .26, z + .035, .40, .26, .22, r.choice(("@crust", "@crust_dark", "@crust")), r.uniform(-.12, .12))
                x += .43
            elif kind == 1:
                o = Q(1)
                o.ball((0, 0, 0), (.135, .15, .10), r.choice(("@crust_dark", "@crust")), 9, 5)
                scored(o, [(0, -.02, .18, .028, a) for a in (.6, -.6)], "@crust_light", 4)
                i.merge(o, at(x + .13, y - .25, z + .11))
                x += .32
            else:
                baguette(i, at(x + .06, y - .24, z + .08, math.pi / 2 + r.uniform(-.06, .06), 0, 0), .40, r.choice(("@crust", "@crust_light:.95")))
                x += .125


def bakery(c):
    s = Shop("Bakery", 17, 14, 9.4, "@plaster", "red", "red_light", hide=(8.2, 0), seed=14)
    s.room, s.base = 5.4, STONE
    b, g = Q(251), Q(252)
    shell(b, g, s, (0, 3), ("@cream", "@sky"), "warm_wall", frame="@white")
    for x in s.winx:                                                          # rounded hoods and shutters
        n, w = 9, 2.30
        for k in range(n):
            a = math.pi * (k + .5) / n
            b.rbox((x + w * .5 * math.cos(a), -.03 - .008 * (k % 2), s.winz + .985 + .30 * math.sin(a)), (.36 * (.45 + .55 * math.sin(a)) + .10, .12, .16), "@terracotta:%s" % (1.06 if k % 2 else .95), .025, 0, 0, -(a - math.pi / 2) * .42, hide=(1, 1))
        b.relief([(x + 1.06 * math.cos(math.pi * k / 10), s.winz + .985 + .26 * math.sin(math.pi * k / 10)) for k in range(11)], 0, -.03, "@cream", .006)
        for sg in (-1, 1):
            b.rbox((x + sg * 1.22, -.035, s.winz), (.42, .08, 1.95), "@red", .018, hide=(1, 1))
            for k in range(7):
                b.slab((x + sg * 1.22, -.085, s.winz - .78 + .26 * k), (.30, .045, .11), "@red_light", "FTB", 0, .5)
    L, R = front(b, g, s, 3.35, 5, 2, "@white")
    s.door.make("Shop_Bakery_Door", c)
    b.make("Shop_Bakery_House", c)

    i, r = Q(253), random.Random(9)
    steps(i, L[0], L[1], (.66, .90, 1.14), "@white", "@oak_dark", .30, .36)
    steps(i, R[0], R[1], (.66, .90), "@white", "@oak_dark", .30, .42)
    # window: cakes above, small things in front
    cake(i, -5.9, 1.18, 1.14, ((.25, .20), (.18, .17), (.11, .15)), "@icing", "@pink", "@berry", 1.15)
    cake(i, -4.1, 1.18, 1.14, ((.24, .22),), "@choc", "@crust_light", "@berry", 1.15)
    cake(i, -2.2, 1.18, 1.14, ((.30, .22), (.225, .19), (.155, .17), (.09, .15)), "@white", "@icing", "@rose", 1.20)
    cake(i, -.35, 1.18, 1.14, ((.24, .20),), "@mint", "@cream", "@sun", 1.15)
    cake(i, 1.30, 1.18, 1.14, ((.25, .20), (.16, .16)), "@sun", "@cream", "@tomato", 1.10)
    for x, m in ((-5.0, 0), (-3.15, 1), (-1.25, 0), (.50, 1)):
        basket(i, x, .84, .90, .27, .16)
        for k in range(6):
            a = k * 1.05
            if m:
                croissant(i, x + .13 * math.cos(a), .80 + .10 * math.sin(a), 1.03 + .035 * (k % 2), a, 1.05)
            else:
                i.ball((x + .13 * math.cos(a), .84 + .12 * math.sin(a), 1.07), (.095, .085, .07), ("@crust", "@crust_dark", "@crust_light")[k % 3], 8, 5)
    for x in (-6.95, 1.75):
        barrel(i, x, .78, .90, .17, .36)
        for k in range(6):
            baguette(i, at(x + .07 * math.cos(k), .78 + .07 * math.sin(k), 1.38, k, math.pi / 2 - .10, 0) @ Matrix.Rotation(math.pi / 2, 4, 'Z'), .66)
    for t in range(4):
        x = (-6.0, -4.05, -2.15, -.40)[t]
        i.rbox((x, .48, .675), (1.0, .28, .03), "@steel", .008)
        for k in range(5):
            u = x - .38 + .19 * k
            if t % 2 == 0:
                ring_cake(i, u, .47, .69, ("@pink", "@choc", "@sky", "@sun", "@icing")[(k + t) % 5], ("@white", "@sun")[k % 2])
            else:
                i.lathe([(0, 0, "@terracotta"), (.045, 0, "@terracotta"), (.066, .075, "@terracotta"), (.075, .08, ("@icing", "@mint", "@choc")[k % 3]), (.055, .13, ("@icing", "@mint", "@choc")[k % 3]), (.02, .17, ("@icing", "@mint", "@choc")[k % 3]), (0, .175, "@berry")], 9, at(u, .47, .69))
                i.ball((u, .47, .875), .022, "@berry", 6, 4)
    loaf(i, 1.08, .47, .66, .36, .2, .16, "@crust_dark", .3)
    # right window: a tower of doughnuts and a pretzel stand
    for lv in range(4):
        for k in range(6 - lv):
            a = 2 * math.pi * k / (6 - lv) + lv * .4
            rr = .25 - .058 * lv
            ring_cake(i, 5.45 + rr * math.cos(a), .94 + rr * math.sin(a), .92 + .078 * lv, ("@pink", "@choc", "@sun", "@sky", "@icing")[(k + lv) % 5], "@white", .075)
    i.rod((6.75, .92, .90), (6.75, .92, 1.78), .024, "@oak_dark", 7)
    i.rod((6.40, .92, 1.62), (7.10, .92, 1.62), .020, "@oak_dark", 7)
    i.lathe([(0, 0, "@oak_dark"), (.18, 0, "@oak_dark"), (.18, .03, "@oak_dark"), (0, .04, "@oak_dark")], 12, at(6.75, .92, .90))
    for u in (-.22, .22):
        pretzel(i, at(6.75 + u, .90, 1.44, .1), .042, .42)
        pretzel(i, at(6.75 + u, .86, 1.20, -.1), .042, .42)
    for x in (4.85, 6.1, 7.1):
        for k in range(3):
            croissant(i, x - .12 + .13 * k, .46, .67, .3 * k, 1.1)
    # oven at the back: brick dome, arch and embers
    y1 = s.room
    ox, oy = -.6, y1 - .02
    i.rbox((ox, y1 - .55, .82), (2.9, 1.10, 1.28), "@brick", .03, hide=(1, 1))
    i.rbox((ox, y1 - .62, 1.50), (3.1, 1.30, .12), STONE, .03, hide=(1, 1))
    n = 10
    out, inn = 1.18, .62
    for k in range(n):                                                        # dome in rings of brick
        a0, a1 = math.pi * k / n, math.pi * (k + 1) / n
        p = [(ox + out * math.cos(a), 1.55 + out * .98 * math.sin(a)) for a in (a0, a1)]
        nn = V((math.cos((a0 + a1) / 2), 0, math.sin((a0 + a1) / 2)))
        i.quad([(p[0][0], y1 - 1.0, p[0][1]), (p[1][0], y1 - 1.0, p[1][1]), (p[1][0], y1, p[1][1]), (p[0][0], y1, p[0][1])], nn, "@brick:%s" % (1.04 if k % 2 else .94))
        q = [(ox + inn * math.cos(a), 1.56 + inn * .92 * math.sin(a)) for a in (a0, a1)]
        i.quad([(p[0][0], y1 - 1.0, p[0][1]), (p[1][0], y1 - 1.0, p[1][1]), (q[1][0], y1 - 1.0, q[1][1]), (q[0][0], y1 - 1.0, q[0][1])], (0, -1, 0), "@brick:.98")
        i.quad([(q[0][0], y1 - 1.0, q[0][1]), (q[1][0], y1 - 1.0, q[1][1]), (q[1][0], y1 - .35, q[1][1]), (q[0][0], y1 - .35, q[0][1])], -nn, "@ember")
    for k in range(9):                                                        # arch stones round the mouth
        a = math.pi * (k + .5) / 9
        i.rbox((ox + .74 * math.cos(a), y1 - 1.03, 1.56 + .69 * math.sin(a)), (.21, .16, .235), "@brick_red:%s" % (1.08 if k % 2 else .92), .02, 0, 0, math.pi / 2 - a)
    i.quad([(ox - inn, y1 - .36, 1.56), (ox + inn, y1 - .36, 1.56), (ox + inn, y1 - .36, 2.14), (ox - inn, y1 - .36, 2.14)], (0, -1, 0), LAMP)
    i.quad([(ox - inn, y1 - 1.0, 1.565), (ox + inn, y1 - 1.0, 1.565), (ox + inn, y1 - .35, 1.565), (ox - inn, y1 - .35, 1.565)], UP, "@ember")
    for k in range(4):
        i.rod((ox - .38 + .2 * k, y1 - .75, 1.60), (ox - .18 + .2 * k, y1 - .45, 1.66), .045, "@walnut", 6)
    for k in range(5):
        i.lathe([(0, 0, "@orange"), (.075, .05, "@orange"), (.055, .16, "@ember"), (.030, .25, "@sun"), (0, .36, "@sun")], 6, at(ox - .36 + .18 * k, y1 - .52, 1.62, 0, 0, 0, (1, 1.2, 1.35, 1.1, .9)[k]))
    i.rbox((ox, y1 - .45, 3.10), (.80, .70, .80), "@brick", .02, hide=(1, 1))
    x = ox + 1.62                                                             # long wooden peel
    i.rod((x, y1 - .95, .19), (x + .06, y1 - .12, 2.55), .024, "@oak_light", 6)
    i.rbox((x + .06, y1 - .10, 2.62), (.36, .04, .46), "@oak_light", .015)
    bread_shelf(i, -7.9, -5.05, y1, (.55, 1.12, 1.69, 2.26), r)
    bread_shelf(i, -4.95, -2.25, y1, (.55, 1.12, 1.69, 2.26), r)
    bread_shelf(i, 1.45, 4.35, y1, (.55, 1.12, 1.69, 2.26), r)
    # counter with a glass case of cakes
    counter(i, -3.1, 3.55, 6.2, "@white", "@red", "@oak_light", till=2.6)
    i.rbox((-4.3, 3.55, 1.72), (3.0, .60, .04), "@oak_light", .012)
    for x in (-5.8, -2.8):
        i.rbox((x, 3.55, 1.48), (.04, .58, .46), "@brass", .01)
    for k in range(7):
        x = -5.5 + .40 * k
        if k % 2:
            i.lathe([(.13, 0, ("@berry", "@choc", "@lime")[k // 2]), (.14, .06, "@cream"), (.13, .11, ("@berry", "@choc", "@lime")[k // 2]), (0, .115, ("@berry", "@choc", "@lime")[k // 2])], 12, at(x, 3.45, 1.27))
        else:
            ring_cake(i, x, 3.45, 1.27, ("@pink", "@sun", "@sky", "@choc")[k // 2], "@white", .09)
    cake(i, -5.2, 3.55, 1.74, ((.18, .15),), "@pink", "@cream", "@berry")
    basket(i, -4.3, 3.55, 1.74, .22, .12)
    for k in range(5):
        i.ball((-4.3 + .11 * math.cos(k * 1.26), 3.55 + .11 * math.sin(k * 1.26), 1.88), (.09, .08, .065), "@crust", 7, 5)
    cake(i, -3.4, 3.55, 1.74, ((.18, .15),), "@choc", "@crust_light", "@sun")
    # price board, sacks of flour, a table by the right window
    i.rbox((5.9, y1 - .04, 2.25), (2.5, .08, 1.35), "@oak", .02, hide=(1, 1))
    i.slab((5.9, y1 - .09, 2.25), (2.3, .02, 1.15), "@slate", "F")
    for k in range(4):
        i.slab((5.45 + .05 * (k % 2), y1 - .105, 2.55 - .19 * k), (1.0 - .16 * (k % 3), .01, .055), "@cream" if k else "@sun", "F")
        i.slab((6.65, y1 - .105, 2.55 - .19 * k), (.26, .01, .055), "@cream", "F")
    for x, y, z in ((5.0, 4.75, .18), (5.55, 4.85, .18), (5.28, 4.75, .66)):
        i.soft((x, y, z + .24), (.50, .34, .50), .12, "@canvas")
        i.rbox((x, y - .175, z + .26), (.24, .02, .18), "@red", .006, hide=(1, 1))
    i.rbox((7.0, 3.2, .92), (1.2, .9, .06), "@oak_light", .02)
    i.lathe([(0, 0, "@iron"), (.26, 0, "@iron"), (.26, .03, "@iron"), (.03, .05, "@iron"), (.03, .72, "@iron"), (0, .73, "@iron")], 12, at(7.0, 3.2, .18))
    basket(i, 7.0, 3.2, .95, .24, .14)
    for k in range(5):
        croissant(i, 7.0 + .1 * math.cos(k * 1.26), 3.18 + .1 * math.sin(k * 1.26), 1.07, k, 1.05)
    beams(i, s)
    for x, y in ((-6.6, 1.95), (-4.6, 1.95), (-2.6, 1.95), (-.6, 1.95), (1.4, 1.95), (3.4, 2.7), (5.6, 1.95), (-4.6, 3.5), (-1.2, 3.5), (6.9, 3.2)):
        pendant_dome(i, x, y, 2.70, "@red_light")
    i.make("Shop_Bakery_Inside", c)
    g.make("Shop_Bakery_Glass", c)

    b, tw = sign_board(c, s, "BAKERY", 4.0, 1.26, .82, "red", "oak_light")
    b.make("Shop_Bakery_Sign", c)

    b = Q(255)
    bracket(b, 1.15, -.17)
    pretzel(b, at(0, -.66, -.45, math.pi / 2), .046, 1.05)
    b.make("Shop_Bakery_Blade", c)

    # bread stand for the pavement
    b, r = Q(256), random.Random(4)
    for sg in (-1, 1):
        b.rbox((sg * .62, .02, .52), (.06, .46, 1.00), "@oak", .014, 0, 0)
    for k, (z, y) in enumerate(((.34, -.06), (.72, .02))):
        b.rbox((0, y, z), (1.20, .42, .04), "@oak_light", .010, 0, .28)
        b.rbox((0, y - .20, z - .02), (1.20, .03, .13), "@oak", .010)
        for j in range(4 if k == 0 else 9):
            if k == 0:
                loaf(b, -.44 + .29 * j, y - .02, z + .035, .36, .24, .20, ("@crust", "@crust_dark")[j % 2], math.pi / 2)
            else:
                baguette(b, at(-.50 + .125 * j, y + .02, z + .085, math.pi / 2, 0, 0), .44, ("@crust", "@crust_light:.95")[j % 2])
    b.rbox((0, .16, 1.22), (.96, .04, .36), "@red", .014)
    for sg in (-1, 1):
        b.rbox((sg * .40, .18, 1.02), (.05, .04, .30), "@oak", .010)
    b.text("FRESH", .22, (0, .138, 1.22), "@cream", .014, .008, 0, 2)
    b.make("Shop_Bakery_Stand", c)
    k = Q()
    k.hull((0, .0, .52), (1.30, .50, 1.04), STONE)
    k.make("COL_Shop_Bakery_Stand", c)


# ---------------------------------------------------------------- boathouse
def canoe(b, xf, L=4.2, m="@tomato", inside="@oak_light", band="@cream", s=1.0):
    """Open canoe along x, keel at z 0."""
    o, n = Q(1), 14
    W, H = .43, .40

    def ribs(k):
        rings, nor = [], []
        for i in range(n + 1):
            u = -1 + 2 * i / n
            w = W * (1 - abs(u) ** 2.6) ** .75 * k + .012
            h = H + .20 * abs(u) ** 3
            foot = .10 * abs(u) ** 5 + (1 - k) * .5
            ring, nn = [], []
            for j in range(9):
                a = math.pi * j / 8
                y, z = -w * math.cos(a), h - (h - foot) * math.sin(a) ** .62
                ring.append((u * L / 2 * (1 if k == 1 else .985), y, z))
                nn.append(V((u * .4 * (abs(u) > .6), -math.cos(a), -math.sin(a) * .8)))
            rings.append(ring)
            nor.append(nn)
        return rings, nor
    R, N = ribs(1)
    o.loft(R, m, N, False)
    R2, N2 = ribs(.90)
    o.loft(R2, inside, [[-q for q in r] for r in N2], False)
    for e in (0, 8):                                                          # rail along both edges
        o.tube([p[e] for p in R], .026, "@oak_dark", 5)
        o.tube([(V(p[1 if e == 0 else 7]) * .5 + V(p[e]) * .5) + V((0, -.012 if e == 0 else .012, 0)) for p in R[1:-1]], .030, band, 4)
    for u in (-.45, .42):
        w = W * (1 - abs(u) ** 2.6) ** .75
        o.rbox((u * L / 2, 0, H - .05), (.24, 2 * w - .04, .035), "@oak", .010)
    b.merge(o, xf @ Matrix.Scale(s, 4))


def life_ring(b, xf, R=.34, r=.085, m="@buoy"):
    """Ring buoy in the x-z plane with white bands and a rope."""
    o, n = Q(1), 24
    f0 = len(o.f)
    o.ring((0, 0, 0), (0, 1, 0), R, r, m, n, 8)
    for k in range(f0, len(o.f)):
        if ((k - f0) // 8) % 6 in (0, 1):
            o.m[k] = o.mi("@white")
    pts = [(R + r * 1.12) * V((math.cos(2 * math.pi * k / 16), 0, math.sin(2 * math.pi * k / 16))) * (1.05 if k % 4 == 2 else .99) for k in range(17)]
    o.tube(pts, .014, "@rope", 5, (False, False))
    b.merge(o, xf)


def anchor(b, xf, S=1.0, m="@iron", t=.05):
    """Anchor in the x-z plane, about .8 high at S = 1."""
    o = Q(1)
    o.rbox((0, 0, .02), (.075, t, .66), m, .014)
    o.rbox((0, 0, .20), (.40, t, .07), m, .014)
    for sg in (-1, 1):
        o.ball((sg * .21, 0, .20), .045, m, 7, 5)
    o.ring((0, 0, .42), (0, 1, 0), .075, .024, m, 14, 6)
    pts = [(.34 * math.cos(math.pi * (1.06 + .88 * k / 10)), 0, -.02 + .34 * math.sin(math.pi * (1.06 + .88 * k / 10))) for k in range(11)]
    o.tube(pts, [.030 + .016 * math.sin(math.pi * k / 10) for k in range(11)], m, 7)
    for sg in (-1, 1):
        q = Q(1)
        p = [(sg * .26, -.10), (sg * .44, -.12), (sg * .36, .08)]
        for e in (-1, 1):
            q = Q(1)
            pp = [(x * e, z) for x, z in p]
            q.relief(pp if (pp[1][0] - pp[0][0]) * (pp[2][1] - pp[0][1]) - (pp[2][0] - pp[0][0]) * (pp[1][1] - pp[0][1]) > 0 else pp[::-1], 0, -t / 2, m, .008)
            o.merge(q, at(0, 0, 0, 0 if e > 0 else math.pi))
    b.merge(o, xf @ Matrix.Scale(S, 4))


def coil(b, x, y, z, R=.24, turns=4, m="@rope"):
    """Rope laid up on the floor."""
    for k in range(turns):
        b.ring((x, y, z + .034 + .058 * k), (0, 0, 1), R - .012 * (k % 2), .034, m + (":.95" if k % 2 else ""), 14, 5)
    b.ring((x, y, z + .034), (0, 0, 1), R - .075, .034, m + ":.9", 12, 4)


def hung_coil(b, x, y, z, m="@rope", R=.19):
    """Rope on a hook on the wall at y."""
    for k in range(3):
        o = Q(1)
        o.ring((0, 0, 0), (0, 1, 0), R + .012 * k, .024, m + ("", ":.92", ":1.06")[k], 14, 5)
        for q in range(len(o.v)):
            o.v[q] = V((o.v[q].x * .72, o.v[q].y, o.v[q].z * 1.25))
        b.merge(o, at(x, y - .05 - .035 * k, z - .26))
    b.rbox((x, y - .09, z - .26), (.26, .15, .06), m + ":.88", .02)
    b.rod((x, y, z), (x, y - .16, z + .01), .018, "@iron", 6)


def float_buoy(b, x, y, z, m="@buoy", band="@white", s=1.0, top=None):
    """Hanging net float: a drop with a band. top: height of the hook."""
    o = Q(1)
    o.lathe([(0, -.24, m), (.09, -.21, m), (.155, -.10, band), (.165, .0, band), (.150, .07, m), (.09, .18, m), (.04, .24, "@iron"), (.03, .28, "@iron"), (0, .29, "@iron")], 12)
    b.merge(o, at(x, y, z, 0, 0, 0, s))
    if top:
        b.rod((x, y, z + .27 * s), (x, y, top), .011, "@rope", 5, caps=False)


def ship_wheel(b, xf, R=.55):
    o = Q(1)
    o.ring((0, 0, 0), (0, 1, 0), R * .72, .045, "@oak", 24, 7)
    o.ring((0, -.045, 0), (0, 1, 0), R * .72, .014, "@brass", 24, 5)
    o.lathe([(0, -.05, "@brass"), (.10, -.05, "@brass"), (.10, .05, "@oak_dark"), (.05, .08, "@brass"), (0, .085, "@brass")], 14, at(0, 0, 0, 0, math.pi / 2))
    for k in range(8):
        a = math.pi * k / 4
        d = V((math.cos(a), 0, math.sin(a)))
        o.tube([d * .08, d * R * .70, d * R * .80, d * R * .92, d * R * 1.06], (.024, .022, .020, .034, .022), "@oak_light", 7)
    b.merge(o, xf)


def vest(b, x, y, z, m="@orange", rz=0, s=1.0, rail=.38):
    """Life vest on a hanger; the rail is that much above its middle."""
    o = Q(1)
    o.rod((-.22, .01, .31), (.22, .01, .31), .014, "@oak_dark", 5)
    o.rod((0, .01, .31), (0, .01, rail), .010, "@iron", 5, caps=False)
    for sg in (-1, 1):
        o.soft((sg * .125, -.05, 0), (.22, .13, .52), .055, m)
        o.soft((sg * .125, .08, .02), (.22, .10, .52), .045, m + ":.92")
        o.rbox((sg * .20, .01, .28), (.09, .20, .05), m, .02)
    for k in (-.14, .06):
        o.rbox((0, -.12, k), (.42, .02, .045), "@slate", .006)
        o.rbox((0, -.135, k), (.07, .02, .06), "@sun", .006)
    b.merge(o, at(x, y, z, rz, 0, 0, s))


def boathouse(c):
    s = Shop("Boathouse", 17, 15, 8.0, "@boards", "white", "teal", "@white", side="@boards", seed=15)
    s.room, s.base = 5.4, STONE
    b, g = Q(351), Q(352)
    shell(b, g, s, (1, 2), ("@cream", "@tomato"), "warm_wall", frame="@white", planks=True, quoins=False)
    for x in s.winx:
        b.rbox((x, -.04, s.winz + 1.08), (2.30, .14, .20), "@white", .025, hide=(1, 1))
        for sg in (-1, 1):
            b.rbox((x + sg * 1.03, -.03, s.winz), (.16, .10, 2.0), "@white", .02, hide=(1, 1))
    for sg in (-1, 1):
        b.rbox((sg * (s.X - .14), -.02, 5.88), (.32, .14, 3.8), "@white", .03, hide=(1, 1))
        life_ring(b, at(sg * 4.25, -.10, 6.05), .40, .10)
        b.rbox((sg * (s.X + .02), .14, 5.88), (.10, .30, 3.8), "@white", .03, hide=(0, -sg))
    L, R = front(b, g, s, -2.6, 2, 5, "@teal")
    s.door.make("Shop_Boathouse_Door", c)
    b.make("Shop_Boathouse_House", c)

    i, r = Q(353), random.Random(10)
    steps(i, L[0], L[1], (.60,), "@oak", d=1.15)
    steps(i, R[0], R[1], (.52,), "@oak", d=1.30)
    # right window: a canoe on trestles with everything that belongs to it
    for x in (1.05, 3.75):
        for sg in (-1, 1):
            i.rod((x - .16, .92 + sg * .30, .52), (x, .92 + sg * .22, 1.00), .032, "@oak_dark", 6)
            i.rod((x + .16, .92 + sg * .30, .52), (x, .92 + sg * .22, 1.00), .032, "@oak_dark", 6)
        i.rbox((x, .92, 1.02), (.12, .78, .07), "@oak_dark", .015)
    canoe(i, at(2.40, .92, 1.06, .02), 4.9, "@tomato")
    paddle(i, at(1.15, .92, 1.455, .02, 0, math.pi / 2) @ Matrix.Rotation(math.pi / 2, 4, 'Z'), "@sun", 2.35)     # across both thwarts
    coil(i, .15, .62, .52, .22, 4)
    coil(i, 5.15, .70, .52, .23, 5, "@sky")
    float_buoy(i, 2.35, .55, .76, "@sun", "@white", 1.0)
    float_buoy(i, 2.75, .58, .76, "@buoy", "@white", 1.0)
    float_buoy(i, 3.12, .52, .74, "@leaf", "@white", .9)
    life_ring(i, at(6.15, .95, 1.08, -.1, -.14), .42, .115)
    anchor(i, at(7.05, .90, 1.04, .15, -.08), 1.25)
    i.rbox((6.6, .62, .62), (.34, .26, .20), "@oak_light", .02)
    camp_lamp(i, 6.6, .62, .72, 1.25, "@navy")
    # left window: vests, wheel, lanterns
    ship_wheel(i, at(-6.35, .98, 1.32, .1), .66)
    i.rbox((-6.35, 1.02, .72), (.60, .20, .24), "@oak_dark", .02)
    barrel(i, -5.25, .85, .60, .26, .60)
    for k, m in enumerate(("@sun", "@white", "@sky")):
        paddle(i, at(-5.25 + .07 * (k - 1), .85 + .04 * k, 2.52, 0, math.pi + .05 * (k - 1), .12 * (k - 1)), m, 1.65)
    coil(i, -4.45, .62, .60, .22, 5)
    camp_lamp(i, -5.8, .52, .60, 1.3, "@tomato")
    float_buoy(i, -4.35, 1.0, 1.05, "@navy_light", "@white", 1.05, 3.5)
    # hanging from the ceiling
    q = Q(1)
    canoe(q, at(0, 0, 0), 4.6, "@sky", "@oak", "@white")
    sling = [(.36, 1.05), (.385, .47), (.36, .20), (.25, .04), (0, -.012)]        # under the hull and up to the ceiling
    for x in (-1.5, 1.5):
        q.tube([(x, -y, z) for y, z in sling] + [(x, y, z) for y, z in sling[-2::-1]], .013, "@rope", 5, (False, False))
    i.merge(q, at(3.2, 3.0, 2.45, .06))
    for k, (x, m, z) in enumerate(((-.9, "@buoy", 2.55), (-.45, "@sun", 2.25), (.0, "@white", 2.60), (.4, "@leaf", 2.30))):
        float_buoy(i, x, 1.75, z, m, "@white" if m != "@white" else "@tomato", .95, 3.5)
    # back wall: chart, oars, ropes, vests, tins of paint
    y1 = s.room
    ship_wheel(i, at(-6.2, y1 - .10, 2.45), .75)
    q = Q(1)
    q.rbox((0, .02, 0), (3.0, .06, 1.45), "@oak_light", .02, hide=(1, 1))
    q.slab((0, -.015, 0), (2.8, .02, 1.25), "@sky", "F")
    q.relief([(-1.35, -.55), (-.6, -.58), (-.42, -.20), (-.85, .05), (-.70, .40), (-1.35, .52)], -.02, -.04, "@leaf", .006)
    q.relief([(.35, .10), (.85, -.05), (1.10, .25), (.80, .50), (.42, .42)], -.02, -.04, "@sand", .006)
    q.relief([(.55, -.50), (.95, -.52), (.90, -.28), (.62, -.25)], -.02, -.04, "@leaf", .006)
    q.stroke([(-.3, -.35), (.0, -.12), (.20, -.20), (.42, -.05)], .035, -.02, -.032, "@tomato")
    i.merge(q, at(-2.55, y1 - .06, 2.42))
    for k, x in enumerate((-.55, .05, .65, 1.25)):
        hung_coil(i, x, y1, 2.95, ("@rope", "@sky", "@rope", "@tomato")[k])
    for x, a, m in ((-4.65, .10, "@sun"), (-.95, -.06, "@tomato"), (1.75, .08, "@aqua")):
        paddle(i, at(x, y1 - .10, .55, 0, 0, a), m, 1.9)
    for z in (1.0, 1.55, 2.10):
        shelf(i, 2.3, 7.8, y1, z, .36)
        x = 2.5
        while x < 7.6:
            k = r.randrange(4)
            if k == 0:
                for j in range(3):
                    m = r.choice(("@tomato", "@sky", "@sun", "@leaf", "@white", "@orange"))
                    i.lathe([(.085, 0, "@steel"), (.085, .045, m), (.085, .155, "@steel"), (.088, .19, "@steel"), (.070, .19, m), (0, .185, m)], 10, at(x + .10 + .20 * j, y1 - .18, z + .03))
                x += .68
            elif k == 1:
                camp_lamp(i, x + .12, y1 - .18, z + .03, 1.15, r.choice(("@tomato", "@navy", "@green_light")))
                x += .34
            elif k == 2:
                coil(i, x + .22, y1 - .19, z + .03, .15, 3, r.choice(("@rope", "@sky", "@orange")))
                x += .50
            else:
                float_buoy(i, x + .16, y1 - .18, z + .27, r.choice(("@buoy", "@sun", "@leaf")), "@white", .95)
                x += .40
    counter(i, -3.6, 4.05, 3.8, "@teal_light", "@teal", "@oak_light", till=.9)
    coil(i, -4.6, 4.0, 1.26, .18, 3)
    camp_lamp(i, -3.9, 4.0, 1.26, 1.25, "@tomato")
    # rail with life vests
    for x, y, a in ((.6, 3.4, .15), (-6.3, 2.75, -.1)):
        q = Q(1)
        for sg in (-1, 1):
            q.rod((sg * .85, 0, 0), (sg * .85, 0, 1.5), .026, "@oak_dark", 6)
            q.rbox((sg * .85, 0, .03), (.08, .60, .06), "@oak_dark", .012)
        q.rod((-.9, 0, 1.5), (.9, 0, 1.5), .024, "@oak", 6)
        for k, m in enumerate(("@orange", "@sun", "@tomato")):
            vest(q, -.55 + .55 * k, 0, 1.12, m, .25)
        i.merge(q, at(x, y, .18, a))
    for x, m in ((s.X - .15, 1), (-s.X + .15, -1)):
        for k, y in enumerate((1.9, 3.2)):
            life_ring(i, at(x - m * .10, y, 2.15, math.pi / 2), .38, .10, ("@buoy", "@navy_light")[k])
    beams(i, s, "@oak_dark", (1.45, 3.9))
    for x, y in ((-6.6, 1.9), (-4.6, 1.9), (-2.6, 2.4), (.2, 2.4), (2.4, 1.9), (4.6, 1.9), (6.8, 1.9), (-3.6, 3.8), (6.6, 3.7)):
        pendant_dome(i, x, y, 2.72, "@teal_light")
    i.make("Shop_Boathouse_Inside", c)
    g.make("Shop_Boathouse_Glass", c)

    b, tw = sign_board(c, s, "BOATHOUSE", 7.0, .86, .66, "teal", "white")
    for sg in (-1, 1):
        anchor(b, at(sg * (tw / 2 + .45), -.12, -.03), .72, "@cream", .05)
    b.make("Shop_Boathouse_Sign", c)

    b = Q(355)
    bracket(b, 1.10, -.15)
    life_ring(b, at(0, -.63, -.52, math.pi / 2), .42, .115)
    anchor(b, at(0, -.63, -.54, math.pi / 2), .62, "@navy", .07)
    b.make("Shop_Boathouse_Blade", c)

    b = Q(356)
    barrel(b, -.38, 0, 0, .27, .70)
    for k, (dx, a, e, m) in enumerate(((-.07, .12, .06, "@tomato"), (.08, -.10, .05, "@white"), (.0, .02, -.08, "@sun"))):
        paddle(b, at(-.38 + dx, .02, 2.02, 0, math.pi + e, a), m, 1.65)
    coil(b, .34, -.02, 0, .26, 5)
    float_buoy(b, .30, -.02, .52, "@buoy", "@white", 1.0)
    float_buoy(b, .52, .10, .50, "@sun", "@white", .9)
    b.make("Shop_Boathouse_Barrel", c)
    k = Q()
    k.hull((-.38, 0, .38), (.54, .54, .76), STONE)
    k.hull((.34, 0, .16), (.60, .54, .32), STONE)
    k.make("COL_Shop_Boathouse_Barrel", c)


def lantern(b, x, y, z):
    """Wall lantern: iron cage, glowing pane."""
    m = "@iron"
    b.rbox((x, y - .015, z), (.13, .04, .34), m, .012, hide=(1, 1))
    b.tube([(x, y - .02, z + .08), (x, y - .12, z + .22), (x, y - .20, z + .20)], .015, m, 6)
    c = y - .20
    b.lathe([(0, -.21, m), (.045, -.20, m), (.085, -.16, m), (.080, -.15, LAMP), (.105, .06, LAMP), (.13, .055, m), (.125, .075, m), (.05, .15, m), (.018, .16, m), (.018, .20, m), (0, .21, m)], 8, at(x, c, z))
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        b.rod((x + .083 * math.cos(a), c + .083 * math.sin(a), z - .16), (x + .108 * math.cos(a), c + .108 * math.sin(a), z + .06), .010, m, 4, caps=False)


def build():
    c = collection("Shops")
    make_chart()
    bookstore(c)
    outfitter(c)
    bakery(c)
    boathouse(c)
    flower_box(c, "Shop_WindowBoxPink", ("hydrangea", "hydrangea_deep"), 1)
    flower_box(c, "Shop_WindowBoxYellow", ("@sun", "@white", "@orange"), 1)
    export(c, "Shops.fbx", True)
    for o in c.objects:
        lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 2) for i in range(3)] for f in (min, max)]
        print("[build] %-24s %5d tris  %2d materials  %s to %s" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), len(o.data.materials), lo, hi))
    return {"objects": len(c.objects), "tris": sum(len(p.vertices) - 2 for o in c.objects for p in o.data.polygons)}
