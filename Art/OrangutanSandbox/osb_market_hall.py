"""The building of the supermarket and what is fixed to it: hall, roof truss, mezzanine and stock stairs. See osb_market.py.

Sizes that the pieces share, in metres: the hall is 24 x 16, a bay is 4, the tie beams of the trusses hang at 5.55 to 5.89 and the
floor of the mezzanine lies at 3.75.
"""
import math

from mathutils import Matrix
from osb_core import UP, V
from osb_market import M, WOOD, bolt, piece, post

HX, D, BAY = 12.0, 16.0, 4.0
EAVE, SLOPE = 6.10, .45                                                       # ceiling height at the walls, and how steep it goes up
RIDGE = EAVE + SLOPE * D / 2
TIE = (5.55, 5.89)
MEZZ = 3.75
DOOR_X, DOOR_W, DOOR_H = 10.0, 2.30, 2.75
SKY = (2.3, 7.8)                                                              # skylights, along the slope from the wall
FALL = math.sqrt(1 + SLOPE * SLOPE)


def ceiling(y):
    return RIDGE - SLOPE * abs(y - D / 2)


def sheet(b, P, us, vs, N, m, holes=()):
    """Flat sheet over a grid with holes; P(u, v) gives the points."""
    us = sorted({*us, *[k for q in holes for k in q[:2]]})
    vs = sorted({*vs, *[k for q in holes for k in q[2:]]})
    for a, c in zip(us, us[1:]):
        for d, e in zip(vs, vs[1:]):
            if any(q[0] <= a + 1e-4 and q[1] >= c - 1e-4 and q[2] <= d + 1e-4 and q[3] >= e - 1e-4 for q in holes):
                continue
            b.quad([P(a, d), P(c, d), P(c, e), P(a, e)], N, m)


def slope(side):
    """Along and up one half of the roof: side -1 is the half over the street."""
    k = 1 / FALL
    n = V((0, side * SLOPE * k, k))
    y0 = 0 if side < 0 else D
    return (lambda x, s, off=0: V((x, y0 - side * s * k, EAVE + SLOPE * s * k)) + n * off), n


@piece("MarketHall")
def hall(c):
    b, g = M(1), M(2)
    # floor, with a stone step at the doors
    sheet(b, lambda x, y: V((x, y, .02)), [-HX + .2 + (2 * HX - .4) * i / 6 for i in range(7)], [.18, 4, 8, 12, D - .2], UP, "market_floor")
    b.rbox((0, .16, .01), (2 * HX, .36, .06), "@kerb", .015)
    front(b, g)
    gable(b, g, -1)
    gable(b, g, 1)
    back(b)
    roof(b, g)
    canopies(b, c)
    for s in (-1, 1):                                                         # block over the joint of the barge boards
        b.rbox((s * (HX + .58), D / 2, RIDGE + .14), (.09, .36, .42), WOOD, .02)
    b.make("MarketHall", c)
    g.make("MarketHall_Glass", c)
    k = M(6)                                                                  # collision of what is no box: one gable, x is its thickness
    prism(k, [(0, EAVE - .15), (D, EAVE - .15), (D, EAVE + .10), (D / 2, RIDGE + .10), (0, EAVE + .10)], .15)
    k.make("COL_MarketGable", c)


def prism(b, pts, half):
    """Closed block with the outline pts (y, z) and the thickness 2 x half along x."""
    n = len(pts)
    vs = [V((s * half, y, z)) for s in (-1, 1) for y, z in pts]
    b.add(vs, [list(range(n))[::-1], [n + i for i in range(n)]] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], "@stone")


