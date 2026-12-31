"""The hand-made clips of the orangutan: the poses, when they are reached, and what comes later than the rest.

Every line of a track is one pose key: seconds, value. Between two keys it eases; where a track turns round it comes to rest. Hips, shoulders
and head have tracks of their own, so that they do not arrive together, and hanging arms follow where the shoulder was a moment ago.
Turns are degrees: nod forward, to its right, lean to its left. See osb_rig.py for how these get into Unity, and for another way to make
them: animate on the same skeleton by hand and write that over the same file.
"""
import math

import bpy
from mathutils import Quaternion, Vector

from osb_rig import FPS, Pose, euler, look, note, skeleton, write

V = Vector

# where the gait of the game puts the feet while it stands: ball of the foot, toes turned out
FEET = {"L": ((-.16, 0, -.275), -12), "R": ((.16, 0, -.175), 12)}

# the can of the game and how it is held, as in BeerDrink.asset
LIPS, RIM = V((0, .010, .318)), V((0, .1187, -.069))
GRIP = V((.066, -.045, -.030))                                      # from the middle of the can to the wrist, across the palm: right, up, ahead
GRIP_BACK = .055


class Track:
    """Values over time. Eased like a hand-drawn curve: flat where it turns round, never past a key."""

    def __init__(self, *keys, loop=0):
        self.t = [k[0] for k in keys]
        self.v = [tuple(k[1]) if hasattr(k[1], "__len__") else (k[1],) for k in keys]
        self.loop = loop
        if loop:                                                    # the first key comes again at the end
            self.t = [self.t[-1] - loop] + self.t + [self.t[0] + loop, self.t[1] + loop]
            self.v = [self.v[-1]] + self.v + [self.v[0], self.v[1]]
        n = len(self.t)
        self.m = []
        for i in range(n):
            if i in (0, n - 1):
                self.m.append((0,) * len(self.v[0]))
                continue
            before, after = self.t[i] - self.t[i - 1], self.t[i + 1] - self.t[i]
            row = []
            for a, b, c in zip(self.v[i - 1], self.v[i], self.v[i + 1]):
                p, q = (b - a) / before, (c - b) / after
                row.append(0 if p * q <= 0 else 3 * (before + after) / ((2 * after + before) / p + (after + 2 * before) / q))
            self.m.append(tuple(row))

    def __call__(self, t):
        if self.loop:
            t = t % self.loop
        if t <= self.t[0]:
            v = self.v[0]
        elif t >= self.t[-1]:
            v = self.v[-1]
        else:
            i = max(k for k in range(len(self.t) - 1) if self.t[k] <= t)
            h = self.t[i + 1] - self.t[i]
            s = (t - self.t[i]) / h
            a, b, c, d = 2 * s ** 3 - 3 * s * s + 1, s ** 3 - 2 * s * s + s, 3 * s * s - 2 * s ** 3, s ** 3 - s * s
            v = tuple(a * p + b * h * m + c * q + d * h * n for p, m, q, n in zip(self.v[i], self.m[i], self.v[i + 1], self.m[i + 1]))
        return v[0] if len(v) == 1 else V(v)


def ease(a, b, t):
    s = max(0, min(1, (t - a) / (b - a)))
    return s * s * (3 - 2 * s)


def bump(a, b, t):
    return math.sin(math.pi * (t - a) / (b - a)) if a < t < b else 0


def feet(p):
    for tag, (ball, toes) in FEET.items():
        p.leg(tag, ball, toes)


def hang(p, was, tag, off, swing=.7, loose=.55):
    """An arm that hangs by its own weight: the hand is where the shoulder was, and swings a bit past that."""
    s = -1 if tag == "L" else 1
    now, then = p.at["UpperArm" + tag], was.at["UpperArm" + tag]
    wrist = then + (then - now) * swing + V((s * off[0], off[1], off[2]))
    p.arm(tag, wrist, (s * .75, .1, -1), None)
    # the hand is heavy: it hangs down more than the forearm does
    p.turn["Hand" + tag] = Quaternion().slerp(p.turn["Forearm" + tag], loose)


