"""The town around Main Street: painted ground textures, roofs, homes, squares and gardens. osb_level.py and osb_world.py call
these functions for the parts that belong to the level; build() makes the few single pieces of Town.fbx (mural, little library,
chess table, photo board, giant chair, roof frame), which are placed by hand in the Unity Editor.

Everything here is drawn with T, a builder with rounded edges. Colours that start with @ come from one chart (osb_town.png), in
which every face picks a colour and how light it is, so that rows of shingles or boards can differ a little without more
materials.
"""
import math
import random

import numpy as np
from mathutils import Matrix
from osb_core import PALETTE, SWING, TEX, UP, V, collection, export, hexv, noise, save_tex
from osb_shops import Q, at

PALETTE.update({
    "town_colours": ("FFFFFF", .82, 0, 0, "town", 1),
    "town_road": ("6F6B69", .95, 0, 0, "road", 1),
})


# ---------------------------------------------------------------- textures: soft paint, no photographs
def soft_noise(n, cx, cy, seed, octaves=2):
    """Tiling cloud with cx by cy cells: few cells give broad patches, many in one direction give streaks."""
    r, out, amp, tot = np.random.default_rng(seed), np.zeros((n, n)), 1.0, 0.0
    for o in range(octaves):
        kx, ky = cx * 2 ** o, cy * 2 ** o
        g = r.random((ky, kx))
        def ax(k):
            t = np.arange(n) * k / n
            i = t.astype(int)
            f = t - i
            return i % k, (i + 1) % k, f * f * f * (f * (6 * f - 15) + 10)
        a, b, f = ax(kx)
        gx = g[:, a] * (1 - f) + g[:, b] * f
        a, b, f = ax(ky)
        out += amp * (gx[a] * (1 - f)[:, None] + gx[b] * f[:, None])
        tot += amp
        amp *= .5
    return out / tot


def blur(a, s):
    """Gaussian blur that wraps round the edges."""
    n, m = a.shape
    fy, fx = np.fft.fftfreq(n)[:, None], np.fft.rfftfreq(m)[None, :]
    return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (math.pi * s) ** 2 * (fx * fx + fy * fy)), a.shape)


def cells(n, nx, ny, stagger, gap, corner):
    """A wall of slabs. Returns row, column, the distance in pixels to the edge of the slab (negative in the joint, corners
    rounded) and the direction to that edge as (left -1 .. right 1, bottom -1 .. top 1)."""
    y, x = np.mgrid[0:n, 0:n] + .5
    row = (y * ny / n).astype(int)
    xs = (x + (row % 2) * int(stagger * n / nx)) % n
    col = (xs * nx / n).astype(int)
    w, h = n / nx, n / ny
    u, v = xs - (col + .5) * w, y - (row + .5) * h
    qx, qy = np.abs(u) - (w / 2 - gap - corner), np.abs(v) - (h / 2 - gap - corner)
    d = corner - np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) - np.minimum(np.maximum(qx, qy), 0)
    k = np.maximum(np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)), 1e-6)
    ex = np.where((qx > 0) & (qy > 0), np.maximum(qx, 0) / k, qx > qy) * np.sign(u)
    ey = np.where((qx > 0) & (qy > 0), np.maximum(qy, 0) / k, qy >= qx) * np.sign(v)
    return row, col, d, ex, ey, u / w, v / h


def slabs(name, colour, joint, nx, ny, stagger, gap, bevel, spread, seed, corner=5, warm=.02, mottle=.05, grain=.012, n=1024, shade=.10):
    """Slabs, blocks or bricks with a soft rounded edge: a slightly paler worn rim that sinks into the joint, the same on all
    sides. No light is painted in, because the sun moves."""
    r = np.random.default_rng(seed)
    row, col, d, ex, ey, u, v = cells(n, nx, ny, stagger, gap, corner)
    tone = r.uniform(-1, 1, (ny, nx))
    tone = (tone - tone.mean()) / np.abs(tone - tone.mean()).max()
    hue = r.uniform(-1, 1, (ny, nx))[row, col]
    k = 1 + spread * tone[row, col]
    big = soft_noise(n, 3, 3, seed + 1, 2) - .5                              # broad patches that run over the joints
    small = soft_noise(n, 9, 9, seed + 2, 2) - .5
    k = k * (1 + mottle * 1.3 * big + mottle * small + grain * (blur(r.standard_normal((n, n)), 1.1) * 4))
    rim, sink = np.exp(-((d - bevel) / (bevel * .45)) ** 2), np.clip(1 - d / bevel, 0, 1) ** 1.7
    k = k * (1 + .35 * shade * rim - shade * 1.5 * sink)
    rgb = hexv(colour)[None, None] * k[..., None] * (1 + hue[..., None] * warm * np.array([.8, 0, -1.2]))
    m = np.clip(.5 - d / 1.8, 0, 1)[..., None]
    j = hexv(joint)[None, None] * (1 + mottle * big[..., None])
    save_tex(name, rgb * (1 - m) + j * m)


def boards(name, colour, dark, light_c, count, gap, bevel, spread, seed, n=1024):
    """Planks along the texture, each with one butt joint. Both long edges round off into the gap in the same way."""
    r = np.random.default_rng(seed)
    y, x = np.mgrid[0:n, 0:n] + .5
    row = (y * count / n).astype(int)
    h = n / count
    v = (y - (row + .5) * h) / h                                             # -.5 .. .5 across the plank
    d = h / 2 - gap - np.abs(v) * h
    # long soft streaks that bend round a knot now and then
    wob = (soft_noise(n, 3, count * 2, seed + 5, 1) - .5) * h * .55
    yy = ((y + wob).astype(int)) % n
    xx = (x.astype(int) + r.integers(0, n, count)[row]) % n
    fine = soft_noise(n, 3, 110, seed + 1, 2)[yy, xx] - .5
    broad = soft_noise(n, 2, 36, seed + 2, 2)[yy, xx] - .5
    patch = soft_noise(n, 3, count, seed + 3, 2)[y.astype(int), xx] - .5
    t = np.clip(.5 + .62 * broad + .34 * fine + .40 * patch, 0, 1)[..., None]
    rgb = np.where(t < .5, hexv(dark) + (hexv(colour) - hexv(dark)) * t * 2, hexv(colour) + (hexv(light_c) - hexv(colour)) * (t * 2 - 1))
    tone = r.permutation(np.linspace(-1, 1, count))[row]
    hue = r.uniform(-1, 1, count)[row]
    k = 1 + spread * tone
    k = k * (1 + .05 * np.exp(-((d - bevel) / (bevel * .5)) ** 2) - .26 * np.clip(1 - d / bevel, 0, 1) ** 1.7)
    rgb = rgb * k[..., None] * (1 + hue[..., None] * np.array([.015, 0, -.03]))
    jx = r.uniform(.12, .88, count)[row] * n
    dj = np.abs(x - jx)
    rgb = rgb * (1 - .55 * np.clip(2.6 - dj, 0, 1) - .10 * np.clip(1 - dj / 9, 0, 1))[..., None]
    for s in (-14, 14):                                                      # a nail head on either side of the joint
        for q in (-.24, .24):
            dd = np.hypot(x - jx - s, (v - q) * h)
            rgb = rgb * (1 - .32 * np.clip(3.4 - dd, 0, 1))[..., None]
    m = np.clip(.5 - d / 1.6, 0, 1)[..., None]
    save_tex(name, rgb * (1 - m) + hexv(dark) * .42 * m)


ROAD = "6E6A69"


def road_tone(shape, seed):
    """Asphalt: almost plain, with very soft large patches and a faint fine grain."""
    n = max(shape)
    r = np.random.default_rng(seed)
    big = soft_noise(n, 3, 3, seed, 2)[:shape[0], :shape[1]] - .5
    g = blur(r.standard_normal((n, n)), .9)
    g = g / g.std()
    return 1 + .10 * big + .016 * g[:shape[0], :shape[1]]


def paint_ground():
    """Every texture of the town, called by osb_core.make_textures(). Rows count from the bottom of the picture."""
    boards("cedar", "C28650", "A3693E", "D9A26B", 10, 2.6, 13, .085, 3)
    boards("deck", "C3925A", "A2744A", "DBAE78", 8, 4.5, 16, .075, 13)
    slabs("concrete", "D9CBB3", "B7A890", 2, 2, 0, 2.4, 13, .02, 1, 6, .007)
    slabs("concrete_dark", "948D89", "726C6C", 2, 3, 0, 2.4, 12, .035, 21, 6, .012)
    slabs("brick", "BC8367", "D8BDA3", 8, 20, .5, 3.4, 9, .095, 2, 7, .035, .05, .010, shade=.13)
    slabs("paving", "E0CFB5", "B9A78C", 4, 4, .5, 1.8, 8, .032, 5, 6, .008, .035, .010, shade=.085)
    slabs("gravel", "DCCCB2", "B5A58B", 2, 2, 0, 1.8, 9, .016, 31, 6, .006, .045, .010, shade=.085)      # the slabs of the flat roofs
    n = 1024
    save_tex("asphalt", hexv(ROAD)[None, None] * road_tone((n, n), 11)[..., None])
    make_road()
    # dirt: trodden earth with a few flat pebbles
    r = np.random.default_rng(21)
    k = soft_noise(n, 4, 4, 21, 3)
    rgb = hexv("B08655") + (hexv("CDA471") - hexv("B08655")) * np.clip(.5 + 1.5 * (k - .5), 0, 1)[..., None]
    y, x = np.mgrid[0:n, 0:n] + .5
    for _ in range(46):
        a, b, s = r.uniform(0, n), r.uniform(0, n), r.uniform(7, 19)
        dx, dy = (x - a + n / 2) % n - n / 2, (y - b + n / 2) % n - n / 2
        e = np.hypot(dx, dy * r.uniform(1.1, 1.5)) / s
        m = np.clip((1 - e) * s / 2.5, 0, 1)[..., None] * .8
        rgb = rgb * (1 - .22 * np.clip(1.4 - e, 0, .4)[..., None])            # it sits in the ground
        rgb = rgb * (1 - m) + hexv(("C8B79C", "D8C6A8", "A8957E")[_ % 3]) * (1.04 - .12 * np.clip(e, 0, 1) ** 3)[..., None] * m
    save_tex("dirt", rgb)
    make_grass()
    make_edges()
    make_chart()


def make_grass(n=1024):
    """Lawn: broad patches, and on them short soft brush strokes that lean both ways."""
    r = np.random.default_rng(31)
    g = soft_noise(n, 4, 4, 31, 3)
    rgb = hexv("5F9437") + (hexv("7FAF46") - hexv("5F9437")) * np.clip(.5 + 1.1 * (g - .5), 0, 1)[..., None]
    h = np.zeros((n, n))
    for i in range(5200):
        a, b, L, w, s = r.uniform(0, n), r.uniform(0, n), r.uniform(9, 20), r.uniform(1.6, 2.9), r.uniform(-.55, .55)
        x0, y0 = int(a), int(b)
        yy, xx = np.mgrid[y0 - 3:y0 + int(L) + 3, x0 - 14:x0 + 15]
        t = np.clip((yy - b) / L, 0, 1)
        e = np.abs(xx - a - s * L * t * t) / (w * (1 - t) + .2)
        m = np.clip(1.2 - e, 0, 1) * ((yy >= b) & (yy <= b + L))
        k = m * (.25 + .75 * t) * (1 if i % 3 else -.8)
        h[yy % n, xx % n] = np.where(m > .1, k, h[yy % n, xx % n])
    save_tex("grass", rgb * (1 + .10 * h[..., None] * np.array([1.2, 1, .7])))


def make_edges(w=1024, h=256):
    """Where the lawn ends: earth or sand below, lawn above, and between them tongues of grass and single blades. 4 m along the picture."""
    lawn, dark, light_c = hexv("6FA23F"), hexv("5F9437"), hexv("7FAF46")
    for name, ground, shade, seed in (("edge_dirt", hexv("BF9563"), .10, 51), ("edge_sand", hexv("E9D3A0"), .07, 52)):
        r = np.random.default_rng(seed)
        x, v = np.arange(w), (np.arange(h)[:, None] + .5) / h
        wave = np.interp(np.arange(w), np.linspace(0, w, 25), (lambda q: np.append(q, q[0]))(r.uniform(-1, 1, 24)))
        rim = .40 + .13 * wave                                               # where the lawn begins, share of the height
        far = v - rim[None, :]
        rgb = np.broadcast_to(ground, (h, w, 3)).copy()
        fade = np.clip(v / .12, 0, 1)                                        # nothing changes at the lower edge, which meets the plain ground
        rgb *= 1 - (shade * np.exp(-np.clip(-far, 0, 1) / .13) * fade)[..., None]       # a soft shadow in front of the grass
        m = np.clip(far * h / 1.5 + .5, 0, 1)[..., None]
        rgb = rgb * (1 - m) + lawn * m
        for i in range(620):
            a, L, s = r.uniform(0, w), r.uniform(.08, .26) * h, r.uniform(-.35, .35)
            root = rim[int(a) % w] * h + r.uniform(-.02, .45) * h
            t = np.clip((root - np.arange(h) - .5) / L, 0, 1)[:, None]       # blades hang over the edge, tip downwards
            on = ((np.arange(h) < root) & (np.arange(h) > root - L))[:, None]
            dx = (x[None, :] - a - s * L * t * t + w / 2) % w - w / 2
            k = (np.clip(1.2 - np.abs(dx) / (3.4 * (1 - t) + .3), 0, 1) * on)[..., None]
            rgb = rgb * (1 - k) + (dark + (light_c - dark) * r.random()) * k
        top = np.clip((v - .86) / .14, 0, 1)[..., None]
        save_tex(name, rgb * (1 - top) + lawn * top)


def make_road(w=1024, h=2048):
    """The road itself, 8 m across the picture and 16 m along it: paler and dustier beside the kerb, two faint wheel tracks on
    each side, a few quiet repairs. Its corners get their place in the picture from road()."""
    k = road_tone((h, h), 12)[:, :w]
    y, x = np.mgrid[0:h, 0:w] + .5
    u = x / w * 8 - 4                                                        # metres from the middle
    bend = .10 * (soft_noise(h, 4, 5, 15, 2)[:, :w] - .5)
    e = np.clip((np.abs(u) + bend * 2 - 3.25) / .75, 0, 1)
    track = sum(np.exp(-((np.abs(u) - c + bend) / .34) ** 2) for c in (1.15, 2.75))
    rgb = hexv(ROAD)[None, None] * (k * (1 - .030 * track))[..., None]
    rgb = rgb + (hexv("9A9188") - rgb) * (e ** 1.5 * .55)[..., None]
    for cx, cy, sx, sy, t in ((2.0, 3.1, 1.5, 1.1, .965), (-2.2, 10.6, 1.0, 2.2, 1.03)):
        X, Y = np.abs(u - cx) - sx / 2 + .15, np.abs(y / h * 16 - cy) - sy / 2 + .15
        d = .15 - np.hypot(np.maximum(X, 0), np.maximum(Y, 0)) - np.minimum(np.maximum(X, Y), 0)
        m = np.clip(d / .03, 0, 1)
        seam = np.exp(-(d / .022) ** 2)
        rgb = rgb * (1 + (t - 1) * m - .055 * seam)[..., None]
    save_tex("road", rgb)


# ---------------------------------------------------------------- chart of plain colours
CHART = {
    "white": "FBF5E8", "cream": "F0E2C6", "butter": "F2D592", "blue": "9DB9C9", "blue_deep": "5F87A6", "sage": "A9BC96", "rose": "DDA795", "sand": "E3CFA6",
    "roof_red": "B4604C", "roof_slate": "66717E", "roof_brown": "8C6A52", "roof_green": "567A64", "stone": "DACFBE", "stone_dark": "A39A92", "stone_blue": "8F96A0", "brick": "BB7A5E",
    "oak": "C48A52", "oak_dark": "8E5F3A", "oak_light": "DDAE74", "iron": "343D46", "iron_light": "55616C", "steel": "C3C9CC", "steel_dark": "8E989F", "brass": "D9A441",
    "red": "C9503E", "navy": "2A4C86", "green": "387663", "yellow": "F7BE43", "teal": "3D97A0", "sky": "8CC7E2", "sea": "2F7FA8", "deep": "1F4F80",
    "foam": "F6FBF6", "pink": "F0A0B8", "berry": "C6405E", "lime": "A5C94A", "leaf": "6BA83A", "soil": "6B4A35", "rope": "DEC394", "canvas": "F2E3C2", "kerb": "E6D9C0",
    "bronze": "C08A4A", "copper": "6FA898", "sandpit": "EFD9A4", "snow": "F3F7FF", "hill": "4C8268", "fur": "C9793F", "skin": "E9B892", "dusk": "44566B",
}
COLS, ROWS, LOW, HIGH = 16, 4, .55, 1.15


def make_chart(cell=16):
    """Every colour runs from dark to light. The dark end, for joints and corners, turns cooler."""
    px = np.zeros((ROWS * 64, COLS * cell, 3))
    t = (np.arange(64) + .5) / 64
    for i, h in enumerate(CHART.values()):
        k = (LOW + (HIGH - LOW) * t)[:, None]
        c = hexv(h)[None] * k
        c = c * (1 + np.clip(1 - k, 0, 1) * np.array([-.16, -.02, .16]))
        y, x = i // COLS * 64, i % COLS * cell
        px[y:y + 64, x:x + cell] = c[:, None]
    save_tex("town", px)


NAMES = {n: i for i, n in enumerate(CHART)}


