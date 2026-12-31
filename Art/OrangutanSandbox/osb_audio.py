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


def feedback():
    """The game-feel moments. Kept apart from main() so that adding one does not change the noise in the other sounds."""
    save("release", mix((.8 * sweep(900, 340, .05) * env(.05, .002, 4), 0), (band(noise(.24), 700, 3200) * np.sin(np.pi * T(.24) / .24) ** 2 * 3, .02)), .55)
    save("cart_land", mix((sweep(120, 48, .24) * env(.24, .002, 5) * 1.3, 0), (.45 * sweep(520, 330, .13) * env(.13), .07), (.35 * sweep(360, 470, .12) * env(.12), .19),
                          (.4 * band(noise(.16), 900, 3800) * env(.16) * 2, .01)), .8)
    save("land_hard", mix((sweep(135, 38, .34) * env(.34, .002, 5) * 1.4, 0), (band(noise(.3), 180, 1400) * env(.3, .002, 7) * 1.6, 0), (voice(150, 235, .24, (420, 900), .2) * 1.1, .09)), .85)
    # a swipe at thin air and a small slide whistle going down
    slide = sweep(1150, 420, .34, 1.4) + .25 * sweep(2300, 840, .34, 1.4)
    save("grab_miss", mix((band(noise(.16), 900, 4000) * np.sin(np.pi * T(.16) / .16) ** 2 * 2, 0), (.55 * slide * env(.34, .02, 1.5), .08)), .5)


