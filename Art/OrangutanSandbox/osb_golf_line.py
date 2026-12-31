"""What the golf course needs to be played over the top: a free-standing crossbeam beside the cart path, a lookout deck, stone
steps up to the fairway bank and a low fence at the foot of the verge. Each is a model file of its own; the coordinator makes
prefabs of them and places them by hand in the Unity Editor. Nothing here lays out the course.

    blender -b --factory-startup --python build_batch.py -- golf_line

Timber, plates, stone and colours are those of osb_golf.py, the rope that marks a hold is that of osb_swing.py: a hold lies .04
under the timber it belongs to. Pivots are on the ground, x runs along the piece. COL_ meshes are collision only.
"""
import math
import os
import random

from mathutils import Matrix
from osb_core import ROOT, UP, V, collection, export
from osb_golf import S, beam, boulder, plate, rail_fence
from osb_shops import Q
from osb_swing import wrap

FOLDER = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Art", "Models", "Golf")

# crossbeam: half the distance between the posts, how far the timber sticks out past them, its size and the height of its middle
HALF, OUT, WIDE, HIGH, MIDDLE = 2.0, .75, .26, .30, 3.25


def solid(c, name, boxes, ramp=None):
    k = S()
    for at, size in boxes:
        k.hull(at, size)
    if ramp:
        k.add(*ramp, "golf_block")
    k.make("COL_" + name, c)


def crossbeam(c):
    """Two posts and a timber to swing from. The middle and the free ends are bare; the braces stay close to the posts."""
    b = S(301)
    for x in (-HALF, HALF):
        b.soft((x, 0, .20), (.72, .72, .80), .06, "golf_block", None, 2)
        b.rbox((x, 0, (.5 + MIDDLE) / 2), (.34, .34, MIDDLE - .5), "cedar", .04)
        for s in (-1, 1):
            plate(b, x, s * .185, MIDDLE - .02, .46, .42, s)
        q = 1 if x < 0 else -1
        beam(b, (x + q * .14, 0, MIDDLE - .78), (x + q * .68, 0, MIDDLE - .14), .16, .18, "cedar", .03)
    b.rbox((0, 0, MIDDLE), (2 * (HALF + OUT), WIDE, HIGH), "cedar", .045)
    b.make("Golf_Crossbeam", c)
    g = Q(302)
    wrap(g, (-.70, 0, MIDDLE), (.70, 0, MIDDLE), .185, 1.0, 1.15)
    g.make("Golf_Crossbeam_Grip", c)
    solid(c, "Golf_Crossbeam", [((x, 0, 1.70), (.34, .34, 3.40)) for x in (-HALF, HALF)] + [((x, 0, .20), (.72, .72, .80)) for x in (-HALF, HALF)] + [((0, 0, MIDDLE), (2 * (HALF + OUT), WIDE, HIGH))])


DECK, LONG, DEEP = 1.60, 1.75, 1.45                                         # height of the floor and half its size


def lookout(c):
    """Deck on four posts, open towards x- where one lands on it. Railing on the other three sides."""
    b, box = S(311), []
    for x in (-LONG + .2, LONG - .2):
        for y in (-DEEP + .2, DEEP - .2):
            b.soft((x, y, .12), (.66, .66, .84), .06, "golf_block", None, 2)
            b.rbox((x, y, (.4 + DECK - .2) / 2), (.30, .30, DECK - .6), "cedar", .04)
            box += [((x, y, .12), (.66, .66, .84)), ((x, y, DECK / 2 - .1), (.30, .30, DECK - .2))]
            q = 1 if x < 0 else -1
            beam(b, (x + q * .12, y, DECK - .85), (x + q * .78, y, DECK - .30), .15, .16, "cedar", .03)
    for y in (-DEEP + .2, DEEP - .2):
        b.rbox((0, y, DECK - .24), (2 * LONG + .3, .24, .26), "cedar", .04)
        for x in (-LONG + .2, LONG - .2):
            plate(b, x, math.copysign(DEEP - .2 + .135, y), DECK - .24, .40, .24, 1 if y > 0 else -1)
    n = 11
    for i in range(n):                                                      # planks run across the way one lands
        b.rbox((-LONG + 2 * LONG * (i + .5) / n, 0, DECK - .055), (2 * LONG / n - .014, 2 * DEEP, .11), "cedar", .02, hide=(2, -1))
    box.append(((0, 0, DECK - .16), (2 * LONG, 2 * DEEP, .32)))
    r = DECK + .98
    corners = [(-LONG + .1, -DEEP + .1), (LONG - .1, -DEEP + .1), (LONG - .1, DEEP - .1), (-LONG + .1, DEEP - .1)]
    for p, q in zip(corners, corners[1:]):
        p, q = V((*p, DECK)), V((*q, DECK))
        for h, w in ((.98, .20), (.55, .13)):
            beam(b, p + UP * h, q + UP * h, .13, w, "cedar", .03)
        for k in range(1, 6):
            m = p.lerp(q, k / 6)
            b.rbox((m.x, m.y, DECK + .46), (.075, .075, .92), "timber", .016)
        d = q - p
        box.append((((p.x + q.x) / 2, (p.y + q.y) / 2, DECK + .54), (abs(d.x) + .13, abs(d.y) + .13, 1.08)))
    for x, y in corners:
        b.rbox((x, y, DECK + .56), (.22, .22, 1.20), "cedar", .04)
    b.make("Golf_Lookout", c)
    solid(c, "Golf_Lookout", box)


