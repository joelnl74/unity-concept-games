"""Orangutan Sandbox art: shared mesh builder, palette and textures (run inside Blender).

Blender space here is X = east, Y = north, Z = up, in metres. Characters and vehicles face -Y.
Everything is generated, so there are no third-party assets.
"""
import math
import os
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

V = Vector
UP = V((0, 0, 1))
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
MODELS = os.environ.get("OSB_MODELS") or os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Resources", "OrangutanSandbox", "Models")
TEX = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Resources", "OrangutanSandbox", "Models", "Textures")
# osb_swing.py makes single pieces for the places to swing from; without it the roofs and the crane draw their own
SWING = os.path.exists(os.path.join(HERE, "osb_swing.py"))

# ---------------------------------------------------------------- palette
# name: (hex colour, roughness, metallic, emission strength, texture, metres per texture tile)
PALETTE = {
    "fur": ("EE6A1F", .9, 0, 0, "fur", 1),                              # painted by fur_uv(), see make_fur()
    "skin_tan": ("F6AE74", .75), "skin_dark": ("A5583E", .8), "sole": ("8A5A4A", .8),
    "shades": ("0E1014", .12), "frame": ("1B1C20", .5), "mouth": ("7E3A26", .8),
    "cart_green": ("3F7F35", .28), "cart_dark": ("23262A", .6), "cream": ("F4E6C6", .55), "tyre": ("2B2B2E", .9),
    "cart_paint": ("5D9C3A", .34), "cart_cream": ("EFD9B0", .6), "lamp_glow": ("FFC873", .4, 0, .35), "banner_navy": ("21408A", .75),
    "hub": ("C9CCD0", .35, .6), "lamp_white": ("FFF6D8", .2, 0, 1.2), "lamp_string": ("FFF6D8", .2, 0, 1.2), "lamp_red": ("E8261C", .25, 0, .7),
    "steel": ("8C949C", .35, .7), "black_metal": ("2C3036", .5, .3), "grip": ("FFC02E", .45),
    "awning_yellow": ("FFA51C", .8), "awning_blue": ("2C5FBF", .8), "awning_red": ("E4503E", .8), "white": ("FBF6EA", .75),
    "concrete": ("C9C4BC", .9, 0, 0, "concrete", 4), "concrete_dark": ("8E8A88", .9, 0, 0, "concrete_dark", 4),
    "cedar": ("B8733C", .8, 0, 0, "cedar", 2.4), "deck": ("A9793F", .85, 0, 0, "deck", 2.4),
    "brick": ("B98A6E", .9, 0, 0, "brick", 2.4), "timber": ("8A5A32", .85), "timber_light": ("C08A4C", .85),
    "asphalt": ("5B5866", .95, 0, 0, "asphalt", 6), "paving": ("D8C8AE", .9, 0, 0, "paving", 4),
    "curb": ("E6DCC8", .9), "paint": ("F7F2E2", .85), "paint_yellow": ("F7B92C", .85),
    "roof": ("A7A3A6", .95, 0, 0, "gravel", 4), "grass": ("689C3A", .95, 0, 0, "grass", 9), "dirt": ("B58A56", .95, 0, 0, "dirt", 5),
    "edge_dirt": ("A0964F", .95, 0, 0, "edge_dirt", 1), "edge_sand": ("B0B870", .95, 0, 0, "edge_sand", 1),                 # see osb_ground.py
    "sand": ("E9D3A0", .95), "rock": ("8D8A92", .95), "rock_dark": ("6E6C78", .95),
    "leaf_lime": ("A9CC30", .8), "hydrangea": ("F795BD", .75), "hydrangea_deep": ("DE5E96", .8),
    "leaf_a": ("5FA32A", .8), "leaf_b": ("7DBB34", .8), "leaf_c": ("47861F", .85), "leaf_dark": ("3E7A26", .9),
    "pine_a": ("3C7238", .9), "pine_b": ("4C883C", .9), "pine_c": ("2B5A36", .9), "bark": ("7B5233", .95),
    "flower_pink": ("F2719E", .7), "flower_yellow": ("FFD13B", .7), "flower_white": ("FFF3F0", .7),
    "glass_dark": ("39576E", .08, .1), "window_lit_a": ("39576E", .08, .1, .02), "window_lit_b": ("39576E", .08, .1, .02), "glass": ("BFE3EE", .05, 0, 0, None, 1, .16),
    "warm_wall": ("E9A95A", .8, 0, .25), "shop_blue": ("7FB6C9", .8, 0, .15), "shop_red": ("C96A52", .8, 0, .15),
    "banner_blue": ("1F5FAE", .75), "sign_dark": ("4A3A35", .7), "sign_red": ("8E3A2B", .7),
    "water": ("2A8FA8", .12), "hull_white": ("F6F4EE", .3), "hull_blue": ("245C9C", .3), "sail": ("EFE8D8", .8),
    "hill_a": ("41703A", 1), "hill_b": ("5F9C74", 1), "mountain": ("6F90BC", 1), "snow": ("F4F8FF", .9),
    "cloud": ("FFFFFF", 1, 0, .3), "roof_red": ("B5574A", .9), "roof_grey": ("5F6B78", .9), "house_cream": ("EBDDC0", .9), "house_blue": ("9DB8C9", .9),
    "cone_orange": ("FF6A1C", .6), "plastic_blue": ("2F77D0", .4), "plastic_red": ("DD3B2E", .4), "plastic_yellow": ("FFC529", .35),
    "banana": ("FFD83A", .55), "apple": ("D92B26", .3), "crate": ("C6934F", .85), "cardboard": ("CFA068", .9),
    "skin_a": ("F0B58C", .7), "skin_b": ("9A613F", .7), "shirt_teal": ("2FA59A", .8), "shirt_yellow": ("F5B62D", .8), "shirt_pink": ("EE6E8E", .8),
    "denim": ("3C5E92", .85), "khaki": ("C2A36B", .85), "hair": ("40281F", .9), "shoe": ("F3EFE6", .7), "bag": ("33557F", .8), "eye": ("17171B", .3),
    # shops: a chart of plain colours painted by osb_shops.make_chart(), and what glows at night (driven by the day and night cycle)
    "shop_colours": ("FFFFFF", .7, 0, 0, "shop", 1), "shop_lamp_glow": ("FFE2A0", .3, 0, 1.2), "shop_window_glow": ("FFC46B", .6, 0, .7), "shop_sign_glow": ("FFF1CF", .6, 0, .25),
}


