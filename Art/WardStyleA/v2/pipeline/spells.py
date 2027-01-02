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
CLOUD = ('150d2b', '251a47', '3b2a68', '573f8e', '7c60b6', 'b296e0')
MUD = ('170c12', '35201f', '4f302b', '683f35', '8f5d4b', 'c19078'); TEAL = ('245a70', '318ca5', '46c4dd', 'b6f2f4')
LAVA = ('431018', '8a2416', 'd8400e', 'f7740c', 'fdb01c', 'fdecb9'); ROCK = ('120714', '3a2436', '5b3d50', '7e5a68', 'a77c80', 'd6a59a')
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
        du, dv = u+.42, v-.02; b = np.degrees(np.arctan2(dv, du))+turn*25; b = np.where(b < -110, b+360, b); e = np.hypot(du, dv)+.05*(q(X/3+50, Y/3+50)-.5); t = np.clip((165-b)/235, 0, 1); gap = (b > -70) & (b < 200) & (np.abs(e-.43-.05*t) < .17*(1-t)**.7+.02) | (b > 95) & (b < 172) & (e > .3) & (u < -.2) & (v < .75); tip = (e < .45) & (b > -70) & (u < .2) | (u < -.3) & (v < .2)
        wall = ~tip & (e > .3) & (b > -60) & (b < 100); shade = .6-.5*v-.1*u*way+.2*(q(X/5+20, Y/3.4+20)-.5)+.14*np.cos((lump-p)*13); shade = np.where(tip, .62-.75*(v+.15)+.16*(q(X/4+20, Y/3+20)-.5), shade); shade = np.where(wall, shade-.62*np.clip(1-(e-.42)/.34, 0, 1), shade)
        new = m & ~gap; l = np.where(new, shade, l); on |= new; hole = (hole & ~new) | (gap & m)
    on &= ~hole
    if tear: on &= n(X/6+20, Y/5+20) > tear
    i = np.select([l > .86, l > .64, l > .36, l > .04, l > -.4], [5, 4, 3, 2, 1], 0); i = np.where(on & ~shift(on, 0, -1), np.minimum(i, 1), i); k = [(np.pad(i, 1, mode='edge')[1+b:h+1+b, 1+a:w+1+a]) for a, b in ((0, 1), (0, -1), (1, 0), (-1, 0))]; alone = sum(x == i for x in k) == 0; i = np.where(alone, k[2], i)
    return paint(w, h, [(on & (i == k_), c, al) for k_, c in enumerate(pal)])
def curl(x, y, r, way, seed, turn=0., k=1.):
    """the head of a wave of steam: a full round lump with one hook cut into it from the front. (x, y) is its middle, way: 1 rolls to the left"""
    return [('curl', x, y, r*k, way, seed, turn)]
def train(x, y, long_, way, big, seed, wob=0.):
    """a stream of steam that creeps over the floor: thin at its tail, lumps that get larger, waves on its back, the last one the largest"""
    q = random.Random(seed); o = []; n = 22; X = lambda s: x+way*long_*(s-.5); Yy = lambda s: y-big*.5*s**1.4-big*.1*math.sin(s*8+seed)
    for i in range(n+1):
        s = i/n; r = big*(.1+.3*s**.75)*(1+.2*math.sin(i*1.9+seed)); o.append((X(s), Yy(s)-r*.25+.5*math.sin(wob+i*.7), r, 0))
    for s, k in ((.42, .56), (.86, 1.)):
        r = big*.8*k
        if r > 5: o += curl(X(s), Yy(s)-big*.06*k-r*.6, r, way, seed+int(s*9), .2*math.sin(wob+s*4))
    for j in range(3): s = q.uniform(.55, 1); o.append((X(s)+q.uniform(-.2, .25)*big*way, Yy(s)+big*.1, big*q.uniform(.2, .32), 3))
    return o
def crumbs(d, q, w, h, x, y, rx, ry, n, pal, g=0):
    for _ in range(n):
        a = q.uniform(0, math.tau); r = math.sqrt(q.random()); px, py = int(x+rx*r*math.cos(a)), int(y+ry*r*math.sin(a)-g*q.uniform(.5, 1)); k = q.choice((1, 2, 2, 3))
        if 1 < px < w-4 and 1 < py < h-3: d.rectangle((px, py, px+k, py+(k > 1)), fill=ink(pal[q.choice((2, 3, 4))]))
def banks(n, seed, big, count, wob, r0=.66):
    """streams around the middle, the far ones first; the middle stays open"""
    q = random.Random(seed); R = n/2-5; o = []
    for i in range(count):
        a = math.tau*(i+q.uniform(-.16, .16))/count+.5; r = R*r0*q.uniform(.93, 1.06); z = big*(1.2, .8, 1.05, .7, 1.1, .85)[i % 6]*q.uniform(.94, 1.06); l = z*q.uniform(2.3, 3.); e = l*.5+z*.45; o.append((min(n-e-2, max(e+2, n/2+r*math.cos(a))), min(n-4-z*.3, max(z*1.75+3, n/2+r*.86*math.sin(a)+z*.5)), l, 1 if i % 2 else -1, z, seed*7+i))
    for r, c in ((.22, 2),):
        for j in range(c if n > 120 else 1): a = 2.2+math.pi*j; o.append((n/2+R*r*math.cos(a), n/2+R*r*math.sin(a)+big*.3, big*1.5, 1, big*.55, seed*7+50+j))
    return [(train(x, y, l, w_, z, s, wob+s), s, y) for x, y, l, w_, z, s in sorted(o, key=lambda b: b[1])]
