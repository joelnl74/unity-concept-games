"""The places in the town to swing from, dressed as things that belong there: signs, lantern arches, flues, a mast rack, hoists,
a clothes line and a scaffold. Built with the kit of the shops (osb_shops.py) and in their colours.

Every one of them shows where a hand goes in the same quiet way: rope wound round the bar with a brass band at both ends, see
wrap(). Nothing else in the town has it, so keep it for places that really can be held.

The pivot of a piece is its hold (the scaffold: the ground below its street side), x+ is the way the route runs, y+ away from the
street. A piece is therefore placed exactly on the hold it belongs to. The coordinator makes prefabs of them and places them by
hand in the Unity Editor. COL_* is collision only; cloth and leaves have none.
RopeGrip, BeamGrip, Lantern and VineGarland are for any bar, beam or arm: use them for the next place to swing from.
What glows at night is on shop_lamp_glow and shop_sign_glow (Config/Lamps_Shops).
"""
import math

from mathutils import Matrix
from osb_core import UP, V, collection, export
from osb_cafe import STONE, vine
from osb_shops import LAMP, Q, at, sign_board

IRON, BRASS, ROPE = "@iron", "@brass", "@rope"
QUARTER = math.pi / 2


# ---------------------------------------------------------------- shared parts
def along(p0, p1):
    """A frame at p0 whose z runs to p1, and the distance."""
    p0, d = V(p0), V(p1) - V(p0)
    return Matrix.Translation(p0) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(), d.length


def wrap(b, p0, p1, r, wide=1.0, high=1.0, tail=True):
    """The mark of a hold: rope wound round a bar of radius r, a brass band at both ends and one loose end.
    wide and high stretch it over a beam that is not round: factors on x and z of a bar along y."""
    xf, L = along(p0, p1)
    if wide != 1 or high != 1:
        m = (V(p0) + V(p1)) / 2
        xf = Matrix.Translation(m) @ Matrix.Diagonal((wide, 1, high, 1)) @ Matrix.Translation(-m) @ xf
    band, n = .085, max(4, round((L - .17) / .078))
    p = (L - 2 * band) / n
    low, top = r + .012, r + .044
    prof = [(low, band, ROPE + ":.84")]
    for i in range(n):                                                        # each turn: up, over and down again
        z = band + p * i
        prof += [(top, z + p * .32, ROPE + ":1.04"), (top, z + p * .68, ROPE + ":.92"), (low, z + p, ROPE + ":.84")]
    b.lathe(prof, 10, xf, 85)
    for z in (0, L - band):
        q = r + .052
        b.lathe([(r, z, BRASS), (q - .012, z, BRASS), (q, z + .012, BRASS), (q, z + band - .012, BRASS), (q - .012, z + band, BRASS), (r, z + band, BRASS)], 12, xf, 95)
    if tail:
        a = V(p0).lerp(V(p1), .16) - UP * (top * high - .01)
        s = (V(p1) - V(p0)).normalized() * .05
        b.tube([a, a - UP * .10 + s * .5, a - UP * .24 + s, a - UP * .33 + s * .8], [.024, .022, .022, .030], ROPE, 6)
        b.ball(a - UP * .27 + s, .036, ROPE + ":.9", 7, 5)


def lantern(c):
    """Hanging lantern of iron and glowing glass, .85 high. Pivot: the underside of what it hangs from."""
    b, m, x, y, z, drop, s = Q(505), IRON, 0, 0, 0, .16, 1.15
    b.rod((x, y, z), (x, y, z - drop - .02), .012, m, 6, caps=False)
    b.lathe([(0, -.60, BRASS), (.03, -.59, BRASS), (.045, -.55, m), (.10, -.52, m), (.125, -.49, m), (.110, -.475, LAMP), (.150, -.19, LAMP), (.205, -.20, m), (.215, -.175, m), (.12, -.08, m), (.05, -.05, m), (.05, .0, m), (0, .02, m)],
            8, at(x, y, z - drop, 0, 0, 0, s))
    for i in range(4):
        a = QUARTER * (i + .5)
        k, q = math.cos(a) * s, math.sin(a) * s
        b.rod((x + .116 * k, y + .116 * q, z - drop - .49 * s), (x + .156 * k, y + .156 * q, z - drop - .18 * s), .011, m, 4, caps=False)
    b.make("Swing_Lantern", c)
    solid(c, "Swing_Lantern", ((0, 0, -.50), (.36, .36, .66)))


def rope_grip(c):
    """The mark of a hold for a round bar of about .07 that runs along x. Pivot: the middle of the bar."""
    b = Q(580)
    wrap(b, (-.62, 0, 0), (.62, 0, 0), .072)
    b.make("Swing_RopeGrip", c)
    solid(c, "Swing_RopeGrip", ((-.62, 0, 0), (.62, 0, 0), .11))