# ---------------------------------------------------------------- idle
class Idle:
    """Stands upright on short straight legs, belly first, and lets the time go by: the weight goes from one leg to the other, a slow look round,
    the long arms come after. This is how it stands in the Style A picture of the main street."""
    seconds = 6.0
    loops = True
    # the head decides, then the hips go, then the shoulders
    weight = Track((0, 0), (1.10, 1), (2.45, .92), (3.95, -1), (5.20, -.9), loop=6)
    gaze = Track((0, (6, 4, 0)), (.75, (1, 30, -4)), (2.05, (3, 34, -6)), (2.75, (13, 6, 0)), (3.55, (0, -32, 5)), (4.90, (-3, -37, 7)), (5.55, (10, -6, 1)), loop=6)
    breath = Track((0, 0), (1.25, 1), (3.0, 0), (4.25, 1), loop=6)

    def torso(self, t):
        p = Pose()
        w, late, air = self.weight(t), self.weight(t - .16), self.breath(t)
        sink = w * w                                                # over one leg the other hip drops and the whole of it rests lower
        p.hips = V((.060 * w, .437 - .009 * sink + .002 * air, -.318 - .006 * sink))       # over its feet, the knees nearly straight
        p.turn["Pelvis"] = euler(-7 + 1.2 * air, -6 * w, 6.0 * w)
        p.turn["Chest"] = euler(5 - 4.0 * air, 7 * late, -6.0 * late)
        p.extra = .012 + .012 * self.breath(t - .12)
        p.belly = 1 + .06 * self.breath(t + .12)                   # the belly first, then the chest
        p.body()
        return p

    def at(self, t):
        p, was = self.torso(t), self.torso(t - .30)
        g = self.gaze(t)
        p.turn["Head"] = euler(g.x, g.y, g.z)
        lag = self.weight(t - .34) - self.weight(t - .10)
        for tag, s in (("L", -1), ("R", 1)):
            hang(p, was, tag, (.120 + .03 * s * lag, -.525 + .006 * self.breath(t - .3), .075 + .07 * s * lag), 1.15)
        p.can = p.at["HandR"].copy()
        return p


class IdleScratch(Idle):
    """Once in a while: the right hand finds the belly, scratches it properly, and it feels good."""
    seconds = 2.8
    loops = False
    weight = Track((0, 0), (.55, -.75), (2.10, -.70), (2.8, 0))
    gaze = Track((0, (6, 4, 0)), (.45, (27, 9, 3)), (1.05, (22, 6, 6)), (1.50, (-13, -7, 11)), (2.15, (-10, -9, 9)), (2.8, (6, 4, 0)))
    breath = Track((0, 0), (.60, .3), (1.6, 1), (2.25, .9), (2.8, 0))
    lean = Track((0, 0), (.50, .7), (1.45, 1), (2.15, .9), (2.8, 0))      # leans back and sticks the belly out
    touch = Track((0, 0), (.14, -.04), (.58, 1), (2.12, 1), (2.62, 0), (2.8, 0))
    strokes = (.62, 2.10, 4.6)                                      # from, until, times a second

    def torso(self, t):
        p = Idle.torso(self, max(0, min(self.seconds, t)))
        k = self.lean(t)
        p.hips += V((0, -.014, .030)) * k
        p.turn["Pelvis"] = euler(-8 * k, 0, 0) @ p.turn["Pelvis"]
        p.turn["Chest"] = euler(-10 * k, 5 * k, 0) @ p.turn["Chest"]
        # the whole of it shakes a little with every stroke
        p.turn["Pelvis"] = p.turn["Pelvis"] @ euler(0, 0, 1.3 * self.stroke(t - .05))
        p.body()
        return p

    def stroke(self, t):
        a, b, f = self.strokes
        return math.sin(2 * math.pi * f * (t - a)) * ease(a, a + .15, t) * (1 - ease(b - .2, b, t))

    def at(self, t):
        t = max(0, min(self.seconds, t))
        p = Idle.at(self, t)
        g = self.gaze(t)
        p.turn["Head"] = euler(g.x, g.y, g.z + 1.6 * self.stroke(t - .10))
        k = self.touch(t)
        free = p.at["HandR"].copy()
        loose = p.turn["HandR"].copy()
        # flat on the belly, the fingers across it; in the space of the pelvis, so that it stays on it
        q = p.turn["Pelvis"]
        spot = p.hips + q @ V((.075, .035 + .042 * self.stroke(t), .262))
        hand = q @ look((-1, -.35 + .22 * self.stroke(t - .03), .02), (.22, .10, 1))
        wrist = spot - hand @ V((0, -.049, .045))
        way = free.lerp(wrist, k) + V((.10, 0, .10)) * math.sin(math.pi * max(0, min(1, k)))     # round the belly, not through it
        hint = V((.75, .1, -1)).lerp(V((1, -.25, -.35)), max(0, k))
        p.arm("R", way, hint, None)
        p.turn["HandR"] = loose.slerp(hand @ look((0, -1, 0), (1, 0, 0)).inverted(), ease(.1, .9, k))
        return p


