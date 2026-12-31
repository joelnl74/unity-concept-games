"""The can of beer, full and crushed empty, and the picture round it.

    blender -b --factory-startup --python build_batch.py -- beer

The brand is invented for this town: LIANA, with the face of an orangutan on it. Both cans stand on their pivot, the label faces -Y and,
once more, +Y. The empty one has the same mesh as the full one, pressed together, so both share the two materials: beer_label with
the picture and beer_tin.
"""
import math
import os

import bmesh
import bpy
from mathutils import Matrix
import osb_cap as studio
import osb_core
from osb_core import PALETTE, ROOT, UP, V, B, collection, export, mat, srgb

ART = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Art")
PICTURE = os.path.join(ART, "Textures", "Props", "beer_label.png")
PALETTE.update({"beer_label": ("FFFFFF", .38, 0, 0, None, 1), "beer_tin": ("D9DEE2", .30, .35, 0, None, 1), "beer_hole": ("2A2622", .8)})

R, H = .060, .190                       # radius and height as drawn here, m
BIG = 1.25                              # and then this much larger, so that it is seen beside the big hands of the orangutan
LOW, TOP = .022, .160                   # where the picture begins and ends
N = 28
ASPECT = 2 * math.pi * R / (TOP - LOW)  # width of the picture for a height of 1


# ---------------------------------------------------------------- the picture
def paint():
    """Flat shapes in front of a camera. One unit is the height of the label; it holds the same front twice."""
    scene = bpy.data.scenes.new("Label")
    inks = {}

    def ink(h):
        if h not in inks:
            m = inks[h] = bpy.data.materials.new("ink_" + h)
            m.use_nodes = True
            t = m.node_tree
            t.nodes.clear()
            e, o = t.nodes.new("ShaderNodeEmission"), t.nodes.new("ShaderNodeOutputMaterial")
            e.inputs[0].default_value = (*srgb(h), 1)
            t.links.new(e.outputs[0], o.inputs[0])
        return inks[h]

    def shape(pts, h, z):
        me = bpy.data.meshes.new("s")
        me.from_pydata([(x, y, z) for x, y in pts], [], [list(range(len(pts)))])
        me.materials.append(ink(h))
        scene.collection.objects.link(bpy.data.objects.new("s", me))

    def oval(x, y, a, b, h, z, n=40):
        shape([(x + a * math.cos(2 * math.pi * i / n), y + b * math.sin(2 * math.pi * i / n)) for i in range(n)], h, z)

    def text(s, x, y, size, h, z, fat=0.0):
        c = bpy.data.curves.new("t", 'FONT')
        c.body, c.size, c.align_x, c.align_y, c.offset = s, size, 'CENTER', 'CENTER', fat
        c.space_character = 1.12
        c.materials.append(ink(h))
        o = bpy.data.objects.new("t", c)
        o.location = (x, y, z)
        scene.collection.objects.link(o)

    AMBER, GOLD, TEAL, CREAM, FUR, SKIN, DARK = "F2A81E", "FFC94A", "1D5560", "FFF6DF", "E8651C", "F8BE86", "33221A"
    w = ASPECT
    shape([(-1, -1), (w + 1, -1), (w + 1, 2), (-1, 2)], AMBER, 0)         # a little beyond the picture, so its edges stay clean
    for i in range(12):                                                 # soft light and dark stripes, like beer in a glass
        x = (i + .5) / 12 * w
        shape([(x - .035, 0), (x + .035, 0), (x + .035, 1), (x - .035, 1)], GOLD, .01)
    n = 160                                                             # foam that runs down in waves; it meets itself at the seam
    foam = [(w * i / n, .845 - .045 * math.sin(2 * math.pi * 6 * i / n) - .02 * math.sin(2 * math.pi * 10 * i / n + 1)) for i in range(-2, n + 3)]
    for a, b in zip(foam, foam[1:]):
        shape([a, b, (b[0], 2), (a[0], 2)], CREAM, .02)
    shape([(-1, -1), (w + 1, -1), (w + 1, .15), (-1, .15)], TEAL, .02)
    for half in (0, 1):
        x = w * (.25 + .5 * half)
        for k in range(16):                                             # bubbles beside the badge
            s = -1 if k % 2 else 1
            oval(x + s * (.44 + .045 * (k * 7 % 4)), .20 + .034 * k, .011 + .006 * (k % 3), .011 + .006 * (k % 3), CREAM, .03, 16)
        oval(x, .60, .335, .335, CREAM, .04)
        oval(x, .60, .305, .305, TEAL, .05)
        # the face: a tuft on top, ears, fur, the broad pale mask, a grin
        for q, a in ((-.05, .07), (0, .10), (.05, .07)):
            shape([(x + q - .035, .80), (x + q + .035, .80), (x + q * 1.7, .80 + a)], FUR, .06)
        for s in (-1, 1):
            oval(x + s * .205, .63, .045, .055, SKIN, .055)
        oval(x, .635, .20, .195, FUR, .06)
        for s in (-1, 1):
            oval(x + s * .075, .665, .085, .085, SKIN, .07)
        oval(x, .575, .145, .115, SKIN, .072)
        for s in (-1, 1):
            oval(x + s * .068, .672, .026, .032, DARK, .08, 20)
            oval(x + s * .068 + .008, .684, .009, .010, CREAM, .09, 12)
            oval(x + s * .020, .612, .009, .007, DARK, .08, 10)
        m = 14
        arc = [(x + .085 * math.cos(math.pi + math.pi * i / m), .572 + .058 * math.sin(math.pi + math.pi * i / m)) for i in range(m + 1)]
        shape(arc, DARK, .08)
        # the name on a ribbon
        for s in (-1, 1):
            shape([(x + s * .36, .175), (x + s * .56, .155), (x + s * .50, .25), (x + s * .56, .345), (x + s * .36, .365)][::s], "B8401F", .10)
        shape([(x - .43, .19), (x + .43, .19), (x + .43, .38), (x - .43, .38)], "D9532B", .11)
        text("LIANA", x, .285, .205, CREAM, .12, .008)
        text("BEER", x, .072, .125, CREAM, .12, .005)
    cam = bpy.data.cameras.new("c")
    cam.type, cam.ortho_scale = 'ORTHO', w
    eye = bpy.data.objects.new("c", cam)
    eye.location = (w / 2, .5, 5)
    scene.collection.objects.link(eye)
    scene.camera = eye
    r = scene.render
    r.engine, scene.cycles.samples, scene.cycles.use_denoising = 'CYCLES', 24, False
    r.resolution_x, r.resolution_y, r.resolution_percentage = 1024, round(1024 / w / 4) * 4, 100
    r.pixel_aspect_x, r.pixel_aspect_y = 1, 1024 / w / r.resolution_y
    if r.pixel_aspect_y < 1:
        r.pixel_aspect_x, r.pixel_aspect_y = 1 / r.pixel_aspect_y, 1
    scene.view_settings.view_transform = 'Standard'
    r.image_settings.file_format, r.image_settings.color_mode = 'PNG', 'RGB'
    os.makedirs(os.path.dirname(PICTURE), exist_ok=True)
    r.filepath = PICTURE
    bpy.ops.render.render(write_still=True, scene=scene.name)
    bpy.data.scenes.remove(scene)


