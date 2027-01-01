"""python -I alive.py <package folder> : props without flames into masonry/, flame strips, banner and water strips into animated/."""
import sys, os, json, math, random
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H)
from PIL import Image
import stone as S
V = sys.argv[1]; M, A = (os.path.join(H, '..', d) for d in ('masonry', 'animated')); os.makedirs(A, exist_ok=True)
meta = {s['id']: s for f in ('sprites.json', 'maps/art.json') for s in json.load(open(f'{V}/{f}', encoding='utf-8'))}
art = lambda k: S.regrade(Image.open(f"{V}/{meta[k]['src']}"))
FIRE = [(164, 66, 26), (214, 94, 28), (246, 134, 32), (253, 184, 62), (255, 226, 132), (255, 247, 212)]
def noise(seed, px, py):
    R = random.Random(seed); g = [[R.random() for _ in range(px)] for _ in range(py)]
    def f(x, y):
        a, b = math.floor(x), math.floor(y); u, v = x-a, y-b; u, v = u*u*(3-2*u), v*v*(3-2*v); q = lambda i, j: g[j % py][i % px]
        return (q(a, b)*(1-u)+q(a+1, b)*u)*(1-v)+(q(a, b+1)*(1-u)+q(a+1, b+1)*u)*v
    return f
def flame(im, cx, base, w, h, t, seed, tongues=1.0):
    """one frame of a fire at phase t (0..1); everything that moves runs once around, so the strip loops"""
    n1, n2 = noise(seed, 16, 6), noise(seed+1, 32, 8); p = im.load(); T = 2*math.pi*t
    for y in range(max(0, int(base-h*1.25)), base+1):
        v = (base-y)/h; sway = (.16*math.sin(T+v*3)+.07*math.sin(2*T+v*5+seed))*v**1.3
        for x in range(im.width):
            u = (x+.5-cx)/(w/2); r = (1-v)**.8*(1 if v > .12 else .8+v*1.6) if v < 1 else 0
            a = n1(x*.30*tongues, (y+t*6*7)/7)-.5; b = n2(x*.55*tongues, (y+t*8*5)/5)-.5
            q = r-abs(u-sway*1.6)+a*(.25+.85*v)+b*(.1+.45*v)-max(0, v-.7)*.5
            if q <= .05 or y < 1: continue
            i = min(5, int((q-.05)*6.2*(1.12-v*.55))); i = max(0, i-(1 if v > .7 else 0)); p[x, y] = FIRE[i]+(255,)
def lone(im):
    """no single dark pixels, sparks stay as pairs"""
    p = im.load(); out = []
    for y in range(im.height):
        for x in range(im.width):
            if p[x, y][3] and not any(0 <= x+a < im.width and 0 <= y+b < im.height and p[x+a, y+b][3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))): out.append((x, y))
    for q in out: p[q] = (0, 0, 0, 0)
# small flames by hand: three wide, seven high, eight moments
TINY = ["...|...|.2.|.3.|343|242|.1.", "...|.2.|.3.|.3.|343|242|.1.", "...|2..|.3.|.3.|343|342|.1.", "...|...|.2.|34.|343|242|.1.", "...|...|..2|.3.|343|243|.1.", "...|..2|.3.|.3.|343|242|.1.", ".2.|.3.|.3.|343|343|242|.1.", "...|...|.3.|343|343|242|.1."]
def tiny(im, x, y, f):
    """foot of the wick at x, y"""
    for j, r in enumerate(TINY[f % 8].split('|')):
        for i, c in enumerate(r):
            if c != '.' and 0 <= y-6+j < im.height: im.putpixel((x-1+i, y-6+j), FIRE[int(c)]+(255,))
info = {}
def strip(name, frames, ms, lit, top):
    w, h = frames[0].size; s = Image.new('RGBA', (w*len(frames), h))
    for i, f in enumerate(frames): s.paste(f, (i*w, 0))
    s.save(f'{A}/{name}.png'); info[name] = dict(sheet=f'{name}.png', cell=[w, h], frames=len(frames), ms=ms, lit=lit, above=top)   # above: rows the cell reaches over the prop's own picture
def hot(p): return p[3] and p[0] > 150 and p[0] > p[2]*1.9 and p[0] > p[1]*1.08
# --- brazier
b = art('brazier'); p = b.load(); eyes = []
for y in range(b.height):
    for x in range(b.width):
        if y < 21: p[x, y] = (0, 0, 0, 0)
        elif 22 <= y <= 31 and hot(p[x, y]): eyes.append((x, y, p[x, y])); p[x, y] = (58, 28, 26, 255)
done = {(x, y) for x, y, c in eyes}
for y in range(21, b.height):  # the fire's own light falls on bowl and foot in the game, so the stone itself stays dark
    for x in range(b.width):
        if p[x, y][3] and (x, y) not in done: l = (.3*p[x, y][0]+.59*p[x, y][1]+.11*p[x, y][2])*.58; p[x, y] = min(S.RGB, key=lambda c: abs(.3*c[0]+.59*c[1]+.11*c[2]-l))+(p[x, y][3],)
