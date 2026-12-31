"""What the player can add to the treehouse: the board with the plans, tool rack, cart ramp, luggage lift, and the looks of the two
spots to choose for: what hangs over the yard and what stands in the sitting corner. Also their pictures for the page.

    blender -b --factory-startup --python build_batch.py -- home

One file for each piece, each on its own spot: the pivot is on the ground in the middle and the front faces -Y. Everything has the two
materials of the treehouse, cedar and treehouse_colours; only the paper of the lanterns has its own, because it glows. COL_ is collision only.
Nothing here places anything: that is done in TreehouseHome.prefab.
"""
import math
import os

import bpy
import osb_cap as C
from mathutils import Matrix
from osb_core import PALETTE, ROOT, UP, B, V, collection, export, mat
from osb_treehouse import BOLT, DARK, IRON, ROPE, WOOD, canvas, chair, crate, hammock, table
from osb_treehouse_house import COLOURS, T

MODELS = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Art", "Models", "Treehouse")
ICONS = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "UI", "Icons")
DEEP = .30                                                 # how far posts go into the ground, which is not quite even
FRONT = V((0, -1, 0))
PAPER = "treehouse_paper"                                  # the colours of the chart, but it glows in the evening (Config/Lamps_Treehouse)
PALETTE[PAPER] = PALETTE[COLOURS]
RISE, TOP = 5.34, 7.74                                     # lift: from the clearing to a hand above the railing; the beam above it
HANG = 2.0                                                 # the ring of the lift above its floor
FLAGS = ("@tomato", "@cream", "@teal", "@sun", "@navy")


def post(b, x, y, h, w=.17):
    b.rbox((x, y, (h - DEEP) / 2), (w, w, h + DEEP), WOOD, .03)


def roof(b, n, w, z, y=0, deep=.62):
    """Two slopes of boards over something that stands in the rain."""
    for sg in (-1, 1):
        for i in range(3):
            u = .06 + i * .5
            p = V((0, y + sg * deep * (u / 1.5 + .12) * .62, z + .22 - .24 * u / 1.5))
            b.rbox(p, (w, .25, .05), WOOD, .014, 0, -sg * .52)
    b.beam((-w / 2 - .02, y, z + .265), (w / 2 + .02, y, z + .265), .10, .07, WOOD, .02)