def beam_grip(c):
    """The mark of a hold for a timber of .16 x .22 that runs along y. Pivot: the hold, .04 below its underside."""
    b = Q(520)
    wrap(b, (0, -.66, .15), (0, .66, .15), .117, 1.0, 1.36)
    b.make("Swing_BeamGrip", c)
    solid(c, "Swing_BeamGrip", ((0, 0, .15), (.30, 1.32, .40)))


def foot(b, x, y, z, w=.34):
    b.rbox((x, y, z + .06), (w, w, .12), STONE, .03, hide=(2, -1))


def solid(c, name, *hulls):
    """Collision: boxes (centre, size), or bars between two points (p0, p1, thickness)."""
    k = Q()
    for h in hulls:
        if len(h) == 2:
            k.hull(*h)
        else:
            k.cyl(h[0], h[1], h[2], None, STONE, 6)
    k.make("COL_" + name, c)


# ---------------------------------------------------------------- bookstore
def books_banner(c):
    """Beam over the pavement with a banner that shows an open book. The house front is at y 2.7."""
    b = Q(501)
    b.rbox((0, 1.45, .10), (.20, 5.0, .20), IRON, .03)
    wrap(b, (0, -.62, .10), (0, .62, .10), .125)
    b.ball((0, -1.09, .10), .11, BRASS, 10, 6)
    b.rod((0, -.86, .20), (0, 2.66, 1.02), .026, IRON, 8)
    b.rbox((0, 2.66, 1.02), (.22, .10, .30), IRON, .02)
    b.rbox((0, 2.67, .02), (.34, .08, .62), IRON, .02)
    b.tube([(0, 2.62, -.78), (0, 2.42, -.70), (0, 2.12, -.42), (0, 1.98, -.10), (0, 1.94, .04)], .032, IRON, 7)
    b.ball((0, 2.60, -.80), .055, BRASS, 8, 5)
    # banner between two rods, a little full of wind
    y0, y1, top, low, nv, nu = .80, 1.88, -.16, -1.98, 8, 4
    for y in (y0 + .10, y1 - .10):
        b.rod((0, y, .02), (0, y, top + .02), .012, IRON, 5, caps=False)
    b.rod((0, y0 - .08, top), (0, y1 + .08, top), .024, "@oak", 8)
    sway = lambda u, t: .05 * math.sin(t * 4.2 + u * 1.4) * t
    point = lambda u, t: V((sway(u, t), y0 + (y1 - y0) * u, top + (low - top) * t - (.26 * (1 - abs(2 * u - 1)) if t == 1 else 0)))
    for i in range(nv):
        for j in range(nu):
            u0, u1, t0, t1 = j / nu, (j + 1) / nu, i / nv, (i + 1) / nv
            m = "@tomato" if i in (0, nv - 1) else "@navy_light"
            p = [point(u0, t0), point(u1, t0), point(u1, t1), point(u0, t1)]
            for s in (-1, 1):
                b.quad([q + V((s * .008, 0, 0)) for q in p], (s, 0, 0), m)
    for s in (-1, 1):                                                         # the book, on both sides
        o = Q(1)
        page = [(.0, -.24), (.12, -.19), (.26, -.18), (.40, -.23), (.40, .17), (.26, .22), (.12, .21), (.0, .15)]
        v0 = len(b.v)
        for k in (-1, 1):
            q = [(k * x, z) for x, z in page]
            o.relief(q if k > 0 else q[::-1], 0, -.05, "@cream" if k > 0 else "@paper", .012)
            for j in range(3):
                o.stroke([(k * .09, .11 - .10 * j), (k * .21, .13 - .10 * j), (k * .33, .09 - .10 * j)], .030, -.049, -.056, "@navy")
        b.merge(o, at(s * .009, (y0 + y1) / 2, -1.02, s * QUARTER, 0, 0, 1.12))
        for i in range(v0, len(b.v)):                                         # bent like the cloth, so that it lies on it
            p = b.v[i]
            p.x += sway((p.y - y0) / (y1 - y0), (top - p.z) / (top - low))
    b.make("Swing_BooksBanner", c)
    solid(c, "Swing_BooksBanner", ((0, 1.45, .10), (.20, 5.0, .20)), ((0, 0, .10), (.32, 1.24, .32)))


