"""The Harbor Cap, the crate it is found on with the piece of service deck around it, and the pictures of the wardrobe.

    HarborCap.fbx   the cap alone, origin in the middle of its band, front to -Y: worn, on the crate and on the inventory picture
    CapSpot.fbx     crate, deck and wall frame with life ring beside the repair shed, and the glint over the cap

Set OSB_CAP_SHOTS to a folder to get pictures of the cap on the shelf and on the finished head as well.
"""
import math
import os

import bpy
from mathutils import Euler, Matrix

from osb_core import B, PALETTE, ROOT, V, collection, empty, export, srgb

PALETTE.setdefault("cap_navy", ("232F60", .85))
PALETTE.setdefault("cap_navy_dark", ("111935", .9))
PALETTE.setdefault("cap_stitch", ("4660AE", .8))
PALETTE.setdefault("glint", ("FFD673", .5, 0, .9))
PALETTE.setdefault("weathered", ("CDC3B6", .9))

NAVY, DARK, STITCH = "cap_navy", "cap_navy_dark", "cap_stitch"
RX, RY, HIGH, SQUARE = .178, .184, .192, 2.25      # half width, half length and height of the crown, and how square its profile is
PANELS = 6
GAP, ARCH, RISE = .47, .088, .024                  # the opening at the back: half its angle, its height, where the strap ends
BILL, REACH, HALF = 1.08, .150, .168               # how far round the bill starts, how far it reaches, half its width
WEAR = Euler((math.radians(-12), 0, 0))             # on the head the back sits lower. The same turn is in the CosmeticDefinition


def around(t):
    """Difference of an angle to the nearest seam, zero at the front (-Y)."""
    w = 2 * math.pi / PANELS
    return (t + w / 2) % w - w / 2


def crown(t, h, off=0.0, plain=False):
    """A point of the crown: t is the angle from the front, h how far up from the band (0) to the button (1)."""
    a = h * math.pi / 2
    r = max(math.cos(a), 0) ** (2 / SQUARE)
    z = HIGH * math.sin(a) ** (2 / SQUARE)
    d = around(t)
    k = off
    if not plain:                                  # panels are a little full, seams lie in a groove
        k += (.0035 * math.cos(d * PANELS / 2) - .0048 * math.exp(-(d * max(r, .12) * RX / .0036) ** 2)) * min(1, r * 3)
    n = V((r * math.sin(t) / RX, -r * math.cos(t) / RY, (z / HIGH) ** (SQUARE - 1) / HIGH * .9)).normalized()
    return V((RX * r * math.sin(t), -RY * r * math.cos(t), z)) + n * k, n


def height(z):
    """The h of crown() at which it is z metres high."""
    return math.asin(min(1, max(0, z / HIGH) ** (SQUARE / 2))) / (math.pi / 2)


def on_front(x, z, off):
    """The front of the crown at x metres to the side and z metres up."""
    h, t = height(z), 0.0
    for _ in range(12):
        p, _ = crown(t, h, 0, True)
        t += (x - p.x) / RX
    return crown(t, h, off, True)


def tube(b, pts, r, m, k=6, flat=1.0, shut=True):
    """A rounded line along pts, which are (point, normal). flat below 1 presses it onto what it lies on."""
    vs, fs, n = [], [], len(pts)
    for i, (p, up) in enumerate(pts):
        along = (pts[min(i + 1, n - 1)][0] - pts[max(i - 1, 0)][0]).normalized()
        side = along.cross(up).normalized()
        up = side.cross(along)
        for j in range(k):
            a = 2 * math.pi * (j + .5) / k
            vs.append(p + side * r * math.cos(a) + up * r * flat * math.sin(a))
    for i in range(n - 1):
        fs += [[i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j] for j in range(k)]
    if shut:
        fs += [list(range(k))[::-1], [(n - 1) * k + j for j in range(k)]]
    b.add(vs, fs, m, True)


