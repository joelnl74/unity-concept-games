#!/usr/bin/env python3
"""Generates every texture and sound used by Clean The Flue.

All assets are procedurally generated (no third-party files), so they are free
to use and share. Re-run after tweaking a value:

    pip install numpy pillow
    python Tools/generate_clean_the_flue_assets.py

Output goes to Assets/Games/CleanTheFlue/Resources/CleanTheFlue/{Textures,Audio}, which the
game loads at runtime with Resources.Load.
"""
import math
import os
import wave

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX = os.path.join(ROOT, "Assets", "Games", "CleanTheFlue", "Resources", "CleanTheFlue", "Textures")
AUD = os.path.join(ROOT, "Assets", "Games", "CleanTheFlue", "Resources", "CleanTheFlue", "Audio")
os.makedirs(TEX, exist_ok=True)
os.makedirs(AUD, exist_ok=True)

rng = np.random.default_rng(1859)  # fixed seed: same assets every run
SR = 44100


# ----------------------------------------------------------------- helpers
def value_noise(w, h, cell, octaves=4, seed=0):
    """Tileable fractal value noise in 0..1."""
    r = np.random.default_rng(seed)
    out = np.zeros((h, w))
    amp, total = 1.0, 0.0
    for o in range(octaves):
        c = max(1, cell // (2 ** o))
        gw, gh = max(1, w // c), max(1, h // c)
        grid = r.random((gh, gw))
        img = Image.fromarray((grid * 255).astype(np.uint8))
        # wrap so the result tiles
        big = Image.new("L", (gw * 3, gh * 3))
        for i in range(3):
            for j in range(3):
                big.paste(img, (i * gw, j * gh))
        big = big.resize((w * 3, h * 3), Image.BICUBIC)
        layer = np.asarray(big, dtype=float)[h:2 * h, w:2 * w] / 255.0
        out += layer * amp
        total += amp
        amp *= 0.5
    return out / total


def save_rgb(arr, name):
    arr = np.clip(arr, 0, 255).astype(np.uint8)
    Image.fromarray(arr).save(os.path.join(TEX, name))


def tint(gray, rgb):
    return gray[..., None] * np.array(rgb, dtype=float)[None, None, :]


# ---------------------------------------------------------------- textures
def bricks(name, base, mortar, dirt=0.0, size=512, rows=8, cols=4, seed=1):
    r = np.random.default_rng(seed)
    n = value_noise(size, size, 64, 5, seed)
    fine = value_noise(size, size, 8, 2, seed + 7)
    img = np.zeros((size, size, 3))
    bh = size // rows
    bw = size // cols
    m = 6
    img[:] = np.array(mortar) * (0.8 + 0.4 * fine[..., None])
    for row in range(rows):
        off = (bw // 2) * (row % 2)
        for c in range(-1, cols + 1):
            x0 = c * bw + off
            col = np.array(base) * r.uniform(0.75, 1.15) + r.uniform(-12, 12, 3)
            ys = slice(row * bh + m // 2, (row + 1) * bh - m // 2)
            for xa, xb in [(x0 + m // 2, x0 + bw - m // 2)]:
                xa2, xb2 = max(0, xa), min(size, xb)
                if xa2 >= xb2:
                    continue
                patch = n[ys, xa2:xb2, None] * 0.5 + 0.75
                img[ys, xa2:xb2] = col * patch
    if dirt > 0:
        grime = value_noise(size, size, 128, 4, seed + 3)
        vert = np.linspace(0.6, 1.0, size)[:, None]
        k = np.clip((grime * vert) * dirt * 1.6, 0, 0.92)
        img = img * (1 - k[..., None]) + np.array([18, 15, 14]) * k[..., None]
    save_rgb(img, name)


def roof_tiles(size=512):
    n = value_noise(size, size, 64, 4, 11)
    img = np.zeros((size, size, 3))
    rows, cols = 8, 6
    th, tw = size // rows, size // cols
    base = np.array([62, 66, 80])
    r = np.random.default_rng(12)
    for row in range(rows):
        off = (tw // 2) * (row % 2)
        for c in range(-1, cols + 1):
            x0 = c * tw + off
            col = base * r.uniform(0.8, 1.2)
            for y in range(row * th, (row + 1) * th):
                t = (y - row * th) / th
                shade = 0.7 + 0.45 * t  # each slate lighter toward its lower lip
                xa, xb = max(0, x0 + 2), min(size, x0 + tw - 2)
                if xa < xb:
                    img[y, xa:xb] = col * shade * (0.85 + 0.3 * n[y, xa:xb, None])
        img[row * th:row * th + 3] *= 0.35
    save_rgb(img, "roof_tiles.png")


def wallpaper(size=512):
    n = value_noise(size, size, 32, 3, 21)
    x = np.arange(size)[None, :].repeat(size, 0)
    y = np.arange(size)[:, None].repeat(size, 1)
    stripe = (np.sin(x / size * math.pi * 2 * 8) > 0.6).astype(float)
    dots = ((np.sin(x / size * math.pi * 2 * 8 + math.pi) ** 2 *
             np.sin(y / size * math.pi * 2 * 8) ** 2) > 0.85).astype(float)
    base = np.array([88, 112, 96]) * (0.9 + 0.15 * n[..., None])
    img = base + stripe[..., None] * np.array([28, 30, 20]) + dots[..., None] * np.array([60, 48, 22])
    save_rgb(img, "wallpaper.png")


def floorboards(size=512):
    img = np.zeros((size, size, 3))
    planks = 6
    pw = size // planks
    r = np.random.default_rng(31)
    grain = value_noise(size, size, 16, 3, 32)
    for p in range(planks):
        col = np.array([110, 72, 44]) * r.uniform(0.8, 1.15)
        xs = slice(p * pw, (p + 1) * pw)
        g = grain[:, xs]
        stretched = np.sin((np.arange(size)[:, None] / 7.0) + g * 9) * 0.5 + 0.5
        img[:, xs] = col * (0.8 + 0.3 * stretched[..., None])
        img[:, p * pw:p * pw + 3] *= 0.4
        cut = r.integers(0, size)
        img[cut:cut + 3, xs] *= 0.4
    save_rgb(img, "floorboards.png")


def wood(size=256):
    g = value_noise(size, size, 16, 3, 41)
    rings = np.sin(np.arange(size)[:, None] / 5.0 + g * 12) * 0.5 + 0.5
    img = np.array([96, 58, 34]) * (0.75 + 0.35 * rings[..., None])
    save_rgb(img, "wood.png")


def soot(size=256):
    n = value_noise(size, size, 24, 5, 51)
    soft = value_noise(size, size, 96, 3, 52)
    speck = (rng.random((size, size)) > 0.993).astype(float)
    # soft, velvety variation with a few faint glints - not gravel
    gray = 0.72 + 0.18 * n + 0.1 * soft + speck * 0.12
    img = tint(gray, [255, 255, 255])
    save_rgb(img, "soot.png")


def burlap(size=256):
    x = np.arange(size)
    weave = (np.sin(x[None, :] * 0.9) * np.sin(x[:, None] * 0.9)) * 0.5 + 0.5
    n = value_noise(size, size, 32, 3, 61)
    img = np.array([150, 120, 80]) * (0.65 + 0.25 * weave[..., None] + 0.2 * n[..., None])
    save_rgb(img, "burlap.png")


def cobbles(size=512):
    n = value_noise(size, size, 48, 4, 71)
    img = np.zeros((size, size, 3))
    img[:] = np.array([30, 30, 34])
    r = np.random.default_rng(72)
    pil = Image.fromarray(img.astype(np.uint8))
    d = ImageDraw.Draw(pil)
    for row in range(10):
        for col in range(10):
            cx = col * size / 10 + (size / 20) * (row % 2) + r.uniform(-4, 4)
            cy = row * size / 10 + r.uniform(-4, 4)
            rad = size / 22
            v = int(r.uniform(55, 85))
            for ox in (-size, 0, size):
                d.ellipse([cx - rad + ox, cy - rad * 0.85, cx + rad + ox, cy + rad * 0.85],
                          fill=(v, v, v + 6))
    arr = np.asarray(pil, dtype=float) * (0.8 + 0.35 * n[..., None])
    save_rgb(arr, "cobbles.png")


def sky(w=512, h=512):
    t = np.linspace(0, 1, h)[:, None]
    top = np.array([12, 16, 38])
    mid = np.array([44, 46, 92])
    low = np.array([214, 120, 86])
    img = np.where(t[..., None] < 0.62,
                   top + (mid - top) * (t[..., None] / 0.62),
                   mid + (low - mid) * (np.clip(t[..., None] - 0.62, 0, None) / 0.38) ** 1.4)
    img = np.repeat(img, w, axis=1)
    stars = rng.random((h, w))
    mask = (stars > 0.9975) & (t < 0.6)
    bright = rng.uniform(120, 255, (h, w))
    img[mask] = np.maximum(img[mask], bright[mask][:, None])
    save_rgb(img, "sky.png")


def rgba_circle(name, size, fn):
    y, x = np.mgrid[0:size, 0:size]
    cx = cy = (size - 1) / 2
    d = np.sqrt((x - cx) ** 2 + (y - cy) ** 2) / (size / 2)
    a = np.clip(fn(d, x, y), 0, 1)
    img = np.zeros((size, size, 4), dtype=np.uint8)
    img[..., :3] = 255
    img[..., 3] = (a * 255).astype(np.uint8)
    Image.fromarray(img, "RGBA").save(os.path.join(TEX, name))


def particles_and_ui():
    rgba_circle("particle_soft.png", 64, lambda d, x, y: (1 - d) ** 2)
    # soot flake: irregular blob
    blob = value_noise(64, 64, 8, 2, 81)
    rgba_circle("particle_flake.png", 64, lambda d, x, y: ((1 - d * 1.3) + (blob - 0.5) * 0.9) * 3)
    # brush cursor: ring with bristle ticks
    def ring(d, x, y):
        ang = np.arctan2(y - 63.5, x - 63.5)
        ticks = (np.sin(ang * 36) > 0.2) & (d > 0.78) & (d < 0.98)
        band = np.exp(-((d - 0.86) / 0.035) ** 2)
        return np.maximum(band, ticks * 0.6) * (d < 1)
    rgba_circle("brush_cursor.png", 128, ring)
    # rounded rect for 9-sliced UI panels
    s = 64
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    ImageDraw.Draw(img).rounded_rectangle([0, 0, s - 1, s - 1], radius=16, fill=(255, 255, 255, 255))
    shared = os.path.join(ROOT, "Assets", "Shared", "Resources", "ConceptShared")
    os.makedirs(shared, exist_ok=True)
    img.save(os.path.join(shared, "ui_round.png"))
    # coin icon
    s = 64
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([2, 2, s - 3, s - 3], fill=(196, 140, 40, 255))
    d.ellipse([8, 8, s - 9, s - 9], fill=(240, 190, 70, 255))
    d.ellipse([14, 14, s - 15, s - 15], outline=(196, 140, 40, 255), width=3)
    img.save(os.path.join(TEX, "coin.png"))
    # warm window glow
    w, h = 64, 96
    img = Image.new("RGB", (w, h), (255, 190, 110))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, w - 1, h - 1], outline=(40, 28, 20), width=5)
    d.line([w // 2, 0, w // 2, h], fill=(40, 28, 20), width=4)
    d.line([0, h // 2, w, h // 2], fill=(40, 28, 20), width=4)
    img.save(os.path.join(TEX, "window.png"))
    # framed picture for the back wall
    img = Image.new("RGB", (96, 72), (70, 50, 28))
    d = ImageDraw.Draw(img)
    d.rectangle([8, 8, 87, 63], fill=(120, 150, 170))
    d.polygon([(8, 63), (40, 30), (60, 50), (72, 38), (87, 63)], fill=(70, 96, 74))
    d.ellipse([62, 14, 74, 26], fill=(240, 220, 160))
    img.save(os.path.join(TEX, "painting.png"))


# ------------------------------------------------------------------- audio
def write_wav(name, samples, stereo=False):
    s = np.clip(samples, -1, 1)
    data = (s * 32767).astype(np.int16)
    with wave.open(os.path.join(AUD, name), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(data.tobytes())


def t_axis(sec):
    return np.arange(int(sec * SR)) / SR


def onepole(x, cutoff):
    """Vectorised one-pole low-pass via exponential smoothing in blocks."""
    a = math.exp(-2 * math.pi * cutoff / SR)
    y = np.empty_like(x)
    acc = 0.0
    block = 4096
    powers = a ** np.arange(1, block + 1)
    for s in range(0, len(x), block):
        seg = x[s:s + block] * (1 - a)
        n = len(seg)
        # y[k] = a^(k+1)*acc + sum_{j<=k} a^(k-j) seg[j]
        p = powers[:n]
        conv = np.convolve(seg, a ** np.arange(n))[:n]
        y[s:s + n] = conv + p * acc
        acc = y[s + n - 1]
    return y


def highpass(x, cutoff):
    return x - onepole(x, cutoff)


def env_adsr(n, a=0.01, d=0.1, s=0.6, r=0.2):
    e = np.ones(n) * s
    na, nd, nr = int(a * SR), int(d * SR), int(r * SR)
    e[:na] = np.linspace(0, 1, na)
    e[na:na + nd] = np.linspace(1, s, nd)
    e[-nr:] *= np.linspace(1, 0, nr)
    return e


def loop_crossfade(x, fade_sec=0.25):
    """Make a seamless loop by crossfading the tail into the head."""
    n = int(fade_sec * SR)
    head, tail = x[:n].copy(), x[-n:].copy()
    w = np.linspace(0, 1, n)
    out = x[:-n].copy()
    out[:n] = head * w + tail * (1 - w)
    return out


def norm(x, peak=0.9):
    m = np.max(np.abs(x)) or 1
    return x / m * peak


def audio():
    # brush scrub: bristly band-passed noise with a back-and-forth rhythm
    t = t_axis(2.25)
    noise = rng.uniform(-1, 1, len(t))
    band = highpass(onepole(noise, 5200), 900)
    strokes = 0.55 + 0.45 * np.abs(np.sin(2 * math.pi * 2.2 * t))
    crackle = (rng.random(len(t)) > 0.9965) * rng.uniform(-1, 1, len(t))
    write_wav("brush_loop.wav", norm(loop_crossfade(band * strokes + onepole(crackle, 3000) * 2.0), 0.7))

    # soot puffs: short soft noise bursts, three variants
    for i, (cut, dur) in enumerate([(1400, 0.22), (1900, 0.18), (1100, 0.28)]):
        t = t_axis(dur)
        n = rng.uniform(-1, 1, len(t))
        e = np.exp(-t * (14 + i * 4)) * (1 - np.exp(-t * 400))
        write_wav(f"puff_{i + 1}.wav", norm(onepole(n, cut) * e, 0.8))

    # coin sale: two bright bell tones
    def bell(freq, dur, decay=6.0):
        t = t_axis(dur)
        tone = (np.sin(2 * math.pi * freq * t) + 0.45 * np.sin(2 * math.pi * freq * 2.76 * t)
                + 0.2 * np.sin(2 * math.pi * freq * 5.4 * t))
        return tone * np.exp(-t * decay) * (1 - np.exp(-t * 900))
    coin = np.zeros(int(0.7 * SR))
    b1, b2 = bell(1318.5, 0.5), bell(1975.5, 0.55)
    coin[:len(b1)] += b1
    coin[int(0.08 * SR):int(0.08 * SR) + len(b2)] += b2
    write_wav("coin.wav", norm(coin, 0.75))

    # upgrade: rising arpeggio
    notes = [523.25, 659.25, 783.99, 1046.5]
    up = np.zeros(int(0.9 * SR))
    for k, f in enumerate(notes):
        b = bell(f, 0.45, 7)
        s = int(k * 0.07 * SR)
        up[s:s + len(b)] += b
    write_wav("upgrade.wav", norm(up, 0.7))

    # ui click
    t = t_axis(0.06)
    write_wav("click.wav", norm(np.sin(2 * math.pi * 1800 * t) * np.exp(-t * 90), 0.5))

    # detector tick (the draught gauge)
    t = t_axis(0.07)
    write_wav("tick.wav", norm(np.sin(2 * math.pi * 2400 * t) * np.exp(-t * 70), 0.45))

    # sack full warning: low double thud
    t = t_axis(0.5)
    th = np.sin(2 * math.pi * 90 * t) * np.exp(-t * 18)
    th2 = np.zeros_like(th)
    off = int(0.16 * SR)
    th2[off:] = th[:-off]
    write_wav("sack_full.wav", norm(th + th2 * 0.8 + onepole(rng.uniform(-1, 1, len(t)), 500) * np.exp(-t * 25) * 0.6, 0.8))

    # treasure jingle: music-box flourish
    seq = [783.99, 987.77, 1174.66, 1567.98, 1318.51, 1567.98, 2093.0]
    jingle = np.zeros(int(2.0 * SR))
    for k, f in enumerate(seq):
        b = bell(f, 1.0, 4.5)
        s = int(k * 0.11 * SR)
        jingle[s:s + len(b)] += b * (1.0 if k < 6 else 1.4)
    write_wav("treasure.wav", norm(jingle, 0.8))

    # victory chord
    t = t_axis(2.5)
    chord = sum(np.sin(2 * math.pi * f * t) * np.exp(-t * 1.6) for f in [261.63, 329.63, 392.0, 523.25])
    write_wav("victory.wav", norm(chord * (1 - np.exp(-t * 60)), 0.7))

    # night wind ambience (seamless loop)
    t = t_axis(12.25)
    n = rng.uniform(-1, 1, len(t))
    gust = 0.35 + 0.65 * (0.5 + 0.5 * np.sin(2 * math.pi * t / 6.0 + np.sin(2 * math.pi * t / 4.0)))
    wind = onepole(onepole(n, 420), 600) * gust
    write_wav("wind_loop.wav", norm(loop_crossfade(wind), 0.6))

    # fire crackle (seamless loop)
    t = t_axis(6.25)
    roar = onepole(rng.uniform(-1, 1, len(t)), 260) * 0.8
    pops = (rng.random(len(t)) > 0.9992) * rng.uniform(0.4, 1.0, len(t))
    pops = highpass(onepole(pops * np.sign(rng.uniform(-1, 1, len(t))), 6000), 1500) * 6
    write_wav("fire_loop.wav", norm(loop_crossfade(roar + pops), 0.7))

    # rotary brush motor hum (seamless loop)
    t = t_axis(2.25)
    hum = (np.sin(2 * math.pi * 110 * t) * 0.5 + np.sin(2 * math.pi * 220 * t) * 0.25
           + np.sin(2 * math.pi * 330 * t) * 0.1)
    whirr = highpass(onepole(rng.uniform(-1, 1, len(t)), 3000), 800) * (0.6 + 0.4 * np.sin(2 * math.pi * 18 * t))
    write_wav("motor_loop.wav", norm(loop_crossfade(hum * 0.6 + whirr * 0.5), 0.55))

    # music: a slow music-box waltz in C major, 16 bars at 84 bpm (seamless)
    bpm = 84
    beat = 60 / bpm
    bars = 16
    total = bars * 3 * beat
    music = np.zeros(int((total + 2.0) * SR))
    prog = ["C", "Am", "F", "G", "C", "Em", "F", "G", "Am", "F", "C", "G", "F", "G", "C", "C"]
    chords = {"C": [261.63, 329.63, 392.0], "Am": [220.0, 261.63, 329.63], "F": [174.61, 220.0, 261.63],
              "G": [196.0, 246.94, 293.66], "Em": [164.81, 196.0, 246.94]}
    melody = [
        [784, 659, 698], [659, 523, 587], [523, 587, 659], [587, 0, 494],
        [784, 659, 698], [784, 880, 784], [698, 659, 587], [587, 0, 0],
        [659, 698, 784], [880, 784, 698], [659, 587, 523], [587, 659, 587],
        [523, 587, 659], [698, 659, 587], [523, 0, 0], [0, 0, 0]]

    def mbox(freq, dur, vol):
        t = t_axis(dur)
        tone = (np.sin(2 * math.pi * freq * t) + 0.3 * np.sin(2 * math.pi * freq * 3.01 * t)
                + 0.12 * np.sin(2 * math.pi * freq * 5.98 * t))
        return tone * np.exp(-t * 3.2) * (1 - np.exp(-t * 700)) * vol

    for b in range(bars):
        root = chords[prog[b]]
        start = b * 3 * beat
        bass = mbox(root[0] / 2, 2.2, 0.55)
        s = int(start * SR)
        music[s:s + len(bass)] += bass
        for k in (1, 2):
            for f in root[1:]:
                nt = mbox(f, 1.0, 0.18)
                s = int((start + k * beat) * SR)
                music[s:s + len(nt)] += nt
        for k, f in enumerate(melody[b]):
            if f:
                nt = mbox(f, 1.6, 0.42)
                s = int((start + k * beat) * SR)
                music[s:s + len(nt)] += nt
    loop_len = int(total * SR)
    tail = music[loop_len:]
    music = music[:loop_len]
    music[:len(tail)] += tail  # wrap ringing notes into the start
    write_wav("music_loop.wav", norm(music, 0.6))


if __name__ == "__main__":
    bricks("brick.png", [150, 64, 44], [150, 140, 128], dirt=0.15, seed=1)
    bricks("brick_flue.png", [92, 52, 40], [60, 56, 52], dirt=0.75, seed=2)
    bricks("brick_neighbour.png", [110, 70, 56], [110, 104, 96], dirt=0.35, seed=3)
    roof_tiles()
    wallpaper()
    floorboards()
    wood()
    soot()
    burlap()
    cobbles()
    sky()
    particles_and_ui()
    audio()
    print("Textures:", sorted(os.listdir(TEX)))
    print("Audio:", sorted(os.listdir(AUD)))