def props():
    """One knock per prop type, so a chain reaction can be followed by ear. Own random numbers: the other sounds stay the same."""
    r = np.random.default_rng(11)

    def hiss(d, lo, hi, k=6, a=.002): return band(r.uniform(-1, 1, int(SR * d)), lo, hi) * env(d, a, k) * 4
    def ring(d, *modes): return sum(g * np.sin(2 * np.pi * f * T(d)) * np.exp(-k * T(d)) for f, k, g in modes) * np.minimum(1, (d - T(d)) / .01)
    save("hit_cone", mix((sweep(420, 170, .17, .5) * env(.17, .002, 4), 0), (.35 * sweep(300, 210, .1) * env(.1), .09), (.2 * hiss(.06, 600, 2500), 0)), .6)
    save("hit_crate", mix((ring(.3, (205, 20, 1), (470, 30, .7), (890, 42, .4)), 0), (.4 * ring(.14, (540, 40, 1), (1010, 55, .5)), .06), (.3 * hiss(.08, 300, 2600), 0)), .75)
    save("hit_box", mix((hiss(.2, 110, 620, 7), 0), (.8 * sweep(130, 80, .14) * env(.14), 0), (.3 * hiss(.1, 1500, 5000, 5, .01), .03)), .65)
    save("hit_bucket", mix((ring(.34, (262, 13, 1), (655, 17, .7), (1180, 26, .35)), 0), (.35 * ring(.2, (300, 20, 1), (720, 25, .6)), .10)), .6)
    save("hit_chair", mix((ring(.12, (640, 48, 1), (1420, 62, .7)), 0), (.8 * ring(.12, (770, 50, 1), (1650, 66, .6)), .055), (.4 * ring(.1, (590, 55, 1)), .13)), .6)
    save("hit_table", mix((ring(.4, (98, 12, 1.2), (236, 18, .8), (410, 28, .3)), 0), (.25 * ring(.35, (2650, 14, 1), (4120, 20, .5)), .05), (.25 * hiss(.08, 200, 1500), 0)), .8)
    save("hit_umbrella", mix((hiss(.34, 90, 480, 4, .03), 0), (.5 * hiss(.3, 900, 3800, 3, .05), .02), (.2 * ring(.3, (1240, 16, 1), (1930, 22, .7)), .05)), .7)
    save("hit_banana", mix((hiss(.09, 700, 2800, 8), 0), (.9 * sweep(620, 210, .1, .6) * env(.1), .005)), .5)
    save("hit_apple", mix((sweep(900, 560, .06) * env(.06, .001, 6), 0), (.25 * hiss(.05, 1800, 6000, 9), 0)), .5)
    save("hit_bin", mix((ring(.8, (171, 6, 1), (437, 5, .8), (893, 7, .6), (1317, 9, .5), (2143, 12, .35)), 0), (.4 * hiss(.1, 800, 5000), 0)), .75)
    save("hit_leafblower", mix((ring(.2, (350, 24, 1), (820, 34, .7)), 0), (.4 * hiss(.16, 500, 3000, 4), .03), (.3 * band(2 * ((T(.2) * 80) % 1) - 1, 150, 800) * env(.2, .02, 4) * 3, .06)), .65)
    save("hit_sign", mix((hiss(.05, 400, 6000, 9, .001), 0), (ring(.18, (330, 26, 1), (1120, 40, .6)), 0), (.5 * hiss(.04, 500, 6000, 9, .001), .045)), .7)
    # what people carry and wear; last, so that the ones above stay the same
    save("hit_phone", mix((ring(.10, (980, 60, 1), (2350, 80, .6)), 0), (.6 * ring(.08, (1130, 65, 1), (2700, 85, .5)), .07), (.3 * hiss(.04, 2000, 7000, 9), 0)), .5)
    save("hit_camera", mix((ring(.16, (310, 34, 1), (760, 46, .7)), 0), (.5 * ring(.10, (1500, 60, 1), (2900, 80, .5)), .03), (.3 * hiss(.07, 500, 3500), 0)), .6)
    save("hit_hat", mix((hiss(.13, 150, 900, 5, .008), 0), (.4 * hiss(.08, 900, 2600, 6), .02)), .4)
    save("hit_donut", mix((sweep(420, 170, .09, .6) * env(.09), 0), (.5 * hiss(.07, 400, 1800, 8), 0)), .45)
    save("hit_icecream", mix((hiss(.16, 300, 1700, 5, .006), 0), (.8 * sweep(340, 130, .13, .5) * env(.13), .01), (.3 * hiss(.04, 2500, 7000, 9), .02)), .5)
    save("hit_coffee", mix((ring(.09, (520, 50, 1), (1250, 70, .5)), 0), (.5 * hiss(.18, 600, 3200, 4, .03), .04)), .5)
    save("hit_handbag", mix((hiss(.16, 90, 700, 6), 0), (.35 * ring(.12, (1900, 45, 1), (3300, 60, .6)), .03)), .55)
    save("hit_toolbox", mix((ring(.42, (233, 11, 1), (612, 15, .8), (1490, 21, .5)), 0), (.45 * ring(.16, (2380, 34, 1), (3650, 42, .6)), .045), (.35 * ring(.14, (2720, 38, 1), (4100, 46, .5)), .12), (.3 * hiss(.07, 700, 5000), 0)), .7)      # a tin box full of loose tools
    # what the shops sell
    save("hit_book", mix((hiss(.05, 500, 3200, 9, .001), 0), (.9 * sweep(210, 95, .12, .5) * env(.12, .002, 6), 0), (.35 * hiss(.16, 1800, 6000, 3, .02), .04)), .6)      # a flat slap, then the pages
    save("hit_bread", mix((hiss(.12, 250, 1300, 7), 0), (.45 * sweep(260, 150, .1) * env(.1), .005), (.3 * hiss(.06, 2200, 6500, 8), .02)), .45)      # a crust over something soft
    save("hit_lifering", mix((ring(.2, (145, 22, 1), (330, 32, .6)), 0), (.5 * hiss(.1, 300, 1800, 7), 0), (.35 * ring(.14, (170, 28, 1), (390, 40, .5)), .09)), .65)      # hollow foam that bounces once
    # the supermarket
    save("hit_trolley", mix((ring(.34, (612, 13, 1), (1385, 17, .8), (2270, 22, .6), (3480, 30, .4)), 0), (.6 * ring(.2, (690, 22, 1), (1540, 28, .7), (2610, 34, .5)), .055), (.45 * ring(.16, (655, 26, 1), (1460, 32, .7)), .13), (.3 * hiss(.06, 1200, 6500), 0)), .65)      # a wire basket that rattles on
    save("hit_fruitcrate", mix((ring(.2, (290, 30, 1), (655, 40, .7), (1240, 54, .4)), 0), (.45 * ring(.11, (720, 52, 1), (1380, 66, .5)), .05), (.4 * sweep(520, 300, .05) * env(.05), .09), (.25 * hiss(.07, 400, 3000), 0)), .7)      # thin slats, and the fruit in it
    save("hit_orange", mix((sweep(560, 330, .08) * env(.08, .001, 6), 0), (.3 * hiss(.06, 500, 2400, 8), 0)), .5)
    save("hit_greenapple", mix((sweep(1040, 690, .05) * env(.05, .001, 6), 0), (.35 * hiss(.045, 2400, 7000, 9), 0)), .5)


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
    props()
    feedback()


