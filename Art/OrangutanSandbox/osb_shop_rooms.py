"""Collision of the four shops of Main Street that can be walked into: ShopRooms.fbx, one COL_ShopRoom_<shop> for each.

From the first floor up it is exactly the old shop of osb_level.shop(), so every ledge, wall, roof and hold is where it was. The ground
floor is new: a room with walls, floor, ceiling and furniture, the shop window on both sides of the door, and a doorway. Pivot as in
osb_shops.py: middle of the front at ground level. The café (osb_cafe.py) has its room in COL_Cafe_Base.
Run it again after osb_level.shop() or the furniture in osb_shops.py has changed.
"""
import math

import bmesh
import bpy

import osb_level
from osb_cafe import K
from osb_core import B, V, collection, export

GF, PIER, FLOOR, CEILING = 3.75, .70, .18, 3.50
HIGH = {"Bakery": 2.3, "Outfitter": 2.3}       # cakes and jackets left of the door stand this high: solid, so that the camera stays out of them
RIGHT = {"Outfitter": .34}                     # right of the door: the lawn of the camp is walked onto (StepHeight .20), other displays are .80
# name: the call in osb_level, middle of the door, depth of the room, furniture as (x, y, width, depth, bottom, top)
SHOPS = {
    "Books": ((16, 14, 8.8, "brick", "brick", "awning_blue", "white", "shop_red", 12), 2.35, 5.2,
              [(4.75, 3.53, 3.4, .78, 0, 1.26), (5.7, 3.58, .42, .36, 1.2, 1.7), (-2.87, 4.89, 9.75, .62, 0, 3.1), (4.75, 4.89, 3.1, .62, 0, 2.5), (-7.54, 2.85, .62, 3.5, 0, 3.1), (7.54, 2.85, .62, 3.5, 0, 3.1),
               (-4.9, 2.65, .9, 1.64, 0, 1.28), (-1.4, 2.65, .9, 1.64, 0, 1.28), (5.95, 2.45, .85, .85, 0, .75), (4.95, 2.05, .45, .45, 0, .72)]),
    "Outfitter": ((17, 16, 8.2, "concrete_dark", "cedar", "awning_yellow", None, "shop_blue", 13), 1.2, 5.2,
                  [(-.2, 4.08, 3.8, .78, 0, 1.26), (1.0, 4.1, .4, .35, 1.2, 1.75), (-5.8, 5.0, 4.3, .44, 0, 3.1), (5.9, 5.0, 4.1, .44, 0, 3.1), (-5.6, 2.75, 2.0, .55, 0, 1.75), (-2.4, 2.75, 2.0, .55, 0, 1.75), (4.6, 2.75, 2.0, .55, 0, 1.75),
                   (4.98, 1.47, 4.84, .66, 0, .34), (5.3, 1.12, 1.7, 1.15, .3, .89), (5.3, 1.12, .8, 1.15, .84, 1.54), (6.85, .85, .5, .4, .3, 1.1)]),     # the lawn of the camp, its tent and pack
    "Bakery": ((17, 14, 9.4, "concrete", "concrete", "awning_red", "white", "warm_wall", 14), 3.35, 5.4,
               [(-3.1, 3.53, 6.4, .78, 0, 1.26), (-4.3, 3.55, 3.04, .6, 1.2, 1.74), (-.6, 4.75, 3.1, 1.3, 0, 2.7), (-5.1, 5.18, 5.8, .5, 0, 2.8), (2.9, 5.18, 3.0, .5, 0, 2.8), (5.28, 4.78, 1.1, .5, 0, .66), (7.0, 3.2, 1.2, .9, 0, .95),
                (-2.705, 1.26, 9.39, .24, 0, 1.14)]),                         # back of the steps with the cakes
    "Boathouse": ((17, 15, 8.0, "concrete_dark", "cedar", "awning_blue", "white", "shop_blue", 15), -2.6, 5.4,
                  [(-3.6, 4.03, 4.0, .78, 0, 1.26), (5.05, 5.22, 5.5, .36, .95, 2.4), (.6, 3.4, 1.85, .5, 0, 1.7), (-6.3, 2.75, 1.85, .5, 0, 1.7),
                   (-5.68, 1.295, 3.44, .31, 0, .80), (3.08, 1.37, 8.64, .46, 0, .80), (2.42, .92, 4.7, .80, .78, 1.50),     # back of both displays, the canoe on the right one
                   (3.2, 3.0, 4.5, .80, 2.45, 2.92)]),                          # the canoe under the ceiling: a jump reaches it
}


