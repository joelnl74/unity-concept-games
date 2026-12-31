"""Lost and Found: sixteen one-of-a-kind things to collect, and the trophy shelf they end up on. Each piece is its own object at
the origin of the file; the coordinator turns them into prefabs and places them by hand in the Unity Editor.

Find_<Name>   0.3 to 0.5 m, pivot in the middle of the underside, front to -y. They stand by themselves, so the same model floats
              in town and stands on the shelf.
Finds_Shelf   the shelf, pivot on the floor in the middle of its back, front to -y. PLACE_00 to PLACE_15 below it are where the
              finds stand, bottom row first, left to right. COL_Finds_Shelf is its collision.
Finds_Glint   a small star of light, 0.2 m, pivot in its middle.

Colours: "@navy" is the chart of the shops, "%navy" the same colour with a polished surface. Both are one material each.
What glows is on materials of its own that end in _glow, so that the clock can switch them.
"""
import math
import random

import bmesh
import bpy
from mathutils import Matrix
from osb_core import B, PALETTE, UP, V, collection, empty, export
from osb_street import S, bevelled
from osb_shops import Q, at, chart_uv

PALETTE.update({
    "finds_gloss": ("FFFFFF", .32, 0, 0, "shop", 1),
    "finds_brass": ("E2A548", .34, .55), "finds_gold": ("FFC445", .26, .60), "finds_mirror": ("DCE6F0", .16, .75),
    "finds_glass": ("D6EEF6", .05, 0, 0, None, 1, .16), "finds_glint_glow": ("FFF4C8", .5, 0, 2.2),
})
BRASS, GOLD, GLASS, LAMP, WINDOW = "finds_brass", "finds_gold", "finds_glass", "shop_lamp_glow", "shop_window_glow"
FRONT = at(0, 0, 0, 0, math.pi / 2)                       # turns something made round z so that its top looks at the player
TURN = Matrix.Rotation(math.pi / 2, 4, 'Z')               # bevelled() pulls an outline along x; this turns it to face the player
FLIP = Matrix.Rotation(-math.pi / 2, 4, 'Z')              # the same, but the first number of the outline then runs along +x
TAU = 2 * math.pi


class F(Q):
    def tex(self, m):
        return None if m[0] in "@%" else S.tex(self, m)

    def soft(self, c, size, r, m, rot=None, n=2):
        S.soft(self, c, size, r, m, rot, n)

    def skin(self, rings, m, closed=True, caps=(True, True)):
        """Smooth skin over rings of equally many points. m is a material or a function (ring, point) that gives one."""
        n, o = len(rings[0]), len(self.v)
        self.v += [V(p) for r in rings for p in r]
        for i in range(len(rings) - 1):
            for j in range(n if closed else n - 1):
                k = (j + 1) % n
                self.f.append([o + i * n + j, o + i * n + k, o + (i + 1) * n + k, o + (i + 1) * n + j])
                self.m.append(self.mi(m(i, j) if callable(m) else m))
                self.s.append(True)
        for on, i in ((caps[0], 0), (caps[1], len(rings) - 1)):
            if on:
                self.f.append([o + i * n + j for j in range(n)])
                self.m.append(self.mi(m(min(i, len(rings) - 2), 0) if callable(m) else m))
                self.s.append(True)

    def body(self, secs, m, n=12, floor=None):
        """Animal body along y. secs: (y, height of the middle, half width, half height)."""
        rings = []
        for y, z, a, h in secs:
            ring = [V((a * math.cos(TAU * j / n), y, z + h * math.sin(TAU * j / n))) for j in range(n)]
            for p in ring:
                p.z = p.z if floor is None else max(p.z, floor)
            rings.append(ring)
        self.skin(rings, m)

    def paw(self, c, s, m, d=.02):
        """Paw print in relief that faces the street; s is its width."""
        x, y, z = c
        self.ball((x, y, z - .16 * s), (.27 * s, d, .23 * s), m, 10, 5)
        for px, pz, r in ((-.37, .12, .10), (-.14, .30, .115), (.14, .30, .115), (.37, .12, .10)):
            self.ball((x + px * s, y, z + pz * s), (r * s, d * .9, r * 1.25 * s), m, 7, 4)

    def make(self, name, coll, **kw):
        """All chart colours share two materials. Their shade runs softly from top to bottom, as on a sculpted thing."""
        pick, slots, use = {}, [], []
        for i, k in enumerate(self.m):
            m = self.mats[k]
            if m[0] in "@%":
                n, _, t = m[1:].partition(":")
                pick[i] = (n, float(t or 1))
                m = "finds_gloss" if m[0] == "%" else "shop_colours"
            if m not in slots:
                slots.append(m)
            use.append(slots.index(m))
        self.m, self.mats = use, slots
        ob = S.make(self, name, coll, **kw)
        me = ob.data
        uv = me.uv_layers[0].data
        zs = [v.co.z for v in me.vertices]
        lo, hi = min(zs), max(zs)
        for i, (n, t) in pick.items():
            for l in me.polygons[i].loop_indices:
                h = (me.vertices[me.loops[l].vertex_index].co.z - lo) / (hi - lo)
                uv[l].uv = chart_uv(n, t * (.93 + .11 * me.corner_normals[l].vector.z + .06 * h))
        return ob


def plinth(b, w, d, h, m="@walnut"):
    """Polished wooden foot with a moulding and a brass plate."""
    g = "%" + m[1:]
    b.rbox((0, 0, h * .24), (w, d, h * .48), g, .010)
    b.rbox((0, 0, h * .70), (w * .88, d * .88, h * .60), g, .014)
    b.rbox((0, -d * .44 - .002, h * .70), (w * .40, .008, h * .34), BRASS, .003)


def round_foot(b, r, h, m="%walnut"):
    b.lathe([(0, 0, m), (r - .008, 0, m), (r, .010, m), (r, h * .34, m), (r * .93, h * .48, m), (r * .84, h * .56, BRASS), (r * .84, h * .70, m), (r * .80, h * .94, m), (r * .76, h, m), (0, h, m)], 22)


def star(n, R, r, turn=0.0):
    return [((r if i % 2 else R) * -math.sin(turn + math.pi * i / n), (r if i % 2 else R) * math.cos(turn + math.pi * i / n)) for i in range(2 * n)]


def catmull(keys, n=5):
    k = [V(p) for p in keys]
    k = [k[0] * 2 - k[1]] + k + [k[-1] * 2 - k[-2]]
    out = []
    for i in range(1, len(k) - 2):
        for j in range(n):
            t = j / n
            a, b, c, d = k[i - 1:i + 3]
            out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [k[-2]]


# ---------------------------------------------------------------- the finds
def compass(b):
    plinth(b, .30, .24, .085)
    b.lathe([(.055, .08, BRASS), (.034, .10, BRASS), (.026, .125, BRASS), (0, .125, BRASS)], 14)
    c, R = V((0, 0, .30)), .185
    b.tube([c + V((R * math.cos(a), 0, R * math.sin(a))) for a in [math.pi * (1 + i / 14) for i in range(15)]], .016, BRASS, 8)
    for s in (-1, 1):
        b.lathe([(0, -.016, BRASS), (.026, -.016, BRASS), (.030, 0, BRASS), (.026, .016, BRASS), (0, .020, BRASS)], 12, at(s * (R + .004), 0, .30, 0, 0, math.pi / 2 * s))
    g = F(3)
    p = [(0, -.105), (.07, -.10), (.125, -.065), (.150, -.01), (.158, .015), (.170, .020), (.174, .032), (.170, .046), (.158, .052), (.150, .046)]
    g.lathe([(r, z, BRASS) for r, z in p] + [(.146, .030, "@cream"), (0, .030, "@cream")], 26, FRONT)
    g.lathe([(.146, .0305, "@navy"), (.132, .0315, "@navy")], 26, FRONT)
    g.relief(star(4, .098, .022, math.pi / 4), 0, -.034, BRASS, .003)
    g.relief(star(4, .122, .028), 0, -.038, "%navy", .004)
    g.relief([(0, .118), (-.020, 0), (.020, 0)], -.036, -.050, "%red", .003)
    g.relief([(0, -.118), (.020, 0), (-.020, 0)], -.036, -.050, "%white", .003)
    g.ball((0, -.052, 0), (.015, .012, .015), BRASS, 10, 6)
    b.merge(g, at(0, 0, .30, 0, math.radians(-38)))