b.save(f'{M}/brazier.png'); F = []
for f in range(12):
    im = Image.new('RGBA', (32, 56)); t = f/12; flame(im, 16, 29, 20, 23, t, 5); flame(im, 11, 29, 8, 13, (t+.3) % 1, 9); flame(im, 21, 29, 8, 14, (t+.6) % 1, 12); lone(im)
    for x in range(8, 24): im.putpixel((x, 29), FIRE[3 if (x+f) % 5 else 4]+(255,))
    for x, y, c in eyes:
        k = .5+.5*math.sin(2*math.pi*t+x*.5)*.6+.2*math.sin(4*math.pi*t+y); l = (c[0]+c[1])/2; i = max(0, min(5, int((l-90)/36+k*1.6))); im.putpixel((x, y+8), FIRE[i]+(255,))
    F.append(im)
strip('fire_brazier', F, 85, False, 8)
# --- wall torch
b = art('sconce'); p = b.load()
for y in range(0, 9):
    for x in range(6, 16): p[x, y] = (0, 0, 0, 0) if y < 8 else p[x, y]
b.save(f'{M}/sconce.png'); F = []
for f in range(10):
    im = Image.new('RGBA', (16, 28)); flame(im, 10.5, 12, 8, 12, f/10, 21, 1.4); lone(im); im.putpixel((10, 12), FIRE[5]+(255,)); im.putpixel((9, 12), FIRE[4]+(255,)); im.putpixel((11, 12), FIRE[3]+(255,)); F.append(im)
strip('fire_sconce', F, 85, False, 4)
# --- candles, candle stand
for k, wicks, cut in (('candles', ((7, 2), (5, 6), (10, 8)), None), ('candelabra', ((12, 7), (5, 13), (19, 13)), ((10, 15, 0, 7), (3, 8, 0, 13), (16, 22, 0, 13)))):
    b = art(k); p = b.load()
    for a, c, d, e in cut or ():
        for y in range(d, e):
            for x in range(a, c): p[x, y] = (0, 0, 0, 0)
    b.save(f'{M}/{k}.png'); F = []
    for f in range(8):
        im = Image.new('RGBA', (b.width, b.height+8))
        for i, (x, y) in enumerate(wicks): tiny(im, x, y+8, f+i*3)
        F.append(im)
    strip('fire_'+k, F, 110, False, 8)
# --- lantern of the signpost: only its glass
b = art('waypost'); p = b.load(); g = [(x, y, p[x, y]) for y in range(28, b.height) for x in range(20, b.width) if hot(p[x, y])]; F = []
for f in range(8):
    im = Image.new('RGBA', b.size)
    for x, y, c in g: l = (c[0]+c[1])/2; im.putpixel((x, y), FIRE[max(0, min(5, int((l-90)/36+(0, 1, 1, 0, 1, 2, 1, 0)[f]*.8)))]+(255,))
    F.append(im)
strip('fire_waypost', F, 120, False, 0)
# --- banner in a slow draught
b = Image.open(f"{V}/{meta['banner']['src']}").convert('RGBA'); p = b.load()
for y in range(b.height):
    for x in range(b.width):
        r, g_, b_, a = p[x, y]
        if a and r > 1.7*g_ and r > 1.25*b_ and r > 60: p[x, y] = (int(r*.72), int(g_*.9), int(b_*.95+6), a)
y0 = b.getbbox()[1]; F = []
for f in range(8):
    im = Image.new('RGBA', b.size)
    for y in range(b.height):
        k = max(0, (y-y0-5)/(b.height-y0-5)); o = round(1.7*k*math.sin(2*math.pi*f/8-k*3.2)); im.paste(b.crop((0, y, b.width, y+1)), (o, y))
    F.append(im)
strip('banner', F, 170, True, 0)
# --- water: 64 x 64, glints drift and fade, loops
base = Image.open(f'{V}/textures/water.png').convert('RGB'); R = random.Random(4); dark = (22, 23, 44); g = [(R.randrange(64), R.randrange(64), R.randrange(4, 10), R.random(), R.choice((0, 0, 1, 1, 2))) for _ in range(110)]; F = []
for f in range(12):
    im = Image.new('RGBA', (64, 64), dark+(255,)); p = im.load()
    for x, y, l, ph, k in g:
        s_ = math.sin(2*math.pi*(f/12+ph)); c = ((28, 33, 62), (34, 46, 86), (52, 84, 140))[k]
        if s_ < -.35: continue
        n = int(l*(.5+.5*s_))+1
        for i in range(n):
            p[(x+i+round(1.5*math.sin(2*math.pi*(f/12+ph+.2)))) % 64, y] = c+(255,)
            if i > n//2 and k: p[(x+i+1) % 64, (y+1) % 64] = (28, 33, 62, 255)
    F.append(im)
strip('water', F, 150, True, 0)
# --- small flame for the first rooms
F = []
for f in range(8): im = Image.new('RGBA', (5, 8)); tiny(im, 2, 7, f); F.append(im)
strip('fire_small', F, 110, False, 0)
# --- light that falls through a window: grey steps, the game gives it its colour
im = Image.new('RGBA', (72, 88)); p = im.load()
for y in range(88):
    for x in range(72):
        v = y/88; c = 36; w = 11+v*20; u = (x+.5-c)/w
        if abs(u) >= 1 or min(abs(u-.34), abs(u+.34)) < .05: continue
        k = (1-v)**1.1*(1-abs(u)**3); k = int(k*6+.5)/6
        if k > 0: p[x, y] = (255, 255, 255, int(k*110))
im.save(f'{A}/window_beam.png')
json.dump(info, open(f'{A}/animated.json', 'w'), indent=1); print({k: (v['cell'], v['frames']) for k, v in info.items()})
