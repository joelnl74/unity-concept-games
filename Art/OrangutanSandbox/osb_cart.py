"""The golf cart. It is driven, boarded and caught, so these stay as they are: part names and pivots, wheel places and radius,
seat height, steering wheel, roof top and underside, and the outline of the body (GolfCart.prefab has the boxes for it).

Faces -Y like every vehicle; +X is the driver's side.
"""
import math

import bpy
from mathutils import Matrix
from osb_core import UP, V, collection, empty, export
from osb_street import S, bevelled

RX = lambda a: Matrix.Rotation(a, 3, 'X')
WHEEL_R, FRONT, REAR, TRACK = .235, -.80, .78, .47
PAINT, DARK, CREAM = "cart_paint", "cart_dark", "cart_cream"


def arch(y, r, n=12, z=WHEEL_R, bottom=.265):
    """Points of a wheel opening from the back lower corner over the top to the front one."""
    a0 = math.asin((bottom - z) / r)
    return [(y + r * math.cos(t), z + r * math.sin(t)) for t in [a0 + (math.pi - 2 * a0) * i / n for i in range(n + 1)]]


def shell(b):
    # side view: nose, bonnet, foot well, seat box, rear deck and tail, with the wheel openings cut out below
    side = [(-1.150, .33), (-1.190, .47), (-1.185, .62), (-1.150, .735), (-1.060, .805), (-.760, .885), (-.600, .895), (-.520, .55), (-.500, .345), (.100, .345), (.115, .625), (.420, .630), (.470, .665),
            (1.090, .665), (1.165, .635), (1.190, .56), (1.180, .42), (1.150, .33)]
    side += arch(REAR, .285) + arch(FRONT, .285)
    me = bevelled(side, -.505, .505, .036)
    s = lambda a, c, t: max(0, min(1, (t - a) / (c - a)))
    for v in me.vertices:                                                    # round in plan at both ends, a little narrower towards the top
        y, z = v.co.y, v.co.z
        v.co.x *= 1 - (.17 if y < 0 else .09) * s(1.0, 1.20, abs(y)) ** 1.5 - .045 * s(.45, .90, z)
    b.solid(me, PAINT)
    bpy.data.meshes.remove(me)


def fender(b, y, s):
    """Rubber lip round a wheel opening."""
    a0, n = math.radians(9), 13
    sec = [(.283, .40), (.283, .530), (.292, .548), (.306, .554), (.326, .550), (.337, .536), (.340, .40)]
    nor = [(-1, 0), (-.9, .5), (-.6, .8), (0, 1), (.6, .8), (.9, .5), (1, 0)]
    rings, ns = [], []
    for i in range(n + 1):
        t = a0 + (math.pi - 2 * a0) * i / n
        rings.append([(s * x, y + r * math.cos(t), WHEEL_R + r * math.sin(t)) for r, x in sec])
        ns.append([V((s * q, p * math.cos(t), p * math.sin(t))) for p, q in nor])
    b.loft(rings, DARK, ns, False)
    for ring, t in ((rings[0], a0), (rings[-1], math.pi - a0)):
        b.quad(ring, (0, math.sin(t) if t < 1 else -math.sin(t), -1), DARK)


def club(b, p, lean, turn, L):
    p, q = V(p), V(p) + V(lean).normalized() * L
    b.tube([p, q], [.0095, .0085], "hub", 6, (False, True))
    R = Matrix.Rotation(turn, 3, 'Z') @ Matrix.Rotation(-.32, 3, 'Y')
    b.soft(q + R @ V((.034, 0, .008)), (.130, .038, .064), .017, "hub", R, 2)


