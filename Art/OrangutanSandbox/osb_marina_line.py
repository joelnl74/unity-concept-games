"""The working pier of the marina as single pieces: pier, stairs, floating docks, davit, service deck and repair shed. Every piece is
a model of its own; they are turned into prefabs and placed by hand in the Unity Editor. Nothing here lays out the place.

    blender -b --factory-startup --python build_batch.py -- marina_line

Builder, colours and small things (piles, fenders, crates, ropes) come from osb_marina.py. Heights are measured from the ground of
the town: water at -1.55, floating docks at -.63, promenade at .14, pier and service deck at 2. Unless noted the pivot is the
middle of the piece at height 0. x is along the quay, y+ is towards the town. Collision is boxes on the prefabs.
"""
import math
import os

from mathutils import Matrix
from osb_core import ROOT, UP, V, collection, export
from osb_marina import (M, SEA, TOP, at, barnacles, circle, cleat, cool_box, crate, curve, drum, fender, hung_rope, lamp_dome, life_ring,
                        motorboat, move, pile, rope_coil)

MODELS = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Art", "Models", "Marina")
HIGH, QUAY = 2.0, .14                                    # top of pier and service deck; the promenade
WOOD, PILE, NAVY, YELLOW = "marina_wood", "marina_pile", "marina_navy", "marina_yellow"
PIER, DECK = (7.0, 9.2), (11.2, 9.2)                     # size along x and y
FLOAT = (3.0, 7.0)

FILES = {}


def piece(name):
    """Marks a function that makes one model file."""
    def note(fn):
        FILES[name] = fn
        return fn
    return note


def boards(b, x0, x1, y0, y1, z, w=.34, along='x', m=WOOD):
    """Walked-on boards with worn edges. along: which way they lie."""
    a0, a1, c0, c1 = (x0, x1, y0, y1) if along == 'x' else (y0, y1, x0, x1)
    n = max(1, round((c1 - c0) / w))
    w = (c1 - c0) / n
    turn = (lambda p, q, h: (p, q, h)) if along == 'x' else (lambda p, q, h: (q, p, h))
    for i in range(n):
        c, g, h = c0 + w * (i + .5), .010, w / 2 - .001
        uv = b.place_uv(m, turn(1, 0, 0), turn(0, 1, 0), turn((a0 + a1) / 2, c, 0), a1 - a0, w)
        for (v0, z0), (v1, z1), lean in (((-h, -g), (g - h, 0), -.6), ((g - h, 0), (h - g, 0), 0), ((h - g, 0), (h, -g), .6)):
            q = [turn(a0, c + v0, z + z0), turn(a1, c + v0, z + z0), turn(a1, c + v1, z + z1), turn(a0, c + v1, z + z1)]
            b.quad(q if along == 'x' else q[::-1], [turn(0, lean, 1)] * 4, m, uv)


def wall(b, t, L, posts, top, xf, shells=True):
    """Timber wall that stands in the water: dark planks at y 0 looking to -y, square posts, bolted walers. xf puts it in place."""
    o, q, x = M(b.r.randrange(9999)), M(3), -L / 2
    n = round(L / .50)
    for i in range(n):
        w, g = L / n, .012
        uv = o.place_uv(PILE, (1, 0, 0), UP, (0, 0, 0), w, 3)
        p = [(x, g), (x + g, 0), (x + w - g, 0), (x + w, g)]
        for (u0, v0), (u1, v1), k in ((p[0], p[1], (-.7, -1, 0)), (p[1], p[2], (0, -1, 0)), (p[2], p[3], (.7, -1, 0))):
            o.quad([(u0, v0, -2.4), (u1, v1, -2.4), (u1, v1, top), (u0, v0, top)], k, PILE, uv)
        x += w
    for i, p in enumerate(posts):
        o.rbox((p, -.02, (top - 3.4) / 2), (.46, .40, top + 3.4), PILE, .045, hide=(1, 1))
        q.bolt((p, -.22, top - .16), (0, -1, 0), .06)
        if shells:
            barnacles(q, p + o.r.uniform(-.07, .07), -.222, SEA + .28 + o.r.uniform(-.05, .10), o.r.randint(5, 8), .30)
    for a, e in zip(posts, posts[1:]):
        for z, h in ((.95, .36), (-.38, .36)):
            o.rbox(((a + e) / 2, -.07, z), (e - a - .46, .14, h), WOOD, .03, hide=(1, 1))
            for u in (a + .45, e - .45):
                q.bolt((u, -.14, z), (0, -1, 0), .062)
        if shells:
            barnacles(q, (a + e) / 2 + o.r.uniform(-.4, .4), -.002, SEA + .20, o.r.randint(3, 6), .3)
    b.absorb(move(o, xf))
    t.absorb(move(q, xf))