def duck(b):
    y = "%sun"
    b.body([(.205, .232, .008, .006), (.185, .220, .045, .020), (.140, .185, .092, .055), (.075, .145, .128, .098), (0, .125, .146, .118), (-.070, .122, .142, .117), (-.130, .132, .110, .098), (-.165, .145, .062, .058), (-.180, .150, .010, .010)], y, 16, .006)
    b.ball((0, -.082, .292), (.112, .108, .104), y, 16, 10)
    for s in (-1, 1):
        b.ball((s * .132, .025, .150), (.030, .092, .058), "%sun:.93", 10, 7, xf=Matrix.Rotation(-.30, 4, 'X') @ Matrix.Rotation(s * .10, 4, 'Z'))
        b.ball((s * .044, -.176, .318), (.021, .013, .027), "%charcoal", 10, 7)
        b.ball((s * .044 - .007, -.187, .326), .0065, "%white", 6, 4)
    b.ball((0, -.205, .284), (.058, .058, .017), "%orange", 12, 7, xf=Matrix.Rotation(-.22, 4, 'X'))
    b.ball((0, -.194, .264), (.046, .046, .013), "%orange:.86", 12, 6, xf=Matrix.Rotation(.12, 4, 'X'))
    # the captain's cap, a little to one side
    k = F(2)
    k.lathe([(.090, -.030, "@navy"), (.094, -.024, "@navy"), (.092, .012, BRASS), (.095, .014, BRASS), (.093, .022, "@white"), (.118, .044, "@white"), (.124, .056, "@white"), (.116, .068, "@white"), (.070, .082, "@white"), (0, .086, "@white")], 20)
    rim = [math.radians(200 + 140 * i / 12) for i in range(13)]
    k.skin([[(r * math.cos(a) * w, r * math.sin(a), z - .030 * math.sin(i / 12 * math.pi)) for i, a in enumerate(rim)] for r, w, z in ((.088, 1, -.012), (.136, .88, -.012), (.140, .88, -.018), (.136, .88, -.024), (.088, 1, -.028))], "%charcoal", False, (False, False))
    g = F(1)
    g.relief(star(5, .024, .011), 0, -.012, GOLD, .003)
    k.merge(g, at(0, -.100, .036, 0, .25))
    b.merge(k, at(0, -.066, .404, 0, .02, .12))


def ship(b, s=1.0):
    """The little sailing boat in the bottle, along x."""
    o = F(1)
    rings = []
    for x, w, d in ((-.092, .020, .020), (-.082, .028, .030), (-.030, .034, .036), (.030, .031, .034), (.075, .016, .024), (.104, .003, .008)):
        t = .012 + .16 * max(0, abs(x) - .03)
        rings.append([(x, a * w, t - (1 - a * a) * d) for a in (-1, -.8, -.4, 0, .4, .8, 1)])
    o.skin(rings, lambda i, j: "%tomato" if 0 < j < 5 else "%white")
    o.rod((.008, 0, 0), (.008, 0, .150), .0042, "@oak_dark", 6)
    o.rod((.10, 0, .020), (.140, 0, .034), .003, "@oak_dark", 5)
    for pts, m in (([(-.002, .020), (-.002, .138), (-.040, .110), (-.080, .030)], "@paper"), ([(.018, .134), (.018, .032), (.120, .030)], "@paper:1.05")):
        c = sum((V(p) for p in pts), V((0, 0))) / len(pts)
        o.skin([[(x, .006, z) for x, z in pts], [(x, -.004, z) for x, z in pts], [(c.x + (x - c.x) * .5, -.016, c.y + (z - c.y) * .5) for x, z in pts]], m)
    o.relief([(.008, .150), (.008, .176), (-.034, .163)], .003, -.003, "%red", .001)
    b.merge(o, at(0, 0, 0, 0, 0, 0, s))


def bottle(b):
    z0, side = .190, at(0, 0, .190, 0, 0, math.pi / 2)
    b.rbox((0, 0, .016), (.36, .17, .032), "%walnut", .010)
    b.rbox((0, -.086, .016), (.12, .008, .020), BRASS, .003)
    for x in (-.115, .045):                                                       # cradle: two boards with a round hollow
        arc = [(.128 * math.cos(a), z0 + .128 * math.sin(a)) for a in [math.pi * (1.20 + .60 * i / 10) for i in range(11)]]
        out = [(-.082, .028), (.082, .028), (.120, arc[-1][1] + .012)] + arc[::-1] + [(-.120, arc[0][1] + .012)]
        b.solid(bevelled(out, x - .017, x + .017, .006, 2), "%oak")
    rings = []                                                                    # the sea fills the lower part of the bottle
    for x, k in ((-.205, .80), (-.190, .92), (-.10, .985), (0, .985), (.05, .97), (.085, .80)):
        r, a0 = .117 * k, math.asin(min(1, .030 / (.117 * k)))
        low = [(x, r * math.cos(t), z0 + r * math.sin(t)) for t in [-a0 - (math.pi - 2 * a0) * i / 9 for i in range(10)]]
        rings.append(low + [(x, y, z0 - .030 + .009 * math.sin(60 * x + 30 * y)) for y in (-r * .5, 0, r * .5)])
    b.skin(rings, lambda i, j: "%aqua" if j >= 9 else "%ocean")
    g = F(1)
    ship(g, .80)
    b.merge(g, at(-.070, -.01, z0 - .014, 0, .02, -.05))
    for x, y, w in ((-.155, -.034, .026), (-.02, -.040, .030), (.045, -.018, .022), (-.19, -.010, .02)):
        b.ball((x, y, z0 - .024), (w, .012, .008), "%white", 8, 5)
    p = [(0, -.225), (.080, -.225), (.108, -.215), (.122, -.190), (.122, .050), (.112, .085), (.080, .118), (.052, .140), (.042, .165), (.040, .205), (.050, .208), (.054, .220), (.050, .232), (.038, .234)]
    b.lathe([(r, z, GLASS) for r, z in p], 22, side, 80)
    b.lathe([(0, .195, "@canvas"), (.033, .195, "@canvas"), (.037, .258, "@canvas"), (.030, .266, "@canvas"), (0, .266, "@canvas")], 12, side)
    b.lathe([(.044, .170, "@red"), (.049, .176, "@red"), (.049, .192, "@red"), (.044, .198, "@red")], 14, side)
    for x0, x1, a, w in ((-.17, .02, 113, .007), (-.06, .035, 128, .004)):            # two painted highlights on the glass
        t = math.radians(a)
        b.tube([(x0 + (x1 - x0) * i / 6, .1235 * math.cos(t), z0 + .1235 * math.sin(t)) for i in range(7)], [w * k for k in (.1, .7, 1, 1, 1, .7, .1)], "%white", 5, flat=.4)