class IdleBum(Idle):
    """Once in a while: a long arm goes lazily behind it, three slow scratches, then it smells its fingers and acts as if nothing happened."""
    seconds = 5.4
    loops = False
    weight = Track((0, 0), (.65, .95), (2.35, .85), (3.10, .1), (4.10, -.45), (5.4, 0))
    gaze = Track((0, (6, 4, 0)), (.50, (12, 24, -5)), (1.10, (-6, 6, 7)), (2.20, (-9, -4, 9)), (2.75, (17, 12, 0)), (3.05, (19, 11, 0)), (3.62, (-15, -4, -5)),
                 (3.85, (-13, -6, -5)), (4.25, (-2, -36, 5)), (4.45, (-2, -37, 5)), (4.90, (-3, 27, -4)), (5.02, (-3, 28, -4)), (5.4, (6, 4, 0)))
    breath = Track((0, 0), (.80, .4), (2.2, .8), (2.80, .2), (3.30, 1), (3.7, .3), (4.6, .7), (5.4, 0))
    out = Track((0, 0), (.62, 1), (2.30, .95), (2.95, 0), (5.4, 0))       # sticks its bottom out
    back = Track((0, 0), (3.02, 0), (3.50, 1), (3.95, .8), (4.7, 0), (5.4, 0))      # away from its own fingers
    behind = Track((0, 0), (.12, -.03), (.72, 1), (2.36, 1), (2.90, 0), (5.4, 0))
    nose = Track((0, 0), (2.36, 0), (2.94, 1), (3.40, 1), (4.10, 0), (5.4, 0))
    strokes = (.74, 2.40, 1.75)                                     # slow ones

    def torso(self, t):
        p = Idle.torso(self, t)
        k, b = self.out(t), self.back(t)
        p.hips += V((.016, -.014, -.016)) * k + V((0, 0, .012)) * b
        p.turn["Pelvis"] = euler(10 * k - 7 * b, 12 * k, 5 * k) @ p.turn["Pelvis"] @ euler(0, 0, 1.6 * self.stroke(t - .06))
        p.turn["Chest"] = euler(-10 * k - 12 * b, 10 * k, -7 * k) @ p.turn["Chest"]
        p.body()
        return p

    def stroke(self, t):
        a, b, f = self.strokes
        return math.sin(2 * math.pi * f * (t - a)) * ease(a, a + .15, t) * (1 - ease(b - .2, b, t))

    def at(self, t):
        t = max(0, min(self.seconds, t))
        p = Idle.at(self, t)
        g = self.gaze(t)
        sniff = bump(2.96, 3.14, t) + bump(3.14, 3.32, t)           # twice, short
        p.turn["Head"] = euler(g.x + 4.5 * sniff, g.y, g.z + 1.5 * self.stroke(t - .12))
        j, k = self.behind(t), self.nose(t)
        free, loose = p.at["HandR"].copy(), p.turn["HandR"].copy()
        rest = look((0, -1, 0), (1, 0, 0)).inverted()
        # behind it: fingers down over the cheek, the back of the hand to whoever stands there
        q, s = p.turn["Pelvis"], self.stroke(t)
        hand = q @ look((-.38, -1, .30 + .10 * self.stroke(t - .05)), (.30, .15, -1))
        there = p.hips + q @ V((.090, -.112 + .036 * s, -.178)) - hand @ V((0, -.036, .165))
        # under the nose: fingers up, their tips to it
        f = p.turn["Head"]
        smell = f @ look((-.80, 1, -.12), (.25, .15, 1))
        here = p.at["Head"] + f @ V((-.012, .038, .350)) - smell @ V((0, -.030, .215))
        a, b = max(0, min(1, j)), max(0, min(1, k))
        way = free.lerp(there, j).lerp(here, k) + V((.13, .02, -.03)) * math.sin(math.pi * a) + V((.16, -.20, .02)) * math.sin(math.pi * b)      # round it, not through it; to the front the arm swings down past its side
        hint = V((.75, .1, -1)).lerp(V((1, -.25, -.40)), a).lerp(V((.55, -1, -.35)), ease(.30, .90, b))
        p.arm("R", way, hint, None)
        p.turn["HandR"] = loose.slerp(hand @ rest, ease(.1, .95, j)).slerp(smell @ rest, ease(.15, .95, k))
        return p


