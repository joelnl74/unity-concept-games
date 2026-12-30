"""Orangutan, golf cart, townspeople and props. Parts pivot at their joints, so Unity can pose them in code."""
import math
from osb_core import *

FUR = ["fur_a", "fur_a", "fur_b", "fur_c"]


def fur(b, profile, rows, L, W, lift, skip=None, axis=(0, 0), per=.78, jitter=.10, start=0):
    """Rows of large overlapping leaves around a lathe profile [(z, rx, ry, cy)], like roof tiles: each row starts half a
    leaf further round and covers the base of the row below. Few and big, so the outline shows separate points."""
    zs = [p[0] for p in profile]

    def at(z):
        for a, c in zip(profile, profile[1:]):
            if min(a[0], c[0]) <= z <= max(a[0], c[0]):
                t = (z - a[0]) / (c[0] - a[0])
                return [a[i] + (c[i] - a[i]) * t for i in range(1, 4)]
        return (profile[-1] if z > max(zs) else profile[0])[1:]
    lo, hi = min(zs), max(zs)
    for r in range(rows):
        z = lo + (hi - lo) * (r + 1) / rows
        rx, ry, cy = at(z)
        wx, wy, _ = at(max(z - L * .5, lo))                      # count for the widest place the row covers
        n = max(5, round(math.pi * (max(rx, wx) + max(ry, wy)) / (W * per)))
        for i in range(n):
            t = 2 * math.pi * (i + .5 * (r % 2) + start) / n + b.r.uniform(-.04, .04)
            if skip and skip(t, z):
                continue
            k = 1 + b.r.uniform(-jitter, jitter)
            nrm = V((math.cos(t) / rx, math.sin(t) / ry, 0)).normalized()
            p = V((axis[0] + rx * math.cos(t), axis[1] + cy + ry * math.sin(t), z)) - nrm * .006
            tx, ty, tc = at(max(z - L * k, lo))                  # the tip follows the surface below, then stands off it
            q = V((axis[0] + tx * math.cos(t), axis[1] + tc + ty * math.sin(t), z - L * k)) + nrm * lift * .35
            b.leaf(p, q, nrm, W * k, lift, "fur_base", b.r.choice(FUR))


def shoulder(b, c, r, side=0):
    """Two rings of leaves over a shoulder ball, from its top down. On the torso (side = -1 or 1) the ring stays open towards the neck."""
    c = V(c)
    for el, n, L in ((-.05, 7, .150), (.75, 6, .150)):
        for i in range(n):
            t = 2 * math.pi * (i + (.5 if el > 0 else 0)) / n
            nr = V((math.cos(el) * math.cos(t), math.cos(el) * math.sin(t), math.sin(el)))
            if side and nr.x * side < -.35:
                continue
            down = V((math.sin(el) * math.cos(t), math.sin(el) * math.sin(t), -math.cos(el)))
            p = c + nr * r * .97
            b.leaf(p, p + (down - nr * .12) * L * b.r.uniform(.93, 1.08), nr, .105, .026, "fur_base", b.r.choice(FUR))


def lathe(b, profile, m, n=14, axis=(0, 0)):
    vs, fs = [], []
    for z, rx, ry, cy in profile:
        for i in range(n):
            t = 2 * math.pi * i / n
            vs.append((axis[0] + rx * math.cos(t), axis[1] + cy + ry * math.sin(t), z))
    for r in range(len(profile) - 1):
        for i in range(n):
            a, c = r * n + i, r * n + (i + 1) % n
            fs.append([a, c, c + n, a + n])
    fs += [list(range(n))[::-1], [len(vs) - n + i for i in range(n)]]
    b.add(vs, fs, m, True)