def townsfolk():
    """One sound per reaction, each with its own shape so they can be told apart without looking."""
    save("folk_gasp", mix((.5 * band(noise(.12), 1500, 5000) * np.sin(np.pi * T(.12) / .12), 0), (voice(420, 900, .26, (900, 1900), .1), .09)), .65)
    t = T(.62)
    p = np.cumsum((560 - 330 * (t / .62) ** 1.4) * (1 + .03 * np.sin(2 * np.pi * 9 * t))) / SR
    saw = 2 * (p % 1) - 1
    save("folk_whoa", (band(saw, 350, 800) + .5 * band(saw, 800, 1700)) * np.sin(np.pi * t / .62) ** .5, .65)
    words = [(230, 270, .13), (210, 190, .11), (260, 330, .16), (220, 200, .10), (240, 260, .12), (300, 190, .30)]
    parts, at = [], 0
    for i, (a, b, d) in enumerate(words):
        parts.append((voice(a, b, d, ((520, 1000), (700, 1300), (420, 1700))[i % 3], .25), at))
        at += d + .035
    save("folk_grumble", mix(*parts), .6)
    beep = lambda f, d: np.sin(2 * np.pi * f * T(d)) * env(d, .004, 2)
    save("folk_film", mix((beep(988, .10), 0), (beep(1319, .20), .12)), .45)
    tune = [(67, .20), (71, .20), (74, .28), (71, .18), (72, .20), (67, .42)]
    parts, at = [], 0
    for n, d in tune:
        q = T(d)
        f = note(n) * (1 + .008 * np.sin(2 * np.pi * 5.5 * q))
        ph = 2 * np.pi * np.cumsum(f) / SR
        parts.append(((np.sin(ph) + .35 * np.sin(2 * ph) + .12 * np.sin(3 * ph)) * np.sin(np.pi * q / d) ** .5, at))
        at += d * .97
    save("folk_hum", mix(*parts), .5)
    q = T(.7)
    ph = 2 * np.pi * np.cumsum(190 + 130 * np.exp(-3 * q) * np.sin(2 * np.pi * 9 * q)) / SR
    save("folk_boing", mix((.8 * (np.sin(ph) + .4 * np.sin(2 * ph)) * np.exp(-4.5 * q) * np.minimum(1, (.7 - q) / .02), .04), (voice(300, 210, .22, (600, 1100), .2), 0)), .65)