def chart_uv(name, tone):
    i = NAMES[name]
    t = min(max((tone - LOW) / (HIGH - LOW), 0), 1)
    return (i % COLS + .5) / COLS, (i // COLS + (4 + t * 56) / 64) / ROWS


# ---------------------------------------------------------------- builder
LEAVES = ("leaf_lime", "leaf_b", "leaf_a", "leaf_c")                         # from the tips down into the shade
WALL = {"house_cream": "@cream", "house_blue": "@blue", "white": "@white", "shop_blue": "@sage"}
ROOF = {"roof_red": ("@roof_red", "@roof_brown"), "roof_grey": ("@roof_slate", "@roof_green")}


class T(Q):
    """Rounded edges for every plain box and bar, the colours of the town chart, and shading for leaves."""

    def __init__(self, seed=1):
        super().__init__(seed)
        self.shade, self.dim = {}, {}                                        # dim: vertex -> darker, for corners and joints

    def box(self, c, size, m, rz=0, bev=.03, rx=0, ry=0, hide=None):
        self.rbox(c, size, m, max(bev, min(.035, min(size) * .28)), rz, rx, ry, hide)

    light = 0                                                                # bars and boards thinner than this get no bevels

    def rbox(self, c, size, m, bev=.02, rz=0, rx=0, ry=0, hide=None):
        if ry or not self.light or sorted(size)[1] > self.light and sorted(size)[0] > self.light / 3:
            return Q.rbox(self, c, size, m, bev, rz, rx, ry, hide)
        self.slab(c, size, m, "".join(f for f in "FKLRTB" if not hide or f != ("LR", "FK", "BT")[hide[0]][hide[1] > 0]), rz, rx)

    def cyl(self, p0, p1, r0, r1=None, m="steel", n=10, smooth=True):
        r1 = r0 if r1 is None else r1
        if not smooth:
            return super().cyl(p0, p1, r0, r1, m, n, smooth)
        L = (V(p1) - V(p0)).length
        self.rod(p0, p1, r0, m, n, min(.02, r0 * .3, r1 * .3, L * .3), True, r1)

    def block(self, outline, a0, a1, m, width=.04, seg=2, axis='x', xf=None):
        """An outline pulled along an axis, with rounded edges."""
        from osb_street import bevelled
        import bpy
        me = bevelled(outline, a0, a1, width, seg)
        turn = {'x': Matrix.Identity(4), 'y': Matrix(((0, 1, 0, 0), (1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1))),
                'z': Matrix(((0, 1, 0, 0), (0, 0, 1, 0), (1, 0, 0, 0), (0, 0, 0, 1)))}[axis]
        self.solid(me, m, (xf or Matrix.Identity(4)) @ turn)
        bpy.data.meshes.remove(me)

    def merge(self, o, xf):
        v0, f0 = len(self.v), len(self.f)
        super().merge(o, xf)
        R, t, k = xf.to_3x3(), xf.to_translation(), xf.to_scale().x
        for i, q in o.uv.items():
            if q:
                a, b = R @ q[0] / k ** 2, R @ q[2] / k ** 2
                self.uv[f0 + i] = (a, q[1] - a.dot(t), b, q[3] - b.dot(t))
        for mine, theirs in ((self.shade, o.shade), (self.dim, o.dim)):
            mine.update({v0 + i: q for i, q in theirs.items()})

    # -- plants
    def frond(self, b, tip, n, W, m, a=.6, z=1.0, soft=None, arch=.14, fold=.24, plain=False):
        """Broad leaf that is dark where it grows and light at the tip, and moves more towards the tip. Six triangles: the
        plant shader draws both of its faces."""
        b, tip, n = V(b), V(tip), V(n)
        d = tip - b
        L = d.length
        d /= L
        s = d.cross(n)
        s = (s if s.length > 1e-3 else d.orthogonal()).normalized()
        n = s.cross(d).normalized()
        w, o = W / 2, len(self.v)
        mid = lambda t: b + d * L * t + n * L * arch * 4 * t * (1 - t)
        pts = [(0, 0, 0), (.5, 0, 0), (1, 0, 0)] + [(t, sg, k) for sg in (-1, 1) for t, k in ((.22, .84), (.62, .88))]
        if plain:                                                            # four triangles, for hedges
            pts = [(0, 0, 0), (.55, 0, 0), (1, 0, 0), (.48, -1, .92), (.48, 1, .92)]
        self.add([mid(t) + s * sg * w * k + n * w * fold * k for t, sg, k in pts], [[0, 3, 1], [3, 2, 1], [0, 1, 4], [4, 1, 2]] if plain else [[0, 3, 1], [3, 4, 1], [4, 2, 1], [0, 1, 5], [5, 1, 6], [6, 1, 2]], m, True)
        for i, (t, sg, k) in enumerate(pts):
            q = n - s * sg * fold * .7 + s * sg * k * .35 + d * (t - .5) * .5
            self.nv[o + i] = (q.normalized() + V(soft) * 1.1).normalized() if soft else q.normalized()
            self.shade[o + i] = (a + (z - a) * t, .15 + .75 * t)

    def lump(self, c, r, m, seg=9, rings=5, open_=.4, jitter=.05):
        o = len(self.v)
        self.ball(c, r, m, seg, rings, jitter)
        for i in range(o, len(self.v)):
            self.shade[i] = (open_ + .25 * max(0, (self.v[i].z - V(c).z)) / V(r if hasattr(r, "__len__") else (r,) * 3).z, .1)

    def posy(self, c, r, m, up=(0, 0, 1)):
        """Small flower head for places nobody comes very close to: 35 triangles."""
        c, up = V(c), V(up).normalized()
        o = len(self.v)
        self.ball(c, r * .84, m, 5, 2)
        a = up.orthogonal().normalized()
        t, off = up.cross(a), self.r.random() * 6
        for i in range(6):
            th, ph = (0, 0) if i == 0 else (1.0, off + i * 1.2566)
            d = up * math.cos(th) + (a * math.cos(ph) + t * math.sin(ph)) * math.sin(th)
            u = d.orthogonal().normalized()
            w, C, R = d.cross(u), c + d * r * .92, r * .60
            k = len(self.v)
            ring = [u * math.cos(j * 1.2566) + w * math.sin(j * 1.2566) for j in range(5)]
            self.add([C + d * R * .30] + [C + q * R - d * R * .34 for q in ring], [[0, j + 1, (j + 1) % 5 + 1] for j in range(5)], m, True)
            self.nv[k] = d
            for j, q in enumerate(ring):
                self.nv[k + 1 + j] = (d * .5 + q * .8).normalized()
        for i in range(o, len(self.v)):
            self.shade[i] = (.62 + .38 * min(max((self.v[i] - c).dot(up) / r, 0), 1), .3)

    def mound(self, c, rx, ry, h, leaves, heads=0, r=.11, kinds=("hydrangea",), L=.30, rz=0, square=1.0, plain=False):
        """Rounded plant: a dark heart, leaves laid like shingles over it, flowers on top."""
        c = V(c)
        R = Matrix.Rotation(rz, 3, 'Z')
        E = lambda z, a, k: R @ V((math.copysign(abs(math.cos(a)) ** square, math.cos(a)) * math.sqrt(max(0, 1 - z * z)) * rx * k,
                                   math.copysign(abs(math.sin(a)) ** square, math.sin(a)) * math.sqrt(max(0, 1 - z * z)) * ry * k, z * h * k))
        o = len(self.v)
        self.ball((0, 0, 0), 1, "leaf_c", 8, 4)
        for i in range(o, len(self.v)):
            p = self.v[i]
            a = math.atan2(p.y, p.x)
            self.v[i] = c + E(min(1, max(-.3, p.z)), a, .84 if plain else .60)
            self.shade[i] = (.36, .05)
        ga = 2.39996
        off = self.r.random() * 6
        for i in range(leaves):
            z = .97 - .95 * ((i + .5) / leaves) ** .85
            a = off + i * ga + self.r.uniform(-.2, .2)
            p, out = E(z, a, .52), R @ V((math.cos(a), math.sin(a), 0))
            face = (V((p.x / rx ** 2, p.y / ry ** 2, p.z / h ** 2)) + UP * .3).normalized()
            ln = L * self.r.uniform(.8, 1.2)
            d = (out * (.55 + .5 * (1 - z)) + UP * (z * .55 - .30 + self.r.uniform(-.12, .12))).normalized()
            q = c + E(z, a, 1.0) + d * ln * .45
            b = q - d * ln
            v = z + self.r.uniform(-.28, .28)
            k = 0 if v > .72 else 1 if v > .36 else 2 if v > -.05 else 3
            self.frond(b, q, face, ln * self.r.uniform(.64, .78), LEAVES[k], .46 + .25 * z, .80 + .2 * z, (face + UP * .3).normalized(), plain=plain)
        for i in range(heads):
            z = 1 - .72 * ((i + .4) / heads) ** .9
            a = off + 1 + i * ga
            p = c + E(z, a, 1.04)
            self.posy(p, r * self.r.uniform(.86, 1.14), kinds[i % len(kinds)], V((p.x - c.x, p.y - c.y, 0)) * .8 + UP * .6)

    def make(self, name, coll, **kw):
        pick, slots, order = {}, [], []
        for i, k in enumerate(self.m):
            m = self.mats[k]
            if m[0] == "@":
                n, *t = m[1:].split(":")
                pick[i] = (n, math.prod(map(float, t)))
                m = "town_colours"
            if m not in slots:
                slots.append(m)
            order.append(slots.index(m))
        self.m, self.mats = order, slots
        if not any(m.startswith(("leaf", "flower", "hydrangea", "pine", "fern")) for m in slots):
            self.shade = None
        else:
            for k, f in zip(self.m, self.f):
                if self.mats[k].startswith("leaf"):
                    for i in f:
                        self.shade.setdefault(i, (.45, .03))
        ob = super(Q, self).make(name, coll, **kw)
        uv, me = ob.data.uv_layers[0].data, ob.data
        for i, (n, t) in pick.items():
            for l in me.polygons[i].loop_indices:
                uv[l].uv = chart_uv(n, t * self.dim.get(me.loops[l].vertex_index, 1))
        return ob


def turned(b, x, y, z, rz, build, seed=1, s=1):
    """Builds something at the origin and puts it in its place, so that boards keep their grain when they are turned."""
    o = T(b.r.randrange(1 << 20))
    build(o)
    b.merge(o, at(x, y, z, rz, s=s))


# ---------------------------------------------------------------- street
def road(g, c, closed):
    """The road as laid out in osb_level.build(), with a texture that knows where the kerbs are. Shape and height stay."""
    n = 2 * (len(closed) - 1)
    g.m[:n // 2] = [g.mi("town_road")] * (n // 2)
    ob = g.make("Road", c, recalc=False)
    s = [0.0]
    for p, q in zip(closed, closed[1:]):
        s.append(s[-1] + math.hypot(q[0] - p[0], q[1] - p[1]))
    k = round(s[-1] / 16) / s[-1]                                            # a whole number of pictures round the block
    uv = ob.data.uv_layers[0].data
    for p in ob.data.polygons[:n // 2]:
        for l in p.loop_indices:
            i = ob.data.loops[l].vertex_index
            uv[l].uv = (.002 if i % 2 == 0 else .998, s[i // 2] * k)
    return ob


KERB_LINE = ((-.152, -.02, -1, 0), (-.152, .122, -1, .2), (-.118, .170, -.30, .95), (.118, .170, .30, .95), (.152, .122, 1, .2), (.152, -.02, 1, 0))


def kerb_stone(b, p, q, m, low=(0, 0)):
    """One rounded kerb stone from p to q; it wraps the plain kerb of the level, which stays in charge of collision.
    low: how far either end has come down, 1 for flat in the road."""
    p, q = V((*p, -.138 * low[0])), V((*q, -.138 * low[1]))
    d = (q - p).normalized()
    s = V((d.y, -d.x, 0)).normalized()
    o = len(b.v)
    rings, nor = [], []
    for t, k, e in ((p + d * .006, .026, -1), (p + d * .032, 0, 0), (q - d * .032, 0, 0), (q - d * .006, .026, 1)):
        rings.append([t + s * (u - math.copysign(k, u)) + UP * (z - k * (z > .1)) for u, z, a, h in KERB_LINE])
        nor.append([s * a + UP * h + d * e * .8 for u, z, a, h in KERB_LINE])
    b.loft(rings, m, nor, False)
    for i in (*range(o, o + 6), *range(o + 18, o + 24)):
        b.dim[i] = .60


def kerbs(c):
    """Kerb stones over the plain kerbs, manhole covers and drains: nothing here has collision or is higher than 2 cm."""
    import osb_level as L
    b = T(5)
    isl = L.rounded(L.X0 + L.HALF, L.X1 - L.HALF, L.Y0 + L.HALF, L.Y1 - L.HALF, L.RAD - L.HALF)
    import osb_ground as N
    for line in [[(V(p), 0) for p in isl + isl[:1]]] + N.kerb_lines():
        for (p, lp), (q, lq) in zip(line, line[1:]):
            n = max(1, round((q - p).length / 1.45))
            for i in range(n):
                kerb_stone(b, p.lerp(q, i / n), p.lerp(q, (i + 1) / n), "@kerb:%.2f" % b.r.uniform(.92, 1.05), (lp + (lq - lp) * i / n, lp + (lq - lp) * (i + 1) / n))
    for x, y in ((-44, -1.9), (-3, 2.2), (37, -1.8), (69, 2.0), (-28, 55.7), (24, 52.4), (87.9, 20)):
        z, M = .034, at(x, y, 0)
        b.lathe([(.44, z - .02, "@iron_light:.8"), (.44, z, "@iron_light"), (.36, z, "@iron:.8"), (.36, z - .006, "@iron_light:.92"), (0, z - .006, "@iron_light:.92")], 20, M)
        for i in range(12):                                                  # studs in two rings
            a, r = i * math.pi / 4 if i < 8 else i * math.pi / 2 + .39, .25 if i < 8 else .11
            b.rbox((x + r * math.cos(a), y + r * math.sin(a), z), (.10, .055, .014), "@iron_light:1.05", .006, a, hide=(2, -1))
    for x, y in ((-60.0, 3.62), (-24, 3.62), (12, 3.62), (47, 3.62), (-38, -3.62), (30, -3.62), (-46, 50.38), (40, 50.38)):
        b.rbox((x, y, .026), (.92, .42, .024), "@iron:.95", .008, hide=(2, -1))
        for i in range(7):
            b.slab((x - .33 + i * .11, y, .0385), (.045, .28, .002), "@iron:.5", "T")
    b.make("NC_StreetDetail", c)


# ---------------------------------------------------------------- roofs
ROOFS = {"Books": (-29, -13, 9.6, 14, 8.8), "Outfitter": (-8, 9, 9.0, 16, 8.2), "Bakery": (9, 26, 9.8, 14, 9.4), "Boathouse": (31, 48, 9.0, 15, 8.0)}
METAL = "@iron"


def bolt(b, p, n, r=.032, m="@steel_dark"):
    """A dome-headed bolt on a washer."""
    xf = Matrix.Translation(V(p)) @ V(n).to_track_quat('Z', 'Y').to_matrix().to_4x4()
    b.lathe([(r * 1.5, 0, m), (r * 1.35, r * .3, m), (r, r * .34, m), (r * .55, r * .95, m), (0, r * 1.1, m)], 7, xf, 40)


def frame(b, x, y, zr, zbar, span=4.0, stays=True):
    """Heavy round tubes over the swing frame of the level. The yellow sleeve in the middle, which carries the hold, stays bare."""
    for s in (-1, 1):
        Y = y + s * span / 2
        b.soft((x, Y, zr + .085), (.66, .66, .175), .05, "@stone", n=2)
        b.rbox((x, Y, zr + .185), (.36, .36, .035), METAL, .012)
        for u in (-.13, .13):
            for w in (-.13, .13):
                bolt(b, (x + u, Y + w, zr + .20), UP, .022)
        b.tube([(x, Y, zr + .18), (x, Y, zr + .30), (x, Y, zr + .34), (x, Y, zbar - .18)], [.145, .135, .108, .108], METAL, 12, (False, False))
        b.soft((x, Y, zbar - .02), (.27, .25, .36), .055, "@iron_light", n=2)      # head clamp
        for u in (-1, 1):
            for w in (-.10, .06):
                bolt(b, (x + u * .135, Y, zbar + w), (u, 0, 0), .026)
        if stays:
            b.tube([(x - .9, Y, zr + .1), (x, Y, zbar - .7)], .052, METAL, 8)
            b.soft((x - .9, Y, zr + .055), (.30, .30, .115), .04, "@stone", n=1)
        a, e = V((x, Y - s * .06, zbar - .62)), V((x, Y - s * .56, zbar - .04))     # knee, well away from the hold
        b.tube([a, e], .042, METAL, 8)
        for t0, t1 in ((.84, span / 2 - .1), (span / 2 + .1, span / 2 + .33)):      # the bar on both sides of the sleeve
            b.tube([(x, y + s * t0, zbar), (x, y + s * t1, zbar)], .078, METAL, 12, (False, True))
        b.lathe([(0, 0, METAL), (.095, 0, METAL), (.108, .015, METAL), (.108, .055, METAL), (.095, .07, METAL), (0, .07, METAL)], 14,
                Matrix.Translation((x, y + s * .80 - .035, zbar)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))


def alley_bar(b, x0, x1, y, zbar, z0, z1, g0, g1):
    for x, z in ((x0, z0), (x1, z1)):
        b.tube([(x, y, z - .05), (x, y, zbar + .02)], .108, METAL, 12, (False, False))
        b.soft((x, y, zbar), (.25, .27, .34), .055, "@iron_light", n=2)
        for w in (-1, 1):
            bolt(b, (x, y + w * .135, zbar + .05), (0, w, 0), .026)
        s = 1 if x == x0 else -1
        b.tube([(x + s * .05, y, zbar - .55), (x + s * .50, y, zbar - .03)], .036, METAL, 8)
    for a, e in ((x0, g0), (g1, x1)):
        b.tube([(a, y, zbar), (e, y, zbar)], .064, METAL, 12, (False, False))
    for x in (g0, g1):
        b.lathe([(0, 0, METAL), (.088, 0, METAL), (.10, .015, METAL), (.10, .055, METAL), (.088, .07, METAL), (0, .07, METAL)], 14,
                Matrix.Translation((x - .035, y, zbar)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))


def pergola(b, zr):
    """Outfitter roof: chunky cedar round the plain beams; the underside of the four rafters stays where the hands go."""
    for x in (-5.5, -2.2, 1.1, 4.4):
        b.rbox((x, 13, 11.545), (.24, 5.9, .31), "cedar", .055)
    for y in (10.8, 15.2):
        for s in (-1, 1):                                                    # double beams on both sides of the posts
            b.rbox((-.55, y + s * .125, 11.27), (11.6, .10, .27), "cedar", .03)
        for x in (-5.6, -.55, 4.5):
            b.rbox((x, y, 9.80), (.27, .27, 3.12), "cedar", .055)
            b.rbox((x, y, zr + .20), (.33, .33, .36), METAL, .03)
            b.soft((x, y, zr + .05), (.56, .56, .11), .035, "@stone", n=1)
            for s in (-1, 1):
                bolt(b, (x, y + s * .178, 11.27), (0, s, 0), .034)
                bolt(b, (x, y + s * .168, zr + .24), (0, s, 0), .026)
            for s in ((1,) if x == -5.6 else (-1,) if x == 4.5 else (-1, 1)):     # braces along the beam
                b.rbox((x + s * .42, y, 10.80), (.13, .13, 1.08), "cedar", .03, 0, 0, s * .76)
    for x in () if SWING else (-2.2, 4.4):                                   # ends of the grip plates
        for s in (-1, 1):
            b.rbox((x, 13 + s * .79, 11.40), (.27, .07, .16), METAL, .02)


def cooler(b, x, y, z, s):
    """Rounded air conditioner over the plain one."""
    W, D, H = 1.56 * s, 1.16 * s, 1.0 * s
    for u in (-1, 1):
        b.rbox((x + u * W * .32, y, z + .05 * s), (.16, D * .96, .12), "@iron", .02)
    b.soft((x, y, z + .56 * s), (W, D, H), .11 * s, "@steel", n=2)
    b.rbox((x, y, z + (.56 + .5) * s), (W * .97, D * .96, .05), "@steel_dark", .02)
    M = at(x, y, z + 1.08 * s, s=s)
    b.lathe([(.50, 0, "@iron"), (.50, .07, "@iron"), (.455, .085, "@iron"), (.42, .07, "@iron:.6"), (.42, .01, "@iron:.55"), (0, .01, "@iron:.55")], 20, M)
    for i in range(5):                                                       # fan and its guard
        a = i * 1.2566
        b.rbox((x + .22 * s * math.cos(a), y + .22 * s * math.sin(a), z + 1.115 * s), (.34 * s, .15 * s, .02), "@steel_dark", .008, a, .35)
    b.lathe([(.09, .01, "@iron_light"), (.09, .07, "@iron_light"), (0, .085, "@iron_light")], 10, M)
    for r in (.17, .30):
        b.ring((x, y, z + 1.165 * s), UP, r * s, .009, "@iron_light", 16, 4)
    b.rbox((x, y - D / 2 - .004, z + .54 * s), (W * .80, .03, H * .66), "@iron:.8", .012)
    for i in range(6):
        b.rbox((x, y - D / 2 - .03, z + (.29 + .10 * i) * s), (W * .76, .05, .045 * s), "@steel", .012, 0, -.5)


def caps(b, name):
    """Thick rounded coping on the parapets. Its outer faces and its top are those of the thin one, so the edge stays."""
    x0, x1, y0, depth, h = ROOFS[name]
    y1, z0, z1 = y0 + depth, h + .43, h + .637
    zc, t = (z0 + z1) / 2, z1 - z0
    n = round((x1 - x0) / 2.1)
    L = (x1 - x0 + .15) / n
    for ya, yb in ((y0 - .064, y0 + .40), (y1 - .40, y1 + .064)):
        for i in range(n):
            b.rbox((x0 - .075 + L * (i + .5), (ya + yb) / 2, zc), (L - .006, yb - ya, t), "@stone:%.2f" % b.r.uniform(1.0, 1.07), .05)
    n = round((depth - .8) / 2.1)
    L = (depth - .8) / n
    for xa, xb in ((x0 - .064, x0 + .40), (x1 - .40, x1 + .064)):
        for i in range(n):
            b.rbox(((xa + xb) / 2, y0 + .40 + L * (i + .5), zc), (xb - xa, L - .006, t), "@stone:%.2f" % b.r.uniform(1.0, 1.07), .05)
    # a rounded skirting where the slabs meet the wall
    zr = h + .04
    for ya in (y0 + .33, y1 - .33):
        b.rbox(((x0 + x1) / 2, ya, zr + .05), (x1 - x0 - .6, .09, .12), "@stone:.93", .03)
    for xa in (x0 + .33, x1 - .33):
        b.rbox((xa, (y0 + y1) / 2, zr + .05), (.09, depth - .8, .12), "@stone:.93", .03)


def skylight(b, x, y, z, w=2.2, d=1.5):
    b.rbox((x, y, z + .13), (w, d, .26), "@stone", .05)
    for i in (-1, 1):
        b.rbox((x + i * (w / 2 - .09), y, z + .29), (.12, d - .1, .09), METAL, .025)
        b.rbox((x, y + i * (d / 2 - .09), z + .29), (w - .1, .12, .09), METAL, .025)
    b.rbox((x, y, z + .29), (.07, d - .2, .08), METAL, .02)
    b.rbox((x, y, z + .27), (w - .24, d - .24, .05), "glass_dark", .012)


def vent(b, x, y, z, s=1.0):
    m = "@steel"
    b.lathe([(.24, 0, "@stone"), (.24, .07, "@stone"), (.20, .10, "@stone"), (.13, .10, m), (.13, .52, m), (.28, .56, m), (.28, .60, m), (.16, .74, m), (0, .78, m)], 14, at(x, y, z, s=s))


def box_planter(b, g, x, y, z, w, d, rz=0, kinds=("hydrangea",), heads=7):
    """Cedar planter with rounded boards, iron-free and chunky, and a full bed."""
    def build(o):
        o.rbox((0, 0, .27), (w - .08, d - .08, .46), "@soil", .02)
        for s in (-1, 1):
            for i in range(2):
                o.rbox((0, s * (d / 2 - .04), .15 + i * .225), (w - .10, .08, .215), "cedar", .028)
                o.rbox((s * (w / 2 - .04), 0, .15 + i * .225), (.08, d - .10, .215), "cedar", .028)
            for t in (-1, 1):
                o.rbox((s * (w / 2 - .055), t * (d / 2 - .055), .245), (.13, .13, .49), "cedar", .032)
            o.rbox((0, s * (d / 2 - .04), .505), (w + .08, .15, .075), "cedar", .028)
            o.rbox((s * (w / 2 - .04), 0, .505), (.15, d - .20, .075), "cedar", .028)
    turned(b, x, y, z, rz, build)
    g.mound((x, y, z + .46), w * .53, d * .60, .46, round(26 * w), heads, .145, kinds, .34, rz, .6)


def parasol(b, x, y, z, r=1.45, h=2.45, m="@yellow"):
    """Eight-sided canvas that sags a little between its ribs."""
    b.lathe([(.30, 0, METAL), (.30, .05, METAL), (.05, .09, METAL), (.05, .30, METAL), (0, .30, METAL)], 14, at(x, y, z))
    b.tube([(x, y, z + .08), (x, y, z + h)], .035, "@oak", 8)
    n, rows = 24, ((0, .0), (.33, .14), (.68, .30), (1, .50))
    rings, nor = [], []
    for k, dz in rows:
        R, N = [], []
        for i in range(n):
            a = 2 * math.pi * i / n
            q = math.cos(math.pi / 8) / math.cos((a % (math.pi / 4)) - math.pi / 8)
            sag = .035 * k * (i % 3 != 0)
            R.append((x + k * r * q * math.cos(a), y + k * r * q * math.sin(a), z + h - dz - sag))
            N.append((math.cos(a) * .42, math.sin(a) * .42, 1))
        rings.append(R); nor.append(N)
    b.loft(rings[1:], m, nor[1:])
    b.lathe([(r * .335, h - .145, m), (.02, h, m), (.02, h + .05, "@oak"), (.045, h + .09, "@oak"), (0, h + .14, "@oak")], n, at(x, y, z))
    lip = [[(p[0], p[1], p[2] - .13 - .03 * (i % 3 != 0)) for i, p in enumerate(rings[-1])]]
    out = [[(q[0], q[1], .1) for q in nor[-1]]]
    b.loft([rings[-1]] + lip, m + ":.93", out * 2)
    b.loft([[(p[0], p[1], p[2] - .012) for p in q] for q in rings], m + ":.80", [[(-a, -c, -e) for a, c, e in q] for q in nor])


def seat(b, x, y, z, a):
    """Low wooden chair with a yellow cushion."""
    def build(o):
        for u in (-.24, .24):
            o.rbox((u, -.22, .22), (.075, .075, .44), "@oak", .02)
            o.rbox((u, .24, .44), (.075, .075, .88), "@oak", .02, 0, -.10)
        o.rbox((0, 0, .42), (.58, .56, .07), "@oak", .025)
        o.soft((0, -.01, .49), (.50, .50, .09), .04, "@yellow", n=1)
        for i in range(2):
            o.rbox((0, .27 + i * .02, .66 + i * .17), (.50, .045, .11), "@oak_light", .018, 0, -.10)
    turned(b, x, y, z, a, build)


def lounger_solid(k, x, y, z, a):
    """What stops the player at a deck chair: low at the feet, up along the back."""
    closed(k, [(-.68, 0), (.74, 0), (.74, .94), (.60, .94), (.36, .52), (.08, .29), (-.68, .24)], -.35, .35, at(x, y, z, a + math.pi / 2))


def roofs(c):
    """Everything that dresses the roofs. It wraps the plain frames, beams and boxes of RooftopRoute, which keep the holds and
    the collision, and adds furniture only behind y 17.5, off the line people swing and run along. The furniture is solid in
    COL_RoofThings: plain low shapes to stand on. Not the parasol, a thin pole and cloth over the head, not the flowers and not the small vents."""
    b, g, k = T(31), T(33), T(34)
    b.light = .105
    for n in ROOFS:
        caps(b, n)
    zr = {"books": 8.84, "out": 8.24, "bake": 9.44, "boat": 8.04, "cafe": 7.84}
    if not SWING:
        frame(b, 13, 12.4, zr["bake"], 12.5)
        frame(b, 21, 11.6, zr["bake"], 12.5)
        frame(b, 36.5, 10.6, zr["boat"], 11.0)
        alley_bar(b, -13.3, -7.7, 12.6, 11.6, 8.9, 8.3, -11.1, -9.9)
        alley_bar(b, 25.7, 31.3, 11, 11.7, 9.4, 8.0, 27.9, 29.1)
    pergola(b, zr["out"])
    for x, y, z, s in ((6.6, 20, "out", 1), (-5, 21, "out", 1.2), (22, 19.5, "bake", 1.3), (-24, 19, "books", 1.2), (43, 19, "boat", 1.2), (-40, 19, "cafe", 1.2)):
        cooler(b, x, y, zr[z], s)
    if not SWING:
        # boat hoist: round yellow arm with a sheave at its end; the grip bar below it stays bare
        for p, s in (((44.5, 11.5, 9.62), (.42, .42, 3.2)), ((44.5, 11.5, 11.42), (.27, .27, .95)), ((44.5, 7.2, 10.9), (.33, 9.5, .37))):
            b.soft(p, s, .085, "@yellow", n=2)
        b.soft((44.5, 11.5, 10.9), (.50, .62, .50), .07, METAL, n=2)
        b.soft((44.5, 11.5, 8.14), (.80, .80, .20), .06, "@stone", n=2)
        for s in (-1, 1):
            for u in (-.18, .18):
                bolt(b, (44.5 + s * .25, 11.5 + u, 11.0), (s, 0, 0), .036)
            b.rbox((44.5 + s * .10, 4.4, 10.66), (.04, .34, .34), METAL, .015)
        b.lathe([(0, -.05, METAL), (.15, -.05, METAL), (.12, 0, METAL), (.15, .05, METAL), (0, .05, METAL)], 16, at(44.5, 4.4, 10.60, 0, 0, math.pi / 2))
        b.soft((44.5, 4.4, 8.30), (.15, .20, .16), .05, METAL, n=2)
        for s in (-1, 1):
            b.lathe([(0, 0, METAL), (.09, 0, METAL), (.105, .015, METAL), (.105, .05, METAL), (.09, .065, METAL), (0, .065, METAL)], 14,
                    Matrix.Translation((44.5, 4.4 + s * .58 - .032, 8.2)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
        # brackets behind the yellow bars on the cornices
        for x, y, z in ((-37, 8.55, 7.75), (-21, 9.15, 8.75), (1, 8.55, 8.15), (17.5, 9.35, 9.35), (40, 8.55, 7.95), (-37, 24.4, 7.6), (0, 25.4, 8.1), (40, 24.4, 7.9), (-37, 24.35, 4.2), (0, 25.35, 4.2), (40, 24.35, 4.2)):
            for s in (-.72, .72):
                b.rbox((x + s, y + (.07 if y < 12 else -.07), z), (.10, .22 if z != 4.2 else .36, .18), METAL, .025)
    # furniture along the back
    zo, zb, zk, zh, zc = zr["out"], zr["bake"], zr["books"], zr["boat"], zr["cafe"]
    parasol(b, 1.0, 20.6, zo)
    b.lathe([(.26, 0, METAL), (.26, .04, METAL), (.05, .07, METAL), (.05, .68, METAL), (.52, .70, "@oak"), (.55, .73, "@oak"), (.52, .76, "@oak"), (0, .76, "@oak")], 18, at(1.0, 20.6, zo))
    k.lathe([(0, 0, "@oak"), (.53, 0, "@oak"), (.53, .76, "@oak"), (0, .76, "@oak")], 10, at(1.0, 20.6, zo), 30)
    for a in (.5, 2.3, 4.2):
        p = (1.0 + 1.05 * math.cos(a), 20.6 + 1.05 * math.sin(a), zo, a - math.pi / 2)
        seat(b, *p)
        closed(k, [(-.28, 0), (.28, 0), (.28, .53), (-.28, .53)], -.28, .26, at(*p))
        closed(k, [(-.28, .50), (.28, .50), (.28, .89), (-.28, .89)], .22, .34, at(*p))
    for x, y, z, w, d, rz, kinds in ((-6.6, 18.3, zo, 1.7, .75, math.pi / 2, ("hydrangea",)), (4.0, 24.0, zo, 2.2, .75, 0, ("hydrangea", "flower_white")), (-2.0, 24.0, zo, 2.2, .75, 0, ("hydrangea",)),
                                      (11.2, 22.7, zb, 2.2, .75, 0, ("flower_yellow", "flower_white")), (24.9, 21.6, zb, 1.7, .75, math.pi / 2, ("hydrangea",)), (-15.0, 22.5, zk, 2.2, .75, 0, ("hydrangea",)),
                                      (-27.8, 21.0, zk, 1.8, .75, math.pi / 2, ("flower_white", "hydrangea")), (33.5, 23.0, zh, 2.2, .75, 0, ("hydrangea",)), (46.9, 21.6, zh, 1.7, .75, math.pi / 2, ("flower_yellow",)),
                                      (-34, 22.9, zc, 2.2, .75, 0, ("hydrangea",)), (-31.0, 22.9, zc, 1.8, .75, 0, ("hydrangea", "flower_white"))):
        box_planter(b, g, x, y, z, w, d, rz, kinds, 7)
        k.hull((x, y, z + .27), (d + .07, w + .08, .54) if rz else (w + .08, d + .07, .54))
    for x, y, z in ((-19.5, 20.6, zk), (15.6, 20.4, zb), (37.2, 20.4, zh), (-44, 21.5, zc)):
        skylight(b, x, y, z)
        e = .35 if x == -44 else 0                                           # room at the edge of the café's roof for who climbs up there
        k.hull((x + e / 2, y, z + .165), (2.2 - e, 1.5, .33))
    for x, y, z, s in ((-16.6, 19.4, zk, 1), (-26.6, 22.7, zk, .8), (18.6, 21.9, zb, 1), (19.3, 22.4, zb, .75), (40.2, 22.6, zh, 1), (-37.0, 21.5, zc, .9), (7.9, 22.6, zo, .9)):
        vent(b, x, y, z, s)
        if s >= .9:                                                          # the small ones would close off a corner
            k.lathe([(0, 0, "@steel"), (.24, 0, "@steel"), (.24, .66, "@steel"), (.14, .77, "@steel"), (0, .77, "@steel")], 8, at(x, y, z, s=s), 30)
    # deck chairs on the boathouse
    for x, a in ((34.0, -.25), (35.5, .15)):
        def lounger(o):
            for u in (-.31, .31):
                o.rbox((u, 0, .27), (.07, 1.35, .07), "@oak", .02, 0, .16)
                o.rbox((u, .25, .32), (.07, .07, .60), "@oak", .02, 0, -.5)
            pts = [(-.62, .20), (-.25, .19), (.10, .25), (.42, .52), (.68, .90)]
            for m, dz, n in (("@canvas", .012, 1), ("@canvas:.8", 0, -1)):
                o.loft([[(u, y, z + dz) for u in (-.27, .27)] for y, z in pts], m, [[(0, -.5 * n, n)] * 2] * 5, False)
            o.rbox((0, .69, .92), (.66, .07, .07), "@oak", .02)
        turned(b, x, 18.6, zh, a, lounger)
        lounger_solid(k, x, 18.6, zh, a)
    b.make("NC_RoofThings", c)
    k.make("COL_RoofThings", c)
    g.make("NC_RoofPlants", c)


# ---------------------------------------------------------------- homes
def shingles(b, O, A, D, la, ld, m, step=.54, width=.88, thick=.065):
    """Rows of thick rounded shingles. O: a corner on the ridge, A: along the ridge, D: down the slope."""
    O, A, D = V(O), V(A).normalized(), V(D).normalized()
    N = A.cross(D).normalized()
    N = -N if N.z < 0 else N
    rows = max(1, round(ld / step))
    step = ld / rows
    p = lambda a, s, h: O + A * a + D * s + N * h
    b.quad([p(0, 0, .004), p(la, 0, .004), p(la, ld, .004), p(0, ld, .004)], N, m + ":.62")
    for r in range(rows):
        n = max(2, round(la / width))
        cuts = [0] + [la * (i + (.5 if r % 2 else 1)) / n + b.r.uniform(-.05, .05) for i in range(n if r % 2 else n - 1)] + [la]
        s0, s1 = r * step - (.03 if r else 0), (r + 1) * step + .035
        for a, e in zip(cuts, cuts[1:]):
            a, e, low = a + .010, e - .010, s1 + b.r.uniform(-.018, .018)
            t = "%s:%.2f" % (m, b.r.uniform(.90, 1.08))
            o = len(b.v)
            b.quad([p(a, s0, .012), p(e, s0, .012), p(e, low - .05, thick), p(a, low - .05, thick)], N, t)
            b.quad([p(a, low - .05, thick), p(e, low - .05, thick), p(e, low, .012), p(a, low, .012)], [N, N, D * .9 + N * .4, D * .9 + N * .4], t)
            b.dim[o] = b.dim[o + 1] = .80
            b.dim[o + 6] = b.dim[o + 7] = .74
            for u, end in ((a, a == .010), (e, e == la - .010)):               # at a gable you would look in under them
                if end:
                    side = [p(u, s0, -.012), p(u, s0, .012), p(u, low - .05, thick), p(u, low, .012), p(u, low, -.012)]
                    b.quad(side, A if u == e else -A, t + ":.8")


def siding(b, O, U, N, z0, z1, half, m, step=.27):
    """Lapped boards on a wall. half(z): half the width of the wall at that height, so it also fills a gable."""
    O, U, N = V(O), V(U), V(N)
    rows = max(1, round((z1 - z0) / step))
    h = (z1 - z0) / rows
    for r in range(rows):
        a, e = z0 + r * h, z0 + (r + 1) * h
        w0, w1 = half(a), half(e)
        if w0 < .12:
            break
        p = lambda u, z, k: O + U * u + UP * z + N * k
        t = "%s:%.2f" % (m, b.r.uniform(.965, 1.03))
        o = len(b.v)
        wm = half(a + .035)
        b.quad([p(-wm, a + .035, .042), p(wm, a + .035, .042), p(w1, e, .014), p(-w1, e, .014)], (N + UP * .10).normalized(), t)
        b.quad([p(-w0, a - .006, .010), p(w0, a - .006, .010), p(wm, a + .035, .042), p(-wm, a + .035, .042)], [N - UP * 1.1, N - UP * 1.1, N, N], t)
        b.dim[o + 2] = b.dim[o + 3] = .90
        b.dim[o + 4] = b.dim[o + 5] = .74


def gable(b, half, rise, y0, y1, z, m, trim="@white", ends=(1, 1), board=.30, step=.54, over=.10, xf=None):
    """Shingled saddle roof with its ridge along y over the plain prism of the same size, with thick edge boards."""
    o = T(b.r.randrange(1 << 20))
    ang, L = math.atan2(rise, half), math.hypot(rise, half)
    low = .01 + rise / half * (over * .3 + .065)                               # the boards end below the shingles, or they come up between them
    for s in (-1, 1):
        D = V((s * half, 0, -rise)) / L
        shingles(o, (0, y0 - .06, z + rise), (0, 1, 0), D, y1 - y0 + .12, L + over, m, step)
        o.rbox((s * (half + over * .3), (y0 + y1) / 2, z - .10 - low / 2), (.13, y1 - y0 + .06, .22 - low), trim, .035)      # board along the eaves
        for on, y in ((ends[0], y0), (ends[1], y1)):
            if on:
                c = V((s * half / 2, y, z + rise / 2 - (board / 2 + .007) * L / half))      # clear of the shingles, or it shines through from afar
                o.rbox(c, (L + .16, .13, board), trim, .035, 0, 0, s * ang)
    n = max(3, round((y1 - y0) / .85))
    for i in range(n):                                                       # ridge tiles
        y = y0 - .05 + (y1 - y0 + .10) * (i + .5) / n
        e = (y1 - y0 + .10) / n / 2 - .01
        o.loft([[(u, yy, z + rise + v) for u, v in ((-.17, -.13), (-.10, .03), (0, .085), (.10, .03), (.17, -.13))] for yy in (y - e, y + e)], m + ":%.2f" % o.r.uniform(.92, 1.05),
               [[(-1, 0, .5), (-.7, 0, .9), (0, 0, 1), (.7, 0, .9), (1, 0, .5)]] * 2, False)
    b.merge(o, xf or Matrix.Identity(4))


def shade_window(b, x, y, z, w, h, glass, sy, sill=True):
    """White frame with rounded edges round a dark pane, in a wall that faces sy along y."""
    t = .11
    for s in (-1, 1):
        b.rbox((x + s * (w / 2 + t / 2 - .02), y + sy * .075, z), (t, .13, h + .10), "@white", .028, hide=(1, -sy))
    b.rbox((x, y + sy * .085, z + h / 2 + .055), (w + .34, .17, .13), "@white", .032, hide=(1, -sy))
    b.rbox((x, y + sy * .075, z - h / 2 - .03), (w, .13, .08), "@white", .02, hide=(1, -sy))
    if sill:
        b.rbox((x, y + sy * .12, z - h / 2 - .10), (w + .36, .26, .10), "@white", .034, hide=(1, -sy))
    b.quad([(x - w / 2, y + sy * .085, z - h / 2), (x + w / 2, y + sy * .085, z - h / 2), (x + w / 2, y + sy * .085, z + h / 2), (x - w / 2, y + sy * .085, z + h / 2)], (0, sy, 0), glass)
    b.rbox((x, y + sy * .10, z), (.065, .07, h), "@white", .018, hide=(1, -sy))
    b.rbox((x, y + sy * .10, z + h * .12), (w, .07, .065), "@white", .018, hide=(1, -sy))


def home(b, x, y, z, w, d, h, wall, roof):
    """A gabled home. The solid parts in b have the place and size they always had; the boards, shingles, trim and flowers
    that make it look like a home go into two objects without collision, see homes_done(). Returns the top of the chimney."""
    if not hasattr(b, "trim"):
        b.trim, b.green, b.tops = T(51), T(52), T(53)
        b.trim.light = .115
    t, g = b.trim, b.green
    seed = int(abs(x) * 7 + abs(y))
    wm, rm = WALL.get(wall, "@cream"), ROOF[roof][seed % 5 == 0]
    door, shut = ("@berry", "@navy", "@green", "@yellow")[seed % 4], ("@navy", "@green", "@roof_red", "@blue_deep")[seed % 4]
    if wm == "@blue":
        shut = "@white:.93"
    rise, half, top = w * .36 + .1, w / 2 + .4, z + h + w * .36
    # --- the plain parts, which are also what stops the player
    b.box((x, y, z + h / 2 - 1), (w, d, h + 2), wm + ":.92", 0, .05)
    b.prism([(x - half, z + h - .1), (x + half, z + h - .1), (x, top)], y - d / 2 - .4, y + d / 2 + .4, "@white:.86", 'y')
    b.box((x, y, z + .15), (w + .16, d + .16, .5), "@stone_dark", 0, .04)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((x + sx * w / 2, y + sy * d / 2, z + h / 2), (.22, .22, h - .1), "@white", 0, .05)
            b.box((x + sx * (w / 4 + .2), y + sy * (d / 2 + .42), z + h + w * .18 - .05 - .125 / math.cos(math.atan2(rise, half))), ((w / 2 + .4) / math.cos(math.atan2(rise, half)), .10, .24), "@white", 0, .02, 0, sx * math.atan2(rise, half))
        for m, faces in (("@white:.9", "FKB" + "RL"[sx > 0]), (rm + ":.62", "T" + "LR"[sx > 0])):            # gutter; its top is seen between the shingles
            b.slab((x + sx * (w / 2 + .36), y, z + h - .13), (.14, d + .84, .14), m, faces)
    for sy in (-1, 1):
        yf = y + sy * d / 2
        for i in (-1, 1):
            wx = x + i * w * .30
            b.box((wx, yf + sy * .04, z + h * .50), (1.42, .12, 1.62), "@white:.9", 0, .02)
            for s in (-1, 1):
                b.box((wx + s * .93, yf + sy * .05, z + h * .50), (.36, .09, 1.56), shut, 0, .02)
            b.box((wx, yf + sy * .24, z + h * .50 - .98), (1.5, .36, .26), "@oak", 0, .05)
        b.box((x, yf + sy * .04, z + 1.30), (1.24, .14, 2.34), "@white", 0, .03)
        b.box((x, yf + sy * .10, z + 1.26), (1.0, .10, 2.16), door, 0, .03)
        b.box((x, yf + sy * .62, z + .10), (2.5, 1.2, .24), "@oak", 0, .04)
        for s in (-1.08, 1.08):
            b.box((x + s, yf + sy * 1.08, z + 1.35), (.14, .14, 2.4), "@white", 0, .035)
        b.prism([(x - 1.45, z + 2.55), (x + 1.45, z + 2.55), (x, z + 3.20)], *sorted((yf, yf + sy * 1.35)), "@white:.86", 'y')
    cx, cy, ct = x + w * .24, y + d * .16, z + h + w * .36 + .5
    b.box((cx, cy, (z + h + ct) / 2), (.7, .7, ct - z - h), "brick", 0, .04)
    b.box((cx, cy, ct), (.86, .86, .16), "@stone", 0, .05)
    b.cyl((cx, cy, ct), (cx, cy, ct + .3), .16, None, "@iron:.7", 10)
    for sx in (-1, 1):
        for i in (-1, 1):
            b.box((x + sx * (w / 2 + .04), y + i * d * .24, z + h * .50), (.14, 1.2, 1.4), "@white", 0, .03)
            b.box((x + sx * (w / 2 + .10), y + i * d * .24, z + h * .50), (.08, .96, 1.16), "@white", 0, .01)

    # --- what it looks like
    slope = rise / half
    hw = lambda q: max(0, (h + w * .36 - q) / slope - .06)
    for sy in (-1, 1):
        siding(t, (x, y + sy * d / 2, z), (1, 0, 0), (0, sy, 0), .40, h - .12, lambda q: w / 2, wm)
        siding(t, (x, y + sy * (d / 2 + .40), z), (1, 0, 0), (0, sy, 0), h - .02, h + w * .36 - .12, hw, wm)
        t.rbox((x, y + sy * (d / 2 + .43), z + h - .07), (2 * half - .3, .12, .16), "@white", .035)
    for sx in (-1, 1):
        siding(t, (x + sx * w / 2, y, z), (0, 1, 0), (sx, 0, 0), .40, h - .06, lambda q: d / 2, wm)
    gable(t, half, rise, y - d / 2 - .4, y + d / 2 + .4, z + h - .1, rm, board=.36, xf=at(x, 0, 0))
    n = round((2 * w + 2 * d) / .95)                                         # foundation of round-edged stones
    for sy in (-1, 1):
        for (ax, L, along) in ((d / 2 + .08, w + .2, 0), (w / 2 + .08, d + .2, 1)):
            k = round(L / 1.7)
            for i in range(k):
                u = -L / 2 + L * (i + .5) / k
                pos = (x + u, y + sy * ax) if not along else (x + sy * ax, y + u)
                if not along and abs(u) < 1.1:
                    continue
                t.slab((*pos, z + .13), (L / k - .02, .14, .56) if not along else (.14, L / k - .02, .56), "@stone_dark:%.2f" % t.r.uniform(.94, 1.12), "LRT" + ("FK", "LR")[along][sy > 0] if not along else "FKT" + "LR"[sy > 0])
    for sy in (-1, 1):
        yf = y + sy * d / 2
        for i in (-1, 1):
            wx = x + i * w * .30
            shade_window(t, wx, yf + sy * .04, z + h * .50, 1.10, 1.34, _pane(wx, yf, z), sy)
            for s in (-1, 1):                                                # shutters with slats
                X, Y = wx + s * .93, yf + sy * .115
                t.rbox((X, Y - sy * .02, z + h * .50), (.38, .07, 1.60), shut, .025, hide=(1, -sy))
                for q in (-.37, .37):
                    for v in range(4):
                        a = z + h * .50 + q + (v - 1.5) * .15
                        t.quad([(X - .125, Y + sy * .022, a - .06), (X + .125, Y + sy * .022, a - .06), (X + .125, Y + sy * .034, a + .05), (X - .125, Y + sy * .034, a + .05)], (0, sy, .5), shut + ":.84")
            t.rbox((wx, yf + sy * .24, z + h * .50 - .87), (1.58, .44, .07), "@oak_light", .025)
            g.mound((wx, yf + sy * .25, z + h * .50 - .88), .80, .25, .27, 13, 5, .10, _bed(seed, i), .29, 0, .7)
        # gable: round window, tie beam and king post
        zg, yo = z + h + w * .13, y + sy * (d / 2 + .42)
        t.lathe([(w * .070, 0, "@white"), (w * .070, .10, "@white"), (w * .062, .13, "@white"), (w * .050, .10, "@white")], 20, Matrix.Translation((x, yo, zg)) @ Matrix.Rotation(-sy * math.pi / 2, 4, 'X'))
        r, k = w * .052, 16
        t.quad([(x + r * math.cos(2 * math.pi * j / k), yo + sy * .09, zg + r * math.sin(2 * math.pi * j / k)) for j in range(k)], (0, sy, 0), _pane(x, yf, zg))
        for a, e in (((.05, 2 * r), 0), ((2 * r, .05), 1)):
            t.rbox((x, yo + sy * .095, zg), (a[0], .05, a[1]), "@white", .014)
        ph = rise * .30
        t.rbox((x, yo + sy * .03, top - ph - .05), ((ph - .05) / slope * 2, .12, .15), "@white", .035)
        t.rbox((x, yo + sy * .03, top - ph * .5 - .08), (.15, .11, ph), "@white", .035)
        # porch
        gable(t, 1.45, .65, *sorted((yf, yf + sy * 1.35)), z + 2.55, rm, ends=(sy < 0, sy > 0), board=.24, step=.40, over=.08, xf=at(x, 0, 0))
        siding(t, (x, yf + sy * 1.26, z), (1, 0, 0), (0, sy, 0), 2.56, 3.10, lambda q: max(0, (3.13 - q) / .45), wm)
        t.rbox((x, yf + sy * 1.08, z + 2.49), (2.62, .20, .17), "@white", .04)
        for s in (-1.08, 1.08):
            for zz, q, e in ((.33, .23, .24), (2.32, .22, .12)):
                t.rbox((x + s, yf + sy * 1.08, z + zz), (q, q, e), "@white", .04)
            t.rbox((x + s, yf + sy * .60, z + .92), (.09, .84, .08), "@white", .025)      # little side rails
            for k in range(4):
                t.slab((x + s, yf + sy * (.27 + k * .20), z + .56), (.045, .045, .66), "@white:.97", "FKLR")
        for k in range(6):                                                   # boards of the porch, and one step
            t.slab((x - 1.05 + k * .42, yf + sy * .64, z + .225), (.405, 1.24, .05), "@oak:%.2f" % t.r.uniform(.90, 1.08), "FKLRT")
        t.rbox((x, yf + sy * 1.42, z + .05), (1.7, .42, .14), "@stone", .04)
        # door: four panels, a pane, a knob and a lamp
        for u in (-.23, .23):
            t.rbox((x + u, yf + sy * .155, z + .72), (.33, .035, .72), door + ":1.08", .014)
        t.rbox((x, yf + sy * .155, z + 1.68), (.72, .05, .80), "@white", .018)
        t.quad([(x + u, yf + sy * .183, z + 1.68 + v) for u, v in ((-.29, -.33), (.29, -.33), (.29, .33), (-.29, .33))], (0, sy, 0), _pane(x, yf, z + 1.68))
        t.rbox((x, yf + sy * .188, z + 1.68), (.045, .03, .66), "@white", .010)
        t.ball((x + .40, yf + sy * .20, z + 1.18), .055, "@brass", 8, 6)
        t.rbox((x, yf + sy * .72, z + 2.53), (.20, .20, .05), METAL, .015)
        t.lathe([(0, 0, "lamp_glow"), (.075, .02, "lamp_glow"), (.085, .12, "lamp_glow"), (.05, .17, "lamp_glow")], 10, at(x, yf + sy * .72, z + 2.35))
        t.rbox((x, yf + sy * .80, z + .265), (.86, .46, .03), "@rope:.9", .012)        # door mat
        for s in (-1, 1):                                                    # shrubs at the foot of the wall
            if (seed + s) % 3 or sy < 0:
                g.mound((x + s * w * .335, yf + sy * .46, z + .16), .72, .40, .62, 26, 4, .13, _bed(seed + 1, s), .38)
    for sx in (-1, 1):
        for i in (-1, 1):
            X, Y = x + sx * (w / 2 + .06), y + i * d * .24
            o = T(3)
            o.light = .115
            shade_window(o, 0, 0, 0, 1.0, 1.24, _pane(x + sx, y + i, z), -1)
            t.merge(o, at(X, Y, z + h * .50, sx * math.pi / 2))
    t.rbox((cx, cy, ct - .16), (.80, .80, .10), "@brick:.92", .03)             # chimney: band, cap, pot
    t.rbox((cx, cy, ct + .09), (.62, .62, .08), "@stone:.92", .03)
    t.lathe([(.17, 0, "@roof_red"), (.14, .16, "@roof_red"), (.17, .22, "@roof_red"), (.17, .27, "@roof_red"), (.12, .27, "@iron:.6"), (0, .2, "@iron:.6")], 12, at(cx, cy, ct + .10))
    style = seed % 3
    if style == 0:                                                           # a dormer on each slope
        for sx in (-1, 1):
            dormer(t, b.tops, x, y - d * (.18 if sx > 0 else -.02), z, w, h, sx, slope, wm, rm)
    elif style == 1:                                                         # a little lantern with a weather vane
        lantern(t, b.tops, x, y - d * .22, top, rm)
    else:                                                                    # one wide dormer, on the side away from the chimney
        dormer(t, b.tops, x, y, z, w, h, -1, slope, wm, rm, 2.5)
    return cx, cy, ct + .35


def _pane(x, y, z):
    from osb_core import pane
    return pane(x, y, z)


def _bed(seed, i):
    return (("hydrangea",), ("flower_white", "hydrangea"), ("flower_yellow", "flower_white"), ("hydrangea", "hydrangea", "flower_white"))[(seed + i) % 4]


def closed(k, ring, y0, y1, xf=None):
    """A block for collision: an outline (x, z), anticlockwise seen from the front, pulled from y0 to y1."""
    n = len(ring)
    vs = [(x, y, z) for y in (y0, y1) for x, z in ring]
    k.add(vs, [list(range(n)), list(range(n, 2 * n))[::-1]] + [[i, n + i, n + (i + 1) % n, (i + 1) % n] for i in range(n)], "@white", False, xf)


def dormer_solid(k, W, H, z0, deep, sill, xf):
    """What stops the player at a dormer: walls, roof with its edge boards, and the sill. The eaves stand out less than the
    body is wide, so nobody gets stuck under them."""
    half, wall, zb = W / 2 + .28, W / 2 + .05, z0 + H - .10
    top = zb + (W / 2 + .20) * .66 + .06
    closed(k, [(-wall, z0 - .25), (wall, z0 - .25), (wall, zb), (-wall, zb)], -.07, deep, xf)
    closed(k, [(-half, zb - .20), (half, zb - .20), (half, zb), (0, top), (-half, zb)], -.01, deep + W * .5, xf)
    closed(k, [(0, top - .32), (half, zb - .31), (half, zb), (0, top)], -.325, 0, xf)
    closed(k, [(-half, zb - .31), (0, top - .32), (0, top), (-half, zb)], -.325, 0, xf)
    closed(k, [(-sill / 2, z0 + .17), (sill / 2, z0 + .17), (sill / 2, z0 + .27), (-sill / 2, z0 + .27)], -.25, 0, xf)


def dormer(b, k, x, y, z, w, h, sx, slope, wm, rm, W=1.55):
    """Gabled window in the slope that faces sx. k takes its collision."""
    o = T(b.r.randrange(1 << 20))
    o.light = .115
    out, H = w * .34, 1.42                                                   # how far from the ridge the front stands, its height
    zr = lambda u: h + w * .36 - slope * abs(u)
    deep = (H + .1) / slope
    z0 = zr(out)
    o.rbox((0, deep / 2, z0 + H / 2 - .12), (W, deep, H + .1), wm + ":.94", .03)
    siding(o, (0, 0, z0), (1, 0, 0), (0, -1, 0), .10, H + W * .30, lambda q: min(W / 2, max(0, (H + W * .33 - q) / .66)), wm, .24)
    for s in (-1, 1):
        siding(o, (s * W / 2, deep / 2, z0), (0, 1, 0), (s, 0, 0), .0, H - .05, lambda q: deep / 2, wm, .24)
        o.rbox((s * W / 2, -.02, z0 + H / 2), (.13, .13, H), "@white", .035)
    gable(o, W / 2 + .20, (W / 2 + .20) * .66, -.26, deep + W * .5, z0 + H - .10, rm, ends=(1, 0), board=.22, step=.38, over=.05)
    n = 2 if W > 2 else 1
    for i in range(n):
        u = (i - (n - 1) / 2) * 1.05
        shade_window(o, u, 0, z0 + .74, .84, .84, _pane(x + sx * 3 + i, y, z + 5), -1)
    b.merge(o, at(x + sx * out, y, z, sx * math.pi / 2))
    dormer_solid(k, W, H, z0, deep, 1.20 + (n - 1) * 1.05, at(x + sx * out, y, z, sx * math.pi / 2))


def lantern(b, k, x, y, top, rm):
    k.hull((x, y, top + .07), (.92, .92, .72))                               # collision, without the thin weather vane
    k.hull((x, y, top + .44), (1.06, 1.06, .09))
    k.lathe([(0, .47, "@white"), (.70, .47, "@white"), (.66, .54, "@white"), (.30, .80, "@white"), (.05, 1.08, "@white"), (0, 1.08, "@white")], 8, at(x, y, top, math.pi / 8), 30)
    b.rbox((x, y, top + .16), (.86, .86, .50), "@white", .05)
    for s in (-1, 1):
        for i in range(3):
            b.rbox((x + (i - 1) * .22, y + s * .435, top + .20), (.13, .03, .28), "@roof_slate:.8", .01)
            b.rbox((x + s * .435, y + (i - 1) * .22, top + .20), (.03, .13, .28), "@roof_slate:.8", .01)
    b.rbox((x, y, top + .44), (1.06, 1.06, .09), "@white", .035)
    o = len(b.v)
    b.lathe([(.70, .48, rm), (.66, .54, rm), (.30, .80, rm), (.05, 1.08, rm), (0, 1.08, rm)], 8, at(x, y, top, math.pi / 8), 30)
    b.tube([(x, y, top + 1.0), (x, y, top + 1.75)], .022, METAL, 6)
    b.rbox((x, y, top + 1.42), (.62, .03, .035), METAL, .01)
    b.ball((x, y, top + 1.22), .07, "@brass", 8, 6)
    sal = [(-.34, 1.58), (-.12, 1.52), (.12, 1.54), (.24, 1.59), (.38, 1.51), (.33, 1.62), (.38, 1.73), (.24, 1.65), (.10, 1.72), (-.12, 1.72), (-.28, 1.66)]
    b.block([(x + u, top + v) for u, v in sal], y - .02, y + .02, "@bronze", .008, 1, 'y')


def hedges(b, g):
    """Leaves over the clipped hedges on the lane, which are plain boxes in the level."""
    for x in range(-50, 68, 7):
        n = 6
        for i in range(n):
            g.mound((x - 2.7 + 5.4 * (i + .5) / n, 33.6, .30), .66, .46, .86, 30, 0, L=.40, square=.6, plain=True)


def homes_done(b, c):
    """The end of the homes in osb_level.build(): one solid object, two that only have to look good, and the collision of dormers and lanterns."""
    hedges(b, b.green)
    b.make("Houses", c)
    b.trim.make("NC_HouseTrim", c)
    b.tops.make("COL_HouseTops", c)
    b.green.make("NC_HousePlants", c)


# ---------------------------------------------------------------- square, green, lane and gardens
CLOTH = {"awning_red": "@red", "awning_yellow": "@yellow", "awning_blue": "@navy", "cart_green": "@green"}
GOODS = {"apple": "@berry", "flower_yellow": "@butter", "awning_yellow": "@yellow", "leaf_b": "@lime", "leaf_a": "@leaf", "flower_pink": "@pink", "flower_white": "@white", "banana": "@yellow:1.08"}


def bench(b, x, y, z, rz):
    def build(o):
        for i in range(3):
            o.rbox((0, -.19 + i * .19, .46), (1.84, .165, .065), "@oak:%.2f" % (1.04 - .04 * i), .025)
        for i in range(2):
            o.rbox((0, .33 + i * .035, .68 + i * .20), (1.84, .06, .165), "@oak:%.2f" % (1 + .04 * i), .024, 0, -.16)
        for k in (-.7, .7):
            o.rbox((k, -.20, .22), (.085, .085, .44), METAL, .025)
            o.rbox((k, .25, .45), (.085, .085, .90), METAL, .025, 0, -.16)
            o.rbox((k, 0, .40), (.085, .52, .07), METAL, .022)
            o.rbox((k, -.02, .67), (.10, .56, .055), "@oak_dark", .022)
            o.rbox((k, -.22, .55), (.06, .06, .22), METAL, .018)
    turned(b, x, y, z, rz, build)


def picnic(b, x, y, z, rz, cloth=None):
    def build(o):
        for i in range(4):
            o.rbox((0, -.30 + i * .20, .76), (1.92, .185, .075), "@oak:%.2f" % (.95 + .05 * (i * 3 % 4)), .026)
        for s in (-1, 1):
            for i in range(2):
                o.rbox((0, s * (.655 + i * .15), .44), (1.92, .14, .07), "@oak:%.2f" % (1.03 - .05 * i), .024)
        for k in (-.65, .65):
            o.rbox((k, 0, .37), (.09, 1.56, .10), "@oak_dark", .025)
            o.rbox((k, 0, .69), (.09, .80, .09), "@oak_dark", .025)
            for s in (-1, 1):
                o.rbox((k + .001, s * .34, .36), (.10, .11, .80), "@oak_dark", .028, 0, s * .42)
        if cloth:
            m = CLOTH.get(cloth, cloth)
            o.rbox((0, 0, .806), (1.06, .84, .018), "@white", .006)
            for s in (-1, 1):
                o.rbox((0, s * .425, .70), (1.06, .016, .22), "@white:.96", .006)
            for i in range(3):                                               # broad woven stripes, over the edge
                o.slab(((i - 1) * .36, 0, .8165), (.17, .84, .003), m, "T")
                for s in (-1, 1):
                    o.slab(((i - 1) * .36, s * .434, .70), (.17, .003, .22), m + ":.95", "F" if s < 0 else "K")
            o.lathe([(.0, 0, "@oak_light"), (.11, 0, "@oak_light"), (.17, .10, "@oak_light"), (.15, .10, "@oak_dark"), (0, .07, "@oak_dark")], 12, at(.18, .08, .815))
            for i in range(4):
                o.ball((.18 + .07 * math.cos(i * 1.57), .08 + .07 * math.sin(i * 1.57), .93), .062, ("@berry", "@yellow", "@lime", "@berry")[i], 7, 5)
    turned(b, x, y, z, rz, build)


def stall(b, x, y, z, rz, m, goods):
    """Market stall, open towards -Y before turning: sagging striped canvas with a scalloped edge, trays of heaped goods."""
    m = CLOTH.get(m, m)

    def build(o):
        o.rbox((0, -.35, .47), (2.62, .82, .90), "@oak_dark", .04)
        for i in range(4):
            o.rbox((0, -.795, .135 + i * .222), (2.72, .05, .21), "cedar", .024)
            for s in (-1, 1):
                o.rbox((s * 1.335, -.35, .135 + i * .222), (.05, .92, .21), "cedar", .024)
        o.rbox((0, -.37, .975), (2.94, 1.14, .085), "@oak_light", .032)
        for u in (-1.35, 1.35):
            for w in (-.95, .85):
                o.rbox((u, w, 1.2), (.105, .105, 2.4), "@oak", .03)
            o.rbox((u, -.05, 2.30), (.08, 1.9, .08), "@oak", .022, 0, .20)
        for w, q in ((-.95, 2.24), (.85, 2.58)):
            o.rbox((0, w, q), (2.8, .08, .09), "@oak", .025)
        n, ys = 10, [-1.28 + 2.5 * i / 5 for i in range(6)]
        h = lambda y, u: 2.56 + .20 * y - .055 * math.sin(math.pi * (y + 1.28) / 2.5) - .012 * (1 - abs(2 * u - 1))
        for i in range(n):
            a, e, t = -1.54 + 3.08 * i / n, -1.54 + 3.08 * (i + 1) / n, m if i % 2 else "@white"
            for dz, col, sg in ((.012, t, 1), (-.012, t + ":.80", -1)):
                o.loft([[(u, y, h(y, q) + dz) for u, q in ((a, 0), ((a + e) / 2, .5), (e, 1))] for y in ys], col, [[(0, -.2 * sg, sg)] * 3] * 6, False)
            c, w, y0 = (a + e) / 2, (e - a) / 2, -1.285
            top = h(-1.28, .5) + .012
            fan = [(c - w, top), (c - w, top - .17)] + [(c - w * math.cos(k * math.pi / 5), top - .17 - .11 * math.sin(k * math.pi / 5)) for k in range(1, 5)] + [(c + w, top - .17), (c + w, top)]
            o.quad([(u, y0, q) for u, q in fan], (0, -1, .12), t)
            o.quad([(u, y0 + .012, q) for u, q in fan], (0, 1, 0), t + ":.80")
        for s in (-1, 1):                                                    # side flaps
            for i in range(5):
                ya, yb = ys[i], ys[i + 1]
                o.quad([(s * 1.542, ya, h(ya, 0) + .012), (s * 1.542, yb, h(yb, 0) + .012), (s * 1.542, yb - .02, h(yb, 0) - .20), (s * 1.542, (ya + yb) / 2, h((ya + yb) / 2, 0) - .27), (s * 1.542, ya + .02, h(ya, 0) - .20)], (s, 0, 0), m if i % 2 else "@white")
        for i in range(4):
            u = -1.02 + i * .68
            g = GOODS.get(goods[i % len(goods)], "@berry")
            o.rbox((u, -.42, 1.06), (.54, .68, .08), "@soil", .02, 0, .06)
            for s in (-1, 1):
                o.rbox((u + s * .285, -.42, 1.10), (.045, .74, .19), "@oak_light", .015, 0, .06)
                o.rbox((u, -.42 + s * .35, 1.10 + s * .02), (.57, .045, .19), "@oak_light", .015, 0, .06)
            for r_, k_ in ((5, 0), (4, 1)):
                for j in range(r_):
                    for q in range(3 - k_):
                        o.ball((u - .19 + (.38 * (j + .5 * k_) / 4) * (1 if k_ == 0 else .98) + o.r.uniform(-.012, .012), -.62 + q * .19 + k_ * .09 + o.r.uniform(-.015, .015), 1.155 + .075 * k_ + .06 * (q * .19)), .070 * o.r.uniform(.92, 1.08), g + ":%.2f" % o.r.uniform(.90, 1.10), 6, 3)
            o.rbox((u, -.86, 1.12), (.24, .02, .15), "@white", .012, 0, -.15)
            o.slab((u, -.874, 1.125), (.15, .002, .03), "@iron", "F", 0, -.15)
        # a string of round lamps under the canvas would glow, so it stays with the lamps of the square; here hangs a scale
        o.tube([(.55, -.95, 2.20), (.55, -.95, 1.86)], .012, METAL, 5)
        o.lathe([(0, 0, "@steel"), (.10, .02, "@steel"), (.17, .09, "@steel"), (.155, .09, "@steel:.8"), (0, .03, "@steel:.8")], 12, at(.55, -.95, 1.62))
        o.lathe([(0, 0, "@white"), (.08, 0, "@white"), (.085, .035, "@white"), (0, .035, "@white")], 12, at(.55, -.915, 1.86, 0, math.pi / 2))
        for a in (.5, 2.6, 4.7):                                             # three chains carry the pan
            o.tube([(.55 + .02 * math.cos(a), -.93 + .01 * math.sin(a), 1.80), (.55 + .160 * math.cos(a), -.95 + .160 * math.sin(a), 1.705)], .008, METAL, 4)
    turned(b, x, y, z, rz, build)


def bunting(b, p, q, sag, step=.75):
    p, q = V(p), V(q)
    n = max(4, int((q - p).length / step))
    pts = [p.lerp(q, i / n) - UP * (sag * 4 * (i / n) * (1 - i / n)) for i in range(n + 1)]
    b.tube(pts, .014, "@white", 4, (False, False))
    d = (q - p).normalized() * .21
    side = V((-d.y, d.x, 0)).normalized()
    for i, m in enumerate(pts[1:-1]):
        col = ("@red", "@yellow", "@navy", "@white", "@green")[i % 5]
        for s in (-1, 1):                                                    # cloth that bellies out a little
            t = [m - d, m, m + d, m + d * .42 - UP * .24 + side * .03, m - UP * .44, m - d * .42 - UP * .24 + side * .03]
            b.quad([v + side * s * .003 for v in t], side * s, col)


def flower_bed(b, x, y, z, w, d, rz=0, n=26):
    """Raised bed of rounded kerb stones; the flowers go to the object without collision that belongs to b."""
    g = getattr(b, "green", b)
    seed = b.r.randrange(4)

    def build(o):
        o.rbox((0, 0, z * 0 + .13), (w, d, .20), "@soil", .03)
        k = max(2, round((w + .3) / .62))
        L = (w + .34) / k
        for s in (-1, 1):
            for i in range(k):
                o.rbox((-(w + .34) / 2 + L * (i + .5), s * (d / 2 + .06), .12), (L - .012, .20, .28), "@kerb:%.2f" % o.r.uniform(.92, 1.05), .05, hide=(2, -1))
            o.rbox((s * (w / 2 + .06), 0, .12), (.20, d - .10, .28), "@kerb:%.2f" % o.r.uniform(.92, 1.05), .05)
    turned(b, x, y, z, rz, build)
    c, s = math.cos(rz), math.sin(rz)
    k = max(1, round(w / 1.05))
    for i in range(k):
        u = -w / 2 + w * (i + .5) / k
        g.mound((x + c * u, y + s * u, z + .16), w / k * .60, d * .56, .50 * (.9 + .2 * g.r.random()), round(n * 1.5 / k) + 6, max(5, round(n * .55 / k)), .115, _bed(seed, i), .30, rz, .7)


def salmon(b, x, y):
    """The bronze salmon that leaps out of the bowl: one smooth body on a curve."""
    P = lambda k: V((x - .66 + 1.38 * k, y, 2.30 + 1.10 * math.sin(k * 2.1)))
    prof = ((0, .05, .11), (.08, .06, .105), (.20, .10, .155), (.40, .155, .225), (.58, .175, .25), (.74, .165, .225), (.87, .125, .165), (.96, .07, .09), (1, .02, .025))
    rings, nor = [], []
    for k, wy, wz in prof:
        t = (P(k + .01) - P(k - .01)).normalized()
        n = V((-t.z, 0, t.x))
        R, N = [], []
        for i in range(12):
            a = 2 * math.pi * i / 12
            R.append(P(k) + V((0, 1, 0)) * wy * math.cos(a) + n * wz * math.sin(a))
            N.append(V((0, 1, 0)) * math.cos(a) / wy * .15 + n * math.sin(a) / wz * .2)
        rings.append(R); nor.append(N)
    b.loft(rings[:6], "@bronze", nor[:6])
    b.loft(rings[5:], "@bronze:1.08", nor[5:])
    q = lambda k, u, v: (lambda t: P(k) + t * u + V((-t.z, 0, t.x)) * v)((P(k + .01) - P(k - .01)).normalized())
    fin = lambda pts, w=.03: b.block([(p.x, p.z) for p in pts], y - w / 2, y + w / 2, "@bronze:.92", .012, 1, 'y')
    fin([q(0, .10, .09), q(0, -.20, .25), q(0, -.46, .46), q(0, -.36, .12), q(0, -.34, -.10), q(0, -.48, -.42), q(0, -.18, -.24), q(0, .10, -.09)])
    fin([q(.50, -.16, .20), q(.50, -.14, .42), q(.50, .02, .40), q(.50, .20, .22)])
    fin([q(.22, -.05, .12), q(.22, -.10, .24), q(.22, .05, .14)])
    fin([q(.36, .10, -.18), q(.36, -.12, -.36), q(.36, -.08, -.17)])
    for s in (-1, 1):
        o = T(1)
        o.block([(0, 0), (-.26, -.16), (-.30, -.06), (-.06, .08)], -.012, .012, "@bronze:.92", .008, 1, 'y')
        c = q(.74, 0, -.08)
        b.merge(o, Matrix.Translation((c.x, y + s * .15, c.z)) @ Matrix.Rotation(s * .5, 4, 'Z'))
        e = q(.90, 0, .05)
        b.ball((e.x, y + s * .098, e.z), .026, "@iron", 7, 5)


def town(c):
    """The west square, the town green, the lane and the gardens. Everything solid is where it was; what is only there to be
    looked at, above all the plants, has no collision."""
    import osb_level as L
    import osb_world as W
    from osb_core import empty
    KERB, ground = L.KERB, L.ground
    G = KERB + .03
    # --- west square: fountain, market, benches
    b = T(800)
    fx, fy = -54.6, 19.5
    F = at(fx, fy, 0)
    b.lathe([(4.70, 0, "@kerb"), (4.70, .125, "@kerb"), (4.655, .17, "@kerb"), (4.34, .172, "@kerb"), (4.34, .20, "@stone_dark")], 40, F, 60)
    for r0, r1, n, m in ((3.86, 4.33, 26, "@stone:%.2f"), (3.34, 3.83, 22, "@rose:%.2f")):       # two rings of pavers
        for i in range(n):
            a, e = 2 * math.pi * (i + .02) / n, 2 * math.pi * (i + .98) / n
            am = (a + e) / 2
            b.quad([(fx + r * math.cos(k), fy + r * math.sin(k), .204) for r, k in ((r0, a), (r1, a), (r1 * 1.004, am), (r1, e), (r0, e))], UP, m % b.r.uniform(.94, 1.06))
    b.lathe([(4.34, .20, "@stone_dark"), (0, .20, "@stone_dark")], 40, F)
    n = 24
    for i in range(n):
        a = 2 * math.pi * (i + .5) / n
        P = (fx + 2.9 * math.cos(a), fy + 2.9 * math.sin(a))
        b.rbox((*P, .47), (.46, .775, .60), "@stone:%.2f" % b.r.uniform(.94, 1.06), .055, a)
        b.rbox((*P, .815), (.62, .815, .115), "@kerb:%.2f" % b.r.uniform(.96, 1.06), .045, a)
    b.lathe([(2.72, .30, "@sky:.9"), (0, .30, "@sky:.9")], 24, F)
    b.lathe([(.62, .28, "@stone"), (.62, .40, "@stone"), (.50, .52, "@stone"), (.36, .62, "@stone"), (.30, .90, "@stone"), (.32, 1.18, "@stone"), (.42, 1.34, "@stone"), (.46, 1.42, "@stone"),
             (.80, 1.50, "@kerb"), (1.12, 1.62, "@kerb"), (1.27, 1.72, "@kerb"), (1.30, 1.78, "@kerb"), (1.24, 1.815, "@kerb"), (1.14, 1.77, "@kerb:.9"), (1.05, 1.70, "@sky"), (0, 1.70, "@sky")], 28, F, 45)
    b.lathe([(.30, 1.69, "@stone"), (.24, 1.80, "@stone"), (.15, 1.95, "@stone"), (.13, 2.20, "@stone"), (.19, 2.30, "@stone"), (.10, 2.40, "@stone"), (0, 2.42, "@stone")], 14, F, 45)
    salmon(b, fx, fy)
    b.make("Fountain", c)
    w = T(801)
    w.quad([(fx + 2.72 * math.cos(2 * math.pi * i / 28), fy + 2.72 * math.sin(2 * math.pi * i / 28), .70) for i in range(28)], UP, "water")
    w.make("NC_PoolFountain", c)
    empty("MARK_fountain", (fx, fy, 3.2), c)
    empty("MARK_fountainrim", (fx, fy, 1.72), c)
    b = T(802)
    g = b.green = T(8020)
    for a in (.4, 1.5, 2.7, 3.9, 5.1):
        bench(b, fx + 6.0 * math.cos(a), fy + 6.0 * math.sin(a), G - .03, a - math.pi / 2)
    for a in (-.1, 2.1, 3.3, 4.5):
        x, y = fx + 6.3 * math.cos(a), fy + 6.3 * math.sin(a)
        flower_bed(b, x, y, KERB, 2.3, 1.0, a + math.pi / 2, 20)
    for x, y, rz, m, goods in ((-63.3, 26.4, math.pi / 2, "awning_red", ("apple", "flower_yellow", "awning_yellow")), (-54.5, 30.0, 0, "cart_green", ("leaf_b", "awning_yellow", "apple")),
                               (-50.0, 30.0, 0, "awning_yellow", ("flower_pink", "flower_white", "flower_yellow")), (-63.3, 14.6, math.pi / 2, "awning_blue", ("banana", "apple", "leaf_a"))):
        stall(b, x, y, KERB, rz, m, goods)
        crates(b, x + (1.9 if rz == 0 else -.2), y + (.3 if rz == 0 else 2.0), KERB, 4, .5)
    b.make("WestSquare", c)
    g.make("NC_SquarePlants", c)
    b = T(803)
    for p, q in (((-62.0, 13, 3.6), (-55, 27, 3.9)), ((-47.0, 12, 4.4), (-55, 27, 3.9)), ((-62, 28, 3.4), (-55, 27, 3.9))):
        bunting(b, p, q, .5)
    for x, y, h in ((-55, 27, 4.0), (-62, 12.8, 3.7), (-62, 28.2, 3.5)):
        b.tube([(x, y, 0), (x, y, h)], [.075, .055], "@white", 10)
        b.ball((x, y, h + .05), .09, "@brass", 8, 6)
        b.lathe([(.17, 0, "@stone"), (.17, .17, "@stone"), (.12, .22, "@stone"), (0, .22, "@stone")], 12, at(x, y, .10))
    for i, x in enumerate((-54, -32, -11, 13, 35)):
        bunting(b, (x, -5.0, 4.35), ((-32, -11, 13, 35, 62)[i], -5.0, 4.35), 1.0, .85)
    b.make("NC_Bunting", c)

    # --- town green in the east half: lawn, path, bandstand, playground
    b = T(810)
    # The supermarket (osb_market.py, placed in the scene) stands at x 52-76, y 7-26: a lawn behind it and a narrow one beside it.
    for cx, cy, w, d in ((66, 31.45, 27, 7.6), (78.3, 19.4, 2.4, 13.6)):
        b.box((cx, cy, .07), (w, d, .26), "grass", 0, .06)
        nx, ny = max(2, round((w + .3) / 1.43)), max(2, round((d + .4) / 1.43))
        for s in (-1, 1):
            for i in range(ny):
                b.rbox((cx + s * (w / 2 + .05), cy - d / 2 - .2 + (d + .4) * (i + .5) / ny, .12), (.24, (d + .4) / ny - .012, .30), "@kerb:%.2f" % b.r.uniform(.93, 1.04), .05, hide=(2, -1))
            for i in range(nx):
                b.rbox((cx - w / 2 - .15 + (w + .3) * (i + .5) / nx, cy + s * (d / 2 + .05), .12), ((w + .3) / nx - .012, .24, .30), "@kerb:%.2f" % b.r.uniform(.93, 1.04), .05, hide=(2, -1))
    b.make("Green", c)
    bandstand(c, 74.5, 30.8, .2)
    b = T(812)
    playground(b)
    picnic(b, 56.1, 32.1, .2, .1, "awning_red")
    picnic(b, 69.9, 29.4, .2, -.4, "awning_blue")
    picnic(b, 78.3, 21.6, .2, 1.5)
    bench(b, 66.4, 28.8, .2, 0)
    bench(b, 78.4, 24.9, .2, 1.57)
    b.make("GreenThings", c)
    b = T(813)
    for x, y in ((53.4, 34.2), (56.5, 34.4), (78.4, 14.0), (78.2, 17.2), (70.6, 34.3)):
        s = b.r.uniform(.62, .92)
        b.mound((x, y, .2), s * 1.05, s, s * 1.15, 46, 9, .13, _bed(int(x), 0), .40)
    for x, y, w, d in ((66, 33.6, 3.4, 1),):
        flower_bed(b, x, y, .14, w, d, 0, 26)
    b.make("NC_GreenPlants", c)
    lane(c, KERB)
    gardens(c)
    home_gardens(c, ground)


def crates(b, x, y, z, n, s=.62):
    """Slatted boxes on the places of the plain ones."""
    for i in range(n):
        k = i % 3
        p = (x + (k % 2) * s * 1.12 + b.r.uniform(-.05, .05), y + (k // 2) * s * 1.1, z + s / 2 + (i // 3) * s)
        m, a = b.r.choice(("@oak_light", "@oak_light", "@oak", "@blue_deep")), b.r.uniform(-.15, .15)

        def build(o):
            o.light = .3
            o.rbox((0, 0, 0), (s * .92, s * .92, s * .94), m + ":.72", .02)
            for q in range(3):
                h = (q - 1) * s * .325
                for t in (-1, 1):
                    o.rbox((0, t * s * .475, h), (s * .98, .035, s * .28), m + ":%.2f" % o.r.uniform(.94, 1.08), .014, hide=(1, -t))
                    o.rbox((t * s * .475, 0, h), (.035, s * .92, s * .28), m + ":%.2f" % o.r.uniform(.94, 1.08), .014, hide=(0, -t))
            for q in range(3):
                o.rbox((0, (q - 1) * s * .32, s * .485), (s * .98, s * .28, .03), m + ":%.2f" % o.r.uniform(.96, 1.08), .012, hide=(2, -1))
        turned(b, *p, a, build)


def bandstand(c, bx, by, z):
    import osb_level as L
    b = T(811)
    M = at(bx, by, z, math.pi / 8)
    k = 1 / math.cos(math.pi / 8)
    b.lathe([(3.0, -.1, "brick"), (2.9, .50, "brick")], 8, at(bx, by, z), 20)
    b.lathe([(3.10, .46, "@kerb"), (3.14, .52, "@kerb"), (3.12, .60, "@kerb"), (3.05, .65, "@kerb"), (2.80, .652, "deck"), (0, .652, "deck")], 8, at(bx, by, z), 20)
    for i in range(8):
        a = i * math.pi / 4
        p, q = (bx + 2.65 * math.cos(a), by + 2.65 * math.sin(a)), (bx + 2.65 * math.cos(a + math.pi / 4), by + 2.65 * math.sin(a + math.pi / 4))
        b.lathe([(.16, .64, "@white"), (.16, .76, "@white"), (.10, .84, "@white"), (.085, 2.0, "@white"), (.095, 2.86, "@white"), (.15, 2.98, "@white"), (.15, 3.18, "@white")], 12, at(*p, z), 40)
        rz = math.atan2(q[1] - p[1], q[0] - p[0])
        m = ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2)
        for t in (-1, 1):                                                    # curved brackets under the eaves
            o = T(1)
            o.block([(0, 0), (0, -.44), (.07, -.44), (.10, -.24), (.24, -.10), (.46, -.07), (.46, 0)], -.03, .03, "@white", .015, 1, 'y')
            e = p if t > 0 else q
            b.merge(o, at(e[0], e[1], z + 3.10, rz if t > 0 else rz + math.pi))
        if i not in (4, 5):
            L.rail(b, p, q, z + .62, 1.0, .75, 2, "@white", "@white")
    b.lathe([(3.20, 3.15, "@white"), (3.36, 3.20, "@white"), (3.40, 3.30, "@white"), (3.36, 3.36, "@white")], 8, at(bx, by, z), 60)
    b.lathe([(3.30, 3.16, "@white:.86"), (0, 3.16, "@white:.86")][::-1], 8, at(bx, by, z))
    # roof: rows of shingles on eight slopes, ribs on the edges
    r0, h0, r1, h1, rows = 3.44, 3.34, .32, 5.02, 6
    f = lambda t: (r0 + (r1 - r0) * t, h0 + (h1 - h0) * (t + .10 * math.sin(math.pi * t)))
    b.lathe([(q, h - .03, "@roof_red:.7") for q, h in (f(r / rows) for r in range(rows + 1))], 8, at(bx, by, z), 20)      # behind the gaps between them
    for r in range(rows):
        (ra, za), (rb, zb) = f(r / rows), f((r + 1.12) / rows if r < rows - 1 else 1)
        t = "@roof_red:%.2f"
        for i in range(8):
            a, e = i * math.pi / 4, (i + 1) * math.pi / 4
            n = 4 - r // 2
            A, E, A1, E1 = [V((bx + q * math.cos(k), by + q * math.sin(k), z + h)) for q, h, k in ((ra, za, a), (ra, za, e), (rb, zb, a), (rb, zb, e))]
            N = (E - A).cross(A1 - A).normalized()
            for j in range(n):
                p = [A.lerp(E, (j + .02) / n), A.lerp(E, (j + .98) / n), A1.lerp(E1, (j + .98) / n), A1.lerp(E1, (j + .02) / n)]
                col = t % b.r.uniform(.92, 1.08)
                b.quad([p[0] + N * .05, p[1] + N * .05, p[2] + N * .01, p[3] + N * .01], N, col)
                b.quad([p[0] - N * .01, p[1] - N * .01, p[1] + N * .05, p[0] + N * .05], N * .3 + V((N.x, N.y, -.2)), col + ":.8")
    for i in range(8):
        a = i * math.pi / 4
        b.tube([V((bx + (q + .02) * math.cos(a), by + (q + .02) * math.sin(a), z + h + .05)) for q, h in (f(t / 4) for t in range(5))], .06, "@roof_red:.9", 6)
    b.lathe([(.40, 4.98, "@white"), (.40, 5.06, "@white"), (.16, 5.12, "@white"), (.10, 5.20, "@brass"), (.22, 5.32, "@brass"), (.24, 5.42, "@brass"), (.18, 5.54, "@brass"), (.05, 5.62, "@brass"), (.02, 5.85, "@brass"), (0, 5.85, "@brass")], 14, at(bx, by, z), 45)
    b.box((bx - 2.85, by - 1.2, z + .2), (.7, 1.6, .36), "@kerb", .4, .06)
    b.make("Bandstand", c)


def playground(b):
    # swings
    sx, sy = 56.8, 29.2
    for s in (-2.2, 2.2):
        for k in (-.9, .9):
            b.tube([(sx + s, sy + k, .16), (sx + s, sy, 2.9)], .078, "@red", 10)
            b.lathe([(.16, 0, "@stone"), (.16, .05, "@stone"), (.10, .08, "@stone"), (0, .08, "@stone")], 10, at(sx + s, sy + k, .19))
        b.soft((sx + s, sy, 2.90), (.26, .24, .26), .06, "@red:.92", n=2)
    b.tube([(sx - 2.4, sy, 2.9), (sx + 2.4, sy, 2.9)], .078, "@yellow", 12)
    for k in (-1.05, 1.05):
        for e in (-.24, .24):
            b.tube([(sx + k + e, sy, 2.86), (sx + k + e, sy, .85)], .016, "@steel_dark", 5)
            b.soft((sx + k + e, sy, 2.88), (.07, .20, .20), .03, METAL, n=1)
        b.soft((sx + k, sy, .82), (.64, .28, .07), .03, "@blue_deep", n=2)
    # slide
    x, y = 63.6, 30.3
    for s in (-.45, .45):
        b.tube([(x + s, y + 1.3, .15), (x + s, y + 1.3, 2.7)], .055, "@yellow", 9)
        b.tube([(x + s, y + 2.1, .15), (x + s, y + 1.3, 1.85)], .055, "@yellow", 9)
        b.ball((x + s, y + 1.3, 2.72), .075, "@yellow", 8, 6)
    for i in range(5):
        b.tube([(x - .45, y + 2.03 - i * .15, .48 + i * .32), (x + .45, y + 2.03 - i * .15, .48 + i * .32)], .038, "@yellow:.95", 7)
    b.rbox((x, y + 1.0, 1.82), (1.02, .82, .09), "@blue_deep", .03)
    path = [(.7, 1.86), (.45, 1.84), (0, 1.52), (-.8, .97), (-1.55, .50), (-2.0, .42), (-2.42, .40)]
    b.loft([[(x + u, y + v, z + q) for u, q in ((-.44, .24), (-.40, .03), (-.28, 0), (.28, 0), (.40, .03), (.44, .24))] for v, z in path], "@red",
           [[(1, 0, .3), (.7, 0, .8), (0, .3, 1), (0, .3, 1), (-.7, 0, .8), (-1, 0, .3)]] * len(path), False)
    b.loft([[(x + u, y + v, z + q) for u, q in ((-.48, .24), (-.48, -.05), (.48, -.05), (.48, .24))] for v, z in path], "@red:.8", [[(-1, 0, 0), (-.7, 0, -.7), (.7, 0, -.7), (1, 0, 0)]] * len(path), False)
    for s in (-.46, .46):
        b.tube([(x + s, y + v, z + .25) for v, z in path], .04, "@blue_deep", 7)
    # sandpit
    b.lathe([(1.76, 0, "@oak"), (1.76, .22, "@oak"), (1.70, .27, "@oak"), (1.52, .27, "@oak"), (1.48, .22, "@oak:.8"), (1.48, .16, "@sandpit"), (.9, .20, "@sandpit"), (0, .19, "@sandpit")], 12, at(59.6, 31.9, .1), 40)
    b.lathe([(.46, 0, "@sandpit"), (.33, .16, "@sandpit"), (.15, .28, "@sandpit"), (0, .31, "@sandpit")], 12, at(59.95, 31.7, .28))
    b.lathe([(.12, 0, "@red"), (.16, .20, "@red"), (.17, .22, "@red"), (.14, .20, "@red:.7"), (0, .17, "@sandpit")], 12, at(59.0, 32.3, .28))
    for x, y, m in ((66.6, 30.6, "@blue_deep"), (68.2, 32.2, "@yellow")):   # spring horses
        b.tube([(x + .11 * math.cos(i * .9), y + .11 * math.sin(i * .9), .22 + i * .014) for i in range(29)], .022, METAL, 5)
        prof = [(-.46, .10, .10), (-.34, .16, .17), (-.05, .18, .17), (.20, .17, .19), (.36, .12, .24), (.44, .10, .30)]
        b.soft((x - .04, y, .80), (.86, .32, .34), .15, m, n=3)
        b.soft((x + .36, y, .98), (.26, .20, .46), .09, m, Matrix.Rotation(.35, 3, 'Y'), n=2)
        b.soft((x + .52, y, 1.17), (.40, .19, .20), .08, m, Matrix.Rotation(.35, 3, 'Y'), n=2)
        b.soft((x - .08, y, .99), (.36, .30, .08), .035, "@oak_dark", n=1)
        b.soft((x + .27, y, 1.12), (.09, .06, .42), .025, "@white", Matrix.Rotation(.35, 3, 'Y'), n=1)
        for s in (-1, 1):
            b.ball((x + .56, y + s * .095, 1.21), .026, METAL, 6, 5)
            b.block([(x + .37, 1.27), (x + .43, 1.40), (x + .47, 1.26)], y + s * .05 - .02, y + s * .05 + .02, m, .008, 1, 'y')
        b.tube([(x + .30, y - .25, 1.06), (x + .30, y + .25, 1.06)], .03, "@white", 8)


def lane(c, KERB):
    """Bins, vans, crates and bicycles behind the shops."""
    import osb_world as W
    b = T(820)
    for x, m in ((-21.6, "@green"), (21.4, "@blue_deep")):                   # big waste containers
        b.soft((x, 25.2, .80), (2.3, 1.2, 1.15), .08, m, n=2)
        for i in range(5):
            b.rbox((x - .88 + i * .44, 24.59, .80), (.10, .05, .92), m + ":.9", .02)
        b.rbox((x, 25.2, 1.28), (2.38, 1.28, .10), m + ":.86", .035)
        for s in (-1, 1):
            b.rbox((x + s * .59, 25.2, 1.42), (1.16, 1.28, .09), "@iron_light", .035, 0, -.12)
            b.lathe([(0, -.05, METAL), (.10, -.05, METAL), (.11, 0, METAL), (.10, .05, METAL), (0, .05, METAL)], 12, at(x + s * .9, 24.85, .24, 0, math.pi / 2))
            b.lathe([(0, -.05, METAL), (.10, -.05, METAL), (.11, 0, METAL), (.10, .05, METAL), (0, .05, METAL)], 12, at(x + s * .9, 25.5, .24, 0, math.pi / 2))
            b.rbox((x + s * 1.19, 25.2, .95), (.08, .60, .07), "@steel", .02)
    crates(b, -42.6, 25.2, KERB, 6); crates(b, -14.6, 24.9, KERB, 4); crates(b, 13.6, 24.8, KERB, 7); crates(b, 33.0, 25.0, KERB, 5)
    for x in (-30.8, 9.6, 45.8):                                             # wheelie bins
        for i, m in enumerate(("@green", "@blue_deep", "@yellow")):
            X = x + i * .72
            b.block([(X - .24, .22), (X + .24, .22), (X + .29, 1.20), (X - .29, 1.20)], 24.64, 25.26, m, .05, 2, 'y')
            b.soft((X, 24.93, 1.24), (.64, .72, .11), .045, m + ":.86", n=2)
            b.rbox((X, 24.625, .86), (.30, .02, .24), "@white:.92", .02)
            b.tube([(X - .22, 25.32, 1.16), (X + .22, 25.32, 1.16)], .03, METAL, 7)
            for s in (-1, 1):
                b.lathe([(0, -.03, METAL), (.09, -.03, METAL), (.09, .03, METAL), (0, .03, METAL)], 10, at(X + s * .24, 25.22, .235, 0, 0, math.pi / 2))
    W.car(b, 7.4, 27.0, KERB, 0, "white", True)
    W.car(b, 51.5, 31.2, KERB, math.pi, "shop_blue", True)
    for i, x in enumerate((-45, -11, 27)):                                   # kegs and round timber
        for j in range(5):
            X, Z = x + (j % 3) * .52 + (j // 3) * .26, .42 + (j // 3) * .46
            M = at(X, 31.6, Z, 0, -math.pi / 2)
            if i == 1:
                b.lathe([(0, 0, "@oak_light"), (.20, 0, "@oak_light"), (.25, .02, "@oak_dark"), (.25, .58, "@oak_dark"), (.20, .60, "@oak_light"), (0, .60, "@oak_light")], 12, M)
            else:
                b.lathe([(0, .02, "@steel"), (.20, .02, "@steel"), (.23, .0, "@steel_dark"), (.25, .03, "@steel_dark"), (.235, .10, "@steel"), (.25, .18, "@steel_dark"), (.235, .22, "@steel"), (.235, .38, "@steel"), (.25, .42, "@steel_dark"),
                         (.235, .50, "@steel"), (.25, .57, "@steel_dark"), (.23, .60, "@steel_dark"), (.20, .58, "@steel"), (0, .58, "@steel")], 14, M)
    for x, m in ((-33.5, "@red"), (-32.7, "@blue_deep"), (16.6, "@yellow")):
        for d in (-.5, .5):
            b.ring((x, 31.9 + d, .50), (1, 0, 0), .33, .032, METAL, 20, 6)
            b.ring((x, 31.9 + d, .50), (1, 0, 0), .29, .012, "@steel", 20, 4)
            for q in range(5):
                a = q * math.pi / 5
                b.tube([(x, 31.9 + d + .29 * math.cos(a), .5 + .29 * math.sin(a)), (x, 31.9 + d - .29 * math.cos(a), .5 - .29 * math.sin(a))], .005, "@steel", 3, (False, False))
            b.tube([(x, 31.9 + d + .37 * math.cos(q), .5 + .37 * math.sin(q)) for q in ([.3, .8, 1.3, 1.8, 2.3] if d > 0 else [.8, 1.3, 1.8, 2.3, 2.8])], .035, m, 6, flat=.35)
        for pts in ([(x, 31.4, .5), (x, 31.75, .92), (x, 32.25, .92), (x, 32.4, .5)], [(x, 32.25, .92), (x, 31.85, .5), (x, 31.4, .5)], [(x, 31.85, .5), (x, 31.70, 1.0)], [(x, 32.25, .92), (x, 32.23, 1.1)]):
            b.tube(pts, .027, m, 7)
        b.tube([(x - .26, 32.18, 1.12), (x - .12, 32.26, 1.12), (x + .12, 32.26, 1.12), (x + .26, 32.18, 1.12)], .022, METAL, 6)
        b.soft((x, 31.70, 1.03), (.15, .28, .08), .035, "@oak_dark", n=2)
        b.rbox((x, 32.46, .98), (.30, .22, .20), "@rope", .04)
    b.make("BackLane", c)


def gardens(c):
    b, g = T(821), T(8210)
    cloth = ("@white", "@teal", "@butter", "@pink", "@blue_deep", "@red")
    for i, (x0, x1, y0, y1) in enumerate(((-49, -44.6, 42.4, 43.2), (-33.0, -27.4, 40.4, 41.0), (-15.6, -9.8, 42.0, 41.2), (2.4, 8.6, 41.6, 41.6), (20.0, 26.4, 40.6, 41.6), (38.6, 45.6, 41.4, 41.0))):
        if i % 2:                                                            # washing on the line
            a, q = V((x0, y0, 2.0)), V((x1, y1, 2.0))
            rz = math.atan2(q.y - a.y, q.x - a.x)
            for p in (a, q):
                b.tube([(p.x, p.y, .1), p + UP * .08], [.07, .055], "@oak", 9)
                b.rbox((p.x, p.y, 2.02), (.09, .62, .08), "@oak", .025, rz)
            line = lambda t: a.lerp(q, t) - UP * .10 * math.sin(math.pi * t)
            b.tube([line(t / 8) for t in range(9)], .012, "@white", 4)
            u = (q - a).normalized()
            n = V((-u.y, u.x, 0))
            for k in range(6):
                t, h, w, m = (k + .7) / 7, b.r.uniform(.6, .95), .56, b.r.choice(cloth)
                p, ph = line(t), b.r.random() * 6
                shirt = k % 3 == 1
                rows, cols = 5, 7
                for s in (1, -1):                                            # soft folds, both faces
                    R, N = [], []
                    for r in range(rows):
                        f = r / (rows - 1)
                        wide = w / 2 * (1 + (.55 if r < 2 else 0) * shirt * 1)
                        R.append([p + u * wide * (2 * j / (cols - 1) - 1) - UP * (f * h * (.55 if shirt and r == 1 else 1) + .0) + n * (.055 * f * math.sin(ph + j * 1.6) + s * .006) for j in range(cols)])
                        N.append([n * s - u * s * .35 * f * math.cos(ph + j * 1.6) for j in range(cols)])
                    b.loft(R, m if s > 0 else m + ":.9", N, False)
                for e in (-.7, .7):
                    b.rbox(p + u * e * w / 2 + UP * .02, (.03, .05, .09), "@oak_light", .01, rz)
        else:                                                                # vegetable beds and a shed
            for k in range(2):
                x = x0 + .9 + k * 2.4 + 1.2 * (i == 0)                       # the first bed used to stick into the home beside it
                for s in (-1, 1):
                    b.rbox((x, y0 - .4 + s * 1.46, .28), (1.84, .10, .26), "@oak", .03)
                    b.rbox((x + s * .87, y0 - .4, .28), (.10, 2.86, .26), "@oak", .03)
                b.rbox((x, y0 - .4, .29), (1.66, 2.82, .20), "@soil", .03)
                for u in range(3):
                    b.rbox((x - .52 + u * .52, y0 - .4, .39), (.32, 2.6, .09), "@soil:1.12", .04)
                    for v in range(5):
                        p = (x - .52 + u * .52, y0 - 1.5 + v * .56, .42)
                        kind = (u + k) % 3
                        g.mound(p, *((.24, .24, .20) if kind == 0 else (.18, .18, .34) if kind == 1 else (.26, .26, .15)), 9, 0, L=.24)
                        if b.r.random() < .55:
                            for t in range(2):
                                b.ball((p[0] + .13 * (2 * t - 1), p[1] + .08, p[2] + .10 + .10 * (kind == 1)), .075, ("@berry", "@yellow", "@red")[kind], 7, 5)
            shed(b, (x0 + x1) / 2 + .2, 46.4)
    b.make("Gardens", c)
    g.make("NC_GardenPlants", c)


def shed(b, x, y):
    b.rbox((x, y, 1.12), (2.12, 1.82, 1.96), "@oak_dark", .03)
    for N, U, w, yy in (((0, -1, 0), (1, 0, 0), 2.2, -.95), ((0, 1, 0), (1, 0, 0), 2.2, .95), ((-1, 0, 0), (0, 1, 0), 1.9, -1.1), ((1, 0, 0), (0, 1, 0), 1.9, 1.1)):
        O = V((x, y, 0)) + V(N) * (abs(yy) - .02)
        for i in range(8):
            z = .16 + i * .245
            c = O + UP * (z + .12)
            b.rbox(c, (w, .06, .235) if N[1] else (.06, w, .235), "cedar", .022, hide=(1, -N[1]) if N[1] else (0, -N[0]))
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.rbox((x + sx * 1.09, y + sy * .94, 1.13), (.13, .13, 2.0), "@white", .03)
    b.prism([(x - 1.35, 2.1), (x + 1.35, 2.1), (x, 2.95)], y - 1.2, y + 1.2, "@white:.86", 'y')
    gable(b, 1.35, .85, y - 1.2, y + 1.2, 2.1, "@roof_green", board=.20, step=.36, over=.06, xf=at(x, 0, 0))
    for i in range(4):
        b.rbox((x - .30 + i * .20, y - .985, .96), (.19, .05, 1.62), "@green:%.2f" % (1 + .05 * (i % 2)), .02)
    for z in (.45, 1.45):
        b.rbox((x, y - 1.01, z), (.80, .04, .11), "@green:.85", .015)
    b.ball((x + .30, y - 1.04, 1.0), .04, "@brass", 7, 5)
    b.lathe([(.15, 0, "@white"), (.15, .05, "@white"), (.12, .05, "@white"), (.12, .01, "glass_dark"), (0, .01, "glass_dark")], 14, at(x, y - 1.20, 2.42, 0, math.pi / 2))


def home_gardens(c, ground):
    """Homes on the back street: drives, front gardens, cars, poles."""
    import osb_world as W
    b, p = T(830), T(831)
    b.green = p
    cars = ("plastic_red", "shop_blue", "awning_yellow", "cart_green", "white")
    box = ("@red", "@blue", "@yellow", "@green", "@white")
    for i, x in enumerate((-60, -30, 4, 38, 66)):
        yb = 67 + (i % 2) * 2
        front = yb - 4
        dx = x + 8.4
        b.prism([(dx - 1.5, 60.8), (dx + 1.5, 60.8), (dx + 1.5, 71), (dx - 1.5, 71)], -.3, .10, "concrete", 'z')
        b.prism([(x - .8, 60.8), (x + .8, 60.8), (x + .8, front), (x - .8, front)], -.3, .11, "paving", 'z')
        for s in (-1, 1):                                                    # edging of the path
            for k in range(3):
                b.rbox((x + s * .87, 61.9 + k * (front - 62.0) / 3 + .3, .06), (.13, (front - 62.0) / 3 - .02, .20), "@kerb:%.2f" % b.r.uniform(.92, 1.04), .04)
        W.car(b, dx, 65.6 + (i % 2), .10, -math.pi / 2, cars[i])
        for x0, x1 in ((x - 9, x - 1.1), (x + 1.1, x + 6.6)):
            picket(b, x0, x1, 61.6)
        b.rbox((x + 1.5, 61.3, .60), (.12, .12, 1.2), "@oak", .03)           # letter box
        b.rbox((x + 1.5, 61.3, 1.18), (.20, .50, .06), "@oak", .02)
        b.block([(x + 1.36, 1.21), (x + 1.64, 1.21), (x + 1.64, 1.40), (x + 1.58, 1.50), (x + 1.5, 1.53), (x + 1.42, 1.50), (x + 1.36, 1.40)], 60.99, 61.51, box[(i + 2) % 5], .02, 1, 'y')
        b.rbox((x + 1.66, 61.2, 1.42), (.02, .05, .20), "@red", .008)
        for k in range(6):
            u = x + (-4.6 + k * 1.5 if k != 3 else -6.6)
            s = p.r.uniform(.50, .72)
            p.mound((u, front - .7, ground(x, front) - .02), s * 1.08, s, s * 1.15, 30, 7 if k % 2 else 0, .12, _bed(i, k), .34)
        for k in range(3):
            flower_bed(b, x - 3.2 - k * 2.0, 62.6, .0, 1.3, .7, 0, 12)
        if i in (0, 2, 4):                                                   # wood pile
            for j in range(12):
                low, high = [min(ground(x - 7 + u, y) for u in (0, .5, 1.1)) - .06 for y in (70.4, 71.4)]      # it lies on the lawn, which rises to the north
                z = low + .14 + (j // 4) * .3
                X = x - 7.0 + (j % 4) * .34 + .10 * (j // 4 % 2)
                b.lathe([(0, 0, "@oak_light"), (.125, 0, "@oak_light"), (.16, .02, "@oak_dark"), (.16, .98, "@oak_dark"), (.125, 1.0, "@oak_light"), (0, 1.0, "@oak_light")], 9, at(X, 70.4, z, b.r.random() * .1, math.atan(high - low) - math.pi / 2))
        else:                                                                # trampoline
            z = ground(x - 8, 69)
            b.ring((x - 8, 69, z + .8), UP, 1.5, .09, "@blue_deep", 28, 8)
            b.lathe([(1.45, .79, "@iron"), (.7, .765, "@iron"), (0, .75, "@iron")], 24, at(x - 8, 69, z))
            for k in range(5):
                a = k * 1.257
                b.tube([(x - 8 + 1.48 * math.cos(a), 69 + 1.48 * math.sin(a), z - .2), (x - 8 + 1.48 * math.cos(a), 69 + 1.48 * math.sin(a), z + .8)], .045, "@steel_dark", 7)
    b.make("HomeGardens", c)
    p.make("NC_HomePlants", c)
    b, w = T(832), T(833)
    poles = [(-47, 61.0), (-14.5, 61.0), (20, 61.0), (52.5, 61.0), (80, 57.5)]
    for x, y in poles:
        b.tube([(x, y, -.3), (x, y, 7.6)], [.165, .12], "@oak_dark", 12)
        b.rbox((x, y, 7.0), (.14, 1.9, .15), "@oak", .035)
        b.lathe([(0, 0, "@steel"), (.18, .01, "@steel"), (.21, .05, "@steel"), (.21, .62, "@steel"), (.18, .70, "@steel"), (0, .72, "@steel")], 14, at(x + .26, y + .1, 5.7))
        for s in (-.8, 0, .8):
            b.lathe([(.055, 0, "@white"), (.065, .05, "@white"), (.04, .08, "@white"), (.065, .11, "@white"), (.03, .18, "@white"), (0, .18, "@white")], 9, at(x, y + s, 7.06))
    b.make("Poles", c)
    for p0, p1 in zip(poles, poles[1:]):
        for s in (-.8, 0, .8):
            a, q = V((p0[0], p0[1] + s, 7.22)), V((p1[0], p1[1] + s, 7.22))
            w.tube([a.lerp(q, i / 10) - UP * (3.2 * (i / 10) * (1 - i / 10)) for i in range(11)], .018, METAL, 4, (False, False))
    w.make("NC_Wires", c)


def picket(b, x0, x1, y):
    """White garden fence along x with rounded tops."""
    import osb_world as W
    n = max(2, round((x1 - x0) / 2.4))
    Z = lambda x: W.land(x, y) - .06
    for i in range(n + 1):
        x = x0 + (x1 - x0) * i / n
        b.rbox((x, y, Z(x) + .5), (.15, .15, 1.2), "@white", .035)
        b.rbox((x, y, Z(x) + 1.13), (.20, .20, .07), "@white", .03)
    m = round((x1 - x0) / .30)
    for h in (.32, .82):
        b.rbox(((x0 + x1) / 2, y, Z((x0 + x1) / 2) + h), (x1 - x0, .055, .10), "@white:.95", .02)
    for i in range(m):
        x = x0 + (x1 - x0) * (i + .5) / m
        if min(abs(x - x0 - (x1 - x0) * k / n) for k in range(n + 1)) < .12:
            continue
        z = Z(x)
        out = [(-.065, .10), (.065, .10), (.065, .95), (.035, 1.03), (0, 1.055), (-.035, 1.03), (-.065, .95)]
        for s in (-1, 1):
            b.quad([(x + u, y + s * .05, z + v) for u, v in out], (0, s, 0), "@white:%.2f" % b.r.uniform(.97, 1.04))
        for (u, v), (u2, v2) in zip(out[1:], out[2:]):
            b.quad([(x + u, y - .05, z + v), (x + u, y + .05, z + v), (x + u2, y + .05, z + v2), (x + u2, y - .05, z + v2)], (u + u2, 0, max(0, v + v2 - 1.9) * 2 + .01), "@white:.95")
        b.quad([(x - .065, y - .05, z + .95), (x - .065, y + .05, z + .95), (x - .065, y + .05, z + .10), (x - .065, y - .05, z + .10)], (-1, 0, 0), "@white:.95")


def boulder(b, x, y, z, s, m="rock"):
    """Smooth rounded stone."""
    o, r = len(b.v), b.r
    a = [(V((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-.6, 1))).normalized(), r.uniform(.72, .92)) for _ in range(5)]
    b.ball((0, 0, 0), 1, m, 10, 7)
    k = V((r.uniform(.9, 1.25), r.uniform(.9, 1.25), r.uniform(.65, .9))) * s
    for i in range(o, len(b.v)):
        p = b.v[i]
        for n, d in a:                                                       # shaved flat here and there, softly
            t = p.dot(n) - d
            if t > 0:
                p = p - n * t * .8
        b.v[i] = V((x + p.x * k.x, y + p.y * k.y, z + p.z * k.z))


def west_park(c):
    """The strip between the road and the wood on the west side."""
    import osb_world as W
    from osb_core import B
    land = W.land
    import osb_ground as N
    N.earth(c, "ParkPath", "path")
    b, p = T(882), T(881)
    px, py = -82.4, 21.5
    g = land(px, py) - .06
    b.lathe([(3.3, -.3, "sand"), (3.3, .06, "sand"), (0, .06, "sand")], 24, at(px, py, g), 60)
    for i in range(22):
        a = i * 2 * math.pi / 22
        boulder(b, px + 3.35 * math.cos(a), py + 2.75 * math.sin(a), g + .10, b.r.uniform(.36, .54), ("rock", "rock", "rock_dark")[i % 3])
    # town sign
    x, y = -79.6, -1.5
    z = land(x, y) - .06
    for s in (-1.5, 1.5):
        b.rbox((x, y + s, z + 1.1), (.27, .27, 2.6), "cedar", .06)
        b.rbox((x, y + s, z + 2.45), (.36, .36, .10), METAL, .035)
        b.soft((x, y + s, z + .04), (.62, .62, .26), .09, "@stone", n=2)
        for q in (1.15, 2.05):
            bolt(b, (x + .135, y + s, z + q), (1, 0, 0), .04)
    b.soft((x, y, z + 1.6), (.17, 3.3, 1.32), .06, "cedar", n=2)
    b.soft((x + .07, y, z + 1.6), (.10, 3.0, 1.05), .045, "@navy", n=2)
    o = T(2)                                                                 # the three waves of the town and a sun behind them
    o.relief([(.60 + .30 * math.cos(q * math.pi / 8), .10 + .30 * math.sin(q * math.pi / 8)) for q in range(16)], 0, -.035, "@yellow", .012)
    for i in range(3):
        n = 25
        o.stroke([(-1.22 + 2.44 * q / (n - 1), -.30 + i * .19 - .02 + .055 * math.sin(q / (n - 1) * math.pi * 7)) for q in range(n)], .085, -.02, -.062, "@white")
    b.merge(o, at(x + .12, y, z + 1.6, math.pi / 2))
    picnic(b, -84.6, 3.6, land(-84.6, 3.6) - .06, .5, "awning_red")
    picnic(b, -91.0, 12.0, land(-91, 12) - .06, 1.4)
    picnic(b, -91.6, 30.5, land(-91.6, 30.5) - .06, -.3, "awning_yellow")
    bench(b, -86.0, 24.6, land(-86, 24.6) - .06, 1.8)
    bench(b, -80.6, 14.6, land(-80.6, 14.6) - .06, .5 + math.pi)
    q = land(-88.6, 4.6)                                                     # fire pit
    for i in range(9):
        a = i * 2 * math.pi / 9
        boulder(b, -88.6 + .62 * math.cos(a), 4.6 + .62 * math.sin(a), q + .10, .25, ("rock", "rock_dark")[i % 2])
    b.lathe([(.60, .03, "@iron:.7"), (0, .07, "@iron:.7")], 14, at(-88.6, 4.6, q))
    for i in range(4):
        a = i * math.pi / 2 + .3
        b.tube([(-88.6 + .42 * math.cos(a), 4.6 + .42 * math.sin(a), q + .10), (-88.6 - .06 * math.cos(a), 4.6 - .06 * math.sin(a), q + .58)], .07, "@oak_dark", 8)
    for i in range(4):
        a = i * 1.5 + .4
        X, Y = -88.6 + 2.1 * math.cos(a), 4.6 + 2.1 * math.sin(a)
        b.lathe([(.35, 0, "bark"), (.32, .10, "bark"), (.32, .42, "bark"), (.29, .47, "@oak_light"), (.17, .475, "@oak"), (.14, .475, "@oak_light"), (0, .475, "@oak_light")], 12, at(X, Y, land(X, Y) - .06), 45)
    b.make("WestPark", c)
    w = T(883)
    w.quad([(px + 3.05 * math.cos(2 * math.pi * i / 24), py + 3.05 * math.sin(2 * math.pi * i / 24), g + .20) for i in range(24)], UP, "water")
    o = w.make("NC_PoolPond", c, origin=(px, py, 0))
    o.scale = (1, .82, 1)
    for i in range(16):
        a = p.r.uniform(0, 6.28)
        x, y = px + 2.7 * math.cos(a), py + 2.2 * math.sin(a)
        for k in range(4):                                                   # bulrushes: long leaves, brown heads
            u, v, h, e = x + p.r.uniform(-.25, .25), y + p.r.uniform(-.25, .25), p.r.uniform(.9, 1.5), p.r.uniform(-.15, .15)
            if k < 2:
                p.tube([(u, v, g), (u + e * .3, v, g + h)], [.018, .010], "leaf_a", 4)
                p.lathe([(.02, 0, "@oak_dark"), (.048, .03, "@oak_dark"), (.048, .20, "@oak_dark"), (.012, .25, "@oak_dark")], 7, at(u + e * .3, v, g + h - .06))
            for s in (-1, 1):
                d = V((math.cos(a + s + k), math.sin(a + s + k), 0))
                p.frond((u, v, g), V((u, v, g + h * .8)) + d * h * .35, d + UP * .2, .10, "leaf_b" if k % 2 else "leaf_a", .5, 1, arch=.10)
    for i in range(8):                                                       # water lilies
        a, k = p.r.uniform(0, 6.28), p.r.uniform(.2, .75)
        u, v, r = px + 3 * k * math.cos(a), py + 2.4 * k * math.sin(a), p.r.uniform(.24, .38)
        n0, n = p.r.random() * 6, 11
        p.quad([(u, v, g + .222)] + [(u + r * math.cos(n0 + .25 + j * 5.8 / n), v + r * math.sin(n0 + .25 + j * 5.8 / n), g + .232) for j in range(n + 1)], UP, "leaf_b" if i % 3 else "leaf_a")
        if i % 2:
            for ring, (cnt, lift, L) in enumerate(((7, .35, .17), (5, .95, .14))):
                for j in range(cnt):
                    e = j * 2 * math.pi / cnt + ring
                    d = V((math.cos(e), math.sin(e), lift)).normalized()
                    p.frond((u, v, g + .24), V((u, v, g + .24)) + d * L, UP - d * .5, .085, "flower_pink", .8, 1, arch=-.1)
            p.ball((u, v, g + .29), .035, "flower_yellow", 6, 4)
    p.make("NC_ParkPlants", c)


# ---------------------------------------------------------------- single pieces: small sights to find
def mural(c):
    """A big wave painted as a paper-cut relief, 9.6 x 3.0 m, for a blank wall. Front faces -Y, pivot in the middle at the foot."""
    b = T(60)
    W, H = 9.6, 3.0
    b.rbox((0, -.04, H / 2), (W, .08, H), "@butter", .02)
    for s in (-1, 1):
        b.rbox((s * (W / 2 + .03), -.0475, H / 2), (.16, .225, H + .22), "@oak", .045)      # reaches back to the wall, 6 cm behind the pivot
        b.rbox((0, -.0475, H / 2 + s * (H / 2 + .03)), (W + .22, .225, .16), "@oak", .045)
    x0, x1, z0 = -W / 2 + .03, W / 2 - .03, .04
    y = [-.08]

    def smooth(p, k=5):
        """Curve through the points."""
        out = []
        for i in range(len(p) - 1):
            a, b_, c_, d = [V((*p[min(max(j, 0), len(p) - 1)], 0)) for j in (i - 1, i, i + 1, i + 2)]
            for q in range(k):
                t = q / k
                v = (b_ * 2 + (c_ - a) * t + (a * 2 - b_ * 5 + c_ * 4 - d) * t * t + (b_ * 3 - a - c_ * 3 + d) * t ** 3) / 2
                out.append((v.x, v.y))
        return out + [p[-1]]

    def layer(top, m, step=.022):
        """Everything below the outline top (points from right to left)."""
        b.relief([(x0, z0), (x1, z0)] + [(min(max(u, x0), x1), min(v, H - .06)) for u, v in top], y[0] + .001, y[0] - step, m, .012)
        y[0] -= step
    circle = lambda cx, cz, r, n=24: [(cx + r * math.cos(2 * math.pi * i / n), cz + r * math.sin(2 * math.pi * i / n)) for i in range(n)]
    n = 40
    row = lambda f: [(x1 + (x0 - x1) * i / n, f((x1 + (x0 - x1) * i / n))) for i in range(n + 1)]
    for r, m in ((1.02, "@canvas"), (.72, "@yellow")):
        b.relief(circle(2.35, 1.95, r), y[0] + .001, y[0] - .014, m, .008)
        y[0] -= .014
    layer(smooth([(4.77, .9), (4.0, 1.5), (3.4, 1.15), (2.5, 1.62), (1.4, 1.0), (.4, 1.35), (-.8, .9), (-4.77, .9)], 4), "@blue")
    layer(row(lambda u: .98 + .10 * math.sin(u * 2.2)), "@sky")
    # the wave: a tall back that curls over to the right
    back = [(x0, .3), (x1, .3), (4.4, .42), (3.0, .58), (1.6, .62), (.55, .72), (-.10, 1.0), (-.42, 1.45), (-.38, 1.85), (-.12, 2.10), (.24, 2.14), (.50, 1.98), (.62, 1.72), (.86, 1.98), (.84, 2.28), (.58, 2.58), (.12, 2.78), (-.50, 2.82), (-1.2, 2.66), (-2.0, 2.24), (-2.8, 1.70), (-3.7, 1.24), (x0, 1.02)]
    back = back[:2] + [(min(max(u, x0), x1), min(v, H - .06)) for u, v in smooth(back[1:])[1:]]
    b.relief(back, y[0] + .001, y[0] - .03, "@sea", .014); y[0] -= .03
    for k, m in ((0, "@teal"), (1, "@foam"), (2, "@teal")):                  # bands that follow the curl
        f = .16 + .20 * k
        line = [(-4.4 + .2 * k, 1.02 - f), (-3.5, 1.16 - f), (-2.7, 1.55 - f), (-2.0, 2.02 - f), (-1.35, 2.36 - f), (-.75, 2.50 - f * 1.1), (-.35, 2.48 - f * 1.1)]
        b.stroke(smooth(line[: 7 - k], 4), .085, y[0] + .001, y[0] - .016, m)
    y[0] -= .016
    for i, (u, v, r) in enumerate(((.74, 1.86, .15), (.90, 2.10, .19), (.80, 2.38, .20), (.54, 2.62, .19), (.20, 2.78, .17), (-.18, 2.84, .15), (.56, 1.66, .11), (1.12, 1.92, .08), (1.18, 2.30, .10), (1.02, 2.62, .09), (-.55, 2.84, .12), (1.36, 2.08, .055), (1.34, 2.52, .06))):
        b.relief(circle(u, min(v, H - r - .07), r, 14), y[0] + .001, y[0] - .012 - .004 * (i % 3), "@foam", .010)
    layer(row(lambda u: .52 + .13 * math.sin(u * 1.9 + 1)), "@deep")
    for i in range(9):
        b.stroke([(-4.3 + i * 1.05 + q * .11, .62 + .13 * math.sin((-4.3 + i * 1.05 + q * .11) * 1.9 + 1) - .22) for q in range(5)], .05, y[0] + .001, y[0] - .012, "@sky")
    layer(row(lambda u: .24 + .09 * math.sin(u * 2.7)), "@navy")
    fish = lambda cx, cz, s, m: ([(cx + u * s, cz + v * s) for u, v in ((-.62, .22), (-.42, .06), (-.10, .18), (.22, .19), (.50, .04), (.24, -.14), (-.10, -.13), (-.42, -.02), (-.62, -.20), (-.52, .01))], m)
    for cx, cz, s, m in ((3.3, .62, .95, "@pink"), (-3.4, .52, .75, "@yellow")):
        o, m = fish(cx, cz, s, m)
        b.relief(smooth(o + o[:1], 3)[:-1][::-1], y[0] + .001, y[0] - .03, m, .010)
        b.relief(circle(cx + .33 * s, cz + .05 * s, .035 * s, 8), y[0] - .028, y[0] - .040, "@iron", .004)
    b.make("NC_Town_Mural", c)


def little_library(c):
    b = T(61)
    b.soft((0, 0, .05), (.60, .60, .14), .05, "@stone", n=2)
    b.rbox((0, 0, .62), (.14, .14, 1.05), "@oak", .035)
    b.rbox((0, -.02, 1.13), (.80, .56, .08), "@white", .025)
    for s in (-1, 1):
        b.rbox((s * .37, 0, 1.53), (.06, .50, .76), "@green", .018)
    b.rbox((0, .23, 1.53), (.76, .05, .76), "@green", .015)
    b.rbox((0, 0, 1.54), (.70, .42, .03), "@oak_light", .008)
    x, lv = -.31, 0
    for z in (1.18, 1.56):
        x = -.31
        while x < .27:
            w, h = b.r.uniform(.035, .06), b.r.uniform(.24, .31)
            b.rbox((x + w / 2, -.02, z + h / 2), (w - .004, .25, h), b.r.choice(("@red", "@navy", "@yellow", "@teal", "@pink", "@canvas", "@sage")), .008, 0, 0, b.r.choice((0, 0, 0, .10)))
            x += w + .003
    for s in (-1, 1):                                                        # glass door in a white frame
        b.rbox((s * .335, -.255, 1.53), (.07, .04, .74), "@white", .014)
        b.rbox((0, -.255, 1.53 + s * .335), (.62, .04, .07), "@white", .014)
    b.rbox((0, -.255, 1.53), (.035, .03, .62), "@white", .01)
    b.ball((.285, -.29, 1.50), .024, "@brass", 7, 5)
    gable(b, .47, .33, -.36, .33, 1.95, "@roof_red", board=.10, step=.20, over=.03)
    b.prism([(-.40, 1.90), (.40, 1.90), (0, 2.20)], -.27, .25, "@green", 'y')
    for t in (-1, 1):
        q = [(0, 1.965), (t * .15, 1.985), (t * .15, 2.075), (0, 2.055)]
        b.relief(q[::t], -.27, -.30, "@white", .008)
    b.make("Town_Library", c)
    k = T()
    k.hull((0, 0, 1.05), (.80, .60, 2.1))
    k.make("COL_Town_Library", c)


def chess(c):
    b = T(62)
    b.lathe([(.36, 0, "@stone"), (.36, .06, "@stone"), (.30, .10, "@stone"), (.15, .16, "@stone"), (.13, .55, "@stone"), (.22, .68, "@stone")], 16, sharp=45)
    b.soft((0, 0, .73), (.98, .98, .11), .045, "@stone", n=2)
    s = .095
    for i in range(8):
        for j in range(8):
            b.slab(((i - 3.5) * s, (j - 3.5) * s, .787), (s, s, .006), "@oak_dark" if (i + j) % 2 else "@canvas", "T")
    def man(x, y, m, kind):
        h = (.10, .15, .17, .20)[kind]
        prof = [(.034, 0, m), (.034, .015, m), (.022, .03, m), (.013, h * .62, m), (.022, h * .68, m), (.016, h * .72, m)] + ([(.026, h * .86, m), (.018, h, m), (0, h + .008, m)] if kind != 1 else [(.026, h * .78, m), (.028, h, m), (0, h, m)])
        b.lathe(prof, 9, at(x, y, .79))
    men = ((0, 0, 1), (3, 0, 3), (5, 0, 2), (7, 0, 1), (1, 1, 0), (2, 2, 0), (4, 3, 0), (6, 1, 0), (7, 1, 0))
    for m, f in (("@white", lambda i, j: (i, j)), ("@iron", lambda i, j: (7 - i, 7 - j))):
        for i, j, k in men:
            u, v = f(i, j)
            man((u - 3.5) * s, (v - 3.5) * s, m, k)
    for t in (-1, 1):
        b.lathe([(.24, 0, "@stone"), (.24, .05, "@stone"), (.15, .10, "@stone"), (.13, .36, "@stone"), (.22, .42, "@oak"), (.25, .45, "@oak"), (.23, .49, "@oak"), (0, .49, "@oak")], 16, at(0, t * .88, 0), 45)
    b.make("Town_Chess", c)
    k = T()
    k.hull((0, 0, .39), (.95, .95, .78))
    for t in (-1, 1):
        k.hull((0, t * .88, .24), (.44, .44, .48))
    k.make("COL_Town_Chess", c)


def photo_board(c):
    """A board with a strong orangutan-shaped lifeguard on a surfboard and a hole where the face goes. Front faces -Y."""
    b = T(63)
    W, H, hx, hz, hr, n = 2.1, 2.3, .05, 1.62, .19, 24
    ring = [(hx + hr * math.cos(2 * math.pi * i / n), hz + hr * math.sin(2 * math.pi * i / n)) for i in range(n)]
    edge = []
    for i in range(n):                                                       # the board, cut open round the hole
        a = 2 * math.pi * i / n
        u, v = math.cos(a), math.sin(a)
        t = min((W / 2 - math.copysign(hx, u) * 1) / max(abs(u), 1e-6), ((H + .15 - hz) if v > 0 else (hz - .15)) / max(abs(v), 1e-6))
        edge.append((max(-W / 2, min(W / 2, hx + u * t)), max(.15, min(H + .15, hz + v * t))))
    for q, e in ((n // 8, (W / 2, H + .15)), (3 * n // 8, (-W / 2, H + .15))):
        edge[q] = e
    k5 = min(range(n), key=lambda i: math.hypot(edge[i][0] + W / 2, edge[i][1] - .15)); edge[k5] = (-W / 2, .15)
    k7 = min(range(n), key=lambda i: math.hypot(edge[i][0] - W / 2, edge[i][1] - .15)); edge[k7] = (W / 2, .15)
    for y, s, m in ((-.04, -1, "@sky"), (.04, 1, "@oak_light")):
        for i in range(n):
            j = (i + 1) % n
            b.quad([(ring[i][0], y, ring[i][1]), (edge[i][0], y, edge[i][1]), (edge[j][0], y, edge[j][1]), (ring[j][0], y, ring[j][1])], (0, s, 0), m)
    for i in range(n):
        j = (i + 1) % n
        b.quad([(ring[i][0], -.04, ring[i][1]), (ring[j][0], -.04, ring[j][1]), (ring[j][0], .04, ring[j][1]), (ring[i][0], .04, ring[i][1])], (hx - ring[i][0], 0, hz - ring[i][1]), "@oak")
    for s in (-1, 1):
        b.rbox((s * (W / 2 + .02), 0, H / 2 + .08), (.14, .15, H + .32), "@oak", .04)
        b.rbox((0, 0, H / 2 + .15 + s * (H / 2 + .02)), (W + .16, .15, .13), "@oak", .04)
        b.rbox((s * .85, .42, .72), (.09, .09, 1.55), "@oak_dark", .025, 0, .55)
    R = lambda pts, y0, d, m: b.relief(pts, y0, y0 - d, m, .008)
    oval = lambda cx, cz, a, e, n=20, t=0: [(cx + a * math.cos(q) * math.cos(t) - e * math.sin(q) * math.sin(t), cz + a * math.cos(q) * math.sin(t) + e * math.sin(q) * math.cos(t)) for q in (2 * math.pi * i / n for i in range(n))]
    waves = lambda h, f, a, p: [(-W / 2 + .05, .20), (W / 2 - .05, .20)] + [(W / 2 - .05 - (W - .10) * i / 24, h + a * math.sin(i * f + p)) for i in range(25)]
    R(waves(.92, .8, .05, 0), -.039, .012, "@sea")
    R(oval(.05, .60, .78, .10, 26, .10), -.050, .020, "@yellow")              # surfboard
    b.stroke([(-.62, .535), (.72, .665)], .035, -.069, -.078, "@red")
    for s in (-1, 1):                                                        # legs, trunks, body, arms up
        R(oval(.05 + s * .16, .80, .11, .20), -.052, .030, "@fur")
        R(oval(.05 + s * .47, 1.50, .11, .36, 20, -s * .45), -.052, .030, "@fur")
        R(oval(.05 + s * .64, 1.86, .11, .11, 14), -.052, .036, "@skin:.85")
        R(oval(.05 + s * .20, .635, .14, .07, 14), -.052, .034, "@skin:.85")
    R(oval(.05, 1.16, .34, .33), -.054, .034, "@fur")
    R(oval(.05, 1.12, .22, .23), -.080, .016, "@skin")
    R([(-.24, .98), (-.20, .86), (.02, .84), (.05, .90), (.08, .84), (.30, .86), (.34, .98), (.05, 1.02)], -.082, .018, "@teal")
    for i in range(18):                                                      # a ring of tufts round the hole
        a, e = 2 * math.pi * i / 18, .105
        c0, c1 = (hx + (hr + .015) * math.cos(a), hz + (hr + .015) * math.sin(a)), (hx + (hr + .15) * math.cos(a), hz + (hr + .15) * math.sin(a))
        t = (-math.sin(a) * e / 2, math.cos(a) * e / 2)
        R([(c0[0] - t[0], c0[1] - t[1]), (c0[0] * .45 + c1[0] * .55 - t[0], c0[1] * .45 + c1[1] * .55 - t[1]), c1, (c0[0] * .45 + c1[0] * .55 + t[0], c0[1] * .45 + c1[1] * .55 + t[1]), (c0[0] + t[0], c0[1] + t[1])], -.040, .026, "@fur:%.2f" % (1.06 if i % 2 else .96))
    R(waves(.50, .9, .05, 2), -.045, .035, "@teal")
    R(waves(.34, .7, .045, 4), -.045, .050, "@deep")
    b.stroke([(-.80 + i * .10, 2.12 + .05 * math.sin(i * 1.4)) for i in range(5)], .045, -.040, -.055, "@foam")
    b.make("Town_PhotoBoard", c)
    k = T()
    for s in (-1, 1):
        k.hull((s * (W / 4 + .14), 0, 1.22), (W / 2 - .28, .14, 2.45))
    k.hull((0, 0, .70), (.7, .14, 1.35))
    k.hull((0, 0, 2.15), (.7, .14, .62))
    k.make("COL_Town_PhotoBoard", c)


def giant_chair(c):
    """A garden chair three times too big: seat at 1.35 m."""
    b = T(64)
    rail = [(-1.0, 1.25), (-1.0, .98), (.72, .545), (.98, .776)]             # from the front leg back under the seat
    foot = [(.72, .545), (1.42, 0), (1.80, 0), (1.84, .12), (.98, .776)]     # and on down to the ground behind
    for s in (-1, 1):
        b.rbox((s * 1.05, -.95, .95), (.26, .24, 1.90), "@red", .07)          # front leg
        b.block(rail[:3] + foot[1:], s * 1.05 - .12, s * 1.05 + .12, "@red:.95", .05, 2)
        b.rbox((s * 1.18, -.15, 1.96), (.56, 2.35, .15), "@red:1.05", .065)   # broad arm
        b.rbox((s * 1.05, .95, 1.32), (.20, .22, 1.25), "@red:.95", .06)
        for q in (1.15, 1.45):
            bolt(b, (s * 1.185, -.95, q), (s, 0, 0), .05)
    for i in range(6):                                                       # seat boards, tilted back
        b.rbox((0, -.98 + i * .335, 1.33 - i * .085), (1.98, .315, .11), "@red:%.2f" % (1.02 - .03 * (i % 2)), .045, 0, -.25)
    for i in range(5):                                                       # fan of back boards with round tops
        u = (i - 2) * .385
        h = 2.75 - .13 * abs(i - 2) ** 1.6
        o = T(1)
        o.block([(-.175, 0), (.175, 0), (.185, h - .16), (.12, h - .05), (0, h), (-.12, h - .05), (-.185, h - .16)], -.055, .055, "@red:%.2f" % (1.0 + .04 * (i % 2)), .035, 2, 'y')
        b.merge(o, Matrix.Translation((u * .96, .78, .92)) @ Matrix.Rotation(-.36, 4, 'X') @ Matrix.Rotation(u * .13, 4, 'Y'))
    b.rbox((0, 1.46, 2.42), (1.98, .13, .22), "@red:.92", .05, 0, -.36)
    b.rbox((0, 1.02, 1.30), (1.98, .13, .22), "@red:.92", .05, 0, -.36)
    b.make("Town_GiantChair", c)
    k = T()
    for s in (-1, 1):
        k.hull((s * 1.05, .95, 1.32), (.20, .22, 1.25))
        for part in (rail, foot):
            k.prism(part, s * 1.05 - .12, s * 1.05 + .12, "@red")
        k.hull((s * 1.05, -.95, .95), (.26, .24, 1.90))
        k.hull((s * 1.18, -.15, 1.96), (.56, 2.35, .15))
    k.prism([(-1.13, 1.42), (-1.13, 1.20), (.86, .70), (.86, .92)], -1.0, 1.0, "@red")      # the seat, tilted like its boards
    k.block([(.72, .85), (.90, .80), (1.95, 3.45), (1.80, 3.52)], -.98, .98, "@red", .01, 1)
    k.make("COL_Town_GiantChair", c)


def build():
    c = collection("Town")
    mural(c); little_library(c); chess(c); photo_board(c); giant_chair(c)
    b = T(65)                                                                # to replace Roof_Frame of the café kit, same pivot and hold
    frame(b, 0, 0, 0, 2.86)
    b.lathe([(.082, -.80, "grip"), (.082, .80, "grip")], 14, Matrix.Translation((0, 0, 2.86)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    b.make("Town_RoofFrame", c)
    export(c, "Town.fbx", True)
    out = {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in c.objects if o.type == 'MESH'}
    print("[build]", out)
    return out
