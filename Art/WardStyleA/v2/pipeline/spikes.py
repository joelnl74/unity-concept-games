"""Earth spell: slabs of bedrock that break through the floor in loose groups around an open middle, then fall apart into rubble.
ImpactEarth1 to 3, 8 frames each, in three variants ('', b, c). The stone is dark by itself: no tint in the game.
python spikes.py <out folder>"""
import sys, math, random
from PIL import Image, ImageDraw
INK = '#1a0c22'; EDGE, LIGHT, MID, DARK, DEEP = '#a8a0b4', '#7c7690', '#57506c', '#3c3650', '#2a243c'; MOSS, MOSS2 = '#5a7838', '#3a5430'
def slab(d, x, y, w, h, lean, moss, seed):
    """a broken slab: slanted top with a notch, cool lit left side, dark right side, base lost in shadow"""
    q = random.Random(seed); w = max(4, w)
    if h < 4: d.polygon([(x-w*.55, y), (x-w*.2, y-3), (x+w*.35, y-2), (x+w*.55, y+1), (x, y+2)], fill=DARK, outline=INK); return
    up = q.choice((-1, 1)); tl = (x-w*.34+lean, y-h*(1 if up < 0 else .74)); tr = (x+w*.24+lean, y-h*(.72 if up < 0 else 1)); tm = (x-w*.02+lean, y-h*q.uniform(.78, .9)); bl, br = (x-w*.5, y-1), (x+w*.5, y); b = (x+w*.05, y+2); ml = (x-w*.5+lean*.3, y-h*.38)
    body = [bl, ml, tl, tm, tr, (x+w*.46+lean*.4, y-h*.42), br, b]; d.line(body+[bl], fill=INK, width=3); d.polygon(body, fill=MID); d.polygon([tm, tr, body[5], br, b, (x+w*.06+lean*.4, y-h*.4)], fill=DARK); d.polygon([tl, tm, (x-w*.1+lean*.6, y-h*.55), (x-w*.34+lean*.5, y-h*.5)], fill=LIGHT); d.line([ml, tl], fill=EDGE); d.line([tl, tm], fill=EDGE); d.line([tm, tr], fill=LIGHT)
    d.line([(x-w*.28+lean*.3, y-h*.34), (x-w*.06+lean*.2, y-h*.24), (x-w*.12, y-h*.08)], fill=DEEP); d.polygon([bl, (x, y-2), br, b], fill=DEEP)
    if moss: d.line([tl, tm], fill=MOSS); d.line([(tl[0], tl[1]+1), (tl[0]+w*.2, tl[1]+2+h*.05)], fill=MOSS2)
def rock(d, x, y, z, q):
    """one angular chunk: a lit top plane, a dark front, a shadow; the smallest are plain chips"""
    x, y = round(x), round(y)
    if z < 4: d.line([(x, y), (x+1, y)], fill=LIGHT); d.line([(x, y+1), (x+2, y+1)], fill=DEEP); return
    f = q.choice((-1, 1)); t = z*q.uniform(.5, .7); P = lambda *c: [(x+f*a*z, y-b*t) for a, b in c]; d.ellipse((x-z*.7, y-1, x+z*.8, y+2), fill='#17101f')
    d.polygon(P((-.6, .1), (-.5, .9), (-.05, 1.5), (.55, 1), (.65, .2), (.1, -.25)), fill=DARK, outline=INK); d.polygon(P((-.42, .85), (-.05, 1.3), (.42, .95), (-.02, .62)), fill=LIGHT if f > 0 else MID); d.polygon(P((-.45, .7), (-.06, .5), (.02, 0), (-.45, .2)), fill=MID if f > 0 else LIGHT)
def strip(W, H, count, size, top, seed):
    q = random.Random(seed); S = []; cx, cy = W/2, H*.6; rx, ry = W*.5-size*.7, H*.4-5; a = q.uniform(0, 6); groups = max(3, round(count/2.6))
    for g in range(groups):
        a += math.tau/groups*q.uniform(.86, 1.14); big = q.uniform(.85, 1.15)
        for i in range(q.choice((2, 3, 3))):
            b = a+(i-1)*size/rx*.95*q.uniform(.8, 1.2); r = (.92, .8, .98)[i]*q.uniform(.92, 1); z = big*(1 if i == 1 else q.uniform(.5, .75)); c, s = math.cos(b), math.sin(b); S.append((cx+rx*r*c, cy+ry*r*s, size*z, top*z*(1 if s < .3 else .75), c*size*.3+q.uniform(-1, 1), q.random() < .3, q.uniform(0, .3), q.randrange(9999)))
    S.sort(key=lambda e: e[1]); bits = [(q.uniform(0, math.tau), q.uniform(.45, 1), q.uniform(5, 15), q.choice((2, 2, 4))) for _ in range(W//16)]; o = Image.new('RGBA', (W*8, H))
    for f in range(8):
        im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im)
        if f < 7:  # the floor is cracked from group to group
            for (x, y, *_), (u, v, *_) in zip(S, S[1:]):
                if math.hypot(x-u, (y-v)*1.5) < size*3: m = ((x+u)/2+(x-cx)*.06, (y+v)/2+2); d.line([(x, y), m, (u, v)], fill='#140e1e' if f < 6 else '#1d1729')
        for x, y, w, h, lean, moss, late, sd in S:
            if f < 5: slab(d, x, y, w, h*max(.1, min(1.1, (.3, .8, 1.1, 1, 1)[f]-late*(f < 2))), lean, moss and f > 0, sd)
            elif f < 7:
                k = random.Random(sd)
                if f == 5: slab(d, x, y, w*.95, h*.34, lean*.3, False, sd)
                for i in range(2 if f == 5 or sd % 2 else 1): rock(d, x+(i-.3)*w*k.uniform(.6, .9), y+k.uniform(0, 3), w*(k.uniform(.55, .75) if i == 0 else .3)*(1 if f == 5 else .85), k)
            elif sd % 3 == 0: rock(d, x, y, w*.42, random.Random(sd))
        for a, r, h, z in bits:
            g = (f+1)/8*1.15-.1
            if 0 < g < 1: rock(d, cx+rx*r*math.cos(a)*(.6+.4*g), cy+ry*r*math.sin(a)*(.6+.4*g)-h*4*g*(1-g), z+1, q)
        o.paste(im, (f*W, 0))
    return o
if __name__ == '__main__':
    for n, W, H, count, size, top in ((1, 48, 48, 8, 9, 15), (2, 80, 72, 11, 12, 21), (3, 128, 112, 15, 15, 27)):
        for mark, seed in (('', 90), ('b', 190), ('c', 290)): strip(W, H, count, size, top, seed+n).save(f'{sys.argv[1]}/ImpactEarth{n}{mark}.png')