def ambience():
    """The town through the day, one loop per part of it; bay_loop is the day itself. DayAmbience fades them into each other.
    Everything is written into a ring: a sound that runs past the end goes on at the start, so there is no seam to hide.
    Its own dice, so the other sounds stay as they are when this changes."""
    r = np.random.default_rng(23)

    def ring(d):
        return np.zeros(int(SR * d))

    def put(x, p, at, gain):
        x[(int(at * SR) + np.arange(len(p))) % len(x)] += p * gain

    def hush(d, lo, hi, swells, depth):                                    # filtered in one go, so its end meets its start
        x = band(r.uniform(-1, 1, int(SR * d)), lo, hi)
        t = T(d) / d
        return x / np.sqrt(np.mean(x ** 2)) * (1 - depth + depth * sum(np.sin(2 * np.pi * (n * t + p)) for n, p in swells) / len(swells))

    def tone(f, k=1.0, a=.012):                                            # f: pitch for every sample
        t = np.arange(len(f)) / len(f)
        ph = 2 * np.pi * np.cumsum(f) / SR
        return (np.sin(ph) + .18 * np.sin(2 * ph)) * np.minimum(1, t * len(f) / SR / a) * np.sin(np.pi * t) ** .5 * k

    def chirp(f0, f1, d):
        return tone(f0 + (f1 - f0) * (T(d) / d) ** .7)

    # morning: a blackbird, sparrows and a far great tit over still air and hardly any swell
    d = 30.0
    x = .020 * hush(d, 180, 900, ((4, 0), (7, .3)), .35) + .006 * hush(d, 1500, 5000, ((3, .1),), .3)
    for at in (1.2, 9.4, 17.1, 25.3):                                      # blackbird: a few round notes and a twitter
        q = at
        for _ in range(r.integers(4, 7)):
            f, l = r.uniform(1700, 2700), r.uniform(.12, .26)
            t = T(l)
            put(x, tone(f * (1 + r.uniform(-.12, .12) * t / l + .02 * np.sin(2 * np.pi * 14 * t))), q, .13)
            q += l + r.uniform(.03, .11)
        for _ in range(6):
            put(x, chirp(r.uniform(4200, 5600), r.uniform(3600, 4600), .05), q, .05)
            q += .065
    for at in r.uniform(0, d, 13):                                         # sparrows
        for k in range(r.integers(2, 5)):
            put(x, chirp(r.uniform(3300, 3900), r.uniform(4300, 5200), .07), at + k * r.uniform(.17, .22), .055 * r.uniform(.5, 1))
    for at in (5.0, 13.6, 21.4):                                           # great tit: two notes, over and over
        for k in range(4):
            put(x, chirp(4300, 4250, .13), at + k * .42, .045)
            put(x, chirp(3250, 3200, .17), at + k * .42 + .17, .045)
    save("amb_morning", x, .5)

    # evening: slow water, a halyard tapping a mast now and then, the last birds far away
    d = 26.0
    x = .050 * hush(d, 160, 800, ((4, 0), (5, .4)), .6) + .010 * hush(d, 900, 3200, ((4, .08),), .7)
    for at in (3.1, 3.72, 11.9, 19.2, 19.9, 20.4):
        t = T(.5)
        put(x, (np.sin(2 * np.pi * 1870 * t) + .6 * np.sin(2 * np.pi * 2963 * t)) * np.exp(-11 * t) * np.minimum(1, t / .003), at, .030 * r.uniform(.6, 1))
    for at in (6.4, 15.3, 23.5):
        for k in range(3):
            put(x, chirp(2500, 2050, .20), at + k * .34, .028)
    for at in np.arange(0, d, d / 20):                                     # the first cricket
        for k in range(3):
            put(x, tone(np.full(int(SR * .020), 4300.0), 1, .004), at + k * .038, .012)
    save("amb_evening", x, .5)

    # night: three crickets that never quite agree, soft water below, an owl far off
    d = 28.0
    x = .045 * hush(d, 140, 600, ((4, 0), (3, .5)), .55) + .006 * hush(d, 700, 2200, ((4, .1),), .7)
    for f, n, pulses, gap, gain in ((4150, 40, 4, .034, .050), (4620, 31, 3, .040, .034), (3780, 23, 5, .030, .026)):
        for i in range(n):
            if (i // 6) % 4 == 3 and f != 4150:
                continue                                                   # it listens for a while
            for k in range(pulses):
                put(x, tone(np.full(int(SR * .024), f * (1 + .004 * k)), 1, .005), i * d / n + k * gap, gain * (.6 + .4 * k / pulses))
    for at in (8.3, 22.1):
        for o, l in ((0, .34), (.62, .16), (.86, .5)):
            t = T(l)
            put(x, tone(392 - 14 * t / l, 1, .05), at + o, .040)
    save("amb_night", x, .5)


def mischief():
    """Cameras, small talk and gulls. Kept apart like the others, so that adding it leaves every older sound as it was."""
    save("camera_shutter", mix((band(noise(.03), 1800, 7000) * env(.03, .001, 5), 0), (.8 * band(noise(.05), 900, 4200) * env(.05, .001, 5), .07), (.22 * sweep(2600, 7200, .45) * env(.45, .05, 3), .10)), .6)
    ting = lambda f, d: np.sin(2 * np.pi * f * T(d)) * env(d, .001, 7)
    save("phone_crack", mix((band(noise(.09), 1500, 8000) * env(.09, .001, 6) * 1.6, 0), (.5 * ting(3150, .22), .015), (.4 * ting(4270, .18), .05), (.35 * ting(5230, .20), .09), (.3 * ting(3790, .16), .15),
                             (.5 * band(noise(.05), 3000, 9000) * env(.05, .001, 5), .12)), .7)
    save("folk_hello", mix((voice(250, 330, .14, (520, 1700), .15), 0), (voice(330, 420, .30, (620, 1000), .12), .15)), .6)
    save("folk_hey", mix((voice(330, 520, .34, (560, 1900), .3), 0), (voice(300, 260, .16, (700, 1300), .3), .40), (voice(340, 470, .34, (620, 1200), .3), .57)), .7)
    save("folk_thanks", mix((voice(300, 360, .13, (620, 1300), .1), 0), (voice(360, 280, .24, (480, 1700), .1), .15)), .55)
    clap = lambda: band(noise(.045), 900, 3600) * env(.045, .001, 7)
    parts, at = [(.35 * voice(300, 620, .5, (600, 1200), .2), .25)], 0
    while at < 2.2:
        for _ in range(2):
            parts.append((clap() * R.uniform(.5, 1), at + R.uniform(0, .05)))
        at += .15
    save("folk_clap", mix(*parts), .6)

    def squawk(f0, f1, d):
        t = T(d)
        p = np.cumsum((f0 + (f1 - f0) * np.sin(np.pi * (t / d) ** .7)) * (1 + .05 * np.sin(2 * np.pi * 34 * t))) / SR
        return band(2 * (p % 1) - 1 + .25 * R.uniform(-1, 1, len(t)), 1100, 3600) * np.sin(np.pi * t / d) ** .5
    save("gull_cry", mix((squawk(620, 1050, .34), 0), (squawk(660, 1120, .26), .38), (.9 * squawk(640, 1040, .22), .67), (.7 * squawk(600, 960, .20), .92)), .6)
    save("gull_flap", mix(*[(band(noise(.10), 250, 1500) * np.sin(np.pi * T(.10) / .10) ** 1.5 * (1 - .14 * i), .115 * i) for i in range(5)]), .5)


def drinks():
    """A can of beer: it opens, three swallows of the same kind, a happy burp, and the can crumples. Own random numbers again."""
    r = np.random.default_rng(41)

    def hiss(d, lo, hi, k=6, a=.002): return band(r.uniform(-1, 1, int(SR * d)), lo, hi) * env(d, a, k) * 4
    def ring(d, *modes): return sum(g * np.sin(2 * np.pi * f * T(d)) * np.exp(-k * T(d)) for f, k, g in modes) * np.minimum(1, (d - T(d)) / .01)
    tick = ring(.05, (1850, 90, 1), (3400, 110, .7), (5200, 130, .4))
    save("drink_open", mix((.9 * tick, 0), (hiss(.42, 2600, 9000, 5, .004) * 1.1, .035), (.5 * tick, .05), (.4 * sweep(700, 260, .07) * env(.07, .002, 5), .04)), .5)
    # a swallow: the throat closes with a low knock, and the drink glugs after it
    glug = lambda f0, f1, d: sweep(f0, f1, d, .7) * env(d, .008, 3.5)
    save("drink_gulp", mix((glug(170, 95, .09), 0), (.8 * glug(230, 430, .11), .07), (.35 * glug(420, 610, .06), .16), (.15 * hiss(.10, 300, 1200, 5, .01), .02)), .55)
    # the burp: a rough throat whose pitch sags and then lifts at the end, so that it sounds pleased
    d = .62
    t = T(d)
    f = 92 - 26 * np.sin(np.pi * np.clip(t / d * 1.15, 0, 1)) + 34 * np.clip((t / d - .72) / .28, 0, 1) ** 2
    f = f * (1 + .10 * band(r.uniform(-1, 1, len(t)), 12, 40) * 4)
    p = np.cumsum(f) / SR
    saw = 2 * (p % 1) - 1 + .30 * r.uniform(-1, 1, len(t))
    flutter = .72 + .28 * np.sin(2 * np.pi * np.cumsum(27 - 8 * t / d) / SR)
    open_ = np.sin(np.pi * np.clip(t / d, 0, 1)) ** .45 * np.minimum(1, (d - t) / .03)
    save("drink_burp", (band(saw, 260, 620) + .7 * band(saw, 700, 1300) + .12 * band(saw, 1900, 3000)) * flutter * open_, .62)
    crinkle = [(ring(.045, (r.uniform(1300, 2600), 95, 1), (r.uniform(3000, 5600), 120, .7)) * r.uniform(.4, 1), .012 + .30 * (i / 13) ** 1.2 + r.uniform(0, .012)) for i in range(14)]
    save("drink_crush", mix((.8 * hiss(.30, 1400, 6500, 4, .01), 0), (.7 * ring(.10, (410, 45, 1), (930, 60, .6)), .02), *crinkle), .55)
    save("hit_can", mix((ring(.20, (870, 26, 1), (1930, 34, .8), (3260, 46, .5)), 0), (.5 * ring(.12, (980, 38, 1), (2150, 48, .7)), .07), (.3 * ring(.09, (910, 48, 1), (2040, 60, .6)), .125), (.25 * hiss(.04, 1500, 7000, 9), 0)), .5)      # thin tin that hops twice


if __name__ == "__main__":
    main()
    townsfolk()
    ambience()
    mischief()
    drinks()