# ---------------------------------------------------------------- the can
def rows():
    """Outline from the middle of the bottom to the middle of the lid: radius, height, material of the strip above it."""
    body = [(R, LOW + (TOP - LOW) * i / 9, "beer_label" if i < 9 else "beer_tin") for i in range(10)]
    return [(0, .010, "beer_tin"), (R * .62, .008, "beer_tin"), (R * .72, 0, "beer_tin"), (R * .82, 0, "beer_tin"), (R * .965, .012, "beer_tin")] + body \
        + [(R * .93, H - .014, "beer_tin"), (R * .90, H - .008, "beer_tin"), (R * .92, H - .001, "beer_tin"), (R * .87, H, "beer_tin"), (R * .82, H - .004, "beer_tin"), (R * .80, H - .011, "beer_tin"), (0, H - .010, "beer_tin")]


def press(p):
    """Squeezed in one hand and pushed together: a waist, folds, and a lid that hangs to one side."""
    a, t = math.atan2(p.y, p.x), p.z / H
    mid = math.sin(math.pi * min(max((t - .08) / .84, 0), 1))
    fold = math.sin(t * 5 * math.pi + 1.2 * math.sin(a * 2)) * math.sin(math.pi * min(max((t - .10) / .78, 0), 1))
    thumb = math.exp(-((math.remainder(a - 1.0, 2 * math.pi) / .62) ** 2)) + .75 * math.exp(-((math.remainder(a + 1.9, 2 * math.pi) / .75) ** 2))
    k = 1 + .10 * fold - .20 * mid * thumb - .05 * mid + .05 * mid * math.cos(3 * a + 4 * t)
    q = V((p.x * k, p.y * k, p.z * (1 - .43 * min(t / .9, 1)) if t < .9 else p.z - H * .387))
    lean = Matrix.Rotation(math.radians(15) * min(t, 1) ** 1.3, 4, V((.5, .85, 0)))
    return lean @ q + V((.010 * t, -.006 * t, 0))