STEPS, RISE, RUN = 14, .188, .30


def steps(c):
    """Worn slabs up the end of the bank, 1.4 m wide, from x 0 to x+. One walks on a plain ramp."""
    b, r = S(321), random.Random(8)
    b.r = r
    for i in range(STEPS):
        b.rbox(((i + .5) * RUN, r.uniform(-.03, .03), (i + 1) * RISE - .20), (RUN + .10, 1.42 + r.uniform(-.08, .08), .40), r.choice(("golf_block", "golf_block", "golf_stone_warm")), .045, r.uniform(-.025, .025), hide=(2, -1))
    for s in (-1, 1):                                                       # a few big stones hold them
        for i, k in enumerate((.6, 2.1, 3.6)):
            boulder(b, (k, s * .98, k * RISE / RUN - .06), (1.15, .62, .74), None, r.uniform(-.1, .1), 4)
    b.make("Golf_StoneSteps", c)
    top, end = STEPS * RISE, STEPS * RUN
    vs = [(-.30, y, 0) for y in (-.72, .72)] + [(end - .12, y, top) for y in (-.72, .72)] + [(end + .5, y, top) for y in (-.72, .72)] + [(end + .5, y, -.4) for y in (-.72, .72)] + [(-.30, y, -.4) for y in (-.72, .72)]
    fs = [[0, 2, 3, 1], [2, 4, 5, 3], [4, 6, 7, 5], [8, 0, 1, 9], [6, 8, 9, 7], [0, 8, 6, 4, 2], [1, 3, 5, 7, 9]]
    solid(c, "Golf_StoneSteps", [((k, s * .98, k * RISE / RUN - .10), (1.0, .50, .62)) for s in (-1, 1) for k in (.6, 2.1, 3.6)], (vs, fs))


def low_fence(c):
    """Three lengths of the split-rail fence of the course, straight and level. The posts go deep, for uneven ground."""
    b = S(331)
    rail_fence(b, [(-3.6 + 2.4 * i, 0, 0) for i in range(4)])
    b.make("Golf_LowFence", c)
    solid(c, "Golf_LowFence", [((0, 0, h), (7.2, .13, .20)) for h in (.42, .86)] + [((-3.6 + 2.4 * i, 0, .41), (.27, .27, 1.42)) for i in range(4)])


def beam_rope(c):
    """The mark of a hold on the front beam of the cart shelter (.36 x .46), along x. Pivot: the hold, .04 under the beam."""
    b = Q(341)
    wrap(b, (-.70, 0, .27), (.70, 0, .27), .260, 1.0, 1.25)
    b.make("Golf_BeamRope", c)


def bough_rope(c):
    """The mark of a hold on a bough of a course tree, along x. Pivot: the middle of the bough."""
    b = Q(351)
    wrap(b, (-.62, 0, .015), (.62, 0, -.015), .140)
    b.make("Golf_BoughRope", c)


PIECES = {"GolfCrossbeam": crossbeam, "GolfLookout": lookout, "GolfStoneSteps": steps, "GolfLowFence": low_fence, "GolfBeamRope": beam_rope, "GolfBoughRope": bough_rope}


def build():
    os.makedirs(FOLDER, exist_ok=True)
    for name, make in PIECES.items():
        c = collection(name)
        make(c)
        export(c, os.path.join(FOLDER, name + ".fbx"), True)
        for o in c.objects:
            print("[build] %-24s %6d tris %2d materials" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), len(o.data.materials)))