@piece("MarinaPier")
def pier(c):
    """Raised working pier with planked sides. The cap timber stands out 6 cm past the posts, so fingers find an edge all round."""
    b, t = M(901), M(902)
    X, Y = PIER[0] / 2, PIER[1] / 2
    boards(b, -X + .46, X - .46, -Y + .46, Y - .46, HIGH - .004, .36, 'y')
    for s in (-1, 1):                                                        # cap: long timbers on the long sides, short ones between
        for y0, y1 in ((-Y, -.004), (.004, Y)):
            b.rbox((s * (X - .24), (y0 + y1) / 2, HIGH - .21), (.48, y1 - y0, .42), WOOD, .045)
        b.rbox((0, s * (Y - .24), HIGH - .21), (PIER[0] - .97, .48, .42), WOOD, .045)
        for y in (-Y + .9, -1.4, 1.4, Y - .9):
            t.lathe([(.05, 0, "marina_steel"), (.04, .012, "marina_steel"), (0, .014, "marina_steel")], 6, at(s * (X - .24), y, HIGH - .001), 60)
    top, d = HIGH - .40, .28                                                 # d: planks behind the outside of the cap
    for rz, L, w, posts in ((0, PIER[0], Y, 4), (math.pi / 2, PIER[1], X, 4), (math.pi, PIER[0], Y, 4), (-math.pi / 2, PIER[1], X, 4)):
        L -= 2 * d
        wall(b, t, L, [(-.5 + i / (posts - 1)) * (L - .10) for i in range(posts)], top, at(0, 0, 0, rz) @ Matrix.Translation((0, -(w - d), 0)))
    b.make("Pier", c)
    t.make("PierTrim", c)


@piece("MarinaStair")
def stair(c):
    """From the promenade up to the pier or the service deck: 2 m wide, 3.35 m long, ten steps. Pivot: middle of the top edge, at height 0.
    It climbs towards y-, away from the town."""
    b, t, run, n = M(903), M(904), 3.35, 10
    rise = (HIGH - QUAY) / n
    for i in range(n):
        z, y = QUAY + rise * (i + 1), run - run / n * (i + .5)
        b.rbox((0, y - .01, z - .035), (1.80, run / n + .03, .07), WOOD, .016)
        b.slab((0, y + run / n / 2 - .03, z - .07 - (rise - .07) / 2), (1.80, .03, rise - .07), PILE, "FK")
    for s in (-1, 1):
        b.beam((s * .95, run + .02, QUAY + .01), (s * .95, .0, HIGH - .02), .12, .44, WOOD, .03)
        for y, z in ((run - .35, QUAY + .36), (run / 2, (QUAY + HIGH) / 2 + .10), (.45, HIGH - .16)):
            t.bolt((s * 1.01, y, z - .10), (s, 0, 0), .05)
        for y in (.7, 2.2):
            z = HIGH - (HIGH - QUAY) * y / run - .20
            b.rbox((s * .80, y, (z - 3.2) / 2), (.26, .26, z + 3.2), PILE, .03)
    b.make("Stair", c)
    t.make("StairTrim", c)


@piece("MarinaFloatDock")
def float_dock(c):
    """Floating dock, 3 x 7 m, top at -.63: boards, pale rim, dark beam and floats. Units stand end to end or side by side."""
    b, X, Y = M(905), FLOAT[0] / 2, FLOAT[1] / 2
    boards(b, -X + .15, X - .15, -Y + .15, Y - .15, TOP)
    for s in (-1, 1):
        b.rbox((s * (X - .075), 0, TOP - .07), (.15, FLOAT[1] - .006, .17), "marina_rim", .03)
        b.rbox((s * (X - .09), 0, TOP - .24), (.15, FLOAT[1] - .04, .18), WOOD, .025)
        b.rbox((s * (X - .14), 0, TOP - .46), (.14, FLOAT[1] - .20, .30), PILE, .03)
        b.rbox((0, s * (Y - .075), TOP - .07), (FLOAT[0] - .30, .15, .17), "marina_rim", .03)
        b.rbox((0, s * (Y - .09), TOP - .24), (FLOAT[0] - .30, .15, .18), WOOD, .025)
        b.rbox((0, s * (Y - .14), TOP - .46), (FLOAT[0] - .30, .14, .30), PILE, .03)
    b.slab((0, 0, TOP - .30), (FLOAT[0] - .2, FLOAT[1] - .2, .02), "marina_dark", "B")
    for y in (-2.1, 2.1):
        b.rbox((0, y, TOP - .85), (2.3, 2.6, .60), "marina_dark", .08, hide=(2, 1))
    for y in (-2.6, -.9, .9, 2.6):                                           # nail heads near the edge
        for s in (-1, 1):
            b.lathe([(.022, 0, "marina_metal"), (.016, .007, "marina_metal"), (0, .008, "marina_metal")], 5, at(s * 1.24, y, TOP - .001), 60)
    b.make("FloatDock", c)