class IdleHead(Idle):
    """Once in a while: stands there as in the Style A picture, a hand at the back of its head and the elbow far out, and scratches. It does not know either."""
    seconds = 4.4
    loops = False
    weight = Track((0, 0), (.62, -.45), (2.40, -.52), (3.40, -.46), (4.4, 0))
    gaze = Track((0, (6, 4, 0)), (.55, (3, -4, -3)), (1.10, (-8, -20, 5)), (2.05, (-9, -23, 6)), (2.45, (-10, -18, -1)), (3.10, (-9, -21, 1)), (4.4, (6, 4, 0)))
    breath = Track((0, 0), (.9, .7), (1.8, .4), (2.5, 1), (3.3, .4), (4.4, 0))
    touch = Track((0, 0), (.12, -.03), (.78, 1), (3.36, 1), (4.12, 0), (4.4, 0))
    strokes = ((.80, 1.80, 4.0), (2.55, 3.25, 4.0))                 # thinks, scratches once more

    def torso(self, t):
        p = Idle.torso(self, t)
        k = self.touch(t - .05)
        p.turn["Pelvis"] = euler(-3 * k, -15 * k, 0) @ p.turn["Pelvis"]
        p.turn["Chest"] = euler(-3 * k, -15 * k, 0) @ p.turn["Chest"]       # makes itself long on that side
        p.body()
        return p

    def stroke(self, t):
        return sum(math.sin(2 * math.pi * f * (t - a)) * ease(a, a + .12, t) * (1 - ease(b - .16, b, t)) for a, b, f in self.strokes)

    def at(self, t):
        t = max(0, min(self.seconds, t))
        p = Idle.at(self, t)
        g = self.gaze(t)
        p.turn["Head"] = euler(g.x + .8 * self.stroke(t - .08), g.y, g.z + 1.0 * self.stroke(t - .08))
        k = self.touch(t)
        free, loose = p.at["HandR"].copy(), p.turn["HandR"].copy()
        q, s = p.turn["Head"], self.stroke(t)
        hand = q @ look((-.80, .62 + .10 * self.stroke(t - .03), -.30), (.60, .40, -.70))       # the palm on the back of the head, beside the crown
        there = p.at["Head"] + q @ V((.134, .186 + .020 * s, -.095 - .010 * s)) - hand @ V((0, -.036, .138))
        a = max(0, min(1, k))
        way = free.lerp(there, k) + V((.22, .02, .30)) * math.sin(math.pi * a)      # up in front of the shoulder, then past the ear
        hint = V((.75, .1, -1)).lerp(V((1, -.72, .32)), a)
        p.arm("R", way, hint, None)
        p.turn["HandR"] = loose.slerp(hand @ look((0, -1, 0), (1, 0, 0)).inverted(), ease(.1, .92, k))
        return p