def can(name, coll, crushed):
    b = B(1)
    line = rows()
    b.v = [V((r * math.sin(2 * math.pi * j / N), -r * math.cos(2 * math.pi * j / N), z)) for r, z, _ in line for j in range(N + 1)]
    for i in range(len(line) - 1):
        for j in range(N):
            a, c = i * (N + 1) + j, (i + 1) * (N + 1) + j
            q = [a, a + 1, c + 1, c]
            if line[i][0] == 0:
                q = [a, c + 1, c]
            elif line[i + 1][0] == 0:
                q = [a, a + 1, c]
            b.f.append(q)
            b.m.append(b.mi(line[i][2]))
            b.s.append(True)
    # what the lid is opened with, and the hole
    z = H - .0095
    o = len(b.v)
    b.add([(.016 * math.cos(t), -.026 + .013 * math.sin(t), z + .001) for t in [2 * math.pi * i / 12 for i in range(12)]], [list(range(12))], "beer_hole")
    b.add([(x * .011, .006 + y * .017, z + h) for h in (.002, .0055) for x, y in ((-1, -.8), (-.6, -1), (.6, -1), (1, -.8), (1, .7), (.5, 1), (-.5, 1), (-1, .7))],
          [[i, (i + 1) % 8, 8 + (i + 1) % 8, 8 + i] for i in range(8)] + [list(range(8, 16))], "beer_tin")
    b.v = [(press(p) if crushed else p) * BIG for p in b.v]
    ob = b.make(name, coll, recalc=False)
    me = ob.data
    uv = me.uv_layers[0].data
    for p in me.polygons:
        if b.mats[p.material_index] != "beer_label":
            continue
        for i in p.loop_indices:
            r, j = divmod(me.loops[i].vertex_index, N + 1)
            uv[i].uv = (j / N + .25, (line[r][1] - LOW) / (TOP - LOW))
        # a strip that crosses the seam of the picture keeps going to the right of it
        us = [uv[i].uv.x for i in p.loop_indices]
        if max(us) - min(us) > .5:
            for i in p.loop_indices:
                if uv[i].uv.x < .5:
                    uv[i].uv.x += 1
    # one skin: the seam is only one of the picture
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-6)
    for e in bm.edges:
        e.smooth = e.is_manifold and e.calc_face_angle(0) < math.radians(38 if crushed else 45)
    bm.to_mesh(me)
    bm.free()
    print("[note] %s: %d triangles, size %s" % (name, sum(len(p.vertices) - 2 for p in me.polygons), [round(x, 3) for x in ob.dimensions]))
    return ob


def solid(name, coll, crushed):
    """Twelve sides for the physics: it stands, and it rolls."""
    b = B(1)
    line = ((R * .9, 0), (R, .014), (R, H - .03), (R * .92, H))
    pts = [V((r * math.sin(2 * math.pi * j / 12), -r * math.cos(2 * math.pi * j / 12), z)) for r, z in line for j in range(12)]
    pts = [(press(p) if crushed else p) * BIG for p in pts]
    b.add(pts, [[i * 12 + j, i * 12 + (j + 1) % 12, i * 12 + 12 + (j + 1) % 12, i * 12 + 12 + j] for i in range(3) for j in range(12)] + [list(range(12))[::-1], list(range(36, 48))], "beer_tin")
    b.make(name, coll)


def build():
    paint()
    m = mat("beer_label")
    t = m.node_tree.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(PICTURE, check_existing=True)
    m.node_tree.links.new(t.outputs[0], next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs["Base Color"])
    c = collection("BeerCan")
    can("BeerCan", c, False)
    can("BeerCanEmpty", c, True)
    solid("COL_BeerCan", c, False)
    solid("COL_BeerCanEmpty", c, True)
    old, osb_core.MODELS = osb_core.MODELS, os.path.join(ART, "Models", "Props")
    export(c, "BeerCan.fbx", True)
    osb_core.MODELS = old
    bpy.context.view_layer.update()
    studio.only("BeerCan")                                               # the picture in the shop
    middle = V((0, 0, H * BIG / 2))
    studio.studio(middle + V((-.45, -1.5, .75)) * 2, middle, (320, 320), .235 * BIG, os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "UI", "Icons", "TradeBeer.png"))
    look = os.environ.get("OSB_LOOK")
    if look:
        portrait(c, look)


def portrait(c, path):
    """Both cans side by side, to look at while working."""
    s = bpy.context.scene
    for i, o in enumerate(c.objects):
        o.location.x = -.09 + .19 * i
        o.hide_render = o.name.startswith("COL_")
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = 60
    s.collection.objects.link(cam)
    cam.location = (.12, -.75, .42)
    cam.rotation_euler = (V((0, 0, .085)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    s.camera = cam
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
    sun.data.energy, sun.data.angle, sun.rotation_euler = 3, .1, (.8, .2, .6)
    s.collection.objects.link(sun)
    s.world = bpy.data.worlds.new("w")
    s.world.use_nodes = True
    bg = next((n for n in s.world.node_tree.nodes if n.type == 'BACKGROUND'), None)
    if bg:
        bg.inputs[0].default_value = (.5, .65, .8, 1)
    s.render.engine, s.cycles.samples = 'CYCLES', 48
    s.view_settings.view_transform = 'Standard'
    s.render.resolution_x, s.render.resolution_y, s.render.filepath = 900, 620, path
    bpy.ops.render.render(write_still=True)