def orangutan(c):
    """Broad shoulders, narrow waist, long limbs, big hands and feet: readable from behind while hanging."""
    root = empty("Orangutan", (0, 0, 0), c)
    # torso
    b = B(3)
    prof = [(.38, .10, .09, 0), (.43, .165, .145, -.005), (.52, .190, .180, -.02), (.62, .205, .180, -.015), (.73, .235, .175, .005), (.82, .225, .150, .015), (.89, .13, .11, .015), (.93, .07, .07, .01)]
    lathe(b, prof, "fur_under", 20)
    b.ball((0, -.095, .57), (.150, .135, .165), "belly", 16, 12)
    b.ball((0, -.229, .54), .011, "mouth", 6, 5)

    def belly(t, z):
        return math.cos(t + math.pi / 2) > .72 and z < .74
    fur(b, prof[:7], 6, .250, .135, .046, belly)
    for s in (-1, 1):                                            # rounded shoulders fill the joint when an arm goes up
        b.ball((s * .215, .005, .80), (.095, .090, .095), "fur_under", 14, 10)
        shoulder(b, (s * .215, .005, .80), .095, s)
    for i in range(9):                                           # collar over the shoulders and nape
        t = 2 * math.pi * i / 9 + .17
        n = V((math.cos(t), math.sin(t), .75)).normalized()
        p = V((.085 * math.cos(t), .015 + .075 * math.sin(t), .925))
        b.leaf(p, p + V((.165 * math.cos(t), .115 * math.sin(t), -.135)), n, .14, .030, "fur_base", b.r.choice(FUR))
    b.make("Torso", c, root, (0, 0, .46))
    # head
    b = B(5)
    hc = V((0, -.03, 1.0))
    b.ball(hc, (.155, .15, .165), "fur_under", 16, 12)
    b.ball(hc + V((0, -.085, .035)), (.118, .085, .088), "skin_tan", 14, 10)          # brow / eye area
    b.ball(hc + V((0, -.135, -.062)), (.122, .105, .083), "skin_tan", 16, 12)          # muzzle
    b.ball(hc + V((0, -.145, -.108)), (.095, .083, .055), "skin_tan", 14, 10)          # chin
    for i in range(7):                                           # lopsided smirk
        a = (i - 3) / 3
        b.ball(hc + V((a * .075, -.232 + a * a * .028, -.088 + a * a * .016 + a * .006)), (.016, .008, .006), "mouth", 8, 5)
    for s in (-1, 1):
        b.ball(hc + V((s * .022, -.236, -.030)), (.010, .007, .008), "mouth", 6, 5)
        b.ball(hc + V((s * .163, -.005, .0)), (.022, .034, .044), "skin_tan", 10, 8)
        # sunglasses
        b.box(hc + V((s * .062, -.178, .045)), (.112, .024, .072), "shades", s * .16, .012, -.10)
        b.box(hc + V((s * .137, -.085, .058)), (.014, .19, .018), "shades", -s * .06, .004)
    b.box(hc + V((0, -.186, .062)), (.05, .018, .018), "shades", 0, .005)
    # hair falls from a whorl on the crown in four rings, lowest first
    for row, (el, n, L) in enumerate(((-.25, 11, .150), (.15, 11, .165), (.60, 9, .165), (1.05, 6, .160))):
        for i in range(n):
            t = 2 * math.pi * (i + .5 * (row % 2)) / n
            nr = V((math.cos(el) * math.cos(t), math.cos(el) * math.sin(t), math.sin(el)))
            if nr.y < -.50 and el < .9:
                continue
            p = hc + V((nr.x * .150, nr.y * .145, nr.z * .165))
            down = V((math.sin(el) * math.cos(t), math.sin(el) * math.sin(t), -math.cos(el)))
            if nr.y < -.3:                                       # the fringe is swept to the sides, clear of the glasses
                down = (down + V((.5 if nr.x > 0 else -.5, .5, .35))).normalized()
            k = b.r.uniform(.92, 1.10)
            b.leaf(p - nr * .006, p + (down - nr * .10) * L * k, nr, .105 * k, .034, "fur_base", b.r.choice(FUR))
    for i in range(6):                                           # tousled top
        t = 2 * math.pi * i / 6 + .3
        o = V((math.cos(t), math.sin(t), 0))
        p = hc + V((0, .01, .155)) + o * .02
        b.leaf(p, p + o * .100 + V((0, .015, -.008 + .022 * (i % 2))), V((0, 0, 1)) - o * .25, .080, .020, "fur_a", b.r.choice(FUR))
    b.make("Head", c, root, (0, 0, .89))
    # limbs
    for s, tag in ((1, "L"), (-1, "R")):
        sx = s * .245
        b = B(11 + s)
        p = [(.49, .058, .056, 0), (.60, .070, .068, 0), (.74, .084, .080, 0), (.82, .075, .072, 0), (.865, .035, .035, 0)]
        lathe(b, p, "fur_under", 14, (sx, 0))
        b.ball((sx, 0, .80), .086, "fur_under", 14, 10)
        shoulder(b, (sx, 0, .80), .086)
        fur(b, p, 5, .180, .092, .034, axis=(sx, 0))
        b.make("UpperArm" + tag, c, root, (sx, 0, .80))
        b = B(21 + s)
        p = [(.20, .046, .044, 0), (.28, .070, .066, 0), (.40, .078, .074, 0), (.50, .066, .064, 0), (.54, .040, .040, 0)]
        lathe(b, p, "fur_under", 14, (sx, 0))
        fur(b, p, 5, .180, .092, .040, axis=(sx, 0))
        b.ball((sx, -.004, .150), (.050, .064, .074), "skin_dark", 14, 10)
        for i in range(4):                                       # curled fingers
            y = -.052 + i * .034
            b.cyl((sx, y, .110), (sx - s * .012, y, .052), .0215, .0190, "skin_dark", 10)
            b.cyl((sx - s * .012, y, .052), (sx - s * .052, y, .026), .0190, .015, "skin_dark", 10)
            b.ball((sx - s * .012, y, .052), .0198, "skin_dark", 10, 7)
            b.ball((sx - s * .052, y, .026), .0155, "skin_dark", 8, 6)
        b.cyl((sx - s * .012, -.058, .155), (sx - s * .050, -.082, .095), .023, .017, "skin_dark", 10)
        b.ball((sx - s * .050, -.082, .095), .0175, "skin_dark", 8, 6)
        b.make("Forearm" + tag, c, root, (sx, 0, .50))
        hx = s * .115
        b = B(31 + s)
        p = [(.23, .062, .064, 0), (.31, .080, .082, 0), (.42, .092, .094, 0), (.50, .060, .060, 0)]
        lathe(b, p, "fur_under", 14, (hx, 0))
        fur(b, p, 4, .185, .100, .036, axis=(hx, 0))
        b.make("Thigh" + tag, c, root, (hx, 0, .45))
        b = B(41 + s)
        p = [(.085, .044, .046, 0), (.15, .062, .064, 0), (.23, .064, .064, 0), (.285, .040, .040, 0)]
        lathe(b, p, "fur_under", 14, (hx, 0))
        fur(b, p, 3, .155, .088, .038, axis=(hx, 0))
        b.ball((hx, -.055, .044), (.064, .130, .044), "skin_dark", 16, 10)
        b.ball((hx, -.055, .030), (.056, .118, .034), "sole", 16, 10)
        for i in range(5):
            r = .0225 if i == 0 else .0185
            b.ball((hx - s * .050 + s * i * .026, -.182 + i * .009, .030), (r, .040, r * 1.1), "skin_dark", 10, 7)
        b.make("Shin" + tag, c, root, (hx, 0, .245))


