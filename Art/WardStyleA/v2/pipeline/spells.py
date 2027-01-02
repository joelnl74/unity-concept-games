"""Spells in the language of our reference art (references/Elemental_Combos.png): steam in solid curls, wet mud with arms, one branching crack
with slabs of rock, bolts with a white core that light the floor, a blaze of long spikes. Same names, sizes and order of frames as the pictures they replace.
python spells.py <out folder> [names]. Impacts have 8 frames, what stays has 4 and loops. 16 pixels are one metre."""
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import elements
from burst import field, rgb, strip
FLAT = .58; OUT = '120714'
STEAM = ('3a3050', '5f4d68', '82687e', 'a88592', 'cba6a0', 'ecccb6')  # from the reference, the darkest tones a little cooler
CLOUD = ('120a26', '20153e', '352560', '573f92', '8a6cc8', 'cdb2f4')
MUD = ('170c12', '35201f', '4f302b', '683f35', '8f5d4b', 'c19078'); TEAL = ('245a70', '318ca5', '46c4dd', 'b6f2f4')
LAVA = ('431018', '8a2416', 'd8400e', 'f7740c', 'fdb01c', 'fdecb9'); ROCK = ('120714', '2a1826', '4a3240', '745660', 'aa8c86', 'dec4b0')
VOLT = ('2c1160', '5a17a8', '8c2ce4', 'c55ff6', 'f0b4fc', 'fdf3ff')
ink = lambda c, a=255: (*map(int, rgb(c)), a)
def grid(w, h): y, x = np.mgrid[0:h, 0:w]; return x+.5, y+.5
def paint(w, h, parts):
    im = np.zeros((h, w, 4))
    for m, c, a in parts: im[m] = (*rgb(c), a)
    return Image.fromarray(im.astype('uint8'), 'RGBA')
def shift(m, dx, dy): o = np.zeros_like(m); h, w = m.shape; o[max(0, dy):h+min(0, dy), max(0, dx):w+min(0, dx)] = m[max(0, -dy):h+min(0, -dy), max(0, -dx):w+min(0, -dx)]; return o
def grow(m): return m | shift(m, 1, 0) | shift(m, -1, 0) | shift(m, 0, 1) | shift(m, 0, -1)
def depth(m, n):
    """how many steps inside the edge, up to n"""
    d = m.astype(int); k = m
    for i in range(n): k = ~grow(~k) if i % 2 else ~grow(~k) ; d += k
    return d
# --- steam -----------------------------------------------------------------------------------------------------------------
def puffs(w, h, discs, pal, al, seed, tear=0.):
    """round lumps that melt into one body, lit from the upper left, in flat tones with hard edges. discs: (x, y, r, lift) or a curl"""
    X, Y = grid(w, h); H = np.full((h, w), -99.); n = field(seed); hole = np.zeros((h, w), bool); band = np.full((h, w), np.nan)
    for c in discs:
        if c[0] == 'curl': continue
        x, y, r, z = c
        if r < .8: continue
        d = (X-x)**2+((Y-y)*1.04)**2; m = d < r*r; H[m] = np.maximum(H[m], z+np.sqrt(r*r-d[m])*.9)
    on = H > -90; G = np.where(on, H, H[on].min()-1 if on.any() else 0); gy, gx = np.gradient(G); l = (.34*gx+.8*gy+.5)/np.sqrt(gx*gx+gy*gy+1)+.12*(n(X/5+40, Y/3.4+40)-.5)
    for c in discs:
        if c[0] != 'curl' or c[3] < 2: continue
        _, x, y, r, way, sd, turn = c; u, v = (X-x)*way/r, (Y-y)*1.05/r; a = np.arctan2(v, u); p = np.hypot(u, v); q = field(sd+900); lump = 1+.1*np.abs(np.sin(a*2.5+sd))+.16*(q(np.cos(a)*2+20, np.sin(a)*2+20)-.5); m = (p < lump) & (v < .8)
        # the tip hangs down in front; the gap runs under it, up behind it and ends above it
        du, dv = u+.42, v-.02; b = np.degrees(np.arctan2(dv, du))+turn*25; b = np.where(b < -110, b+360, b); e = np.hypot(du, dv)+.05*(q(X/3+50, Y/3+50)-.5); t = np.clip((165-b)/235, 0, 1); gap = (b > -70) & (b < 200) & (np.abs(e-.43-.05*t) < (.17 if r < 11 else .21)*(1-t)**.7+.02) | (b > 95) & (b < 172) & (e > .3) & (u < -.2) & (v < .75); tip = (e < .45) & (b > -70) & (u < .2) | (u < -.3) & (v < .2)
        wall = ~tip & (e > .3) & (b > -60) & (b < 100); e_ = max(1, r/8); shade = .6-.5*v-.1*u*way+.2*(q(X/5/e_+20, Y/3.4/e_+20)-.5)+.14*np.cos((lump-p)*13); shade = np.where(tip, .62-.75*(v+.15)+.16*(q(X/4+20, Y/3+20)-.5), shade); shade = np.where(wall, shade-.62*np.clip(1-(e-.42)/.34, 0, 1), shade)
        new = m & ~gap; l = np.where(new, shade, l); on |= new; hole = (hole & ~new) | (gap & m)
    on &= ~hole
    if tear: on &= n(X/6+20, Y/5+20) > tear
    i = np.select([l > .86, l > .64, l > .36, l > .04, l > -.4], [5, 4, 3, 2, 1], 0); i = np.where(on & ~shift(on, 0, -1), np.minimum(i, 1), i); k = [(np.pad(i, 1, mode='edge')[1+b:h+1+b, 1+a:w+1+a]) for a, b in ((0, 1), (0, -1), (1, 0), (-1, 0))]; alone = sum(x == i for x in k) == 0; i = np.where(alone, k[2], i)
    return paint(w, h, [(on & (i == k_), c, al) for k_, c in enumerate(pal)])
def curl(x, y, r, way, seed, turn=0., k=1.):
    """the head of a wave of steam: a full round lump with one hook cut into it from the front. (x, y) is its middle, way: 1 rolls to the left"""
    return [('curl', x, y, r*k, way, seed, turn)]
def train(x, y, long_, way, big, seed, wob=0., heads=((.42, .56), (.86, 1.)), rise=.62):
    """a stream of steam that creeps over the floor and rises: thin flat tail, lumps that get larger, waves on its back, the last one the largest"""
    q = random.Random(seed); o = []; n = 30; X = lambda s: x+way*long_*(s-.5); Yy = lambda s: y-big*rise*s**1.5-big*.14*math.sin(s*8+seed)
    for i in range(n+1):
        s = i/n; r = big*(.1+.34*s**.75)*(1+.26*math.sin(i*1.9+seed)*min(1, s*3)); o.append((X(s), Yy(s)-r*.25+.5*math.sin(wob+i*.7), r, 0))
    for s, k in heads:
        r = big*.8*k
        if r > 5: o += curl(X(s), Yy(s)-big*.06*k-r*.6, r, way, seed+int(s*9), .2*math.sin(wob+s*4))
    for j in range(3): s = q.uniform(.55, 1); o.append((X(s)+q.uniform(-.2, .25)*big*way, Yy(s)+big*.1, big*q.uniform(.2, .32), 3))
    return o
def crumbs(d, q, w, h, x, y, rx, ry, n, pal, g=0):
    for _ in range(n):
        a = q.uniform(0, math.tau); r = math.sqrt(q.random()); px, py = int(x+rx*r*math.cos(a)), int(y+ry*r*math.sin(a)-g*q.uniform(.5, 1)); k = q.choice((1, 2, 2, 3))
        if 1 < px < w-4 and 1 < py < h-3: d.rectangle((px, py, px+k, py+(k > 1)), fill=ink(pal[q.choice((2, 3, 4))]))