@piece("MarinaGangway")
def gangway(c):
    """Ramp from the promenade down to the floating dock, 2 m wide and 3.5 m long. Pivot: middle of its upper edge, at height 0."""
    b, L, dz = M(906), 3.5, QUAY - TOP
    o, a, n = M(907), math.atan2(dz, L), 11
    K = math.hypot(L, dz)
    for i in range(n):
        o.rbox((0, -K * (i + .5) / n, -.04), (1.84, K / n - .008, .08), WOOD, .012)
        o.rbox((0, -K * (i + .5) / n, .008), (1.60, .05, .018), "marina_dark", .005)
    for s in (-1, 1):
        o.rbox((s * .96, -K / 2, -.03), (.10, K, .20), NAVY, .03)
    b.absorb(move(o, at(0, 0, QUAY + .02, 0, a)))
    b.make("Gangway", c)


@piece("MarinaLadder")
def ladder(c):
    """White tube ladder up to the service deck. Pivot: on the edge of the deck; it hangs down on the y- side to below the water."""
    b, down = M(908), -(HIGH - SEA) - .45
    for s in (-.25, .25):
        bow = [(s, .06 + .26 * math.cos(a), .52 + .26 * math.sin(a)) for a in [math.pi * k / 8 for k in range(1, 8)]]
        b.tube([(s, .32, -.02), (s, .32, .52)] + bow + [(s, -.20, .52), (s, -.20, down)], .038, "marina_tube", 9)
        b.lathe([(.075, 0, "marina_rim"), (.065, .025, "marina_rim"), (.035, .03, "marina_rim")], 9, at(s, .32, 0), 60)
        for z in (-.35, -2.0):
            b.tube([(s, -.20, z), (s, .02, z)], .026, "marina_tube", 6, (False, False))
    for k in range(12):
        b.tube([(-.25, -.20, -.14 - k * .32), (.25, -.20, -.14 - k * .32)], .030, "marina_tube", 7, (False, False))
    b.make("Ladder", c)


@piece("MarinaSwimLadder")
def swim_ladder(c):
    """White tube ladder from a floating dock into the water. Pivot: on the edge of the dock; it hangs down on the y- side."""
    b = M(909)
    for s in (-.25, .25):
        bow = [(s, .10 + .25 * math.cos(a), .62 + .26 * math.sin(a)) for a in [math.pi * k / 8 for k in range(1, 8)]]
        b.tube([(s, .35, -.02), (s, .35, .62)] + bow + [(s, -.15, .62), (s, -.15, -1.55)], .038, "marina_tube", 9)
        b.lathe([(.075, 0, "marina_rim"), (.065, .025, "marina_rim"), (.035, .03, "marina_rim")], 9, at(s, .35, 0), 60)
    for k in range(5):
        b.tube([(-.25, -.15, -.12 - k * .30), (.25, -.15, -.12 - k * .30)], .030, "marina_tube", 7, (False, False))
    b.make("SwimLadder", c)


@piece("MarinaPile")
def dock_pile(c):
    """Pile with a white cap that a floating dock slides along. Pivot in its middle, height 0."""
    b = M(910)
    pile(b, 0, 0, -6, .62, .20, 12)
    b.tube([(.245 * u, .245 * v, TOP + .02) for u, v in circle(12)], .036, "marina_metal", 5, (False, False))
    for d in ((1, 0, 0), (0, -1, 0), (-1, 0, 0)):
        barnacles(b, d[0] * .20, d[1] * .20, SEA + .20, 4, .14, (d[1], d[0], 0), d)
    b.make("Pile", c)


@piece("MarinaMooring")
def mooring(c):
    """Cleat with a coil of rope and the end of the line on it. Pivot: under the cleat."""
    b = M(911)
    cleat(b, 0, 0, 0)
    rope_coil(b, .42, .10, 0, .25, 3)
    b.tube([(0, .07, .13), (.08, .17, .10), (.20, .20, .04), (.28, .24, .036)], .032, "marina_rope", 6)
    b.make("Mooring", c)


@piece("MarinaCleat")
def lone_cleat(c):
    b = M(912)
    cleat(b, 0, 0, 0)
    b.make("Cleat", c)


@piece("MarinaFender")
def hung_fender(c):
    """Navy fender on a bent iron over the edge of a floating dock. Pivot: on the edge of the dock; it hangs on the y- side."""
    b = M(913)
    fender(b, 0, -.17, None, -.55, 1.1)
    b.tube([(0, .12, 0), (0, .10, .10), (0, -.08, .11), (0, -.17, -.01), (0, -.17, -.14)], .028, "marina_metal", 7)
    b.make("Fender", c)


@piece("MarinaCrates")
def stack(c):
    """Three crates and a cool box. Pivot at the foot, in the middle of the two crates below."""
    b = M(914)
    crate(b, -.40, 0, 0, .74, .05)
    crate(b, .40, .03, 0, .68, -.08)
    crate(b, -.34, .02, .74, .66, .16)
    b.make("Crates", c)


@piece("MarinaCoolBox")
def box(c):
    b = M(915)
    cool_box(b, 0, 0, 0, 0, 1.05)
    b.make("CoolBox", c)


