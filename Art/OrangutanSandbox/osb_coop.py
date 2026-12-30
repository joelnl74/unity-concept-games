"""What Player 2 wears in co-op: a neckerchief that lies on the fur of the finished orangutan. The orangutan itself is not changed."""
import math

import bpy
from mathutils.bvhtree import BVHTree

import osb_actors
from osb_core import B, V, collection, empty, export

CLOTH, EDGE = "shirt_teal", "cream"
WAIST = (0, 0, .63)         # pivot of the chest, which carries it
THICK = .007


def fur(names):
    """The surface of the finished parts, to lay cloth on."""
    vs, fs = [], []
    graph = bpy.context.evaluated_depsgraph_get()
    for name in names:
        ob = bpy.data.objects[name]
        me = ob.evaluated_get(graph).to_mesh()
        o = len(vs)
        vs += [ob.matrix_world @ v.co for v in me.vertices]
        fs += [[o + i for i in p.vertices] for p in me.polygons]
    return BVHTree.FromPolygons(vs, fs)


def sheet(b, tree, half, rows, cols, border, out):
    """A cloth that hangs from the collar: half(v) is its half width as an angle, out(v) the way it stands off the fur."""
    def point(u, v):
        t, z = half(v) * u, .872 - .27 * v - .012 * math.cos(u * 3)
        d = V((math.sin(t), -math.cos(t), 0))
        hit = tree.ray_cast(V((0, .01, z)) + d * .6, -d)[0]
        r = (hit - V((0, .01, z))).length if hit else .19
        return d, r, z
    grid = [[point(2 * j / cols - 1, i / rows) for j in range(cols + 1)] for i in range(rows + 1)]
    # cloth spans the gaps between tufts, so every point takes the largest radius around it
    def smooth(i, j):
        near = [grid[a][c][1] for a in range(max(i - 2, 0), min(i + 3, rows + 1)) for c in range(max(j - 2, 0), min(j + 3, cols + 1))]
        return .6 * max(near) + .4 * sum(near) / len(near)
    front, back = [], []
    for i in range(rows + 1):
        for j in range(cols + 1):
            d, _, z = grid[i][j]
            r = smooth(i, j) + out(i / rows) + .004 * math.sin(j * 1.9) * i / rows
            front.append(V((0, .01, z)) + d * (r + THICK))
            back.append(V((0, .01, z)) + d * r)
    n, w = len(front), cols + 1
    for m, want in ((CLOTH, False), (EDGE, True)):
        fs = []
        for i in range(rows):
            for j in range(cols):
                rim = j < border or j >= cols - border or i >= rows - 1
                if rim == want:
                    a = i * w + j
                    fs += [[a, a + w, a + w + 1, a + 1], [n + a, n + a + 1, n + a + w + 1, n + a + w]]
        if want:
            for i in range(rows):
                for j in (0, cols):
                    a = i * w + j
                    fs.append([a, n + a, n + a + w, a + w])
            for j in range(cols):
                a = rows * w + j
                fs.append([a, n + a, n + a + 1, a + 1])
        b.add(front + back, fs, m, True)


def neckerchief(c, tree):
    root = empty("Neckerchief", (0, 0, 0), c)
    b = B(7)
    # the rolled collar, over the mane and under the chin
    n, k = 40, 10
    vs, fs = [], []
    for i in range(n):
        t = 2 * math.pi * i / n
        d = V((math.sin(t), -math.cos(t), 0))
        z = .874 + .022 * (1 - math.cos(t)) - .012 * math.cos(2 * t)
        r = .180 * abs(math.sin(t)) ** 2 + (.198 if math.cos(t) > 0 else .150) * math.cos(t) ** 2
        fold = .030 + .003 * math.sin(5 * t)
        for j in range(k):
            a = 2 * math.pi * j / k
            vs.append(V((0, .01, z)) + d * (r + fold * math.cos(a)) + V((0, 0, fold * 1.15 * math.sin(a))))
            fs.append([i * k + j, ((i + 1) % n) * k + j, ((i + 1) % n) * k + (j + 1) % k, i * k + (j + 1) % k])
    b.add(vs, fs, CLOTH, True)
    sheet(b, tree, lambda v: 1.12 * (1 - v) + .06, 14, 26, 3, lambda v: .006)
    # the knot at the back, and two tails that can be read from behind
    knot = V((0, .195, .915))
    b.ball(knot, (.048, .036, .040), CLOTH, 14, 10)
    b.ring(knot, (1, 0, 0), .036, .010, EDGE, 16, 8)
    for s in (-1, 1):
        rows = 9
        vs, fs = [], []
        for i in range(rows + 1):
            v = i / rows
            p = knot + V((s * (.02 + .115 * v), .018 + .070 * math.sin(v * 2.2), -.010 - .225 * v))
            wide = .022 + .040 * v
            side = V((1, 0, s * .5)).normalized()
            for q in (-1, -.7, .7, 1):
                for off in (0, THICK):
                    vs.append(p + side * wide * q + V((0, off + .008 * math.sin(v * 7 + q), -.03 * v * (q * s))))
        for i in range(rows):
            a = i * 8
            for q in range(3):
                m = a + q * 2
                fs.append((EDGE if q != 1 or i == rows - 1 else CLOTH, [m, m + 2, m + 10, m + 8]))
                fs.append((EDGE if q != 1 or i == rows - 1 else CLOTH, [m + 1, m + 9, m + 11, m + 3]))
            fs += [(EDGE, [a, a + 8, a + 9, a + 1]), (EDGE, [a + 6, a + 7, a + 15, a + 14])]
        e = rows * 8
        fs += [(EDGE, [e + q * 2, e + q * 2 + 2, e + q * 2 + 3, e + q * 2 + 1]) for q in range(3)]
        for m in (CLOTH, EDGE):
            b.add(vs, [f for x, f in fs if x == m], m, True)
    b.make("Cloth", c, root, WAIST)


def build():
    body = collection("OSB_CoopBody")
    osb_actors.orangutan(body)
    bpy.context.view_layer.update()
    tree = fur(("Chest", "Pelvis"))
    c = collection("OSB_Coop")
    neckerchief(c, tree)
    export(c, "Neckerchief.fbx", True)