def books_sign(c):
    """Roof sign: the name of the shop on both sides, over a bar. The roof is 2.86 below the bar.
    The board starts 1.5 above the bar: the camera looks at the next hold through the gap (SandboxCameraTests)."""
    b, m, X = Q(502), IRON, 2.36
    sign, _ = sign_board(c, None, "BOOKS", 4.5, 1.36, 1.12, "navy", "oak_light")
    for s in (-1, 1):
        b.merge(sign, at(s * .005, 0, 2.2, s * QUARTER))
    for y in (-X, X):
        b.rbox((0, y, .11), (.14, .14, 5.94), m, .025)
        b.ball((0, y, 3.15), .10, BRASS, 10, 6)
        for z in (1.65, 2.75):                                                # lugs that hold the board
            b.rbox((0, math.copysign(2.28, y), z), (.06, .14, .10), m, .012)
        foot(b, 0, y, -2.86, .46)
        for s in (-1, 1):
            b.rod((s * .95, y, -2.80), (0, y, -.55), .034, m, 8)
            foot(b, s * .95, y, -2.86, .24)
    b.rod((0, -X, 0), (0, X, 0), .062, m, 12, .012)
    wrap(b, (0, -.66, 0), (0, .66, 0), .062)
    b.make("Swing_BooksSign", c)
    solid(c, "Swing_BooksSign", ((0, 0, 2.2), (.34, 4.5, 1.36)), *[((0, y, .11), (.14, .14, 5.94)) for y in (-X, X)], *[((s * .95, y, -2.80), (0, y, -.55), .034) for s in (-1, 1) for y in (-X, X)],
          ((0, -X, 0), (0, X, 0), .08))


# ---------------------------------------------------------------- lantern arches over the lanes
def arch(c, name, lane, west, east):
    """Two iron arches side by side with the bar between them; the plate faces the street. west, east: depth of the roofs.
    Two of the lanterns hang from it at x -1.96 and 1.96 on the street side; they are put in in the prefab."""
    b, m, X, Y, H = Q(510), IRON, 2.95, .80, .98
    rise = lambda x: .06 + H * math.sqrt(max(0, 1 - (x / X) ** 2)) ** 1.15
    xs = [X * math.sin(QUARTER * (-1 + 2 * i / 18)) for i in range(19)]
    for y in (-Y, Y):
        for s, d in ((-1, west), (1, east)):
            b.rbox((s * X, y, -d / 2 + .05), (.11, .11, d + .10), m, .02)
            foot(b, s * X, y, -d, .28)
            b.tube([(s * X, y, -.86), (s * (X - .14), y, -.42), (s * (X - .42), y, -.13), (s * (X - .86), y, .0)], .024, m, 6)
            b.ball((s * X, y, .16), .075, BRASS, 8, 5)
        b.rod((-X, y, 0), (X, y, 0), .036, m, 8)
        b.tube([(x, y, rise(x)) for x in xs], .038, m, 7)
        for i in range(1, 12):                                                # bars under the arch, not behind the plate
            x = -X + 2 * X * i / 12
            if y > 0 or abs(x) > 1.5 or i in (4, 8):                              # these two carry the plate
                b.rod((x, y, .02), (x, y, rise(x)), .014, m, 5, caps=False)
    for x in (-X, X):
        b.rod((x, -Y, .02), (x, Y, .02), .028, m, 7)
    b.rod((0, -Y, rise(0)), (0, Y, rise(0)), .028, m, 7)
    # the name of the lane
    w, z = 2.76, .48
    b.rbox((0, -Y - .005, z), (w, .05, .50), "@navy", .016)
    for s in (-1, 1):
        b.rbox((0, -Y - .005, z + s * .245), (w + .06, .10, .05), "@oak_light", .014)
        b.rbox((s * (w / 2 + .005), -Y - .005, z), (.05, .10, .50), "@oak_light", .014)
        o = Q(1)                                                              # the name on both sides: the lane can be entered from both ends
        o.text(lane, .34, (0, -.025, 0), "shop_sign_glow", .035, .008, .006, 3, 1.06)
        b.merge(o, at(0, -Y - .005, z, 0 if s < 0 else math.pi))
    # the bar
    b.rod((0, -Y, 0), (0, Y, 0), .070, m, 12)
    wrap(b, (0, -.60, 0), (0, .60, 0), .072)
    b.make("Swing_Arch" + name, c)
    solid(c, "Swing_Arch" + name, *[((s * X, y, -d / 2 + .05), (.12, .12, d + .10)) for y in (-Y, Y) for s, d in ((-1, west), (1, east))], ((0, -Y, 0), (0, Y, 0), .07),
          *[((-X, y, 0), (X, y, 0), .05) for y in (-Y, Y)])