def lattice(b, g, x0, x1, z0, z1, y, nx, nz, frame="@iron", w=.075, t=.11, edge=.12, N=(0, -1, 0)):
    """Window with a dark metal grid."""
    mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
    for x in (x0 + edge / 2, x1 - edge / 2):
        b.rbox((x, y, mz), (edge, t + .05, z1 - z0), frame, .014)
    for z in (z0 + edge / 2, z1 - edge / 2):
        b.rbox((mx, y, z), (x1 - x0 - 2 * edge, t + .05, edge), frame, .014)
    for i in range(1, nx):
        b.rbox((x0 + (x1 - x0) * i / nx, y, mz), (w, t, z1 - z0 - 2 * edge), frame, .012)
    for i in range(1, nz):
        b.rbox((mx, y, z0 + (z1 - z0) * i / nz), (x1 - x0 - 2 * edge, t - .02, w), frame, .012)
    for s in (-1, 1):
        g.quad([(x0 + edge, y + s * .004, z0 + edge), (x1 - edge, y + s * .004, z0 + edge), (x1 - edge, y + s * .004, z1 - edge), (x0 + edge, y + s * .004, z1 - edge)], (0, s, 0), "glass")


def front(b, g):
    """Six bays of glass between timber posts. The outer two have the doors."""
    px = lambda i: -HX + .19 + (2 * HX - .38) * i / 6                         # middle of a post
    for i in range(7):
        x = px(i)
        out = .012 if i in (0, 6) else 0                                      # the corner posts stand proud of the stone of the end walls
        b.rbox((x + math.copysign(out / 2, x), .17, EAVE / 2 - .1), (.38 + out, .40, EAVE - .2), WOOD, .03)
        b.rbox((x, .17, .225), (.46, .48, .45), "@teal", .03)
        for s in (-1, 1):
            for z in (.14, .32):
                bolt(b, (x + s * .12, -.072, z), (0, -1, 0), .028)
                bolt(b, (x + s * .12, .412, z), (0, 1, 0), .028)
        for s in (-1, 1):                                                     # braces up to the wall plate
            if -HX < x + s < HX:
                b.rbox((x + s * .52, .17, 5.28), (.15, .17, 1.15), WOOD, .02, 0, 0, s * math.radians(45))
    b.rbox((0, .17, EAVE - .24), (2 * HX + .024, .36, .44), WOOD, .03)                # wall plate
    for i in range(6):
        x0, x1 = px(i) + .19, px(i + 1) - .19                                 # from post to post, without a slit
        m = (x0 + x1) / 2
        if i in (0, 5):
            z0 = DOOR_H + .12
            lattice(b, g, x0, x1, z0, 5.64, .17, 4, 2)
            b.rbox((m, .17, DOOR_H + .14), (x1 - x0, .34, .16), "@teal", .02)
            m = math.copysign(9.905, m)                                       # the doorway, where the prefab has its collision
            for s in (-1, 1):                                                 # the sliding leaves stand open beside the doorway
                a, e = sorted((m + s * DOOR_W / 2, x1 if s > 0 else x0))
                lattice(b, g, a, e, .04, DOOR_H + .12, .17, 1, 1, "@teal", .06, .10, .10)
                b.rbox((m + s * (DOOR_W / 2 + .05), .12, 1.15), (.045, .10, .60), "@bolt", .012)
        else:
            b.rbox((m, .17, .23), (x1 - x0, .36, .46), "@stone", .025)
            b.rbox((m, .17, .49), (x1 - x0, .50, .07), "@cream", .02)
            lattice(b, g, x0, x1, .52, 5.64, .17, 4, 4)