def gnome(b):
    skin = "skin_a"
    for s in (-1, 1):                                                             # sandals and bare feet
        b.ball((s * .058, -.030, .014), (.040, .066, .014), "@oak_dark", 9, 4)
        b.ball((s * .058, -.030, .034), (.032, .054, .022), skin, 9, 5)
        b.tube([(s * .058 - .036, -.040, .026), (s * .058 - .018, -.044, .054), (s * .058 + .018, -.044, .054), (s * .058 + .036, -.040, .026)], .008, "@red", 5)
        b.tube([(s * .056, -.004, .030), (s * .052, 0, .085)], .026, skin, 7)
        b.tube([(s * .050, .004, .070), (s * .048, .004, .13)], (.050, .056), "@ocean", 8)
    b.lathe([(0, .080, "@ocean"), (.088, .098, "@ocean"), (.104, .130, "@aqua"), (.116, .165, "@aqua"), (.112, .205, "@aqua"), (.086, .250, "@aqua"), (.056, .272, "@aqua"), (0, .275, "@aqua")], 14)
    for a, z in ((205, .235), (252, .224), (300, .236), (90, .230)):   # flowers on the shirt
        t = math.radians(a)
        c, n = V((.100 * math.cos(t), .100 * math.sin(t), z)), V((math.cos(t), math.sin(t), .5)).normalized()
        u = n.orthogonal().normalized()
        w = n.cross(u)
        for k in range(5):
            h = k * TAU / 5
            b.ball(c + (u * math.cos(h) + w * math.sin(h)) * .012, .0095, "@pink" if a % 100 else "@sun", 4, 3)
        b.ball(c + n * .006, .007, "@white", 4, 3)
    f0 = len(b.f)                                                                 # swimming ring
    b.ring((0, 0, .158), (0, 0, 1), .124, .040, "%sun", 18, 8)
    for k in range(f0, len(b.f)):
        if ((k - f0) // 8) % 6 < 3:
            b.m[k] = b.mi("%white")
    # one hand on the hip, the other with an ice cream
    b.tube([(-.082, -.004, .235), (-.140, .004, .220), (-.158, -.016, .206)], (.032, .031, .026), "@aqua", 8)
    b.ball((-.158, -.034, .204), .025, skin, 7, 5)
    b.tube([(.082, -.004, .238), (.138, -.024, .226), (.158, -.058, .242)], (.032, .031, .026), "@aqua", 8)
    b.ball((.160, -.072, .252), .026, skin, 7, 5)
    b.lathe([(0, -.055, "@canvas"), (.024, .015, "@canvas"), (.026, .020, "@canvas"), (0, .022, "@canvas")], 10, at(.162, -.086, .285, 0, .1, .1))
    b.ball((.166, -.090, .315), .031, "@icing", 8, 5)
    b.ball((.168, -.091, .345), .024, "@mint", 8, 5)
    b.ball((.170, -.092, .371), .009, "%berry", 7, 5)
    # head, beard, sunglasses, hat
    b.ball((0, -.006, .318), (.074, .070, .066), skin, 12, 7)
    b.ball((0, -.080, .312), (.021, .020, .019), skin, 9, 6)
    for s in (-1, 1):
        b.ball((s * .074, .004, .316), (.014, .018, .022), skin, 8, 5)
        b.soft((s * .033, -.071, .333), (.052, .020, .036), .010, "%charcoal", Matrix.Rotation(s * -.32, 3, 'Z'), 1)
        b.tube([(s * .056, -.062, .336), (s * .076, -.014, .336)], .0045, "%charcoal", 5)
        b.ball((s * .024, -.080, .293), (.030, .016, .013), "@white", 9, 5, xf=Matrix.Rotation(s * .35, 4, 'Y'))     # moustache
        b.slab((s * .033 - .008, -.0835, .340), (.018, .002, .006), "%white", "F", s * -.32)
    b.rod((-.014, -.078, .338), (.014, -.078, .338), .005, "%charcoal", 5)
    rings = []
    for y, w, d, z in ((.012, .066, .022, .316), (0, .072, .036, .290), (-.004, .062, .042, .262), (-.006, .042, .036, .232), (-.008, .016, .020, .206)):
        rings.append([(w * math.cos(t), -.040 + y - d * math.sin(t), z - .006 * math.cos(5 * t)) for t in [math.pi * (-.12 + 1.24 * i / 12) for i in range(13)]])
    b.skin(rings, "@white")
    hat = catmull([(0, .004, .352), (.002, .010, .395), (.012, .020, .440), (.034, .026, .478), (.062, .024, .496)], 3)
    b.tube(hat, [.082 * (1 - i / 12) ** .85 + .007 for i in range(len(hat))], "@red", 12)
    b.ring((0, .004, .354), (0, .10, 1), .076, .0135, "@red:.9", 14, 6)
    b.ball(hat[-1] + V((.006, 0, .002)), .015, "@white", 8, 6)


def golf_ball(b):
    round_foot(b, .115, .075)
    b.lathe([(.020, .07, "%white"), (.017, .10, "%white"), (.019, .145, "%white"), (.034, .168, "%white"), (.062, .186, "%white"), (.066, .194, "%white"), (0, .186, "%white")], 16)
    # forty-two big round dimples: a bowl round every corner of a coarse ball, and the skin that is left between them
    bm, R, c = bmesh.new(), .132, V((0, 0, .188 + .132 * .955))
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1)
    rim, skin = {}, []
    for f in bm.faces:
        q = [v.co.normalized() for v in f.verts]
        ids, heart, ring = [v.index for v in f.verts], sum(q, V((0, 0, 0))).normalized(), []
        for k in range(3):
            i, p = ids[k], q[k]
            for key, to in ((ids[k - 1], q[k - 1]), ((f.index,), heart), (ids[(k + 1) % 3], q[(k + 1) % 3])):
                d = to - p * to.dot(p)
                rim[(i, key)] = (p + d.normalized() * .235).normalized()
                ring.append((i, key))
        skin.append(ring)
    keys = {k: n for n, k in enumerate(rim)}
    o = len(b.v)
    b.add([c + p * R for p in rim.values()], [[keys[k] for k in ring] for ring in skin], GOLD, True)
    for n, p in enumerate(rim.values()):
        b.nv[o + n] = p
    for v in bm.verts:
        p = v.co.normalized()
        a = p.orthogonal().normalized()
        w = p.cross(a)
        ring = sorted((q for k, q in rim.items() if k[0] == v.index), key=lambda q: math.atan2(q.dot(w), q.dot(a)))
        o, n = len(b.v), len(ring)
        b.add([c + q * R for q in ring] + [c + p * R * .925], [[k, (k + 1) % n, n] for k in range(n)], GOLD, True)
        for k, q in enumerate(ring):
            b.nv[o + k] = (p - (q - p).normalized() * 1.05).normalized()
        b.nv[o + n] = p
    bm.free()
    b.rbox((0, -.105, .047), (.085, .012, .024), BRASS, .003)


def ukulele(b):
    o = F(4)
    half = catmull([(.0, 0), (.070, .006), (.112, .050), (.116, .105), (.094, .150), (.070, .182), (.074, .216), (.084, .246), (.070, .286), (.034, .304), (.0, .306)], 2)
    line = [(p.x, p.y) for p in half] + [(-p.x, p.y) for p in half[1:-1]][::-1]
    o.solid(bevelled(line, -.030, .034, .009, 2), "%walnut", TURN)
    o.relief([(x * .93, .153 + (z - .153) * .945) for x, z in line], -.025, -.042, "%oak_light", .004)
    o.lathe([(0, .0430, "@charcoal"), (.032, .0430, "%cream"), (.032, .046, "%cream"), (.041, .046, "%cream"), (.041, .040, "%cream")], 18, at(0, 0, .190, 0, math.pi / 2))
    o.rbox((0, -.048, .078), (.092, .018, .020), "%walnut:.8", .005)
    o.rbox((0, -.058, .083), (.074, .006, .008), "@white", .002)
    o.rbox((0, -.028, .345), (.040, .030, .150), "%oak_dark", .010)
    o.rbox((0, -.046, .322), (.034, .012, .190), "%walnut:.7", .003)
    for i in range(6):
        o.rbox((0, -.0525, .412 - .029 * i), (.032, .003, .004), BRASS, .001)
    head = [(-.022, .412), (.022, .412), (.036, .440), (.033, .486), (.012, .480), (0, .490), (-.012, .480), (-.033, .486), (-.036, .440)]
    o.solid(bevelled(head, -.012, .012, .004, 2), "%walnut", Matrix.Translation((0, -.026, 0)) @ TURN)
    for s in (-1, 1):
        for z in (.440, .466):
            o.rod((s * .032, -.026, z), (s * .050, -.026, z), .004, BRASS, 6, .001)
            o.ball((s * .056, -.026, z), (.008, .007, .010), "%cream", 6, 4)
    for i in range(4):
        x = -.0105 + .007 * i
        o.rod((x * 1.5, -.062, .083), (x, -.055, .414), .0016, "@white", 4, 0, False)
    g = F(7)                                                                      # a flower for the strap button
    for k in range(5):
        h = k * TAU / 5
        g.ball((.021 * math.cos(h), -.004, .021 * math.sin(h)), (.017, .008, .017), "@pink", 6, 4)
    g.ball((0, -.012, 0), .010, "@sun", 8, 5)
    o.merge(g, at(.074, -.040, .268, 0, 0, .3))
    b.merge(o, at(0, .012, .030, 0, math.radians(-7), 0, .93))
    b.rbox((0, -.005, .014), (.22, .13, .028), "%oak", .009)
    for s in (-1, 1):
        b.tube([(s * .055, -.030, .02), (s * .062, -.058, .034), (s * .062, -.064, .058)], .008, BRASS, 7)
    b.tube([(0, .045, .02), (0, .080, .12), (0, .066, .22)], .008, BRASS, 7)