# ---------------------------------------------------------------- drink
class Drink:
    """Has a look at it, tips it back in two gulps with everything it has, wipes its mouth and is a happy ape."""
    seconds = 2.9
    loops = False
    at_lips = (.62, .84, 1.58, 1.78)                                # comes, is there, leaves, is gone
    gulps = (.90, 1.24)

    hips = Track((0, (0, .408, -.285)), (.30, (.012, .400, -.292)), (.80, (0, .424, -.262)), (1.45, (0, .430, -.240)), (1.90, (-.022, .405, -.285)),
                 (2.25, (-.030, .410, -.282)), (2.60, (0, .424, -.268)), (2.9, (0, .412, -.280)))
    pelvis = Track((0, (13, 0, 0)), (.30, (17, 3, -2)), (.78, (1, 0, 0)), (1.42, (-9, 0, 0)), (1.86, (10, -4, 3)), (2.25, (9, -5, 3)), (2.58, (-2, 0, 0)), (2.9, (6, 0, 0)))
    chest = Track((0, (22, 2, 0)), (.26, (31, 9, -3)), (.74, (2, -8, 3)), (1.46, (-20, -4, 1)), (1.90, (17, 7, -4)), (2.22, (14, -8, -2)), (2.62, (-7, 0, 0)), (2.9, (7, 0, 0)))
    head = Track((0, (10, 6, 0)), (.24, (33, 15, -5)), (.42, (30, 13, -4)), (.86, (-15, 0, 0)), (1.46, (-46, 0, 0)), (1.84, (4, 9, 4)), (2.16, (6, -13, -6)),
                 (2.52, (-15, 0, 5)), (2.68, (-13, 0, 6)), (2.9, (2, 0, 1)))
    belly = Track((0, 1), (.8, .98), (1.0, 1.03), (1.24, 1.02), (1.5, 1.07), (2.2, 1.05), (2.62, 1.09), (2.9, 1.04))
    extra = Track((0, .01), (.3, 0), (1.45, .035), (1.9, .005), (2.62, .03), (2.9, .015))
    # the middle of the can while it is not at the lips, and how it leans: towards the face
    can = Track((0, (.235, .52, .16)), (.26, (.180, .495, .285)), (.44, (.170, .505, .295)), (.95, (.10, .82, .34)), (1.45, (.10, .82, .34)), (1.95, (.265, .560, .135)),
                (2.30, (.275, .545, .120)), (2.60, (.235, .600, .185)), (2.9, (.235, .565, .165)))
    lean = Track((0, (0, 0, 0)), (.28, (-20, 10, 9)), (.46, (-14, 6, 5)), (.80, (-10, 0, 0)), (1.6, (-10, 0, 0)), (2.0, (10, 8, -12)), (2.35, (8, 8, -10)), (2.62, (-4, 0, 0)), (2.9, (0, 0, 0)))
    tip = Track((.55, 10), (.84, 40), (.98, 58), (1.14, 56), (1.34, 80), (1.48, 84), (1.80, 20))
    elbow = Track((0, (1, -.5, -.6)), (.30, (1, -.35, -.5)), (.75, (1, -.55, -.1)), (1.40, (1, -.35, -.05)), (1.95, (.9, -.3, -.8)), (2.9, (1, -.5, -.6)))
    # the back of the left hand along the mouth, seen from the face, and how much of that there is
    wipes = Track((1.60, 0), (1.66, -.03), (1.98, 1), (2.22, 1), (2.60, 0))
    wipe = Track((1.70, (.140, -.060, .350)), (1.97, (.080, .000, .310)), (2.10, (-.010, .010, .312)), (2.24, (-.110, -.005, .280)), (2.40, (-.200, -.050, .240)))

    def torso(self, t):
        p = Pose()
        p.hips = self.hips(t)
        swallow = sum(bump(g - .04, g + .22, t) for g in self.gulps)
        p.hips.y -= .010 * swallow
        for part, track in (("Pelvis", self.pelvis), ("Chest", self.chest), ("Head", self.head)):
            e = track(t)
            p.turn[part] = euler(e.x + {"Pelvis": 0, "Chest": 2.2, "Head": -5}[part] * swallow, e.y, e.z)
        p.extra, p.belly = self.extra(t), self.belly(t)
        p.body()
        return p

    def at(self, t):
        t = max(0, min(self.seconds, t))
        p, was = self.torso(t), self.torso(max(0, t - .16))
        face = p.turn["Head"]
        a, b, c, d = self.at_lips
        lift = ease(a - .22, b, t) * (1 - ease(c, d + .12, t))
        turn = euler(*self.lean(t))
        middle = self.can(t)
        tipped = face @ euler(-self.tip(t), 0, 0)
        there = p.at["Head"] + face @ LIPS - tipped @ RIM
        middle = middle.lerp(there, lift) + face @ V((.02, -.02, .05)) * math.sin(math.pi * lift)
        turn = turn.slerp(tipped, lift)
        p.can, p.turn["Can"] = middle, turn
        # the wrist stays on the can; the hand lies round it and gives with the forearm
        wrist = middle + turn @ V((GRIP.x, GRIP.y, -GRIP_BACK))
        p.arm("R", wrist, self.elbow(t), turn @ look((0, .12, 1), (1, 0, 0)))
        p.body()
        # the left arm hangs, wipes and drops again
        hang(p, was, "L", (.075, -.485, .105), .9)
        k = self.wipes(t)
        if k:
            free, loose = p.at["HandL"].copy(), p.turn["HandL"].copy()
            q = p.turn["Head"]
            over = p.at["Head"] + q @ self.wipe(t)
            hand = q @ look((1, .12, -.12), (0, .15, -1))           # the back of the hand to the mouth, fingers to its right
            wrist = over - hand @ V((0, .055, .075))
            way = free.lerp(wrist, k) + V((-.12, 0, .14)) * math.sin(math.pi * max(0, min(1, k)))
            p.arm("L", way, V((-.75, .1, -1)).lerp(V((-1, -.30, -.15)), max(0, k)), None)
            p.turn["HandL"] = loose.slerp(hand @ look((0, -1, 0), (-1, 0, 0)).inverted(), ease(.05, .9, k))
        return p


