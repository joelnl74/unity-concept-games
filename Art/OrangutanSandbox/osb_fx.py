"""Small shapes the effects throw about: leaves, cedar sprigs, feathers, wood chips, pebbles and drops of water.

    blender -b --factory-startup --python osb_fx.py

Writes Vfx/Models/FxShapes.fbx. Every shape is about 1 m long, lies flat with its length along Unity's Z and has few
corners: hundreds may be in the air at once. The effect gives them their size and colour, so they carry no material.
The pictures for the effects are made by osb_fx_textures.py.
"""
import math
import os

import bmesh
import bpy
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Games", "OrangutanSandbox", "Vfx", "Models")


def shape(name, verts, faces, smooth=True):
    me = bpy.data.meshes.new(name)
    me.from_pydata([Vector(v) for v in verts], [], faces)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.uv_layers.new(name="UVMap")
    for p in me.polygons:
        p.use_smooth = smooth
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def blade(name, outline, fold, curl, thick):
    """A leaf: a midrib with a row of points to either side, folded along the rib, curled along its length and closed below."""
    verts, faces = [], []
    n = len(outline)
    for side in (1, -1):
        for y, half in outline:
            z = curl * (0.25 - y * y)
            t = thick * side * min(1.0, half * 8)
            verts += [(-half, y, z + fold * half + t * 0.3), (0, y, z + t), (half, y, z + fold * half + t * 0.3)]
    for s in range(2):
        for i in range(n - 1):
            a, b = s * n * 3 + i * 3, s * n * 3 + i * 3 + 3
            for k in (0, 1):
                f = (a + k, a + k + 1, b + k + 1, b + k)
                faces.append(f if s == 0 else f[::-1])
    return shape(name, verts, faces)


def leaf():
    return blade("Leaf", [(-0.5, 0.004), (-0.30, 0.16), (-0.05, 0.25), (0.22, 0.17), (0.5, 0.004)], 0.34, 0.55, 0.014)


def feather():
    return blade("Feather", [(-0.5, 0.012), (-0.34, 0.03), (-0.22, 0.10), (0.05, 0.135), (0.32, 0.11), (0.5, 0.01)], 0.30, 0.75, 0.012)


def sprig():
    """The end of a cedar twig: flat fingers that overlap like scales."""
    verts, faces = [], []

    def finger(at, way, length, half):
        way = Vector(way).normalized()
        side = Vector((-way.y, way.x, 0))
        at = Vector(at)
        b = len(verts)
        verts.extend([at - side * half * 0.4, at + side * half * 0.4, at + way * length * 0.6 + side * half + Vector((0, 0, 0.03)),
                      at + way * length + Vector((0, 0, -0.03)), at + way * length * 0.6 - side * half + Vector((0, 0, 0.03)), at + way * length * 0.5 + Vector((0, 0, 0.07)),
                      at + way * length * 0.5 + Vector((0, 0, -0.02))])
        ring = [0, 1, 2, 3, 4]
        for i in range(5):
            faces.append((b + ring[i], b + ring[(i + 1) % 5], b + 5))
            faces.append((b + ring[(i + 1) % 5], b + ring[i], b + 6))

    finger((0, -0.5, 0), (0, 1, 0), 1.0, 0.055)
    for y, long in ((-0.28, 0.34), (-0.05, 0.36), (0.18, 0.26)):
        finger((0, y, 0.02), (0.75, 1, 0), long, 0.055)
        finger((0, y + 0.07, 0.02), (-0.75, 1, 0), long, 0.055)
    return shape("Sprig", verts, faces)


def ball(name, level, bump, squash, seed):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=level, radius=0.5)
    for v in bm.verts:
        v.co *= 1 + bump * noise.noise(v.co * 2.3 + Vector((seed, 0, 0)))
        v.co = Vector((v.co.x * squash[0], v.co.y * squash[1], v.co.z * squash[2]))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.uv_layers.new(name="UVMap")
    for p in me.polygons:
        p.use_smooth = bump < 0.2
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def chip():
    verts = [(-0.11, -0.5, -0.03), (0.07, -0.42, -0.03), (0.12, 0.30, -0.03), (-0.02, 0.5, -0.02), (-0.09, 0.22, -0.03),
             (-0.08, -0.46, 0.05), (0.06, -0.40, 0.04), (0.09, 0.26, 0.05), (-0.02, 0.44, 0.02), (-0.07, 0.20, 0.06)]
    faces = [(4, 3, 2, 1, 0), (5, 6, 7, 8, 9)] + [(i, (i + 1) % 5, (i + 1) % 5 + 5, i + 5) for i in range(5)]
    return shape("Chip", verts, faces, False)


bpy.ops.wm.read_factory_settings(use_empty=True)
made = [leaf(), feather(), sprig(), chip(), ball("Pebble", 1, 0.55, (0.9, 1, 0.7), 3.1), ball("Drop", 2, 0, (1, 1, 1), 0)]
for o in made:
    print("[Fx] %s: %d triangles" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons)))
    o.select_set(True)
os.makedirs(OUT, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "FxShapes.fbx"), use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='FACE',
                         add_leaf_bones=False, bake_anim=False)