@piece("MarinaDavit")
def davit(c):
    """Navy davit with a yellow winch. The jib is a round bar from x .9 to 4.8, its middle 3.1 m above the foot, and is what the hands take
    from x 1.5 on; so the hook hangs close to the mast. Pivot: middle of the foot, on the deck."""
    b, t, n, y, J = M(916), M(917), NAVY, YELLOW, 3.10
    flat = lambda s: at(0, s, 0, -math.pi / 2)
    b.rbox((0, 0, .06), (1.24, 1.24, .12), n, .035)
    for sx in (-1, 1):
        for sy in (-1, 1):
            t.lathe([(.095, 0, "marina_rim"), (.095, .03, "marina_steel"), (.075, .03, "marina_steel"), (.075, .12, "marina_steel"), (.055, .14, "marina_steel"), (0, .145, "marina_steel")], 6, at(sx * .48, sy * .48, .12), 30)

    def ring(w, z, r=.06):
        return [(sx * (w / 2 - (0 if q else r)), sy * (w / 2 - (r if q else 0)), z) for sx, sy, qs in ((1, -1, (0, 1)), (1, 1, (1, 0)), (-1, 1, (0, 1)), (-1, -1, (1, 0))) for q in qs]
    nr = [(sx * (1 if q else .35), sy * (.35 if q else 1), .12) for sx, sy, qs in ((1, -1, (0, 1)), (1, 1, (1, 0)), (-1, 1, (0, 1)), (-1, -1, (1, 0))) for q in qs]
    for z0, z1, w0, w1 in ((.10, .56, .80, .74), (.56, .66, .74, .54)):
        b.loft([ring(w0, z0), ring(w1, z1)], n, [nr, nr])
    b.rbox((0, 0, 1.46), (.50, .50, 1.72), n, .045)
    b.rbox((0, 0, 2.27), (.62, .60, .14), n, .035)
    # head: two cheeks that lean over the water, the jib between them
    head = [(-.30, 2.30), (.30, 2.30), (.66, 2.84), (1.30, 2.84), (1.30, 3.38), (1.16, 3.62), (.40, 3.62), (-.30, 2.96)]
    for sy in (-1, 1):
        b.plate(head, .07, n, flat(sy * .27), .022)
        for u, z in ((-.12, 2.52), (.62, 3.30), (1.12, 3.40), (1.12, 2.96)):
            t.bolt((u, sy * .305, z), (0, sy, 0), .055)
    b.plate([(u, z) for u, z in ((-.27, 2.32), (.27, 2.32), (.63, 2.88), (1.26, 2.88), (1.26, 3.58), (.42, 3.58), (-.27, 2.94))], .50, n, flat(0), .02)
    b.tube([(1.0, 0, J), (1.52, 0, J)], .185, n, 18)
    b.tube([(1.5, 0, J), (4.70, 0, J)], .135, n, 18)
    b.lathe([(0, -.02, n), (.19, -.02, n), (.205, 0, n), (.205, .12, n), (.19, .14, n), (0, .14, n)], 18, at(4.66, 0, J, 0, 0, math.pi / 2), 40)
    # winch
    wx, wz = .74, 3.60
    for sy in (-1, 1):
        b.plate([(u, z) for u, z in ((-.52, 0), (.52, 0), (.52, .40), (.36, .70), (-.32, .70), (-.52, .44))], .10, y, at(wx, sy * .36, wz, -math.pi / 2), .04, 3)
        for u, z in ((-.38, .14), (.38, .14), (.24, .56), (-.24, .56)):
            t.bolt((wx + u, sy * .41, wz + z), (0, sy, 0), .048)
        t.lathe([(.13, 0, "marina_dark"), (.13, .05, "marina_dark"), (.09, .07, "marina_dark"), (0, .075, "marina_dark")], 12, at(wx, sy * .41, wz + .34, 0, -math.pi / 2 * sy), 50)
    b.rbox((wx, 0, wz + .03), (1.08, .66, .08), y, .025)
    b.rbox((wx - .47, 0, wz + .22), (.09, .66, .36), y, .03)
    prof = [(.29, -.31, "marina_dark"), (.29, -.27, "marina_dark")]
    for q in range(8):
        a = -.26 + q * .065
        prof += [(.22, a, "marina_rubber"), (.25, a + .016, "marina_rubber"), (.25, a + .049, "marina_rubber")]
    b.lathe(prof + [(.22, .26, "marina_dark"), (.29, .27, "marina_dark"), (.29, .31, "marina_dark")], 18, at(wx, 0, wz + .40, 0, -math.pi / 2), 25)
    # hook on a short chain, close to the mast
    hx = 1.36
    t.rbox((hx, 0, J - .23), (.15, .20, .16), y, .03)
    t.soft((hx, 0, J - .42), (.17, .22, .28), .05, y)
    for sy in (-1, 1):
        t.bolt((hx, sy * .11, J - .40), (0, sy, 0), .045)
    t.ring((hx, 0, J - .62), (0, 1, 0), .065, .022, "marina_metal", 12, 6)
    t.ring((hx, 0, J - .75), (1, 0, 0), .065, .022, "marina_metal", 12, 6)
    t.tube([(hx + .01, 0, J - .80), (hx + .02, 0, J - .90)] + [(hx + .10 * math.sin(a) - .02, 0, J - 1.0 - .10 * math.cos(a)) for a in (2.4, 1.6, .8, 0, -.8, -1.5)], .030, "marina_metal", 7)
    # switch box and cable
    b.soft((0, -.33, 1.55), (.34, .17, .52), .045, "marina_rim")
    for u in (-.12, .12):
        for z in (-.20, .20):
            t.bolt((u, -.415, 1.55 + z), (0, -1, 0), .02)
    t.tube(curve([(0, -.32, 1.30), (0, -.34, 1.0), (0, -.42, .75), (0, -.46, .10)]), .032, "marina_dark", 7)
    t.tube(curve([(.17, -.27, 1.8), (.17, -.31, 2.2), (.24, -.34, 2.5), (.42, -.33, 2.9)]), .024, "marina_dark", 6)
    b.make("Davit", c)
    t.make("DavitTrim", c)


