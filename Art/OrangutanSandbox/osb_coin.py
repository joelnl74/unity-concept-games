"""The loose coin that lies about in the town.

    blender -b --factory-startup --python build_batch.py -- coin

It stands upright on its rim round the origin and faces -Y and +Y, with a banana on both sides. One mesh with one material, because
all coins of the town are drawn in one call. About 0.35 m across, so that it is seen from a roof away.
"""
import math
import os

import bpy
import osb_core
from osb_core import PALETTE, ROOT, V, B, collection, export

PALETTE.update({"coin_gold": ("FFC02B", .32, 0, .16)})

R = .175                                # m
N = 24
# from the middle of one side over the rim to the middle of the other: radius and depth, and whether the band is round
SIDE = [(0, .020), (.128, .020), (.138, .036), (.160, .036), (R, .022)]


def disc(b):
    rims = SIDE + [(r, -y) for r, y in SIDE[::-1]]
    for (r0, y0), (r1, y1) in zip(rims, rims[1:]):
        def ring(r, y):
            return [(r * math.cos(2 * math.pi * i / N), y, r * math.sin(2 * math.pi * i / N)) for i in range(N)]
        smooth = r0 == r1 or y0 != y1           # each band has its own points, so the edges between them stay sharp
        if r0 == 0:
            b.add([(0, y0, 0)] + ring(r1, y1), [[0, 1 + (i + 1) % N, 1 + i] for i in range(N)], "coin_gold", smooth)
        elif r1 == 0:
            b.add([(0, y1, 0)] + ring(r0, y0), [[0, 1 + i, 1 + (i + 1) % N] for i in range(N)], "coin_gold", smooth)
        else:
            b.add(ring(r0, y0) + ring(r1, y1), [[i, (i + 1) % N, N + (i + 1) % N, N + i] for i in range(N)], "coin_gold", smooth)


def banana(b, side):
    """A crescent with a stalk, raised by a centimetre."""
    k = 7
    outer = [(.092 * math.cos(a), .092 * math.sin(a) + .030) for a in [math.radians(200 + 140 * i / k) for i in range(k + 1)]]
    inner = [(.078 * math.cos(a), .060 * math.sin(a) + .040) for a in [math.radians(333 - 126 * i / k) for i in range(k + 1)]]
    pts = outer + [(.098, .012), (.090, .018)] + inner
    b.prism(pts, side * .016, side * .031, "coin_gold", 'y')


def build():
    c = collection("Coin")
    b = B()
    disc(b)
    for side in (-1, 1):
        banana(b, side)
    ob = b.make("Coin", c)
    folder = osb_core.MODELS
    osb_core.MODELS = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Art", "Models", "Props")
    export(c, "Coin.fbx", True)
    osb_core.MODELS = folder
    print("[note] coin: %d triangles" % sum(len(p.vertices) - 2 for p in ob.data.polygons))
    look = os.environ.get("OSB_LOOK")
    if look:
        portrait(ob, look)


def portrait(ob, path):
    """Two turns of it, to look at while working."""
    s = bpy.context.scene
    ob.rotation_euler = (0, 0, .45)
    other = ob.copy()
    other.location, other.rotation_euler = (.42, 0, 0), (0, 0, 1.2)
    s.collection.objects.link(other)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = 60
    s.collection.objects.link(cam)
    cam.location = (.2, -1.5, .4)
    cam.rotation_euler = (V((.2, 0, 0)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    s.camera = cam
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
    sun.data.energy, sun.rotation_euler = 3, (.8, .2, .6)
    s.collection.objects.link(sun)
    s.world = bpy.data.worlds.new("w")
    s.world.use_nodes = True
    bg = next((n for n in s.world.node_tree.nodes if n.type == 'BACKGROUND'), None)
    if bg:
        bg.inputs[0].default_value = (.5, .65, .8, 1)
    s.render.engine, s.cycles.samples = 'CYCLES', 32
    s.view_settings.view_transform = 'Standard'
    s.render.resolution_x, s.render.resolution_y, s.render.filepath = 800, 500, path
    bpy.ops.render.render(write_still=True)
