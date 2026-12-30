"""Things that are there to be climbed: trellises, a drainpipe and a ladder for the quay. Climb.fbx.

Every piece has its pivot at the foot, in the plane that hands and feet touch; the climber is on the -Y side and the wall behind it. In Unity
that makes the blue arrow of the prefab point away from the wall, as ClimbSurface wants it. RUNG, FIRST and the sizes are also in the prefabs
(Rung Spacing, First Rung, Height, Width, Radius): change them together. Yellow marks what can be held, as on the bars in the town.
"""
from osb_core import collection, export
from osb_street import S

RUNG, FIRST = .34, .30


def rungs(h):
    z = FIRST
    while z < h - .02:
        yield z
        z += RUNG


def trellis(c, name, w, h):
    """White laths: uprights at the back, rungs across the front. The wall is .09 behind the front."""
    b = S(41)
    n = max(3, round(w / .5) + 1)
    for i in range(n):
        x = -w / 2 + .03 + (w - .06) * i / (n - 1)
        b.rbox((x, .055, h / 2), (.05, .034, h), "white", .008)
    for i, z in enumerate(rungs(h)):
        b.rbox((0, .02, z), (w, .036, .05), "white", .010)
    for z in (h * .12, h * .5, h * .88):
        for s in (-1, 1):
            b.rbox((s * (w / 2 - .03), .05, z), (.075, .085, .06), "grip", .012)
    b.make(name, c)


def drainpipe(c, h):
    """A pipe of .07 with its axis on the pivot and the wall .14 behind it, yellow clamps, a shoe at the foot and a hopper on top."""
    b = S(42)
    m, r = "black_metal", .07
    b.cyl((0, 0, .16), (0, 0, h - .30), r, r, m, 14)
    b.tube([(0, 0, .20), (0, -.01, .10), (0, -.07, .05), (0, -.15, .04)], r, m, 12)
    z = .75
    while z < h - .5:
        b.cyl((0, 0, z - .035), (0, 0, z + .035), r + .014, r + .014, "grip", 14)
        b.rbox((0, .09, z), (.17, .10, .05), "grip", .010)
        z += 1.36
    b.cyl((0, 0, h - .34), (0, 0, h - .20), r, .13, m, 14)
    b.rbox((0, .01, h - .10), (.30, .25, .20), m, .02)
    b.rbox((0, .01, h - .015), (.34, .28, .035), "grip", .012)
    b.make("Climb_Drainpipe", c)


def ladder(c, w, up, down):
    """Steel ladder on the quay wall, .14 in front of it. It goes on below its foot, into the water."""
    b = S(43)
    for s in (-1, 1):
        x = s * w / 2
        b.tube([(x, 0, -down), (x, 0, up - .10), (x, .02, up - .03), (x, .14, up + .02), (x, .32, up + .03)], .026, "grip", 10)
        for z in (-.25, up - .30):
            b.cyl((x, 0, z), (x, .14, z), .018, .018, "steel", 8)
    z = FIRST - RUNG * int((down + FIRST) / RUNG)
    while z < up - .05:
        b.cyl((-w / 2, 0, z), (w / 2, 0, z), .020, .020, "steel", 10)
        z += RUNG
    b.make("Climb_QuayLadder", c)


def build():
    c = collection("Climb")
    trellis(c, "Climb_Trellis", 1.0, 8.69)
    trellis(c, "Climb_TrellisSmall", 1.1, 3.4)
    drainpipe(c, 8.49)
    ladder(c, .46, 1.34, 1.5)
    export(c, "Climb.fbx", True)
    for o in c.objects:
        lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 2) for i in range(3)] for f in (min, max)]
        print("[build] %-22s %5d tris  %s to %s" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), lo, hi))