def snow_globe(b):
    round_foot(b, .135, .100)
    b.rbox((0, -.121, .066), (.105, .012, .028), BRASS, .003)
    c, R = V((0, 0, .262)), .172
    b.lathe([(.126, .098, BRASS), (.132, .106, BRASS), (.128, .118, BRASS), (.120, .122, BRASS)], 24)
    b.lathe([(.120, .120, "@white:.95"), (.137, .160, "@white"), (.128, .176, "@white"), (.07, .194, "@white"), (0, .198, "@white")], 22)

    def home(x, y, z, w, d, h, wall, roof, rz=0.0, awning=None):
        o = F(1)
        o.rbox((0, 0, h / 2 - .008), (w, d, h + .016), wall, .004)
        o.solid(bevelled([(-w * .62, h - .004), (w * .62, h - .004), (0, h + w * .52)], -d * .60, d * .60, .003, 1), roof, TURN)
        o.ball((0, 0, h + w * .46), (w * .20, d * .60, w * .13), "@white", 8, 5)
        o.rbox((0, -d / 2, h * .28), (w * .26, .006, h * .56), "@oak_dark", .001)
        for s in (-1, 1):
            o.rbox((s * w * .30, -d / 2, h * .62), (w * .22, .006, h * .26), WINDOW, .001)
        if awning:
            o.rbox((0, -d / 2 - .010, h * .44), (w * 1.02, .024, .006), awning, .002, 0, .5)
        b.merge(o, at(x, y, z, rz))
    home(-.066, .010, .182, .078, .064, .066, "@cream", "@tomato", .35, "@sun")
    home(.010, .050, .188, .074, .064, .108, "@sky", "@navy")
    home(.078, .004, .180, .070, .060, .056, "@icing", "@teal", -.45)
    for x, y, s in ((-.018, -.052, 1.0), (.050, -.060, .72), (-.088, -.036, .66)):
        o = F(1)
        o.rod((0, 0, -.01), (0, 0, .02), .006, "@oak_dark", 5, .001)
        for r, z in ((.030, .012), (.024, .034), (.016, .056)):
            o.lathe([(0, z, "@leaf_deep"), (r, z - .004, "@leaf_deep"), (r * .96, z + .004, "@leaf"), (.004, z + .034, "@white"), (0, z + .036, "@white")], 7)
        b.merge(o, at(x, y, .180, 0, 0, 0, s))
    r = random.Random(3)
    for i in range(16):
        a, z = r.uniform(0, TAU), r.uniform(-.02, .145)
        q = math.sqrt(max(0, (R * .90) ** 2 - z * z)) * r.uniform(.45, 1)
        b.ball(c + V((q * math.cos(a), q * math.sin(a), z)), r.uniform(.0040, .0065), "@white", 4, 2)
    n = 9
    e0 = math.asin((.118 - c.z) / R)
    b.lathe([(R * math.cos(e), c.z + R * math.sin(e), GLASS) for e in [e0 + (math.pi / 2 - e0) * i / n for i in range(n)]] + [(0, c.z + R, GLASS)], 22)
    for a, e0, e1, w in ((-150, 24, 62, .008), (-162, 26, 46, .0045)):
        t = math.radians(a)
        b.tube([c + V((math.cos(t) * math.cos(e), math.sin(t) * math.cos(e), math.sin(e))) * (R + .001) for e in [math.radians(e0 + (e1 - e0) * i / 7) for i in range(8)]], [w * k for k in (.1, .65, .95, 1, 1, .95, .65, .1)], "%white", 5, flat=.5)


def lighthouse(b):
    r = random.Random(8)
    for x, y, s in ((-.085, -.02, .066), (.075, -.045, .060), (.02, .06, .080), (-.02, -.085, .056), (.10, .04, .048), (-.09, .06, .052)):
        b.ball((x, y, s * .50), (s * 1.15, s, s * .78), "@grey", 9, 5, xf=Matrix.Rotation(r.uniform(0, 3), 4, 'Z'))
    for p in b.v:
        p.z = max(p.z, 0)
    b.lathe([(.10, .03, "@leaf"), (.105, .060, "@leaf"), (.090, .074, "@leaf"), (0, .078, "@leaf")], 18)
    prof, z, top = [], .070, .330
    for i in range(5):
        for k in range(2):
            t = (i + k / 2) / 5
            prof.append((.082 - .034 * t ** .8, z + (top - z) * t, "%tomato" if i % 2 else "%white"))
    b.lathe(prof + [(.048, top, "@iron")], 20, None, 60)
    b.lathe([(.048, .322, "@iron"), (.074, .340, "@iron"), (.080, .344, "@iron"), (.080, .356, "@iron"), (0, .358, "@iron")], 20)
    for i in range(10):
        a = TAU * i / 10
        b.rod((.073 * math.cos(a), .073 * math.sin(a), .354), (.073 * math.cos(a), .073 * math.sin(a), .392), .0035, "@iron", 5, caps=False)
    b.ring((0, 0, .392), (0, 0, 1), .073, .0050, "%white", 18, 5)
    b.lathe([(.040, .356, LAMP), (.042, .420, LAMP), (0, .421, LAMP)], 12)
    for i in range(6):
        a = TAU * i / 6
        b.rod((.043 * math.cos(a), .043 * math.sin(a), .354), (.043 * math.cos(a), .043 * math.sin(a), .422), .0045, "@iron", 4, caps=False)
    b.lathe([(0, .418, "%tomato"), (.056, .418, "%tomato"), (.060, .426, "%tomato"), (.046, .446, "%tomato"), (.022, .462, "%tomato"), (.010, .468, BRASS), (.013, .478, BRASS), (.008, .488, BRASS), (.002, .505, BRASS), (0, .506, BRASS)], 14)
    b.rbox((0, -.080, .098), (.040, .016, .060), "@oak_dark", .006)                 # door with a round top and a step
    b.lathe([(0, -.008, "@oak_dark"), (.020, -.008, "@oak_dark"), (.020, .008, "@oak_dark"), (0, .008, "@oak_dark")], 14, at(0, -.080, .128, 0, math.pi / 2))
    b.ball((.011, -.090, .10), .0045, BRASS, 6, 4)
    b.rbox((0, -.094, .072), (.062, .040, .014), "@grey", .004)
    for z in (.195, .272):
        q = F(1)
        q.lathe([(0, .004, WINDOW), (.0125, .004, "%navy"), (.0125, .010, "%navy"), (.018, .010, "%navy"), (.018, 0, "%navy")], 12, FRONT)
        b.merge(q, at(0, -(.082 - .034 * ((z - .07) / .26) ** .8), z))