def gable(b, g, side):
    """End wall: stone below, boards with three windows above, a glazed gable. The ends are the same."""
    X = side * HX
    n, xo, xi = V((side, 0, 0)), X, X - side * .30
    holes = [(3.0, 6.6, .95, 3.0), (9.4, 13.0, .95, 3.0), (2.2, 6.2, 4.15, 5.55), (6.5, 9.5, 4.15, 5.55), (9.8, 13.8, 4.15, 5.55)]
    for x, q, low, high in ((xo, n, "@stone", WOOD), (xi, -n, "@plaster", "@plaster")):
        P = lambda y, z, x=x: V((x, y, z))
        sheet(b, P, (0, D), (0, 3.35), q, low, holes[:2])
        sheet(b, P, (0, D), (3.35, EAVE - .3), q, high, holes[2:])
        if x == xi:                                                           # boards behind the shopping, up to the sill
            for i in range(4):
                b.slab((x - side * .015, D / 2, .12 + i * .215), (.03, D - .5, .20), WOOD, "LRT")
            b.rbox((x - side * .03, D / 2, .90), (.09, D - .5, .07), "@teal", .014)
        for y0, y1 in ((0, D / 2), (D / 2, D)):                                # the triangle
            z = [ceiling(y0) + .12, ceiling(y1) + .12]
            b.quad([P(y0, EAVE - .3), P(y1, EAVE - .3), P(y1, z[1]), P(y0, z[0])], q, high)
    rows = 9
    for i in range(1, rows):                                                  # shadow lines between the boards
        z = 3.35 + (EAVE + 1.2 - 3.35) * i / rows
        if z < EAVE - .3:
            for y0, y1 in ((0, 2.2), (13.8, D)) if 4.0 < z < 5.7 else ((0, D),):
                b.slab((xo + side * .006, (y0 + y1) / 2, z), (.012, y1 - y0, .03), "@card_dark:.7", "R" if side > 0 else "L")
    b.rbox((xo + side * .03, D / 2, 3.38), (.12, D + .1, .16), "@cream", .02)
    b.rbox((xo + side * .02, D / 2, .22), (.10, D + .06, .44), "@kerb", .02)
    for y in (.19, D - .19):
        b.rbox((xo + side * .03, y, 4.745), (.12, .42, 2.61), WOOD, .02)
    x = (xo + xi) / 2
    R = Matrix.Translation((x, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Z')
    f, gl = M(3), M(4)
    for q in holes:
        lattice(f, gl, q[0], q[1], q[2], q[3], 0, 3 if q[1] - q[0] > 3.2 else 2, 2, "@teal", .07, .14, .11)
        f.rbox(((q[0] + q[1]) / 2, -side * .02, q[2] - .02), (q[1] - q[0] + .12, .46, .08), "@cream", .02)
    b.merge(f, R)
    g.merge(gl, R)
    for a, e, z0, z1 in holes:                                                # the cut edges of the wall
        for p, q in (((a, z0, z1), (0, 1, 0)), ((e, z0, z1), (0, -1, 0))):
            b.quad([(xo, p[0], p[1]), (xi, p[0], p[1]), (xi, p[0], p[2]), (xo, p[0], p[2])], q, "@cream:.9")
        b.quad([(xo, a, z1), (xi, a, z1), (xi, e, z1), (xo, e, z1)], (0, 0, -1), "@cream:.9")
    # louvre under the ridge
    for i in range(5):
        w = 1.9 - i * .30
        b.rbox((xo + side * .05, D / 2, EAVE + 1.35 + i * .24), (.10, w, .15), "@teal", .02, 0, 0, side * .3)


def back(b):
    y = D
    P = lambda yy: (lambda x, z: V((x, yy, z)))
    sheet(b, P(y), (-HX, HX), (0, 3.35), (0, 1, 0), "@stone")
    sheet(b, P(y), (-HX, HX), (3.35, EAVE + .1), (0, 1, 0), WOOD)
    sheet(b, P(y - .25), (-HX, -6, 0, 6, HX), (0, EAVE + .1), (0, -1, 0), "@plaster")
    b.rbox((0, y + .03, 3.38), (2 * HX + .1, .12, .16), "@cream", .02)
    b.rbox((0, y + .02, .22), (2 * HX + .06, .10, .44), "@kerb", .02)
    b.rbox((0, y - .30, 3.55), (2 * HX - .6, .12, .22), "@teal", .02)
    for x in (-6.5, 5.0):                                                     # delivery doors, shut
        b.rbox((x, y + .05, 1.45), (2.6, .16, 2.9), "@teal", .03)
        for i in range(8):
            b.rbox((x, y + .12, .28 + i * .335), (2.3, .08, .29), "@seam_light", .02)
        b.rbox((x, y + .30, 3.08), (3.0, .60, .10), "@teal_dark", .02)
    for i in range(1, 6):
        x = -HX + BAY * i
        b.rbox((x, y - .36, EAVE / 2 - .1), (.30, .24, EAVE - .2), WOOD, .025)
        b.rbox((x, y - .36, .22), (.38, .30, .44), "@teal", .025)
    b.rbox((0, y - .18, EAVE - .20), (2 * HX - .6, .34, .44), WOOD, .03)
    for x in (-3.5, 3.5):                                                     # coolers outside
        b.rbox((x, y + .45, .60), (1.3, .7, 1.0), "@tin", .04)
        b.dome((x, y + .80, .62), (0, 1, 0), .34, .03, "@iron", 14)
        for s in (-1, 1):                                                     # feet, and the pipes into the wall
            b.rbox((x + s * .48, y + .45, .05), (.12, .62, .12), "@iron", .01)
            b.tube([(x + s * .06 - .4, y + .14, .92), (x + s * .06 - .4, y - .02, .92)], .028, "@iron", 6, (False, False))


def roof(b, g):
    L = D / 2 * FALL
    over, end = .75, .55                                                      # how far it hangs over, at the eaves and at the ends
    T = .30                                                                   # thickness
    for side in (-1, 1):
        P, n = slope(side)
        holes = [(-HX + BAY * i + .42, -HX + BAY * (i + 1) - .42, *SKY) for i in (1, 2, 3, 4)]
        # boards inside, sheet metal outside
        sheet(b, lambda x, s: P(x, s), [-HX - end, HX + end] + [-HX + BAY * i for i in range(7)], [-over, 0, L], -n, WOOD, holes)
        sheet(b, lambda x, s: P(x, s, T), [-HX - end, HX + end], [-over, L + T * SLOPE], n, "@seam", holes)
        k = round((2 * HX + 2 * end) / .60)
        for i in range(k + 1):                                                # standing seams
            x = -HX - end + (2 * HX + 2 * end) * i / k
            spans = [(-over, L)]
            if any(q[0] - .1 < x < q[1] + .1 for q in holes):
                spans = [(-over, SKY[0] - .12), (SKY[1] + .12, L)]
            for s0, s1 in spans:
                a, e, w = P(x, s0, T + .055), P(x, s1, T + .055), V((.022, 0, 0))
                b.quad([a - w, a + w, e + w, e - w], n, "@seam_light")
                for sg in (-1, 1):
                    b.quad([a + w * sg, e + w * sg, e + w * sg - n * .06, a + w * sg - n * .06], (sg, 0, 0), "@seam")
        # edges: fascia with a gutter, barge boards at the ends
        e = P(0, -over, T / 2)
        tilt = math.atan(SLOPE) * -side
        b.rbox(e, (2 * HX + 2 * end + .04, .07, T + .06), "@teal", .015, 0, tilt)
        b.tube([P(-HX - end, -over - .10, T * .55), P(HX + end, -over - .10, T * .55)], .075, "@teal_dark", 8)
        for sx in (-1, 1):
            m = P(sx * (HX + end + .02), (L - over) / 2, T / 2)
            b.rbox(m, (.08, L + over + .08, T + .10), WOOD, .02, 0, tilt)
        # purlins under the boards
        for s in (1.5, SKY[0] - .16, SKY[1] + .16):
            b.rbox(P(0, s, -.09), (2 * HX - .5, .15, .18), WOOD, .02, 0, tilt)
        for x0, x1, s0, s1 in holes:
            mx, ms = (x0 + x1) / 2, (s0 + s1) / 2
            for s, q in ((s0, 1), (s1, -1)):
                b.quad([P(x0, s), P(x1, s), P(x1, s, T), P(x0, s, T)], P(0, q) - P(0, 0), "@cream:.95")
                b.rbox(P(mx, s, T + .02), (x1 - x0 + .16, .14, .16), "@teal", .02, 0, tilt)
            for x, q in ((x0, 1), (x1, -1)):
                b.quad([P(x, s0), P(x, s1), P(x, s1, T), P(x, s0, T)], (q, 0, 0), "@cream:.95")
                b.rbox(P(x, ms, T + .02), (.14, s1 - s0 + .16, .16), "@teal", .02, 0, tilt)
            for i in range(1, 4):
                b.rbox(P(x0 + (x1 - x0) * i / 4, ms, T), (.07, s1 - s0, .11), "@teal", .012, 0, tilt)
            for i in range(1, 4):
                b.rbox(P(mx, s0 + (s1 - s0) * i / 4, T), (x1 - x0, .06, .09), "@teal", .012, 0, tilt)
            for q in (-1, 1):
                g.quad([P(x0, s0, T + q * .004), P(x1, s0, T + q * .004), P(x1, s1, T + q * .004), P(x0, s1, T + q * .004)], n * q, "glass")
    b.rbox((0, D / 2, RIDGE - .10), (2 * HX + 2 * end, .22, .30), WOOD, .02)
    b.tube([(-HX - end - .02, D / 2, RIDGE + T * FALL + .02), (HX + end + .02, D / 2, RIDGE + T * FALL + .02)], .13, "@teal", 8)
    for sx in (-1, 1):                                                        # the open ends of the roof between boards and metal
        x = sx * (HX + end)
        for side in (-1, 1):
            P, n = slope(side)
            b.quad([P(x, -over), P(x, L), P(x, L, T), P(x, -over, T)], (sx, 0, 0), "@teal")


def canopies(b, c):
    """A steel canopy over each door, with the name on the one and the apple on the other."""
    s = M(9)
    for x in (-DOOR_X, DOOR_X):
        b.rbox((x, -.80, 3.18), (3.9, 1.75, .14), "@teal", .03)
        b.rbox((x, -.80, 3.10), (3.6, 1.5, .06), WOOD, .01)
        for q in (-1, 1):
            b.tube([(x + q * 1.7, -1.5, 3.24), (x + q * 1.7, -.06, 4.35)], .028, "@iron", 6)
            bolt(b, (x + q * 1.7, -.03, 4.36), (0, -1, 0), .06)
        for i in (-1, 0, 1):                                                  # lights in the canopy
            s.quad([(x + i * 1.1 - .16, -.96, 3.066), (x + i * 1.1 + .16, -.96, 3.066), (x + i * 1.1 + .16, -.64, 3.066), (x + i * 1.1 - .16, -.64, 3.066)], (0, 0, -1), "market_panel_glow")
    b.rbox((DOOR_X, -1.50, 3.31), (3.5, .10, .12), "@teal_dark", .02)
    s.text("MARKET", .74, (DOOR_X, -1.46, 3.66), "market_sign_glow", .12, .02, .014, 3, 1.12)
    apple(s, (-DOOR_X, -1.48, 3.72), .42)
    b.rbox((-DOOR_X, -1.50, 3.29), (1.0, .12, .10), "@teal_dark", .02)
    s.make("MarketHall_Sign", c)


def apple(b, at, r, depth=.12, both=True, axis='y'):
    """The sign of the shop: a fat apple with its leaf, readable from both sides."""
    o = M(5)
    half = [(0, .70), (.16, .83), (.42, .92), (.70, .86), (.91, .62), (.98, .28), (.94, -.10), (.80, -.50), (.58, -.82), (.34, -.98), (.14, -.98), (0, -.91)]
    pts = [(x * r, z * r) for x, z in half] + [(-x * r, z * r) for x, z in half[-2:0:-1]]
    pts = pts[::-1]
    leaf = [(.02, .96), (.14, 1.24), (.42, 1.42), (.78, 1.42), (.66, 1.14), (.36, .96)]
    leaf = [(x * r, z * r) for x, z in leaf][::-1]
    stem = [(-.05, .70), (.05, .70), (.04, 1.02), (-.12, 1.22), (-.18, 1.14), (-.07, .98)]
    stem = [(x * r, z * r) for x, z in stem]
    o.relief(pts, 0, -depth / 2, "@apple", .02)
    o.relief(leaf, 0, -depth * .4, "@lettuce", .012)
    o.relief(stem, 0, -depth * .3, "@stalk", .008)
    turn = Matrix.Rotation(0 if axis == 'y' else math.pi / 2, 4, 'Z')
    b.merge(o, Matrix.Translation(V(at)) @ turn)
    if both:
        b.merge(o, Matrix.Translation(V(at)) @ turn @ Matrix.Rotation(math.pi, 4, 'Z'))


# ---------------------------------------------------------------- truss
@piece("MarketTruss")
def truss(c):
    """Spans the hall. Pivot on the floor in the middle of the span, the span along y."""
    b = M(20)
    H, z0, z1 = D / 2, *TIE
    zm = (z0 + z1) / 2
    b.rbox((0, 0, zm), (.26, D - .5, z1 - z0), WOOD, .03)
    zc = lambda y: RIDGE - SLOPE * abs(y)
    tilt = math.atan(SLOPE)
    for s in (-1, 1):
        L = H * FALL - .2
        m = V((0, s * (H / 2 - .05), zc(H / 2) - .17 * FALL))
        b.rbox(m, (.24, L, .32), WOOD, .03, 0, -s * tilt)
        for y0, y1 in ((.25, 3.6), (4.4, 5.5)):                                # struts from the tie beam to the rafter
            a, e = V((0, s * y0, z1 - .06)), V((0, s * y1, zc(y1) - .42))
            d = e - a
            b.rbox((a + e) / 2, (.18, d.length, .20), WOOD, .022, 0, math.atan2(d.z, d.y * s) * s)
        for y in (4.05,):
            plate(b, (0, s * y, zm), .62, .26, .15, ((-.2, 0), (.2, 0)))
        plate(b, (0, s * (H - .55), zm), .44, .30, .15, ((-.12, 0), (.12, 0)))
    b.rbox((0, 0, (z1 + RIDGE - .3) / 2), (.24, .30, RIDGE - .3 - z1 + .1), WOOD, .03)
    plate(b, (0, 0, zm + .02), .74, .40, .15, ((-.24, 0), (.24, 0), (0, .10), (0, -.10)))
    plate(b, (0, 0, RIDGE - .62), .46, .44, .14, ((-.12, .10), (.12, .10), (0, -.12)))
    b.make("MarketTruss", c)


def plate(b, at, w, h, off, bolts):
    """Steel plates on both sides of a joint."""
    x, y, z = at
    for s in (-1, 1):
        b.rbox((x + s * off, y, z), (.035, w, h), "@iron", .010)
        for u, v in bolts:
            bolt(b, (x + s * (off + .017), y + u, z + v), (s, 0, 0), .036, "@wire_dark")


# ---------------------------------------------------------------- mezzanine
RIM = [(-5.3, -12.8), (-1.8, -12.8), (0, -11.0), (0, -2.1), (0, -.5)]           # edge from the west wall round to the head of the stairs


def rail_line(b, a, e, z, posts=1.35, m="@teal", ends=(True, True)):
    """Railing: posts, five bars and a wooden handrail 1.02 above the floor."""
    a, e = V((*a, z)), V((*e, z))
    L = (e - a).length
    n = max(1, round(L / posts))
    rz = math.atan2(e.y - a.y, e.x - a.x)
    for i in range(n + 1):
        if (i == 0 and not ends[0]) or (i == n and not ends[1]):
            continue
        p = a.lerp(e, i / n)
        b.rbox((p.x, p.y, z + .48), (.07, .07, .98), m, .012, rz)
    for i in range(5):
        h = UP * (.14 + i * .165)
        b.tube([a + h, e + h], .018, m, 6, (False, False))
    mid = (a + e) / 2
    b.rbox((mid.x, mid.y, z + .99), (L + .10, .12, .075), WOOD, .022, rz)


@piece("MarketMezzanine")
def mezzanine(c):
    """Upper floor over the west end. Pivot below the head of the stairs: x 0 is its east edge, y 0 the back wall."""
    b = M(30)
    W = -5.3
    out = [(W, -12.8), (-1.8, -12.8), (0, -11.0), (0, 0), (W, 0)]
    b.quad([(x, y, MEZZ) for x, y in out], UP, WOOD, (V((0, 1 / 2.4, 0)), 0, V((1 / 2.4, 0, 0)), 0))
    b.quad([(x, y, MEZZ - .30) for x, y in out], -UP, "@plaster_light")
    for (x0, y0), (x1, y1) in zip(out[:4], out[1:4]):                          # the fascia, as thick as in the picture
        d = V((x1 - x0, y1 - y0, 0))
        rz = math.atan2(d.y, d.x)
        n = V((d.y, -d.x, 0)).normalized()
        m = V(((x0 + x1) / 2, (y0 + y1) / 2, MEZZ - .21)) + n * .02
        b.rbox(m, (d.length + .06, .12, .48), WOOD, .025, rz)
        b.rbox(m + n * .02 + UP * .235, (d.length + .10, .16, .05), "@teal", .012, rz)
    for a, e in ((RIM[0], RIM[1]), (RIM[1], RIM[2]), (RIM[2], RIM[3])):
        a, e = V(a), V(e)
        inn = V((e.y - a.y, a.x - e.x)).normalized() * -.10
        rail_line(b, a + inn, e + inn, MEZZ, ends=(True, a.x == 0))
    rail_line(b, (-.10, -.42), (-.10, -.06), MEZZ, 1)
    for x, y in ((-.34, -10.4), (-.34, -6.3), (-.34, -2.45), (-2.2, -12.45), (-5.2, -12.45)):
        b.rbox((x, y, (MEZZ - .3) / 2), (.26, .26, MEZZ - .3), "@teal", .025)
        b.rbox((x, y, .06), (.40, .40, .12), "@teal_dark", .02)
        b.rbox((x, y, MEZZ - .40), (.40, .40, .16), "@teal", .02)
    for y in (-10.4, -6.3, -2.45):                                             # beams below the floor
        b.rbox((W / 2, y, MEZZ - .40), (-W - .3, .20, .22), "@teal", .02)
    b.make("MarketMezzanine", c)
    k = M(32)                                                                 # collision of the corner that is cut off
    o = [(-1.8, -12.8), (0, -11.0), (-1.8, -11.0)]
    k.add([V((x, y, z)) for z in (MEZZ - .45, MEZZ) for x, y in o], [[2, 1, 0], [3, 4, 5], [0, 1, 4, 3], [1, 2, 5, 4], [2, 0, 3, 5]], "@stone")
    k.make("COL_MarketMezzanine_Corner", c)
    s = M(31)
    for x in (-1.6, -3.9):
        for y in (-11.4, -8.4, -4.4):
            s.lathe([(0, MEZZ - .345, "market_panel_glow"), (.20, MEZZ - .345, "market_panel_glow"), (.20, MEZZ - .30, "@bolt"), (.25, MEZZ - .30, "@bolt")][::-1], 16, Matrix.Translation((x, y, 0)), 30)
            s.lathe([(.20, MEZZ - .30, "@bolt"), (.20, MEZZ - .35, "@bolt"), (.25, MEZZ - .35, "@bolt"), (.25, MEZZ - .30, "@bolt")], 16, Matrix.Translation((x, y, 0)), 30)
    s.make("MarketMezzanine_Lights", c)


STEPS, GOING, STAIR_W = 16, .29, 1.60


@piece("MarketStairs")
def stairs(c):
    """The stock stairs. Pivot on the floor below the middle of the top step: they come down towards -Y."""
    b = M(40)
    n, r = STEPS, MEZZ / STEPS
    run = GOING * n
    tilt = math.atan2(MEZZ, run)
    for i in range(1, n + 1):
        z, y = r * i, -GOING * (n - i)
        b.rbox((0, y - GOING / 2 + .01, z - .035), (STAIR_W - .10, GOING + .05, .07), WOOD, .016)
        b.slab((0, y - GOING + .06, z - r / 2 - .03), (STAIR_W - .14, .02, r - .05), "@teal_dark", "FK")
    for s in (-1, 1):
        x = s * (STAIR_W / 2 - .01)
        P = lambda t, h: V((x, -run + run * t, MEZZ * t + h))
        L = math.hypot(run, MEZZ)
        b.rbox(P(.5, -.03), (.09, L + .12, .34), "@teal", .02, 0, tilt)
        for i in range(5):
            p = P(i / 4 * .97 + .012, .10)
            b.rbox(p + UP * .46, (.065, .065, .96), "@teal", .012)
        for h in (.36, .54, .72):
            b.tube([P(.0, h), P(.985, h)], .017, "@teal", 6, (False, False))
        b.rbox(P(.49, 1.04), (.11, L * .985, .075), WOOD, .022, 0, tilt)
    b.make("MarketStairs", c)