@piece("MarinaServiceDeck")
def service_deck(c):
    """Deck on open piles, 11.2 x 9.2 m, top at 2. Yellow bumpers stand along its x- edge, where boats lie."""
    b, t, (X, Y) = M(918), M(919), (DECK[0] / 2, DECK[1] / 2)
    boards(b, -X + .02, X - .02, -Y + .02, Y - .02, HIGH, .36, 'y')
    b.slab((0, 0, HIGH - .20), (DECK[0] - .3, DECK[1] - .3, .30), "marina_dark", "B")
    for s in (-1, 1):
        for y0, y1 in ((-Y, -.004), (.004, Y)):
            b.rbox((s * (X - .08), (y0 + y1) / 2, HIGH - .235), (.16, y1 - y0, .43), WOOD, .035)
        b.rbox((0, s * (Y - .08), HIGH - .235), (DECK[0] - .33, .16, .43), WOOD, .035)
    for x in (-X + .55, -1.75, 1.75, X - .55):
        for y in (-Y + .45, 0, Y - .45):
            b.rbox((x, y, (HIGH - .45 - 4) / 2), (.40, .40, HIGH - .45 + 4), PILE, .05)
            for d in ((-1, 0, 0), (0, -1, 0)):
                barnacles(t, x + d[0] * .20, y + d[1] * .20, SEA + .24, t.r.randint(3, 6), .24, (d[1], d[0], 0), d)
        b.rbox((x, 0, HIGH - .62), (.26, DECK[1] - .5, .34), WOOD, .03)
        for s in (-1, 1):
            b.rbox((x, s * (Y - .45), HIGH - .66), (.54, .54, .30), WOOD, .035)
            t.bolt((x, s * (Y - .45 + .27), HIGH - .66), (0, s, 0), .05)
    for y in (-Y + .45, Y - .45):
        t.bolt((-X + .55 - .27, y, HIGH - .66), (-1, 0, 0), .05)
    for y in (-3.4, -.9, 1.5, 3.6):
        t.rbox((-X - .05, y, HIGH - .20), (.12, 1.45, .28), YELLOW, .045)
        for u in (-.56, .56):
            t.bolt((-X - .11, y + u, HIGH - .20), (-1, 0, 0), .045)
    n, W, L = 31, DECK[0] - .3, DECK[1] - .3                                 # boards below it, seen from the docks and the water; the dark shows between them
    for k in range(n):
        x, h = -W / 2 + W * (k + .5) / n, W / n / 2 - .008
        b.quad([(x - h, L / 2, HIGH - .365), (x + h, L / 2, HIGH - .365), (x + h, -L / 2, HIGH - .365), (x - h, -L / 2, HIGH - .365)], -UP, WOOD, b.place_uv(WOOD, (0, 1, 0), (1, 0, 0), (x, 0, 0), L, 2 * h))
    b.make("ServiceDeck", c)
    t.make("ServiceDeckTrim", c)


SHED = (8.5, 8.2)                                        # deep (x) and wide (y)