def camera(b):
    b.soft((0, 0, .105), (.340, .120, .200), .034, "@slate", None, 3)
    b.soft((0, 0, .202), (.344, .124, .046), .018, BRASS)
    b.soft((0, 0, .022), (.344, .124, .034), .015, BRASS)
    # lens: three rings, each deeper, and a bright eye
    p = [(.092, -.01, BRASS), (.096, .030, BRASS), (.092, .040, BRASS), (.080, .042, "%charcoal"), (.080, .088, "%charcoal"), (.076, .094, BRASS), (.080, .098, BRASS), (.080, .116, BRASS), (.074, .122, BRASS), (.066, .120, "%charcoal"), (.056, .096, "%dusk"), (.050, .094, "%ocean"), (.034, .104, "%ocean:.8"), (.016, .110, "%ocean:.7"), (0, .112, "%ocean:.7")]
    b.lathe(p, 26, at(.030, -.050, .108, 0, math.pi / 2), 60)
    b.ball((.006, -.156, .134), (.012, .006, .009), "%white", 8, 5)
    b.ball((.052, -.158, .086), (.006, .004, .005), "%sky", 6, 4)
    # viewfinder, dials and shutter
    b.soft((.030, .005, .248), (.110, .090, .060), .014, "@slate")
    b.rbox((.030, -.042, .250), (.070, .008, .034), BRASS, .003)
    b.rbox((.030, -.045, .250), (.054, .008, .022), "%dusk", .002)
    b.lathe([(.024, .220, BRASS), (.026, .226, BRASS), (.026, .240, BRASS), (.022, .246, BRASS), (0, .246, BRASS)], 14, at(.125, 0, 0))
    b.lathe([(.011, .240, "%red"), (.012, .254, "%red"), (.008, .259, "%red"), (0, .260, "%red")], 10, at(.125, 0, 0))
    b.rod((-.112, .01, .215), (-.112, .01, .300), .012, BRASS, 8)                    # the flash: a dish on a post
    g = F(1)
    g.lathe([(0, -.040, BRASS), (.030, -.036, BRASS), (.062, -.014, BRASS), (.078, .016, BRASS), (.082, .020, BRASS), (.080, .026, BRASS), (.074, .022, "finds_mirror"), (.052, -.004, "finds_mirror"), (.020, -.022, "finds_mirror"), (0, -.024, "finds_mirror")], 20, FRONT)
    g.ball((0, -.006, 0), .021, "%paper", 10, 7)
    b.merge(g, at(-.112, .004, .345, 0, -.10))
    for s in (-1, 1):                                                              # strap
        b.ring((s * .176, 0, .180), (0, 1, 0), .012, .0045, BRASS, 10, 5)
    b.tube(catmull([(-.182, 0, .172), (-.212, .010, .10), (-.222, .040, .020), (-.170, .110, .010), (0, .135, .010), (.150, .120, .012), (.226, .060, .030), (.216, .010, .10), (.182, 0, .172)], 3), .010, "@oak_dark", 6)


def slab_of(pts, t, bev=.004, seg=1):
    """A flat, thick shape that faces the player: pts are (x, z)."""
    return bevelled(pts, -t, t, bev, seg)


def salmon(b):
    n = 14
    path = catmull([(-.225, 0, .235), (-.150, 0, .305), (-.040, 0, .345), (.080, 0, .325), (.170, 0, .262), (.222, 0, .200)], 4)
    size = [(.012, .030), (.014, .026), (.016, .028), (.021, .034), (.027, .044), (.034, .055), (.041, .066), (.047, .075), (.051, .082), (.053, .087), (.054, .089), (.054, .089), (.053, .087), (.051, .083), (.048, .077), (.044, .070), (.039, .061), (.033, .051), (.026, .039), (.017, .025), (.006, .009)]
    rings = []
    for i, p in enumerate(path):
        t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        up = V((-t.z, 0, t.x))
        w, h = size[i]
        rings.append([p + up * h * math.sin(TAU * j / n) + V((0, w, 0)) * math.cos(TAU * j / n) for j in range(n)])

    def paint(i, j):
        s = math.sin((j + .5) * TAU / n)
        k = ("", ":.92")[(i + (1 if abs(s) > .6 else 0)) % 2]                          # the knife left a facet at every cut
        return "@teal" + k if s > (.05 if i >= 16 else .55) else "@rose" + k if s > -.15 and i < 16 else "@oak_light" + k
    b.skin(rings, paint)

    def fin(pts, x, z, rot, y=0.0, lean=0.0):
        n = len(pts)
        soft = [(p.x, p.y) for i in range(n) for p in catmull([pts[i - 1], pts[i], pts[(i + 1) % n], pts[(i + 2) % n]], 3)[3:6]]      # rounded by the knife
        b.solid(slab_of(soft, .009, .005), "@oak_light:.86", at(x, y, z, 0, 0, rot) @ Matrix.Rotation(lean, 4, 'X') @ FLIP)
    fin([(.02, -.024), (.03, .024), (-.030, .072), (-.080, .100), (-.060, .035), (-.052, 0), (-.060, -.035), (-.080, -.100), (-.030, -.072)], -.225, .232, -.78)
    fin([(-.045, -.01), (.045, -.01), (.030, .040), (-.050, .068), (-.062, .055)], -.030, .425, -.08)
    fin([(-.018, -.008), (.018, -.008), (.004, .024), (-.022, .028)], -.140, .350, -.62)
    fin([(-.040, -.050), (-.010, -.040), (.026, .012), (-.026, .012)], -.095, .262, -.40)
    for s in (-1, 1):
        fin([(-.036, -.058), (-.012, -.050), (.020, .012), (-.012, .012)], .070, .268, .35, s * .046, -s * .5)
        b.lathe([(0, .010, "%charcoal"), (.007, .008, BRASS), (.013, .004, BRASS), (.014, -.004, BRASS)], 12, at(.170, s * .033, .274, 0, -s * math.pi / 2, 0, 1.35))
        b.tube([(.128 + .020 * math.cos(a), s * (.0455 - .004 * abs(a - math.pi)), .277 + .052 * math.sin(a)) for a in [math.pi * (.62 + .76 * i / 6) for i in range(7)]], .0042, "@oak_dark", 5)
        b.tube([(.223, s * .007, .206), (.205, s * .020, .212), (.188, s * .0275, .226)], (.003, .004, .002), "@oak_dark", 5)
    b.rbox((0, 0, .022), (.30, .13, .044), "%walnut", .012)                          # base with carved waves
    b.rbox((0, -.066, .022), (.11, .008, .024), BRASS, .003)
    b.rod((-.010, 0, .04), (-.004, 0, .275), .0095, BRASS, 8)
    for y, m, dx in ((-.030, "@aqua", 0), (.030, "@ocean", .28)):
        top = [(-.135 + .27 * i / 24, .060 + .034 * abs(math.sin(math.pi * (i / 8 + dx))) ** .8 + .018 * math.sin(math.pi * i / 24)) for i in range(25)]
        b.solid(slab_of([(-.135, .040), (.135, .040)] + top[::-1], .012), m, at(0, y, 0) @ FLIP)


def teapot(b):
    t = "%teal_light"
    b.lathe([(0, 0, "%teal"), (.080, 0, "%teal"), (.086, .008, "%teal"), (.082, .022, t), (.120, .050, t), (.150, .095, t), (.156, .135, "%cream"), (.150, .168, t), (.128, .208, t), (.092, .236, t), (.082, .240, "%teal"), (.084, .248, "%teal"), (.076, .252, "%teal"), (0, .252, "%teal")], 24, None, 60)
    b.lathe([(.078, .250, t), (.080, .256, t), (.066, .272, t), (.030, .286, t), (.014, .290, "%cream"), (.012, .298, "%cream"), (.022, .306, "%cream"), (.026, .318, "%cream"), (.018, .332, "%cream"), (0, .336, "%cream")], 16, None, 75)
    for i in range(14):
        a = TAU * (i + .5) / 14
        b.ball((.1535 * math.cos(a), .1535 * math.sin(a), .1515), .0095, "%tomato", 5, 3)
    spout = catmull([(-.125, 0, .085), (-.178, 0, .110), (-.200, 0, .165), (-.236, 0, .222)], 4)
    b.tube(spout, [.046 - .028 * (i / (len(spout) - 1)) ** .7 for i in range(len(spout))], t, 12, (True, False))
    b.lathe([(.018, -.004, "%cream"), (.024, 0, "%cream"), (.024, .008, "%cream"), (.014, .009, "@charcoal"), (0, .004, "@charcoal")], 12, Matrix.Translation(spout[-1]) @ (spout[-1] - spout[-2]).to_track_quat('Z', 'Y').to_matrix().to_4x4())
    h = catmull([(.120, 0, .205), (.180, 0, .226), (.226, 0, .188), (.212, 0, .120), (.140, 0, .078)], 4)
    b.tube(h, [.014 + .005 * math.sin(math.pi * i / (len(h) - 1)) for i in range(len(h))], "%teal", 9)
    for s in (-1, 1):                                                              # a painted hydrangea on each side
        for dx, dz, m in ((0, .012, "%pink"), (-.024, 0, "%rose"), (.024, 0, "%pink"), (-.012, -.018, "%pink"), (.013, -.018, "%rose"), (0, -.002, "%icing")):
            z = .092 + dz
            b.ball((dx, -s * math.sqrt((.150 - .5 * max(0, .095 - z)) ** 2 - dx * dx), z), (.015, .006, .015), m, 6, 4)
        for d in (-1, 1):
            b.ball((d * .046, -s * .139, .080), (.018, .006, .009), "%leaf", 8, 4, xf=Matrix.Rotation(-d * .35, 4, 'Y'))


