"""Loose things that can be carried, thrown and knocked over: Props.fbx. Every prop is an empty with one mesh NAME_mesh, standing on the
ground at the origin. The prefabs in Prefabs/Props take their collision from these meshes, or have boxes for them (Umbrella), so
size and pivot stay as they are.
"""
import math

from mathutils import Matrix
from osb_core import UP, V, collection, empty, export
from osb_cafe import chair as cafe_chair, cup
from osb_street import S


def props(c):
    def one(name, fn, x):
        r = empty(name, (0, 0, 0), c)
        b = S(len(name))
        fn(b)
        b.make(name + "_mesh", c, r)

    def cone(b):
        b.box((0, 0, .02), (.36, .36, .04), "cone_orange", 0, .015)
        b.cyl((0, 0, .03), (0, 0, .24), .135, .088, "cone_orange", 14)
        b.cyl((0, 0, .24), (0, 0, .36), .090, .062, "white", 14)
        b.cyl((0, 0, .36), (0, 0, .52), .062, .025, "cone_orange", 14)

    def crate(b):
        for z in (.06, .19, .32):
            for s in (-1, 1):
                b.box((0, s * .22, z), (.50, .03, .10), "crate", 0, .01)
                b.box((s * .24, 0, z), (.03, .44, .10), "crate", 0, .01)
        b.box((0, 0, .02), (.46, .42, .03), "timber", 0, .01)
        for sx in (-1, 1):
            for sy in (-1, 1):
                b.box((sx * .215, sy * .195, .19), (.04, .04, .38), "timber", 0, .01)
        for i in range(9):
            b.ball((-.14 + .14 * (i % 3), -.12 + .12 * (i // 3), .30 + .015 * (i % 2)), .072, "apple", 10, 7)

    def box(b):
        b.box((0, 0, .18), (.46, .36, .36), "cardboard", 0, .02)
        b.box((0, 0, .362), (.07, .365, .01), "white", 0, .003)
        b.box((0, -.182, .18), (.16, .006, .12), "awning_red", 0, .002)

    def bucket(b):
        b.cyl((0, 0, 0), (0, 0, .28), .11, .15, "plastic_blue", 16)
        b.cyl((0, 0, .26), (0, 0, .29), .162, .162, "plastic_blue", 16)
        b.cyl((0, 0, .288), (0, 0, .294), .135, .135, "cart_dark", 16)

    def chair(b):
        n = len(b.v)
        cafe_chair(b, 0, 0, math.pi / 2)
        for i in range(n, len(b.v)):
            b.v[i] = b.v[i] * .93

    def table(b):
        m, t = "black_metal", "cedar"
        b.lathe([(0, 0, m), (.225, 0, m), (.235, .012, m), (.225, .03, m), (.06, .055, m), (.034, .09, m), (.034, .66, m), (.10, .695, m), (.10, .71, m), (0, .71, m)], 14)
        uv, f0 = b.place_uv(t, (1, 0, 0), (0, 1, 0), (0, 0, .7), .84, .84), len(b.f)
        b.lathe([(0, .695, t), (.385, .695, t), (.405, .708, t), (.405, .732, t), (.392, .745, t), (0, .745, t)], 20, None, 95)
        for f in range(f0, len(b.f)):
            b.uv[f] = uv
        cup(b, (.12, .05, .745), .95)

    def umbrella(b):
        m, y = "black_metal", "awning_yellow"
        b.lathe([(0, 0, m), (.235, 0, m), (.24, .012, m), (.225, .05, m), (.06, .07, m), (.045, .16, m), (0, .16, m)], 14)
        b.tube([(0, 0, .1), (0, 0, 2.40)], .026, m, 8, (False, False))
        n, k, R, top, rim = 8, 4, 1.25, 2.45, 2.02
        P = lambda i, j, a: V((R * j / 3 * (1 - .035 * (j / 3) * math.sin(math.pi * a / k)) * math.cos(2 * math.pi * (i + a / k) / n), R * j / 3 * (1 - .035 * (j / 3) * math.sin(math.pi * a / k)) * math.sin(2 * math.pi * (i + a / k) / n),
                               top - (top - rim) * (j / 3) ** 1.12 - .030 * math.sin(math.pi * a / k) * math.sin(math.pi * min(1, j / 3 * .9))))
        for i in range(n):                                                   # every panel sags between two ribs, so the ribs show as soft edges
            for sd, low in ((1, 0), (-1, .02)):
                for j in range(3):
                    for a in range(k):
                        q = [P(i, j, a), P(i, j + 1, a), P(i, j + 1, a + 1), P(i, j, a + 1)]
                        h = 2 * math.pi * (i + (a + .5) / k) / n
                        ns = [((q[1] - q[0]).cross(V((-math.sin(h), math.cos(h), 0)))).normalized() + V((-math.sin(h), math.cos(h), 0)) * .10 * (k / 2 - e) / k * -2 for e in (a, a, a + 1, a + 1)]
                        ns = [(v if v.z > 0 else -v) * sd for v in ns]
                        q = [v - UP * low for v in q]
                        b.quad(q[1:] if j == 0 else q, ns[1:] if j == 0 else ns, y)
            for a in range(k):                                               # hem
                p0, p1 = P(i, 3, a), P(i, 3, a + 1)
                d = V((p0.x + p1.x, p0.y + p1.y, 0)).normalized()
                b.quad([p0, p1, p1 - UP * .085, p0 - UP * .085], d, y)
                b.quad([v - d * .015 for v in (p0, p1, p1 - UP * .085, p0 - UP * .085)], -d, y)
            h = 2 * math.pi * i / n
            b.tube([(.03 * math.cos(h), .03 * math.sin(h), top - .05), P(i, 3, 0) * .985 - UP * .035], .010, m, 4, (False, False))
        b.lathe([(.075, top - .02, m), (.070, top + .01, m), (.028, top + .03, m), (.030, top + .055, m), (0, top + .085, m)], 10)

    def banana(b):
        pts = [V((0, -.13 + .26 * i / 7, .05 + .055 * ((i / 3.5 - 1) ** 2))) for i in range(8)]
        for i, (p, q) in enumerate(zip(pts, pts[1:])):
            rr = [.014, .026, .031, .033, .032, .028, .020, .010]
            b.cyl(p, q, rr[i], rr[i + 1], "banana", 7)
        b.cyl(pts[-1], pts[-1] + V((0, .03, .025)), .010, .009, "timber", 6)

    def apple(b):
        b.ball((0, 0, .075), (.08, .08, .074), "apple", 12, 9)
        b.cyl((0, 0, .14), (.01, 0, .185), .007, None, "timber", 5)
        b.tuft((.005, 0, .165), (1, .2, .3), (0, 0, 1), .06, .035, .01, "leaf_b")

    def bin_(b):
        m = "black_metal"
        b.rbox((0, 0, .04), (.46, .46, .08), m, .015)
        for i in range(4):
            R = Matrix.Rotation(i * math.pi / 2, 3, 'Z')
            for j in range(3):
                b.rbox(R @ V((-.135 + .135 * j, -.215, .455)), (.131, .04, .77), "cedar", .012, i * math.pi / 2)
            b.rbox(R @ V((-.215, -.215, .46)), (.065, .065, .80), "cedar", .014)
        b.rbox((0, 0, .47), (.40, .40, .72), "sign_dark", .01)
        for i in range(4):                                                   # lid with a square opening, the green liner folded over its edge
            R = Matrix.Rotation(i * math.pi / 2, 3, 'Z')
            b.rbox(R @ V((0, -.20, .885)), (.52, .12, .05), m, .016, i * math.pi / 2)
            b.soft(R @ V((0, -.135, .912)), (.33, .055, .055), .026, "leaf_a", Matrix.Rotation(i * math.pi / 2, 3, 'Z'))
        b.quad([(-.14, -.14, .84), (.14, -.14, .84), (.14, .14, .84), (-.14, .14, .84)], UP, "leaf_dark")
        b.rbox((0, -.240, .60), (.17, .014, .12), "steel", .005)

    def blower(b):
        # points forward (-Y); pivots at the handle
        b.ball((0, .10, 0), (.10, .15, .12), "plastic_yellow", 14, 10)
        b.cyl((-.105, .10, 0), (.105, .10, 0), .085, None, "cart_dark", 16)
        for i in range(6):
            t = i * math.pi / 3
            b.box((.108, .10 + .045 * math.cos(t), .045 * math.sin(t)), (.01, .05, .012), "steel", 0, .002, t)
        b.cyl((0, 0, -.01), (0, -.28, -.02), .052, .050, "cart_dark", 14)
        b.cyl((0, -.26, -.02), (0, -.62, -.05), .058, .046, "cart_dark", 14)
        b.cyl((0, -.27, -.02), (0, -.30, -.022), .062, None, "plastic_yellow", 14)
        b.pipe([V((0, .20, .09)), V((0, .16, .17)), V((0, .02, .17)), V((0, -.04, .06))], .02, "cart_dark")

    def sign(b):
        for s in (-1, 1):
            t = s * .17
            P = lambda x, y, z: V((0, s * .13, .42)) + Matrix.Rotation(t, 3, 'X') @ V((x, y, z))
            b.rbox(P(0, 0, .02), (.46, .022, .72), "cart_dark", .004, 0, t)
            for x in (-.24, .24):
                b.rbox(P(x, 0, 0), (.055, .045, .85), "cedar", .012, 0, t)
            for z in (.395, -.33):
                b.rbox(P(0, 0, z), (.43, .040, .055), "cedar", .012, 0, t)
            f = -s
            def chalk(pts, w, col):                                          # flat strokes a hair above the board
                for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
                    d = V((x1 - x0, z1 - z0)).normalized() * w / 2
                    q = [(x0 - d.x + d.y, z0 - d.y - d.x), (x1 + d.x + d.y, z1 + d.y - d.x), (x1 + d.x - d.y, z1 + d.y + d.x), (x0 - d.x - d.y, z0 - d.y + d.x)]
                    b.quad([P(x * s, s * .0125, z) for x, z in q], Matrix.Rotation(t, 3, 'X') @ V((0, s, 0)), col)
            chalk([(-.13, .28), (.13, .28)], .045, "awning_yellow")
            chalk([(-.10, .10), (-.075, -.02), (.055, -.02), (.08, .10), (-.10, .10)], .026, "white")
            chalk([(.085, .08), (.13, .06), (.12, .015), (.07, .005)], .022, "white")
            for x in (-.05, .03):
                chalk([(x, .135), (x + .018, .165), (x, .195)], .016, "white")
            for z, w in ((-.12, .15), (-.185, .10), (-.25, .13)):
                chalk([(-w, z), (w, z)], .022, "white")

    for i, (n, f) in enumerate([("Cone", cone), ("Crate", crate), ("Box", box), ("Bucket", bucket), ("Chair", chair), ("Table", table),
                                ("Umbrella", umbrella), ("Banana", banana), ("Apple", apple), ("Bin", bin_), ("LeafBlower", blower), ("Sign", sign)]):
        one(n, f, i)


def build():
    c = collection("Props")
    props(c)
    export(c, "Props.fbx", True)
    for o in c.objects:
        if o.type == 'MESH':
            lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 2) for i in range(3)] for f in (min, max)]
            print("[build] %-16s %5d tris  %s to %s" % (o.name, sum(len(q.vertices) - 2 for q in o.data.polygons), lo, hi))