@piece("MarinaShed")
def shed(c):
    """Boat repair shed, open towards x-. The front beam is what the hands take: its upper edge lies free, 3.44 m above the floor and
    36 cm in front of the roof. The roof rises at 22 degrees, flat enough to run on. Pivot: middle of the front, on the floor."""
    b, t, i, nv, wd = M(920), M(921), M(922), NAVY, WOOD
    X, Y, H, P = SHED[0], SHED[1] / 2, 3.42, .16
    b.slab((X / 2, 0, .015), (X, 2 * Y - .1, .03), "marina_floor", "TL")
    b.rbox((-.08, -.85, .02), (.22, 5.6, .05), "marina_metal", .012)

    def side(p, q, out, holes=()):
        """Pale boards outside, warm ones inside; holes: windows (from, to, low, high)"""
        p, q, N = V((*p, 0)), V((*q, 0)), V((*out, 0))
        L = (q - p).length
        U = (q - p) / L
        rz, n, g = math.atan2(U.y, U.x), round(L / .46), .012
        for k in range(n):
            a, e = L * k / n, L * (k + 1) / n
            pr = [(a, g), (a + g, 0), (e - g, 0), (e, g)]
            for (ua, da), (ub, db), lean in ((pr[0], pr[1], -.7), (pr[1], pr[2], 0), (pr[2], pr[3], .7)):
                us = [ua] + sorted(c for h in holes for c in h[:2] if ua + .001 < c < ub - .001) + [ub]
                for u0, u1 in zip(us, us[1:]):                                # a board beside a window is only cut as far as the window goes
                    d0, d1 = [da + (db - da) * (u - ua) / (ub - ua) for u in (u0, u1)]
                    hole = next((h for h in holes if h[0] < (u0 + u1) / 2 < h[1]), None)
                    for z0, z1 in ((0, hole[2]), (hole[3], H)) if hole else ((0, H),):
                        b.quad([p + U * u0 - N * d0 + UP * z0, p + U * u1 - N * d1 + UP * z0, p + U * u1 - N * d1 + UP * z1, p + U * u0 - N * d0 + UP * z1], N + U * lean, "marina_plank")
        b.panel(p - N * P, U, -N, 0, L, 0, H, "marina_room", holes)
        b.rbox((p + q) / 2 + UP * .10 + N * .02, (L + .04, .10, .20), nv, .02, rz)
        for k in range(1, round(L / 1.1)):
            a = L * k / round(L / 1.1)
            if not any(h[0] - .1 < a < h[1] + .1 for h in holes):
                b.rbox(p + U * a - N * (P + .02) + UP * H / 2, (.09, .06, H), wd, .012, rz)
        for h0, h1, z0, z1 in holes:
            m, cz, w, hh = p + U * (h0 + h1) / 2 - N * P / 2, (z0 + z1) / 2, h1 - h0, z1 - z0
            for s in (-1, 1):
                b.rbox(m + U * s * w / 2 + UP * cz, (.10, P + .08, hh + .10), nv, .02, rz)
                b.rbox(m + UP * (cz + s * hh / 2), (w, P + .08, .10), nv, .02, rz)
                b.quad([m + U * u * w / 2 + N * s * .012 + UP * (cz + v * hh / 2) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))], N * s, "marina_glass")
            b.rbox(m + UP * cz, (.05, .08, hh), nv, .01, rz)
    wins = [(1.6, 3.0, 1.3, 2.5), (5.5, 6.9, 1.3, 2.5)]
    side((0, -Y), (X, -Y), (0, -1), wins)
    side((X, -Y), (X, Y), (1, 0), [(1.2, 2.6, 1.6, 2.6), (5.6, 7.0, 1.6, 2.6)])
    side((X, Y), (0, Y), (0, 1), wins)
    # roof: navy sheets with standing seams. It starts behind the edge of the beam
    e0, xr, z0 = -.25, 4.25, H + .15
    zr = z0 + math.tan(math.radians(22)) * (xr - e0)
    yr, th = Y + .45, .12
    for s in (-1, 1):
        e, r = V((xr + s * (xr - e0), 0, z0)), V((xr, 0, zr))
        d, L, cen = (r - e).normalized(), (r - e).length, (e + r) / 2
        n = V((s * d.z, 0, abs(d.x)))
        tilt = math.asin(d.z) if s > 0 else -math.asin(d.z)
        q = lambda p, y, k: V((p.x, y, p.z)) + n * k
        b.quad([q(e, -yr, 0), q(e, yr, 0), q(r, yr, 0), q(r, -yr, 0)], n, "marina_roof")
        b.quad([q(e, -yr, -th), q(e, yr, -th), q(r, yr, -th), q(r, -yr, -th)], -n, "marina_plank")
        for k in range(13):
            b.rbox(V((cen.x, -yr + .08 + (2 * yr - .16) * k / 12, cen.z)) + n * .028, (L, .05, .075), "marina_roof", .016, 0, 0, tilt)
        for y in (-yr, yr):
            b.rbox(V((cen.x, y, cen.z)) - n * .07, (L + .04, .11, .25), nv, .035, 0, 0, tilt)
        b.rbox((e.x + s * .02, 0, z0 - .06), (.12, 2 * yr + .08, .20), nv, .035)
        for y in (-Y, Y):                                                    # gable
            out = 1 if y > 0 else -1
            low, high = V((xr + s * (X - xr), y - out * .013, H - .12)), V((xr, y - out * .013, zr - .08))      # far enough down behind the boards to keep the sun out
            for off, m, k in ((0, "marina_plank", 1), (.137, "marina_room", -1)):
                b.quad([V((low.x, low.y - out * off, low.z)), V((xr, low.y - out * off, low.z)), V((xr, high.y - out * off, high.z)), V((low.x, low.y - out * off, low.z + .26))], (0, out * k, 0), m)
    b.rbox((X - .06, 0, H + .025), (.16, 2 * Y - .02, .17), nv, .02)           # closes the back wall up to the roof
    b.tube([(xr, -yr - .04, zr + .04), (xr, yr + .04, zr + .04)], .12, nv, 10)
    b.lathe([(.24, 0, nv), (.24, .38, nv), (.36, .40, nv), (.36, .46, nv), (.08, .66, nv), (0, .67, nv)], 14, at(xr, 1.6, zr + .02), 40)
    # front: posts on stone feet, a boarded pier with the life ring, knee braces, the deep beam with yellow plates
    pw = .44
    for y in (-Y + .208, 2.02, Y - .208):                                     # the outer two stand proud of the side walls
        b.rbox((-.02, y, .13), (pw + .14, pw + .14, .26), "concrete", .04)
        b.rbox((-.02, y, 1.62), (pw, pw, 2.80), wd, .04)
        t.bolt((-.02 - pw / 2, y, .48), (-1, 0, 0), .042)
    n = 4
    for k in range(n):
        w = (Y - .44 - 2.24) / n
        b.rbox((.05, 2.24 + w * (k + .5), 1.52), (.12, w - .008, 2.96), "marina_plank", .016)
    b.rbox((-.30, 0, H - .20), (.62, 2 * Y + .70, .44), wd, .05)
    for y in (-3.55, -.95, 1.55, 3.55):
        t.rbox((-.625, y, H - .235), (.05, 1.05, .22), YELLOW, .022)
        for u in (-.40, .40):
            t.bolt((-.65, y + u, H - .235), (-1, 0, 0), .042)
    for y, s in ((-Y + .22, 1), (2.02, -1)):
        b.beam((-.02, y + s * .10, 1.95), (-.02, y + s * 1.05, H - .38), .24, .26, wd, .035)
    for y in (-Y + .22, Y - .22):                                            # under the ends of the beam
        b.beam((-.10, y, 2.55), (-.46, y, H - .40), .20, .18, wd, .03)
    for y in (-Y + .52, 1.72):                                               # navy frame of the opening
        b.rbox((.16, y, 1.50), (.12, .11, 3.0), nv, .025)
    b.rbox((.16, -1.03, 2.98), (.12, 5.5, .12), nv, .025)
    b.rbox((.10, 0, H + .02), (.22, 2 * Y + .024, .16), nv, .025)
    # timbers of the roof
    for y in (-2.7, 0, 2.7):
        b.rbox((xr, y, H - .12), (X - .2, .16, .22), wd, .025)
        b.rbox((xr, y, (H + zr) / 2 - .1), (.15, .15, zr - H - .1), wd, .02)
        for s in (-1, 1):
            b.beam((xr + s * 4.1, y, H + .02), (xr, y, zr - .26), .14, .16, wd, .022)
    # the bench with its board of tools, along the north wall, so that it shows from the water in front
    bx, by = 3.6, Y - .62
    b.rbox((bx, by, .92), (3.2, .72, .08), wd, .02)
    b.rbox((bx, by, .30), (3.0, .60, .05), wd, .015)
    for u in (-1.48, 0, 1.48):
        for v in (-.27, .27):
            b.rbox((bx + u, by + v, .46), (.11, .11, .88), wd, .016)
    ty, tx = Y - P - .10, 4.25                                               # the board hangs between the two windows
    i.rbox((tx, Y - P - .045, 1.62), (2.3, .06, .92), "marina_dark", .018)
    for k in range(6):
        x, L = tx - 1.0 + k * .23, .54 - k * .05
        i.rbox((x, ty, 1.64), (.048, .026, L), "marina_steel", .009)
        for s in (-1, 1):
            i.ring((x, ty, 1.64 + s * (L / 2 + .035)), (0, 1, 0), .042, .020, "marina_steel", 8, 4)
    for k, m in enumerate(("marina_red", YELLOW, "marina_blue")):
        x = tx + .46 + k * .26
        i.rbox((x, ty, 1.56), (.04, .03, .40), wd, .01)
        i.rbox((x, ty - .02, 1.78), (.17, .05, .07), m, .013)
    for x, m, h in ((-1.35, YELLOW, .24), (-.98, YELLOW, .18), (.7, "marina_red", .20), (1.28, YELLOW, .28)):
        i.soft((bx + x, by + .02, .97 + h / 2), (.32, .26, h), .035, m, None, 1)
    i.rbox((bx - .2, by - .10, 1.03), (.17, .26, .16), "marina_metal", .025)
    i.rbox((bx - .2, by - .30, 1.10), (.19, .09, .12), "marina_metal", .02)
    i.rbox((bx - .2, by - .24, 1.08), (.05, .08, .05), "marina_metal", .01)
    for u in (-.75, .75):
        b.soft((bx + u, by, .52), (.60, .46, .38), .045, YELLOW, None, 1)
    # red tool chest on wheels
    rx, ry = 2.0, 1.15
    b.soft((rx, ry, .54), (.56, .98, .76), .045, "marina_red")
    b.rbox((rx, ry, .945), (.62, 1.04, .06), "marina_dark", .018)
    for k in range(5):
        i.rbox((rx - .285, ry, .27 + k * .138), (.026, .86, .112), "marina_red", .01)
        i.rbox((rx - .305, ry, .30 + k * .138), (.026, .52, .026), "marina_steel", .008)
    for sx in (-.20, .20):
        for sy in (-.38, .38):
            i.lathe([(0, -.028, "marina_rubber"), (.075, -.028, "marina_rubber"), (.075, .028, "marina_rubber"), (0, .028, "marina_rubber")], 9, at(rx + sx, ry + sy, .105, 0, math.pi / 2), 40)
    # shelves along the back wall
    sx = X - P - .30
    for y in (-2.9, -.95, 1.0):
        for u in (-.90, .90):
            for v in (-.23, .23):
                b.slab((sx + v, y + u, 1.30), (.05, .05, 2.6), "marina_navy_deep", "FKLR")
        for z in (.30, 1.0, 1.7, 2.4):
            b.rbox((sx, y, z), (.52, 1.86, .045), "marina_navy_deep", .01)
            u = -.84
            while u < .55:
                w, h = i.r.uniform(.28, .46), i.r.uniform(.24, .42)
                if u + w < .86 and i.r.random() < .84:
                    m = i.r.choice((YELLOW, YELLOW, YELLOW, "marina_red", wd, "marina_blue", "marina_plank"))
                    i.soft((sx - .04, y + u + w / 2, z + .025 + h / 2), (.38, w - .045, h), .03, m, None, 1)
                u += w
    # a boat on trestles, bow to the water
    mx, my = 4.2, -1.75
    b.absorb(move(motorboat(871, 4.7, "hull_white"), at(mx, my, 1.36, math.pi / 2)))
    for u in (-1.35, 1.05):
        b.rbox((mx + u, my, .74), (.17, 1.05, .14), nv, .025)
        for s in (-1, 1):
            b.beam((mx + u, my + s * .80, .05), (mx + u, my + s * .34, .80), .13, .13, nv, .025)
            b.beam((mx + u - .34, my + s * .80, .08), (mx + u + .34, my + s * .80, .08), .11, .11, nv, .025)
            i.rbox((mx + u, my + s * .40, .86), (.28, .25, .10), "marina_rubber", .025, 0, s * .5)
    # yellow bin, drums, ropes, lamps
    b.soft((1.05, 1.35, .40), (.66, .66, .78), .055, YELLOW)
    i.rbox((1.05, 1.35, .805), (.73, .73, .05), YELLOW, .018)
    drum(b, 7.2, -3.4, .03, "marina_blue")
    crate(b, 6.5, 3.35, .03, .72, .1)
    crate(b, 6.52, 3.36, .75, .58, -.1)
    for y in (2.5, 3.1):
        i.absorb(move(hung_rope(), at(.13, y, 2.0, math.pi / 2)))
    for x, y, z in ((1.7, 1.0, 2.52), (1.7, -1.6, 2.62), (5.3, 1.4, 2.62)):
        top = z0 + math.tan(math.radians(22)) * (xr - e0 - abs(x - xr)) - th / math.cos(math.radians(22))
        lamp_dome(i, x, y, z, top + .02, .80)                                 # up to the boards of the roof
        i.rbox((x, y, top - .01), (.13, .13, .09), "marina_dark", .015)
    # outside: life ring on the pier
    life_ring(t, at(-.10, 2.96, 1.62, -math.pi / 2), .36, .10)
    t.tube([(-.01, 2.96, 2.13), (-.12, 2.96, 2.14)], .026, "marina_metal", 6)
    b.make("Shed", c)
    t.make("ShedTrim", c)
    i.make("ShedInside", c)
    k = M(923)                                                               # the gables are no box
    for y in (-Y + .08, Y - .08):
        ring = [(.0, H - .05), (X, H - .05), (X, H + .06), (xr, zr - .12), (.0, H + .06)]
        for o, d in ((-.08, -1), (.08, 1)):
            k.quad([(x, y + o, z) for x, z in ring][::d], (0, d, 0), "marina_plank")
        for (x, z), (u, w) in zip(ring, ring[1:] + ring[:1]):
            k.quad([(x, y - .08, z), (u, y - .08, w), (u, y + .08, w), (x, y + .08, z)], (w - z, 0, x - u), "marina_plank")
    k.make("COL_ShedGables", c)


def build(only=None):
    os.makedirs(MODELS, exist_ok=True)
    for name, fn in FILES.items():
        if only and name not in only:
            continue
        c = collection(name)
        fn(c)
        export(c, os.path.join(MODELS, name + ".fbx"), True)
        for o in c.objects:
            lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 2) for i in range(3)] for f in (min, max)]
            print("[build] %-18s %6d tris  %s to %s  %s" % (o.name, sum(len(q.vertices) - 2 for q in o.data.polygons), lo, hi, [m.name[3:] for m in o.data.materials]))