def cuckoo(b):
    w = "@oak_dark"
    b.rbox((0, .015, .285), (.200, .110, .200), "@oak", .012)
    b.rbox((0, .010, .186), (.230, .130, .024), w, .008)
    b.solid(bevelled([(-.100, .378), (.100, .378), (0, .470)], -.040, .070, .006, 1), "@oak", FLIP)
    a = math.atan2(.80, 1)
    for s in (-1, 1):                                                              # roof: two boards with rows of shingles
        for k in range(3):
            u = .028 + .050 * k
            b.rbox((s * u, .010, .490 - u * .80 + .004 * (2 - k)), (.078, .168, .016), "@brick_red:.9" if k == 1 else "@brick_red", .005, 0, 0, s * a)
        b.rbox((s * .075, -.076, .424), (.190, .014, .024), "@cream", .005, 0, 0, s * a)
    b.ball((0, -.080, .490), (.018, .012, .018), "@cream", 10, 6)
    for s in (-1, 1):                                                              # leaves, as on every self-respecting clock
        for x, z, L in ((.096, .375, .075), (.100, .320, .072), (.096, .265, .066), (.060, .212, .062)):
            d = V((s * .45, -.15, -1 if z > .23 else -.5)).normalized()
            p = V((s * x, -.050, z))
            b.broad(p, p + d * L, (s * .15, -1, .15), L * .62, "@leaf", "@leaf_deep")
        b.ball((s * .100, -.060, .205), .013, "%berry", 8, 5)
    b.lathe([(.072, -.004, w), (.078, .006, w), (.074, .016, w), (.066, .018, w), (.062, .012, "@cream"), (0, .012, "@cream")], 24, at(0, -.040, .262, 0, math.pi / 2))
    for k in range(12):
        t = TAU * k / 12
        b.slab((.054 * math.sin(t), -.053, .262 + .054 * math.cos(t)), (.006, .005, .006) if k % 3 else (.010, .006, .010), w)
    for t, L, r in ((math.radians(-52), .030, .0045), (math.radians(60), .042, .0035)):
        b.tube([(0, -.058, .262), (L * .8 * math.sin(t), -.058, .262 + L * .8 * math.cos(t)), (L * math.sin(t), -.058, .262 + L * math.cos(t))], (r, r, .001), "@charcoal", 5)
    b.ball((0, -.059, .262), .007, BRASS, 8, 5)
    b.rbox((0, -.042, .392), (.062, .008, .066), "@charcoal", .003)                   # the bird is out
    for s in (-1, 1):
        b.rbox((s * .046, -.054, .392), (.034, .007, .066), "@tomato", .003, s * .45)
    b.rod((0, -.03, .366), (0, -.108, .366), .006, w, 6)
    o = F(1)
    o.body([(.052, .012, .004, .003), (.034, .010, .014, .006), (.012, .012, .022, .019), (-.010, .018, .023, .023), (-.026, .022, .015, .016), (-.032, .024, .003, .003)], "%sky", 10)
    o.ball((0, -.020, .048), .0205, "%sky", 10, 7)
    o.lathe([(.0075, 0, "%sun"), (0, .026, "%sun")], 7, at(0, -.037, .050, 0, math.pi / 2 - .25))
    o.lathe([(.0070, 0, "%sun:.9"), (0, .022, "%sun:.9")], 7, at(0, -.036, .043, 0, math.pi / 2 + .35))
    for s in (-1, 1):
        o.ball((s * .012, -.034, .056), .0042, "%charcoal", 6, 4)
        o.ball((s * .021, .006, .018), (.005, .020, .011), "%ocean", 7, 5)
    b.merge(o, at(0, -.082, .374, 0, 0, 0, 1.12))
    b.rod((0, 0, .18), (0, 0, .070), .0045, BRASS, 6, .001)                          # pendulum and two fir cones on chains
    b.lathe([(0, -.008, BRASS), (.030, -.006, BRASS), (.034, 0, BRASS), (.028, .008, BRASS), (0, .012, BRASS)], 18, at(0, 0, .046, 0, math.pi / 2))
    for s, z in ((-1, .034), (1, .064)):
        x = s * .066
        for k in range(int((.178 - z - .040) / .011)):
            b.ball((x, 0, z + .044 + .011 * k), .0045, BRASS, 4, 2)
        for k in range(5):
            rr, q = (.012, .021, .024, .021, .013)[k], z + .012 * k - .028
            b.lathe([(rr * .5, q - .004, w), (rr, q, "@walnut"), (rr * .7, q + .013, "@walnut"), (0, q + .014, w)], 7, at(x, 0, 0))
    low = min(p.z for p in b.v)
    for p in b.v:
        p.z -= low


def pirate_hat(b):
    nu, nv, W, H = 16, 3, .245, .285

    def panel(sg, high, m):
        """One turned-up side of the hat, from tip to tip; sg -1 is the front."""
        rings, edge = [], []
        for i in range(nu + 1):
            u = -1 + 2 * i / nu
            low = .010 + .050 * abs(u) ** 2.6
            top = low + .022 + high * max(0, math.cos(math.pi / 2 * u)) ** 1.25
            flat = max(0, 1 - u * u)
            bulge = .118 * flat ** .75
            out, inn = [], []
            for k in range(nv + 1):
                t = k / nv
                x, y, z = W * u * (1 + .02 * t), bulge * (1 - .10 * t) + .030 * t * t * flat, low + (top - low) * t
                out.append(V((x, sg * (y + .007), z)))
                inn.append(V((x, sg * (y - .007), z)))
            edge.append(V((W * u * 1.02, sg * (bulge * .90 + .030 * flat), top + .002)))
            rings.append(out + inn[::-1])
        b.skin(rings, m)
        b.tube(edge, .0085, GOLD, 7)
    panel(1, H * .84, "@slate:.72")
    panel(-1, H, "@slate:.82")
    b.ball((0, 0, .075), (.128, .108, .150), "@slate:.78", 12, 6)
    for p in b.v:
        p.z = max(p.z, 0)
    b.lathe([(.120, .004, "@red"), (.127, .010, "@red"), (.127, .040, "@red"), (.120, .048, "@red")], 22, Matrix.Diagonal((1.0, .86, 1, 1)))
    y = -.133                                                                      # the flag of this captain: a paw over two crossed bananas
    for s in (-1, 1):
        P = [(s * (-.078 + .156 * i / 8), y - .010 - .004 * s + .018 * (abs(i - 4) / 4) ** 2, .060 + .007 * i - .020 * math.sin(math.pi * i / 8)) for i in range(9)]
        b.tube(P, [.004, .009, .0125, .0145, .015, .0145, .0125, .009, .005], "%sun", 8, flat=.75)
        for e in (0, -1):
            b.ball(P[e], .0055, "@oak_dark", 6, 4)
    b.paw((0, y - .014, .166), .128, "@white", .014)
    spine = catmull([(.126, -.080, .110), (.166, -.060, .215), (.200, -.030, .300), (.252, .010, .335)], 3)        # plume
    b.tube(spine, [.006] * (len(spine) - 1) + [.002], "@cream", 5)
    for i in range(1, len(spine)):
        d = (spine[i] - spine[i - 1]).normalized()
        L = .078 * math.sin(math.pi * (.22 + .66 * i / len(spine))) + .012
        for s in (-1, 1):
            b.broad(spine[i] - d * .012, spine[i] + (V((-d.z, 0, d.x)) * s * .80 + d * .75).normalized() * L, (.15 * s, -1, .1), .036, "@tomato", "@tomato:.86", None, .05, .10)
    b.broad(spine[-1] - d * .01, spine[-1] + d * .05, (0, -1, .1), .040, "@tomato", "@tomato:.86", None, .05, .10)
    b.lathe([(0, -.006, GOLD), (.020, -.004, GOLD), (.022, .002, GOLD), (.014, .008, "%red"), (0, .012, "%red")], 14, at(.128, -.108, .112, .55, math.pi / 2))