CLIPS = {"Idle": Idle, "IdleScratch": IdleScratch, "IdleBum": IdleBum, "IdleHead": IdleHead, "Drink": Drink}


def pose(clip, t):
    p = clip.at(t)
    feet(p)
    return p


def put(ob, name):
    """Keys the clip on every frame from 1 on; frame 0 is the rest pose. Returns the number of the last frame."""
    clip = CLIPS[name]()
    ob.animation_data_create()
    ob.animation_data.action = bpy.data.actions.new(name)
    rest = Pose()
    for bone in ob.pose.bones:
        for path in ("location", "rotation_quaternion", "scale"):
            bone.keyframe_insert(path, frame=0)
    frames = round(clip.seconds * FPS)
    rows = []
    for f in range(frames + 1):
        p = pose(clip, f / FPS)
        p.put_on(ob, f + 1)
        rows.append({"hips": list(p.hips), **{n: list(p.at[n]) for n in ("Head", "HandL", "HandR", "Can")}, "can": [p.turn["Can"][i] for i in (1, 2, 3, 0)]})
    note("clip_" + name, {"fps": FPS, "frames": rows})
    bpy.context.scene.frame_set(0)
    return frames + 1


def build():
    for name in CLIPS:
        ob = skeleton()
        last = put(ob, name)
        print("[build] " + write(ob, "Orangutan@" + name, last))
        action = ob.animation_data.action
        bpy.data.armatures.remove(ob.data)
        bpy.data.actions.remove(action)