def steamzone(n, seed, pal=STEAM, al=232, count=None, big=None):
    """steam that stays: streams with hooked waves, drops and sparks that rise between them"""
    o = []; S = streams(n, seed, *(((.62, 1, .5), big or n*.215) if n < 120 else ((.6, 1, .72, .42), big or n*.18) if n < 170 else ((.55, .8, 1, .7, .42), big or n*.145)))
    for f in range(4):
        im = Image.new('RGBA', (n, n)); X, Y = grid(n, n); r = np.hypot(X-n/2, (Y-n/2)*1.06)/(n/2-3); k = field(seed+3); veil = (r+.3*(k(X/15+20, Y/11+20)-.5) < .9) & (k(X/26+40+.1*math.cos(f*math.pi/2), Y/9+40+.1*math.sin(f*math.pi/2)) > .42); im.alpha_composite(paint(n, n, [(veil, pal[1], 70)]))
        for s, t in S: im.alpha_composite(puffs(n, n, t(math.tau*f/4), pal, al, s))
        dots(im, n, R=n/2-4, seed=seed, f=f, count=n//12); o.append(im)
    return o
def steam(w, h, oy, rx, seed, count, big, pal=STEAM):
    """steam that is pushed out on all sides: a close heap, then curls that roll away and come apart"""
    q = random.Random(seed); A = [(math.tau*(i+q.uniform(-.24, .24))/count+.3, q.uniform(.8, 1.04), (1.2, .78, 1.02, .68, 1.1)[i % 5]) for i in range(count)]; o = []; fl = min(.66, (h-oy-6)/rx)
    for f in range(8):
        g = (.24, .5, .68, .8, .88, .94, .98, 1)[f]; z = big*(.8, 1.1, 1.12, 1.05, .95, .8, .58, .36)[f]; im = Image.new('RGBA', (w, h)); al = (245, 245, 245, 240, 232, 215, 180, 120)[f]; D = []
        for i, (a, k, e) in enumerate(A): D.append((oy+rx*fl*.74*g*k*math.sin(a), w/2+rx*.72*g*k*math.cos(a), i, math.cos(a), z*e))
        if f < 2: q_ = random.Random(seed+40); im.alpha_composite(puffs(w, h, [(w/2+rx*(.2, .36)[f]*math.sqrt(q_.random())*math.cos(b), oy-big*.2+rx*fl*(.2, .36)[f]*math.sqrt(q_.random())*math.sin(b), big*q_.uniform(.35, .75), q_.uniform(0, 3)) for b in np.linspace(0, 40, int(rx/2.6))], pal, al, seed))
        for y, x, i, c, z in sorted(D): im.alpha_composite(puffs(w, h, train(x, y+z*.35, z*2.1, 1 if c > 0 else -1, z, seed*5+i, f*.5), pal, al, seed+i, max(0, f-4)*.13))
        for k in range(int(rx/7) if f < 7 else 0):  # drops of hot water and sparks that fly with it
            b = math.tau*(k*.618 % 1); t = (f+.6)/7; e = .3+.75*t; x, y = int(w/2+rx*.86*e*math.cos(b)), int(oy+rx*fl*.8*e*math.sin(b)-rx*.45*4*t*(1-t)*(.5+.5*(k*.37 % 1))); d = ImageDraw.Draw(im)
            if pal is not STEAM: continue
            if k % 2: d.rectangle((x-1, y, x+1, y+2), fill=ink('2a6fd8')); d.line((x, y-1, x, y+1), fill=ink('6ac4ff')); d.point((x, y), fill=ink('e6f8ff'))
            else: d.line((x-1, y, x+1, y), fill=ink(LAVA[3])); d.line((x, y-1, x, y+1), fill=ink(LAVA[3])); d.point((x, y), fill=ink(LAVA[5]))
        crumbs(ImageDraw.Draw(im), random.Random(seed+f), w, h, w/2, oy, rx*.95*g, rx*fl*.9*g, int(rx/6), pal, 3+f); o.append(im)
    return o
# --- mud -------------------------------------------------------------------------------------------------------------------
def puddle(w, h, cx, cy, rx, ry, seed, arms, f, swirls, bubbles, size=1., lively=0., drops=True):
    """wet earth with arms and bays, a thick wet rim, blue light in its whirls, domes that swell"""
    X, Y = grid(w, h); u, v = (X-cx)/rx, (Y-cy)/ry; a = np.arctan2(v, u); r = np.hypot(u, v); q = random.Random(seed); n, m = field(seed), field(seed+1); w_ = math.tau*f/4
    edge = .7+.12*(n(np.cos(a)*2+20, np.sin(a)*2+20)-.5)
    for i in range(arms):
        b = math.tau*(i+q.uniform(-.34, .34))/arms; l = q.choice((.07, .14, .2, .27)); wd = q.uniform(.19, .33)*8/arms; da = np.abs((a-b+.28*(r-.8)*q.choice((-1, 1))+math.pi) % math.tau-math.pi); edge = np.maximum(edge, .73+l*np.exp(-(da/wd)**4)+.05*(n(np.cos(a)*5+50, np.sin(a)*5+50)-.5))
    edge *= size*(1+lively*.05*np.sin(w_+a*3)); body = r < edge; wall = shift(body, 0, 1) | shift(body, 0, 2) | body; line = grow(wall) & ~wall; dd = depth(body, 9); inner = r/edge
    low = m(u*2.4+20, v*3.4+20); i = np.where(low > .56, 3, 2); i = np.where(low < .3, 1, i); i = np.where(dd <= 2, 3, i); i = np.where((dd == 2) & (v < .1) | (dd == 3) & (m(u*5+50, v*5+50) > .52), 4, i); i = np.where((dd == 4) | (dd == 5) & (low < .5), 1, i); i = np.where((dd == 2) & (m(u*7+70, v*7+70) > .68), 5, i)
    flow = ((np.abs((inner*3.1+.5*n(u*1.5+60, v*2+60)) % 1-.5) < .1) & (dd > 5) & (m(u*4+30, v*6+30) > .42)); i = np.where(flow, np.minimum(i+1, 4), i); T = np.full((h, w), -1)
    for k, (sx, sy, sr, way) in enumerate(swirls):
        du, dv = (X-cx-sx*rx)/(sr*rx), (Y-cy-sy*ry)/(sr*ry*.9); rr = np.hypot(du, dv); an = np.arctan2(dv, du); ph = (rr*1.9-way*an/math.tau-f/4) % 1; zone = (rr < 1) & (dd > 3); cut = n(np.cos(an-way*w_/4)*2+10*k+9, np.sin(an-way*w_/4)*2+rr*2+20)
        i = np.where(zone & (ph < .5), 1, i); i = np.where(zone & (ph >= .5), 3, i); i = np.where(zone & (ph > .9), 4, i); t = zone & (ph < .3) & (cut > .47) & (rr > .25); T = np.where(t, 0, T); T = np.where(t & (ph < .24) & (ph > .05), 1, T); T = np.where(t & (ph < .2) & (ph > .07) & (cut > .56), 2, T); T = np.where(t & (ph < .17) & (ph > .09) & (cut > .72), 3, T)
    im = paint(w, h, [(line, OUT, 235), (wall, MUD[0], 255), (shift(body, 0, 1), MUD[1], 255)]+[(body & (i == k), c, 255) for k, c in enumerate(MUD)]+[(body & (T == k), c, 255) for k, c in enumerate(TEAL)]); d = ImageDraw.Draw(im)
    for bx, by, z, s in sorted(bubbles, key=lambda b: b[1]):  # swell, stand, burst, close
        g = (f+s) % 4; x, y = int(cx+bx*rx), int(cy+by*ry); k = z*(.6, .85, 1, .9)[g]; d.ellipse((x-z*1.5, y-z*.55, x+z*1.5, y+z*.95), outline=ink(TEAL[1])); d.arc((x-z*1.5, y-z*.55, x+z*1.5, y+z*.95), -40, 60, fill=ink(TEAL[2])); d.ellipse((x-z*1.2, y-z*.4, x+z*1.2, y+z*.75), fill=ink(MUD[1]))
        if g == 3: d.ellipse((x-z*.8, y-z*.3, x+z*.8, y+z*.45), fill=ink(MUD[0]), outline=ink(MUD[4])); [d.rectangle((int(x+a_*z), int(y-b_*z), int(x+a_*z)+1, int(y-b_*z)+1), fill=ink(MUD[4])) for a_, b_ in ((-.9, 1), (.1, 1.5), (1, .8))]; continue
        d.pieslice((x-k-1, y-k*1.05-1, x+k+1, y+k*1.05), 180, 360, fill=ink(OUT)); d.ellipse((x-k, y-k*.35, x+k, y+k*.55), fill=ink(MUD[2])); d.pieslice((x-k, y-k, x+k, y+k), 180, 360, fill=ink(MUD[3])); d.chord((x-k*.85, y-k*.9, x+k*.45, y+k*.35), 160, 330, fill=ink(MUD[4])); d.arc((x-k+1, y-k+1, x+k-1, y+k), 285, 350, fill=ink(TEAL[2])); d.rectangle((int(x-k*.45), int(y-k*.7), int(x-k*.45)+(2 if k > 6 else 1), int(y-k*.7)+(k > 5)), fill=ink('f4dcc0'))
    if drops:
        for j in range(arms+3):
            b = math.tau*(j*.618 % 1); e = q.uniform(.97, 1.08)*size; z = q.choice((1, 2, 3)); x, y = int(min(w-z*1.7-3, max(z*1.7+3, cx+rx*e*math.cos(b)))), int(min(h-z-4, max(z+3, cy+ry*e*math.sin(b)))); tx, ty = x-math.cos(b)*z*4.2, y-math.sin(b)*z*2.4; nx, ny = math.sin(b)*z*.8, -math.cos(b)*z*.6; d.polygon([(x+nx*1.5, y+ny*1.5+1), (tx, ty+1), (x-nx*1.5, y-ny*1.5+1)], fill=ink(OUT)); d.ellipse((x-z*1.3-1, y-z*.8-1, x+z*1.3+1, y+z*.8+2), fill=ink(OUT)); d.polygon([(x+nx, y+ny), (tx, ty), (x-nx, y-ny)], fill=ink(MUD[2])); d.ellipse((x-z*1.3, y-z*.8, x+z*1.3, y+z*.8), fill=ink(MUD[3])); d.line((x-z, y-z*.5, x+z*.4, y-z*.8), fill=ink(MUD[4]))
    return im
def mud(n, seed):
    R = n/2-5; sw = [(-.36, -.16, .42, 1), (.32, .4, .34, -1)]+[(.42, -.36, .26, 1)]*(n > 100)+[(-.3, .5, .22, -1)]*(n > 150); k = (n/96)**.7; bu = [(.42, -.4, 6*k, 0), (.29, .36, 4.6*k, 2)]+[(-.55, .3, 4*k, 1)]*(n > 100)+[(-.1, -.56, 5*k, 3)]*(n > 150)
    return [puddle(n, n, n/2, n/2, R, R*.68, seed, 8 if n < 120 else 10 if n < 170 else 12, f, sw, bu) for f in range(4)]
def mudhit(w=80, h=72, oy=50, rx=32.5):
    """the ground turns to mud: a crown of brown lumps, then the puddle"""
    q = random.Random(4); L = [(math.tau*(i*.618 % 1), q.uniform(.7, 1.05), q.uniform(.3, 1), q.choice((1, 2, 2, 3))) for i in range(13)]; o = []
    for f in range(8):
        g = (.4, .72, .92, 1, 1, 1, 1, 1)[f]; im = puddle(w, h, w/2, oy, rx, rx*FLAT, 91, 8, f % 4, [(-.3, -.1, .46, 1), (.4, .3, .34, -1)], [(.35, -.3, 4, 0)] if f > 2 else [], g, 0, f > 3); d = ImageDraw.Draw(im)
        if f > 5: a = np.array(im); a[..., 3] = (a[..., 3]*(.75, .4)[f-6]).astype('uint8'); im = Image.fromarray(a); d = ImageDraw.Draw(im)
        if f < 5:
            for a, r, hi, z in sorted(L, key=lambda s: math.sin(s[0])):
                t = (f+.7)/5; e = .35+.65*t; x, y = w/2+rx*r*e*math.cos(a), oy+rx*FLAT*r*e*math.sin(a)-30*hi*4*t*(1-t); l = z*(1.9-1.1*t); d.ellipse((x-z-1, y-l-1, x+z+1, y+l+1), fill=ink(OUT)); d.ellipse((x-z, y-l, x+z, y+l), fill=ink(MUD[3])); d.line((x-z*.4, y-l*.6, x+z*.3, y-l*.6), fill=ink(MUD[5]))
        o.append(im)
    return o
def mudslide(w=112, h=96, oy=54, rx=52):
    """a tongue of mud on its way: the same puddle, with stones on it and a whirl that turns fast"""
    o = []; q = random.Random(3); S = [(q.uniform(-.55, .55), q.uniform(-.5, .5), q.choice((3, 4, 5))) for _ in range(6)]
    for f in range(4):
        im = puddle(w, h, w/2, oy, rx, 36, 95, 9, f, [(-.34, -.1, .44, 1), (.36, .24, .4, -1)], [(.34, -.42, 6, 0)], 1, 1.); d = ImageDraw.Draw(im)
        for i, (a, b, z) in enumerate(sorted(S, key=lambda s: s[1])): slab(d, w/2+rx*a+1.5*math.sin(f*1.57+i), oy+36*b+math.cos(f*1.57+i), z, z*1.1, .2*(i % 3-1), i)
        for i in range(9):
            b = math.tau*i/9; t = (i*.37+f/4) % 1; x, y = int(w/2+rx*(.8+.2*t)*math.cos(b)), int(oy+36*(.8+.2*t)*math.sin(b)-26*t*(1-t)-1); d.rectangle((x-1, y-1, x+2, y+2), fill=ink(OUT)); d.rectangle((x, y, x+1, y+1), fill=ink(MUD[4]))
        o.append(im)
    return o
# --- rock and lava ---------------------------------------------------------------------------------------------------------
def slab(d, x, y, z, tall, lean, seed, hot=0):
    """a shard of bedrock: a long pale face, a dark face beside it, a broken tip, cracks across it, black outline. Low ones are boulders. hot: 0 to 2, glow from below"""
    if tall < z*1.45: return boulder(d, x, y, z, max(2.5, tall), seed, hot)
    q = random.Random(seed*13+5); j = lambda k: q.uniform(-k, k)*z; X = lambda s, t: x+s*z+lean*tall*t; Y = lambda t: y-tall*t
    L, R, F = (X(-.9, 0), Y(0)+j(.1)), (X(.85, 0), Y(.02)), (X(.05, 0), y+z*.36); S1, S2 = (X(-1, .5), Y(.48)+j(.15)), (X(.86, .5), Y(.5)+j(.2)); T1, T2 = (X(-.5, .86), Y(.86)+j(.1)), (X(.26, 1), Y(1)); M = (X(.16, .8), Y(.8)); C = (X(.1, .42), Y(.4)); P = [L, S1, T1, T2, S2, R, F]
    d.polygon(P, fill=ink(ROCK[3])); d.polygon([M, T2, S2, C], fill=ink(ROCK[2])); d.polygon([C, S2, R, F], fill=ink(ROCK[1])); d.polygon([S1, T1, T2, M, C], fill=ink(ROCK[4])); d.polygon([T1, T2, M], fill=ink(ROCK[5]))
    if z > 3.4:
        d.polygon([(X(-.9, .56), Y(.56)), (X(-.48, .85), Y(.84)), (X(-.24, .82), Y(.79)), (X(-.62, .52), Y(.54))], fill=ink(ROCK[5])); d.polygon([(X(-.3, .5), Y(.5)), (X(-.06, .74), Y(.72)), (X(.1, .42), Y(.4)), (X(-.1, .3), Y(.28))], fill=ink(ROCK[3])); d.polygon([(X(-.86, .04), Y(.06)), (X(-.94, .4), Y(.4)), (X(-.5, .34), Y(.3)), (X(-.4, 0), Y(-.06))], fill=ink(ROCK[2] if z < 6 else ROCK[3])); d.line((C, M), fill=ink(ROCK[5])); d.line((C, F), fill=ink(ROCK[2]))
    if z > 5:
        for t in (.28, .58): e = t+q.uniform(-.06, .06); d.line((X(-.9, e), Y(e), X(-.35, e), Y(e-.05), X(-.1, e), Y(e+.03)), fill=ink(ROCK[2])); d.line((X(.2, e), Y(e+.02), X(.6, e), Y(e-.05)), fill=ink(ROCK[1] if t > .4 else ROCK[0]))
        d.line((X(-.5, .1), Y(.1), X(-.3, .24), Y(.24)), fill=ink(ROCK[1]))
    if hot: d.polygon([L, (X(-.9, .12), Y(.14)), (X(-.3, .1), Y(.06)), (X(.2, .1), Y(.12)), (X(.8, .1), Y(.1)), R, F], fill=ink('7c2c1c' if hot > 1 else '5c2420')); d.line((L, F, R), fill=ink(LAVA[3 if hot > 1 else 2]))
    d.line(P+[L], fill=ink(OUT))
def boulder(d, x, y, z, tall, seed, hot=0):
    """a broken stone: a pale face on top, sides that get darker to the lower right, black outline"""
    q = random.Random(seed*7+3); n = 6 if z < 5 else 8; r = tall*.56; cy = y-tall*.45; A = [math.tau*(i+q.uniform(-.28, .28))/n+.3 for i in range(n)]; P = [(x+z*q.uniform(.86, 1.08)*math.cos(a), cy+r*q.uniform(.86, 1.08)*math.sin(a)) for a in A]; c = (x-z*.14, cy-r*.24); I = [(c[0]+(a-x)*.5, c[1]+(b-cy)*.46) for a, b in P]
    d.polygon(P, fill=ink(ROCK[2]))
    for i in range(n):
        m = (A[i]+A[(i+1) % n]+(math.tau if i == n-1 else 0))/2; l = -.5*math.cos(m)-.86*math.sin(m); d.polygon([P[i], P[(i+1) % n], I[(i+1) % n], I[i]], fill=ink(ROCK[5 if l > .8 else 4 if l > .35 else 3 if l > -.2 else 2 if l > -.72 else 1]))
    if z > 2.5: d.polygon(I, fill=ink(ROCK[4] if z > 3.5 else ROCK[5]))
    if z > 5: d.line(I[n//2:]+[I[0]], fill=ink(ROCK[5])); d.line((I[0], (c[0], c[1]+r*.1), P[1]), fill=ink(ROCK[2])); d.line((c[0]-z*.2, c[1]-r*.1, c[0], c[1]+r*.1), fill=ink(ROCK[3]))
    if hot: low = [p for p in sorted(P) if p[1] > cy+r*.1]; d.line([(a, b-1) for a, b in low], fill=ink(LAVA[3 if hot > 1 else 2]), width=1 if z < 6 else 2)
    d.line(P+[P[0]], fill=ink(OUT))
def shine(im, cx, oy, rx, pal, k):
    """the light of an effect on the wet slabs right below it: an upright patch of short flat strokes"""
    w, h = im.size
    if k <= 0: return im
    X, Y = grid(w, h); y0 = oy+rx*.4; hh = max(3, min(rx*.32, (h-1-y0)/1.1)); n = field(int(rx)+7); row = Y.astype(int); m = np.clip(1.1-np.abs(X-cx)/(rx*.34), 0, 1)*np.clip(1.15-np.abs(Y-y0)/hh, 0, 1)*k; r = n(X/4+row*2.9+20, row*1.7+20); a = np.zeros((h, w, 4)); seam = ((X.astype(int)-int(cx)) % 12 == 5) | (row % 9 == 4)
    for lim, c, al in ((.28, pal[0], 120), (.5, pal[1], 150), (.74, pal[2], 170)): a[(m+.7*(r-.5)*(m > .05) > lim) & (m > .05)] = (*rgb(c), al)
    a[seam, 3] *= .45; o = Image.fromarray(a.astype('uint8'), 'RGBA'); o.alpha_composite(im); return o
FIRELIGHT = ('5e2018', 'a8380e', 'ee7a18'); BOLTLIGHT = (VOLT[0], VOLT[1], VOLT[3])
def spires(w, h, oy, rx, seed):
    """the earth spell: shards burst up in a loose ring around an open middle, break, and lie there as rubble"""
    global ROCK
    keep, ROCK = ROCK, ('120a10', '2a1a24', '4a333c', '745658', 'aa8a7c', 'dcc0a8'); q = random.Random(seed); k = rx/52; m = 9 if rx > 45 else 7 if rx > 25 else 5; A = []; o = []; oy += rx*.06
    for i in range(m):
        a = math.tau*(i+q.uniform(-.2, .2))/m+seed; x, y = w/2+rx*.74*math.cos(a), oy+rx*FLAT*.8*math.sin(a)
        e = (1.2, .5, .85, .42, 1.05, .6, .36, .8, .48)[i % 9]*(1 if math.sin(a) < .25 else .62)
        for j in range(3 if e > .7 else 2): z = (11, 6.5, 5)[j]*k**.75*(.62+.38*min(1.2, e))*q.uniform(.9, 1.1); A.append((y+(0, 3, 5)[j]*k, x+(0, 9, -8)[j]*k*(.7+.4*e), z, z*((1.5+1.9*e), 1.3+.6*e, 1.1)[j], .42*math.cos(a)+.06, i*3+j, q.uniform(0, .5)))
    for f in range(8):
        im = Image.new('RGBA', (w, h)); X, Y = grid(w, h); im.alpha_composite(paint(w, h, [(disc(w, h, w/2, oy, rx*1.05, rx*.66) > .3, '140c14', (50, 90, 110, 110, 100, 80, 60, 30)[f])])); d = ImageDraw.Draw(im)
        if f < 6:
            for i in range(int(6+rx/5)): a = math.tau*(i*.618 % 1); t = (f+.5)/6; z = (1.4, 2, 2.8)[i % 3]*max(.7, k); slab(d, w/2+rx*(.5+.48*t)*math.cos(a), oy+rx*FLAT*(.5+.45*t)*math.sin(a)-rx*.7*(.4+.6*(i*.37 % 1))*4*t*(1-t), z, z*1.1, 0, i+90)
        for y, x, z, t, l, s, late in sorted(A):
            up = float(np.interp(f-late, (-1, 0, 1, 2, 4), (0, .35, 1.08, 1, .96))) if f < 5 else 0
            if up: slab(d, x, y, z*(.6+.4*min(1, up)), max(3, t*up), l, s); slab(d, x+z*.9, y+z*.35, z*.42, z*.45, 0, s+50)
            else:
                for i in range(3 if z > 5*k else 1):
                    if f == 7 and (i+s) % 2: continue
                    e = z*(.74, .54, .46)[i]*(1, .9, .75)[f-5]; slab(d, x+(0, -.9, 1)[i]*z*(1+.12*(f-5)), y+(0, .3, .45)[i]*z, e, e*1.05, 0, s+70+i)
        o.append(im)
    ROCK = keep; return o
def flame(d, x, y, z, hh, pal, lean=0.):
    """one tongue in several tones, bent at its tip"""
    for i, c in enumerate(pal): k = 1-i/len(pal)*.85; d.polygon([(x-z*k, y), (x-z*.7*k+lean*hh*.3*k, y-hh*.45*k), (x+lean*hh*k, y-hh*k), (x+z*.5*k+lean*hh*.35*k, y-hh*.4*k), (x+z*k, y), (x, y+z*.4*k)], fill=ink(c))
def rings(im, cx, oy, rx, R, f, k=1., torn=.36):
    """flat rings of light on the floor, torn open, thick on one side and thin on the other"""
    w, h = im.size; X, Y = grid(w, h); u, v = X-cx, (Y-oy)/.42; p = np.hypot(u, v); a = np.arctan2(v, u); n = field(int(rx)*3+1); parts = []
    for i, r in enumerate(R):
        b = a+i*1.9+f*.7; z = (1.3+1.5*(.5+.5*np.cos(b)))*k; e = np.abs(p-rx*r-2.5*(n(np.cos(a)*3+20, np.sin(a)*3+20*i+20)-.5)); gap = n(np.cos(b)*2.2+40+9*i, np.sin(b)*2.2+40) > torn; parts += [(gap & (e < z), VOLT[2], 255), (gap & (e < z*.62), VOLT[3], 255), (gap & (e < z*.34) & (np.cos(b) > -.1), VOLT[4 if i else 5], 255)]
    im.alpha_composite(paint(w, h, parts))
def rubble(d, w, oy, rx, seed, front, f, hot=0, n=None):
    """the torn rim around a blow: flat plates that point outward, boulders between them"""
    q = random.Random(seed+77); n = n or int(9+rx/6); k = (rx/55)**.8; g = (.5, .85, 1, 1, 1, 1, 1, 1)[f]
    for i, a in sorted(((i, math.tau*(i+q.uniform(-.3, .3))/n) for i in range(n)), key=lambda s: math.sin(s[1])):
        e = q.uniform(.56, .74); z = q.choice((3, 4, 5.5, 7))*k; l = q.uniform(.9, 1.1)
        if (math.sin(a) > -.05) != front: continue
        c, s = math.cos(a), math.sin(a)*FLAT; x, y = w/2+rx*e*g*c, oy+rx*e*g*s
        if i % 2:
            e_ = rx*.15*l; u, v = (c*e_, s*e_); m, o_ = (-math.sin(a)*z*.95, math.cos(a)*FLAT*z*.95); P = [(x-u*.6+m, y-v*.6+o_), (x+u*.5+m*1.1, y+v*.5+o_*1.1), (x+u*1.2+m*.2, y+v*1.2+o_*.2), (x+u*.6-m, y+v*.6-o_), (x-u*.7-m*.8, y-v*.7-o_*.8)]
            d.polygon([(a_, b_+2) for a_, b_ in P], fill=ink(OUT)); M_ = [((a_*3+x)/4, (b_*3+y)/4-.6) for a_, b_ in P]; d.polygon(P, fill=ink(ROCK[2]), outline=ink(ROCK[1])); d.polygon(M_, fill=ink(ROCK[4])); d.line((M_[1], (x, y), M_[3]), fill=ink(ROCK[2])); d.line((M_[0], M_[4]), fill=ink(ROCK[5]))
        else: boulder(d, x, y+z*.4, z, z*1.25, seed+i, hot if f < 5 else 0)
def volcano(w=128, h=144, oy=101, rx=50):
    """a mountain of broken slabs grows out of the floor, fire shoots out of its mouth like a blast, glowing stones fly, then it sinks"""
    o = []; q0 = random.Random(8); S = []
    for row, (t, m, wd, z, tl) in enumerate(((.5, 3, .36, 7.5, 24), (.16, 5, .68, 10, 27), (-.1, 6, .98, 9, 16))):
        for i in range(m): a = (i+.5+q0.uniform(-.2, .2))/m*2-1; S.append((t, a*wd, z*q0.uniform(.85, 1.15), tl*q0.uniform(.85, 1.2), -a*.55, row*20+i))
    L = [(jag(q0, 0, 0, e, 1, .16, .05), k) for e, k in ((-.5, .9), (.08, 1), (.52, .8))]; P = [((i-5)/5.2+q0.uniform(-.06, .06), q0.uniform(.5, 1), q0.choice((2.5, 3.5, 5.5)), i) for i in range(11)]
    for f in range(8):
        up = (.3, .8, 1.04, 1, 1, .92, .7, .42)[f]; top = 44*up; im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); q = random.Random(f//2+3); r = (16, 42, 52, 46, 38, 27, 14, 0)[f]; B = rx*.62; cx = w/2; rubble(d, w, oy, rx*.9, 31, False, f, 1)
        d.polygon([(cx-B, oy+4), (cx-10, oy-top), (cx+10, oy-top), (cx+B, oy+4), (cx, oy+13)], fill=ink(ROCK[1]))
        if r: fan(d, q, cx, oy-top+1, r, 26, [(LAVA[2], 1, 1.2), (LAVA[3], .86, 1.05), (LAVA[4], .64, .9), (LAVA[5], .42, .85)][:4 if f < 5 else 3], .12, 1)
        for t, a, z, tl, l, s in S: bulge = math.sqrt(max(0, 1-(a/1.05)**2)); slab(d, cx+a*B, oy-top*max(0, t)+(7*bulge if t < .5 else 2), z*(.7+.3*up), max(4, tl*up), l, s, 1 if s % 3 == 0 and f < 6 else 0)
        M = [(cx-11, oy-top+1), (cx-8, oy-top-2), (cx-5, oy-top-1), (cx-1, oy-top-3), (cx+4, oy-top-1), (cx+7, oy-top-3), (cx+11, oy-top+1), (cx+6, oy-top+5), (cx+2, oy-top+3), (cx-2, oy-top+6), (cx-6, oy-top+3)]; d.polygon(M, fill=ink(LAVA[4] if f < 5 else LAVA[2] if f < 7 else ROCK[0]))
        for b, e in ((-10, 5), (-5, 4), (1, 5), (6, 4), (10, 5)): boulder(d, cx+b, oy-top+5+2*(abs(b) < 6), 3.6, e, int(b)+40, 2 if f < 5 else 0)
        for p, k in L: pts = [(cx+x*B*(.3+.7*y)+x*3, oy-top+4+y*(top+5)) for x, y in p]; cut(d, [(pts[:max(2, int(len(pts)*min(1, .5+f*.25)))], .7)], (3.4, 4, 4, 3.6, 3, 2.2, 1.2, .6)[f]*k, 1, (1, 1, 1, .9, .8, .5, .3, .1)[f])
        rubble(d, w, oy+5, rx*.9, 33, True, f, 2 if f < 5 else 1)
        if f < 7: im = shine(cells(im, disc(w, h, cx, oy+5, rx, rx*.56)*(.8, 1.1, 1, .9, .8, .6, .3)[f], ('4a1a20', '8a2c16', 'd8500e'), 5), cx, oy+8, rx, FIRELIGHT, (.7, 1, 1, 1, .9, .6, .3)[f]); d = ImageDraw.Draw(im)
        if 0 < f < 7:
            for b, hi, z, i in P: t = (f-.4)/6.4; x, y = cx+b*rx*1.1*t**.6, oy-44*(1-t)-62*hi*4*t*(1-t)*.72; d.line((x, y-z, x-b*6, y-z-5*(1-2*t)), fill=ink(LAVA[3] if f < 5 else LAVA[1]), width=2); boulder(d, x, max(z*1.5, y), z, z*1.3, i, 2 if f < 5 else 1)
        o.append(im)
    return o
def dots(im, n, R, seed, f, count):
    """hot drops and sparks that rise out of steam; they follow the loop"""
    d = ImageDraw.Draw(im)
    for i in range(count):
        q = random.Random(seed*31+i); a = math.tau*(i*.618 % 1); r = R*q.uniform(.3, .92); t = (q.random()+f/4) % 1; x, y = int(n/2+r*math.cos(a)), int(n/2+r*.8*math.sin(a)-10*t)
        if not (4 < x < n-5 and 6 < y < n-6): continue
        if i % 2: d.polygon([(x, y-4), (x+2, y), (x+1, y+2), (x-1, y+2), (x-2, y)], fill=ink('1a3f9c')); d.rectangle((x-1, y-1, x+1, y+1), fill=ink('3a9cf0')); d.point((x-1, y-1), fill=ink('e6f8ff')); d.point((x, y-3), fill=ink('3a9cf0'))
        else: d.line((x-1, y, x+1, y), fill=ink(LAVA[3])); d.line((x, y-1, x, y+1), fill=ink(LAVA[3])); d.point((x, y), fill=ink(LAVA[5])); d.point((x+1, y+1), fill=ink(LAVA[2])); d.point((x-1, y+1), fill=ink(LAVA[2]))
def streams(n, seed, sizes, big):
    """one body of steam: a dominant stream with three hooked crests, smaller ones that turn back under it and touch it, each thinner than the one above. sizes: from the top down, 1 = the dominant one"""
    R = n/2-3; way = -1 if seed % 2 else 1; S = []; hs = [big*k*(2.05 if k == 1 else 1.55) for k in sizes]; sq = (2*R-big*.62)/sum(hs); y = n/2-R+big*.3
    for i, (k, h_) in enumerate(zip(sizes, hs)):
        z = big*k; y += h_*sq; wide = math.sqrt(max(.2, 1-((y-h_*sq*.5-n/2)/R)**2)); l = 2*R*max(.72, wide)-z*1.9; hd = ((.36, .55), (.66, .8), (.97, 1.)) if k > .8 else ((.5, .68), (.95, 1.))
        if k < .4: continue  # an open middle
        S.append((n/2-way*z*.15, y, l, way, z, seed*7+i, hd, 1. if k == 1 else .62)); way = -way
    return [(s, (lambda wob, b=(x, y, l, w, z, s, hd, up): train(*b[:6], wob, b[6], b[7]))) for x, y, l, w, z, s, hd, up in S]
def jag(q, x0, y0, x1, y1, step, amp):
    l = math.hypot(x1-x0, y1-y0) or 1; n = max(2, int(l/step)); p = [(x0, y0)]; nx, ny = -(y1-y0)/l, (x1-x0)/l; s = q.choice((-1, 1))
    for i in range(1, n): k = (i+q.uniform(-.3, .3))/n; e = s*amp*q.uniform(.3, 1); s = -s if q.random() < .8 else s; p.append((x0+(x1-x0)*k+nx*e, y0+(y1-y0)*k+ny*e))
    return p+[(x1, y1)]
def rift(q, cx, cy, rx, ry, arms=3):
    """one long crack from side to side that forks toward both ends. gives (points, width)"""
    y0 = q.uniform(-.14, .14); k = [(-.98, y0-.1), (-.62, y0-.2), (-.3, y0+.2), (.02, y0+.3), (.32, y0-.04), (.62, y0+.06), (.98, y0-.16)]; main = []
    for (a, b), (c, e) in zip(k, k[1:]): main += jag(q, cx+a*rx, cy+b*ry, cx+c*rx, cy+e*ry, rx*.1, rx*.035)[:-1]
    main.append((cx+.98*rx, cy+(y0-.16)*ry)); o = [(main, 1.)]; n = len(main)
    for j in range(arms*2):
        s = (j+.5)/(arms*2); i = min(n-2, max(1, int(n*s))); x, y = main[i]; up = -1 if j % 2 else 1; side = (s-.5)*2; ex, ey = x+rx*(.46*side+q.uniform(-.1, .1)), y+up*ry*q.uniform(.34, .56); e = math.hypot((ex-cx)/rx, (ey-cy)/ry)
        if e > .97: ex, ey = cx+(ex-cx)*.97/e, cy+(ey-cy)*.97/e
        p = jag(q, x, y, ex, ey, rx*.1, rx*.04); o.append((p, .5)); m = p[len(p)//2]; b = math.atan2(ey-y, ex-x)+q.choice((-.9, .9)); o.append((jag(q, *m, m[0]+rx*.26*math.cos(b), m[1]+ry*.26*math.sin(b), rx*.08, rx*.03), .3))
    return o
def cut(d, lines, z, reach, heat):
    """layers from the dark edge to the white heart; broad in the middle, its arms end in threads. reach: how far it is open, 0 to 1; heat: 0 to 1"""
    for c, e, lim in ((LAVA[0], 4, 0), (LAVA[1], 2.4, 0), (LAVA[2], 1, .15), (LAVA[3], -.3, .3), (LAVA[4], -1.5, .5), (LAVA[5], -3.1, .72)):
        if heat < lim: continue
        for p, k in lines:
            n = len(p)-1; lo = (1-reach)/2 if k == 1 else 0
            for i, (a, b) in enumerate(zip(p, p[1:])):
                s = (i+.5)/n
                if k == 1 and not lo <= s <= 1-lo or k < 1 and (s > reach*1.1-.1 or reach < .5): continue
                t = .3+1.35*math.sin(math.pi*min(1, max(0, (s-lo)/max(.01, 1-2*lo))))**1.5 if k == 1 else .62*(1-s)**1.2+.1; wd = z*t*(1 if k > .4 else .6)+e*(.3+.7*min(1, t))
                if wd < .8 and not (c == LAVA[2] and wd > -.6): continue
                wd = max(1, round(wd)); d.line((*a, *b), fill=ink(c), width=wd)
                if wd > 2: d.ellipse((b[0]-wd/2+.5, b[1]-wd/2+.5, b[0]+wd/2-.5, b[1]+wd/2-.5), fill=ink(c))
def cells(im, mask, pal, seed, size=5):
    """light on wet slabs: short flat strokes, brighter in the middle. mask: 0 to 1"""
    h, w = mask.shape; X, Y = grid(w, h); n = field(seed); row = (Y//2).astype(int); k = n((X/size+row*3.7)+20, row*1.3+20); a = np.zeros((h, w, 4))
    for lim, c, al in ((.35, pal[0], 70), (.62, pal[1], 90), (.95, pal[2], 110)): a[mask+.55*(k-.5)*(mask > .05) > lim] = (*rgb(c), al)
    o = Image.fromarray(a.astype('uint8'), 'RGBA'); o.alpha_composite(im); return o
def disc(w, h, cx, cy, rx, ry): X, Y = grid(w, h); return np.clip(1.15-np.hypot((X-cx)/rx, (Y-cy)/ry), 0, 1)
def licks(d, q, p, z, f, reach=1):
    """flames along the upper edge of the crack, close together and uneven, highest in the middle"""
    n = len(p)-1; T = []
    for i in range(n):
        for s in (0, .5):
            k = (i+s)/n
            if abs(k-.5) > reach/2: continue
            T.append((p[i][0]*(1-s)+p[i+1][0]*s, p[i][1]*(1-s)+p[i+1][1]*s, z*q.uniform(.5, 1.7)*(.25+.9*math.sin(math.pi*k)**1.4), q.uniform(-.1, .45)))
    for c, k in ((LAVA[2], 1), (LAVA[3], .74), (LAVA[4], .42)):
        for x, y, e, b in T: w_ = max(1, z*.3*k); d.polygon([(x-w_, y), (x+b*e*k, y-e*k), (x+w_, y)], fill=ink(c))
    for (x, y, e, b), (x2, y2, e2, b2) in zip(T, T[1:]): t = max(0, (e+e2)/2/z-.3); d.line((x, y+1, x2, y2+1), fill=ink(LAVA[5] if t > .2 else LAVA[4]), width=max(1, round(z*.34*t)))
def lavazone(n, seed):
    """the floor is torn open: one broad crack with arms that end in threads, a row of shards behind it, flames at its edge, boulders in front"""
    R = n/2-3-n*.055; q = random.Random(seed); k = (n/96)**.75; cy = n/2+6*k; L = rift(q, n/2, cy, R, R*.74, 3 if n < 120 else 4 if n < 170 else 5); main = L[0][0]; o = []; S = []; B = []
    for j, (s, z, t) in enumerate(((.26, 3.4, 9), (.35, 6, 18), (.44, 4.6, 15), (.52, 9, 35), (.585, 5.6, 21), (.66, 4.2, 12), (.75, 3.2, 9))): x, y = main[int(s*(len(main)-1))]; S.append((x, y-2*k, z*k, t*k, .42, j))
    for j, s in enumerate((.2, .33, .47, .57, .69, .82)): x, y = main[int(s*(len(main)-1))]; z = (3.2, 6.4, 3.4, 7.4, 5.4, 2.8)[j]*k; B.append((x+q.uniform(-2, 2), y+(4.5+z*.5)*1., z, z*1.15, 0, 20+j))
    for j in range(5+n//24): a = math.tau*(j*.618 % 1); r = q.uniform(.45, .88); B.append((n/2+R*r*math.cos(a), cy+R*.72*r*math.sin(a), q.choice((1.8, 2.6, 3.4))*k*.9, 2.8*k, 0, 40+j))
    for f in range(4):
        im = Image.new('RGBA', (n, n)); d = ImageDraw.Draw(im); g = Image.new('L', (n, n)); dg = ImageDraw.Draw(g); [dg.line(p, fill=255, width=int(3+9*k*w_)) for p, w_ in L]; g = np.asarray(g.filter(ImageFilter.GaussianBlur(4*k))).astype(float)/255; heat = (1, .9, .8, .9)[f]
        base = paint(n, n, [(g > .16, '2a1020', 90), (g > .32, '44161e', 130), (g > .5*(1.04-.08*(f % 2)), '641e1a', 160)]); base = shine(base, *main[len(main)//2], R*.8, FIRELIGHT, (1, .9, .8, .9)[f])
        for b in sorted(S, key=lambda b: b[1]): slab(d, *b, 1+(f in (0, 3)))
        cut(d, L, 3.6*k, 1, heat); licks(d, random.Random(seed+f), main, 7*k, f)
        for b in sorted(B, key=lambda b: b[1]): slab(d, *b, 1 if b[5] < 40 and f % 2 == 0 else 0)
        base.alpha_composite(im); o.append(base)
    return o
def magma(w=80, h=72, oy=48, rx=37):
    """it tears open from the middle, shards are pushed up behind it, stones fly, then the heart goes dark"""
    q = random.Random(12); L = rift(q, w/2, oy, rx, rx*FLAT, 3); main = L[0][0]; o = []; S = [(.24, 3, 9, .35), (.36, 4.4, 15, .4), (.52, 6, 31, .42), (.64, 3.6, 13, .4), (.76, 2.8, 8, .4)]; P = [(q.uniform(-1, 1), q.uniform(.5, 1), q.choice((2, 3, 3, 4)), i) for i in range(9)]
    for f in range(8):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); up = (.15, .75, 1.06, 1, 1, .85, .5, .2)[f]
        for i, (s, z, t, l) in enumerate(S): x, y = main[int(s*(len(main)-1))]; slab(d, x, y-2, z*(.7+.3*min(1, up)), max(3, t*up), l, i+2, (2, 2, 2, 1, 1, 0, 0, 0)[f])
        cut(d, L, (3, 5, 4.6, 4, 3.4, 2.6, 1.6, .8)[f], (.35, .8, 1, 1, 1, 1, 1, 1)[f], (1, 1, 1, .9, .74, .5, .3, .1)[f])
        if f < 5: licks(d, random.Random(f), main, (9, 12, 10, 7, 4)[f], f, (.3, .8, 1, 1, 1)[f])
        for i, s in enumerate((.3, .46, .62, .78)): x, y = main[int(s*(len(main)-1))]; z = (3, 4, 4.6, 3)[i]*min(1, .5+up*.5); slab(d, x+1, y+5+z*.4, z, z*1.1, 0, i+20, 1 if f < 4 else 0)
        im = cells(im, disc(w, h, w/2, oy+3, rx, rx*.5)*(.6, 1, 1, .8, .6, .4, .2, 0)[f], ('4a1a20', '8a2c16', 'd8500e'), 7); im = shine(im, w/2, oy+2, rx, FIRELIGHT, (.7, 1, 1, .9, .7, .4, .2, 0)[f]); d = ImageDraw.Draw(im)
        if f < 6:
            for b, hi, z, i in P: t = (f+.6)/6; slab(d, w/2+b*rx*(.3+.75*t), oy-6-44*hi*4*t*(1-t)*.8+6*t, z, z*1.2, .2, i+30, 1 if f < 3 else 0)
        o.append(im)
    return o
def fault(w, h, oy, rx, seed):
    """wide slabs that lightning drives up through the floor, and one bolt along their feet"""
    o = []; S = ((-.66, .36, .7, -.05), (.62, .36, .86, .3), (.0, .5, 1.5, .24)) if rx > 24 else ((-.5, .46, .85, .0), (.28, .56, 1.5, .24))
    for f in range(8):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); up = (.25, .9, 1.06, 1, .94, .66, .36, .16)[f]; X, Y = grid(w, h); base = paint(w, h, [(disc(w, h, w/2, oy, rx*1.05, rx*.42) > .2, '140c20', (80, 130, 150, 150, 140, 120, 80, 40)[f])])
        for i, (a, z, t, l) in enumerate(S): slab(d, w/2+a*rx, oy-(1 if i < 2 else 0), z*rx*.8, max(2, t*rx*up), l, seed+i)
        for i in range(4): slab(d, w/2+(-.9, -.3, .35, .92)[i]*rx, oy+rx*(.2, .3, .28, .18)[i], rx*.11, rx*.12, .1, seed+9+i)
        if f < 6: q = random.Random(seed+f//2); z = (1.8, 1.8, 1.5, 1.2, .9, .6)[f]; im = volts(im, [(jag(q, w/2-rx*1.02, oy+3, w/2+rx*1.02, oy+3, 8, 3.4), z)]+[(jag(q, w/2+rx*b, oy+3, w/2+rx*(b+.3*e), oy+3+5*e, 5, 2), z*.5) for b, e in ((-.6, -1), (-.2, 1), (.3, 1), (.55, -1))]+[(jag(q, w/2+rx*a, oy+2, w/2+rx*(a+l*.5), oy-t*rx*up*.6, 6, 2.4), z*.55) for a, _, t, l in S if f in (1, 2, 3)], 1 if f < 4 else .5)
        base.alpha_composite(im); o.append(base)
    return o
# --- lightning -------------------------------------------------------------------------------------------------------------
def volts(im, lines, glow=1.):
    """bolts with a thin white core up to their ends, a violet edge and a glow around them in three steps"""
    w, h = im.size; g = Image.new('L', (w, h)); d = ImageDraw.Draw(g); [d.line(p, fill=255, width=max(1, round(z*1.6))) for p, z in lines]; b = np.asarray(g.filter(ImageFilter.GaussianBlur(3.2))).astype(float)/255*glow; a = np.zeros((h, w, 4))
    for lim, c, al in ((.05, VOLT[1], 60), (.13, VOLT[1], 110), (.26, VOLT[2], 150)): a[b > lim] = (*rgb(c), al)
    o = im.copy(); o.alpha_composite(Image.fromarray(a.astype('uint8'), 'RGBA')); d = ImageDraw.Draw(o)
    for c, e in ((VOLT[2], 1.7), (VOLT[3], .5), (VOLT[5], -.7)):
        for p, z in lines:
            n = len(p)-1
            for i, (a_, b_) in enumerate(zip(p, p[1:])):
                s = (i+.5)/n; wd = z*(1.1-.8*s)+e*min(1, .3+z*.35)
                if wd < .5 and c == VOLT[2] or c == VOLT[5] and (wd < .05 or z < .5): continue
                d.line((*a_, *b_), fill=ink(VOLT[4] if c == VOLT[5] and wd < .5 else c), width=max(1, round(wd)))
    return o
def fork(q, x0, y0, x1, y1, z, step, amp, twigs=2, flat=1.):
    """a bolt with twigs that leave it forward; every end is a thread"""
    p = jag(q, x0, y0, x1, y1, step, amp); o = [(p, z)]; n = len(p); l = math.hypot(x1-x0, y1-y0)
    for _ in range(twigs):
        i = q.randrange(max(1, n//4), max(2, n-1)); a = math.atan2(y1-y0, x1-x0)+q.choice((-1, 1))*q.uniform(.4, .9); k = l*q.uniform(.2, .4); o.append((jag(q, *p[i], p[i][0]+k*math.cos(a), p[i][1]+k*math.sin(a)*flat, step*.7, amp*.7), z*.55))
    return o
def spikes(d, q, x, y, r, n, pals, up=1., flat=.5):
    """a burst of long thin points, longer upward: layers from the edge to the heart"""
    A = [(math.tau*(i+q.uniform(-.35, .35))/n, q.choice((.5, .7, .8, 1))*q.uniform(.9, 1.05)) for i in range(n)]
    for c, k, wd in pals:
        for a, l in A:
            s, co = math.sin(a), math.cos(a); ll = r*l*k*(up if s < 0 else 1)*(1 if s < 0 else flat*1.2); tip = (x+ll*co, y+ll*s*(1 if s < 0 else .8)); b = wd*r*.16; d.polygon([(x-b*s, y+b*co*.8), tip, (x+b*s, y-b*co*.8)], fill=ink(c))
        z = r*.22*k; d.ellipse((x-z*1.5, y-z, x+z*1.5, y+z*.9), fill=ink(c))
def needles(d, q, x, y, r, n):
    """rays of very uneven length out of one low white heart: broad and white at the root, violet threads at the tip"""
    A = [(-math.pi*(.04+.92*(i+q.uniform(-.25, .25))/8), (.7, .95, .5, 1.1, 1.45, .6, 1.05, .45, .8)[i]) for i in range(9)]+[(math.pi*(.12+.76*i/3)+q.uniform(-.15, .15), (.6, .4, .5, .7)[i]) for i in range(4)]
    for c, k, wd in ((VOLT[2], 1.1, .105), (VOLT[3], .92, .08), (VOLT[4], .72, .058), (VOLT[5], .52, .042)):
        for a, l in A: co, si = math.cos(a), math.sin(a)*(1 if a < 0 else .6); z = max(.7, r*wd); d.polygon([(x-z*si, y+z*co), (x+r*l*k*co, y+r*l*k*si), (x+z*si, y-z*co)], fill=ink(c))
        z = r*.24*k; d.polygon([(x-z*1.9, y+z*.1), (x-z*.7, y-z*.55), (x, y-z*.8), (x+z*.7, y-z*.55), (x+z*1.9, y+z*.1), (x+z*.6, y+z*.5), (x-z*.6, y+z*.5)], fill=ink(c))
def strike(w, h, oy, rx, seed, arms, sky=True, under=None):
    """thin bolts that meet in one point: it comes down, others leap up from it, torn rings of light on the floor and the reflection below"""
    o = []; top = min(oy-3, rx*1.5)
    for f in range(8):
        q = random.Random(seed*17+f); z = (1.5, 2., 1.7, 1.3, 1, .8, .6, 0)[f]*(rx/50)**.4; ry = rx*FLAT; im = under[f].copy() if under else Image.new('RGBA', (w, h)); k = (.8, 1.1, 1, .85, .7, .5, .3, .15)[f]; im = cells(im, disc(w, h, w/2, oy+2, rx*(.6, 1, 1, .95, .9, .8, .7, .5)[f], ry*(.6, 1, 1, .95, .9, .8, .7, .5)[f])*k*.85, (VOLT[0], VOLT[1], VOLT[2]), seed+1); im = shine(im, w/2, oy, rx*(.6 if under else 1), BOLTLIGHT, k*(.6 if under else 1)); L = []
        if f < 6 and not under: rings(im, w/2, oy, rx, ((.25,), (.3, .62), (.38, .74), (.46, .84), (.6, .92), ())[f], f, max(.55, rx/50)*(1, 1, 1, .85, .7, .5)[f], (.36, .38, .42, .48, .56, 1)[f])
        if f < 3 and sky: x = w/2+q.uniform(-.3, .3)*rx; m = (w/2+q.uniform(-.25, .25)*rx, oy-top*.5); L += fork(q, w/2, oy, *m, z*1.15, rx*.13, rx*.07, 0)+[(jag(q, *m, x, oy-top, rx*.13, rx*.08), z*.75)]
        if f in (1, 2, 3) and sky:
            for s in ((-1, 1) if f < 3 else (q.choice((-1, 1)),)): L += fork(q, w/2, oy, w/2+s*rx*q.uniform(.5, .85), oy-top*q.uniform(.5, .85), z*.8, rx*.13, rx*.08, 2)
        if f < 7:
            m = arms-(f > 4)-(f > 5)
            for i in range(m):
                a = math.tau*(i+q.uniform(-.22, .22))/m+f*.7; r = (.4, .9, 1, .98, .96, .92, .9)[f]*(q.uniform(.8, 1) if not under else (1, .62, .9, .5, .78)[i % 5]); s = (0, 0, .05, .24, .42, .56, .68)[f]; L += fork(q, w/2+rx*s*math.cos(a), oy+ry*s*math.sin(a), w/2+rx*r*math.cos(a), oy+ry*r*math.sin(a), z*(.8 if not under or i % 2 else 1.15), rx*.1, rx*.055, 1 if f < 5 else 0, FLAT)
        if L: im = volts(im, L, (1, 1, 1, .9, .8, .6, .5)[f])
        d = ImageDraw.Draw(im); r = min(40, rx*(.42, .62, .5, .3)[f]) if f < 4 else 0
        if f < 4: needles(d, q, w/2, oy, r, 20 if rx < 80 else 30)
        o.append(im)
    return o
def stormzone(n, seed, fog=False):
    """a floor full of lightning: violet light on the slabs, bolts that fork from one glowing place to the next, dark curls at the rim"""
    o = []; R = n/2-5
    for f in range(4):
        q = random.Random(seed*5+f); im = cells(Image.new('RGBA', (n, n)), disc(n, n, n/2, n/2, R*1.02, R*.9)*(1, .85, 1.1, .9)[f], (VOLT[0], '45158a', '6a1fc0'), seed, 6)
        seats = []
        for s, t in streams(n, seed, *(((.7, 1, .5), n*.2) if n < 120 else ((.8, 1, .34, .7), n*.155) if n < 170 else ((.7, 1, .3, .28, .85, .55), n*.125))): D = t(math.tau*f/4); seats += [(c[0], c[1]+c[2]*.5) for c in D if c[0] != 'curl' and c[2] > n*.022][::3]; im.alpha_composite(puffs(n, n, D, CLOUD, 235, s))
        L = []; spots_ = []; m = (3 if n < 120 else 4 if n < 170 else 5)
        for i in range(m): a = math.tau*(i/m+f*.21)+q.uniform(-.25, .25); r = q.uniform(.2, .75); spots_.append((n/2+R*r*math.cos(a), n/2+R*.86*r*math.sin(a)))
        glow = np.zeros((n, n)); X, Y = grid(n, n); hits = spots_[:m-1]
        for i, (x, y) in enumerate(hits):
            far = [c for c in seats if c[1] < y-n*.07] or seats; c = min(far, key=lambda c: abs(c[0]-x)*.8+abs(c[1]-y+n*.2)); L += fork(q, *c, x, y, 1.7, 9, 5, 3); glow = np.maximum(glow, np.clip(1.15-np.hypot(X-c[0], Y-c[1])/(7+n*.03), 0, 1))
            if i % 2 == f % 2: a = q.uniform(-.5, .5)+(0 if x < n/2 else math.pi); L += fork(q, x, y, x+R*.36*math.cos(a), y+R*.3*math.sin(a)+4, 1, 8, 4, 1)
        px = np.array(im); solid = px[..., 3] > 225
        for lim_, c_ in ((.15, '8a6cc8'), (.5, 'cdb2f4')): z_ = solid & (glow > lim_) & (px[..., 2] < int(c_[4:], 16)); px[z_, :3] = (px[z_, :3].astype(int)+np.array(rgb(c_)))//2
        im = volts(Image.fromarray(px), L); d = ImageDraw.Draw(im); [needles(d, q, x, y, 9+n/40, 9) for x, y in hits]
        o.append(im)
    return o
def thunder():
    """a small cloud in curls above, the strike below it"""
    w, h, oy, rx = 128, 112, 78, 57; o = strike(w, h, oy, rx, 41, 6, False)
    for f in range(5):
        im = o[f]; q = random.Random(900+f)
        if f < 3: o[f] = im = volts(im, fork(q, w/2+q.uniform(-4, 4), 20, w/2, oy, (1.8, 2.8, 1.8)[f], 9, 6, 3))
        k = (.85, 1, .96, .8, .5)[f]; B = [(w/2+x*(1+.05*f), 19+y, r*k, 0) for x, y, r in ((-26, 5, 7), (-15, 2, 10), (-3, -1, 12), (9, 1, 11), (21, 4, 8), (29, 7, 5))]; B += curl(w/2+4, 12, 12*k, -1, 5, .1*f)+curl(w/2+22, 17, 6*k, -1, 6, .1*f); im.alpha_composite(puffs(w, h, B, CLOUD, 245, 77, 0 if f < 3 else .2*(f-2)))
    return o
def bigstorm(w=240, h=168):
    """the storm of the whole party: bolts that fork from the middle to the rim, light on the slabs, curls of cloud that are pushed out"""
    oy, rx = 84, 114; cl = steam(w, h, oy, rx, 71, 8, 17, ('0c0719', '150e2b', '231843', '392a66', '5d4894', '9a80cc'))
    return strike(w, h, oy, rx, 73, 6, False, cl)
# --- fire ------------------------------------------------------------------------------------------------------------------
def fan(d, q, x, y, r, n, pals, low=.5, way=0):
    """fire that shoots out of one point: thin uneven spikes, one of them far longer than the rest, bright streaks inside"""
    way = way or q.choice((-1, 1)); A = [(-math.pi/2-way*.95, 1.28, 1.5, 0.), (-math.pi/2-way*.7, .92, 1.2, 0.)]
    for i in range(n): up = i < n*.74; a = -math.pi*(q.uniform(.05, .95) if up else 0)+(0 if up else math.pi*(i/n-.74)/.26); A.append((a, (q.choice((.42, .55, .7, .8, .9)) if up else low*q.uniform(.7, 1))*q.uniform(.9, 1.06), q.uniform(.45, 1.05), q.uniform(-.24, .24)))
    for t, (c, k, wd) in enumerate(pals):
        for a, l, b, o in A:
            ll = r*l*k; co, si = math.cos(a), math.sin(a)*(1 if a < 0 else FLAT); bx, by = x+r*o*.8, y-r*.03; z = r*.1*b*wd; d.polygon([(bx-z*si, by+z*co), (bx+ll*co*.4-z*si*1.05, by+ll*si*.4+z*co*1.05), (bx+ll*co, by+ll*si), (bx+ll*co*.5+z*si*.6, by+ll*si*.5-z*co*.6), (bx+z*si, by-z*co)], fill=ink(c))
        z = r*(.27 if t < 2 else .21)*k; d.ellipse((x-z*1.35, y-z*.9, x+z*1.35, y+z*.5), fill=ink(c))
    for i, (a, l, b, o) in enumerate(A):
        if i % 2 == 0 and l > .5: co, si = math.cos(a), math.sin(a)*(1 if a < 0 else FLAT); d.line((x+r*o*.8+r*max(.34, l*.5)*co, y+r*max(.34, l*.5)*si, x+r*o*.8+r*l*.86*co, y+r*l*.86*si), fill=ink(LAVA[4]))
        if i % 3 == 0: co, si = math.cos(a+.12), math.sin(a+.12); e = r*l*1.12; d.line((x+e*co, y+min(0, e*si), x+(e+r*.08)*co, y+min(0, (e+r*.08)*si)), fill=ink(LAVA[3]))
SMOKE = ('1a0f1c', '2b1a2a', '402834', '5a3a42', '7a5250', 'a0705e')
def tuft(d, q, x, y, z, hh, hot, lean):
    """one flame that stands on the floor: a broad foot and uneven tips that bend with the draught"""
    T = ((-.75, .5, -.5), (-.2, 1., .3), (.3, .62, .9), (.8, .38, .4)); d.ellipse((x-z*1.5, y-z*.45, x+z*1.5, y+z*.5), fill=ink(LAVA[1] if hot > 2 else LAVA[0]))
    for c, k in ((LAVA[2], 1), (LAVA[3], .76), (LAVA[4], .5), (LAVA[5], .26))[:max(1, hot-1)]:
        P = [(x-z*1.15*k, y+z*.1)]
        for a, t, b in T: m = x+a*z*k; e = hh*t*k; P += [(m-z*.2*k, y-e*.5), (m+(lean+b*.18)*e, y-e), (m+z*.24*k, y-e*.34)]
        P += [(x+z*1.15*k, y+z*.1), (x+z*.5*k, y+z*.36*k), (x-z*.5*k, y+z*.36*k)]; d.polygon(P, fill=ink(c))
def blaze(w=128, h=112, oy=78, rx=55, seed=5, count=8, stones=15, bolts=0, size=1., plates=False):
    """fire that bursts: a fan of spikes with a white heart inside a torn rim of stone. It closes to smoke in curls, low flames of different size burn down. stones: thrown up. bolts: lightning that leaps out of it. plates: the rim is baked clay"""
    global ROCK
    keep = ROCK; q0 = random.Random(seed); z_ = rx/55; P = [(math.tau*(i*.618 % 1), q0.uniform(.5, 1), q0.uniform(.4, 1), q0.choice((2, 3, 5, 8))*z_, i) for i in range(stones)]; o = []
    R = [(math.tau*(i+q0.uniform(-.4, .4))/count, q0.uniform(.3, .78), q0.choice((.5, .7, 1, 1.5)), i) for i in range(count)]; C = [(math.tau*(i+.3)/5, q0.uniform(.34, .5), q0.uniform(.8, 1.15), 1 if math.cos(math.tau*(i+.3)/5) > 0 else -1, i) for i in range(5)]
    if plates: ROCK = ('1a0a0c', '3c1c18', '6a3324', '985036', 'c67c50', 'ecb888')
    for f in range(8):
        im = Image.new('RGBA', (w, h)); r = rx*size*(.6, .98, 1., .78, .46, 0, 0, 0)[f]; q = random.Random(seed*3+f//2+(f == 3)); g = (.3, .6, .8, .92, 1, 1, 1, 1)[f]; B = []
        if bolts and f < 6:
            q_ = random.Random(seed+f)
            for i in range(bolts): a = math.tau*i/bolts+f*.8+q_.uniform(-.2, .2); s = (.1, .2, .3, .4, .5, .6)[f]; B += fork(q_, w/2+rx*s*math.cos(a), oy+rx*FLAT*s*math.sin(a), w/2+rx*q_.uniform(.9, 1.06)*math.cos(a), oy+rx*FLAT*q_.uniform(.9, 1)*math.sin(a), (1.4, 2, 1.8, 1.4, 1, .8)[f], rx*.1, rx*.06, 1, FLAT)
            im = volts(im, B)
        d = ImageDraw.Draw(im); rubble(d, w, oy, rx, seed, False, f, 1)
        if 2 < f < 7:
            k = (0, 0, 0, .8, 1, .9, .6, 0)[f]; t = f-3
            for a, c, e, way, i in sorted(C, key=lambda c: math.sin(c[0])): z = rx*.2*e*k; im.alpha_composite(puffs(w, h, [(w/2+rx*(c+.07*t)*math.cos(a)+z*b_, oy+rx*FLAT*c*math.sin(a)-rx*(.06+.11*t), z*e_, 0) for b_, e_ in ((-1, .7), (-.3, 1), (.5, .9), (1.1, .6))]+curl(w/2+rx*(c+.07*t)*math.cos(a), oy+rx*FLAT*c*math.sin(a)-rx*(.2+.11*t), z*1.25, way, seed+i, .25*t, 1.1), SMOKE, (0, 0, 0, 235, 230, 200, 130, 0)[f], seed+i, max(0, f-4)*.2))
        d = ImageDraw.Draw(im)
        if f > 1:
            for a, c, e, i in sorted(R, key=lambda c: math.sin(c[0])):
                life = (0, 0, .8, 1, .95, .75, .5, .28)[f]*(1 if i % 3 or f < 5 else .4)
                if f == 7 and i % 2: continue
                tuft(d, q, w/2+rx*c*math.cos(a), oy+rx*FLAT*c*math.sin(a), max(1.6, rx*.12*e*(.5+.5*life)), rx*.3*e*life*(1+.14*math.sin(f*2.1+i*2)), (0, 0, 5, 5, 5, 4, 3, 2)[f], .28*math.sin(f*1.6+i*1.9))
        if r: fan(d, q, w/2, oy-1, r, int(18+20*z_), [(LAVA[2], 1, 1.3), (LAVA[3], .86, 1.1), (LAVA[4], .58, .8), (LAVA[5], .42, .42)][:4 if f < 4 else 3], .5, 1 if seed % 2 else -1)
        if bolts and 0 < f < 5: im = volts(im, sum((fork(q_, w/2+s*rx*.1, oy-rx*.1, w/2+s*rx*e, oy-rx*u, (0, 2, 1.7, 1.3, .9)[f], rx*.11, rx*.08, 2) for s, e, u in ((-1, q_.uniform(.25, .5), 1.25), (1, q_.uniform(.6, .9), q_.uniform(.8, 1.1)), (1, q_.uniform(.1, .4), 1.3))[:3 if f < 3 else 1]), []), .3); d = ImageDraw.Draw(im)
        rubble(d, w, oy, rx, seed, True, f, 2 if f < 4 else 1)
        if f < 7: im = cells(im, disc(w, h, w/2, oy+2, rx, rx*FLAT)*(.8, 1.1, 1, .8, .6, .4, .2)[f], ('4a1a20', '8a2c16', 'd8500e'), 9); im = shine(im, w/2, oy+rx*.12, rx, FIRELIGHT, (.7, 1.1, 1, .9, .7, .4, .2)[f])
        base = elements.scorch(Image.new('RGBA', (w, h)), w, oy, rx, seed+5, '140a14', (0, 60, 100, 120, 125, 110, 80, 40)[f]); base.alpha_composite(im); im = base; d = ImageDraw.Draw(im)
        if f: elements.sparks(d, seed+1, w, h, oy, rx, f/7, count*2, (LAVA[4], LAVA[3], LAVA[2]), rx*.8)
        for a, r_, hi, z, i in sorted(P, key=lambda s: math.sin(s[0])):
            if f > 4 and i % 3 < f-4: continue
            t = min(1, (f+.5)/5); air = rx*(.95 if plates else 1.1)*hi*4*t*(1-t)*(f < 5); e = max(g, .5); boulder(d, w/2+rx*r_*e*math.cos(a), oy+rx*FLAT*r_*e*math.sin(a)-air, z, z*1.25, i, 2 if f < 3 and z > 2.5 else 1 if f < 4 else 0)
        o.append(im)
    ROCK = keep; return o
def firewhirl(w=128, h=136, oy=108, rx=34, top=80):
    """a column of fire that turns: broad bands that wind up around a white core, torn tongues at its edge and its mouth; its foot stands in a ring of fire"""
    o = []; u_ = rx/34; n = field(305); X, Y = grid(w, h)
    for f in range(4):
        q = random.Random(7); a = np.arctan2((Y-oy)/FLAT, X-w/2); p = np.hypot(X-w/2, (Y-oy)/FLAT)/rx; turn = math.tau*f/16; ring = np.abs(p-1+.16*(n(np.cos(a-turn)*3+20, np.sin(a-turn)*3+20)-.5)); base = paint(w, h, [(p < 1.05, '140a14', 130), (ring < .26, LAVA[1], 255), (ring < .18, LAVA[2], 255), (ring < .1, LAVA[3], 255)]); base = shine(base, w/2, oy+rx*.35, rx*1.3, FIRELIGHT, 1); im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); T = []
        for k in range(16): b = math.tau*k/16+turn; T.append((math.sin(b), w/2+rx*math.cos(b), oy+rx*FLAT*math.sin(b), rx*.15, rx*(.22, .42, .28, .56)[k % 4]*(1+.16*math.sin(f*1.57+b*3)), .3))
        for s_, *t in sorted(T):
            if s_ <= 0: tuft(d, None, *t[:4], 5, t[4])
        s = (oy+2-Y)/top; wave = lambda s: w/2+4*u_*np.sin(s*5+f*1.57)*np.clip(s*2, 0, 1); R = rx*(.3+.52*np.clip(s, 0, 1.2)**1.15)
        for i in range(7): t = .9+.02*(i % 2); x = float(wave(t))+rx*(i-3)*.24; e = rx*(.3, .75, .4, 1., .5, .62, .28)[(i+f) % 7]; flame(d, x, oy+2-top*t+7, rx*.21, e, LAVA[1:5], (i-3)*.2+.3)  # the torn mouth
        v = (X-wave(s))/R; c = np.sqrt(np.clip(1-v*v, 0, 1)); pitch = .36; ph = (s/pitch-.3*c*rx/top/pitch+v*.42+f/4+.1*(n(X/6+20, Y/5+20)-.5)) % 1; saw = ((v*2.6+s*2.2+f*.25+.35*(n(X/4+90, Y/4+20)-.5)) % 1)**1.6; lim = .58+.42*saw; tooth = .16*saw; edge = np.abs(v) < .98+tooth-.12*(ph > lim); on = edge & (s > -.02+.04*c) & (s < .97+.05*(n(X/5+70, Y/9+70)-.5)); hot = np.clip(1.15-np.abs(v+.12)*1.1-.55*s, 0, 1)
        pq = ph/lim; tone = np.select([pq < .1, pq < .3, pq < .5, pq < .76, pq < 1], [3, 5, 4, 3, 2], 0); tone = np.where((tone == 5) & (hot < .22), 4, tone); tone = np.where((tone >= 4) & (np.abs(v) > .84), 3, tone); gap = tone == 0; core = np.select([hot > .78, hot > .55, hot > .3], [5, 4, 2], 1); tone = np.where(gap, np.where(np.abs(v) < .62, core, 1), tone); im.alpha_composite(paint(w, h, [(on & (tone == k), c_, 255) for k, c_ in enumerate(LAVA)])); d = ImageDraw.Draw(im)
        for c_, e in ((LAVA[2], 1), (LAVA[3], .8), (LAVA[4], .6), (LAVA[5], .42)):
            d.ellipse((w/2-rx*.68*e, oy+2-rx*.16*e, w/2+rx*.68*e, oy+2+rx*.2*e), fill=ink(c_))
            for j, (a_, l_) in enumerate(((-.9, .5), (-.55, .85), (-.2, .6), (.15, 1.), (.5, .65), (.85, .8))): flame(d, w/2+rx*a_*.55*e, oy+4-rx*.13*a_*a_, rx*.2*e, rx*.75*(l_ if (j+f) % 2 else l_*.75)*e, (c_,), a_*.5)
        for i in range(12): b = i*2.4+f*.7; s_ = (i*.37+f/4) % 1; e = rx*(.7+.5*s_); x, y = int(w/2+e*math.cos(b)), int(oy-top*s_*1.1-4); d.rectangle((x, y, x+(i % 2), y+1), fill=ink(LAVA[3+(i % 3 == 0)]))
        for s_, *t in sorted(T):
            if s_ > 0: tuft(d, None, *t[:4], 5, t[4])
        base.alpha_composite(im); o.append(base)
    return o
def hail(w=48, h=92):
    """a slab out of the thundercloud: a short pale streak right above it, no flame. Its middle is 14 pixels above the lower edge"""
    o = []
    for f in range(4):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); q = random.Random(f+50); cx, cy = w/2, h-15
        for dx, l, wd in ((0, 44, 5), (-7, 30, 2), (7, 34, 2), (-11, 18, 1), (11, 20, 1)):
            e = l*q.uniform(.85, 1.1); x = cx+dx
            for c, al, k, ww in ((VOLT[1], 110, 1, wd+2), (VOLT[3], 190, .8, wd), (VOLT[5], 255, .5, max(1, wd-3))): d.polygon([(x-ww/2, cy-4), (x, cy-8-e*k), (x+ww/2, cy-4)], fill=ink(c, al))
        slab(d, cx, cy+9, 11, 24, .12*math.sin(f*1.57), 7); o.append(im)
    return o
# --- the magnet stone, the earthquake, and the colours of what stays as it was -----------------------------------------------
def magnet(w=128, h=112, oy=84, rx=56):
    """torn violet bands that wind up out of one bright flame, thick rings on the floor, three large rocks that hang in them, are pulled together and fall"""
    o = []; q0 = random.Random(6); S = [(-.68, -.46, 11, 0), (.62, -.54, 11.5, 1), (.12, -1.08, 12.5, 2)]; C = [(math.tau*(i*.618 % 1), q0.uniform(.55, .95), q0.uniform(.1, .9), q0.choice((2.4, 3, 4)), i+5) for i in range(9)]
    for f in range(8):
        im = Image.new('RGBA', (w, h)); g = (.3, .75, 1, 1, .9, .7, .4, .15)[f]; pull = (1, 1, .92, .74, .3, .46, .56, .6)[f]; lift = (.2, .7, 1, .95, .35, .1, 0, 0)[f]; k = (.8, 1, 1.1, 1.1, 1.2, .8, .5, .2)[f]; im = shine(cells(im, disc(w, h, w/2, oy+2, rx*g+6, (rx*g+6)*.5)*k*.8, (VOLT[0], VOLT[1], VOLT[2]), 3), w/2, oy, rx*.9, BOLTLIGHT, k); back = []; front = []
        if f < 6:
            rings(im, w/2, oy, rx*g, (.24, .48, .76), f, 1. if f < 4 else .7)
            for m, (turns, r1, hi, a0, s0) in enumerate(((2.3, .84, 1.14, 0, .1),)):
                n = 110; Q = []
                for i in range(n+1): s = s0+(1-s0)*i/n; a = a0+s*turns*math.tau+f*.75; r = rx*g*(.12+(r1-.12)*s**.75); Q.append((w/2+r*math.cos(a), oy-3-rx*hi*s*g+r*.34*math.sin(a), math.sin(a), s, (i/n*3.2+f*.22) % 1, min(1, i/9, (n-i)/9)))
                for a, b in zip(Q, Q[1:]):
                    if a[4] < .8 and not (f > 3 and a[3] > 1.5-f*.22): (front if a[2] > 0 else back).append((a, b))
        def band(L, d):
            for c, e in ((VOLT[1], 1.6), (VOLT[3], 0), (VOLT[4], -1.3)):
                for a, b in L:
                    wd = .6+3.1*math.sin(math.pi*a[4]/.8)*(1-.3*a[3])*(.75+.35*a[2])*a[5]+e*(.4+.6*a[5])
                    if wd > .5: d.line((a[0], a[1], b[0], b[1]), fill=ink(c), width=max(1, round(wd)))
        d = ImageDraw.Draw(im); band(back, d); R = [(oy+rx*FLAT*(.15*(i-1))*pull, w/2+rx*a*pull, oy-rx*.05*(i-1)+rx*b*lift*(.55+.45*pull)+6, z, i) for a, b, z, i in S]
        if f < 6: r = rx*(.26, .34, .4, .46, .7, .36)[f]; [flame(d, w/2+b*r, oy, r*.24, r*e, (VOLT[2], VOLT[3], VOLT[4], VOLT[5]), b+.25) for b, e in ((-.3, .7), (.28, .85), (0, 1.4))]; spikes(d, random.Random(f+40), w/2, oy, r, 11, ((VOLT[3], .9, .4), (VOLT[4], .7, .4), (VOLT[5], .45, .5)), .9, .4)
        for a, r, b, z, i in C: e = r*pull; boulder(d, w/2+rx*e*math.cos(a+f*.16), oy+rx*FLAT*e*math.sin(a+f*.16)-rx*b*lift, z, z*1.3, i)
        for j, (_, x, y, z, i) in enumerate(sorted(R)):
            if j == 2: band([b for b in front if b[0][3] > .5], d)
            k = (.7, .9, 1, 1, 1, .9, .75, .55)[f]; boulder(d, x, y+math.sin(f*1.4+i*2)*1.5*(lift > .5), z*k, z*k*1.9, i+3)
        band([b for b in front if b[0][3] <= .5], d); o.append(im)
    return o
def quake(w=240, h=168):
    """the whole floor tears: three long cracks that cross, slabs that are pushed up along them"""
    oy, rx = 88, 114; q = random.Random(9); L = []; S = []; M = []
    for k, (dy, sc) in enumerate(((-.3, .84), (.06, 1.), (.5, .78))): r_ = rift(q, w/2+(k-1)*8, oy+dy*rx*FLAT, rx*sc, rx*.34, 3); L += r_; m = r_[0][0]; M.append(m); S += [(m[int(t*(len(m)-1))], z, tall, .3*(1 if t > .5 else -1)*q.uniform(.4, 1), q.uniform(0, 1.2)) for t, z, tall in ((q.uniform(.14, .26), 5, 13), (q.uniform(.32, .44), 7.5, 25), (q.uniform(.5, .62), 9, 33), (q.uniform(.7, .8), 6, 17))]
    P = [(math.tau*(i*.618 % 1), q.uniform(.3, .95), q.uniform(.4, 1), q.choice((2.5, 3, 4, 5)), i) for i in range(22)]; o = []
    for f in range(8):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); cut(d, L, (2.4, 3.6, 3.8, 3.4, 2.8, 2.2, 1.5, .8)[f], (.4, .8, 1, 1, 1, 1, 1, 1)[f], (1, 1, 1, .9, .74, .5, .3, .1)[f]); im = cells(im, disc(w, h, w/2, oy, rx, rx*.66)*(.5, .9, .95, .8, .6, .4, .2, 0)[f], ('3a1620', '6a2018', 'a83a10'), 11); d = ImageDraw.Draw(im); B = []
        for i, ((x, y), z, tall, lean, late) in enumerate(S): up = float(np.interp(f-late, (-1, 0, 1, 2, 4, 5, 6, 7), (0, .3, 1.05, 1, .95, .7, .4, .2))); B.append((y, x, y, z*(.6+.4*min(1, up)), max(2.5, tall*up), lean, i, (2, 2, 2, 1, 1, 0, 0, 0)[f]))
        for a, r, hi, z, i in P:
            t = min(1, (f+.5)/5.5); x, y = w/2+rx*r*(.6+.4*t)*math.cos(a), oy+rx*FLAT*r*(.6+.4*t)*math.sin(a)
            if f < 7 or i % 2: B.append((y, x, y-44*hi*4*t*(1-t)*(f < 6), z, z*1.3, .1, i+40, 0))
        for y_, *b in sorted(B): slab(d, *b)
        if 0 < f < 5: [licks(d, random.Random(f*7+i), m, (0, 8, 10, 8, 5)[f], f, .8) for i, m in enumerate(M)]
        o.append(im)
    return o
# --- water -----------------------------------------------------------------------------------------------------------------
WATER = ('0e1c52', '173f9a', '2470dc', '40aaf6', '94e0ff', 'f2fcff'); WATERLIGHT = ('1b3a8c', '2c66d4', '7ccaff')
def ripples(w, h, cx, oy, rx, R, f, k=1., spin=0., eye=0.):
    """torn rings of water, flat on the floor: solid and bright in the middle, loose strokes at the rim. R: how many, k: how much is left, spin: arms of a whirlpool instead of rings"""
    X, Y = grid(w, h); n = field(int(rx)+21); row = Y.astype(int); u, v = (X-cx)/rx, (Y-oy)/(rx*.52); p = np.hypot(u, v); a = np.arctan2(v, u); r = p+.07*(n(X/7+20, row*.9+20)-.5)+.05*(n(np.cos(a)*2+50, np.sin(a)*2+50)-.5); r = np.maximum(r, 0); t = (r**.85*R-f*.3-spin*a/math.tau) % 1; cut_ = n(X/9+row*2.3+70, row*.8+70); on = (r < 1) & (r > eye) & (cut_ > (r-.55)*.9+(1-k)*.8-.1)
    i = np.where(t < .5, 2, 1); i = np.where((t > .1) & (t < .32) & (cut_ > .3+.3*r), 3, i); i = np.where((t > .14) & (t < .28) & (cut_ > .42+.4*r), 4, i); i = np.where((t > .16) & (t < .26) & (r < .62) & (cut_ > .5), 5, i); gap = (t > .62) & (r > .34)
    return paint(w, h, [(on & gap & (r < .9), WATER[0], int(150*k))]+[(on & ~gap & (i == j), c, 255 if j > 1 else 225) for j, c in enumerate(WATER)])
def drop(d, x, y, z, dx=0.):
    """a drop with its tail behind it"""
    d.line((x-dx*z*2.2, y-z*2, x, y), fill=ink(WATER[3]), width=max(1, round(z*.7))); d.ellipse((x-z, y-z, x+z, y+z), fill=ink(WATER[3] if z > 1 else WATER[4]), outline=ink(WATER[0]) if z > 1.9 else None)
    if z > 1: d.point((int(x-z*.3), int(y-z*.3)), fill=ink(WATER[5]))
def spray(d, seed, w, oy, rx, f, n, high, last=5):
    """drops that fly up and fall back to the floor"""
    q = random.Random(seed)
    for i in range(n):
        a = math.tau*(i*.618 % 1); r = q.uniform(.35, 1); hi = high*q.uniform(.45, 1); t = (f+.5)/last*q.uniform(.85, 1.1); z = q.choice((1, 1.6, 2.2, 2.8))*(1 if rx > 25 else .7)
        if t < 1: drop(d, w/2+rx*r*(.25+.75*t)*math.cos(a), oy+rx*FLAT*r*(.25+.75*t)*math.sin(a)-hi*4*t*(1-t), z, math.cos(a)*(1 if t < .5 else .5))
def jets(d, q, cx, oy, r, hh, n, f):
    """a crown of water: uneven tongues around the blow that lean outward, the far ones first"""
    A = sorted(((math.tau*(i+q.uniform(-.3, .3))/n, q.choice((.5, .7, .9, 1.1))) for i in range(n)), key=lambda a: math.sin(a[0]))
    for a, l in A: x, y = cx+r*math.cos(a), oy+r*FLAT*math.sin(a); flame(d, x, y, max(2, r*.3), hh*l*(1 if math.sin(a) < .2 else .6), WATER[1:5] if l < .8 else WATER[1:], .75*math.cos(a))
def water(w, h, oy, rx, seed, big=False):
    """a blow of water: a crown that leaps up, one thin jet in the middle, drops, and torn rings that run out over the floor"""
    o = []; n = 9 if rx < 30 else 12 if rx < 60 else 20
    for f in range(8):
        g = (.42, .74, .92, 1, 1, 1, 1, 1)[f]; k = (1, 1, 1, .95, .82, .62, .42, .22)[f]; im = ripples(w, h, w/2, oy, rx*g, 2+rx/32, f, k); im = shine(im, w/2, oy+rx*.1, rx, WATERLIGHT, (.7, 1, 1, .8, .6, .4, .2, 0)[f]); d = ImageDraw.Draw(im); q = random.Random(seed)
        up = (.55, 1, .9, .5, .2, 0, 0, 0)[f]
        if up:
            if rx > 60: jets(d, q, w/2, oy, rx*(.35, .6, .76, .84, .88)[f], rx*.3*up, n+8, f)
            jets(d, q, w/2, oy, rx*(.16, .24, .32, .38, .4)[f]*(.7 if rx > 60 else 1), rx*(.5 if rx < 60 else .42)*up, max(5, n*2//3), f)
        if f < 6: e = (.5, .9, 1, .9, .6, .25)[f]; flame(d, w/2, oy+1, max(1.5, rx*.09), rx*(.95 if rx < 60 else .6)*e, WATER[2:])
        spray(d, seed+3, w, oy, rx, f, int(8+rx/5), rx*(.95 if rx < 60 else .55)); o.append(im)
    return o
def column(im, x, y, z, hh, f, seed, steamy):
    """one jet of hot water: bright strands, a head that breaks into drops and falls back, a curl of steam above it"""
    w, h = im.size; q = random.Random(seed*9+f); rip = ripples(w, h, x, y, z*3.1, 2.4, f+seed, 1 if hh > 4 else .6); im.alpha_composite(rip); d = ImageDraw.Draw(im)
    if hh < 4: return
    for c, k in ((WATER[1], 1), (WATER[2], .8), (WATER[3], .55), (WATER[4], .32), (WATER[5], .15)):
        u = [q.uniform(-.14, .14)*z for _ in range(6)]; b = [(x-z*k*1.7, y+1.5), (x-z*k*.8+u[0], y-hh*.12), (x-z*k*.55+u[1], y-hh*.45), (x-z*k*.85+u[2], y-hh*.72), (x-z*k*1.9, y-hh*.9), (x-z*k*.9, y-hh*.97), (x+u[3], y-hh*(1.+.1*k)), (x+z*k*.9, y-hh*.98), (x+z*k*1.8, y-hh*.88), (x+z*k*.8+u[4], y-hh*.7), (x+z*k*.5+u[5], y-hh*.4), (x+z*k*.85, y-hh*.1), (x+z*k*1.7, y+1.5)]; d.polygon(b, fill=ink(c))
    for s in (-1, 1):
        for j in range(3):
            r = z*(1.3+.75*j)*q.uniform(.9, 1.1); P = [(x+s*r*t, y-hh*(.96+.1*math.sin(t*2.4))+hh*(.16+.15*j)*t*t) for t in np.linspace(0, 1, 7)]; d.line(P, fill=ink(WATER[3 if j else 4]), width=2 if z > 4 and j < 2 else 1); drop(d, P[-1][0], P[-1][1]+2, 1.6 if j < 2 else 1, s*.3)
    d.line((x-z*.35, y-2, x-z*.3, y-hh*.7), fill=ink(WATER[5])); d.line((x+z*.5, y-3, x+z*.4, y-hh*.55), fill=ink(WATER[2]))
    if steamy > 4: im.alpha_composite(puffs(w, h, [(x+b*steamy*(1 if seed % 2 else -1), y-hh-steamy*.3-e*steamy, steamy*r, 0) for b, e, r in ((-1.1, -.15, .2), (-.7, 0, .3), (-.2, .15, .36), (.3, .4, .3))]+curl(x+steamy*.15*(1 if seed % 2 else -1), y-hh-steamy*.95, steamy*.66, 1 if seed % 2 else -1, seed, .2*f), STEAM, 225, seed))
def geyser(w=128, h=144, oy=101, rx=54, tops=((0, 0, 6, 74, 1), (-.64, -.3, 3.6, 40, 2), (.62, -.34, 3.8, 46, 3), (-.42, .52, 3.4, 30, 4), (.48, .5, 3.6, 34, 5)), pool=.95):
    """jets of boiling water out of a pool, the middle one first and highest"""
    o = []
    for f in range(8):
        k = (.8, 1, 1, 1, .9, .7, .5, .28)[f]; im = ripples(w, h, w/2, oy+2, rx*pool*(.6, .9, 1, 1, 1, 1, 1, 1)[f], 3, f, k); im = shine(im, w/2, oy+rx*.12, rx, WATERLIGHT, k*.9)
        for x, y, z, hh, s in sorted(tops, key=lambda t: t[1]): e = (.4, 1, 1.05, .98, .7, .35, .1, 0)[f] if s == 1 else float(np.interp(f-.25*s, (-1, 0, 1, 2, 3, 4, 5), (0, .2, 1, 1, .7, .25, 0))); column(im, w/2+x*rx, oy+y*rx*FLAT, z*min(1, .5+e), hh*min(1.04, e), f, s, 0 if f > 5 else z*1.9*min(1, f*.5))
        spray(ImageDraw.Draw(im), 12, w, oy, rx, f, 14, rx*.9, 6)
        if f > 4: a = np.array(im); a[..., 3] = (a[..., 3]*(.9, .72, .45)[f-5]).astype('uint8'); im = Image.fromarray(a)
        o.append(im)
    return o
def tide(w=240, h=168, oy=84, rx=114):
    """the wave of the whole party: breakers with hooked crests that roll out to all sides, torn rings of water behind them"""
    roll = steam(w, h, oy+6, rx, 91, 9, 22, ('0e1c52', '12307e', '1f5cc0', '3590ea', '78ccfc', 'e0f8ff')); o = []
    for f in range(8): k = (.9, 1, 1, .95, .85, .65, .45, .25)[f]; im = ripples(w, h, w/2, oy, rx*(.4, .62, .8, .9, .96, 1, 1, 1)[f], 5, f, k); im = shine(im, w/2, oy, rx*.9, WATERLIGHT, k); im.alpha_composite(roll[f]); spray(ImageDraw.Draw(im), 5, w, oy, rx, f, 26, 44, 6); o.append(im)
    return o
def maelstrom(w, h, oy, rx, seed):
    """a whirlpool: bright arms that wind into a black eye, lightning that runs along them"""
    o = []
    for f in range(8):
        g = (.5, .85, 1, 1, .98, .9, .72, .45)[f]; k = (1, 1, 1, 1, .95, .8, .6, .4)[f]; X, Y = grid(w, h); p = np.hypot((X-w/2)/(rx*g), (Y-oy)/(rx*g*.52)); im = paint(w, h, [(p < .97*k, WATER[0], int(210*k)), (p < .2, '070a22', 255)]); im.alpha_composite(ripples(w, h, w/2, oy, rx*g, 1.9, f*1.1, k, 3, .13)); im = shine(im, w/2, oy+rx*.05, rx*.9, WATERLIGHT, k*.9); q = random.Random(seed+f); L = []
        for i in range(4 if f < 5 else 2 if f < 7 else 0):
            b = math.tau*i/4+f*.9+q.uniform(-.3, .3); P = []
            for t in np.linspace(.14, q.uniform(.7, .95), 9): c = b+t*2.6; P.append((w/2+rx*g*t*math.cos(c)+q.uniform(-2, 2), oy+rx*g*.52*t*math.sin(c)+q.uniform(-1.5, 1.5)))
            L.append((P, 1.5 if rx > 90 else 1.1)); m = P[5]; L.append((jag(q, *m, m[0]+rx*.16*math.cos(c), m[1]-rx*.12, 5, 3), .6))
        im = volts(im, L, .8) if L else im; d = ImageDraw.Draw(im); spikes(d, q, w/2, oy, rx*.13, 11, ((VOLT[2], 1, .6), (VOLT[3], .75, .5), (VOLT[5], .45, .5)), 1, .5) if f < 6 else None; spray(d, seed, w, oy, rx*.95, f, 14, rx*.32, 6); o.append(im)
    return o
def boil(n, seed):
    """a pool of boiling water: domes that swell and burst, torn rings around them, low steam that rolls over it"""
    global MUD, TEAL
    keep = MUD, TEAL; MUD, TEAL = ('0a1440', '12317e', '1c55b8', '2a7ade', '52b4f6', 'b4ecff'), ('2c82e4', '52b8fa', 'a4e8ff', 'f4fdff'); R = n/2-5; k = (n/96)**.7; q = random.Random(seed); B = [(R_*math.cos(a), R_*math.sin(a), z*k, i) for i, (a, R_, z) in enumerate((2.4*i, .68*math.sqrt((i+.4)/(5+n//32)), (6, 4.4, 5, 3.6)[i % 4]) for i in range(5+n//32))]; o = []
    for f in range(4):
        im = puddle(n, n, n/2, n/2, R, R*.74, seed, 7 if n < 120 else 9 if n < 170 else 11, f, [(-.3, -.2, .4, 1), (.36, .36, .36, -1)]+[(.4, -.4, .28, 1)]*(n > 100), B, 1, .6, False); al = np.array(im); al[..., 3] = np.minimum(al[..., 3], 235); im = Image.fromarray(al); d = ImageDraw.Draw(im)
        for i in range(n//9): a = math.tau*(i*.618 % 1); r = R*.8*math.sqrt(q.random()); t = (i*.37+f/4) % 1; drop(d, n/2+r*math.cos(a), n/2+r*.74*math.sin(a)-10*k*t, 1)
        for i, (x, y, w_) in enumerate(((-.5, -.34, 1), (.46, .02, -1), (-.2, .62, 1))): z = 9*k; im.alpha_composite(puffs(n, n, train(n/2+x*R*.8, n/2+y*R, z*2.8, w_, z, seed+i, math.tau*f/4, ((.45, .6), (.9, 1.))), STEAM, 190, seed+i))
        o.append(im)
    MUD, TEAL = keep; return o
def recolour(name, old, new, folder='../effects'):
    a = np.array(Image.open(f'{folder}/{name}.png').convert('RGBA')); b = a.copy()
    for c, e in zip(old, new): b[(a[..., :3] == np.array(ink(c)[:3])).all(-1), :3] = ink(e)[:3]
    return [Image.fromarray(b)]
def lavafall(w=40, h=72):
    """a lump of hot rock in torn fire that wraps it from below and trails above it. Its middle is 10 pixels above the lower edge"""
    o = []
    for f in range(4):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); q = random.Random(f+5); cx, cy = w/2, h-12; A = [(dx, l*q.uniform(.82, 1.08), wd) for dx, l, wd in ((-9.5, 17, 2.6), (-6, 33, 4.4), (-1, 55, 7), (4.5, 40, 5), (8.5, 24, 3.2))]
        for c, k, e in ((LAVA[2], 1, 1.3), (LAVA[3], .8, 1), (LAVA[4], .56, .75), (LAVA[5], .3, .5)):
            z = 10.5*(.55+.45*k); d.ellipse((cx-z, cy-z*.9, cx+z, cy+z*.78), fill=ink(c))
            for dx, l, wd in A: low = cy+4-abs(dx)*.75; d.polygon([(cx+dx-wd*e*.9, low-2), (cx+dx*1.05-wd*e*.6, cy-l*k*.45), (cx+dx*1.25+math.sin(f*1.57+dx)*2, cy-l*k), (cx+dx+wd*e*.5, cy-l*k*.5), (cx+dx+wd*e*.9, low-2), (cx+dx*.8, low+2)], fill=ink(c))
        for b, l in ((-.95, 6), (-.45, 3.5), (.1, 5), (.6, 3), (1., 6)): x = cx+9.5*math.sin(b); y = cy+7*math.cos(b); d.polygon([(x-2, y-2), (x+2.5*math.sin(b), y+l*.55), (x+2, y-2)], fill=ink(LAVA[2]))
        slab(d, cx, cy+5, 7.5, 14, .1*math.sin(f*1.57), 4, 2); d.line((cx-5, cy, cx-1, cy+3, cx+4, cy-1), fill=ink(LAVA[4])); o.append(im)
    return o
HID = '../../../../Assets/Games/FourMages/Art/Secrets'
JOBS = {'ImpactSteam': lambda: steam(80, 72, 42, 35, 31, 5, 11), 'ImpactSteamBig': lambda: steam(240, 168, 88, 114, 33, 10, 19), **{f'ZoneSteam{i}': (lambda n=n, i=i: steamzone(n, 50+i)) for i, n in enumerate((96, 144, 192), 1)},
    **{f'ZoneMud{i}': (lambda n=n, i=i: mud(n, 80+i)) for i, n in enumerate((96, 144, 192), 1)}, 'ImpactMud': mudhit, 'ZoneMudslide': mudslide, **{f'ZoneMagma{i}': (lambda n=n, i=i: lavazone(n, 20+i)) for i, n in enumerate((96, 144, 192), 1)}, 'ImpactMagma': magma,
    'ImpactFaultline1': lambda: fault(48, 56, 39, 19.5, 61), 'ImpactFaultline2': lambda: fault(80, 88, 62, 34, 62), **{f'ImpactStorm{i}': (lambda a=a, i=i: strike(*a[:4], 30+i, a[4])) for i, a in enumerate(((48, 48, 34, 20, 4), (80, 72, 50, 35, 5), (128, 112, 78, 56, 7)), 1)},
    'ImpactThunder': thunder, 'ImpactThunderstormBig': bigstorm, **{f'ZoneStorm{i}': (lambda n=n, i=i: stormzone(n, 40+i)) for i, n in enumerate((96, 144, 192), 1)}, 'ZoneFireWhirl2': firewhirl, 'ZoneFireWhirl1': lambda: firewhirl(88, 96, 76, 24, 56), 'FallStone': hail, 'ImpactLodestone': magnet, 'ImpactVolcano': volcano, 'FallLava': lavafall, **{n: (lambda n=n: recolour(n, elements.EARTH+elements.FIRE, ROCK[:5]+LAVA, HID)) for n in ('ZoneSinkhole', 'ZoneBuriedEmber', 'ImpactRailstone', 'TargetLava')},
    'ImpactEarthquakeBig': quake, **{n: (lambda n=n: recolour(n, elements.FIRE, LAVA)) for n in ('ImpactFirestormBig', 'ImpactMeteorBig', 'ImpactMeteor')},
    **{f'ImpactEarth{i}{k}': (lambda a=a, i=i, j=j: spires(*a, 10*i+j)) for i, a in enumerate(((48, 48, 30, 18.5), (80, 72, 45, 32), (128, 112, 69, 54)), 1) for j, k in enumerate(('', 'b', 'c'))}, 'ImpactBuriedEmber': lambda: blaze(136, 128, 92, 58, 31, 9, 24), 'ImpactBakedClay': lambda: blaze(size=.75, plates=True), **{f'ImpactFire{i}': (lambda a=a, i=i: blaze(*a[:4], 10+i, a[4], 0)) for i, a in enumerate(((48, 48, 34, 20, 5), (80, 72, 50, 34, 7), (128, 112, 78, 55, 10)), 1)}, 'ImpactBlast': lambda: blaze(seed=21, stones=0, bolts=6),
    **{f'ImpactWater{i}': (lambda a=a, i=i: water(*a, 30+i)) for i, a in enumerate(((48, 48, 34, 20), (80, 72, 50, 36), (128, 112, 78, 57)), 1)}, 'ImpactGeyser': geyser, 'ImpactMaelstrom': lambda: maelstrom(160, 112, 78, 63, 3), 'ImpactMaelstromBig': lambda: maelstrom(240, 168, 84, 112, 5), 'ImpactTidalWaveBig': tide, 'ImpactGeyserBig': lambda: geyser(240, 168, 96, 108, ((0, 0, 8, 62, 1), (-.4, -.5, 5, 40, 2), (.44, -.46, 5.4, 44, 3), (-.78, .05, 4.4, 40, 4), (.8, .1, 4.6, 44, 5), (-.44, .6, 4.6, 40, 2), (.4, .66, 5, 44, 4)), 1.), **{f'ZoneBoil{i}': (lambda n=n, i=i: boil(n, 70+i)) for i, n in enumerate((96, 144, 192), 1)},
    'ZoneWhiteFog1': lambda: steamzone(144, 64), 'ZoneWhiteFog2': lambda: steamzone(192, 65), **{f'ZoneStormFog{i}': (lambda n=n, i=i: stormzone(n, 44+i, True)) for i, n in enumerate((144, 192, 240), 1)}}
if __name__ == '__main__':
    for name, fn in JOBS.items():
        if len(sys.argv) < 3 or any(name.startswith(k) for k in sys.argv[2:]): strip(fn()).save(f'{sys.argv[1]}/{name}.png')
