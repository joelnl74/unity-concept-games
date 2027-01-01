"""video.py <folder with one export folder per mage> <room 640x360> <skeleton 28x28 png> <effects folder> <out.mp4>
A staged animation test, not game footage: real clips, timings and pixel scale in a 640x360 room, shown three or four times larger."""
import sys, math, random
import numpy as np, imageio.v2 as imageio
from PIL import Image, ImageDraw
T, ROOM, SKEL, FX, OUT = sys.argv[1:6]; PREVIEW = sys.argv[6:]      # extra arguments: seconds to save as stills instead of a film
FPS, K, W, H = 30, 3, 640, 360; MAGES = ['violet', 'blue', 'green', 'orange']
TIME = dict(idle=[140]*4, walk=[90]*6, cast=[60, 80, 120])
SPR = {(m, c, f): [s.crop((i*64, 0, i*64+64, 64)) for i in range(s.width//64)] for m in MAGES for c in TIME for f in 'SENW' for s in [Image.open(f'{T}/{m}/{c}_{f}.png').convert('RGBA')]}
TIP = dict(E=(14, -13), W=(-14, -13), N=(-15, -21), S=(14, -4))
ELEM = dict(violet='Storm', blue='Water', green='Earth', orange='Fire')
def strip(name, n): s = Image.open(f'{FX}/{name}.png').convert('RGBA'); w = s.width//n; return [s.crop((i*w, 0, i*w+w, s.height)) for i in range(n)]
IMP = {n: strip('Impact'+n, 8) for n in ['Fire2', 'Fire3', 'Water2', 'Water3', 'Earth2', 'Earth3', 'Storm2', 'Storm3', 'Thunder', 'Meteor', 'Magma', 'Geyser', 'Maelstrom']}
FLY = {e: strip('Flight'+e, 4) for e in ELEM.values()}
def skeleton():
    """Four walking frames from one picture: the legs swap places and the upper body bobs."""
    s = Image.open(SKEL).convert('RGBA'); b = s.getbbox(); s = s.crop(b); w, h = s.size; cut = h-7; top, legs = s.crop((0, 0, w, cut)), s.crop((0, cut, w, h)); mid = w//2-2; fr = []
    for dx, up in ((0, 0), (1, 1), (2, 0), (1, 1)):
        f = Image.new('RGBA', (w+4, h+1)); l, r = legs.crop((0, 0, mid, 7)), legs.crop((mid, 0, w, 7))
        f.alpha_composite(l, (2+dx, cut+1-(up if dx else 0))); f.alpha_composite(r, (2+mid-dx, cut+1)); f.alpha_composite(top, (2, 1-up)); fr.append(f)
    return fr
SK = skeleton(); SKL = [f.transpose(Image.FLIP_LEFT_RIGHT) for f in SK]
def face(dx, dy): return ('E' if dx > 0 else 'W') if abs(dx) >= abs(dy) else ('S' if dy > 0 else 'N')
# where every mage walks and looks; casting happens by itself when skeletons come close
PLAN = dict(violet=[(0, 'at', 250, 385), (.2, 'go', 250, 205), (4.0, 'face', 'W'), (7.6, 'go', 225, 180), (11.0, 'go', 262, 165), (13.6, 'go', 235, 215), (17.6, 'go', 262, 215), (18.9, 'face', 'S')],
 blue=[(0, 'at', 290, 395), (.5, 'go', 290, 225), (4.0, 'face', 'S'), (7.2, 'go', 265, 262), (10.6, 'go', 300, 275), (13.9, 'go', 270, 245), (17.6, 'go', 300, 228), (18.9, 'face', 'S')],
 green=[(0, 'at', 335, 395), (.5, 'go', 335, 225), (4.0, 'face', 'E'), (7.9, 'go', 372, 262), (11.3, 'go', 335, 168), (14.2, 'go', 365, 245), (17.6, 'go', 340, 228), (18.9, 'face', 'S')],
 orange=[(0, 'at', 375, 385), (.2, 'go', 375, 205), (4.0, 'face', 'N'), (7.4, 'go', 405, 190), (10.9, 'go', 395, 222), (13.8, 'go', 385, 190), (17.6, 'go', 378, 215), (18.9, 'face', 'S')])
SPELLS = dict(violet=['Storm2', 'Storm3', 'Storm2', 'Thunder'], blue=['Water2', 'Water3', 'Geyser', 'Water2', 'Maelstrom'], green=['Earth2', 'Earth3'], orange=['Fire2', 'Fire3', 'Magma', 'Fire2', 'Meteor'])
def aim(m, foes):
    """The skeleton with the most others around it, not too close to any mage's feet."""
    near = [q for q in foes if 45 < math.hypot(q[0]-m.x, q[1]-m.y) < 175 and 20 < q[0] < 620] or [q for q in foes if math.hypot(q[0]-m.x, q[1]-m.y) < 175]
    return max(near, key=lambda q: sum(math.hypot(o[0]-q[0], (o[1]-q[1])*1.6) < 40 for o in foes)-math.hypot(q[0]-m.x, q[1]-m.y)/60) if near else None
END = 22.0
class Mage:
    def __init__(s, name): s.n, s.plan, s.f, s.c, s.t0, s.goal, s.shot = name, list(PLAN[name]), 'N', 'idle', 0, None, None; s.x = s.y = 0; s.ready = 4.6+MAGES.index(name)*.3; s.k = 0
    def step(s, t, dt, out, foes):
        while s.plan and s.plan[0][0] <= t:
            p = s.plan.pop(0)
            if p[1] == 'at': s.x, s.y = p[2:]
            elif p[1] == 'face': s.f, s.c, s.t0, s.goal = p[2], 'idle', t, None
            elif p[1] == 'go': s.goal, s.c, s.t0 = p[2:], 'walk', t
        if s.goal:
            dx, dy = s.goal[0]-s.x, s.goal[1]-s.y; d = math.hypot(dx, dy)
            if d < 1.6: s.x, s.y = s.goal; s.goal = None; s.c, s.t0 = 'idle', t
            else: s.f = face(dx, dy); s.x += dx/d*54*dt; s.y += dy/d*54*dt
        if s.c == 'idle' and not s.goal and t >= s.ready and (q := aim(s, foes)):
            name = SPELLS[s.n][s.k % len(SPELLS[s.n])]; s.k += 1; s.ready = t+(1.25 if name[-1] != '2' else .95)
            s.f = face(q[0]-s.x, q[1]-s.y); s.c, s.t0, s.shot = 'cast', t, (q[0], q[1], name)
        if s.c == 'cast':
            if s.shot and t-s.t0 >= .06: a = TIP[s.f]; out.append([s.n, s.x+a[0], s.y+a[1], *s.shot, t]); s.shot = None
            if t-s.t0 >= .46: s.c, s.t0 = 'idle', t          # the last cast frame is held for a moment
    def image(s, t):
        ms = (t-s.t0)*1000; seq = TIME[s.c]; i = 0
        if s.c == 'cast': i = 0 if ms < 60 else 1 if ms < 140 else 2
        else: i = int(ms//seq[0]) % len(seq)
        return SPR[s.n, s.c, s.f][i]
def main():
    rnd = random.Random(4); bg = Image.open(ROOM).convert('RGBA'); ms = [Mage(n) for n in MAGES]; shots, hits, bones, foes = [], [], [], []
    wave = [(2.2+i*.17, 'LR'[i % 2]) for i in range(24)] + [(6.6+i*.2, 'LRTB'[i % 4]) for i in range(30)] + [(12.7+i*.13, 'LRB'[i % 3]) for i in range(16)]
    spawn = []
    for t, side in wave:
        x, y = dict(L=(-12, rnd.randint(150, 270)), R=(652, rnd.randint(150, 270)), T=(rnd.randint(250, 390), 76), B=(rnd.randint(200, 440), 372))[side]; spawn.append((t, x, y, rnd.uniform(34, 46), rnd.random()))
    if not PREVIEW: vid = imageio.get_writer(OUT, fps=FPS, codec='libx264', quality=8, macro_block_size=8, pixelformat='yuv420p')
    want = {round(float(v)*FPS) for v in PREVIEW}
    for n in range(int(END*FPS)):
        t, dt = n/FPS, 1/FPS
        while spawn and spawn[0][0] <= t: foes.append(list(spawn.pop(0)[1:]))
        for m in ms: m.step(t, dt, shots, foes)
        for q in foes[:]:
            m = min(ms, key=lambda m: math.hypot(m.x-q[0], m.y-q[1])); dx, dy = m.x-q[0], m.y-q[1]; d = math.hypot(dx, dy) or 1; go = q[2] if d > 24 else 0
            q[0] += dx/d*go*dt; q[1] += dy/d*go*dt; q.append(dx < 0) if len(q) == 4 else q.__setitem__(4, dx < 0)
            for o in foes:
                if o is not q and abs(o[0]-q[0]) < 11 and abs(o[1]-q[1]) < 7: q[0] += .5 if q[0] >= o[0] else -.5; q[1] += .3 if q[1] >= o[1] else -.3
        for s in shots[:]:
            dx, dy = s[3]-s[1], s[4]-s[2]; d = math.hypot(dx, dy); st = 260*dt
            if d <= st: shots.remove(s); hits.append((s[3], s[4], s[5], t))
            else: s[1] += dx/d*st; s[2] += dy/d*st
        for x, y, name, t0 in hits:
            big = 46 if name[-1] in '3cnrm' else 32
            if t-t0 < .25:
                for q in foes[:]:
                    if math.hypot(q[0]-x, (q[1]-y)*1.6) < big: foes.remove(q); bones.append((q[0], q[1], q[4], t, rnd.random()))
        hits = [h for h in hits if t-h[3] < .72]; bones = [b for b in bones if t-b[3] < .55]
        if PREVIEW and n not in want: continue
        im = bg.copy(); sh = Image.new('RGBA', im.size); d = ImageDraw.Draw(sh)
        for m in ms: x, y = round(m.x), round(m.y); d.ellipse((x-9, y-2, x+8, y+2), fill=(8, 6, 16, 120))
        im.alpha_composite(sh); todo = []
        for m in ms: todo.append((m.y, m.image(t), round(m.x)-32, round(m.y)-56))
        for q in foes: f = (SKL if q[4] else SK)[int(t*9+q[3]*4) % 4]; todo.append((q[1], f, round(q[0])-f.width//2, round(q[1])-f.height+2))
        for x, y, left, t0, r in bones:      # a hit skeleton turns bright and falls apart downward
            a = np.array((SKL if left else SK)[0]); k = (t-t0)/.55; g = np.random.default_rng(int(r*1e6)).random(a.shape[:2]); a[g < k, 3] = 0
            if k < .2: a[a[..., 3] > 0, :3] = (255, 244, 220)
            f = Image.fromarray(a); h = max(3, round(f.height*(1-k*.6))); f = f.resize((f.width, h), 0); todo.append((y-1, f, round(x)-f.width//2, round(y)-h+2))
        for x, y, name, t0 in hits:
            f = IMP[name][min(7, int((t-t0)/.09))]; todo.append((y+2, f, round(x)-f.width//2, round(y)-round(f.height*(.72 if name in ('Geyser', 'Meteor') else .6))))
        for _, f, x, y in sorted(todo, key=lambda v: v[0]):
            lay = Image.new('RGBA', im.size); lay.paste(f, (x, y)); im.alpha_composite(lay)
        for name, x, y, tx, ty, _, _ in shots:
            f = FLY[ELEM[name]][int(t*16) % 4].rotate(-math.degrees(math.atan2(ty-y, tx-x)), 0, expand=True); lay = Image.new('RGBA', im.size); lay.paste(f, (round(x)-f.width//2, round(y)-f.height//2)); im.alpha_composite(lay)
        out = im.convert('RGB')
        fade = min(1, t/.5)
        if fade < 1: out = Image.blend(Image.new('RGB', out.size), out, fade)
        if 4.4 <= t < 18.6: out = out.crop((78, 72, 558, 342))      # closer for the fight: still whole pixels, four times instead of three
        out = out.resize((W*K, H*K), 0)
        if PREVIEW: out.save(f'{OUT}_{t:05.2f}.png')
        else: vid.append_data(np.asarray(out))
    if PREVIEW: return
    # second part: every clip and facing close up, six times larger
    for n in range(int(8*FPS)):
        t = n/FPS*1000; im = Image.new('RGBA', (320, 180), (42, 40, 56, 255))
        order = [('idle', 2000), ('walk', 3600), ('cast', 2400)]; u = t
        for c, long in order:
            if u < long: break
            u -= long
        for r, m in enumerate(MAGES):
            for q, f in enumerate('SENW'):
                if c == 'cast': v = u % 600; i = 0 if v < 60 else 1 if v < 140 else 2 if v < 400 else -1; s = SPR[m, 'idle', f][0] if i < 0 else SPR[m, c, f][i]
                else: s = SPR[m, c, f][int(u//TIME[c][0]) % len(TIME[c])]
                im.alpha_composite(s.crop((8, 15, 56, 59)), (40+q*64, 2+r*45))
        vid.append_data(np.asarray(im.convert('RGB').resize((1920, 1080), 0)))
    vid.close()
main()
