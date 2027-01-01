"""All sounds and music of Four Mages, calculated from scratch: no recordings and no samples of others.

Run: python build.py <folder Assets/Games/FourMages/Audio>. Needs numpy. The same numbers give the same files.
"""
import sys
import wave
from pathlib import Path
import numpy as np

RATE = 32000
rng = np.random.default_rng(7)


# --- building blocks
def time(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def noise(seconds):
    return rng.uniform(-1, 1, int(seconds * RATE))


def decay(seconds, half):
    return 0.5 ** (time(seconds) / half)


def attack(sound, seconds):
    n = min(len(sound), max(1, int(seconds * RATE)))
    sound = sound.copy()
    sound[:n] *= np.linspace(0, 1, n)
    return sound


def sweep(seconds, start, end, bend=1.0):
    """The phase of a tone that slides from one pitch to another, in hertz."""
    share = np.linspace(0, 1, int(seconds * RATE)) ** bend
    return 2 * np.pi * np.cumsum(start * (end / start) ** share) / RATE


def band(sound, low, high):
    """Keeps only the pitches between low and high, with soft edges."""
    spectrum = np.fft.rfft(sound)
    pitch = np.fft.rfftfreq(len(sound), 1 / RATE) + 1e-6
    spectrum *= 1 / np.sqrt(1 + (low / pitch) ** 6) / np.sqrt(1 + (pitch / high) ** 6)
    return np.fft.irfft(spectrum, len(sound))


def moving(seconds, lows, highs, pieces=24):
    """Noise whose colour changes on the way, for whooshes."""
    source, n = noise(seconds), int(seconds * RATE)
    out, step = np.zeros(n), n / pieces
    for i in range(pieces + 1):
        share = i / pieces
        window = np.clip(1 - np.abs(np.arange(n) - i * step) / step, 0, 1)
        low, high = (a * (b / a) ** share for a, b in (lows, highs))
        out += band(source, low, high) * window
    return out


def mix(*parts):
    """Parts are (sound, loudness, start in seconds)."""
    out = np.zeros(max(len(s) + int(at * RATE) for s, _, at in parts))
    for sound, loud, at in parts:
        first = int(at * RATE)
        out[first:first + len(sound)] += sound * loud
    return out


def room(sound, seconds=0.5, loud=0.25):
    """A short stone echo."""
    tail = band(noise(seconds) * decay(seconds, seconds / 6), 200, 4500)
    tail /= np.sqrt(np.sum(tail ** 2))
    n = len(sound) + len(tail)
    wet = np.fft.irfft(np.fft.rfft(sound, n) * np.fft.rfft(tail, n), n)
    return np.pad(sound, (0, n - len(sound))) + wet * loud


def bell(pitch, seconds, half, parts=((1, 1), (2.0, .5), (2.76, .35), (5.4, .2), (8.9, .08))):
    t = time(seconds)
    return attack(sum(np.sin(2 * np.pi * pitch * p * t) * a * 0.5 ** (t / (half / p ** .6)) for p, a in parts), .002)


def soft_clip(sound, drive=1.5):
    return np.tanh(sound * drive) / np.tanh(drive)


# --- short sounds
def rune(pitch, colour):
    tone = bell(pitch, .22, .05, ((1, 1), (2, .4), (3.01, .2)))
    return mix((tone, .7, 0), (band(noise(.05), *colour) * decay(.05, .01), .5, 0))


def thump(start, end, seconds, half):
    return np.sin(sweep(seconds, start, end, .5)) * decay(seconds, half)


def clicks(seconds, count, low, high, half=.006):
    out = np.zeros(int(seconds * RATE))
    for at in np.sort(rng.uniform(0, seconds - .03, count)):
        bit = band(noise(.03) * decay(.03, half), low, high) * rng.uniform(.4, 1)
        first = int(at * RATE)
        out[first:first + len(bit)] += bit
    return out


def bones(seed_pitch):
    parts = []
    for i in range(6):
        pitch = seed_pitch * rng.uniform(.7, 1.6)
        knock = bell(pitch, .09, .016, ((1, 1), (2.4, .6), (4.1, .3)))
        parts.append((knock, rng.uniform(.35, .9) * .88 ** i, .005 + i * rng.uniform(.018, .034)))
    return mix(*parts, (band(noise(.06), 1500, 6000) * decay(.06, .01), .4, 0))


def zap(seconds):
    t = time(seconds)
    jitter = np.repeat(rng.uniform(.6, 1.5, len(t) // 90 + 1), 90)[:len(t)]
    buzz = np.sign(np.sin(2 * np.pi * np.cumsum(170 * jitter) / RATE))
    return (band(buzz, 400, 7000) * .6 + band(noise(seconds), 2500, 9000)) * decay(seconds, seconds / 6)


def bubbles(seconds, count, low, high):
    parts = [(np.sin(sweep(.06, p, p * 1.9)) * np.hanning(int(.06 * RATE)), rng.uniform(.3, .9), at)
             for p, at in zip(rng.uniform(low, high, count), rng.uniform(0, seconds - .07, count))]
    return mix(*parts)


def chord(pitches, gap, seconds, half):
    return mix(*[(bell(p, seconds, half), .7, i * gap) for i, p in enumerate(pitches)])


def short_sounds():
    whoosh = lambda s, a, b, c, d: moving(s, (a, b), (c, d)) * np.hanning(int(s * RATE)) ** .7
    yield "RuneFire", rune(523.3, (1500, 5000)), .30
    yield "RuneWater", rune(659.3, (600, 2500)), .30
    yield "RuneStorm", rune(880.0, (3000, 9000)), .28
    yield "RuneEarth", rune(349.2, (200, 1200)), .34
    yield "CastFire", whoosh(.28, 300, 900, 1500, 5000), .42
    yield "CastWater", mix((whoosh(.28, 400, 700, 1800, 2600), .8, 0), (bubbles(.25, 6, 500, 1100), .35, 0)), .40
    yield "CastStorm", zap(.22), .34
    yield "CastEarth", mix((whoosh(.26, 90, 160, 500, 900), 1, 0), (thump(180, 90, .15, .04), .6, 0)), .46
    yield "HitFire", room(mix((band(noise(.5), 120, 3200) * decay(.5, .07), 1.1, 0), (thump(150, 45, .4, .08), 1, 0),
                              (clicks(.5, 16, 1500, 7000), .4, .05))), .62
    yield "HitWater", room(mix((band(noise(.45), 500, 5200) * decay(.45, .07), .9, 0), (thump(240, 90, .2, .05), .6, 0),
                               (bubbles(.45, 14, 400, 1500), .4, .06))), .55
    yield "HitStorm", room(mix((zap(.4), 1, 0), (thump(200, 60, .25, .05), .7, 0)), .7, .35), .55
    yield "HitEarth", room(mix((thump(120, 38, .5, .1), 1.2, 0), (clicks(.45, 22, 250, 2200, .01), .9, .01),
                               (band(noise(.3), 80, 700) * decay(.3, .06), .9, 0))), .64
    yield "Boom", room(soft_clip(mix((thump(110, 28, 1.1, .2), 1.4, 0), (band(noise(1.0), 50, 1600) * decay(1.0, .14), 1.2, 0),
                                     (band(noise(.06), 800, 6000) * decay(.06, .012), .7, 0)), 1.8), .9, .3), .78
    yield "Combo", room(chord((587.3, 880.0, 1174.7), .045, .7, .16), .6, .3), .42
    yield "ComboBig", room(chord((293.7, 440.0, 587.3, 880.0, 1174.7), .05, 1.1, .28), .9, .35), .50
    for i, pitch in enumerate((520, 640, 430), 1):
        yield f"Bones{i}", bones(pitch), .36
    yield "MageHurt", mix((thump(300, 110, .2, .05), 1, 0), (band(noise(.12), 400, 3000) * decay(.12, .025), .8, 0)), .55
    yield "MageFell", room(mix((np.sin(sweep(.8, 440, 110)) * decay(.8, .2), .8, 0), (thump(120, 40, .5, .1), 1, .25))), .58
    yield "MageRevived", room(chord((440, 554.4, 659.3, 880), .07, .8, .2), .8, .35), .48
    yield "Dodge", whoosh(.2, 500, 1400, 2500, 7000), .30
    yield "Miscast", mix((np.sin(sweep(.22, 260, 130)) * decay(.22, .06), 1, 0), (noise(.05) * decay(.05, .01), .2, 0)), .30
    yield "Bow", mix((band(np.sin(sweep(.16, 240, 190)) + .5 * np.sin(sweep(.16, 480, 380)), 150, 3000) * decay(.16, .03), .8, 0),
                     (whoosh(.2, 900, 2500, 3500, 8000), .5, .01)), .40
    yield "Fuse", attack(band(noise(.7), 2500, 9000) * (.6 + .4 * np.sign(np.sin(2 * np.pi * 31 * time(.7)))), .05) * np.linspace(.4, 1, int(.7 * RATE)), .24
    yield "Slam", room(soft_clip(mix((thump(95, 26, 1.2, .22), 1.5, 0), (clicks(.9, 40, 200, 2600, .012), .9, .03),
                                     (bell(146.8, 1.6, .5), .55, 0)), 1.6), 1.1, .35), .80
    yield "BossWindup", attack(band(np.sign(np.sin(sweep(.8, 55, 92))) + .6 * noise(.8), 60, 700), .35) * np.linspace(.3, 1, int(.8 * RATE)), .48
    yield "BossCall", room(mix((bell(146.8, 2.2, .7), 1, 0), (bell(110, 2.2, .8), .8, .28)), 1.4, .5), .62
    yield "Horn", room(attack(band(sum(np.sin(2 * np.pi * 110 * k * time(1.2)) / k for k in range(1, 9)), 90, 1500), .12)
                       * np.minimum(1, np.linspace(5, 0, int(1.2 * RATE))), 1.1, .5), .46
    yield "DoorOpen", room(mix((band(np.sign(np.sin(sweep(.9, 70, 48))) * (.5 + .5 * noise(.9)), 90, 900) * np.hanning(int(.9 * RATE)), 1, 0),
                               (thump(90, 40, .5, .1), 1.1, .8), (chord((587.3, 880), .1, .9, .25), .25, .9)), 1, .4), .55
    yield "Won", room(chord((293.7, 370, 440, 587.3, 740, 880), .13, 2.2, .6), 1.6, .4), .58
    yield "Lost", room(chord((293.7, 277.2, 233.1, 174.6), .32, 2.0, .6), 1.6, .4), .54


# --- music. Everything wraps around, so the end runs into the start without a seam
class Loop:
    def __init__(self, beats, per_minute):
        self.beat = 60 / per_minute
        self.data = np.zeros(int(round(beats * self.beat * RATE)))

    def add(self, sound, beat, loud):
        where = (int(beat * self.beat * RATE) + np.arange(len(sound))) % len(self.data)
        np.add.at(self.data, where, sound * loud)

    def echo(self, seconds, loud):
        tail = band(noise(seconds) * decay(seconds, seconds / 5), 150, 3000)
        tail /= np.sqrt(np.sum(tail ** 2))
        wrapped = np.zeros(len(self.data))
        np.add.at(wrapped, np.arange(len(tail)) % len(wrapped), tail)
        self.data += np.fft.irfft(np.fft.rfft(self.data) * np.fft.rfft(wrapped), len(self.data)) * loud


def note(steps):
    """Half tones from the D below middle C."""
    return 146.83 * 2 ** (steps / 12)


def pad(pitch, seconds, bright=900):
    t = time(seconds)
    tone = sum(np.sin(2 * np.pi * pitch * k * (1 + d) * t + k + d * 999) / k ** 1.3 for k in range(1, 7) for d in (-.0025, 0, .0031))
    edge = np.minimum(1, np.minimum(t, seconds - t) / (seconds * .3))
    return band(tone, 60, bright) * edge ** 1.5


def drum(start=90, half=.09):
    return mix((thump(start, 38, .6, half), 1, 0), (band(noise(.08), 200, 1500) * decay(.08, .012), .3, 0))


def pluck(pitch, half=.3):
    return bell(pitch, 1.6, half, ((1, 1), (2, .45), (3, .22), (4.02, .1)))


def song(chords, tune, per_minute, bright, tune_loud, drums=(), drum_loud=0, low=True, bar=4):
    loop = Loop(len(chords) * bar, per_minute)
    for i, steps in enumerate(chords):
        for s in steps:
            loop.add(pad(note(s), (bar + 1.5) * loop.beat, bright), i * bar - .5, .16)
        if low:
            loop.add(pad(note(steps[0] - 12), (bar + 1) * loop.beat, 300), i * bar - .25, .3)
        for at, start, loud in drums:
            loop.add(drum(start), i * bar + at, drum_loud * loud)
    for at, steps in tune:
        loop.add(pluck(note(steps)), at, tune_loud)
    loop.echo(2.6, .55)
    return loop.data


def songs():
    courtyard = [(0, 7, 15), (-4, 3, 12), (-7, 5, 12), (-5, 2, 11)] * 2
    yield "MusicCourtyard", song(courtyard, [(0, 24), (1.5, 22), (3, 19), (8, 20), (9.5, 19), (11, 15), (16, 24), (17.5, 27), (19, 26), (24, 22), (27, 23)],
                                 76, 1100, .16, ((0, 80, 1), (2.5, 80, .5)), .30), .20
    grave = [(0, 3, 7), (1, 5, 8), (0, 3, 7), (-2, 5, 8)] * 2
    yield "MusicGraveyard", song(grave, [(2, 31), (6, 27), (11, 32), (18, 31), (23, 24), (26, 27), (30, 20)], 66, 650, .10,
                                 ((0, 70, 1), (3, 70, .4)), .22), .19
    chapel = [(0, 7, 12), (3, 10, 15), (-2, 5, 14), (-4, 3, 8), (0, 7, 15), (5, 8, 12), (-5, 2, 11), (-5, 7, 11)]
    yield "MusicChapel", song(chapel, [(i * 2, s) for i, s in enumerate((24, 19, 27, 22, 26, 17, 20, 15, 24, 27, 20, 24, 23, 19, 26, 23))], 72, 1500, .11,
                              ((0, 75, .8), (2, 75, .5)), .22), .19
    boss = [(0, 1, 7), (0, 3, 7), (-4, 3, 8), (-5, 1, 7)] * 2
    yield "MusicBoss", song(boss, [(b * 4 + at, s) for b, s in enumerate((12, 15, 8, 7, 12, 15, 20, 19)) for at in (0, .75, 1.5, 3)], 104, 900, .15,
                            ((0, 95, 1), (.75, 80, .5), (1.5, 95, .8), (2, 110, .5), (3, 95, .9), (3.5, 80, .5)), .55), .24


def save(folder, name, sound, peak):
    sound = sound - sound.mean()
    sound = sound / np.abs(sound).max() * peak
    if not name.startswith("Music"):
        end = min(len(sound), int(.01 * RATE))
        sound[-end:] *= np.linspace(1, 0, end)
        loud = np.nonzero(np.abs(sound) > .0008)[0]
        sound = sound[:loud[-1] + 1]
    with wave.open(str(folder / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes((sound * 32767).astype("<i2").tobytes())


if __name__ == "__main__":
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    for name, sound, peak in short_sounds():
        save(out, name, sound, peak)
    for name, sound, rms in songs():
        sound = sound - sound.mean()
        loud = sound / np.sqrt(np.mean(sound ** 2)) * rms * .5
        save(out, name, soft_clip(loud, 1.1), min(.85, np.abs(loud).max()))