def keep(b, first):
    """The faces added since first stay turned the way they were drawn. B.make() turns every loose sheet outward, so of two sheets
    back to back both would face the same way, and cloth could be looked through from the other side."""
    for i in range(first, len(b.f)):
        p = [b.v[k] for k in b.f[i]]
        n = sum((p[k - 1].cross(p[k]) for k in range(len(p))), V((0, 0, 0)))
        if n.length > 1e-12:
            b.inside.append((i, i + 1, sum(p, V((0, 0, 0))) / len(p) + n.normalized()))


def sheet(b, grid, m, turn=False):
    first, w = len(b.f), len(grid[0])
    vs = [p for row in grid for p in row]
    fs = [[i * w + j, i * w + j + 1, (i + 1) * w + j + 1, (i + 1) * w + j] for i in range(len(grid) - 1) for j in range(w - 1)]
    b.add(vs, [f[::-1] for f in fs] if turn else fs, m, True)
    keep(b, first)


def edge_of(t):
    """Height of the lower edge of the crown at an angle: the band, and the arch at the back."""
    d = abs(math.pi - t % (2 * math.pi)) / GAP
    return 0 if d >= 1 else ARCH * (1 - d ** 2.6) ** (1 / 2.0)


def cap(c, name="HarborCap", parent=None):
    b = B(11)
    # angles: close together at the seams and at the ends of the opening
    w = 2 * math.pi / PANELS
    angles = sorted({round(i * w + s * w * f, 5) for i in range(PANELS) for f in (0, .012, .035, .10, .20, .30, .40, .5) for s in (-1, 1)}
                    | {round(math.pi + s * GAP * f, 5) for s in (-1, 1) for f in (1.0, .985, .95, .88, .78, .64, .48, .32, .16)})
    angles = [a for i, a in enumerate(angles) if i == 0 or a - angles[i - 1] > .004]
    angles = [a for a in angles if angles[0] <= a < angles[0] + 2 * math.pi - .003]
    angles.append(angles[0] + 2 * math.pi)
    rows = 12
    for off, m, turn in ((0, NAVY, False), (-.0085, DARK, True)):
        grid = []
        for i in range(0, rows + 1, 1 if off == 0 else 3):
            f = 1 - (1 - i / rows) ** 1.12
            grid.append([crown(t, height(edge_of(t)) + (.985 - height(edge_of(t))) * f, off, off < 0)[0] for t in angles])
        first = len(b.f)
        sheet(b, grid, m, turn)
        if turn:
            b.lining(first)
    # the rolled edge: once round, up over the opening
    brim = []
    for t in angles:
        h = height(edge_of(t))
        p, n = crown(t, h, -.004, True)
        brim.append((p, n))
    tube(b, brim, .0062, NAVY, 6, 1.0, False)
    tube(b, [(crown(t, height(.026), .0002)[0], crown(t, height(.026))[1]) for t in [GAP * 0 + BILL * .97 + i * (math.pi - GAP - .06 - BILL * .97) / 14 for i in range(15)]], .0012, STITCH, 4)
    tube(b, [(crown(-t, height(.026), .0002)[0], crown(-t, height(.026))[1]) for t in [BILL * .97 + i * (math.pi - GAP - .06 - BILL * .97) / 14 for i in range(15)]], .0012, STITCH, 4)
    # the strap: two bands that overlap, with holes and one peg
    def strap(t0, t1, z, half, off, thick, n=12):
        out, inn = [], []
        for v in (-1, -.86, .86, 1):
            k = 0 if abs(v) < .9 else -.0025
            out.append([crown(t0 + (t1 - t0) * i / n, 0, off + thick + k, True)[0] + V((0, 0, z + v * half)) for i in range(n + 1)])
            inn.append([crown(t0 + (t1 - t0) * i / n, 0, off, True)[0] + V((0, 0, z + v * half)) for i in range(n + 1)])
        sheet(b, out, NAVY)
        sheet(b, inn, NAVY, True)
        for a, d in ((out, inn), (inn, out)):
            sheet(b, [a[-1], d[-1]] if a is out else [d[0], a[0]][::-1], NAVY)
        for i in (0, -1):
            sheet(b, [[r[i] for r in out], [r[i] for r in inn]], NAVY, i == 0)
    z = .0225
    strap(math.pi - GAP - .10, math.pi + GAP * .62, z, .0165, -.0045, .0055)
    strap(math.pi - GAP * .25, math.pi + GAP + .10, z, .0165, .0012, .0055)
    for i in range(6):
        t = math.pi - GAP * .72 + i * GAP * .29
        p, n = crown(t, 0, .0070 if t > math.pi - GAP * .25 else .0012, True)
        n = V((n.x, n.y, 0)).normalized()
        p = p + V((0, 0, z))
        b.ring(p, n, .0052, .0014, NAVY, 10, 5)
        b.cyl(p - n * .002, p + n * .0004, .0050, None, DARK, 10, False)
    # eyelets, one high on each panel
    for i in range(PANELS):
        p, n = crown((i + .5) * w, height(HIGH * .74), .0022, True)
        b.ring(p, n, .0070, .0028, NAVY, 12, 6)
        b.cyl(p - n * .002, p + n * .0006, .0055, None, DARK, 10, False)
    # button
    b.ball((0, 0, HIGH + .004), (.0265, .0265, .0125), "awning_yellow", 18, 8)
    # three waves
    for k in range(3):
        line = []
        for i in range(29):
            u = i / 28
            x, y = -.056 + .112 * u + .005 * (1 - k), .046 + .0285 * k + .0066 * math.sin(2 * math.pi * 2.15 * u + .5)
            line.append(on_front(x, y, .0036))
        tube(b, line, .0070, "white", 6, .65)
    # the bill: curved over its width, rounded in front, attached to the band
    across, out = 28, 6

    def top(u, v, low=0.0):
        a = u * BILL
        p0 = crown(a, 0, -.003, True)[0]
        s = math.sin(u * math.pi / 2)
        far = V((HALF * s, -RY * .46 - (RY * .54 + REACH) * max(0, math.cos(u * math.pi / 2)) ** .92, 0))
        p = p0.lerp(far, v)
        f = min(1, (p - p0).length / .085)
        f = f * f * (3 - 2 * f)
        p.z = -(2.35 * p.x ** 2 + .10 * (p - p0).length) * f - low
        return p

    def up(u, v):
        e = .01
        du = top(min(u + e, 1), v) - top(max(u - e, -1), v)
        dv = top(u, min(v + e, 1)) - top(u, max(v - e, 0))
        n = du.cross(dv)
        if n.length < 1e-9:
            return V((0, 0, 1))
        return n.normalized() if n.z > 0 else -n.normalized()
    thick = .0120
    us = [math.sin((2 * i / across - 1) * math.pi / 2) * .35 + (2 * i / across - 1) * .65 for i in range(across + 1)]
    upper = [[top(u, .97 * j / out) for u in us] for j in range(out + 1)]
    lower = [[top(u, .97 * j / out, thick) for u in us] for j in range(out + 1)]
    sheet(b, upper, NAVY, True)
    sheet(b, lower, NAVY)
    tube(b, [(top(u, .97, thick / 2), up(u, .9)) for u in us], thick * .54, NAVY, 6, 1.0)
    for v, n in ((.70, 18), (.83, 21)):
        for i in range(n):
            u0, u1 = -.76 + 1.52 * i / n, -.76 + 1.52 * (i + .62) / n
            tube(b, [(top(u, v) + up(u, v) * .0003, up(u, v)) for u in (u0, (u0 + u1) / 2, u1)], .0017, STITCH, 4, .7)
    return b.make(name, c, parent, (0, 0, 0))