# ---------------------------------------------------------------- roofs
def garland(c):
    """Vines along a beam of 10 m and down its posts. Pivot: the middle of the street side of the beam, at its top. The strands
    are .9 to 2.3 long, so the beam has to be that high."""
    b, n = Q(521), 58
    for i in range(n):
        x = -5.05 + 10.1 * (i + .5) / n + b.r.uniform(-.05, .05)
        d = V((b.r.uniform(-.7, .7), -.55 + b.r.uniform(-.3, .2), b.r.uniform(-.7, .15)))
        L = b.r.uniform(.26, .36)
        b.leafy((x, .06 + .10 * (i % 2), .03), d, V((d.x * .3, -.6, .75)), L, L * .64, ("leaf_a", "leaf_b", "leaf_lime", "leaf_a")[i % 4], .3, .2, V((0, -.5, .8)))
    for k, (x, L, count) in enumerate(((-4.92, 2.1, 46), (-4.05, .9, 20), (-.45, 1.2, 26), (.18, 2.3, 48), (3.35, .9, 20), (5.22, 2.2, 46))):
        o = Q(530 + k)
        vine(o, L, 60 + k, count, .30)
        b.merge(o, at(x, 0, 0))
    b.make("Swing_VineGarland", c)


def flues(c):
    """Two flues of the bakery's ovens, braced by a bar. The roof is 3.06 below it."""
    b, D, Y = Q(540), 3.06, 1.93
    for s in (-1, 1):
        y, top = s * Y, .52 if s < 0 else 1.06
        for i, (z, w) in enumerate(((.0, .62), (.30, .58), (.60, .58))):
            b.rbox((0, y, -D + z + .15), (w, w, .296), "@brick_red:%s" % (.86, 1.0, .93)[i], .03)
        b.rbox((0, y, -D + .95), (.72, .72, .11), STONE, .03)
        p = [(.24, -D + 1.0, IRON), (.25, -D + 1.06, "@steel")]
        for z in (-1.30, -.55):
            p += [(.20, z - .04, "@steel:.8"), (.222, z - .03, "@steel:.8"), (.222, z + .03, "@steel:.8"), (.20, z + .04, "@steel")]
        p[2:2] = [(.20, -D + 1.10, "@steel")]
        p += [(.20, top, "@steel:.7"), (0, top, IRON)]
        b.lathe(p, 14, at(0, y, 0))
        for i in range(3):                                                    # cowl
            a = i * 2.094 + .5
            b.rod((.17 * math.cos(a), y + .17 * math.sin(a), top - .06), (.17 * math.cos(a), y + .17 * math.sin(a), top + .20), .014, IRON, 4, caps=False)
        b.lathe([(0, .17, IRON), (.32, .15, IRON), (.33, .17, "@terracotta"), (.10, .36, "@terracotta"), (.04, .38, BRASS), (.05, .43, BRASS), (0, .47, BRASS)], 14, at(0, y, top))
        b.lathe([(.20, -.09, IRON), (.245, -.09, IRON), (.245, .09, IRON), (.20, .09, IRON)], 14, at(0, y, 0), 95)       # clamp of the bar
        b.tube([(0, y - s * .19, -.92), (0, y - s * .46, -.52), (0, y - s * .86, -.03)], .028, IRON, 7)
        b.rbox((0, y - s * .20, -.94), (.12, .07, .20), IRON, .015)
    b.rod((0, -Y, 0), (0, Y, 0), .058, IRON, 12)
    wrap(b, (0, -.66, 0), (0, .66, 0), .058)
    b.make("Swing_OvenFlues", c)
    k = [((0, s * Y, -D + .5), (.66, .66, 1.0)) for s in (-1, 1)] + [((0, s * Y, -D + 1.0), (0, s * Y, .60 if s < 0 else 1.12), .20) for s in (-1, 1)]
    solid(c, "Swing_OvenFlues", *k, ((0, -Y, 0), (0, Y, 0), .075))