def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)


def mat(name):
    full = "OS_" + name
    m = bpy.data.materials.get(full)
    if m:
        return m
    p = list(PALETTE[name]) + [None] * 7
    col, rough, metal, emit, tex, _, alpha = p[0], p[1], p[2] or 0, p[3] or 0, p[4], p[5], p[6]
    m = bpy.data.materials.new(full)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    rgb = srgb(col)
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    m.diffuse_color = (*rgb, alpha or 1)
    m.roughness, m.metallic = rough, metal
    if emit:
        b.inputs["Emission Color"].default_value = (*rgb, 1)
        b.inputs["Emission Strength"].default_value = emit
    if alpha:
        b.inputs["Alpha"].default_value = alpha
    if tex:
        t = m.node_tree.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(os.path.join(TEX, "osb_" + tex + ".png"), check_existing=True)
        m.node_tree.links.new(t.outputs[0], b.inputs["Base Color"])
    return m


def pane(x, y, z):
    """The glass of one window of a home. By day they are all the same dark glass. In the evening those of window_lit_a light up,
    later window_lit_b as well (Config/Lamps_WindowsEarly and Lamps_WindowsLate), and some stay dark. The place decides, not
    chance, so a rebuilt house keeps its lit rooms."""
    k = int(abs(math.sin(x * 12.9898 + y * 78.233 + z * 37.719) * 43758.5453)) % 10
    return "window_lit_a" if k < 4 else "window_lit_b" if k < 7 else "glass_dark"


# ---------------------------------------------------------------- textures
def noise(n, cells, seed, octaves=4):
    r = np.random.default_rng(seed)
    out, amp, tot = np.zeros((n, n)), 1.0, 0.0
    for o in range(octaves):
        c = cells * 2 ** o
        g = r.random((c, c))
        t = np.arange(n) * c / n
        i = t.astype(int)
        f = t - i
        f = f * f * (3 - 2 * f)
        a, b = i % c, (i + 1) % c
        gx = g[:, a] * (1 - f) + g[:, b] * f
        out += amp * (gx[a, :] * (1 - f)[:, None] + gx[b, :] * f[:, None])
        tot += amp
        amp *= .5
    return out / tot


def save_tex(name, rgb):
    n = rgb.shape[0]
    img = bpy.data.images.new("tmp", n, rgb.shape[1] if rgb.ndim > 2 else n)
    img.scale(rgb.shape[1], n)
    px = np.ones((n, rgb.shape[1], 4), np.float32)
    px[..., :3] = np.clip(rgb, 0, 1)
    img.pixels.foreach_set(px.ravel())
    img.filepath_raw = os.path.join(TEX, "osb_" + name + ".png")
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