def crate(c):
    """A wooden crate with braces, one yellow edge. .74 wide, .62 deep, .54 high."""
    b = B(3)
    W, D, H, t = .74, .62, .54, .055
    b.box((0, 0, H / 2), (W - .05, D - .05, H - .04), "timber", 0, .004)
    for k in range(4):                                             # boards on top and on the sides
        b.box((0, -D / 2 + D * (k + .5) / 4, H - .012), (W - .012, D / 4 - .006, .026), "crate", 0, .005)
    for s in (-1, 1):
        for k in range(4):
            z = .03 + (H - .06) * (k + .5) / 4
            b.box((0, s * (D / 2 - .022), z), (W - .06, .024, (H - .06) / 4 - .006), "crate", 0, .004)
            b.box((s * (W / 2 - .022), 0, z), (.024, D - .06, (H - .06) / 4 - .006), "crate", 0, .004)
        for x in (-1, 1):
            b.box((x * (W / 2 - t / 2 + .006), s * (D / 2 - t / 2 + .006), H / 2 - .008), (t, t, H - .016), "timber_light", 0, .008)
    def rail(z, m, h, x0=0):
        for s in (-1, 1):
            b.box((0, s * (D / 2 + .006), z), (W + .030, .030, h), m, 0, .008)
            b.box((s * (W / 2 + .006), 0, z), (.030, D + .030, h), m, 0, .008)
    rail(.045, "timber_light", .080)
    rail(H - .045, "timber_light", .078)
    for s in (-1, 1):                                              # braces: a cross in front, one bar at the sides
        L = math.hypot(W - .14, H - .20)
        a = math.atan2(H - .20, W - .14)
        b.box((0, -D / 2 - .002 - .004 * s, H / 2), (L, .022, .058), "timber_light", 0, .005, 0, s * a)
        L2 = math.hypot(D - .14, H - .20)
        b.box((s * (W / 2 + .002), 0, H / 2), (.022, L2, .058), "timber_light", 0, .005, math.atan2(H - .20, D - .14))
    # the yellow edge, in front and round both corners
    b.box((0, -D / 2 - .012, H - .042), (W + .052, .030, .092), "grip", 0, .010)
    for s in (-1, 1):
        b.box((s * (W / 2 + .012), -D / 2 + .055, H - .042), (.030, .150, .092), "grip", 0, .010)
    b.box((0, -D / 2 + .020, H + .004), (W + .052, .070, .014), "grip", 0, .005)
    for x in (-W / 2 + .03, W / 2 - .03):
        for z in (.045, H - .042):
            b.ball((x, -D / 2 - .026, z), (.013, .007, .013), "steel", 8, 6)
        for y in (-D / 2 + .11, D / 2 - .03):
            for z in (.045, H - .042):
                b.ball((math.copysign(W / 2 + (.026 if z > .1 and y < 0 else .020), x), y, z), (.007, .013, .013), "steel", 8, 6)
    b.make("CapCrate", c, None, (0, 0, 0))