def upper(name, call):
    """The old shop without its ground floor, around the new pivot."""
    c, g = collection("OSB_Old_" + name), B(9)
    w, depth, h, *rest = call
    osb_level.shop(c, g, name, -w / 2, w / 2, 0, depth, h, *rest)
    ob = bpy.data.objects["Shop_" + name]
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    todo, drop = set(bm.verts), []
    while todo:
        part, edge = set(), [todo.pop()]
        while edge:
            v = edge.pop()
            part.add(v)
            for e in v.link_edges:
                o = e.other_vert(v)
                if o in todo:
                    todo.discard(o)
                    edge.append(o)
        if max(v.co.z for v in part) <= GF + .02 and min(v.co.y for v in part) < depth - .5:
            drop += part
    bmesh.ops.delete(bm, geom=drop, context='VERTS')
    out = [tuple(v.co) for v in bm.verts]
    index = {v: i for i, v in enumerate(bm.verts)}
    faces = [[index[v] for v in f.verts] for f in bm.faces]
    bm.free()
    return out, faces


def room(name, call, door, r, things):
    w, depth, *_ = call
    X, k = w / 2, K()
    vs, fs = upper(name, call)
    k.add(vs, fs, "concrete_dark")

    def block(x0, x1, y0, y1, z0, z1):
        k.hull(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (x1 - x0, y1 - y0, z1 - z0), "concrete_dark")
    block(-X, X, r, depth, 0, GF)
    for s in (-1, 1):
        a, b = sorted((s * X, s * (X - .15)))
        block(a, b, -.02, r + .01, 0, GF)
        a, b = sorted((s * X, s * (X - PIER)))
        block(a, b, -.02, .50, 0, GF)
    block(-X + .1, X - .1, 0, r + .01, 0, FLOOR)
    block(-X + .1, X - .1, 0, r + .01, CEILING, GF)
    half, leaf = 1.04, .62                      # of the front of the niche and of the doorway
    for a, b, top in ((-X + PIER, door - half, HIGH.get(name, .80)), (door + half, X - PIER, RIGHT.get(name, .80))):
        block(a, b, .02, .22, FLOOR, CEILING)   # the shop window
        block(a + .3, b - .3, .2, 1.15, FLOOR, top)     # what is on show behind it
    for s in (-1, 1):                           # the slanted panes of the niche
        p, q = V((door + s * half, .12, 0)), V((door + s * (leaf + .12), .76, 0))
        d = q - p
        k.hull(((p.x + q.x) / 2 + s * .04, (p.y + q.y) / 2, (FLOOR + CEILING) / 2), (d.length, .10, CEILING - FLOOR), "concrete_dark", math.atan2(d.y, d.x))
        a, b = sorted((door + s * leaf, door + s * (leaf + .14)))
        block(a, b, .66, .82, FLOOR, CEILING)
    block(door - half, door + half, .02, .82, 3.36, CEILING)
    block(door - leaf, door + leaf, .66, .82, 2.64, CEILING)
    for x, y, tw, td, z0, z1 in things:
        block(x - tw / 2, x + tw / 2, y - td / 2, y + td / 2, z0, z1)
    return k


def build():
    c = collection("ShopRooms")
    for name, (call, door, r, things) in SHOPS.items():
        room(name, call, door, r, things).make("COL_ShopRoom_" + name, c)
    export(c, "ShopRooms.fbx", True)
    for o in c.objects:
        lo, hi = [[round(f(v.co[i] for v in o.data.vertices), 2) for i in range(3)] for f in (min, max)]
        print("[build] %-24s %5d tris  %s to %s" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), lo, hi))