def golf_cart(c):
    root = empty("GolfCart", (0, 0, 0), c)
    h = B(1)     # bevelled hard-surface shell
    cowl = [(-1.16, .36), (-1.18, .60), (-1.12, .73), (-.72, .86), (-.60, .86), (-.60, .36)]
    h.prism(cowl, -.50, .50, "cart_green")
    h.prism([(-.62, .24), (-.62, .34), (.34, .34), (.34, .24)], -.52, .52, "cart_dark")
    h.prism([(.12, .30), (.12, .60), (.30, .66), (1.14, .66), (1.18, .58), (1.14, .32)], -.52, .52, "cart_green")
    h.make("Shell", c, root, (0, 0, 0), bevel=.035)
    b = B(2)
    b.box((0, -.60, .90), (.96, .20, .07), "cart_dark", 0, .025)
    b.box((0, -1.205, .40), (1.02, .09, .14), "cart_dark", 0, .035)
    b.box((0, 1.20, .40), (1.02, .09, .14), "cart_dark", 0, .035)
    b.box((0, -.15, .355), (.94, .80, .03), "cart_dark", 0, .01)
    for s in (-1, 1):
        b.box((s * .33, -1.165, .60), (.22, .07, .12), "cream", 0, .02, .1)
        b.box((s * .33, -1.195, .60), (.17, .05, .085), "lamp_white", 0, .015, .1)
        b.box((s * .40, 1.17, .56), (.14, .05, .09), "lamp_red", 0, .015)
        for y in (-.80, .78):       # fender arches
            for i in range(7):
                t = math.pi * (i + .5) / 7
                b.box((s * .535, y + .29 * math.cos(t), .235 + .29 * math.sin(t)), (.15, .045, .15), "cart_dark", 0, .012, t)
        b.cyl((s * .47, -.68, .84), (s * .46, -.42, 1.56), .020, None, "cart_dark", 8)
        b.cyl((s * .47, .62, .64), (s * .46, .50, 1.56), .020, None, "cart_dark", 8)
        b.box((s * .50, .34, .80), (.05, .40, .05), "cart_dark", 0, .02)
        b.box((s * .035, -1.165, .665), (.012, .02, .09), "cream", 0, .003, 0, s * .7)
    b.box((0, .30, .69), (.96, .50, .12), "cream", 0, .045)
    b.box((0, .60, .93), (.96, .11, .40), "cream", 0, .045, -.16)
    b.box((0, .02, 1.60), (1.10, 1.60, .055), "cream", 0, .026)
    b.box((0, .02, 1.635), (.94, 1.42, .04), "cream", 0, .018)
    # golf bag and clubs
    b.cyl((-.25, .92, .62), (-.25, 1.0, 1.10), .12, .135, "cart_dark", 12)
    b.cyl((-.25, .992, 1.06), (-.25, 1.003, 1.125), .142, .142, "steel", 12)
    for i in range(5):
        t = i * 1.3
        p = V((-.25 + .06 * math.cos(t), 1.0 + .06 * math.sin(t), 1.08))
        q = p + V((.03 * math.cos(t), .04, .26 + .05 * (i % 3)))
        b.cyl(p, q, .008, None, "hub", 6)
        b.box(q + V((.02, 0, .015)), (.075, .03, .04), "hub", t, .01)
    b.box((.22, .92, .70), (.42, .36, .06), "cart_dark", 0, .02)
    b.make("Body", c, root)
    w = B(4)
    w.ring((.24, -.42, .98), (0, .75, .66), .135, .017, "cart_dark", 18, 8)
    w.cyl((.24, -.42, .98), (.24, -.56, .84), .016, None, "cart_dark", 8)
    for i in range(3):
        t = i * 2.094 + .5
        a, d = V((1, 0, 0)), V((0, -.66, .75))
        w.cyl((.24, -.42, .98), V((.24, -.42, .98)) + (a * math.cos(t) + d * math.sin(t)) * .13, .012, None, "cart_dark", 6)
    w.make("SteeringWheel", c, root, (.24, -.42, .98))
    for tag, x, y in (("FL", .47, -.80), ("FR", -.47, -.80), ("RL", .47, .78), ("RR", -.47, .78)):
        w = B(5)
        w.ring((x, y, .235), (1, 0, 0), .160, .076, "tyre", 22, 8)
        w.cyl((x - .06, y, .235), (x + .06, y, .235), .115, None, "hub", 16)
        s = 1 if x > 0 else -1
        w.cyl((x + s * .055, y, .235), (x + s * .075, y, .235), .05, .035, "cart_dark", 10)
        for i in range(5):
            t = i * 2 * math.pi / 5
            w.ball((x + s * .06, y + .078 * math.cos(t), .235 + .078 * math.sin(t)), .016, "cart_dark", 6, 5)
        w.make("Wheel" + tag, c, root, (x, y, .235))