def mast_rack(c):
    """Trestles with a spare mast to hold and a spar with a furled sail on the roof between them. The roof is 2.96 below; the front
    wall is close. Nothing is above the mast: the camera looks at the next hold over it (SandboxCameraTests)."""
    b, D, W = Q(550), 2.96, "@white"
    ys = (-1.05, 2.45)
    for y in ys:
        for s in (-1, 1):
            p, q = V((s * .92, y, -D + .06)), V((s * .02, y, .14))
            d = q - p
            b.rbox((p + q) / 2, (.13, .13, d.length), W, .022, 0, 0, math.atan2(d.x, d.z))
            foot(b, s * .92, y, -D, .30)
        b.rbox((0, y, -1.62), (1.08, .10, .13), "@teal", .02)
        b.rbox((0, y, -.12), (.46, .16, .13), "@teal", .02)
        b.rbox((0, y, -D + .13), (.62, .20, .26), "@teal", .02)               # block under the spar
    for s in (-1, 1):                                                         # braces between the trestles, outside the way of the body
        b.rod((s * .50, ys[0], -1.62), (s * .50, ys[1], -1.62), .036, W, 7)
    # the mast
    b.rod((0, -1.62, 0), (0, 3.75, 0), .070, "@oak_light", 12, .02, True, .055)
    for y, m in ((-1.50, BRASS), (3.55, BRASS), (3.0, "@teal_light")):
        b.rod((0, y - .045, 0), (0, y + .045, 0), .084, m, 12, .01)
    wrap(b, (0, -.62, 0), (0, .62, 0), .070)
    # spar with the sail rolled round it
    z, n = -D + .42, 9
    b.rod((0, -1.55, z), (0, 3.35, z), .045, "@oak", 10)
    P = [(0, -1.32 + 4.4 * i / n, z + .02) for i in range(n + 1)]
    b.tube(P, [.05] + [.145 + .022 * (i % 2) for i in range(n - 1)] + [.06], "@cream", 12)
    for i in range(1, n):
        y = P[i][1]
        if i % 2:
            b.lathe([(.158, -.022, ROPE), (.172, 0, ROPE), (.158, .022, ROPE)], 10, along((0, y, z + .02), (0, y + 1, z + .02))[0])
    # pennant at the back
    b.rod((0, ys[1], .10), (0, ys[1], 2.05), .022, W, 7)
    b.ball((0, ys[1], 2.08), .045, BRASS, 8, 5)
    pts = [(.02, 1.98), (.34, 1.86), (.68, 1.80), (.34, 1.66), (.02, 1.50)]
    for s in (-1, 1):
        o = V((0, s * .006, 0))
        wave = lambda q: V((q[0], ys[1] + .05 * math.sin(q[0] * 8), q[1])) + o
        for tri in ((0, 1, 4), (1, 3, 4), (1, 2, 3)):
            b.quad([wave(pts[i]) for i in tri], (0, s, 0), "@tomato")
    b.make("Swing_MastRack", c)
    k = [((s * .92, y, -D + .06), (s * .02, y, .14), .07) for y in ys for s in (-1, 1)]
    solid(c, "Swing_MastRack", *k, ((0, -1.62, 0), (0, 3.75, 0), .085), ((0, -1.4, z + .02), (0, 3.2, z + .02), .15), *[((0, y, -1.62), (1.08, .10, .13)) for y in ys])


# ---------------------------------------------------------------- hoists
def hook_block(b, z, s=1.0, cheek="@iron"):
    """Pulley block with a hook; z is the ring the sling hangs in. Returns the height of the wire above it."""
    for x in (-1, 1):
        b.rbox((x * .085 * s, 0, z + .46 * s), (.045 * s, .34 * s, .50 * s), cheek, .016)
        b.rbox((x * .112 * s, 0, z + .46 * s), (.016 * s, .20 * s, .20 * s), BRASS, .006)
    b.lathe([(0, -.045 * s, "@steel"), (.21 * s, -.045 * s, "@steel"), (.17 * s, 0, "@steel:.8"), (.21 * s, .045 * s, "@steel"), (0, .045 * s, "@steel")], 14, at(0, 0, z + .50 * s, 0, 0, QUARTER))
    R = .105 * s
    b.rod((0, 0, z + .24 * s), (0, 0, z + .12 * s), .030 * s, IRON, 8)
    b.tube([(0, R * math.sin(a), z + .03 * s + R * math.cos(a)) for a in [i * .52 for i in range(10)]], [.030 * s] * 7 + [.026 * s, .020 * s, .010 * s], IRON, 7)
    return z + .66 * s


def wires(b, y, x, z0, z1):
    for s in (-1, 1):
        b.rod((s * x, y, z0), (s * x, y, z1), .013, IRON, 5, caps=False)


def loop(b, y, m, stripe):
    """A canvas belt that hangs in a loop over the bar, open towards the way of the route."""
    n, h, w = 18, .52, .085
    p = [V((.30 * math.sin(a) * (1 - .35 * math.cos(a)), y, .10 - h + h * math.cos(a))) for a in [2 * math.pi * i / n for i in range(n + 1)]]
    for q0, q1 in zip(p, p[1:]):
        t = (q1 - q0).normalized()
        nn = V((t.z, 0, -t.x))
        for s in (-1, 1):
            o = nn * s * .010
            for a, e, k in ((-w, -w * .3, m), (-w * .3, w * .3, stripe), (w * .3, w, m)):
                b.quad([q0 + V((0, a, 0)) + o, q1 + V((0, a, 0)) + o, q1 + V((0, e, 0)) + o, q0 + V((0, e, 0)) + o], nn * s, k)