def hexv(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def tint(h, k):
    return hexv(h)[None, None, :] * k[..., None]


def make_textures():
    os.makedirs(TEX, exist_ok=True)
    n = 512
    y, x = np.mgrid[0:n, 0:n]
    r = np.random.default_rng(7)

    def planks(name, h, count, gap):
        row = y * count // n
        tone = r.uniform(.84, 1.12, count)[row]
        shift = r.integers(0, n, count)[row]
        grain = noise(n, 4, 3)[(y * 5) % n, (x // 3 + shift) % n]
        edge = np.minimum(y * count % n, n - y * count % n) / count
        k = tone * (.86 + .26 * grain) * np.where(edge < gap, .55, 1)
        joint = np.abs(((x + shift) % n) - n // 2) < 2
        save_tex(name, tint(h, np.where(joint, k * .62, k)))
    planks("cedar", "C27A41", 10, 2)
    planks("deck", "BE8C52", 8, 3)

    def slabs(name, h, nx, ny, gap, lo, hi, stagger, grout=.72, seed=1):
        row = y * ny // n
        xs = (x + (row % 2) * int(stagger * n / nx)) % n
        col = xs * nx // n
        tone = r.uniform(lo, hi, (ny, nx))[row, col]
        ex = np.minimum(xs * nx % n, n - xs * nx % n) / nx
        ey = np.minimum(y * ny % n, n - y * ny % n) / ny
        k = tone * (.93 + .14 * noise(n, 8, seed))
        save_tex(name, tint(h, np.where(np.minimum(ex, ey) < gap, k * grout, k)))
    slabs("concrete", "D2CBC1", 2, 2, 1.6, .95, 1.03, 0, .8)
    slabs("concrete_dark", "8D8787", 2, 3, 1.6, .93, 1.05, 0, .75)
    slabs("brick", "BC8468", 8, 20, 1.8, .82, 1.12, .5, 1.22, 2)
    slabs("paving", "DCCBB2", 4, 4, 1.8, .92, 1.05, .5, .8, 5)
    a = noise(n, 6, 11)
    s = r.random((n, n))
    save_tex("asphalt", tint("625D6E", .9 + .16 * a + .07 * (s - .5)))
    save_tex("gravel", tint("ADA8A8", .86 + .16 * a + .16 * (s - .5)))
    save_tex("dirt", tint("C1955E", .82 + .34 * noise(n, 8, 21)))
    g = noise(n, 5, 31)[..., None]
    g2 = noise(n, 40, 32, 2)[..., None]
    save_tex("grass", (hexv("568B35") * (1 - g) + hexv("80AF46") * g) * (.9 + .2 * g2))
    import osb_town; osb_town.paint_ground()                              # the ground, walls and roofs of the town, over the plain ones above
    make_water()
    make_sky()
    make_sky_clouds()
    make_fur()


FUR_DARK, FUR_MID, FUR_LIGHT = "B03A10", "EB5E1E", "FB7632"          # root, middle and tip of a tuft
SKIN_DARK, SKIN_LIGHT = "DE9058", "F8B37A"                           # the same for the bare belly


def fur_uv(shade, tone=.5, bare=0):
    """Where a colour of the coat is in the fur texture. shade: 0 deep between the tufts, 1 at a tip. tone: 0 redder, 1 more
    yellow, so that neighbours differ. bare: 0 fur, 1 belly skin, with everything in between."""
    x = .06 + .30 * tone
    return x + (.94 - x) * min(max(bare, 0), 1), .04 + .92 * min(max(shade, 0), 1)


def make_fur(n=128):
    """A chart of smooth colours instead of a picture of hair: every corner of the coat picks one with fur_uv(). So a tuft can go
    from dark to light and the belly can fade into the fur with one material and no hard edges."""
    y, x = np.mgrid[0:n, 0:n] / (n - 1)
    x, y = np.clip((x - .06) / .88, 0, 1)[..., None], np.clip((y - .04) / .92, 0, 1)[..., None]

    def ramp(*stops):
        k = np.array([hexv(s) for s in stops])
        i = np.minimum((y * (len(k) - 1)).astype(int), len(k) - 2)[..., 0]
        f = y * (len(k) - 1) - i[..., None]
        return k[i] * (1 - f) + k[i + 1] * f
    tone = np.clip(x / .34, 0, 1) - .5
    fur = ramp(FUR_DARK, FUR_MID, FUR_LIGHT) * (1 + tone * np.array([.03, .08, .08]))
    bare = np.clip((x - .34) / .60, 0, 1)
    save_tex("fur", fur * (1 - bare) + ramp(SKIN_DARK, SKIN_LIGHT) * bare)


def make_water(n=512):
    """Data for Water.shader, not a picture: red and green are the slope of small waves, blue their height and alpha a net of
    bright cells for foam and for light on the sand. Import it as linear. Tiles in both directions."""
    r = np.random.default_rng(23)
    f = np.fft.fftfreq(n, 1 / n)
    kx, ky = np.meshgrid(f, f)
    k = np.hypot(kx, ky)
    wind = .35 + .65 * np.abs(np.cos(np.arctan2(ky, kx) - .6)) ** 2
    amp = np.where((k > 1.5) & (k < 60), np.maximum(k, 1) ** -2.15 * np.exp(-(k / 34) ** 2) * wind, 0)
    h = np.real(np.fft.ifft2(amp * np.exp(2j * math.pi * r.random((n, n)))))
    h /= h.std()
    h = h + .22 * (h * h - 1)                                               # sharper crests, flatter troughs
    dy, dx = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2, (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2
    s = max(dx.std(), dy.std()) * 6
    y, x = np.mgrid[0:n, 0:n]
    wx, wy = x + 9 * h, y + 9 * np.roll(h, n // 3, 1)                       # bend the net so it does not look like tiles
    pts = r.random((40, 2)) * n
    d = np.stack([np.hypot((np.abs(wx - p[0]) + n / 2) % n - n / 2, (np.abs(wy - p[1]) + n / 2) % n - n / 2) for p in pts])
    d = np.sort(np.partition(d, 1, axis=0)[:2], axis=0)
    net = np.clip(1 - (d[1] - d[0]) / 15, 0, 1) ** 1.6
    px = np.stack([.5 + dx / s, .5 + dy / s, .5 + h / 7, net], -1).astype(np.float32)
    img = bpy.data.images.new("tmp", n, n, alpha=True)
    img.colorspace_settings.name = 'Non-Color'
    img.alpha_mode = 'CHANNEL_PACKED'
    img.pixels.foreach_set(np.clip(px, 0, 1).ravel())
    img.filepath_raw = os.path.join(TEX, "osb_water.png")
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


# Where the sun stands, as in SandboxLight.cs: that file turns the light by (pitch, yaw, 0) in degrees.
SUN_PITCH, SUN_YAW = 46, 42


def sky_clouds(w, h, r):
    """The painted clouds without a colour: how much the high veil covers, how much the cumulus covers, and how light it is."""
    el = np.degrees((np.arange(h) + .5) / h * math.pi - math.pi / 2)[:, None]
    # thin high cloud, stretched along the wind
    n = noise(w, 3, 61, 5)
    ys, xs = np.mgrid[0:h, 0:w]
    streak = n[ys * 14 % w, xs]
    veil = np.clip((streak - .53) * 4.2, 0, 1) * np.interp(el, [12, 26, 48, 70], [0, 1, 1, 0]) * .42
    # cumulus: overlapping puffs on a flat base, white on top and blue-grey underneath
    mask, tone = np.zeros((h, w)), np.zeros((h, w))
    for i in range(18):
        cu, base_el = (i + r.uniform(.1, .9)) / 18 * w, r.uniform(4, 15)
        size = r.uniform(2.6, 5.4) * (.6 + base_el / 16)
        by = (base_el + 90) / 180 * h
        for j in range(16):
            t = r.uniform(-1, 1)
            rad = size * r.uniform(.28, .52) * (1.1 - .75 * abs(t)) / 180 * h
            cx, cy = cu + t * size * 1.5 / 180 * h, by + rad * r.uniform(.1, .75) + (1 - abs(t)) * size * .22 / 180 * h
            y0, y1 = int(max(by, cy - rad - 2)), int(cy + rad + 3)
            yy, xx = np.mgrid[y0:y1, int(cx - rad - 2):int(cx + rad + 3)]
            e = np.hypot(xx - cx, yy - cy) / rad
            m = np.clip((1 - e) * rad / 1.6, 0, 1) * np.clip((yy - by) / 1.5, 0, 1)
            lit = np.clip(.30 + .55 * (yy - by) / (size * .8 / 180 * h) + .30 * (yy - cy) / rad, 0, 1)
            xx = xx % w
            tone[yy, xx] = tone[yy, xx] * (1 - m) + lit * m
            mask[yy, xx] = np.maximum(mask[yy, xx], m)
    return veil, mask, tone


def make_sky(w=2048, h=1024):
    """Equirectangular daylight sky: deep blue overhead, pale at the horizon, a warm glow round the sun, thin high
    cloud and a low bank of flat-based cumulus. Row 0 is straight down."""
    r = np.random.default_rng(17)
    lat = (np.arange(h) + .5) / h * math.pi - math.pi / 2
    lon = math.pi - (np.arange(w) + .5) / w * 2 * math.pi                 # Unity's panorama: u = 0.5 - atan2(z, x) / 2 pi
    el = np.degrees(lat)[:, None]
    stops = [(-90, "7FA9C4"), (-6, "A9CFE4"), (0, "D9EEF6"), (5, "BFE3F8"), (16, "82C1F2"), (38, "3F92E4"), (90, "1C62C4")]
    base = np.stack([np.interp(el[:, 0], [q[0] for q in stops], [hexv(q[1])[k] for q in stops]) for k in range(3)], 1)
    sky = np.repeat(base[:, None, :], w, axis=1)
    # glow round the sun
    p, y = math.radians(SUN_PITCH), math.radians(SUN_YAW)
    sun = np.array([-math.sin(y) * math.cos(p), math.sin(p), -math.cos(y) * math.cos(p)])
    d = np.cos(lat)[:, None] * (np.cos(lon)[None, :] * sun[0] + np.sin(lon)[None, :] * sun[2]) + np.sin(lat)[:, None] * sun[1]
    ang = np.degrees(np.arccos(np.clip(d, -1, 1)))
    glow = (.55 * np.exp(-ang / 9) + .22 * np.exp(-ang / 34))[..., None]
    sky = sky + (hexv("FFF3D2") - sky) * np.clip(glow, 0, 1)
    sky = np.where((ang < 1.6)[..., None], 1.0, sky)
    veil, mask, tone = sky_clouds(w, h, r)
    sky = sky + (1 - sky) * veil[..., None]
    cloud = hexv("B4CFE8") * (1 - tone[..., None]) + hexv("FFFFFF") * tone[..., None]
    sky = sky + (cloud - sky) * (mask * .93)[..., None]
    save_tex("sky", sky + (r.random((h, w, 1)) - .5) / 255)                # the grain hides banding


def make_sky_clouds(w=2048, h=1024):
    """The same clouds as in make_sky, for the sky that changes with the hour (PaintedSky.shader), which colours them itself.
    Red: cover of the cumulus. Green: how light it is. Blue: cover of the high veil."""
    veil, mask, tone = sky_clouds(w, h, np.random.default_rng(17))
    for _ in range(6):                                                    # carry the tone past the edge, or filtering darkens it
        near = np.max([np.roll(tone, d, a) for d, a in ((1, 0), (-1, 0), (1, 1), (-1, 1))], axis=0)
        tone = np.where(mask > .02, tone, np.maximum(tone, near))
    save_tex("clouds", np.stack([mask, tone, veil], 2))


# ---------------------------------------------------------------- builder
class B:
    """Collects closed primitives, then makes one object with world-scale box UVs."""

    def __init__(self, seed=1):
        self.v, self.f, self.m, self.s, self.mats = [], [], [], [], []
        self.inside = []
        self.r = random.Random(seed)

    def lining(self, first, centre=(0, 0, 0)):
        """The faces added since first are seen from within, such as the inside of a hat. make() would turn an open shell outward."""
        self.inside.append((first, len(self.f), V(centre)))

    def mi(self, m):
        if m not in self.mats:
            self.mats.append(m)
        return self.mats.index(m)

    def add(self, vs, fs, m, smooth=False, xf=None):
        o = len(self.v)
        self.v += [xf @ V(p) for p in vs] if xf else [V(p) for p in vs]
        i = self.mi(m)
        for f in fs:
            self.f.append([o + k for k in f])
            self.m.append(i)
            self.s.append(smooth)

    def box(self, c, size, m, rz=0, bev=.03, rx=0, ry=0):
        h = [s / 2 for s in size]
        bev = min(bev, min(h) * .45)
        vs, ix = [], {}
        for a in range(3):
            for sx in (-1, 1):
                for sy in (-1, 1):
                    for sz in (-1, 1):
                        s = (sx, sy, sz)
                        ix[(a, s)] = len(vs)
                        vs.append([s[k] * (h[k] - (0 if k == a else bev)) for k in range(3)])
        fs = []
        for a in range(3):
            b, c2 = (a + 1) % 3, (a + 2) % 3
            for sg in (-1, 1):
                q = []
                for u, w in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    s = [0, 0, 0]
                    s[a], s[b], s[c2] = sg, u, w
                    q.append(ix[(a, tuple(s))])
                fs.append(q)
            for u in (-1, 1):
                for w in (-1, 1):
                    q = []
                    for ax, t in ((a, -1), (a, 1), (b, 1), (b, -1)):
                        s = [0, 0, 0]
                        s[a], s[b], s[c2] = u, w, t
                        q.append(ix[(ax, tuple(s))])
                    fs.append(q)
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    fs.append([ix[(a, (sx, sy, sz))] for a in range(3)])
        xf = Matrix.Translation(V(c)) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Rotation(ry, 4, 'Y') @ Matrix.Rotation(rx, 4, 'X')
        self.add(vs, fs, m, False, xf)

    def cyl(self, p0, p1, r0, r1=None, m="steel", n=10, smooth=True):
        p0, p1 = V(p0), V(p1)
        r1 = r0 if r1 is None else r1
        d = (p1 - p0).normalized()
        a = d.orthogonal().normalized()
        b = d.cross(a)
        o = len(self.v)
        vs = []
        for p, r in ((p0, r0), (p1, r1)):
            for i in range(n):
                t = 2 * math.pi * i / n
                vs.append(p + (a * math.cos(t) + b * math.sin(t)) * r)
        self.add(vs, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], m, smooth)
        i = self.mi(m)
        self.f += [[o + k for k in range(n)][::-1], [o + n + k for k in range(n)]]
        self.m += [i, i]
        self.s += [False, False]

    def pipe(self, pts, r, m, n=8):
        for a, b in zip(pts, pts[1:]):
            self.cyl(a, b, r, r, m, n)

    def ring(self, c, axis, R, r, m, n=20, k=8):
        """Torus."""
        axis = V(axis).normalized()
        a = axis.orthogonal().normalized()
        b = axis.cross(a)
        vs, fs = [], []
        for i in range(n):
            t = 2 * math.pi * i / n
            d = a * math.cos(t) + b * math.sin(t)
            for j in range(k):
                u = 2 * math.pi * j / k
                vs.append(V(c) + d * (R + r * math.cos(u)) + axis * r * math.sin(u))
                fs.append([i * k + j, ((i + 1) % n) * k + j, ((i + 1) % n) * k + (j + 1) % k, i * k + (j + 1) % k])
        self.add(vs, fs, m, True)

    def ball(self, c, rad, m, seg=12, rings=8, jitter=0, smooth=True, xf=None):
        if not hasattr(rad, "__len__"):
            rad = (rad,) * 3
        vs = [V((0, 0, -rad[2]))]
        for i in range(1, rings):
            p = -math.pi / 2 + math.pi * i / rings
            for j in range(seg):
                t = 2 * math.pi * j / seg
                k = 1 + self.r.uniform(-jitter, jitter)
                vs.append(V((rad[0] * math.cos(p) * math.cos(t) * k, rad[1] * math.cos(p) * math.sin(t) * k, rad[2] * math.sin(p) * k)))
        vs.append(V((0, 0, rad[2])))
        fs = [[0, 1 + (j + 1) % seg, 1 + j] for j in range(seg)]
        for i in range(rings - 2):
            for j in range(seg):
                a, b = 1 + i * seg + j, 1 + i * seg + (j + 1) % seg
                fs.append([a, b, b + seg, a + seg])
        t = 1 + (rings - 2) * seg
        fs += [[t + j, t + (j + 1) % seg, len(vs) - 1] for j in range(seg)]
        x = Matrix.Translation(V(c))
        self.add(vs, fs, m, smooth, x @ xf if xf else x)

    def prism(self, pts, a0, a1, m, axis='x', smooth=False):
        """Extrude a 2D outline. axis x: pts are (y,z); axis y: (x,z); axis z: (x,y)."""
        def p(u, w, a):
            return (a, u, w) if axis == 'x' else (u, a, w) if axis == 'y' else (u, w, a)
        n = len(pts)
        vs = [p(u, w, a0) for u, w in pts] + [p(u, w, a1) for u, w in pts]
        fs = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n))[::-1], list(range(n, 2 * n))]
        self.add(vs, fs, m, smooth)

    def tuft(self, b, d, n, L, W, lift, m):
        """One pointed, slightly curved fur tuft or leaf."""
        b, d, n = V(b), V(d).normalized(), V(n).normalized()
        s = d.cross(n).normalized()
        q = b + d * L * .4 + n * lift * .8
        vs = [b - s * W * .28, b + s * W * .28, q - s * W * .5, q + s * W * .5, b + n * W * .22, q + n * W * .2, b + d * L + n * lift * .55]
        self.add(vs, [[0, 2, 5, 4], [4, 5, 3, 1], [2, 6, 5], [5, 6, 3], [0, 1, 3, 2], [2, 3, 6], [0, 4, 1]], m)

    def leaf(self, b, tip, n, W, lift, base, end, puff=.2):
        """One large pointed fur leaf from b to tip: rounded across, smooth on top so it catches the light as a single
        shape. The part under the next row is darker, which separates the layers without needing ambient occlusion."""
        b, tip, n = V(b), V(tip), V(n).normalized()
        d = tip - b
        s = d.cross(n).normalized()
        n = s.cross(d).normalized()
        o = len(self.v)
        for t, w in ((0, .34), (.30, .50), (.64, .40)):
            c = b + d * t + n * lift * t ** 1.4
            self.v += [c - s * W * w, c + n * W * puff * (w * 2), c + s * W * w]
        self.v.append(tip + n * lift * .8)
        for r, m in ((0, base), (1, end)):
            i = o + r * 3
            for q in ((i, i + 1, i + 4, i + 3), (i + 1, i + 2, i + 5, i + 4)):
                self.f.append(list(q)); self.m.append(self.mi(m)); self.s.append(True)
        i = o + 6
        for q, m, sm in (((i, i + 1, i + 3), end, True), ((i + 1, i + 2, i + 3), end, True), ((o, o + 2, o + 1), base, False),
                         ((o, o + 3, o + 5, o + 2), base, False), ((o + 3, i, i + 2, o + 5), base, False), ((i, i + 3, i + 2), base, False)):
            self.f.append(list(q)); self.m.append(self.mi(m)); self.s.append(sm)

    def lock(self, at, L, W, lift, thick, m="fur", shade=(.42, .95), tone=.5, bare=(0, 0)):
        """One tuft of fur: a thin pointed leaf, softly arched across, that lies on the body and lifts its tip a little. at(u, s)
        gives the point and the normal of the body u metres sideways and s metres along the tuft, so it follows what it grows on.
        lift is how far the tip stands off, thick how high the middle is. shade and bare are the colours at root and tip, see
        fur_uv(). The half that can be seen is closed below. 27 triangles. The normal of the body at every point is kept in
        self.grain and the colour in self.paint, see soften()."""
        self.grain, self.paint = getattr(self, "grain", {}), getattr(self, "paint", {})
        o, i = len(self.v), self.mi(m)

        def point(u, t, up, dark=0):
            p, n = at(u, t * L)
            self.grain[len(self.v)] = n
            k = t * t * (3 - 2 * t)
            self.paint[len(self.v)] = fur_uv(shade[0] + (shade[1] - shade[0]) * k - dark, tone, bare[0] + (bare[1] - bare[0]) * k)
            self.v.append(p + n * up)
        rows = ((0, .27, .6), (.17, .41, 1), (.36, .495, 1), (.55, .465, 1), (.73, .335, .95), (.89, .155, .8))
        for t, w, h in rows:
            up = lift * t ** 1.4 * (1 - .22 * t ** 3) - .006 * (1 - t) ** 3                       # the root sits in the skin
            for u in (-1, 0, 1):
                point(u * w * W, t, up + (0 if u else thick * h), .05 if u else 0)
        point(0, 1, lift * .72)
        for r in range(len(rows) - 1):
            for k in range(2):
                a = o + r * 3 + k
                self.f.append([a, a + 1, a + 4, a + 3]); self.m.append(i); self.s.append(True)
        a = o + 3 * len(rows) - 3
        for q in ([a, a + 1, a + 3], [a + 1, a + 2, a + 3], [a + 2, a, a + 3], [a - 6, a - 3, a - 1, a - 4], [a - 3, a, a + 2, a - 1]):
            self.f.append(q); self.m.append(i); self.s.append(True)

    def soften(self, ob, k):
        """Leans the normals of all tufts towards the body they grow on, 0 to 1, so a coat of fur is lit as one soft shape, and
        gives the coat its colours. Points without a colour of their own are skin between the tufts."""
        me = ob.data
        normals = [v.normal.copy() for v in me.vertices]
        for i, n in getattr(self, "grain", {}).items():
            normals[i] = (normals[i] * (1 - k) + n * k).normalized()
        for i, n in getattr(self, "exact", {}).items():
            normals[i] = n
        flat = [not p.use_smooth for p in me.polygons]
        loops = [None] * len(me.loops)
        uv, paint, coat = me.uv_layers[0].data, getattr(self, "paint", {}), self.mats.index("fur") if "fur" in self.mats else -1
        for p in me.polygons:
            for i in p.loop_indices:
                loops[i] = p.normal if flat[p.index] else normals[me.loops[i].vertex_index]
                if p.material_index == coat:
                    uv[i].uv = paint.get(me.loops[i].vertex_index) or fur_uv(.46)
        me.normals_split_custom_set(loops)

    def leaves(self, c, rad, count, mats, size=.35, core="leaf_dark", droop=.5):
        c = V(c)
        rad = V(rad) if hasattr(rad, "__len__") else V((rad,) * 3)
        if core:
            self.ball(c, rad * .86, core, 9, 6, .08, False)
        for _ in range(count):
            z = self.r.uniform(-.75, 1)
            t = self.r.uniform(0, 2 * math.pi)
            k = math.sqrt(1 - z * z)
            n = V((k * math.cos(t), k * math.sin(t), z))
            p = c + V((n.x * rad.x, n.y * rad.y, n.z * rad.z)) * self.r.uniform(.8, 1)
            d = V((self.r.uniform(-1, 1), self.r.uniform(-1, 1), self.r.uniform(-1, .5) - droop)) + n * .55
            d = d - n * d.dot(n) * .5
            if d.length < .1:
                continue
            L = size * self.r.uniform(.7, 1.25)
            self.tuft(p, d, n + V((.01, .02, .03)), L, L * .55, L * .25, self.r.choice(mats))

    def strip(self, pts, half, z, m, lift=0):
        """Flat ribbon along pts [(x,y[,z])]; not closed, faces up."""
        vs, fs = [], []
        for i, p in enumerate(pts):
            a, b = V(pts[max(i - 1, 0)][:2]), V(pts[min(i + 1, len(pts) - 1)][:2])
            t = (b - a).normalized()
            s = V((-t.y, t.x))
            h = (p[2] if len(p) > 2 else z) + lift
            lo, hi = half if hasattr(half, "__len__") else (-half, half)
            vs += [(p[0] + s.x * lo, p[1] + s.y * lo, h), (p[0] + s.x * hi, p[1] + s.y * hi, h)]
        for i in range(len(pts) - 1):
            fs.append([2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1])
        self.add(vs, fs, m)

    def make(self, name, coll, parent=None, origin=(0, 0, 0), recalc=True, bevel=0):
        o = V(origin)
        me = bpy.data.meshes.new(name)
        me.from_pydata([p - o for p in self.v], [], self.f)
        for m in self.mats:
            me.materials.append(mat(m))
        me.polygons.foreach_set("material_index", self.m)
        me.polygons.foreach_set("use_smooth", self.s)
        if recalc:
            bm = bmesh.new()
            bm.from_mesh(me)
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            bm.faces.ensure_lookup_table()
            for first, end, centre in self.inside:
                for f in bm.faces[first:end]:
                    if f.normal.dot(f.calc_center_median() - centre) > 0:
                        f.normal_flip()
            bm.to_mesh(me)
            bm.free()
        me.update()
        # box UVs in world metres
        n = len(me.loops)
        lv = np.empty(n, np.int32)
        me.loops.foreach_get("vertex_index", lv)
        co = np.empty(len(me.vertices) * 3, np.float32)
        me.vertices.foreach_get("co", co)
        co = co.reshape(-1, 3)[lv] + np.array(o)
        pn = np.empty(len(me.polygons) * 3, np.float32)
        me.polygons.foreach_get("normal", pn)
        tot = np.empty(len(me.polygons), np.int32)
        me.polygons.foreach_get("loop_total", tot)
        mi = np.empty(len(me.polygons), np.int32)
        me.polygons.foreach_get("material_index", mi)
        pn = np.abs(np.repeat(pn.reshape(-1, 3), tot, axis=0))
        tile = np.array([(list(PALETTE[m]) + [None] * 7)[5] or 1 for m in self.mats], np.float32)[np.repeat(mi, tot)]
        ax = np.argmax(pn, axis=1)
        uv = np.where((ax == 2)[:, None], co[:, [0, 1]], np.where((ax == 1)[:, None], co[:, [0, 2]], co[:, [1, 2]])) / tile[:, None]
        me.uv_layers.new(name="UVMap").data.foreach_set("uv", uv.astype(np.float32).ravel())
        shade = getattr(self, "shade", None)
        if shade:                                                             # read by Foliage.shader: red is how open to the sky, green how much it sways
            px = np.ones((len(self.v), 4), np.float32); px[:, 1] = 0          # what is not marked stays still
            for i, (open_, sway) in shade.items():
                px[i, 0], px[i, 1] = open_, sway
            me.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT').data.foreach_set("color", px.ravel())
        ob = bpy.data.objects.new(name, me)
        coll.objects.link(ob)
        ob.location = o
        if parent:
            ob.parent = parent
            ob.location = o - world(parent)
        if bevel:
            md = ob.modifiers.new("Bevel", 'BEVEL')
            md.width, md.segments, md.limit_method, md.angle_limit = bevel, 2, 'ANGLE', math.radians(35)
        return ob


def world(ob):
    p = V((0, 0, 0))
    while ob:
        p += ob.location
        ob = ob.parent
    return p


def empty(name, p, coll, parent=None):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = .25
    e.empty_display_type = 'SPHERE' if name.startswith("GRAB") else 'PLAIN_AXES'
    coll.objects.link(e)
    e.location = V(p) - (world(parent) if parent else V((0, 0, 0)))
    if parent:
        e.parent = parent
    return e


def collection(name):
    c = bpy.data.collections.get(name)
    if c:
        for o in list(c.objects):
            me = o.data
            bpy.data.objects.remove(o)
            if me and me.users == 0 and isinstance(me, bpy.types.Mesh):
                bpy.data.meshes.remove(me)
    else:
        c = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(c)
    return c


def export(coll, filename, bake):
    os.makedirs(MODELS, exist_ok=True)
    lc = bpy.context.view_layer.layer_collection.children[coll.name]
    lc.exclude = lc.hide_viewport = coll.hide_viewport = False      # a hidden collection would export empty
    bpy.ops.object.select_all(action='DESELECT')
    for o in coll.objects:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, filename), use_selection=True, object_types={'MESH', 'EMPTY'},
                             axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             bake_space_transform=bake, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                             add_leaf_bones=False, bake_anim=False, path_mode='RELATIVE', colors_type='LINEAR')
