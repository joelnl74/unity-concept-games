"""Blade strokes, the ring of the whole party and the storm cloud that stays: solid pixel shapes with one bright edge, no smooth empty ellipses.
python strokes.py <out folder>. WarriorCut 4 x 5 cells of 112 (rows: down, left, right, up, all around), TeamRing 112, ZoneStorm1 to 3 as 4 frames of 96, 144, 192. Cut and ring are white and grey: the game tints them."""
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw
from burst import field, space, rgb, strip
TONE = ((255, 255, 255, 255), (206, 206, 214, 235), (150, 150, 168, 205), (96, 96, 120, 150))
def stroke(im, lead, span, f, seed, rx=41.5, ry=33.5, cx=55.5, cy=57):
    """one sweep that runs clockwise: widest just behind the blade, thin at the tail, split into streaks as it ends"""
    n = field(seed); p = im.load(); wide = (.4, .38, .32, .22)[f]; cut = (1, .92, .74, .5)[f]
    for y in range(112):
        for x in range(112):
            u, v = (x-cx)/rx, (y-cy)/ry; r = math.hypot(u, v)
            if not .5 < r <= 1: continue
            s = ((lead-math.atan2(v, u)) % math.tau)/span
            if s > cut or f == 3 and s < .1: continue
            w = wide*min(1, s/.1+.15)*(1-s/cut)**.75; d = (1-r)/max(w, .012)
            if d > 1: continue
            groove = float(n(np.array(r*30+7.), np.array(s*2.2+3+f)))  # streaks along the sweep
            if f and d > .2 and groove < (0, .36, .47, .55)[f]: continue
            k = 0 if d < .26 and f < 3 else 1 if d < .5 or f == 3 and d < .6 else 2 if d < .78 else 3
            if groove < .36 and k: k = min(3, k+1)
            p[x, y] = TONE[min(3, k+(f == 2)+(f == 3))]
def cuts():
    o = Image.new('RGBA', (448, 560)); rad = math.radians
    for row, lead in enumerate((158, 248, 68, 338)):
        for f in range(4): im = Image.new('RGBA', (112, 112)); stroke(im, rad(lead+(0, 8, 13, 16)[f]), rad(142), f, 5+row); o.paste(im, (f*112, row*112))
    for f in range(4):
        im = Image.new('RGBA', (112, 112))
        for a in (20, 140, 260): part = Image.new('RGBA', (112, 112)); stroke(part, rad(a+f*26), rad(98), f, 31+a); im.alpha_composite(part)
        o.paste(im, (f*112, 448))
    return o
def ring():
    """twelve stones of a broken ring with a point between each group of three"""
    im = Image.new('RGBA', (112, 112)); p = im.load()
    for y in range(112):
        for x in range(112):
            u, v = x-55.5, y-55.5; r = math.hypot(u, v); a = math.degrees(math.atan2(v, u)) % 30; q = math.degrees(math.atan2(v, u)) % 90; e = min(a, 30-a)*math.pi/180*r
            if 49 <= r < 55 and e > 2.2: p[x, y] = TONE[0 if r >= 53.5 else 2 if r < 50.2 or e < 3.4 else 1]
            m = min(q, 90-q)*math.pi/180*r
            if m+abs(r-51.5)*.7 < 4.4: p[x, y] = TONE[0 if m+abs(r-51.5)*.7 < 2.6 else 2]
            if 44 <= r < 45.3 and a > 9 and a < 21: p[x, y] = TONE[3]
    return im
STORM = ('150f26', '241a42', '35285c', '4b3a7c')
def cloud(n, seed):
    """a low storm that stays: a round field of puffs, each with a lit upper edge, that breathe slowly, and one short bolt at a time"""
    q = random.Random(seed); o = []; R = n/2-3; y, x = np.mgrid[0:n, 0:n]; puffs = []; size = 12.5*(n/96)**.5
    for _ in range(4000):
        r = R*.97*math.sqrt(q.random()); a = q.uniform(0, math.tau); z = size*q.uniform(.75, 1.35); u, v = r*math.cos(a), r*math.sin(a)
        if math.hypot(u, v)+z < R+1 and all(math.hypot(u-b, (v-c)*1.3) > (z+e)*.66 for b, c, e, _ in puffs): puffs.append((u, v, z, q.uniform(0, math.tau)))
    for f in range(4):
        idx = np.full((n, n), -1); idx[np.hypot(x-n/2+.5, y-n/2+.5) < R*.9] = 0
        for u, v, z, t in sorted(puffs, key=lambda c: c[1]):
            w = math.tau*f/4+t; z = z*(1.12+.07*math.sin(w)); e = np.hypot(x-n/2-u-.8*math.cos(w), (y-n/2-v)*1.25); l = np.hypot(x-n/2-u+z*.12, (y-n/2-v+z*.2)*1.25)
            up = (y-n/2-v)/z; side = np.hypot(x-n/2-u, (y-n/2-v-z*.34)*1.1); idx[e < z] = 1; idx[(e < z) & (side > z*.95) & (up < .1)] = 2; idx[(e < z) & (e > z-1.15) & (up < -.3) & (x-n/2 < u+z*.45)] = 3; idx[(e < z) & (e > z*.8) & (up > .42)] = 0
        im = np.zeros((n, n, 4))
        for i, c in enumerate(STORM): im[idx == i] = (*rgb(c), (120, 150, 165, 190)[i])
        p = Image.fromarray(im.astype('uint8'), 'RGBA'); d = ImageDraw.Draw(p)
        for _ in range(1+(n > 100)):
            b = q.uniform(0, math.tau); s = q.uniform(.1, .5); px, py = n/2+R*s*math.cos(b), n/2+R*s*math.sin(b); t = q.uniform(0, math.tau); pts = [(px, py)]
            for k in range(6+n//60): g = t+(.9 if k % 2 else -.9)*q.uniform(.5, 1.1); px += 5*math.cos(g); py += 3.8*math.sin(g); pts.append((px, py))
            d.line(pts, fill=(112, 62, 190, 255), width=3); d.line(pts, fill=(226, 204, 255, 255), width=1)
        o.append(p)
    return o
if __name__ == '__main__':
    O = sys.argv[1]; cuts().save(O+'/WarriorCut.png'); ring().save(O+'/TeamRing.png')
    for i, n in enumerate((96, 144, 192), 1): strip(cloud(n, 140+i)).save(f'{O}/ZoneStorm{i}.png')