def disco_ball(b):
    r, M = random.Random(14), "finds_mirror"
    b.lathe([(0, 0, "%charcoal"), (.095, 0, "%charcoal"), (.100, .008, "%charcoal"), (.096, .022, M), (.070, .034, M), (.030, .044, M), (.020, .070, M), (.034, .092, M), (.070, .110, M), (.074, .118, M), (0, .100, M)], 24, None, 40)
    c, R, rows = V((0, 0, .265)), .165, 13
    b.ball(c, R * .965, "@slate:.8", 18, 12)
    for i in range(rows):
        e0, e1 = max(-math.pi / 2 + math.pi * (i + .02) / rows, -math.pi / 2 + .10), min(-math.pi / 2 + math.pi * (i + .98) / rows, math.pi / 2 - .10)
        mid = (e0 + e1) / 2
        n = max(5, round(TAU * math.cos(mid) * rows / math.pi))
        for j in range(n):
            a0, a1 = TAU * (j + .04) / n, TAU * (j + .96) / n
            p = lambda a, e: c + V((math.cos(e) * math.cos(a), math.cos(e) * math.sin(a), math.sin(e))) * R
            nrm = (p((a0 + a1) / 2, mid) - c).normalized() + V((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1))) * .16
            k = r.random()
            b.quad([p(a0, e0), p(a1, e0), p(a1, e1), p(a0, e1)], nrm, M if k < .66 else "%white" if k < .76 else "%sky" if k < .85 else "%pink" if k < .93 else "%sun")
    b.lathe([(.030, .424, BRASS), (.032, .432, BRASS), (.022, .444, BRASS), (0, .446, BRASS)], 14)
    b.ring((0, 0, .460), (0, 1, 0), .015, .005, BRASS, 14, 6)


def pineapple(b):
    b.lathe([(0, 0, "%white"), (.066, 0, "%white"), (.054, .014, "%white"), (.110, .026, "%white"), (.128, .036, "%white"), (.130, .043, GOLD), (.122, .044, "%white"), (.080, .034, "%white"), (0, .034, "%white")], 24)
    c, rx, rz = V((0, 0, .172)), .108, .140
    shape = lambda a, e: c + V((rx * math.cos(e) ** .85 * math.cos(a), rx * math.cos(e) ** .85 * math.sin(a), rz * math.sin(e)))
    b.ball(c, (rx * .97, rx * .97, rz * .97), "@oak_dark", 14, 10)
    rows = 10
    for i in range(rows):                                                          # rows of plump scales, each a cushion with a thorn
        e = -1.22 + 2.36 * (i + .5) / rows
        n = 13 if 1 < i < 8 else 10 if i in (1, 8) else 8
        he, ha = 1.42 / rows, math.pi / n * 1.06
        for j in range(n):
            a = TAU * (j + .5 * (i % 2)) / n
            q = [shape(a, max(-1.5, e - he)), shape(a + ha, e), shape(a, min(1.5, e + he)), shape(a - ha, e)]
            mid = shape(a, e)
            nn = mid - c
            nn = V((nn.x / rx ** 2, nn.y / rx ** 2, nn.z / rz ** 2)).normalized()
            o = len(b.v)
            b.add(q + [mid + nn * .017], [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4]], "@sun" if (i + j) % 3 else "@orange:1.05", True)
            for k in range(4):
                b.nv[o + k] = (nn + (q[k] - mid).normalized() * .95).normalized()
            b.nv[o + 4] = nn
    for k, (n, z, L, lean, w) in enumerate(((8, .292, .110, 1.10, .046), (8, .300, .150, .70, .044), (7, .308, .172, .40, .040), (4, .312, .185, .14, .034))):
        for j in range(n):
            a = TAU * (j + .5 * (k % 2)) / n
            d = V((math.cos(a), math.sin(a), 0))
            root = V((0, 0, z)) + d * .030
            b.broad(root, root + (d * math.sin(lean) + UP * math.cos(lean)) * L, UP * (math.sin(lean) + .2) - d * math.cos(lean), w, "@leaf:1.08" if k % 2 else "@leaf", "@leaf_deep", None, -.10, .22)
    g = F(1)                                                                       # first prize
    for s in (-1, 1):
        g.solid(slab_of([(-.013, -.085), (0, -.070), (.013, -.085), (.013, 0), (-.013, 0)], .003, .002), "%navy", at(s * .012, .004, -.012, 0, 0, s * -.25) @ FLIP)
    for k in range(14):
        t = TAU * k / 14
        g.ball((.034 * math.cos(t), 0, .034 * math.sin(t)), (.0115, .007, .0115), "%blue" if k % 2 else "%navy_light", 7, 5)
    g.lathe([(.036, 0, "%white"), (.036, .008, "%white"), (.028, .012, GOLD), (.022, .017, GOLD), (0, .018, GOLD)], 18, FRONT)
    g.relief(star(5, .014, .006), -.016, -.023, "%red", .0015)
    b.merge(g, at(.022, -.120, .190, .16, -.06))


def pigeon(b):
    g = GOLD
    plinth(b, .24, .20, .110)
    b.lathe([(.075, .108, BRASS), (.078, .114, BRASS), (.060, .126, BRASS), (0, .130, BRASS)], 18)
    o = F(1)
    # chest out
    o.body([(.200, .060, .040, .006), (.150, .082, .042, .012), (.100, .112, .050, .032), (.050, .145, .072, .062), (0, .172, .086, .083), (-.045, .195, .086, .087), (-.080, .218, .070, .072), (-.100, .234, .040, .044), (-.110, .242, .008, .008)], g, 16)
    neck = catmull([(0, -.045, .225), (0, -.066, .280), (0, -.074, .330)], 4)
    o.tube(neck, [.068 - .038 * (i / (len(neck) - 1)) ** .7 for i in range(len(neck))], g, 14)
    o.ball((0, -.082, .345), (.034, .041, .035), g, 12, 8)
    o.lathe([(.012, 0, "%orange"), (.010, .016, "%orange"), (.005, .036, "%orange"), (0, .044, "%orange")], 8, at(0, -.114, .342, 0, math.pi / 2 + .30))
    o.ball((0, -.121, .350), (.011, .012, .007), "%white", 7, 4)
    # flying cap with goggles pushed up
    o.ball((0, -.074, .354), (.0385, .042, .036), "%oak_dark", 12, 7)
    for s in (-1, 1):
        o.ball((s * .034, -.070, .332), (.011, .017, .022), "%oak_dark", 8, 5)
        o.ball((s * .0285, -.108, .347), .0085, "%charcoal", 8, 5)
        o.ball((s * .0315, -.1140, .3505), .003, "%white", 4, 3)
        o.lathe([(.014, -.006, BRASS), (.018, 0, BRASS), (.016, .006, "%aqua"), (0, .009, "%aqua")], 12, at(s * .0165, -.105, .374, s * .30, .85))
        for k, (y0, z0, y1, z1, w, m) in enumerate(((-.035, .196, .172, .086, .076, BRASS), (-.040, .214, .130, .118, .074, g), (-.046, .232, .076, .156, .070, BRASS))):   # wing: three long feathers
            o.broad((s * (.080 + .005 * k), y0, z0), (s * (.052 + .014 * k), y1, z1), (s, .1, .35), w, m, m, None, .12, .05)
        o.tube([(s * .030, .010, .110), (s * .032, -.002, .060), (s * .032, -.006, .018)], (.020, .010, .009), BRASS, 7)
        for k in (-.5, 0, .5):
            o.tube([(s * .032, -.006, .012), (s * .032 + .030 * math.sin(k), -.006 - .040 * math.cos(k), .008)], (.008, .005), BRASS, 5)
    # tail: a flat fan
    o.solid(slab_of([(-.022, 0), (.022, 0), (.050, .098), (.026, .108), (0, .112), (-.026, .108), (-.050, .098)], .006, .003), g, at(0, .110, .098) @ Matrix.Rotation(-.36 - math.pi / 2, 4, 'X') @ FLIP)
    # the post: a satchel on a strap, and a letter that sticks out
    loop = catmull([(-.086, -.030, .152), (-.050, -.108, .186), (.018, -.119, .232), (.068, -.062, .276), (.054, .026, .262), (-.022, .066, .222), (-.078, .034, .168), (-.086, -.030, .152)], 4)
    o.tube(loop, .0065, "@red", 6, (False, False))
    q = F(1)
    q.soft((0, 0, 0), (.088, .034, .064), .010, "@tomato")
    q.soft((0, -.012, .012), (.092, .020, .044), .008, "@red")
    q.ball((0, -.023, -.004), .008, BRASS, 8, 5)
    q.rbox((.004, .004, .038), (.066, .008, .050), "@paper", .002, 0, 0, .12)
    q.ball((.006, -.002, .048), (.008, .004, .008), "%berry", 8, 5)
    o.merge(q, at(-.098, -.028, .130, -1.15, .10))
    b.merge(o, at(0, .012, .124))