def deck(c, W=4.6, D=3.4, H=.10):
    """Service deck: boards from side to side on beams, screws at the ends. Origin at the wall (+Y), middle, on the ground."""
    b = B(5)
    n = 14
    for i in range(n):
        y = -D + D * (i + .5) / n
        cut = (0, .62, -.55)[i % 3]                                # boards end over different beams
        for x0, x1 in ((-W / 2, cut), (cut, W / 2)):
            if x1 - x0 < .1:
                continue
            b.box(((x0 + x1) / 2, y, H - .02), (x1 - x0 - .008, D / n - .010, .04), "deck", 0, .006)
            for x in (x0 + .07, x1 - .07):
                for s in (-1, 1):
                    b.cyl((x, y + s * .06, H - .002), (x, y + s * .06, H + .0015), .011, None, "steel", 6, False)
    for s in (-1, 1):                                              # fascia
        b.box((s * (W / 2 + .02), -D / 2, H / 2 - .004), (.05, D + .06, H - .012), "timber", 0, .008)
    b.box((0, -D - .02, H / 2 - .004), (W + .09, .05, H - .012), "timber", 0, .008)
    b.make("CapDeck", c, None, (0, 0, 0))
    b = B(5)                                                       # ramped edges, so feet and cart wheels ride up
    o, r = H, .16
    w, d = W / 2 + .045, D + .045
    top = [(-w, 0), (-w, -d), (w, -d), (w, 0)]
    low = [(-w - r, 0), (-w - r, -d - r), (w + r, -d - r), (w + r, 0)]
    vs = [(x, y, o) for x, y in top] + [(x, y, 0) for x, y in low]
    b.add(vs, [[0, 1, 2, 3], [0, 4, 5, 1], [1, 5, 6, 2], [2, 6, 7, 3], [3, 7, 4, 0], [4, 7, 6, 5]], "deck")
    b.make("COL_CapDeck", c, None, (0, 0, 0))