def boat_hoist(c):
    """The boathouse's hoist, reaching from the roof over the street. The roof is .16 below the bar, its edge at y 4.6."""
    b, T, Y = Q(560), "@teal", 7.1
    b.rbox((0, Y, 1.72), (.32, .32, 3.76), T, .035)
    foot(b, 0, Y, -.17, .80)
    b.rbox((0, Y, 3.62), (.40, .40, .10), "@white", .025)
    b.ball((0, Y, 3.74), .10, BRASS, 10, 6)
    b.rbox((0, 2.85, 2.72), (.24, 9.3, .28), T, .035)
    for y in (-1.80, -1.10):
        b.rbox((0, y, 2.72), (.262, .30, .302), "@white", .02)
    b.rod((0, Y - .1, 3.48), (0, -1.35, 2.90), .022, IRON, 6)
    b.rbox((0, Y - .62, 2.10), (.14, .14, 1.42), T, .02, 0, .72)
    # drum with the wire
    b.rod((-.28, Y - .32, .95), (.28, Y - .32, .95), .15, ROPE + ":.9", 12, .01)
    for x in (-.30, .30):
        b.rod((x - .02, Y - .32, .95), (x + .02, Y - .32, .95), .22, IRON, 14, .008)
    b.rod((.32, Y - .32, .95), (.46, Y - .32, .95), .022, BRASS, 7)
    b.rod((.45, Y - .32, .95), (.45, Y - .32, 1.22), .022, BRASS, 7)
    b.rod((0, Y - .46, 1.02), (0, .16, 2.52), .012, IRON, 5, caps=False)
    # block, sling and bar
    b.rbox((0, 0, 2.52), (.20, .44, .16), IRON, .02)
    top = hook_block(b, 1.02, 1.0, "@white")
    wires(b, 0, .05, top, 2.46)
    for s in (-1, 1):
        b.rod((0, s * .02, .96), (0, s * .80, .06), .022, ROPE, 7, caps=False)
        b.rod((0, s * .76, 0), (0, s * .84, 0), .088, BRASS, 12, .01)
        loop(b, s * .72, "@cream", "@tomato")
    b.rod((0, -.96, 0), (0, .96, 0), .055, "@oak", 12, .015)
    wrap(b, (0, -.52, 0), (0, .52, 0), .055)
    b.make("Swing_BoatHoist", c)
    solid(c, "Swing_BoatHoist", ((0, Y, 1.72), (.32, .32, 3.76)), ((0, 2.85, 2.72), (.24, 9.3, .28)), ((0, -.96, 0), (0, .96, 0), .07), ((0, Y - .32, .95), (.70, .44, .44)))


def crane_hook(c):
    """Block and sling for the crane in the yard; the underside of its arm is 2.42 above the bar."""
    b = Q(570)
    b.rbox((0, 0, 2.36), (.62, .56, .16), IRON, .025)
    for x in (-.24, .24):
        for y in (-.25, .25):
            b.rod((x - .05, y, 2.44), (x + .05, y, 2.44), .075, "@steel", 10, .01)
    top = hook_block(b, 1.05, 1.25, "@tomato")
    wires(b, 0, .06, top, 2.30)
    b.ring((0, 0, .98), (1, 0, 0), .10, .024, "@steel", 14, 6)
    for s in (-1, 1):                                                         # chains
        p, q = V((0, s * .06, .90)), V((0, s * .92, .08))
        n = 13
        for i in range(n):
            a = p.lerp(q, (i + .5) / n)
            xf = along(a, q)[0] @ (Matrix.Rotation(QUARTER, 4, 'Z') if i % 2 else Matrix.Identity(4))
            o = Q(1)
            o.rbox((0, 0, 0), (.062, .024, .115), "@steel" if i % 2 else "@steel:.85", .010)
            b.merge(o, xf)
        b.rod((0, s * .87, 0), (0, s * .97, 0), .092, BRASS, 12, .01)
    b.rod((0, -1.08, 0), (0, 1.08, 0), .060, "@oak", 12, .015)
    wrap(b, (0, -.60, 0), (0, .60, 0), .060)
    b.make("Swing_CraneHook", c)
    solid(c, "Swing_CraneHook", ((0, -1.08, 0), (0, 1.08, 0), .075), ((0, 0, 1.65), (.30, .44, .72)))


# ---------------------------------------------------------------- homes, yard
def garment(b, x, w, h, m, kind, z=-.03):
    """Washing on the line at z, both sides."""
    if kind == "shirt":
        o = [(-.18, 0), (.18, 0), (.46, -.16), (.38, -.36), (.24, -.28), (.24, -h), (-.24, -h), (-.24, -.28), (-.38, -.36), (-.46, -.16)]
        parts = [[o[i] for i in t] for t in ((0, 9, 7), (9, 8, 7), (0, 7, 4), (0, 4, 1), (1, 4, 2), (2, 4, 3), (7, 6, 5), (7, 5, 4))]
    else:
        n = 4
        parts = [[(-w / 2 + w * i / n, 0), (-w / 2 + w * (i + 1) / n, 0), (-w / 2 + w * (i + 1) / n, -h), (-w / 2 + w * i / n, -h)] for i in range(n)]
    put = lambda q: V((x + q[0], .07 * math.sin(x * 3 + q[0] * 5) * min(1, -q[1] * 1.6) - .10 * q[1] * q[1], z + q[1]))
    for t in parts:
        for s in (-1, 1):
            b.quad([put(q) + V((0, s * .008, 0)) for q in t], (0, s, .1), m if kind != "stripes" or parts.index(t) % 2 else "@white")
    for e in (-1, 1):
        b.rbox((x + e * (w * .40 if kind != "shirt" else .16), 0, z + .01), (.03, .05, .11), "@oak_light", .006)


