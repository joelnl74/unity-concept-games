"""Small and middle spells in the language of the large ones: solid shapes in hard tones, one bright peak, a quick end. Fire, lightning, fire with lightning, storm cloud, magnet stone, geyser, boiling pool, mud.
python elements.py <out folder> [folder of the old ImpactWater pictures]. Impacts have 8 frames and stand on the floor at the pivot, pools that stay have 4 frames and loop."""
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw
import burst
from burst import field, rgb, strip
FIRE = ('3a1018', '7a1f1a', 'c4451c', 'f0852a', 'ffc457', 'fff3c4'); SEA = ('0e1838', '173066', '2453a8', '3f8be0', '8accff', 'eefaff')
BOLT = ('1e1040', '4a2c9c', 'a078f4', 'f6f0ff'); EARTH = ('17111f', '332a3c', '4f4454', '75686e', 'a3948a')
FLAT = .58  # how round the floor looks; the pivot of every impact is at 30 % from below
MUD = ('17101a', '2a1c20', '3c2a28', '4e3830', '6b5142', 'a59484'); ink = lambda c, a=255: (*map(int, rgb(c)), a)
class Frame:
    """tones are painted as masks, so that tongues of the same flame melt into one shape"""
    def __init__(s, w, h, oy): s.w, s.h, s.oy = w, h, oy; s.idx = np.full((h, w), -1); s.y, s.x = np.mgrid[0:h, 0:w]
    def tongue(s, x, y, w, h, bend, layers):
        """a flame or a jet: round foot, belly low, pointed bent tip. layers: (tone, width, height) from outside in"""
        for tone, kw, kh in layers:
            hh = h*kh; t = (y-s.y)/max(hh, 1); ok = (t > -.35*w/max(hh, 1)) & (t < 1); tt = np.clip(t, 0, 1)
            half = w*kw*np.where(t < 0, np.sqrt(np.clip(1-(t*hh/(w*.45+.1))**2, 0, 1)), (1-tt)**.72*(1+.55*np.sin(tt*math.pi)*.7)); mid = x+bend*tt**1.6*h*.5+np.sin(tt*5+x)*.06*w
            m = ok & (np.abs(s.x+.5-mid) < np.maximum(half, .55*(tt < .97))); s.idx[m] = np.maximum(s.idx[m], tone)
    def image(s, pal, al=None):
        im = np.zeros((s.h, s.w, 4))
        for i, c in enumerate(pal): im[s.idx == i] = (*rgb(c), (al or (255,)*len(pal))[i])
        return Image.fromarray(im.astype('uint8'), 'RGBA')
def spots(q, n, inner=0.):
    """places on the floor, spread evenly over a ring or a disc"""
    return [(math.sqrt(q.uniform(inner**2, 1)), math.tau*(i+q.uniform(-.3, .3))/n, q.uniform(.72, 1.15), q.uniform(-.5, .5)) for i in range(n)]
def sparks(d, q_, w, h, oy, rx, t, n, pal, rise):
    q = random.Random(q_)
    for _ in range(n):
        a = q.uniform(0, math.tau); r = q.uniform(.3, 1.05); up = q.uniform(.4, 1)*rise; late = q.uniform(0, .25); g = (t-late)/.75
        if not 0 < g < 1: continue
        x = w/2+rx*r*math.cos(a)*(.5+.6*g); y = oy+rx*FLAT*r*math.sin(a)*(.5+.6*g)-up*math.sin(g*math.pi*.62); c = pal[0] if g < .45 else pal[1] if g < .75 else pal[2]; z = 1 if g > .5 or w < 60 else 2
        d.rectangle((int(x), int(y), int(x)+z-1, int(y)+z-1+(g < .4)), fill=ink(c))
def scorch(im, w, oy, rx, seed, col, al):
    n = field(seed); y, x = np.mgrid[0:im.height, 0:w]; u, v = (x-w/2+.5)/rx, (y-oy+.5)/(rx*FLAT); r = np.hypot(u, v)+.5*(n(u*4+20, v*5+20)-.5); o = np.zeros((im.height, w, 4)); o[r < .8] = (*rgb(col), al); base = Image.fromarray(o.astype('uint8'), 'RGBA'); base.alpha_composite(im); return base