def wall(c):
    """The timber frame on the wall of the shed: posts, header with yellow plates, boards, life ring. Origin at the wall, on the ground."""
    b = B(6)
    W, H, d = 1.95, 2.75, .15
    for s in (-1, 1):
        b.box((s * (W / 2 - .09), -d / 2, H / 2), (.18, d, H), "timber", 0, .014)
        b.box((s * (W / 2 - .09), -d / 2 - .012, .07), (.22, d + .03, .14), "curb", 0, .012)
        L = .62
        b.box((s * (W / 2 - .37), -d / 2, H - .37), (L, .10, .12), "timber_light", 0, .010, 0, s * math.radians(45))
    b.box((0, -d / 2 - .015, H - .02), (W + .34, d + .05, .26), "timber", 0, .016)
    for s in (-1, 1):
        x = s * .58
        b.box((x, -d - .050, H - .02), (.46, .024, .15), "grip", 0, .011)
        for e in (-1, 1):
            b.ball((x + e * .175, -d - .064, H - .02), (.020, .011, .020), "steel", 10, 6)
    for i in range(7):                                             # weathered boards between the posts
        w = (W - .36) / 7
        b.box((-(W - .36) / 2 + w * (i + .5), -.035, H / 2 - .05), (w - .008, .05, H - .12), "weathered", 0, .006)
    b.box((0, -d / 2 - .02, .07), (W - .40, .08, .14), "curb", 0, .012)
    b.make("CapWall", c, None, (0, 0, 0))
    b = B(6)                                                       # life ring
    z, y, R, r = 1.72, -.150, .275, .072
    n = 40
    vs, k = [], 10
    for i in range(n):
        t = 2 * math.pi * i / n
        o = V((math.cos(t), 0, math.sin(t)))
        for j in range(k):
            a = 2 * math.pi * j / k
            vs.append(V((0, y, z)) + o * (R + r * math.cos(a)) + V((0, r * .80 * math.sin(a), 0)))
    for m, white in (("cone_orange", False), ("white", True)):
        fs = [[i * k + j, ((i + 1) % n) * k + j, ((i + 1) % n) * k + (j + 1) % k, i * k + (j + 1) % k] for i in range(n) if ((i + 2) % 10 < 3) == white for j in range(k)]
        b.add(vs, fs, m, True)
    rope = []
    for i in range(33):
        t = 2 * math.pi * i / 32
        q = V((math.cos(t), 0, math.sin(t)))
        rope.append((V((0, y - .012, z)) + q * (R + r * (1.02 + .34 * math.sin(2 * t) ** 2)), V((0, -1, 0))))
    tube(b, rope, .011, "white", 6, 1.0, False)
    b.box((0, -.075, z + R + r + .055), (.075, .04, .12), "steel", 0, .008)
    b.ring((0, -.125, z + R + r + .03), (0, 1, 0), .034, .010, "steel", 14, 6)
    b.make("LifeRing", c, None, (0, 0, 0))


def glint(c):
    """A star with four long points, flat to -Y, one metre high."""
    b = B(1)
    pts = []
    for i in range(16):
        a = math.pi / 2 + 2 * math.pi * i / 16
        r = {0: .5, 1: .20, 2: .115, 3: .20}[i % 4] * (1 if i % 8 in (0, 1, 7) or i % 4 else .62)
        pts.append((r * math.cos(a), r * math.sin(a)))
    vs = [(x, 0, z) for x, z in pts] + [(0, -.05, 0), (0, .05, 0)]
    fs = [[i, (i + 1) % 16, 16] for i in range(16)] + [[(i + 1) % 16, i, 17] for i in range(16)]
    b.add(vs, fs, "glint")
    b.make("CapGlint", c, None, (0, 0, 0))