def board(b, n):
    for x in (-.98, .98):
        post(b, x, 0, 2.05)
        n.bolt((x, -.09, 1.86), FRONT, .035)
        n.bolt((x, -.09, .88), FRONT, .035)
    for i in range(4):
        b.rbox((0, -.03, .90 + .30 * i), (1.86, .07, .29), WOOD, .018)
    roof(b, n, 2.45, 2.02)
    n.text("OUR HOME", .20, (0, -.07, 1.74), "@navy")
    n.quad([V(p) for p in ((-.72, -.072, .86), (.10, -.072, .86), (.10, -.072, 1.52), (-.72, -.072, 1.52))], FRONT, "@cream")    # the plan
    line = lambda pts, m="@navy": n.tube([V((x, -.080, z)) for x, z in pts], .011, m, 5)
    line(((-.58, .96), (-.04, .96)))
    line(((-.31, .96), (-.31, 1.14)))
    line(((-.50, 1.14), (-.50, 1.30), (-.31, 1.44), (-.12, 1.30), (-.12, 1.14), (-.50, 1.14)))
    n.lathe([(.05, 0, "@tomato"), (.05, .008, "@tomato"), (0, .008, "@tomato")], 14, Matrix.Translation((-.22, -.076, 1.24)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    for x, z, m, a in ((.36, 1.34, "@sun", .06), (.68, 1.28, "@teal_light", -.05), (.40, .98, "@teal_light", -.04), (.70, .94, "@cream", .07)):
        n.rbox((x, -.074, z), (.25, .010, .27), m, .003, 0, 0, a)
    for x, z in ((-.31, 1.49), (.36, 1.44), (.68, 1.38), (.40, 1.08), (.70, 1.04)):
        n.ball((x, -.092, z), .022, "@tomato", 7, 5)


def rack(b, n):
    for x in (-1.5, 1.5):
        post(b, x, 0, 2.12, .18)
        b.beam((x, -.05, .12), (x, -.50, .12), .16, .16, WOOD, .025)
        for z in (.75, 1.90):
            n.bolt((x, -.095, z), FRONT, .035)
    for i in range(5):
        b.rbox((0, .01, .72 + .29 * i), (2.90, .07, .28), WOOD, .018)
    b.rbox((0, -.26, .50), (2.86, .52, .07), WOOD, .02)                       # the shelf
    for x in (-1.2, 0, 1.2):
        b.beam((x, -.02, .22), (x, -.44, .45), .08, .09, WOOD, .018)
    roof(b, n, 3.45, 2.12, -.10, .80)
    for x, z in ((-.95, 1.62), (.95, 1.62)):                                  # two hooks
        n.rbox((x, -.04, z), (.16, .05, .22), IRON, .015)
        n.tube([V((x, -.05, z + .04)), V((x, -.24, z + .02)), V((x, -.28, z + .10))], .022, IRON, 7)
    for x, z, m in ((-.95, 1.86, "@sun"), (0, 1.70, "@tomato"), (.95, 1.86, "@teal_light")):      # what belongs where
        n.rbox((x, -.035, z), (.40, .03, .13), m, .012)
    n.ring((0, -.06, 1.36), FRONT, .13, .028, ROPE, 14, 6)                    # a coil of rope that is always there
    n.ring((0, -.09, 1.35), FRONT, .11, .028, ROPE, 14, 6)


def ramp_line(m=8, L=4.4, h=1.05):
    """Side of the ramp, y and height: flat at the foot and steeper towards the end."""
    return [(-L / 2 + L * i / m, h * (i / m) ** 1.6) for i in range(m + 1)]


def ramp(b, n, k, w=2.3, deep=.95):
    P = ramp_line()
    for (y0, z0), (y1, z1) in zip(P, P[1:]):
        d = V((0, y1 - y0, z1 - z0))
        c, a = V((0, (y0 + y1) / 2, (z0 + z1) / 2 - .035)), math.atan2(d.z, d.y)
        for sg in (-.26, .26):
            b.rbox(c + d * sg, (w, d.length * .47, .07), WOOD, .014, 0, a)
    y, z = P[-1]
    for x in (-w / 2 + .15, 0, w / 2 - .15):
        for i in (3, 5, 7):
            yy, zz = P[i]
            b.rbox((x, yy, (zz - .08 - deep) / 2), (.14, .14, zz - .08 + deep), WOOD, .02)
        b.beam((x, P[2][0], .02), (x, P[8][0] - .05, .02), .12, .14, WOOD, .02)
        b.beam((x, P[5][0], .06), (x, P[8][0] - .12, z - .14), .11, .13, WOOD, .02)
    b.rbox((0, y - .05, z - .16), (w, .10, .18), WOOD, .02)
    for sg in (-1, 1):                                                        # painted edge, so that it is seen in time
        for i, ((y0, z0), (y1, z1)) in enumerate(zip(P, P[1:])):
            n.beam((sg * (w / 2 - .09), y0, z0 + .012), (sg * (w / 2 - .09), y1, z1 + .012), .16, .022, "@tomato" if i % 2 else "@cream", .004)
        n.rbox((sg * (w / 2 + .10), y - .30, (1.5 - deep) / 2), (.09, .09, 1.5 + deep), WOOD, .02)
        n.rbox((sg * (w / 2 + .10), y - .60, 1.33), (.025, .52, .26), "@tomato", .006)
    k.prism([(P[0][0] - .10, -.12), *[(y, z) for y, z in P], (P[-1][0], -.12)], -w / 2, w / 2, "deck", 'x')


def lift_frame(b, n):
    for x in (-.98, .98):
        post(b, x, 0, TOP + .1, .22)
        b.stone((x, 0, .04), (.34, .34, .22), 71 + int(x), "treehouse_stone", 2)
        b.beam((x, 0, TOP - .95), (x * .30, 0, TOP - .12), .14, .17, WOOD, .025)
        n.bolt((x, -.12, TOP - .02), FRONT, .05)
        for z in (1.1, 3.0, 4.9):
            n.ring((x, 0, z), UP, .165, .030, ROPE, 10, 5)
    b.beam((-1.35, 0, TOP), (1.35, 0, TOP), .22, .26, WOOD, .04)
    n.rbox((0, 0, TOP - .22), (.12, .20, .22), IRON, .02)


def lift_cage(b, n):
    s = .68
    for i in range(5):
        b.rbox((0, -s + .136 + .272 * i, -.045), (2 * s, .262, .09), WOOD, .016)
    for x in (-.5, .5):
        b.rbox((x, 0, -.14), (.14, 2 * s, .11), WOOD, .02)
    for x in (-s, s):                                                         # low sides; open towards the ground and the deck
        b.rbox((x, 0, .22), (.05, 2 * s, .13), WOOD, .015)
        b.rbox((x, 0, .42), (.05, 2 * s, .10), WOOD, .015)
        for y in (-s + .05, s - .05):
            b.rbox((x, y, .24), (.09, .09, .56), WOOD, .018)
            b.rope([V((x, y, .50)), V((x * .92, y * .92, .95)), V((0, 0, HANG - .06))], .024, 5)
    n.ring((0, 0, HANG), FRONT, .10, .030, IRON, 12, 6)
    n.ball((0, 0, HANG - .10), .085, ROPE, 8, 6)
    n.rbox((0, -s - .005, -.045), (2 * s, .03, .11), "@tomato", .008)
    n.rbox((0, s + .005, -.045), (2 * s, .03, .11), "@tomato", .008)


def lift_rope(b, n):
    """One metre, hanging. The game stretches it."""
    b.tube([V((0, 0, 0)), V((0, 0, -.5)), V((0, 0, -1))], .032, ROPE, 7)


def strings(b, n, kind, spans=2, span=4.3, h=3.15, sag=.42):
    """Over the yard: posts in a row with a rope between them, and on it the look of this variant."""
    X = [(-spans / 2 + i) * span for i in range(spans + 1)]
    for x in X:
        post(b, x, 0, h + .12)
        n.ball((x, 0, h + .17), .11, "@sun", 10, 7)
    for s, (x0, x1) in enumerate(zip(X, X[1:])):
        at = lambda t: V((x0 + (x1 - x0) * t, 0, h - sag * 4 * t * (1 - t)))
        n.rope([at(i / 12) for i in range(13)], .016, 5)
        m = {"flags": 11, "lanterns": 5, "socks": 6}[kind] * round(span * 10) // 43
        for i in range(m):
            p, q = at((i + .5) / m), FLAGS[(i + s) % 5]
            if kind == "flags":
                w, L = .15, .36
                a, e = at((i + .5) / m - w / span), at((i + .5) / m + w / span)
                tip = p - UP * L + FRONT * (.03 if i % 2 else -.03)
                n.quad([e, a, tip], (0, 1, 0), q)
                n.quad([a, e, tip], FRONT, q)
            elif kind == "lanterns":
                c = p - UP * .30
                r = .19 if i % 2 else .23
                n.rope([p, c + UP * r * .9], .010, 4)
                first = len(n.f)
                n.lathe([(r * f, r * .86 * g, q) for f, g in ((.42, -1), (.72, -.78), (.94, -.36), (1, 0), (.94, .36), (.72, .78), (.42, 1))], 14, Matrix.Translation(c))
                n.paper = getattr(n, "paper", []) + list(range(first, len(n.f)))
                for g in (-1, 1):
                    n.lathe([(0, g * r * .86 - .015, IRON), (r * .44, g * r * .86 - .015, IRON), (r * .44, g * r * .86 + .02, IRON), (0, g * r * .86 + .02, IRON)], 12, Matrix.Translation(c))
            else:
                L = .74
                n.rope([p, p - UP * .14], .010, 4)
                row = [(.115, -.14, IRON), (.125, -.17, q)]
                for j in range(5):
                    c = q if j % 2 == 0 else "@cream"
                    z = -.17 - (L - .17) * (j + 1) / 5
                    row += [(row[-1][0], row[-1][1] - .001, c), (.125 - .013 * (j + 1), z, c)]
                xf = Matrix.Translation(p) @ Matrix.Rotation(.10 * (1 if i % 2 else -1), 4, 'X')
                n.lathe(row[::-1], 10, xf)
                n.lathe([(r * .93, z, m_) for r, z, m_ in row], 10, xf)


def corner_table(b, n):
    table(b, n, 0, 0)
    chair(b, -.95, -.15, math.radians(80))
    chair(b, .95, -.10, math.radians(-75))
    n.rbox((0, -.05, .012), (2.9, 1.9, .03), "@teal", .010)
    n.rbox((0, -.05, .016), (2.6, 1.6, .03), "@cream", .010)


def corner_hammock(b, n):
    hammock(b, n, (-1.75, 0, 0), (1.75, 0, 0))
    for o in (b, n):
        o.mats = ["@tomato" if m == "treehouse_hammock" else m for m in o.mats]
    crate(b, n, V((-.15, .95, .24)), .62, .2)
    n.lathe([(.05, 0, "@teal_light"), (.055, .15, "@teal_light"), (.045, .15, "@teal_light"), (.04, .10, "@choc"), (0, .10, "@choc")], 10, Matrix.Translation((-.15, .92, .465)))


def corner_sail(b, n):
    """Cushions round a crate in the shade of a sail."""
    P = ((-1.45, -.95, 1.95), (1.45, -.95, 1.95), (1.45, 1.05, 2.45), (-1.45, 1.05, 2.45))
    for x, y, z in P:
        post(b, x * 1.03, y * 1.03, z + .05, .13)
    canvas(n, *P, .26)
    n.rbox((0, .05, .012), (2.5, 1.7, .03), "@navy", .010)
    n.rbox((0, .05, .016), (2.2, 1.4, .03), "@teal_light", .010)
    crate(b, n, V((0, .05, .20)), .56, .1)
    for x, y, a, m in ((-.82, -.15, .3, "@tomato"), (.82, -.10, -.3, "@sun"), (-.62, .62, -.5, "@cream"), (.66, .62, .6, "@tomato")):
        n.soft((x, y, .12), (.56, .56, .18), .08, m, Matrix.Rotation(a, 3, 'Z'), 2)
    n.lathe([(.12, 0, "@cream"), (.17, .07, "@cream"), (.155, .07, "@cream"), (.10, .02, "@cream"), (0, .02, "@cream")], 14, Matrix.Translation((0, .05, .405)))
    for x, y, m in ((-.05, .02, "@sun"), (.05, .06, "@tomato"), (.0, .11, "@sun")):
        n.ball((x, y + .03, .47), .052, m, 9, 7)


PIECES = {
    "HomeBoard": board, "HomeRack": rack, "HomeRamp": ramp, "HomeLiftFrame": lift_frame, "HomeLiftCage": lift_cage, "HomeLiftRope": lift_rope,
    "HomeStringsFlags": lambda b, n: strings(b, n, "flags"), "HomeStringsLanterns": lambda b, n: strings(b, n, "lanterns"),
    "HomeStringsSocks": lambda b, n: strings(b, n, "socks"),
    "HomeCornerTable": corner_table, "HomeCornerHammock": corner_hammock, "HomeCornerSail": corner_sail,
}
# a short piece of what hangs, or it would be too small to see
SHORT = {"HomeStrings" + k.capitalize(): (lambda b, n, k=k: strings(b, n, k, 1, 2.5, 1.9, .20)) for k in ("flags", "lanterns", "socks")}


def mesh(name, piece, c, seed):
    b, k = T(seed), B(seed)
    if piece is ramp:
        ramp(b, b, k)
        k.make("COL_" + name, c)
    else:
        piece(b, b)
    ob = b.make(name, c)
    if hasattr(b, "paper"):
        ob.data.materials.append(mat(PAPER))
        for i in b.paper:
            ob.data.polygons[i].material_index = len(ob.data.materials) - 1
    return ob


def picture(name, objects, eye=(-.75, -1.45, .62), wide=.96):
    pts = [o.matrix_world @ V(q) for o in objects for q in o.bound_box]
    lo, hi = V([min(p[i] for p in pts) for i in range(3)]), V([max(p[i] for p in pts) for i in range(3)])
    lo.z = max(lo.z, 0)                                                       # not the part in the ground
    C.only(*[o.name for o in objects])
    C.studio((lo + hi) / 2 + V(eye) * 6, (lo + hi) / 2, (320, 320), (hi - lo).length * wide, os.path.join(ICONS, name + ".png"))


def build():
    os.makedirs(MODELS, exist_ok=True)
    shown = {}
    for i, (name, piece) in enumerate(PIECES.items()):
        c = collection(name)
        ob = mesh(name, piece, c, 900 + i)
        shown[name] = [ob]
        export(c, os.path.join(MODELS, name + ".fbx"), True)
        lo, hi = [[round(f(v.co[i] for v in ob.data.vertices), 2) for i in range(3)] for f in (min, max)]
        print("[build] %-22s %6d tris  %s to %s  %s" % (name, sum(len(q.vertices) - 2 for q in ob.data.polygons), lo, hi, [m.name[3:] for m in ob.data.materials]))
    c = collection("HomePictures")
    for i, (name, piece) in enumerate(SHORT.items()):
        shown[name] = [mesh(name + "Short", piece, c, 950 + i)]
    c = collection("HomeLiftPicture")                                         # the lift on its way, with only the top of its frame
    parts = [mesh("HomeLiftShown", lift_cage, c, 970), mesh("HomeLiftShownRope", lift_rope, c, 971)]
    parts[1].location.z = HANG + 1
    shown["HomeLift"] = parts
    bpy.context.view_layer.update()
    for name, parts in shown.items():
        if name not in ("HomeBoard", "HomeLiftFrame", "HomeLiftCage", "HomeLiftRope"):
            picture(name, parts)