FINDS = (("Compass", compass), ("Duck", duck), ("Bottle", bottle), ("Gnome", gnome), ("GolfBall", golf_ball), ("Ukulele", ukulele), ("SnowGlobe", snow_globe), ("Lighthouse", lighthouse),
         ("Camera", camera), ("Salmon", salmon), ("Teapot", teapot), ("Cuckoo", cuckoo), ("PirateHat", pirate_hat), ("DiscoBall", disco_ball), ("Pineapple", pineapple), ("Pigeon", pigeon))


# ---------------------------------------------------------------- the shelf
W, H, D, ROW, IN_ROW = 3.0, 1.60, .46, (.17, .64, 1.11), (6, 5, 5)


def places():
    out = []
    for z, n in zip(ROW, IN_ROW):
        w = W - .30
        out += [(-w / 2 + w * (i + .5) / n, -D * .52, z + .032) for i in range(n)]
    return out


def shelf(c):
    b = F(40)
    wood = "cedar"
    for x in (-W / 2 + .07, W / 2 - .07):                                          # four round-edged posts, bolted
        for y in (-.075, -D + .055):
            b.rbox((x, y, H / 2), (.13, .11, H), wood, .022)
        b.rbox((x, -D / 2, H + .035), (.17, D + .06, .07), wood, .022)
        for z in ROW:
            b.lathe([(.020, 0, "@iron"), (.020, .008, "@iron"), (.012, .014, "@iron"), (0, .015, "@iron")], 8, at(x, -D, z, 0, math.pi / 2))
    n = 7                                                                          # back of upright boards
    for i in range(n):
        w = (W - .24) / n
        b.rbox((-W / 2 + .12 + w * (i + .5), -.030, H / 2 + .02), (w - .010, .034, H - .10), wood, .008)
    b.rbox((0, -.008, H / 2 + .02), (W - .26, .016, H - .12), "@walnut:.8", .004)       # closes the joints between the boards
    for i in range(n):                                                             # and the same boards behind it: one can walk round the shelf
        w = (W - .24) / n
        b.rbox((-W / 2 + .12 + w * (i + .5), .008, H / 2 + .02), (w - .010, .024, H - .10), wood, .008)
    for z in ROW:                                                                  # three thick boards
        b.rbox((0, -D / 2 - .012, z), (W - .20, D - .02, .062), wood, .020)
        b.rbox((0, -D - .012, z - .004), (W - .26, .034, .078), "timber_light", .012)
    b.rbox((0, -D / 2, H + .035), (W - .26, D - .08, .050), wood, .016)
    b.rbox((0, -D + .055, H - .025), (W - .26, .070, .11), wood, .018)
    for x, y, z in places():                                                       # name plates
        b.rbox((x, -D - .031, z - .036), (.170, .010, .046), BRASS, .004)
        for s in (-1, 1):
            b.ball((x + s * .072, -D - .037, z - .036), (.006, .004, .006), "@iron", 6, 4)
        b.rbox((x, -D - .037, z - .029), (.096, .004, .006), "@walnut", .001)
        b.rbox((x, -D - .037, z - .042), (.060, .004, .005), "@walnut", .001)
    cz = H + .285                                                                  # carved sign: an oak board with a paw between the words
    out = [(p.x, p.y + cz) for p in catmull([(-.84, 0), (-.80, -.115), (-.40, -.150), (0, -.160), (.40, -.150), (.80, -.115), (.84, 0), (.80, .115), (.45, .160), (.20, .185), (0, .235), (-.20, .185), (-.45, .160), (-.80, .115), (-.84, 0)], 3)[:-1]]
    b.solid(bevelled(out, -.030, .030, .014, 2), "@oak_dark", at(0, -D + .070, 0) @ FLIP)
    b.relief([(x * .955, cz + (z - cz) * .84) for x, z in out], -D + .045, -D + .030, "@oak", .006)
    b.lathe([(0, .010, "@walnut"), (.150, .010, "@walnut"), (.156, .014, BRASS), (.170, .014, BRASS), (.172, 0, BRASS)], 26, at(0, -D + .034, cz + .015, 0, math.pi / 2))
    b.paw((0, -D + .022, cz + .012), .235, "@cream", .016)
    for s, word in ((-1, "LOST"), (1, "FOUND")):
        b.text(word, .150, (s * .470, -D + .034, cz - .005), "@cream", .022, .004, .004, 2, 1.06)
    for s in (-1, 1):
        b.rbox((s * .55, -D + .070, H + .10), (.10, .055, .16), wood, .014)
        for z in (cz + .055, cz - .055):
            b.ball((s * .775, -D + .026, z), (.013, .008, .013), "@iron", 8, 5)
    for s in (-1, 1):                                                              # two lamps on bent arms
        x = s * 1.14
        b.lathe([(.042, 0, "@iron"), (.042, .012, "@iron"), (.020, .020, "@iron"), (0, .020, "@iron")], 12, at(x, -D + .10, H + .066))
        b.tube(catmull([(x, -D + .10, H + .07), (x, -D + .09, H + .24), (x, -D - .02, H + .335), (x, -D - .135, H + .29), (x, -D - .160, H + .235)], 4), .012, "@iron", 7)
        b.lathe([(0, .050, LAMP), (.060, .044, LAMP), (.088, .004, "@cream"), (.112, -.012, "%green"), (.116, -.004, "%green"), (.082, .046, "%green"), (.040, .072, "%green"), (.022, .082, "@iron"), (.018, .106, "@iron"), (0, .110, "@iron")], 18, at(x, -D - .165, H + .130, 0, -.12))
        b.ball((x, -D - .168, H + .150), .036, LAMP, 10, 7)
    ob = b.make("Finds_Shelf", c)
    for i, p in enumerate(places()):
        empty("PLACE_%02d" % i, p, c, ob)
    k = F()
    k.hull((0, -D / 2, (H + .07) / 2), (W, D + .06, H + .07))
    k.hull((0, -D + .07, H + .30), (1.68, .09, .40))
    k.make("COL_Finds_Shelf", c)


def glint(c):
    """Four long points and four short ones round a small heart."""
    b = B(1)
    for R, r, t in ((.10, .013, 0), (.046, .012, math.pi / 4)):
        p = star(4, R, r, t)
        k = len(p)
        b.add([(x, 0, z) for x, z in p] + [(0, -.012, 0), (0, .012, 0)], [[i, (i + 1) % k, k] for i in range(k)] + [[(i + 1) % k, i, k + 1] for i in range(k)], "finds_glint_glow", True)
    b.make("Finds_Glint", c)


def build(only=None):
    c = collection("Finds")
    for i, (name, fn) in enumerate(FINDS):
        if only and name not in only:
            continue
        b = F(10 + i)
        fn(b)
        b.make("Find_" + name, c)
    if not only or "Shelf" in only:
        shelf(c)
    glint(c)
    export(c, "Finds.fbx", True)
    for o in c.objects:
        if o.type == 'MESH':
            lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 3) for i in range(3)] for f in (min, max)]
            print("[build] %-18s %5d tris  %d materials  %s to %s" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), len(o.data.materials), lo, hi))
    return {"objects": len(c.objects), "tris": sum(len(p.vertices) - 2 for o in c.objects if o.type == 'MESH' for p in o.data.polygons)}