def golf_cart(c):
    root = empty("GolfCart", (0, 0, 0), c)
    b = S(1)
    shell(b)
    b.make("Shell", c, root)

    b = S(2)
    # under the shell: dark wheel houses and floor pan, so nobody looks through the wheel openings
    b.rbox((0, FRONT, .40), (.56, .56, .30), DARK, .03)
    b.rbox((0, REAR, .40), (.62, .56, .30), DARK, .03)
    b.rbox((0, 0, .245), (.62, 2.0, .10), DARK, .03)
    for s in (-1, 1):
        for y in (FRONT, REAR):
            b.tube([(0, y, WHEEL_R), (s * .42, y, WHEEL_R)], .028, DARK, 6)
            fender(b, y, s)
        b.soft((s * .492, -.01, .305), (.085, 1.00, .085), .026, DARK)
    # bumpers
    b.soft((0, -1.195, .395), (1.03, .105, .145), .045, DARK, None, 3)
    b.soft((0, 1.195, .395), (1.06, .105, .150), .045, DARK, None, 3)
    b.soft((0, -1.250, .395), (.24, .02, .07), .008, "steel")
    # headlights, tail lights and the badge on the nose
    for s in (-1, 1):
        b.soft((s * .292, -1.172, .605), (.250, .060, .150), .026, DARK)
        b.soft((s * .292, -1.196, .605), (.210, .040, .112), .018, "lamp_white")
        b.soft((s * .352, 1.182, .545), (.186, .040, .126), .020, DARK)
        b.soft((s * .352, 1.196, .545), (.160, .040, .100), .018, "lamp_red")
    y0, y1 = -1.182, -1.200
    for s in (-1, 1):
        b.stroke([(s * .052, .660), (0, .605), (-s * .046, .556)], .013, y0, y1, "white")
        b.stroke([(-s * .046, .556), (-s * .062, .553), (-s * .072, .566)], .020, y0, y1, "white")
    b.stroke([(-.006, .648), (.006, .648)], .020, y0, y1, "white")
    # foot well: mat, pedals, dashboard with a tray
    b.rbox((0, -.20, .352), (.86, .54, .02), DARK, .006)
    tilt = RX(-.20)
    b.soft((0, -.560, .745), (.84, .070, .235), .030, DARK, tilt)
    b.soft((-.21, -.530, .755), (.30, .03, .10), .014, "tyre", tilt)
    for x in (.18, .30):
        b.soft((x, -.475, .43), (.075, .03, .10), .012, "steel", RX(-.5))
    # seats: bench, one thick back for both sides, second bench looking back
    b.soft((0, .300, .690), (.955, .475, .120), .046, CREAM, None, 3)
    b.soft((0, .565, .945), (.950, .135, .385), .055, CREAM, RX(-.13), 3)
    b.soft((.155, .855, .705), (.560, .440, .095), .038, CREAM, None, 3)
    b.rbox((.155, .855, .665), (.60, .48, .03), DARK, .010)
    for s in (-1, 1):                                                        # arm rests that carry the rear roof posts
        b.soft((s * .487, .47, .715), (.055, .42, .10), .024, DARK)
        b.tube([(s * .487, .30, .74), (s * .487, .31, .835), (s * .487, .36, .868), (s * .487, .58, .868)], .020, DARK, 7)
        b.tube([(s * .485, .625, .655), (s * .482, .610, .95), (s * .462, .565, 1.35), (s * .450, .535, 1.585)], .027, DARK, 9, (True, False))
        b.tube([(s * .462, -.690, .865), (s * .460, -.665, 1.00), (s * .450, -.590, 1.35), (s * .442, -.545, 1.585)], .027, DARK, 9, (True, False))
        b.soft((s * .462, -.690, .875), (.080, .095, .045), .018, DARK)
    b.tube([(-.485, .620, 1.16), (.485, .620, 1.16)], .016, DARK, 7, (False, False))
    # roof: moulded plate with round corners. Its top is where the orangutan stands
    rr, X, Y, rings, nor = .15, .555, .805, [], []
    for inset, z, tip in ((.060, 1.567, -1), (.012, 1.570, -.75), (0, 1.590, -.1), (0, 1.612, .25), (.022, 1.638, .75), (.075, 1.650, 1), (.20, 1.655, 1)):
        R, N = [], []
        for q, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
            for j in range(5):
                t = math.pi / 2 * (q + j / 4)
                r = max(rr - inset, .03)
                d = V((math.cos(t), math.sin(t), 0))
                R.append((sx * (X - inset - r) + d.x * r, .02 + sy * (Y - inset - r) + d.y * r, z))
                N.append(d * math.sqrt(max(0, 1 - tip * tip)) + UP * tip)
        rings.append(R)
        nor.append(N)
    b.loft(rings, CREAM, nor)
    b.quad(rings[0], -UP, CREAM)
    b.quad(rings[-1], UP, CREAM)
    # golf bag and clubs
    axis = Matrix.Translation((-.27, .900, .660)) @ Matrix.Rotation(-.06, 4, 'X')
    b.lathe([(0, 0, DARK), (.130, 0, DARK), (.142, .015, DARK), (.142, .05, DARK), (.134, .06, DARK), (.138, .355, DARK), (.152, .365, DARK), (.158, .380, DARK), (.158, .445, DARK), (.150, .460, DARK), (.128, .460, DARK), (.122, .40, "tyre"), (0, .39, "tyre")], 18, axis)
    b.soft(axis @ V((0, .140, .185)), (.15, .05, .19), .020, DARK, RX(-.06))
    for x, y, lx, ly, turn, L in ((-.06, .02, -.16, .03, 2.8, .30), (.045, .05, .05, .10, .3, .34), (-.005, -.05, .02, -.05, .6, .43), (.07, -.02, .20, -.02, -.3, .27), (-.05, -.055, -.10, -.08, 3.6, .37)):
        club(b, axis @ V((x, y, .41)), (lx, ly, 1), turn, L)
    b.make("Body", c, root)

    # steering wheel: ring, hub and three spokes; the column stays with it
    w = S(4)
    o, ax = V((.24, -.42, .98)), V((0, .75, .66)).normalized()
    w.ring(o, (0, .75, .66), .135, .019, DARK, 24, 8)
    w.tube([o + ax * .012, V((.24, -.57, .83))], [.022, .026], DARK, 8, (False, True))
    xf = Matrix.Translation(o - ax * .012) @ ax.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    w.lathe([(.046, 0, DARK), (.046, .022, DARK), (.034, .034, DARK), (0, .036, DARK)], 12, xf, 60)
    a, d = V((1, 0, 0)), V((0, -.66, .75)).normalized()
    for t in (math.pi / 2 + math.pi, .35, math.pi - .35):
        q = a * math.cos(t) + d * math.sin(t)
        w.tube([o + q * .03, o + q * .132], [.017, .013], DARK, 6, (False, False), .6)
    w.make("SteeringWheel", c, root, o)

    # wheels: fat tyre with two grooves, pale rim, five holes round the cap
    for tag, sx, y in (("FL", 1, FRONT), ("FR", -1, FRONT), ("RL", 1, REAR), ("RR", -1, REAR)):
        w = S(5)
        o = V((sx * TRACK, y, WHEEL_R))
        xf = Matrix.Translation(o) @ Matrix.Rotation(sx * math.pi / 2, 4, 'Y')          # z of the outline points outwards
        T, H, R = "tyre", "hull_white", WHEEL_R
        w.lathe([(0, -.060, DARK), (.10, -.060, DARK), (.10, -.075, T), (.165, -.090, T), (.205, -.086, T), (.226, -.068, T), (R, -.040, T), (R, -.030, T), (.226, -.026, T), (.226, -.020, T), (R, -.016, T), (R, .016, T), (.226, .020, T), (.226, .026, T),
                 (R, .030, T), (R, .040, T), (.226, .068, T), (.205, .086, T), (.165, .090, T), (.142, .082, DARK), (.128, .058, DARK), (.128, .056, H), (.118, .066, H), (.108, .062, H), (.095, .040, H), (.060, .046, H), (.052, .066, H), (.040, .074, H), (0, .076, H)], 26, xf, 60)
        for i in range(5):
            t = i * 2 * math.pi / 5 + .3
            p = xf @ V((.080 * math.cos(t), .080 * math.sin(t), .045))
            w.ball(p, .013, DARK, 6, 4)
        w.make("Wheel" + tag, c, root, o)


def build():
    c = collection("GolfCart")
    golf_cart(c)
    export(c, "GolfCart.fbx", True)
    n = 0
    for o in c.objects:
        if o.type == 'MESH':
            lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 3) for i in range(3)] for f in (min, max)]
            k = sum(len(p.vertices) - 2 for p in o.data.polygons)
            n += k
            print("[build] %-14s %5d tris  %s to %s  at %s" % (o.name, k, lo, hi, [round(q, 3) for q in o.location]))
    print("[build] cart total %d tris" % n)