# ------------------------------------------------------------ pictures
def studio(eye, at, size, wide, path, lens=70):
    """One picture with transparent ground, lit like the town by day."""
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device, sc.cycles.samples, sc.cycles.use_denoising = 'CPU', 96, True
    sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.render.image_settings.file_format, sc.render.image_settings.color_mode = 'PNG', 'RGBA'
    sc.view_settings.view_transform = 'Standard'
    if not sc.world:
        sc.world = bpy.data.worlds.new("W")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (.80, .88, 1, 1)
    sc.world.node_tree.nodes["Background"].inputs[1].default_value = .75
    for name, turn, power in (("Key", (48, 0, -38), 3.0), ("Rim", (60, 0, 150), 1.2)):
        if name not in bpy.data.objects:
            o = bpy.data.objects.new(name, bpy.data.lights.new(name, 'SUN'))
            o.data.energy, o.data.angle = power, .2
            o.rotation_euler = [math.radians(a) for a in turn]
            sc.collection.objects.link(o)
    cam = bpy.data.objects.get("Cam")
    if not cam:
        cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
        sc.collection.objects.link(cam)
    sc.camera = cam
    eye, at = V(eye), V(at)
    cam.location = eye
    cam.rotation_euler = (at - eye).to_track_quat('-Z', 'Y').to_euler()
    cam.data.type, cam.data.ortho_scale = 'ORTHO', wide
    cam.data.clip_start = .01
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def only(*names):
    for o in bpy.data.objects:
        if o.type in ('MESH', 'EMPTY'):
            o.hide_render = not any(o.name == n or (n.endswith("*") and o.name.startswith(n[:-1])) for n in names)


def pictures():
    import osb_actors
    icons = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "UI", "Icons")
    os.makedirs(icons, exist_ok=True)
    c = collection("OSB_CapHead")
    osb_actors.orangutan(c)
    bpy.context.view_layer.update()
    cap = bpy.data.objects["HarborCap"]
    head = bpy.data.objects["HeadSocket"].matrix_world.translation.copy()
    only("HarborCap")
    studio((-.75, -1.25, .60), (-.005, -.058, .064), (320, 320), .47, os.path.join(icons, "HarborCap.png"))
    only("Head", "HeadCrown")
    studio(head + V((-.75, -1.25, .22)), head + V((0, -.055, -.045)), (320, 320), .62, os.path.join(icons, "HeadBare.png"))
    shots = os.environ.get("OSB_CAP_SHOTS")
    if not shots:
        return
    only("HarborCap")
    studio((-.85, -1.25, .55), (0, -.06, .05), (640, 480), .55, os.path.join(shots, "cap_front.png"))
    studio((-.75, 1.25, .45), (0, -.04, .06), (640, 480), .55, os.path.join(shots, "cap_back.png"))
    cap.matrix_world = Matrix.Translation(head + V((0, .006, .022))) @ WEAR.to_matrix().to_4x4()
    names = [o.name for o in c.objects if o.name != "HeadCrown" and not o.name.startswith("HandOpen")]
    only("HarborCap", *names)
    for n, eye in (("front", (-.6, -1.4, .25)), ("side", (-1.5, 0, .1)), ("back", (.5, 1.4, .3)), ("face", (0, -1.5, 0)), ("top", (0, -.3, 1.5))):
        studio(head + V(eye), head + V((0, -.03, -.02)), (560, 560), .75, os.path.join(shots, "worn_%s.png" % n))
    cap.matrix_world = Matrix.Identity(4)
    only("CapCrate", "HarborCap")
    cap.matrix_world = Matrix.Translation((0, .02, .540 + .036)) @ Euler((math.radians(-10), 0, .35)).to_matrix().to_4x4()
    studio((-1.2, -2, 1.5), (0, 0, .34), (640, 560), 1.4, os.path.join(shots, "crate.png"))
    only("CapWall", "LifeRing", "CapDeck", "CapGlint")
    studio((-3, -5, 3), (0, -1.2, 1.1), (800, 640), 6.4, os.path.join(shots, "spot.png"))
    cap.matrix_world = Matrix.Identity(4)


def build():
    c = collection("OSB_Cap")
    cap(c)
    export(c, "HarborCap.fbx", True)
    s = collection("OSB_CapSpot")
    crate(s)
    deck(s)
    wall(s)
    glint(s)
    export(s, "CapSpot.fbx", True)
    for o in list(c.objects) + list(s.objects):
        print("[note] %s %d faces" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons)))
    pictures()
