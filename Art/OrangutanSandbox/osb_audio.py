"""Synthesises every Orangutan Sandbox sound (needs only numpy, which Blender ships with)."""
import os
import wave
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "Games", "OrangutanSandbox", "Resources", "OrangutanSandbox", "Audio")
SR = 32000
R = np.random.default_rng(5)


def save(name, x, peak=.8):
    os.makedirs(OUT, exist_ok=True)
    x = np.asarray(x) / max(1e-6, np.abs(x).max()) * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def T(d): return np.arange(int(SR * d)) / SR
def noise(d): return R.uniform(-1, 1, int(SR * d))


def band(x, lo, hi):
    f = np.fft.rfftfreq(len(x), 1 / SR)
    X = np.fft.rfft(x)
    X *= np.exp(-.5 * (np.log((f + 1) / np.sqrt(lo * hi)) / np.log(hi / lo) * 2) ** 2)
    return np.fft.irfft(X, len(x))


def sweep(f0, f1, d, shape=1.0):
    t = T(d)
    f = f0 + (f1 - f0) * (t / d) ** shape
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def env(d, a=.005, k=6):
    t = T(d)
    return np.minimum(1, t / a) * np.exp(-k * t / d) * np.minimum(1, (d - t) / .01)


def mix(*parts):
    n = max(len(p) + int(o * SR) for p, o in parts)
    x = np.zeros(n)
    for p, o in parts:
        i = int(o * SR)
        x[i:i + len(p)] += p
    return x


def voice(f0, f1, d, form=(500, 1100), rough=.3):
    """A cartoon throat: sawtooth through two broad formants."""
    t = T(d)
    f = f0 + (f1 - f0) * np.sin(np.pi * t / d)
    p = np.cumsum(f * (1 + .02 * np.sin(2 * np.pi * 7 * t))) / SR
    saw = 2 * (p % 1) - 1 + rough * R.uniform(-1, 1, len(t))
    y = band(saw, form[0] * .7, form[0] * 1.4) + .6 * band(saw, form[1] * .7, form[1] * 1.4)
    return y * np.sin(np.pi * np.clip(t / d, 0, 1)) ** .6


def loopify(x, fade=.4):
    n = int(fade * SR)
    r = np.linspace(0, 1, n)
    y = x[:-n].copy()
    y[:n] = y[:n] * np.sqrt(r) + x[-n:] * np.sqrt(1 - r)
    return y


def pluck(f, d=.6, bright=.5):
    n = int(SR / f)
    buf = R.uniform(-1, 1, n)
    out = np.empty(int(SR * d))
    for i in range(0, len(out), n):
        m = min(n, len(out) - i)
        out[i:i + m] = buf[:m]
        buf = (bright * buf + (1 - bright) * np.roll(buf, 1)) * .994
    return out * np.exp(-3 * T(d)[:len(out)] / d) * np.minimum(1, (d - T(d)[:len(out)]) / .02)


def note(m): return 440 * 2 ** ((m - 69) / 12)