def steamzone(n, seed, pal=STEAM, al=232, count=None, big=None):
    o = []; big = big or 14+n/22; count = count or (3 if n < 120 else 5 if n < 170 else 6)
    for f in range(4):
        im = Image.new('RGBA', (n, n)); X, Y = grid(n, n); r = np.hypot(X-n/2, (Y-n/2)*1.06)/(n/2-3); k = field(seed+3); veil = (r+.3*(k(X/15+20, Y/11+20)-.5) < .9) & (k(X/26+40+.1*math.cos(f*math.pi/2), Y/9+40+.1*math.sin(f*math.pi/2)) > .42)
        im.alpha_composite(paint(n, n, [(veil, pal[1], 70)])); d = ImageDraw.Draw(im); crumbs(d, random.Random(seed+f), n, n, n/2, n/2, n*.42, n*.38, n//11, pal)
        for discs, s, y in banks(n, seed, big, count, math.tau*f/4): im.alpha_composite(puffs(n, n, discs, pal, al, s))
        o.append(im)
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
    low = m(u*2.4+20, v*3.4+20); i = np.where(low > .56, 3, 2); i = np.where(low < .34, 1, i); i = np.where(dd <= 2, 3, i); i = np.where((dd == 2) & (v < .1) | (dd == 3) & (m(u*5+50, v*5+50) > .52), 4, i); i = np.where((dd == 4) | (dd == 5) & (low < .5), 1, i); i = np.where((dd == 2) & (m(u*7+70, v*7+70) > .68), 5, i)
    flow = ((np.abs((inner*3.1+.5*n(u*1.5+60, v*2+60)) % 1-.5) < .05) & (dd > 6) & (m(u*4+30, v*6+30) > .46)); i = np.where(flow, 4, i); T = np.full((h, w), -1)
    for k, (sx, sy, sr, way) in enumerate(swirls):
        du, dv = (X-cx-sx*rx)/(sr*rx), (Y-cy-sy*ry)/(sr*ry*.8); rr = np.hypot(du, dv); an = np.arctan2(dv, du); ph = (rr*1.9-way*an/math.tau-f/4) % 1; zone = (rr < 1) & (dd > 3); cut = n(np.cos(an-way*w_/4)*2+10*k+9, np.sin(an-way*w_/4)*2+rr*2+20)
        i = np.where(zone & (ph < .5), 1, i); i = np.where(zone & (ph >= .5), 3, i); i = np.where(zone & (ph > .9), 4, i); t = zone & (ph < .3) & (cut > .4) & (rr > .25); T = np.where(t, 0, T); T = np.where(t & (ph < .24) & (ph > .05), 1, T); T = np.where(t & (ph < .2) & (ph > .07) & (cut > .5), 2, T); T = np.where(t & (ph < .17) & (ph > .09) & (cut > .72), 3, T)
    im = paint(w, h, [(line, OUT, 235), (wall, MUD[0], 255), (shift(body, 0, 1), MUD[1], 255)]+[(body & (i == k), c, 255) for k, c in enumerate(MUD)]+[(body & (T == k), c, 255) for k, c in enumerate(TEAL)]); d = ImageDraw.Draw(im)
    for bx, by, z, s in sorted(bubbles, key=lambda b: b[1]):  # swell, stand, burst, close
        g = (f+s) % 4; x, y = int(cx+bx*rx), int(cy+by*ry); k = z*(.6, .85, 1, .9)[g]; d.ellipse((x-z*1.5, y-z*.55, x+z*1.5, y+z*.95), outline=ink(TEAL[1])); d.arc((x-z*1.5, y-z*.55, x+z*1.5, y+z*.95), -40, 60, fill=ink(TEAL[2])); d.ellipse((x-z*1.2, y-z*.4, x+z*1.2, y+z*.75), fill=ink(MUD[1]))
        if g == 3: d.ellipse((x-z*.8, y-z*.3, x+z*.8, y+z*.45), fill=ink(MUD[0]), outline=ink(MUD[4])); [d.rectangle((int(x+a_*z), int(y-b_*z), int(x+a_*z)+1, int(y-b_*z)+1), fill=ink(MUD[4])) for a_, b_ in ((-.9, 1), (.1, 1.5), (1, .8))]; continue
        d.pieslice((x-k-1, y-k*1.05-1, x+k+1, y+k*1.05), 180, 360, fill=ink(OUT)); d.ellipse((x-k, y-k*.35, x+k, y+k*.55), fill=ink(MUD[2])); d.pieslice((x-k, y-k, x+k, y+k), 180, 360, fill=ink(MUD[3])); d.chord((x-k*.85, y-k*.9, x+k*.45, y+k*.35), 160, 330, fill=ink(MUD[4])); d.arc((x-k+1, y-k+1, x+k-1, y+k), 285, 350, fill=ink(TEAL[2])); d.rectangle((int(x-k*.45), int(y-k*.7), int(x-k*.45)+(2 if k > 6 else 1), int(y-k*.7)+(k > 5)), fill=ink('f4dcc0'))
    if drops:
        for j in range(arms+3):
            b = math.tau*(j*.618 % 1); e = q.uniform(.97, 1.08)*size; x, y = int(cx+rx*e*math.cos(b)), int(cy+ry*e*math.sin(b)); z = q.choice((1, 2, 3)); d.ellipse((x-z*1.7-1, y-z*.8-1, x+z*1.7+1, y+z*.8+2), fill=ink(OUT)); d.ellipse((x-z*1.7, y-z*.8, x+z*1.7, y+z*.8), fill=ink(MUD[3])); d.line((x-z, y-z*.5, x+z*.4, y-z*.8), fill=ink(MUD[4]))
    return im
def mud(n, seed):
    R = n/2-5; sw = [(-.36, -.16, .4, 1), (.3, .4, .32, -1)]+[(.4, -.34, .26, 1)]*(n > 100)+[(-.3, .46, .22, -1)]*(n > 150); k = (n/96)**.7; bu = [(.4, -.36, 6*k, 0), (.27, .38, 4.6*k, 2)]+[(-.55, .3, 4*k, 1)]*(n > 100)+[(-.1, -.56, 5*k, 3)]*(n > 150)
    return [puddle(n, n, n/2, n/2, R, R*.84, seed, 8 if n < 120 else 10 if n < 170 else 12, f, sw, bu) for f in range(4)]
def mudhit(w=80, h=72, oy=50, rx=36):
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
    """a piece of bedrock: wide foot, broken tip, lit from the left, three faces with a bright ridge, cracks, black outline. hot: 0 to 2, glow from below"""
    q = random.Random(seed*13+5); j = lambda k: q.uniform(-k, k)*z; tx = x+lean*tall; L, R = (x-z, y+j(.12)), (x+z*.95, y+j(.12)-z*.1); F = (x+z*.1, y+z*.42)
    if tall > z*1.3: T1, T2 = (tx-z*.42+j(.08), y-tall*.84), (tx+z*.22+j(.1), y-tall); S1, S2 = (x-z*.96+lean*tall*.42, y-tall*.46), (x+z*.92+lean*tall*.58, y-tall*.56)
    else: T1, T2 = (tx-z*.55, y-tall*.86), (tx+z*.3, y-tall); S1, S2 = (x-z*1.05, y-tall*.42), (x+z*1.02, y-tall*.5)
    M = (T1[0]*.35+T2[0]*.65+z*.1, (T1[1]*.4+T2[1]*.6)+tall*.15); C = (x+z*.1+lean*tall*.45, y-tall*.36); P = [L, S1, T1, T2, S2, R, F]; d.polygon(P, fill=ink(ROCK[2])); d.polygon([S1, T1, M, C], fill=ink(ROCK[3])); d.polygon([M, T2, S2, C], fill=ink(ROCK[1] if z > 3 else ROCK[2])); d.polygon([C, S2, R, F], fill=ink(ROCK[1])); d.polygon([T1, T2, M], fill=ink(ROCK[4]))
    if z > 4: d.polygon([S1, (S1[0]*.5+T1[0]*.5, S1[1]*.5+T1[1]*.5), (C[0]*.5+M[0]*.5-z*.2, C[1]*.5+M[1]*.5), (C[0]-z*.35, C[1]-tall*.03)], fill=ink(ROCK[4])); d.line((C, M), fill=ink(ROCK[4]))
    if z > 7:
        for k in range(3): a = q.uniform(.15, .85); b = (L[0]*(1-a)+F[0]*a, (L[1]*(1-a)+F[1]*a)-tall*q.uniform(.06, .24)); d.line((b, (b[0]+lean*6+j(.1), b[1]-tall*.12), (b[0]+lean*6+z*.18, b[1]-tall*.15)), fill=ink(ROCK[1])); b = (C[0]+(S2[0]-C[0])*a, C[1]+(S2[1]-C[1])*a+tall*q.uniform(0, .2)); d.line((b, (b[0]-z*.12, b[1]+tall*.1)), fill=ink(ROCK[2]))
        d.line((C[0]-z*.5, C[1]+tall*.02, C[0], C[1]+tall*.05, C[0]+z*.12, C[1]+tall*.2), fill=ink(ROCK[1]))
    if hot: d.line((L, F, R), fill=ink(LAVA[3 if hot > 1 else 2]), width=1); d.line((L[0]+z*.3, L[1]-tall*.08, F[0], F[1]-tall*.1), fill=ink(LAVA[1]))
    d.line(P+[L], fill=ink(OUT)); i = [(a*.84+c*.16, b*.84+e*.16) for (a, b), (c, e) in zip((S1, T1, T2), (C, C, M))]; d.line(i, fill=ink(ROCK[5]))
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
        s = (j+.5)/(arms*2); i = min(n-2, max(1, int(n*s))); x, y = main[i]; up = -1 if j % 2 else 1; side = (s-.5)*2; ex, ey = x+rx*(.3*side+q.uniform(-.12, .12)), y+up*ry*q.uniform(.5, .74); e = math.hypot((ex-cx)/rx, (ey-cy)/ry)
        if e > .97: ex, ey = cx+(ex-cx)*.97/e, cy+(ey-cy)*.97/e
        p = jag(q, x, y, ex, ey, rx*.1, rx*.04); o.append((p, .5)); m = p[len(p)//2]; b = math.atan2(ey-y, ex-x)+q.choice((-.9, .9)); o.append((jag(q, *m, m[0]+rx*.26*math.cos(b), m[1]+ry*.26*math.sin(b), rx*.08, rx*.03), .3))
    return o
def cut(d, lines, z, reach, heat):
    """layers from the dark edge to the white heart; narrower toward the ends. reach: how far it is open, 0 to 1; heat: 0 to 1"""
    for c, e, lim in ((LAVA[0], 4.5, 0), (LAVA[1], 3, 0), (LAVA[2], 1.6, .15), (LAVA[3], .2, .3), (LAVA[4], -1.1, .5), (LAVA[5], -2.6, .72)):
        if heat < lim: continue
        for p, k in lines:
            n = len(p)-1; lo = (1-reach)/2 if k == 1 else 0
            for i, (a, b) in enumerate(zip(p, p[1:])):
                s = (i+.5)/n
                if k == 1 and not lo <= s <= 1-lo or k < 1 and s > reach*1.1-.1: continue
                t = math.sin(math.pi*min(1, max(0, (s-lo)/max(.01, 1-2*lo))))**.55 if k == 1 else 1-s*.75; wd = z*k*t+e*(.5+.5*k)
                if wd < .8 and not (c == LAVA[3] and wd > -.4): continue
                wd = max(1, round(wd)); d.line((*a, *b), fill=ink(c), width=wd)
                if wd > 2: d.ellipse((b[0]-wd/2+.5, b[1]-wd/2+.5, b[0]+wd/2-.5, b[1]+wd/2-.5), fill=ink(c))
def cells(im, mask, pal, seed, size=5):
    """light on wet slabs: short flat strokes, brighter in the middle. mask: 0 to 1"""
    h, w = mask.shape; X, Y = grid(w, h); n = field(seed); row = (Y//2).astype(int); k = n((X/size+row*3.7)+20, row*1.3+20); a = np.zeros((h, w, 4))
    for lim, c, al in ((.35, pal[0], 70), (.62, pal[1], 90), (.95, pal[2], 110)): a[mask+.55*(k-.5)*(mask > .05) > lim] = (*rgb(c), al)
    o = Image.fromarray(a.astype('uint8'), 'RGBA'); o.alpha_composite(im); return o
def disc(w, h, cx, cy, rx, ry): X, Y = grid(w, h); return np.clip(1.15-np.hypot((X-cx)/rx, (Y-cy)/ry), 0, 1)
def licks(d, q, p, z, f, reach=1):
    """small flames that stand in the crack"""
    for i in range(1, len(p)-1, 2):
        if abs(i/(len(p)-1)-.5) > reach/2: continue
        x, y = p[i]; hh = z*q.uniform(.6, 1.5)*(.7+.3*math.sin(f*1.57+i*2)); b = q.uniform(-1, 1.5); d.polygon([(x-z*.3, y), (x+b, y-hh), (x+z*.3, y)], fill=ink(LAVA[3])); d.line((x, y, x+b*.6, y-hh*.6), fill=ink(LAVA[4]))
def lavazone(n, seed):
    """the floor is torn open: one crack from side to side with many arms, slabs that stand in it, stones beside it"""
    R = n/2-4; q = random.Random(seed); k = (n/96)**.75; L = rift(q, n/2, n/2+2, R, R*.84, 3 if n < 120 else 4 if n < 170 else 5); main = L[0][0]; o = []; S = []
    for j, s in enumerate((.3, .42, .52, .64, .76)[: 3 if n < 120 else 5]): x, y = main[int(s*(len(main)-1))]; S.append((x+q.uniform(-2, 2), y-3*k, (4.5, 6.5, 8.5, 6, 4.5)[j]*k*.8, (11, 17, 25, 15, 10)[j]*k*.8, .3, j))
    for j in range(5+n//24): a = math.tau*(j*.618 % 1); r = q.uniform(.4, .9); S.append((n/2+R*r*math.cos(a), n/2+R*.82*r*math.sin(a), q.choice((2.4, 3.2, 4.2))*k*.9, 3.6*k, .1, 20+j))
    for f in range(4):
        im = Image.new('RGBA', (n, n)); d = ImageDraw.Draw(im); g = Image.new('L', (n, n)); dg = ImageDraw.Draw(g); [dg.line(p, fill=255, width=int(3+9*k*w_)) for p, w_ in L]; g = np.asarray(g.filter(ImageFilter.GaussianBlur(4*k))).astype(float)/255; heat = (1, .9, .8, .9)[f]
        base = paint(n, n, [(g > .16, '2a1020', 90), (g > .32, '44161e', 130), (g > .5*(1.04-.08*(f % 2)), '641e1a', 160)]); cut(d, L, 3.1*k, 1, heat); licks(d, random.Random(seed+f), main, 5*k, f); base.alpha_composite(im); im = base; d = ImageDraw.Draw(im)
        for x, y, z, t, l, s in sorted(S, key=lambda b: b[1]): slab(d, x, y, z, t, l, s, 0 if s >= 20 else 1+(f in (0, 3)))
        o.append(im)
    return o
def magma(w=80, h=72, oy=50, rx=37):
    """it tears open from the middle, slabs are pushed up, stones fly, then the heart goes dark"""
    q = random.Random(12); L = rift(q, w/2, oy, rx, rx*FLAT, 3); main = L[0][0]; o = []; S = [(s, z, t, l) for s, z, t, l in ((.26, 4, 12, .3), (.4, 5.5, 20, .32), (.55, 7, 30, .34), (.7, 5, 17, .3))]; P = [(q.uniform(-1, 1), q.uniform(.5, 1), q.choice((2, 3, 3, 4)), i) for i in range(9)]
    for f in range(8):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); up = (.15, .75, 1.06, 1, 1, .85, .5, .2)[f]; cut(d, L, (3, 5.5, 5, 4.2, 3.4, 2.6, 1.6, .8)[f], (.35, .8, 1, 1, 1, 1, 1, 1)[f], (1, 1, 1, .9, .74, .5, .3, .1)[f])
        if f < 5: licks(d, random.Random(f), main, (8, 11, 9, 6, 4)[f], f, (.3, .8, 1, 1, 1)[f])
        im = cells(im, disc(w, h, w/2, oy+3, rx, rx*.5)*(.6, 1, 1, .8, .6, .4, .2, 0)[f], ('4a1a20', '8a2c16', 'd8500e'), 7)
        d = ImageDraw.Draw(im)
        for i, (s, z, t, l) in enumerate(S): x, y = main[int(s*(len(main)-1))]; slab(d, x, y-1, z*(.7+.3*min(1, up)), max(3, t*up), l, i+2, (2, 2, 2, 1, 1, 0, 0, 0)[f])
        if f < 6:
            for b, hi, z, i in P: t = (f+.6)/6; slab(d, w/2+b*rx*(.3+.75*t), oy-6-44*hi*4*t*(1-t)*.8+6*t, z, z*1.2, .2, i+30)
        o.append(im)
    return o
def fault(w, h, oy, rx, seed):
    """wide slabs that lightning drives up through the floor, and one bolt along their feet"""
    o = []; S = ((-.66, .36, .7, -.05), (.62, .36, .86, .3), (.0, .5, 1.5, .24)) if rx > 24 else ((-.5, .46, .85, .0), (.28, .56, 1.5, .24))
    for f in range(8):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); up = (.25, .9, 1.06, 1, .94, .66, .36, .16)[f]; X, Y = grid(w, h); base = paint(w, h, [(disc(w, h, w/2, oy, rx*1.05, rx*.42) > .2, '140c20', (80, 130, 150, 150, 140, 120, 80, 40)[f])])
        for i, (a, z, t, l) in enumerate(S): slab(d, w/2+a*rx, oy-(1 if i < 2 else 0), z*rx*.8, max(2, t*rx*up), l, seed+i)
        for i in range(4): slab(d, w/2+(-.9, -.3, .35, .92)[i]*rx, oy+rx*(.2, .3, .28, .18)[i], rx*.11, rx*.12, .1, seed+9+i)
        if f < 6: im = volts(im, [(jag(random.Random(seed+f), w/2-rx*1.05, oy+rx*.12, w/2+rx*1.05, oy+rx*.1, 6, 3), (2.6, 2.6, 2, 1.4, 1, .6)[f])], 1 if f < 4 else .5)
        base.alpha_composite(im); o.append(base)
    return o
# --- lightning -------------------------------------------------------------------------------------------------------------
def volts(im, lines, glow=1.):
    """bolts with a white core, a violet edge and a glow around them in three steps"""
    w, h = im.size; g = Image.new('L', (w*1, h)); d = ImageDraw.Draw(g); [d.line(p, fill=255, width=max(1, round(z*1.6))) for p, z in lines]; b = np.asarray(g.filter(ImageFilter.GaussianBlur(3.2))).astype(float)/255*glow; a = np.zeros((h, w, 4))
    for lim, c, al in ((.05, VOLT[1], 60), (.13, VOLT[1], 110), (.26, VOLT[2], 150)): a[b > lim] = (*rgb(c), al)
    o = im.copy(); o.alpha_composite(Image.fromarray(a.astype('uint8'), 'RGBA')); d = ImageDraw.Draw(o)
    for c, e in ((VOLT[2], 2), (VOLT[3], .7), (VOLT[5], -1)):
        for p, z in lines:
            n = len(p)-1
            for i, (a_, b_) in enumerate(zip(p, p[1:])):
                wd = z*(1.15-.75*(i+.5)/n)+e*min(1, .45+z*.3)
                if wd < .55 and c != VOLT[3]: continue
                d.line((*a_, *b_), fill=ink(c if z > .7 or c != VOLT[5] else VOLT[4]), width=max(1, round(wd)))
    return o
def fork(q, x0, y0, x1, y1, z, step, amp, twigs=2, flat=1.):
    """a bolt with twigs that leave it forward"""
    p = jag(q, x0, y0, x1, y1, step, amp); o = [(p, z)]; n = len(p); l = math.hypot(x1-x0, y1-y0)
    for _ in range(twigs):
        i = q.randrange(max(1, n//4), max(2, n-1)); a = math.atan2(y1-y0, x1-x0)+q.choice((-1, 1))*q.uniform(.45, .95); k = l*q.uniform(.2, .38); o.append((jag(q, *p[i], p[i][0]+k*math.cos(a), p[i][1]+k*math.sin(a)*flat, step*.8, amp*.7), z*.5))
    return o
def spikes(d, q, x, y, r, n, pals, up=1., flat=.5):
    """a burst of long thin points, longer upward: layers from the edge to the heart"""
    A = [(math.tau*(i+q.uniform(-.35, .35))/n, q.choice((.5, .7, .8, 1))*q.uniform(.9, 1.05)) for i in range(n)]
    for c, k, wd in pals:
        for a, l in A:
            s, co = math.sin(a), math.cos(a); ll = r*l*k*(up if s < 0 else 1)*(1 if s < 0 else flat*1.2); tip = (x+ll*co, y+ll*s*(1 if s < 0 else .8)); b = wd*r*.16; d.polygon([(x-b*s, y+b*co*.8), tip, (x+b*s, y-b*co*.8)], fill=ink(c))
        z = r*.22*k; d.ellipse((x-z*1.5, y-z, x+z*1.5, y+z*.9), fill=ink(c))
def strike(w, h, oy, rx, seed, arms, sky=True, under=None):
    """bolts from above that meet in one point, points of light around it, a ring of sparks on the floor and its reflection"""
    o = []
    for f in range(8):
        q = random.Random(seed*17+f); z = (1.6, 2.4, 1.8, 1.3, 1, .7, .5, 0)[f]*(rx/50)**.5; ry = rx*FLAT; im = under[f].copy() if under else Image.new('RGBA', (w, h)); im = cells(im, disc(w, h, w/2, oy+2, rx*(.6, 1, 1, .95, .9, .8, .7, .5)[f], ry*(.6, 1, 1, .95, .9, .8, .7, .5)[f])*(.9, 1.1, 1, .85, .7, .5, .35, .2)[f], (VOLT[0], VOLT[1], VOLT[2]), seed+1); L = []
        if f < 3 and sky: L += fork(q, w/2+q.uniform(-.2, .2)*rx, 1, w/2, oy, z*1.3, rx*.15, rx*.11, 2)
        if f in (1, 2) and sky: s = q.choice((-1, 1)); L += fork(q, w/2, oy, w/2+s*rx*q.uniform(.5, .75), oy-min(oy-3, rx*1.15), z*.9, rx*.14, rx*.1, 2)
        if f < 7:
            for i in range(arms-(f > 4)-(f > 5)):
                a = math.tau*(i+q.uniform(-.22, .22))/arms+f*.7; r = (.45, .95, 1, .98, .96, .92, .9)[f]*q.uniform(.85, 1); s = (0, 0, .05, .2, .36, .48, .62)[f]; L += fork(q, w/2+rx*s*math.cos(a), oy+ry*s*math.sin(a), w/2+rx*r*math.cos(a), oy+ry*r*math.sin(a), z, rx*.12, rx*.06, 1 if f < 5 else 0, FLAT)
        if L: im = volts(im, L, (1, 1, 1, .9, .8, .6, .5)[f])
        d = ImageDraw.Draw(im)
        if f < 4: spikes(d, q, w/2, oy, min(44, rx*(.5, .72, .5, .26)[f]), 15 if rx < 80 else 21, ((VOLT[2], 1, 1), (VOLT[3], .8, .8), (VOLT[4], .6, .7), (VOLT[5], .45, .7)), 1.1)
        for _ in range((8, 16, 14, 10, 8, 6, 4, 3)[f]*arms//6):  # sparks that lie on the ring
            a = q.uniform(0, math.tau); r = q.uniform(.5, .98)*(.5 if f == 0 else 1); x, y = w/2+rx*r*math.cos(a), oy+ry*r*math.sin(a); l = q.uniform(2, rx*.14); d.line((x-l, y, x+l, y), fill=ink(VOLT[3] if f < 5 else VOLT[2])); d.line((x-l*.3, y, x+l*.3, y), fill=ink(VOLT[5] if f < 5 else VOLT[3]))
        o.append(im)
    return o
def stormzone(n, seed, fog=False):
    """a floor full of lightning: violet light on the slabs, bolts that fork from one glowing place to the next, dark curls at the rim"""
    o = []; R = n/2-5; big = 9+n/26; count = (3 if n < 120 else 4 if n < 170 else 6)+fog
    for f in range(4):
        q = random.Random(seed*5+f); im = cells(Image.new('RGBA', (n, n)), disc(n, n, n/2, n/2, R*1.02, R*.9)*(1, .85, 1.1, .9)[f], (VOLT[0], '45158a', '6a1fc0'), seed, 6)
        for discs, s, y in banks(n, seed, big, count, math.tau*f/4, .72): im.alpha_composite(puffs(n, n, discs, CLOUD, 235, s))
        L = []; spots_ = []; m = (3 if n < 120 else 4 if n < 170 else 5)
        for i in range(m): a = math.tau*(i/m+f*.21)+q.uniform(-.25, .25); r = q.uniform(.2, .75); spots_.append((n/2+R*r*math.cos(a), n/2+R*.86*r*math.sin(a)))
        for i, (x, y) in enumerate(spots_):
            tx, ty = spots_[(i+1) % m]
            if i % 2 == f % 2 or n > 170: L += fork(q, x, y, tx, ty, 1.5, 9, 5, 2)
            else: a = q.uniform(0, math.tau); L += fork(q, x, y, x+R*.4*math.cos(a), y+R*.34*math.sin(a), 1, 8, 4, 1)
        im = volts(im, L); d = ImageDraw.Draw(im); [spikes(d, q, x, y, 9+n/40, 11, ((VOLT[2], 1, 1), (VOLT[3], .75, .8), (VOLT[5], .5, .7)), .9) for x, y in spots_[:m-1]]
        o.append(im)
    return o
def thunder():
    """a small cloud in curls above, the strike below it"""
    w, h, oy, rx = 128, 112, 78, 57; o = strike(w, h, oy, rx, 41, 6, False)
    for f in range(5):
        im = o[f]; q = random.Random(900+f)
        if f < 3: o[f] = im = volts(im, fork(q, w/2+q.uniform(-4, 4), 20, w/2, oy, (1.8, 2.8, 1.8)[f], 9, 6, 3))
        k = (.85, 1, .96, .8, .5)[f]; B = [(w/2+x*(1+.05*f), 19+y, r*k, 0) for x, y, r in ((-26, 5, 7), (-15, 2, 10), (-3, -1, 12), (9, 1, 11), (21, 4, 8), (29, 7, 5))]; B += curl(w/2-16, 12, 8*k, -1, 5, .1*f)+curl(w/2+12, 11, 9*k, 1, 6, .1*f); im.alpha_composite(puffs(w, h, B, CLOUD, 245, 77, 0 if f < 3 else .2*(f-2)))
    return o
def bigstorm(w=240, h=168):
    """the storm of the whole party: bolts that fork from the middle to the rim, light on the slabs, curls of cloud that are pushed out"""
    oy, rx = 84, 114; cl = steam(w, h, oy, rx, 71, 9, 15, CLOUD); o = []
    return strike(w, h, oy, rx, 73, 9, False, cl)
# --- fire ------------------------------------------------------------------------------------------------------------------
def fan(d, q, x, y, r, n, pals, low=.5):
    """a fan of fire: long uneven points, most of them upward, short ones along the floor, torn strands between them"""
    A = []
    for i in range(n):
        up = i < n*.68; a = -math.pi*(q.uniform(.06, .94) if up else 0)+(0 if up else math.pi*(i/n-.68)/.32); A.append((a, (q.choice((.5, .62, .75, .9, 1)) if up else low*q.uniform(.7, 1))*q.uniform(.9, 1.08), q.uniform(.6, 1.25), q.uniform(-.2, .2)))
    for t, (c, k, wd) in enumerate(pals):
        for a, l, b, o in A:
            ll = r*l*k; co, si = math.cos(a), math.sin(a)*(1 if a < 0 else FLAT); bx, by = x+r*o*.8, y-r*.04; tip = (bx+ll*co, by+ll*si*1.02); z = r*.1*b*wd; d.polygon([(bx-z*si, by+z*co), (bx+ll*co*.45-z*si*1.1, by+ll*si*.45+z*co*1.1), tip, (bx+ll*co*.4+z*si, by+ll*si*.4-z*co), (bx+z*si, by-z*co)], fill=ink(c))
        z = r*.34*k; d.ellipse((x-z*1.25, y-z*.8, x+z*1.25, y+z*.62), fill=ink(c))
    for a, l, b, o in A[::2]: co, si = math.cos(a), math.sin(a)*(1 if a < 0 else FLAT); d.line((x+r*o*.8+r*l*.35*co, y+r*l*.35*si, x+r*o*.8+r*l*.8*co, y+r*l*.8*si), fill=ink(pals[-2][0]))
SMOKE = ('1a0f1c', '2b1a2a', '402834', '5a3a42', '7a5250', 'a0705e')
def tuft(d, q, x, y, z, hh, hot, lean):
    """one flame that stands on the floor: a broad foot and uneven tips that bend with the draught"""
    T = ((-.75, .5, -.5), (-.2, 1., .3), (.3, .62, .9), (.8, .38, .4)); d.ellipse((x-z*1.5, y-z*.45, x+z*1.5, y+z*.5), fill=ink(LAVA[1] if hot > 2 else LAVA[0]))
    for c, k in ((LAVA[2], 1), (LAVA[3], .76), (LAVA[4], .5), (LAVA[5], .26))[:max(1, hot-1)]:
        P = [(x-z*1.15*k, y+z*.1)]
        for a, t, b in T: m = x+a*z*k; e = hh*t*k; P += [(m-z*.2*k, y-e*.5), (m+(lean+b*.18)*e, y-e), (m+z*.24*k, y-e*.34)]
        P += [(x+z*1.15*k, y+z*.1), (x+z*.5*k, y+z*.36*k), (x-z*.5*k, y+z*.36*k)]; d.polygon(P, fill=ink(c))
def blaze(w=128, h=112, oy=78, rx=55, seed=5, count=8, stones=15, bolts=0):
    """fire that bursts: a fan of spikes with a white heart. It closes to smoke in curls, a few flames of different size stay on the floor and burn down. stones: a wreath that is thrown up. bolts: lightning that shoots out from under it"""
    q0 = random.Random(seed); z_ = rx/55; P = [(math.tau*(i*.618 % 1), q0.uniform(.62, 1), q0.uniform(.4, 1), q0.choice((3, 4, 5, 6))*z_, i) for i in range(stones)]; o = []
    R = [(math.tau*(i+q0.uniform(-.3, .3))/count, q0.uniform(.45, .92), q0.choice((.55, .75, 1, 1.3)), i) for i in range(count)]; C = [(math.tau*(i+.3)/5, q0.uniform(.34, .5), q0.uniform(.8, 1.15), 1 if math.cos(math.tau*(i+.3)/5) > 0 else -1, i) for i in range(5)]
    for f in range(8):
        im = Image.new('RGBA', (w, h)); r = rx*(.62, 1.02, 1.05, .82, .5, 0, 0, 0)[f]; q = random.Random(seed*3+f//2+(f == 3)); g = (.3, .6, .8, .92, 1, 1, 1, 1)[f]
        if bolts and f < 6: q_ = random.Random(seed+f); im = volts(im, sum((fork(q_, w/2+rx*s*math.cos(a), oy+rx*FLAT*s*math.sin(a), w/2+rx*q_.uniform(.88, 1.04)*math.cos(a), oy+rx*FLAT*q_.uniform(.88, 1)*math.sin(a), (1.6, 2.6, 2.3, 1.7, 1.2, .8)[f], rx*.12, rx*.07, 1, FLAT) for i in range(bolts) for a, s in ((math.tau*i/bolts+f*.8+q_.uniform(-.2, .2), (.1, .2, .3, .4, .5, .6)[f]),)), []))
        if 2 < f < 7:
            k = (0, 0, 0, .8, 1, .9, .6, 0)[f]; t = f-3
            for a, c, e, way, i in sorted(C, key=lambda c: math.sin(c[0])): z = rx*.2*e*k; im.alpha_composite(puffs(w, h, [(w/2+rx*(c+.07*t)*math.cos(a)+z*b_, oy+rx*FLAT*c*math.sin(a)-rx*(.06+.11*t), z*e_, 0) for b_, e_ in ((-1, .7), (-.3, 1), (.5, .9), (1.1, .6))]+curl(w/2+rx*(c+.07*t)*math.cos(a), oy+rx*FLAT*c*math.sin(a)-rx*(.2+.11*t), z*1.25, way, seed+i, .25*t, 1.1), SMOKE, (0, 0, 0, 235, 230, 200, 130, 0)[f], seed+i, max(0, f-4)*.2))
        d = ImageDraw.Draw(im)
        if f > 1:
            for a, c, e, i in sorted(R, key=lambda c: math.sin(c[0])):
                life = (0, 0, .8, 1, .95, .75, .5, .28)[f]*(1 if i % 3 or f < 6 else .5)
                if f == 7 and i % 2: continue
                tuft(d, q, w/2+rx*c*math.cos(a), oy+rx*FLAT*c*math.sin(a), max(1.6, rx*.12*e*(.5+.5*life)), rx*.36*e*life*(1+.14*math.sin(f*2.1+i*2)), (0, 0, 5, 5, 5, 4, 3, 2)[f], .28*math.sin(f*1.6+i*1.9))
        if r: fan(d, q, w/2, oy-1, r, int(18+20*z_), [(LAVA[2], 1, 1.3), (LAVA[3], .84, 1.15), (LAVA[4], .62, 1), (LAVA[5], .42, .9)][:4 if f < 4 else 3])
        if f < 7: im = cells(im, disc(w, h, w/2, oy+2, rx, rx*FLAT)*(.8, 1.1, 1, .8, .6, .4, .2)[f], ('4a1a20', '8a2c16', 'd8500e'), 9)
        base = elements.scorch(Image.new('RGBA', (w, h)), w, oy, rx, seed+5, '140a14', (0, 60, 100, 120, 125, 110, 80, 40)[f]); base.alpha_composite(im); im = base; d = ImageDraw.Draw(im)
        if f: elements.sparks(d, seed+1, w, h, oy, rx, f/7, count*2, (LAVA[4], LAVA[3], LAVA[2]), rx*.8)
        for a, r_, hi, z, i in sorted(P, key=lambda s: math.sin(s[0])):
            if f > 5 and i % 3 < f-5: continue
            t = min(1, (f+.5)/5); air = 50*hi*4*t*(1-t)*(f < 5)*(i % 2); e = max(g, .5); slab(d, w/2+rx*r_*e*math.cos(a), oy+rx*FLAT*r_*e*math.sin(a)-air, z, z*1.3, .15*(i % 3-1), i, 2 if f < 4 and i % 2 == 0 and z > 3 else 0)
        o.append(im)
    return o
def firewhirl(w=128, h=136, oy=108, rx=34, top=80):
    """the column of hidden.py; its foot stands in one closed ring of fire"""
    import hidden
    o = []
    for f in range(4):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); X, Y = grid(w, h); n = field(305); a = np.arctan2((Y-oy)/FLAT, X-w/2); p = np.hypot(X-w/2, (Y-oy)/FLAT)/rx; turn = math.tau*f/16
        R = []
        for k in range(16): b = math.tau*k/16+turn; R.append((math.sin(b), b, (.8, 1.25, .95, 1.5)[k % 4]))
        ring = np.abs(p-1+.12*(n(np.cos(a-turn)*3+20, np.sin(a-turn)*3+20)-.5)); base = paint(w, h, [(p < 1.05, '140a14', 130), (ring < .3, LAVA[1], 255), (ring < .22, LAVA[2], 255), (ring < .14, LAVA[3], 255), (ring < .06, LAVA[4], 255)])
        for front in (0, 1):
            for si, b, e in sorted(R):
                if (si > 0) != front: continue
                tuft(d, None, w/2+rx*math.cos(b), oy+rx*FLAT*si, rx*.15, rx*.34*e*(1+.16*math.sin(f*1.57+b*3)), 5, .3)
            if not front:
                col = np.array(hidden.firewhirl(w, h, oy, rx, top)[f]); old = col.copy(); [col.__setitem__((old[..., :3] == np.array(ink(c)[:3])).all(-1), (*ink(e)[:3], 255)) for c, e in zip(elements.FIRE, LAVA)]; col[old[..., 3] == 0] = 0; col[(Y > oy-2) & (np.hypot((X-w/2)/(rx*.46), (Y-oy+2)/(rx*.2)) > 1)] = 0; im.alpha_composite(Image.fromarray(col)); d = ImageDraw.Draw(im)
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
def magnet(w=128, h=112, oy=82, rx=56):
    """violet bands that wind up out of one bright point, rings on the floor, three large rocks that hang in them, are pulled together and fall"""
    o = []; q0 = random.Random(6); S = [(-.68, -.5, 11, 0), (.62, -.58, 11.5, 1), (.12, -1.1, 12.5, 2)]; C = [(math.tau*(i*.618 % 1), q0.uniform(.55, .95), q0.uniform(.1, .9), q0.choice((2.4, 3, 4)), i+5) for i in range(9)]
    for f in range(8):
        im = Image.new('RGBA', (w, h)); g = (.3, .75, 1, 1, .9, .7, .4, .15)[f]; pull = (1, 1, .92, .74, .3, .46, .56, .6)[f]; lift = (.2, .7, 1, .95, .35, .1, 0, 0)[f]; back = []; front = []
        im = cells(im, disc(w, h, w/2, oy+2, rx*g+6, (rx*g+6)*FLAT)*(.8, 1, 1.1, 1.1, 1.2, .8, .5, .2)[f], (VOLT[0], VOLT[1], VOLT[2]), 3)
        if f < 6:
            d = ImageDraw.Draw(im)
            for k, r in enumerate((.3, .56, .84)):  # rings on the floor, each with a gap that turns
                z = rx*r*g; a0 = f*40+k*130; [d.arc((w/2-z, oy-z*.4, w/2+z, oy+z*.4), a0+dd, a0+dd+e, fill=ink(c)) for dd, e, c in ((0, 250, VOLT[2]), (30, 120, VOLT[3]), (60, 40, VOLT[4]))]
            for k in range(2):  # the bands
                P = [(w/2+rx*.92*(s**.8)*g*math.cos(s*7.5+k*math.pi+f*.75), oy-rx*1.12*s*g+rx*.3*(s**.8)*g*math.sin(s*7.5+k*math.pi+f*.75), math.sin(s*7.5+k*math.pi+f*.75), s) for s in np.linspace(0, 1, 46)]
                for a, b in zip(P, P[1:]): (front if a[2] > 0 else back).append((a, b))
        def band(L, d):
            for c, e in ((VOLT[1], 2), (VOLT[3], 0), (VOLT[4], -1.4)):
                for a, b in L:
                    if f > 3 and a[3] > 1.5-f*.25: continue
                    wd = 3.4*(1-.45*a[3])+e
                    if wd > .5: d.line((a[0], a[1], b[0], b[1]), fill=ink(c), width=max(1, round(wd)))
        d = ImageDraw.Draw(im); band(back, d); R = [(oy+rx*FLAT*(.15*(i-1))*pull, w/2+rx*a*pull, oy-rx*.05*(i-1)+rx*b*lift*(.55+.45*pull)+6, z, i) for a, b, z, i in S]
        if f < 6: q = random.Random(f+40); spikes(d, q, w/2, oy, rx*(.24, .3, .36, .42, .72, .36)[f], 13, ((VOLT[2], 1, 1), (VOLT[3], .8, .8), (VOLT[4], .6, .7), (VOLT[5], .45, .7)), 1.2)
        for a, r, b, z, i in C:
            e = r*pull; slab(d, w/2+rx*e*math.cos(a+f*.16), oy+rx*FLAT*e*math.sin(a+f*.16)-rx*b*lift, z, z*1.3, .15, i)
        for _, x, y, z, i in sorted(R): k = (.7, .9, 1, 1, 1, .9, .75, .55)[f]; slab(d, x, y+math.sin(f*1.4+i*2)*1.5*(lift > .5), z*k, z*k*1.75, .22*(i-1), i+3)
        band(front, d); o.append(im)
    return o
def quake(w=240, h=168):
    """the whole floor tears: three long cracks that cross, slabs that are pushed up along them"""
    oy, rx = 88, 114; q = random.Random(9); L = []; S = []
    for k, (dy, sc) in enumerate(((-.3, .84), (.06, 1.), (.5, .78))): r_ = rift(q, w/2+(k-1)*8, oy+dy*rx*FLAT, rx*sc, rx*.34, 3); L += r_; m = r_[0][0]; S += [(m[int(t*(len(m)-1))], z, tall, .3*(1 if t > .5 else -1)*q.uniform(.4, 1), q.uniform(0, 1.2)) for t, z, tall in ((q.uniform(.14, .26), 5, 13), (q.uniform(.32, .44), 7.5, 25), (q.uniform(.5, .62), 9, 33), (q.uniform(.7, .8), 6, 17))]
    P = [(math.tau*(i*.618 % 1), q.uniform(.3, .95), q.uniform(.4, 1), q.choice((2.5, 3, 4, 5)), i) for i in range(22)]; o = []
    for f in range(8):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); cut(d, L, (3, 5.2, 5.4, 4.6, 3.8, 2.8, 1.8, .9)[f], (.4, .8, 1, 1, 1, 1, 1, 1)[f], (1, 1, 1, .9, .74, .5, .3, .1)[f]); im = cells(im, disc(w, h, w/2, oy, rx, rx*.66)*(.5, .9, .95, .8, .6, .4, .2, 0)[f], ('3a1620', '6a2018', 'a83a10'), 11); d = ImageDraw.Draw(im); B = []
        for i, ((x, y), z, tall, lean, late) in enumerate(S): up = float(np.interp(f-late, (-1, 0, 1, 2, 4, 5, 6, 7), (0, .3, 1.05, 1, .95, .7, .4, .2))); B.append((y, x, y, z*(.6+.4*min(1, up)), max(2.5, tall*up), lean, i, (2, 2, 2, 1, 1, 0, 0, 0)[f]))
        for a, r, hi, z, i in P:
            t = min(1, (f+.5)/5.5); x, y = w/2+rx*r*(.6+.4*t)*math.cos(a), oy+rx*FLAT*r*(.6+.4*t)*math.sin(a)
            if f < 7 or i % 2: B.append((y, x, y-44*hi*4*t*(1-t)*(f < 6), z, z*1.3, .1, i+40, 0))
        for y_, *b in sorted(B): slab(d, *b)
        o.append(im)
    return o
def recolour(name, old, new, folder='../effects'):
    a = np.array(Image.open(f'{folder}/{name}.png').convert('RGBA')); b = a.copy()
    for c, e in zip(old, new): b[(a[..., :3] == np.array(ink(c)[:3])).all(-1), :3] = ink(e)[:3]
    return [Image.fromarray(b)]
def lavafall(w=40, h=72):
    """a lump of hot rock with long torn points of fire above it. Its middle is 10 pixels above the lower edge"""
    o = []
    for f in range(4):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); q = random.Random(f+5); cx, cy = w/2, h-11; A = [(dx, l*q.uniform(.85, 1.08), wd) for dx, l, wd in ((-9, 20, 3), (-5.5, 34, 5), (0, 54, 9), (5.5, 38, 5), (9, 24, 3))]
        for c, k, e in ((LAVA[2], 1, 1.3), (LAVA[3], .8, 1), (LAVA[4], .56, .75), (LAVA[5], .3, .5)):
            for dx, l, wd in A: d.polygon([(cx+dx*.9-wd*e, cy+2), (cx+dx-wd*e*.5, cy-l*k*.5), (cx+dx*1.1+math.sin(f*1.57+dx)*1.5, cy-l*k), (cx+dx+wd*e*.5, cy-l*k*.45), (cx+dx*.9+wd*e, cy+2)], fill=ink(c))
        slab(d, cx, cy+6, 8, 15, .1*math.sin(f*1.57), 4, 2); d.line((cx-5, cy+1, cx-1, cy+4, cx+4, cy), fill=ink(LAVA[4])); o.append(im)
    return o
HID = '../../../../Assets/Games/FourMages/Art/Secrets'
JOBS = {'ImpactSteam': lambda: steam(80, 72, 42, 38, 31, 5, 11), 'ImpactSteamBig': lambda: steam(240, 168, 88, 114, 33, 10, 19), **{f'ZoneSteam{i}': (lambda n=n, i=i: steamzone(n, 50+i)) for i, n in enumerate((96, 144, 192), 1)},
    **{f'ZoneMud{i}': (lambda n=n, i=i: mud(n, 80+i)) for i, n in enumerate((96, 144, 192), 1)}, 'ImpactMud': mudhit, 'ZoneMudslide': mudslide, **{f'ZoneMagma{i}': (lambda n=n, i=i: lavazone(n, 20+i)) for i, n in enumerate((96, 144, 192), 1)}, 'ImpactMagma': magma,
    'ImpactFaultline1': lambda: fault(48, 56, 39, 21, 61), 'ImpactFaultline2': lambda: fault(80, 88, 62, 36, 62), **{f'ImpactStorm{i}': (lambda a=a, i=i: strike(*a[:4], 30+i, a[4])) for i, a in enumerate(((48, 48, 34, 20, 4), (80, 72, 50, 35, 5), (128, 112, 78, 56, 7)), 1)},
    'ImpactThunder': thunder, 'ImpactThunderstormBig': bigstorm, **{f'ZoneStorm{i}': (lambda n=n, i=i: stormzone(n, 40+i)) for i, n in enumerate((96, 144, 192), 1)}, 'ZoneFireWhirl2': firewhirl, 'ZoneFireWhirl1': lambda: firewhirl(88, 96, 76, 24, 56), 'FallStone': hail, 'ImpactLodestone': magnet, 'FallLava': lavafall, **{n: (lambda n=n: recolour(n, elements.EARTH+elements.FIRE, ROCK[:5]+LAVA, HID)) for n in ('ZoneSinkhole', 'ImpactVolcano', 'ImpactBuriedEmber', 'ZoneBuriedEmber', 'ImpactRailstone', 'TargetLava')},
    'ImpactEarthquakeBig': quake, **{n: (lambda n=n: recolour(n, elements.FIRE, LAVA)) for n in ('ImpactFirestormBig', 'ImpactMeteorBig', 'ImpactMeteor')},
    **{n: (lambda n=n: recolour(n, ('1a0c22', '2a243c', '3c3650', '57506c', '7c7690', 'a8a0b4'), ('120714', '3a2436', '5b3d50', '7e5a68', 'a77c80', 'd6a59a'))) for n in (f'ImpactEarth{i}{k}' for i in (1, 2, 3) for k in ('', 'b', 'c'))}, 'ImpactBakedClay': blaze, **{f'ImpactFire{i}': (lambda a=a, i=i: blaze(*a[:4], 10+i, a[4], 0)) for i, a in enumerate(((48, 48, 34, 20, 5), (80, 72, 50, 34, 7), (128, 112, 78, 55, 10)), 1)}, 'ImpactBlast': lambda: blaze(seed=21, stones=0, bolts=6),
    'ZoneWhiteFog1': lambda: steamzone(144, 64, count=6), 'ZoneWhiteFog2': lambda: steamzone(192, 65, count=8), **{f'ZoneStormFog{i}': (lambda n=n, i=i: stormzone(n, 44+i, True)) for i, n in enumerate((144, 192, 240), 1)}}
if __name__ == '__main__':
    for name, fn in JOBS.items():
        if len(sys.argv) < 3 or any(name.startswith(k) for k in sys.argv[2:]): strip(fn()).save(f'{sys.argv[1]}/{name}.png')