def clothes_line(c):
    """High line between two posts beside the homes. Pivot: the hold, in the middle of the line, 4.86 above the garden."""
    b, X, D = Q(590), 2.42, 4.86
    for s in (-1, 1):
        b.rod((s * X, 0, -D - .3), (s * X, 0, .42), .080, "@white", 10, .02, True, .062)
        b.rod((s * X, 0, -D + .02), (s * X, 0, -D + .24), .125, "@oak_dark", 10, .02)
        b.ball((s * X, 0, .46), .085, BRASS, 10, 6)
        b.rbox((s * X, 0, .16), (.10, .92, .10), "@white", .02)
        b.lathe([(0, -.03, "@teal"), (.13, -.03, "@teal"), (.105, 0, ROPE), (.13, .03, "@teal"), (0, .03, "@teal")], 14, at(s * (X - .12), 0, .02, 0, QUARTER))
        for k in range(3):                                                    # iron steps up the post
            b.rod((s * X - .19, 0, -3.5 + k * .95), (s * X + .19, 0, -3.5 + k * .95), .020, IRON, 6)
    b.rod((-X, 0, 0), (X, 0, 0), .022, ROPE, 7, caps=False)
    b.rod((-.60, 0, 0), (.60, 0, 0), .034, "@oak", 8)
    wrap(b, (-.56, 0, 0), (.56, 0, 0), .034)
    for x, w, h, m, kind in ((-1.92, .55, .95, "@tomato", "stripes"), (-1.20, .92, .86, "@sky", "shirt"), (1.22, .92, .82, "@white", "shirt"), (1.94, .58, 1.0, "@teal_light", "towel")):
        garment(b, x, w, h, m, kind)
    b.make("Swing_ClothesLine", c)
    solid(c, "Swing_ClothesLine", *[((s * X, 0, -D - .2), (s * X, 0, .48), .085) for s in (-1, 1)], ((-X, 0, 0), (X, 0, 0), .03), ((-.58, 0, 0), (.58, 0, 0), .075))