def main():
    save("jump", sweep(240, 620, .16, .6) * env(.16, .004, 3) + .25 * band(noise(.16), 600, 2500) * env(.16), .55)
    w = band(noise(.34), 500, 2200) * np.sin(np.pi * T(.34) / .34) ** 2
    save("whoosh", w, .6)
    save("whoosh_big", band(noise(.6), 300, 1800) * np.sin(np.pi * (T(.6) / .6) ** .7) ** 2, .75)
    save("grab_metal", mix((sum(np.sin(2 * np.pi * f * T(.4)) * np.exp(-k * T(.4)) for f, k in ((620, 11), (1490, 15), (2410, 22))), 0), (band(noise(.05), 800, 4000) * env(.05) * 3, 0)), .55)
    save("grab_leaf", band(noise(.3), 1800, 6500) * env(.3, .01, 4) * (1 + .7 * np.sin(2 * np.pi * 24 * T(.3))), .5)
    save("land", sweep(150, 55, .2) * env(.2, .002, 5) + .4 * band(noise(.2), 200, 1200) * env(.2, .002, 8), .8)
    save("knock_wood", sum(np.sin(2 * np.pi * f * T(.2)) * np.exp(-k * T(.2)) for f, k in ((310, 28), (740, 40), (1180, 55))) + .3 * noise(.2) * np.exp(-90 * T(.2)), .7)
    save("knock_soft", sweep(260, 110, .14) * env(.14, .002, 6) + .3 * band(noise(.14), 300, 1500) * env(.14, .002, 9), .65)
    save("crash", mix((band(noise(.5), 200, 3000) * env(.5, .002, 7), 0), (sweep(120, 45, .3) * env(.3) * 1.3, 0), (.4 * sum(np.sin(2 * np.pi * f * T(.5)) * np.exp(-9 * T(.5)) for f in (830, 1370, 2050)), .02)), .85)
    save("cart_sit", mix((sweep(130, 70, .16) * env(.16), 0), (.5 * sweep(500, 380, .09) * env(.09), .05), (.35 * band(noise(.12), 1000, 4000) * env(.12), .03)), .75)
    save("pickup", mix((sweep(420, 640, .07) * env(.07, .003, 2), 0), (sweep(640, 900, .08) * env(.08, .003, 3), .06)), .45)
    save("throw", band(noise(.24), 700, 3000) * np.sin(np.pi * T(.24) / .24) ** 2 + .3 * sweep(300, 700, .24) * env(.24), .55)
    save("splash", band(noise(.9), 300, 4500) * env(.9, .01, 5) + .5 * sweep(90, 50, .9) * env(.9, .01, 9), .8)
    save("hoot", mix((voice(300, 470, .20), 0), (voice(330, 540, .20), .22), (voice(360, 690, .42), .44)), .7)
    save("hoot_low", mix((voice(330, 380, .3), 0), (voice(220, 180, .45), .28)), .7)
    save("voice_hm", mix((voice(170, 200, .14, (450, 1000), .1), 0), (voice(200, 240, .2, (500, 1200), .1), .15)), .45)
    save("voice_yelp", voice(330, 620, .32, (750, 1500), .15), .6)
    arp = [(72, 0), (76, .09), (79, .18), (84, .30)]
    save("fanfare", mix(*[(pluck(note(n), .8, .6), o) for n, o in arp], *[(.35 * np.sin(2 * np.pi * note(n) * T(.5)) * env(.5, .01, 4), o) for n, o in arp], (pluck(note(60), .9), .30)), .7)
    # electric cart: whine plus tyre rumble, whole cycles so the loop is clean
    t = T(1.0)
    save("cart_loop", .5 * np.sin(2 * np.pi * 110 * t) + .3 * np.sin(2 * np.pi * 220 * t + .4 * np.sin(2 * np.pi * 8 * t)) + .16 * np.sin(2 * np.pi * 662 * t) + .5 * loopify(band(noise(1.4), 80, 500))[:len(t)], .55)
    saw = 2 * ((T(1.0) * 95) % 1) - 1
    save("blower_loop", band(saw, 180, 900) + .8 * loopify(band(noise(1.4), 700, 5000))[:SR], .6)
    # harbour: slow waves and a few gulls
    d = 12.4
    waves = band(noise(d), 200, 1400) * (.45 + .3 * np.sin(2 * np.pi * T(d) / 6) + .15 * np.sin(2 * np.pi * T(d) / 4))
    x = waves / np.abs(waves).max() * .5
    for at in (2.1, 2.55, 2.95, 7.7, 8.1):
        g = voice(1000, 1500, .26, (1400, 2600), .05)
        i = int(at * SR)
        x[i:i + len(g)] += .16 * g / np.abs(g).max()
    save("bay_loop", loopify(x), .5)
    # laid-back ukulele groove in C, 104 bpm, 8 bars
    beat = 60 / 104
    chords = [(60, 64, 67, 72), (57, 64, 69, 72), (65, 69, 72, 77), (55, 62, 67, 71)] * 2
    tune = [(0, 76), (1.5, 79), (2.5, 76), (4, 72), (5.5, 74), (6.5, 76), (8, 81), (9.5, 79), (10.5, 77), (12, 79), (14, 74),
            (16, 76), (17.5, 79), (18.5, 84), (20, 81), (21.5, 79), (22.5, 76), (24, 77), (25.5, 76), (26.5, 74), (28, 74), (30, 71)]
    parts = []
    for b, ch in enumerate(chords):
        for s, v in ((0, .5), (1, .32), (1.5, .28), (2.5, .36), (3, .3), (3.5, .24)):
            for i, n in enumerate(ch):
                parts.append((v * .5 * pluck(note(n), .5, .55), (b * 4 + s + (s % 1) * .12) * beat + i * .011))
        for s in (0, 2):
            root = ch[0] - 24 + (0 if s == 0 else 7)
            parts.append((.55 * np.sin(2 * np.pi * note(root) * T(.45)) * env(.45, .006, 4), (b * 4 + s) * beat))
        for s in (1, 3):
            parts.append((.10 * band(noise(.07), 2500, 8000) * env(.07) * 3, (b * 4 + s) * beat))
    for s, n in tune:
        parts.append((.42 * np.sin(2 * np.pi * note(n) * T(.7) + .6 * np.sin(2 * np.pi * note(n) * 2 * T(.7))) * env(.7, .01, 5), s * beat))
    total = int(32 * beat * SR)
    x = mix(*parts)
    y = x[:total].copy()
    y[:len(x) - total] += x[total:]      # tails wrap round
    save("music_loop", y, .6)


if __name__ == "__main__":
    main()