def person(c, name, skin, shirt, legs, hat, bag):
    root = empty(name, (0, 0, 0), c)
    b = B(1)
    lathe(b, [(.72, .15, .11, 0), (.80, .17, .125, 0), (1.05, .175, .12, 0), (1.22, .20, .11, 0), (1.30, .08, .07, 0)], shirt, 14)
    lathe(b, [(.66, .15, .115, 0), (.80, .172, .127, 0)], legs, 14)
    if bag:
        b.box((0, .18, 1.05), (.28, .16, .36), "bag", 0, .06)
        b.box((0, .27, .98), (.20, .06, .16), "bag", 0, .03)
    t = b.make("Torso", c, root, (0, 0, .72))
    b = B(2)
    b.cyl((0, 0, 1.26), (0, 0, 1.36), .05, None, skin, 10)
    b.ball((0, -.01, 1.48), (.135, .14, .155), skin, 14, 10)
    b.ball((0, -.155, 1.465), (.022, .024, .02), skin, 8, 6)
    for s in (-1, 1):
        b.ball((s * .05, -.138, 1.50), (.017, .012, .024), "eye", 8, 6)
        b.ball((s * .137, 0, 1.475), (.018, .028, .034), skin, 8, 6)
    b.box((0, -.135, 1.41), (.06, .012, .012), "mouth", 0, .004)
    b.ball((0, .02, 1.53), (.147, .15, .135), "hair", 14, 8)
    if hat:
        b.ball((0, .0, 1.56), (.155, .158, .11), hat, 14, 8)
        b.box((0, -.17, 1.555), (.20, .15, .025), hat, 0, .012, .12)
    b.make("Head", c, root, (0, 0, 1.30))
    for s, g in ((1, "L"), (-1, "R")):
        b = B(3)
        b.cyl((s * .21, 0, 1.22), (s * .235, 0, .98), .058, .052, shirt, 10)
        b.cyl((s * .235, 0, 1.0), (s * .245, -.02, .74), .040, .034, skin, 10)
        b.ball((s * .247, -.02, .70), (.042, .046, .055), skin, 10, 7)
        b.ball((s * .205, 0, 1.225), .062, shirt, 10, 7)
        b.make("Arm" + g, c, root, (s * .205, 0, 1.225))
        b = B(4)
        b.cyl((s * .088, 0, .74), (s * .09, 0, .42), .084, .070, legs, 10)
        b.cyl((s * .09, 0, .44), (s * .09, 0, .10), .055 if legs == "khaki" else .066, .045 if legs == "khaki" else .056, skin if legs == "khaki" else legs, 10)
        b.box((s * .09, -.045, .055), (.10, .25, .11), "shoe", 0, .04)
        b.make("Leg" + g, c, root, (s * .088, 0, .74))