L6 = ((0, 1.25, 1.1), (1, 1.08, 1), (2, .88, .86), (3, .66, .66), (4, .44, .46), (5, .24, .28))
def flame(w, h, oy, rx, seed, count):
    """a burst of fire: white heart, then one closed blaze, that opens in the middle and breaks up into single tongues"""
    q = random.Random(seed); rim = spots(q, count, .82); mid = [(0, 0, 1.3, .1), (.42, 2.6, 1, -.3), (.42, .5, 1, .35), (.3, 1.57, .8, 0)]; gap = q.uniform(0, 6); o = []; tall = min(rx*.8, oy*.6)
    for f in range(8):
        t = f/7; F = Frame(w, h, oy); r_ = (.3, .66, .88, .97, 1, 1, .98, .96)[f]; up = (.45, 1, 1.08, .88, .66, .44, .27, .14)[f]; fat = (.9, 1.15, 1.05, .92, .74, .56, .4, .28)[f]; hot = (6, 6, 5, 5, 4, 4, 3, 2)[f]
        for r, a, k, b in sorted(rim+(mid if f < 3 else []), key=lambda s: math.sin(s[1])*s[0]):
            inside = r < .8; z = k*(1.04 if inside else 1); g = (f*.9+a*3) % 1
            if f > 3 and not inside and .5+.5*math.sin(a*3+gap)*.8+.1*math.sin(a*11) < (f-3)*.19: continue
            if f > 3: k *= .75+.5*abs(math.sin(a*2.3+gap)); z = k
            F.tongue(w/2+rx*.86*r_*r*math.cos(a), oy+rx*.58*r_*r*math.sin(a), (rx*(.26 if inside else .135)*fat+1)*k, tall*up*z*(.62+.42*g), -.45*math.cos(a)+1.1*b+.4*math.sin(f*1.7+a*5), L6[:hot])
        im = F.image(FIRE)
        if f == 0: d = ImageDraw.Draw(im); [star(d, w/2, oy-rx*.14, rx*k_*.66, rx*k_*.5, c_, random.Random(seed), 9) for k_, c_ in ((1.12, FIRE[2]), (.98, FIRE[3]), (.82, FIRE[4]), (.62, FIRE[5]))]
        if f > 2: im = scorch(im, w, oy, rx, seed+5, '120a14', (0, 0, 0, 120, 120, 100, 70, 35)[f])
        if f: sparks(ImageDraw.Draw(im), seed+f//8, w, h, oy, rx, t, count*2, (FIRE[4], FIRE[3], FIRE[2]), tall*1.1)
        o.append(im)
    return o
def zigzag(q, x0, y0, x1, y1, step, jag):
    """a bolt: straight pieces with sharp turns to alternate sides"""
    n = max(3, int(math.hypot(x1-x0, y1-y0)/step)); p = [(x0, y0)]; s = q.choice((-1, 1)); l = math.hypot(x1-x0, y1-y0) or 1; nx, ny = -(y1-y0)/l, (x1-x0)/l
    for i in range(1, n): k = (i+q.uniform(-.25, .25))/n; j = s*jag*q.uniform(.55, 1); s = -s; p.append((x0+(x1-x0)*k+nx*j, y0+(y1-y0)*k+ny*j))
    return p+[(x1, y1)]
def bolt(d, p, z, taper=True):
    """taper: thinner to its end; otherwise it comes out of a point and grows"""
    n = len(p)-1
    for c, e in ((BOLT[0], 4), (BOLT[1], 2), (BOLT[2], 0), (BOLT[3], -2)):
        for i, (a, b) in enumerate(zip(p, p[1:])):
            wd = round(z*(1.1-.95*(i+.5)/n if taper else min(1.15, .3+1.1*i/n))+e*(.8 if z < 3 else 1))
            if wd < 1 and c != BOLT[3]: continue
            wd = max(1, wd); d.line((*a, *b), fill=ink(c), width=wd)
            if wd > 2: d.ellipse((b[0]-wd/2+.5, b[1]-wd/2+.5, b[0]+wd/2-.5, b[1]+wd/2-.5), fill=ink(c))
def star(d, x, y, rx, ry, c, q, n=9):
    p = []
    for i in range(n*2): a = math.tau*i/(n*2)+.2; k = 1 if i % 2 == 0 else .46; k *= q.uniform(.85, 1.1); p.append((x+rx*k*math.cos(a), y+ry*k*math.sin(a)))
    d.polygon(p, fill=ink(c))
def lightning(w, h, oy, rx, seed, arms, over=None):
    """one bolt from above that forks over the floor: at its peak in the second frame, gone after the fifth"""
    o = []
    for f in range(8):
        q = random.Random(seed*31+f); im = over[f].copy() if over else Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); z = max(1, rx/21)*(1, 1.5, 1.1, .8, .55, .3, .2, 0)[f]; ry = rx*FLAT
        if f < 2:
            p = zigzag(q, w/2+q.uniform(-.25, .25)*rx, 2, w/2, oy, oy/6.5, rx*.17); bolt(d, p, z*1.25, False)
            b = 1 if p[2][0] > w/2 else -1
            for i in (2,): a = p[min(i, len(p)-1)]; bolt(d, zigzag(q, *a, a[0]+b*rx*q.uniform(.25, .4), a[1]+rx*.22, rx*.16, rx*.06), z*.5)
        if f < 7:
            for i in range((arms, arms, arms, arms-1, arms-1, arms-2, 0)[f]):
                a = math.tau*(i+q.uniform(-.2, .2))/arms+f*.9; r = (.5, 1, 1, .98, .95, .9, .8)[f]*q.uniform(.86, 1); s = (0, 0, .1, .26, .36, .44, .6)[f]; c_, s_ = math.cos(a), math.sin(a); p = zigzag(q, w/2+rx*s*c_, oy+ry*s*s_, w/2+rx*r*c_, oy+ry*r*s_, rx*.27, rx*.1); bolt(d, p, z)
                if f in (1, 2) and rx > 26 and i % 2: k = p[len(p)//2]; b = a+q.choice((-.6, .6)); bolt(d, zigzag(q, *k, k[0]+rx*.34*math.cos(b), k[1]+ry*.34*math.sin(b), rx*.2, rx*.07), z*.6)
        k = (.36, .5, .3, 0 if over else .14, 0, 0, 0, 0)[f]*rx
        if k: star(d, w/2, oy, k*1.35, k*.95, BOLT[1], q); star(d, w/2, oy, k*1.05, k*.74, BOLT[2], q); star(d, w/2, oy, k*.72, k*.5, BOLT[3], q)
        if 2 < f < 8:  # short sparks that creep over the slabs
            for _ in range((0, 0, 0, 4, 6, 5, 3, 2)[f]*arms//5): a = q.uniform(0, math.tau); r = q.uniform(.4, .85); b = a+q.uniform(-.5, .5); x, y = w/2+rx*r*math.cos(a), oy+ry*r*math.sin(a); l = q.uniform(.1, .2)*rx*(1 if f < 6 else .6); d.line((x, y, x+l*math.cos(b), y+l*FLAT*math.sin(b)), fill=ink(BOLT[2] if f < 6 else BOLT[1]), width=1)
        o.append(scorch(im, w, oy, rx*.8, seed+3, '1c1038', (0, 0, 90, 130, 130, 110, 80, 40)[f]) if not over else im)
    return o
def blast():
    """fire and lightning together: the blaze with a violet rim, bolts that shoot out of it in the first frames"""
    o = []
    for im in flame(128, 112, 78, 54, 21, 21):
        a = np.array(im); m = (a[..., :3] == np.array(ink(FIRE[0])[:3])).all(-1); a[m] = ink('3b1f78'); m = (a[..., :3] == np.array(ink(FIRE[1])[:3])).all(-1); a[m] = ink('7c2350'); o.append(Image.fromarray(a, 'RGBA'))
    return lightning(128, 112, 78, 56, 23, 6, over=o)
def rock(d, x, y, z, q, k=0):
    p = [(x-z, y+z*.1), (x-z*.6, y-z*.7), (x+z*.1, y-z), (x+z*.8, y-z*.45), (x+z, y+z*.25), (x+z*.3, y+z*.75), (x-z*.6, y+z*.65)]; p = [(a+q.uniform(-.14, .14)*z, b+q.uniform(-.14, .14)*z) for a, b in p]
    d.polygon(p, fill=ink(EARTH[2]), outline=ink(EARTH[0])); c = (x+z*.05, y-z*.1); d.polygon([p[1], p[2], c, p[0]], fill=ink(EARTH[3+k])); d.polygon([p[2], p[3], c], fill=ink(EARTH[3])); d.polygon([p[4], p[5], c], fill=ink(EARTH[1])); d.line((p[1], p[2]), fill=ink(EARTH[4]))
def magnet():
    """stones are dragged to the middle on violet threads, crash into one heap with a flash and fall apart"""
    w, h, oy, rx = 128, 112, 78, 56; q0 = random.Random(5); st = [(math.tau*(i+q0.uniform(-.25, .25))/11, q0.uniform(.8, 1), q0.choice((4, 5, 6, 7)), i) for i in range(11)]; o = []
    for f in range(8):
        im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); q = random.Random(f+70); r_ = (1, .8, .55, .28, .2, .36, .46, .5)[f]; lift = (2, 7, 11, 9, 0, 9, 1, 0)[f]
        if f < 4:
            for a, r, z, i in st:
                e = r_*r; b = min(1.05, e+.5); d.line([(w/2+rx*k*math.cos(a-(k-e)*.5), oy+rx*FLAT*k*math.sin(a-(k-e)*.5)) for k in np.linspace(e, b, 6)], fill=ink(BOLT[1]), width=3); d.line([(w/2+rx*k*math.cos(a-(k-e)*.5), oy+rx*FLAT*k*math.sin(a-(k-e)*.5)) for k in np.linspace(e, (e+b)/2, 4)], fill=ink(BOLT[2]), width=1)
            k = (5, 7, 9, 13)[f]; star(d, w/2, oy, k*1.7, k*1.2, BOLT[1], q, 7); star(d, w/2, oy, k*1.1, k*.8, BOLT[2], q, 7); star(d, w/2, oy, k*.6, k*.45, BOLT[3], q, 7)
        if f in (4, 5):
            k = (38, 24)[f-4]; star(d, w/2, oy-4, k*1.3, k*.9, BOLT[1], q, 10); star(d, w/2, oy-4, k, k*.68, BOLT[2], q, 10)
            if f == 4: star(d, w/2, oy-4, k*.7, k*.48, BOLT[3], q, 10)
        for a, r, z, i in sorted(st, key=lambda s: math.sin(s[0])):
            if f == 7 and i % 2: continue
            z_ = z*(1 if f < 6 else .8 if f == 6 else .6); rock(d, w/2+rx*r_*r*math.cos(a), oy+rx*FLAT*r_*r*math.sin(a)-lift*(.6+.4*(i % 3)), z_, random.Random(i), f in (3, 4, 5))
        if f in (1, 2, 3):
            for i in range(3): a = st[(i*4+f) % 11][0]; e = r_*.9; bolt(d, zigzag(q, w/2, oy, w/2+rx*e*math.cos(a), oy+rx*FLAT*e*math.sin(a), 10, 4), 1.4)
        o.append(im)
    return o
J6 = ((0, 1.25, 1.03), (1, 1.05, 1), (2, .86, .93), (3, .64, .86), (4, .4, .8), (5, .2, .74))
MIST = ('7f97c2', 'aec4e4', 'e2eefa')
def mist(im, x, y, z, seed, al):
    """loose steam: a lump with torn edges in three flat tones, light on top"""
    if z < 2: return
    n = field(seed); Y, X = np.mgrid[0:im.height, 0:im.width]; u, v = (X-x+.5)/z, (Y-y+.5)/(z*.8); m = n(X/z*2.1+20, Y/z*2.4+20); curl = .5+.5*np.sin(np.hypot(u+.25, v-.1)*7-np.arctan2(v, u)+m*3); e = np.hypot(u, v)+.5*(m-.5)+.35*(curl < .3)+.25*np.clip(v, 0, 1); o = np.zeros((im.height, im.width, 4)); l = -v*.45+curl*.35+m*.35
    for lim, c in ((-9, MIST[0]), (.3, MIST[1]), (.62, MIST[2])): o[(e < .9) & (l > lim)] = (*rgb(c), al)
    im.alpha_composite(Image.fromarray(o.astype('uint8'), 'RGBA'))
def column(im, x, y, h, w, seed, f):
    """a standing jet: streaks run up through it, its head opens and the water falls back on both sides"""
    if h < 3: return
    n = field(seed); Y, X = np.mgrid[0:im.height, 0:im.width]; t = (y-Y)/h; half = w*(1+.5*np.clip(.12-t, 0, 1)/.12+1.1*np.clip((t-.66)/.34, 0, 1)**1.6)*(1+.3*(n(Y*.16+20, np.full_like(Y, f*1.7+20.))-.5)); q = (X+.5-x)/half; rag = .93+.14*(n(X*.35+20, np.full_like(X, f*2.3+40.))-.3); ok = (t > -.04) & (t < rag) & (np.abs(q) < 1)
    g = n(q*2.2+20, Y*.055+f*1.3+20); i = np.where(g > .58, 4, np.where(g > .42, 3, 2)); i = np.where(np.abs(q) < .28+.25*(g-.5), 5, i); i = np.where(q > .62, 2, i); i = np.where(np.abs(q) > .86, 1, i); o = np.zeros((im.height, im.width, 4))
    for k, c in enumerate(SEA): o[ok & (i == k)] = (*rgb(c), 255)
    im.alpha_composite(Image.fromarray(o.astype('uint8'), 'RGBA')); d = ImageDraw.Draw(im); r_ = random.Random(seed*7+f)
    for sgn in (-1, 1):  # water that falls back from the head
        for j in range(2 if (seed+f+sgn) % 3 else 1):
            a = w*(1.7+1.1*j)*r_.uniform(.85, 1.15); top = y-h*r_.uniform(.84, .95); low = y-h*(.62-.16*j)*r_.uniform(.8, 1.1); pts = [(x+sgn*(w+(a-w)*k**.6), top+(low-top)*k**1.8-h*.05*math.sin(k*3.1)) for k in np.linspace(0, 1, 7)]; d.line(pts, fill=ink(SEA[3]), width=2 if w > 4 else 1); d.line(pts[:4], fill=ink(SEA[4]), width=1)
def geyser():
    """water breaks out of the floor: one tall jet and four small ones, heads that open and fall back, loose steam, rings at each foot"""
    w, h, oy, rx = 128, 144, 101, 56; J = ((0, -.05, 84, 9, 0), (-.62, -.42, 44, 5.4, .6), (.6, -.5, 60, 6, 1), (-.48, .62, 28, 4.6, 1.1), (.55, .58, 40, 5.2, .5)); o = []; n = field(91)
    for f in range(8):
        im = Image.new('RGBA', (w, h)); F = Frame(w, h, oy); r_ = (.5, .8, .95, 1, 1, 1, 1, 1)[f]; u, v = (F.x-w/2+.5)/rx, (F.y-oy+.5)/(rx*FLAT); e = np.hypot(u, v)+.28*(n(u*3+20, v*3.6+20)-.5); wet = (e < r_*.92) & (np.hypot(u, v) < 1) & (n(u*6+40, v*9+40) > max(0, f-4)*.17); F.idx[wet] = 1; F.idx[wet & (e > r_*.92-.05)] = 2; F.idx[wet & (n(u*3+60+f*.1, v*8+60) > .66)] = 2; im = F.image(SEA, (255, 185, 220, 255, 255, 255)); d = ImageDraw.Draw(im)
        up = []
        for jx, jy, jh, jw, late in J:
            t = f-late; k = 0 if t < -.5 else float(np.interp(t, (-.5, 0, 1, 2, 3, 4, 5, 6), (.05, .45, 1, .97, .8, .5, .18, 0))); up.append(k); x, y = w/2+jx*rx, oy+jy*rx*FLAT
            for j in range(2): z = jw*(1.7+1.2*j)+((f*1.9+j*2) % 4); d.ellipse((x-z, y-z*FLAT, x+z, y+z*FLAT), outline=ink(SEA[3 if f < 6 else 2]))
        for (jx, jy, jh, jw, late), k in sorted(zip(J, up), key=lambda s: s[0][1]):
            x, y = w/2+jx*rx, oy+jy*rx*FLAT; i = int(jh); head = y-jh*k; s_ = max(0, f-1-late)
            if f and s_ < 5.5: mist(im, x+1.5*s_, y-jh*max(k, .55)*.97-s_*1.4, jw*(1.6+.28*s_)*(1 if f < 5 else 1.25-.25*(f-4)), i, (0, 150, 175, 165, 140, 105, 70, 36)[f])
            column(im, x, y, jh*k, jw*(1 if k > .4 else 1.2), i, f); d = ImageDraw.Draw(im)
            if k > .05: z = jw*1.5; d.arc((x-z, y-z*.45, x+z, y+z*.6), 0, 180, fill=ink(SEA[5])); d.arc((x-z-1, y-z*.45, x+z+1, y+z*.6+1), 10, 170, fill=ink(SEA[4]))
            q = random.Random(i)
            for _ in range(7):
                a, b, c = q.uniform(-1, 1), q.uniform(.3, 1), q.uniform(.5, 3.5); g = (f-c-late*.5)/3
                if 0 < g < 1: px, py = x+a*(jw*2+10*g), y-jh*b*(1-g*g); d.rectangle((int(px), int(py), int(px)+(b > .6), int(py)+1), fill=ink(SEA[4]))
        o.append(im)
    return o
def cloudburst():
    """a low storm bank in flat tones that rolls outward, lightning inside it, one strike from above"""
    w, h, oy, rx = 128, 112, 78, 57; n, m = field(171), field(172); F = Frame(w, h, oy); u, v = (F.x-w/2+.5)/rx, (F.y-oy+.5)/(rx*FLAT); r = np.hypot(u, v); o = []
    q = random.Random(8); puffs = [(.74*c*math.cos(a), .74*c*math.sin(a), q.uniform(.2, .44)) for c, a, k, b in spots(q, 8, .8)+spots(q, 3, .1)]
    for f in range(8):
        t = f/7; g = (.5, .8, .95, 1, 1.03, 1.05, 1.07, 1.08)[f]; im = np.zeros((h, w, 4)); z = np.full((h, w), -1.)
        for i, (px, py, pr) in enumerate(puffs):  # each puff is lit from above, its foot is flat and dark
            pr = .92*pr*(.7, 1.1, 1.15, 1.08, .98, .84, .64, .4)[f]; du, dv = u-px*g, (v-py*g+pr*.5)/(1.35 if f < 6 else .9); dv = np.where(dv > 0, dv*1.9, dv); e = np.hypot(du, dv)/pr+.7*(n(u*5+20+i, v*6+20-f*.12)-.5); z = np.where(e < 1, np.maximum(z, .55-dv/pr*.38-e*.2+.1*m(u*4+20, v*5+20)), z)
        z[(n(u*8+50, v*10+50) < (t-.5)*1.2)] = -1; z[r > 1.02] = -1; s = r*0
        for lim, c, al in ((-.5, '13112a', 215), (.34, '241f42', 232), (.54, '3a3563', 242), (.72, '59528c', 248), (.92, '8982b4', 252)): im[(z > lim) & (s < 1) & (r < 1)] = (*rgb(c), al)
        o.append(Image.fromarray(im.astype('uint8'), 'RGBA'))
    o = lightning(w, h, oy, rx*.94, 41, 5, over=o)
    for f in range(5):  # the cloud above, in front of the root of the bolt
        im = np.zeros((h, w, 4)); z = np.full((h, w), -1.); k = (.85, 1, .9, .7, .4)[f]
        for i, (px, py, pr) in enumerate(((-15, 1, 11), (15, 2, 10), (-6, -3, 14), (7, -1, 13), (-26, 5, 7), (25, 5, 7))): du, dv = (F.x-w/2-px*(1+.06*f))/pr, (F.y-17-py)/pr; dv = np.where(dv > 0, dv*1.7, dv); e = np.hypot(du, dv)/k+.5*(n(F.x/7+20+i, F.y/7+20)-.5); z = np.where(e < 1, np.maximum(z, .5-dv*.45-e*.15), z)
        for lim, c in ((-.9, '13112a'), (.34, '241f42'), (.5, '3a3563'), (.68, '59528c'), (.9, '8982b4')): im[z > lim] = (*rgb(c), 245)
        o[f].alpha_composite(Image.fromarray(im.astype('uint8'), 'RGBA'))
    return o
def pond(n, seed):
    """outline of a pool: the same for all its frames"""
    y, x = np.mgrid[0:n, 0:n]; R = n/2-4; u, v = (x-n/2+.5)/R, (y-n/2+.5)/(R*.84); k = field(seed); a = np.arctan2(v, u); r = np.hypot(u, v); edge = .9+.2*(k(np.cos(a)*1.7+20, np.sin(a)*1.7+20)-.5)+.1*(k(np.cos(a)*5+40, np.sin(a)*5+40)-.5); return x, y, u, v, r/edge, r
WARM = ('0c1530', '132a5c', '1c4282', '3577c0', '7cbcf0', 'e4f6ff')
def boil(n, seed):
    """hot water on the floor: dark and calm, pale streaks that circle, bubbles that swell, burst and leave a ring, a little steam"""
    x, y, u, v, e, r = pond(n, seed); k = field(seed+1); q = random.Random(seed); R = n/2-4; o = []; pop = []
    for _ in range(4000):
        a, c, z = q.uniform(0, math.tau), .8*math.sqrt(q.random()), q.choice((3, 4, 5, 6))*(1 if n > 100 else .8); b = (n/2+R*c*math.cos(a), n/2+R*.84*c*math.sin(a), z, q.randrange(4))
        if len(pop) < n*n//1900 and all(math.hypot(b[0]-p[0], (b[1]-p[1])*1.3) > 19 for p in pop): pop.append(b)
    hot = [(n/2+R*c*math.cos(a), n/2+R*.84*c*math.sin(a), q.uniform(.8, 1.25), i) for i, (c, a) in enumerate([(.12, 1)]*(n > 100)+[(.6 if n > 100 else .42, .5+math.tau*i/(n//28)+q.uniform(-.2, .2)) for i in range(n//28)])]; pop = [b for b in pop if all(math.hypot(b[0]-x_, b[1]-y_) > 14 for x_, y_, *_ in hot)]; fog = burst.steamzone(n, seed+7)
    for f in range(4):
        w_ = math.tau*f/4; bx, by = .1*math.cos(w_), .1*math.sin(w_); z = k(u*4+20+bx*3+1.6*k(u*3+50, v*3+50), v*8+20+by*4); i = np.full((n, n), -1); i[e < 1] = 1; i[(e < 1) & (z > .6)] = 2; i[(e < .93) & (np.abs(z-.7) < .018)] = 3; i[(e < .99) & (e > .93) & (v < .2)] = 0; i[(e < 1) & (e > .96)] = 3; i[(e < 1) & (e > .96) & (v > .1) & (k(u*5+70, v*5+70) > .42)] = 4; i[(e >= 1) & (e < 1.045)] = 0
        im = np.zeros((n, n, 4))
        for j, c in enumerate(WARM): im[i == j] = (*rgb(c), (190, 225, 235, 255, 255, 255)[j])
        p = Image.fromarray(im.astype('uint8'), 'RGBA'); d = ImageDraw.Draw(p)
        for cx, cy, z, s in sorted(pop, key=lambda b: b[1]):
            g = (f+s) % 4; cx, cy = int(cx), int(cy)
            if g == 3: d.ellipse((cx-z-2, cy-z*.5-1, cx+z+2, cy+z*.5+1), outline=ink(WARM[4])); d.point(((cx-z, cy-z-2), (cx+z, cy-z-1), (cx, cy-z-4)), fill=ink(WARM[5])); continue
            z = z*(.45, .75, 1)[g]; d.ellipse((cx-z-1, cy-z*.9-1, cx+z+1, cy+z*.5+1), fill=ink(WARM[1])); d.ellipse((cx-z, cy-z*.9, cx+z, cy+z*.45), fill=ink(WARM[3])); d.arc((cx-z, cy-z*.9, cx+z, cy+z*.45), 170, 300, fill=ink(WARM[5])); d.rectangle((cx-z*.45, cy-z*.45, cx-z*.45+(z > 3), cy-z*.45+(z > 4)), fill=ink(WARM[5]))
        for cx, cy, k_, s in sorted(hot, key=lambda b: b[1]):  # water that seethes: a pale foot, a heap of bubbles, every second frame a spurt
            g = (f+s) % 4; z = (11, 13, 12, 10)[g]*k_; q2 = random.Random(s*9+g); d.ellipse((cx-z*1.25, cy-z*.62, cx+z*1.25, cy+z*.7), outline=ink(WARM[3])); d.ellipse((cx-z, cy-z*.5, cx+z, cy+z*.55), fill=ink(WARM[3]))
            for j in range(8): a = math.tau*j/8+g; e_ = z*q2.uniform(.5, .95); x_, y_ = int(cx+e_*math.cos(a)), int(cy+e_*.55*math.sin(a)); m_ = q2.choice((1, 2, 2, 3)); d.ellipse((x_-m_, y_-m_, x_+m_, y_+m_-(m_ > 1)), fill=ink(WARM[4]), outline=ink(WARM[2]) if m_ > 1 else None); d.point((x_-(m_ > 1), y_-(m_ > 1)), fill=ink(WARM[5]))
            for dx, dy, big, ph in ((-.5, .05, 5, 0), (.45, .12, 4.4, 2), (.02, -.2, 5.6, 1)):  # three domes, each a beat later
                h_ = (g+ph) % 4; x_, y_, m_ = cx+dx*z, cy+dy*z, big*k_*(.5, .8, 1.05, 1.1)[h_]
                if h_ == 3: d.arc((x_-m_, y_-m_*.5, x_+m_, y_+m_*.5), 0, 360, fill=ink(WARM[5])); [d.rectangle((int(x_+a_*m_), int(y_-b_*m_), int(x_+a_*m_)+(b_ > 1.2), int(y_-b_*m_)+1), fill=ink(WARM[5])) for a_, b_ in ((-1, 1), (-.3, 1.7), (.5, 1.3), (1.1, .8))]; continue
                d.ellipse((x_-m_-1, y_-m_*1.1-1, x_+m_+1, y_+m_*.55+1), fill=ink(WARM[1])); d.ellipse((x_-m_, y_-m_*1.1, x_+m_, y_+m_*.55), fill=ink(WARM[4])); d.chord((x_-m_, y_-m_*.7, x_+m_, y_+m_*.55), 10, 170, fill=ink(WARM[3])); d.rectangle((int(x_-m_*.45), int(y_-m_*.65), int(x_-m_*.45)+(m_ > 3), int(y_-m_*.65)+(m_ > 4)), fill=ink(WARM[5]))
        fg = np.array(fog[f]).astype(float); fg[..., 3] *= .5*(e < .97); p.alpha_composite(Image.fromarray(fg.astype('uint8'), 'RGBA')); o.append(p)
    return o
def mud(n, seed):
    """wet earth: flat folds around the middle, a few glossy edges, slow bubbles, splashes beside the rim"""
    x, y, u, v, e, r = pond(n, seed); e = e*(1+.09*(field(seed+9)(np.cos(np.arctan2(v, u))*3.5+20, np.sin(np.arctan2(v, u))*3.5+20)-.5)*2); k, m = field(seed+1), field(seed+2); q = random.Random(seed); R = n/2-4; o = []
    for j in range(n//13):  # splashes: lobes that hang on the rim and drops that flew further
        a = math.tau*(j+q.uniform(-.35, .35))/(n//13); z = q.uniform(.05, .11)*R; c = q.uniform(.84, .93); far = q.uniform(.98, 1.04)
        for c_, z_ in ((c, z), (far, z*.34)): bx, by = n/2+R*c_*math.cos(a), n/2+R*.84*c_*math.sin(a); e = np.minimum(e, .9+.1*np.hypot(x-bx, (y-by)*1.35)/z_)
    pop = [(n/2+R*c*math.cos(a), n/2+R*.84*c*math.sin(a), z, s) for a, c, z, s in ((math.tau*(i*.618), .74*math.sqrt((i+.5)/(n//16)), q.choice((3, 4, 5)), i % 4) for i in range(n//16))]
    sz = (n/96)**.6; big = [(n/2+R*c*math.cos(a), n/2+R*.84*c*math.sin(a), z*(n/144)**.4, i) for i, (c, a, z) in enumerate(((.18, 2, 9), (.58, .6, 10), (.6, 2.7, 8), (.62, 4.3, 7), (.64, 5.5, 8), (.52, 1.7, 7))[:2 if n < 100 else 4 if n < 150 else 5])]; pop = pop[::3]; film = field(seed+4)
    for f in range(4):
        w_ = math.tau*f/4; z = k(u*1.7*sz+20+1.1*m(u*1.6*sz+50, v*2.2*sz+50)+.13*math.cos(w_), v*3.4*sz+20+.8*m(u*1.6*sz+80, v*2*sz+80)+.13*math.sin(w_)); i = np.full((n, n), -1); i[e < 1] = 2; i[(e < 1) & (z < .4)] = 1; i[(e < 1) & (z > .6)] = 3
        up = np.roll(z, 1, 0); i[(e < .93) & (z > .6) & (up <= .6)] = 4; i[(e < .93) & (z > .6) & (up <= .6) & (m(u*4*sz+10, v*4*sz+10) > .55)] = 5; i[(e < 1) & (e > .93)] = 1; i[(e < 1) & (e > .965)] = 0; i[(e < .93) & (e > .9) & (v > .2) & (m(u*4+30, v*4+30) > .45)] = 4
        g = film(u*2.1*sz+20, v*4.2*sz+20); wet = (e < .9) & (g > .64); gl = m(u*3.4*sz+70+.3*math.cos(w_), v*6*sz+70); ripple = .5+.5*np.sin(v*21*sz+film(u*3+50, v*3+50)*9+w_); im = np.zeros((n, n, 4))
        for j, c in enumerate(MUD): im[i == j] = (*rgb(c), 255 if j else 220)
        for m_, c in ((wet, '251d2c'), (wet & (g > .665), '2f2a40'), (wet & (g > .665) & (ripple > .88) & (gl > .44), '454866'), (wet & (g > .68) & (ripple > .965) & (gl > .56), '7f8bb4'), (wet & (g < .655) & (np.roll(g, -1, 0) > g), MUD[4])): im[m_] = (*rgb(c), 255)
        p = Image.fromarray(im.astype('uint8'), 'RGBA'); d = ImageDraw.Draw(p)
        for cx, cy, z, s in pop:
            g = (f+s) % 4; cx, cy = int(cx), int(cy)
            if g == 3: d.ellipse((cx-z, cy-z*.5, cx+z, cy+z*.5), outline=ink(MUD[4]), fill=ink(MUD[0])); continue
            z = z*(.5, .8, 1)[g]; d.ellipse((cx-z-1, cy-z*.9-1, cx+z+1, cy+z*.6+1), fill=ink(MUD[0])); d.ellipse((cx-z, cy-z*.9, cx+z, cy+z*.5), fill=ink(MUD[3])); d.arc((cx-z, cy-z*.9, cx+z, cy+z*.5), 180, 290, fill=ink(MUD[5]))
        for cx, cy, z, s in sorted(big, key=lambda b: b[1]):  # swells, stands, bursts, closes
            g = (f+s) % 4; cx, cy = int(cx), int(cy)
            if g == 3: d.ellipse((cx-z-2, cy-z*.5-1, cx+z+2, cy+z*.5+2), fill=ink(MUD[3]), outline=ink(MUD[1])); d.ellipse((cx-z*.7, cy-z*.35, cx+z*.7, cy+z*.3), fill=ink(MUD[1])); d.arc((cx-z-1, cy-z*.5, cx+z+1, cy+z*.5+1), 30, 120, fill=ink(MUD[5])); [d.rectangle((int(cx+a*z), int(cy-b*z), int(cx+a*z)+1, int(cy-b*z)+1), fill=ink(MUD[3])) for a, b in ((-.9, 1), (.2, 1.4), (1, .8))]; continue
            z = z*(.55, .8, 1)[g]; d.ellipse((cx-z-2, cy-z*.45, cx+z+2, cy+z*.55+2), fill=ink(MUD[1])); d.pieslice((cx-z, cy-z*.95, cx+z, cy+z*.95), 180, 360, fill=ink(MUD[3])); d.ellipse((cx-z, cy-z*.45, cx+z, cy+z*.5), fill=ink(MUD[3])); d.chord((cx-z*.8, cy-z*.8, cx+z*.5, cy+z*.2), 150, 330, fill=ink(MUD[4])); d.line((cx-z*.45, cy-z*.5, cx-z*.1, cy-z*.66), fill=ink(MUD[5]), width=1 if z < 7 else 2)
        o.append(p)
    return o

def water(src):
    """the splash of the game keeps its crown, but the pillar in its middle, that looked like a chess pawn, becomes a thin jet that falls apart"""
    im = Image.open(src).convert('RGBA'); h = im.height; w = im.width//8; oy = round(h*.7); k = w/128; o = []
    for f in range(8):
        fr = im.crop((w*f, 0, w*f+w, h)); a = np.array(fr)
        if f in (3, 4, 5):
            top, half = oy-round((34, 36, 30)[f-3]*k)-2, round(10*k)+1; box = np.zeros((h, w), bool); box[top:oy+round(5*k)+2, w//2-half:w//2+half] = True; light = box & (a[..., 3] > 0) & (a[..., :3].sum(-1) > 330); seen = np.zeros_like(light); todo = [(y, x) for y in range(oy-round(8*k), oy+2) for x in range(w//2-2, w//2+3) if light[y, x]]
            while todo:
                y, x = todo.pop()
                if seen[y, x]: continue
                seen[y, x] = True; todo += [(y+j, x+i) for j in (-1, 0, 1) for i in (-1, 0, 1) if 0 <= y+j < h and 0 <= x+i < w and light[y+j, x+i] and not seen[y+j, x+i]]
            a[seen] = 0; fr = Image.fromarray(a, 'RGBA'); F = Frame(w, h, oy); up = (30, 22, 7)[f-3]*k+2
            for dx, kh, b in ((-3.4, .55, -.6), (3.2, .62, .55), (0, 1, .1)): F.tongue(w/2+dx*k, oy+(2 if dx else 3)*k, (2.6 if dx else 3.6)*k+.6, up*kh, b, J6[1:])
            top = F.image(SEA); d = ImageDraw.Draw(top)
            for dx, dy, z in (((0, 36, 2), (-7, 20, 1), (8, 23, 1)), ((1, 33, 2), (-5, 27, 2), (7, 24, 1), (-10, 14, 1)), ((2, 20, 2), (-7, 15, 1), (9, 11, 1), (-3, 10, 1)))[f-3]: x, y = int(w/2+dx*k), int(oy-dy*k); d.rectangle((x, y, x+z-1, y+z), fill=ink(SEA[4])); d.point((x, y), fill=ink(SEA[5]))
            d.arc((w/2-11*k, oy-5*k, w/2+11*k, oy+6*k), 20, 160, fill=ink(SEA[3])); fr.alpha_composite(top)
        o.append(fr)
    return o

if __name__ == '__main__':
    out = sys.argv[1]; put = lambda n, fr: strip(fr).save(f'{out}/{n}.png')
    for i, (w, h, oy, rx, c, a) in enumerate(((48, 48, 34, 19, 9, 4), (80, 72, 50, 33, 14, 5), (128, 112, 78, 54, 21, 6)), 1): put(f'ImpactFire{i}', flame(w, h, oy, rx, 10+i, c)); put(f'ImpactStorm{i}', lightning(w, h, oy, rx*1.05, 30+i, a))
    put('ImpactBlast', blast()); put('ImpactThunder', cloudburst()); put('ImpactLodestone', magnet()); put('ImpactGeyser', geyser())
    for i, n in enumerate((96, 144, 192), 1): put(f'ZoneBoil{i}', boil(n, 60+i)); put(f'ZoneMud{i}', mud(n, 80+i))
    if len(sys.argv) > 2: [put(f'ImpactWater{i}', water(f'{sys.argv[2]}/ImpactWater{i}.png')) for i in (1, 2, 3)]