def scaffold(c):
    """Two bays and two floors against the shed in the yard: the wall is at x 1.5, its eave at x .7 and 6.3 high. An arm with a bar
    reaches out at the top of the bay on the left. Pivot: the ground in the middle of the outer posts."""
    b, m, ys, X = Q(600), "@steel", (-2.25, 0, 2.25), 1.12
    bar = V((-1.25, -1.125, 6.5))
    for y in ys:
        for x, top in ((0, 6.75 if y <= 0 else 5.4), (X, 5.35)):
            b.rod((x, y, .05), (x, y, top), .036, m, 8)
            b.rbox((x, y, .03), (.26, .26, .06), "@oak_dark", .015)
            for z in (2.0, 4.1):
                b.rbox((x, y, z), (.10, .10, .10), "@iron_light", .015)
        for z in (2.0, 4.1):
            b.rod((-.10, y, z), (X + .10, y, z), .032, m, 7)
    for x in (0, X):
        for z in (2.0, 4.1):
            b.rod((x, ys[0] - .15, z), (x, ys[2] + .15, z), .032, m, 7)
    for z in (4.75, 5.25):                                                    # rail on the upper floor; the bay with the arm stays open
        b.rod((0, 0, z), (0, ys[2] + .12, z), .028, m, 7)
        b.rod((0, ys[2], z), (X, ys[2], z), .028, m, 7)
    b.rod((-.05, ys[0], .30), (-.05, 0, 1.95), .026, m, 6)
    b.rod((-.05, ys[2], 2.15), (-.05, 0, 4.05), .026, m, 6)
    for z in (2.0, 4.1):
        for i in range(4):
            x = .13 + .285 * i
            b.rbox((x, .02 * (i % 2), z + .065), (.270, 4.86 - .10 * (i % 3), .055), "@oak_light:%s" % (.96, 1.05, .90, 1.0)[i], .012)
    # canvas over the lower half of the closed bay
    n = 6
    for i in range(n):
        for j in range(3):
            y0, y1, z0, z1 = .06 + 2.13 * i / n, .06 + 2.13 * (i + 1) / n, 2.35 + .57 * j, 2.35 + .57 * (j + 1)
            f = lambda y, z: V((-.055 - .075 * math.sin(math.pi * (z - 2.35) / 1.71) * abs(math.sin(y * 3.1)), y, z))
            p = [f(y0, z0), f(y1, z0), f(y1, z1), f(y0, z1)]
            for s in (-1, 1):
                b.quad([q + V((s * .007, 0, 0)) for q in p], [V((s, s * .35 * math.cos(q.y * 6.2), 0)) for q in p], "@teal_light" if i % 2 else "@cream")
    for i in range(4):
        y = .12 + 2.0 * i / 3
        for z in (2.35, 4.06):
            b.rod((-.06, y, z), (0, y, z + (-.30 if z < 3 else .04)), .010, ROPE, 5, caps=False)
    # ladder at the far end
    a, e = V((.36, ys[2] + .62, .05)), V((.36, ys[2] + .14, 4.65))
    for s in (-1, 1):
        o = V((s * .20, 0, 0))
        b.rod(a + o, e + o, .030, "@oak", 7)
    for i in range(14):
        q = a.lerp(e, (i + .7) / 14)
        b.rod(q - V((.20, 0, 0)), q + V((.20, 0, 0)), .018, "@oak_light", 6)
    # the arm at the top: two outriggers with the bar between them, wheel and bucket
    b.rod((0, ys[0] - .1, bar.z), (0, .1, bar.z), .034, m, 7)
    for y in (ys[0], 0):
        b.rod((.05, y, bar.z), (bar.x - .08, y, bar.z), .036, m, 8)
        b.rod((0, y, bar.z - .95), (bar.x + .35, y, bar.z - .03), .026, m, 6)
    b.rod((bar.x, ys[0] - .08, bar.z), (bar.x, .08, bar.z), .050, m, 10)
    wrap(b, bar - V((0, .60, 0)), bar + V((0, .60, 0)), .050)
    w = V((bar.x, .30, bar.z))
    b.rod((bar.x, 0, bar.z), (bar.x, .42, bar.z), .034, m, 7)
    b.lathe([(0, -.03, IRON), (.17, -.03, IRON), (.13, 0, ROPE), (.17, .03, IRON), (0, .03, IRON)], 14, at(w.x, w.y, w.z - .19, 0, QUARTER))
    b.rod((w.x + .14, w.y, w.z - .19), (w.x + .14, w.y, 3.42), .013, ROPE, 5, caps=False)
    b.lathe([(0, 0, "@sky"), (.12, 0, "@sky"), (.17, .30, "@sky"), (.18, .31, "@steel"), (.155, .31, "@slate"), (.12, .05, "@slate"), (0, .05, "@slate")], 12, at(w.x + .14, w.y, 2.92))
    b.tube([(w.x + .14, w.y - .165, 3.21), (w.x + .14, w.y - .10, 3.38), (w.x + .14, w.y, 3.43), (w.x + .14, w.y + .10, 3.38), (w.x + .14, w.y + .165, 3.21)], .010, IRON, 5)
    b.make("Swing_Scaffold", c)
    k = [((.56, 0, z + .04), (1.20, 4.86, .11)) for z in (2.0, 4.1)]
    for y in ys:
        k += [((0, y, 0), (0, y, 6.75 if y <= 0 else 5.4), .045), ((X, y, 0), (X, y, 5.35), .045)]
    k += [((0, 0, z), (0, ys[2], z), .035) for z in (4.75, 5.25)] + [((0, ys[2], z), (X, ys[2], z), .035) for z in (4.75, 5.25)]
    k += [((-.07, 1.125, 3.2), (.06, 2.13, 1.72)), (V((bar.x, ys[0], bar.z)), V((bar.x, 0, bar.z)), .065)] + [((0, y, bar.z), (bar.x, y, bar.z), .045) for y in (ys[0], 0)]
    k += [((.36, ys[2] + .38, 2.3), (.44, .10, 4.4))]
    solid(c, "Swing_Scaffold", *k)


def build():
    c = collection("Swing")
    lantern(c)
    rope_grip(c)
    beam_grip(c)
    garland(c)
    books_banner(c)
    books_sign(c)
    arch(c, "West", "PAGE LANE", 11.6 - 8.84, 11.6 - 8.24)
    arch(c, "East", "BAKER'S LANE", 11.7 - 9.44, 11.7 - 8.04)
    flues(c)
    mast_rack(c)
    boat_hoist(c)
    crane_hook(c)
    clothes_line(c)
    scaffold(c)
    export(c, "Swing.fbx", True)
    for o in c.objects:
        lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 2) for i in range(3)] for f in (min, max)]
        print("[build] %-26s %5d tris  %2d materials  %s to %s" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), len(o.data.materials), lo, hi))
    return {"objects": len(c.objects), "tris": sum(len(p.vertices) - 2 for o in c.objects for p in o.data.polygons)}