def props(c):
    def one(name, fn, x):
        r = empty(name, (0, 0, 0), c)
        b = B(len(name))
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
        for sx in (-1, 1):
            b.box((sx * .18, -.17, .21), (.035, .035, .42), "timber_light", 0, .01)
            b.box((sx * .18, .18, .42), (.035, .035, .84), "timber_light", 0, .01, -.08)
        b.box((0, 0, .43), (.42, .42, .045), "awning_yellow", 0, .02)
        for z in (.62, .74):
            b.box((0, .20, z), (.36, .025, .07), "timber_light", 0, .01)

    def table(b):
        b.cyl((0, 0, .70), (0, 0, .745), .40, .40, "timber_light", 22)
        b.cyl((0, 0, .03), (0, 0, .70), .035, None, "black_metal", 10)
        b.cyl((0, 0, 0), (0, 0, .035), .24, .22, "black_metal", 18)
        b.cyl((.12, .05, .745), (.12, .05, .83), .035, .042, "white", 12)

    def umbrella(b):
        b.cyl((0, 0, 0), (0, 0, .07), .24, .22, "concrete_dark", 16)
        b.cyl((0, 0, .05), (0, 0, 2.45), .025, None, "timber_light", 8)
        n = 10
        for i in range(n):
            a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
            p = [(1.25 * math.cos(a), 1.25 * math.sin(a), 2.02) for a in (a0, a1)]
            vs = [(0, 0, 2.45), p[0], p[1], (0, 0, 2.40), (p[0][0] * .98, p[0][1] * .98, 1.90), (p[1][0] * .98, p[1][1] * .98, 1.90)]
            b.add(vs, [[0, 1, 2], [3, 5, 4], [1, 4, 5, 2], [0, 3, 4, 1], [0, 2, 5, 3]], "awning_yellow" if i % 2 else "white")
        b.ball((0, 0, 2.47), .05, "timber_light", 8, 6)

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
        b.cyl((0, 0, .03), (0, 0, .82), .24, .27, "leaf_dark", 16)
        b.cyl((0, 0, .80), (0, 0, .87), .30, .30, "black_metal", 16)
        b.ball((0, 0, .86), (.27, .27, .12), "black_metal", 16, 8)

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
            b.box((0, s * .13, .42), (.52, .03, .84), "timber_light", 0, .01, s * .17)
            b.box((0, s * .152, .46), (.42, .012, .60), "sign_dark", 0, .003, s * .17)
        for i, w in enumerate((.26, .18, .30)):
            b.box((0, -.172 + .018 * i, .62 - .13 * i), (w, .008, .035), "awning_yellow" if i == 0 else "white", 0, .002, -.17)

    for i, (n, f) in enumerate([("Cone", cone), ("Crate", crate), ("Box", box), ("Bucket", bucket), ("Chair", chair), ("Table", table),
                                ("Umbrella", umbrella), ("Banana", banana), ("Apple", apple), ("Bin", bin_), ("LeafBlower", blower), ("Sign", sign)]):
        one(n, f, i)


# Every part hangs directly under its root: the FBX axis conversion misplaces deeper children.
# SandboxLevel.Rig joins the parts into a skeleton when the game loads them.
def build():
    c = collection("Orangutan")
    orangutan(c)
    export(c, "Orangutan.fbx", True)
    c = collection("GolfCart")
    golf_cart(c)
    export(c, "GolfCart.fbx", True)
    c = collection("People")
    person(c, "PersonA", "skin_a", "shirt_teal", "khaki", "plastic_blue", True)
    person(c, "PersonB", "skin_b", "shirt_yellow", "denim", None, False)
    person(c, "PersonC", "skin_a", "shirt_pink", "denim", "awning_yellow", False)
    export(c, "People.fbx", True)
    c = collection("Props")
    props(c)
    export(c, "Props.fbx", True)
