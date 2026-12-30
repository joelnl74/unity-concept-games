"""Pictures for the effects: six-way lit flipbooks of a dust puff and of a splash, a glint and a wind streak.

Needs only numpy, so Blender's own Python runs it without Blender:

    "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" osb_fx_textures.py [folder]

A six-way flipbook holds how the cloud looks when it is lit from the right, top and back (file _p, with the opacity in
alpha) and from the left, bottom and front (file _n). Unity mixes those with the sun, the lamps and the sky, so one puff is
right at noon, at sunset and under a street lamp. The clouds are fields of density made here; the light is followed through
them along the six axes, which is a running sum along each side of the grid.
"""
import os
import struct
import sys
import zlib
from multiprocessing import Pool

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Games", "OrangutanSandbox", "Vfx", "Textures")
CELL, SIDE = 256, 8                 # pixels per frame, frames per row and column
WIDE, DEPTH = 192, 96               # the block of air a cloud is worked out in: points across, points deep
FRAMES = SIDE * SIDE


def save(path, rgba):
    """rgba: height x width x 4, 0 to 1, first row at the top."""
    data = (np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8)
    h, w = data.shape[:2]
    raw = b"".join(b"\0" + data[y].tobytes() for y in range(h))

    def chunk(kind, body):
        return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body))

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b""))


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def grid():
    """x to the right, y up, z towards the viewer, each -1 to 1. Order of the axes: y, x, z. Every second point: the shapes
    are smooth, so finer() fills in the rest and only the edge and the light are worked out on all of them."""
    line = (np.arange(WIDE // 2, dtype=np.float32) + 0.5) / (WIDE // 2) * 2 - 1
    deep = (np.arange(DEPTH // 2, dtype=np.float32) + 0.5) / (DEPTH // 2) * 2 - 1
    return np.meshgrid(line, line, deep, indexing="ij")


def finer(a, axes=(0, 1, 2), size=None):
    """Straight lines between the points, to twice as many of them or to a given number."""
    for axis in axes:
        n = a.shape[axis]
        m = size or n * 2
        at = np.clip((np.arange(m, dtype=np.float32) + 0.5) * n / m - 0.5, 0, n - 1)
        lo = np.minimum(at.astype(np.int32), n - 2)
        share = (at - lo).reshape([-1 if i == axis else 1 for i in range(a.ndim)])
        a = np.take(a, lo, axis) * (1 - share) + np.take(a, lo + 1, axis) * share
    return a


def value_noise(seed, cells):
    """A block of smooth noise that repeats, sampled by lookup()."""
    return np.random.default_rng(seed).random((cells, cells, cells), dtype=np.float32)


def lookup(block, x, y, z):
    n = block.shape[0]
    out = 0
    fx, fy, fz = (np.floor(v).astype(np.int32) for v in (x, y, z))
    tx, ty, tz = (smooth(0, 1, v - f) for v, f in ((x, fx), (y, fy), (z, fz)))
    for i in (0, 1):
        for j in (0, 1):
            for k in (0, 1):
                w = (tx if i else 1 - tx) * (ty if j else 1 - ty) * (tz if k else 1 - tz)
                out = out + w * block[(fx + i) % n, (fy + j) % n, (fz + k) % n]
    return out


def light(density, thick, through):
    """density: y, x, z. Returns the lit pictures (right, top, back, left, bottom, front) and the opacity."""
    step = 2.0 / DEPTH
    wide = 2.0 / WIDE
    d = density * thick

    def reach(axis, flip, size):
        a = np.flip(d, axis) if flip else d
        s = np.cumsum(a, axis, dtype=np.float32) * size - a * size * 0.5
        s = np.flip(s, axis) if flip else s
        # light that is scattered more than once gets deeper into the cloud: a second, slower fading share stands for it
        return (1 - through) * np.exp(-s) + through * np.exp(-s * 0.22)

    seen = np.flip(np.cumsum(np.flip(d, 2), 2, dtype=np.float32), 2) * step - d * step      # between here and the viewer
    share = np.exp(-seen) * (1 - np.exp(-d * step))
    alpha = share.sum(2)
    pictures = [(reach(axis, flip, size) * share).sum(2) for axis, flip, size in
                ((1, True, wide), (0, True, wide), (2, False, step), (1, False, wide), (0, False, wide), (2, True, step))]
    return pictures, alpha


def spread(colour, alpha):
    """Carries the colour of the cloud out over its edge, so that no dark rim shows where the picture is filtered."""
    c, a = colour * alpha[..., None], alpha.copy()
    out, done = c.copy(), a.copy()
    for size in (2, 4, 8, 16, 32):
        cc, aa = c, a
        for axis in (0, 1):
            cc = sum(np.roll(cc, s, axis) for s in range(-size, size + 1, max(1, size // 2)))
            aa = sum(np.roll(aa, s, axis) for s in range(-size, size + 1, max(1, size // 2)))
        gap = np.clip(1 - done * 12, 0, 1)
        out += cc / np.maximum(aa, 1e-4)[..., None] * gap[..., None] * np.minimum(1, aa * 50)[..., None]
        done = done + gap * np.minimum(1, aa * 50)
    return out / np.maximum(done, 1e-4)[..., None]


# ---------------------------------------------------------------- the clouds

def puff(frame):
    """Round lumps that burst apart, swell and are then eaten away from the outside: soft clay, not fog."""
    t = frame / (FRAMES - 1)
    y, x, z = grid()
    rng = np.random.default_rng(5)
    count = 46
    k = np.arange(count) + 0.5                                      # evenly over a ball, so no side of it stays empty
    up = 1 - 2 * k / count
    turn = k * np.pi * (1 + 5 ** 0.5)
    flat = np.sqrt(1 - up * up)
    way = np.stack([np.cos(turn) * flat, up, np.sin(turn) * flat], 1) + rng.normal(size=(count, 3)) * 0.16
    far = np.where(np.arange(count) % 3 == 0, 0.45, 0.86) + 0.16 * rng.random(count)
    size = 0.15 + 0.13 * rng.random(count) ** 1.5
    out = 1 - (1 - t) ** 3.4
    field = np.zeros_like(x)
    for i in range(count):
        c = way[i] * far[i] * (0.13 + 0.47 * out) + np.array([0, 0.05 * t, 0])
        r = size[i] * (0.62 + 0.86 * out + 0.10 * t)
        q = 1 - ((x - c[0]) ** 2 + (y - c[1]) ** 2 + (z - c[2]) ** 2) / (r * r)
        field += np.exp(np.clip(q, -3, 1) * 6.0)
    field = np.log(field) / 6.0                                     # a soft union: lumps flow into each other
    pull = 1 / (0.6 + 0.6 * out)                                    # the noise moves out with the lumps
    n1 = lookup(value_noise(3, 16), x * 2.6 * pull + 5, y * 2.6 * pull + 5 - t * 0.5, z * 2.6 * pull + 5)
    n2 = lookup(value_noise(4, 16), x * 6.0 * pull + 5, y * 6.0 * pull + 5 - t * 0.9, z * 6.0 * pull + 5)
    ragged = (n1 - 0.5) * 0.66 + (n2 - 0.5) * 0.42
    eaten = smooth(0.12, 1.0, t)
    shape = field + ragged * (0.34 + 1.25 * eaten) - eaten * 1.12
    shape = np.minimum(shape, (0.96 - np.sqrt(x * x + y * y)) * 8)
    density = smooth(-0.06, 0.32 + 0.24 * eaten, finer(shape))
    return density, 26.0 * (1 - 0.84 * smooth(0.25, 1, t)), 0.42


def splash(frame):
    """Water thrown up in a ragged ring: a skirt with tongues that stretch, break into beads and fall back."""
    t = frame / (FRAMES - 1)
    rng = np.random.default_rng(23)
    line = (np.arange(WIDE, dtype=np.float32) + 0.5) / WIDE * 2 - 1
    deep = (np.arange(DEPTH, dtype=np.float32) + 0.5) / DEPTH * 2 - 1
    field = np.zeros((WIDE, WIDE, DEPTH), np.float32)
    hard = 5.0

    def bead(c, r):
        lo = [np.searchsorted(a, v - r * 1.45) for a, v in ((line, c[1]), (line, c[0]), (deep, c[2]))]
        hi = [np.searchsorted(a, v + r * 1.45) for a, v in ((line, c[1]), (line, c[0]), (deep, c[2]))]
        if min(h - l for l, h in zip(lo, hi)) <= 0:
            return
        yy, xx, zz = np.meshgrid(line[lo[0]:hi[0]], line[lo[1]:hi[1]], deep[lo[2]:hi[2]], indexing="ij", sparse=True)
        q = 1 - ((xx - c[0]) ** 2 + (yy - c[1]) ** 2 + (zz - c[2]) ** 2) / (r * r)
        field[lo[0]:hi[0], lo[1]:hi[1], lo[2]:hi[2]] += np.maximum(np.exp(q * hard) - np.exp(-hard), 0)

    tongues, beads = 13, 34
    for i in range(tongues):
        turn = (i + 0.5 * rng.random()) / tongues * 2 * np.pi
        lean, power, fat = 0.36 + 0.26 * rng.random(), 2.15 + 1.35 * rng.random(), 0.060 + 0.022 * rng.random()
        twist = (rng.random() - 0.5) * 0.5
        off = rng.normal(size=(beads, 3)) * 0.05
        lump = 0.75 + 0.5 * rng.random(beads)
        for j in range(beads):
            k = j / (beads - 1)                                     # 0 at the foot of the tongue, 1 at its tip
            v = power * (0.22 + 0.78 * k)
            up = -0.82 + v * t - 3.0 * t * t
            if up < -0.87:
                continue
            wide = 0.15 + lean * (0.55 + 0.70 * k) * t * 1.3
            a = turn + twist * k * t
            loose = smooth(0.22, 0.9, t)
            p = np.array([np.cos(a) * wide, up, np.sin(a) * wide]) + off[j] * (0.15 + 1.9 * loose)
            r = fat * (1.35 - 0.80 * k) * (1 + (lump[j] - 1) * (0.4 + 1.3 * loose)) * (0.55 + 0.6 * smooth(0, 0.12, t)) * (1 - 0.55 * smooth(0.3, 1, t))
            bead(p, max(r, 0.014))
    # the skirt that joins the tongues, and the churned foot
    for i in range(110):
        a, s = rng.random() * 2 * np.pi, rng.random()
        up = -0.84 + (0.9 + 0.9 * s) * t - 3.0 * t * t
        r = (0.050 + 0.045 * rng.random()) * smooth(-0.04, 0.06, t) * (1 - smooth(0.40, 0.95, t + 0.15 * rng.random()))
        if r > 0.012:
            wide = 0.15 + (0.24 + 0.34 * s) * t * 1.3
            bead(np.array([np.cos(a) * wide, max(up, -0.84), np.sin(a) * wide]), r)
    shape = np.log(field + 1e-5) / hard
    return smooth(-0.10, 0.34, shape), 17.0, 0.55


CLOUDS = {"puff": puff, "splash": splash}


def bake(job):
    name, frame = job
    density, thick, through = CLOUDS[name](frame)
    pictures, alpha = light(density, thick, through)
    colour = np.stack(pictures, -1) / np.maximum(alpha, 1e-4)[..., None]
    colour, alpha = finer(colour, (0, 1), CELL), finer(alpha, (0, 1), CELL)
    colour = spread(np.clip(colour, 0, 1), alpha)
    if name == "splash":        # the foot melts into the water, else it ends in a straight line
        alpha = alpha * smooth(0.02, 0.17, np.arange(CELL) / CELL)[:, None]
    # full light should come out near white: the shader multiplies by the colour of the particle
    return name, frame, colour[::-1], alpha[::-1]


def sheets(names, workers):
    side = CELL * SIDE
    p = {n: np.zeros((side, side, 4), np.float32) for n in names}
    m = {n: np.zeros((side, side, 4), np.float32) for n in names}
    with Pool(workers) as pool:
        for name, frame, colour, alpha in pool.imap_unordered(bake, [(n, f) for n in names for f in range(FRAMES)]):
            r, c = (frame // SIDE) * CELL, (frame % SIDE) * CELL
            p[name][r:r + CELL, c:c + CELL] = np.dstack([colour[..., :3], alpha])
            m[name][r:r + CELL, c:c + CELL] = np.dstack([colour[..., 3:], np.zeros_like(alpha)])
    for n in names:
        gain = 0.96 / np.percentile(np.maximum(p[n][..., :3], m[n][..., :3])[p[n][..., 3] > 0.5], 99.5)
        p[n][..., :3] *= gain
        m[n][..., :3] *= gain
        save(os.path.join(folder(), "osb_fx_" + n + "_p.png"), p[n])
        save(os.path.join(folder(), "osb_fx_" + n + "_n.png"), m[n])


# ---------------------------------------------------------------- small pictures

def small():
    a = (np.arange(256) + 0.5) / 256 * 2 - 1
    y, x = np.meshgrid(a, a, indexing="ij")
    r = np.hypot(x, y)
    rays = np.exp(-np.abs(x) * 34) * np.clip(1 - np.abs(y), 0, 1) ** 2.2 + np.exp(-np.abs(y) * 34) * np.clip(1 - np.abs(x), 0, 1) ** 2.2
    d1, d2 = (x + y) / 2 ** 0.5, (x - y) / 2 ** 0.5
    rays += 0.35 * (np.exp(-np.abs(d1) * 44) * np.clip(1 - np.abs(d2) * 1.7, 0, 1) ** 2.2 + np.exp(-np.abs(d2) * 44) * np.clip(1 - np.abs(d1) * 1.7, 0, 1) ** 2.2)
    star = np.clip(rays + np.exp(-r * r * 46) + 0.16 * np.clip(1 - r, 0, 1) ** 3, 0, 1) * smooth(1, 0.9, r)
    save(os.path.join(folder(), "osb_fx_star.png"), np.dstack([star * 0 + 1] * 3 + [star]))
    # a gust: soft across, thin at both ends, with a few brighter threads
    u, v = (x + 1) / 2, y
    line = value_noise(8, 32)[0]
    threads = 0.62 + 0.38 * np.interp((v + 1) * 15, np.arange(32), line[0])
    streak = smooth(0, 0.35, u) * smooth(1, 0.72, u) * np.exp(-(v * 2.1) ** 2) * threads * smooth(1, 0.8, np.abs(v))
    streak = streak.T                                                # along V: the way a particle flies
    save(os.path.join(folder(), "osb_fx_streak.png"), np.dstack([streak * 0 + 1] * 3 + [streak]))


def folder():
    return sys.argv[1] if len(sys.argv) > 1 else OUT


if __name__ == "__main__":
    os.makedirs(folder(), exist_ok=True)
    small()
    sheets(list(CLOUDS), 8)
