"""Life on the large floors: rose medallions, grave slabs, worn ways, broken slabs with rubble, moss in the joints. All flat and dark enough for figures and warnings to stand out."""
import math, random
from PIL import ImageDraw
import stone as S
J = (32, 28, 51); T = 16
def tone(i, f): c = S.mix(i, f); return (int(c[0]*.95), int(c[1]*.97), min(255, int(c[2]*1.2)))
def rose(im, cx, cy, seed=1):
    """a rose window laid in stone, six metres across"""
    R = random.Random(seed); px = im.load(); part = {}
    worn = [(cx+R.randrange(-46, 46), cy+R.randrange(-46, 46), R.randrange(4, 9)) for _ in range(7)]
    for y in range(-50, 51):
        for x in range(-50, 51):
            r = math.hypot(x, y); a = math.atan2(y, x)/(2*math.pi)
            if r > 48.5: continue
            k = 0
            if r > 46.5: k = 'j'
            elif r > 37: n = 20; i = (a*n) % 1; k = 'j' if min(i, 1-i)*2*math.pi*r/n < .6 or r < 38.2 else ('b', int(a*n) % 2)
            else:
                i = ((a*8) % 1-.5)/8*2*math.pi; u, v = r*math.cos(i), r*math.sin(i); q = math.hypot(u-27, v); e = math.hypot(u-15.5, v*1.35)
                if r < 7: k = 'c'
                elif r < 8.5: k = 'j'
                elif q < 7.2: k = 'p'
                elif q < 8.6: k = 'j'
                elif u < 20 and abs(v) < (u-8)*.36: k = 'l'
                elif u < 21 and abs(v) < (u-8)*.36+1.3: k = 'j'
                else: k = 'g'
            part[x, y] = k
    col = {'j': J, 'c': tone(5, .2), 'p': (40, 42, 74), 'l': tone(4, .12), 'g': tone(2, .02)}
    for (x, y), k in part.items():
        if any(math.hypot(cx+x-a, cy+y-b) < r+((x*7+y*13) % 5)/3 for a, b, r in worn): continue
        c = tone(4, .2 if k[1] else .1) if isinstance(k, tuple) else col[k]
        if k != 'j' and part.get((x, y-1)) == 'j': c = tuple(min(255, v+9) for v in c)
        elif k != 'j' and part.get((x, y+1)) == 'j': c = tuple(v-6 for v in c)
        px[cx+x, cy+y] = c+(255,)
def grave(im, x0, y0, seed):
    """a flat grave slab, one and a half by two and a half metres, worn by feet"""
    d = ImageDraw.Draw(im); q = random.Random(seed); w, h = 23, 39; x1, y1 = x0+w, y0+h; l, m_, k = tone(5, .2), tone(4, .17), tone(2, 0)
    d.rectangle((x0-1, y0-1, x1+1, y1+1), fill=J); d.rectangle((x0, y0, x1, y1), fill=m_); d.line((x0, y0, x1, y0), fill=l); d.line((x0, y0, x0, y1), fill=tone(4, .08)); d.line((x0, y1, x1, y1), fill=k); d.line((x1, y0+1, x1, y1), fill=k); d.rectangle((x0+3, y0+3, x1-3, y1-3), outline=k)
    cx = (x0+x1)//2; z = seed % 3
    if z == 0: d.rectangle((cx, y0+7, cx+1, y0+22), fill=k); d.rectangle((cx-4, y0+11, cx+5, y0+12), fill=k); d.line((cx+2, y0+13, cx+2, y0+22), fill=l); d.line((cx-4, y0+13, cx-1, y0+13), fill=l)
    elif z == 1: d.ellipse((cx-4, y0+6, cx+5, y0+14), outline=k); d.rectangle((cx-1, y0+15, cx+2, y0+17), fill=k); d.point(((cx-2, y0+10), (cx-1, y0+10), (cx+2, y0+10), (cx+3, y0+10)), fill=k)
    else: d.polygon(((cx-3, y0+14), (cx, y0+6), (cx+1, y0+6), (cx+4, y0+14)), outline=k); d.line((cx-5, y0+16, cx+6, y0+16), fill=k); d.line((cx, y0+17, cx+1, y0+17), fill=k)
    for i, y in enumerate(range(y0+26, y1-5, 3)):
        x = x0+6
        while x < x1-7: n = q.randrange(2, 5); d.line((x, y, min(x+n, x1-6), y), fill=k); x += n+2
    if q.random() < .6:
        x, y = q.randrange(x0+4, x1-4), y0
        while y < y1: d.point((x, y), fill=J); y += 1; x += q.choice((-1, 0, 0, 1))
def rubble(im, cx, cy, seed, free):
    """slabs that broke out: dark earth, a lit lower edge, shards and grit"""
    px = im.load(); q = random.Random(seed); rx, ry = q.randrange(11, 17), q.randrange(7, 11); hole = set()
    f = [q.uniform(.75, 1.15) for _ in range(9)]
    for y in range(-ry-3, ry+4):
        for x in range(-rx-4, rx+5):
            a = (math.atan2(y, x)/(2*math.pi) % 1)*9; i = int(a); k = f[i % 9]*(1-a+i)+f[(i+1) % 9]*(a-i)
            if math.hypot(x/rx, y/ry) < k and ((cx+x)//T, (cy+y)//T) in free: hole.add((cx+x, cy+y))
    for x, y in hole:
        c = (40, 35, 53) if (x//3*5+y//2*3+seed) % 7 else (49, 43, 62)
        if (x, y-1) not in hole or (x, y-2) not in hole: c = (27, 23, 41)
        elif (x, y+1) not in hole: c = tone(5, .3)
        px[x, y] = c+(255,)
    d = ImageDraw.Draw(im); h = sorted(hole)
    for i in range(9):
        x, y = q.choice(h); x += q.randrange(-7, 8); y += q.randrange(-4, 6)
        if (x//T, y//T) not in free or ((x+6)//T, (y+4)//T) not in free: continue
        w, e = q.choice(((5, 3), (4, 2), (3, 2), (2, 1))); d.rectangle((x, y+1, x+w, y+e+1), fill=(20, 17, 32)); d.rectangle((x, y, x+w-1, y+e-1), fill=tone(5, .14)); d.line((x, y, x+w-1, y), fill=tone(7, .12))
def moss(im, free, near, seed):
    """grows along the joints, thicker at walls and water"""
    px = im.load(); q = random.Random(seed); G = ((29, 36, 38), (38, 49, 41), (48, 62, 45))
    for (x, y) in sorted(free):
        if q.random() > near(x, y): continue
        for side in range(q.randrange(1, 3)):
            n = q.randrange(5, 15); u = x*T+q.randrange(0, 16-n if n < 15 else 1); flat = q.random() < .6
            for i in range(n):
                for w in range(q.choice((1, 1, 2, 2, 3))):
                    a, b = (u+i, y*T+w) if flat else (x*T+w, y*T+i)
                    if (a//T, b//T) in free: px[a, b] = G[min(2, w+(q.random() < .25))]+(255,)
def worn(im, free, route, seed):
    """the way most feet took is a little lighter and smoother"""
    px = im.load(); q = random.Random(seed); way = set()
    for (a, b), (c, e) in zip(route, route[1:]):
        n = max(abs(c-a), abs(e-b), 1)
        for i in range(n*2+1): x, y = a+(c-a)*i/n/2, b+(e-b)*i/n/2; way |= {(int(x+u), int(y+v)) for u in (-1, 0, 1) for v in (-1, 0, 1) if abs(u)+abs(v) < 2 or q.random() < .4}
    for x, y in way & free:
        k = 1.10 if q.random() < .7 else 1.05
        for v in range(y*T+1, y*T+T):
            for u in range(x*T+1, x*T+T): r, g, b, _ = px[u, v]; px[u, v] = (int(r*k), int(g*k), int(b*k), 255)
def dress(im, body, L):
    free = {c for c, t in body.items() if t == 'stone'}; q = random.Random(len(free)); N8 = [(a, b) for a in (-2, -1, 0, 1, 2) for b in (-2, -1, 0, 1, 2)]; props = [(x, y) for _, x, y in L['props']]
    edge = {(x, y) for x, y in free if any((x+a, y+b) not in body for a, b in N8)}; rug = {(x, y) for x, y in free if any(body.get((x+a, y+b)) in ('rug', 'bridge', 'dark') for a, b in N8)}; damp = {(x, y) for x, y in free if any(body.get((x+a, y+b)) == 'pool' for a, b in N8)}
    worn(im, free, L['route_long'], 1); worn(im, free, L['route_short'], 2)
    for i, (x, y) in enumerate(L.get('roses', ())): rose(im, x*T+8, y*T+8, i+1)
    for i, (x, y) in enumerate(L.get('graves', ())): grave(im, x*T-4, y*T+4, i+1)
    taken = [(x, y, 5) for x, y in L.get('roses', ())]+[(x, y+1, 3) for x, y in L.get('graves', ())]; spots = []
    for c in q.sample(sorted(edge-rug), len(edge-rug)):
        if all(math.hypot(c[0]-a, c[1]-b) > r for a, b, r in taken) and all(math.hypot(c[0]-a, c[1]-b) > 2.2 for a, b in props) and all(math.hypot(c[0]-a, c[1]-b) > 13 for a, b in spots): spots.append(c)
    for i, (x, y) in enumerate(spots): rubble(im, x*T+8, y*T+8, i*7+3, free)
    moss(im, free, lambda x, y: .32 if (x, y) in damp else .1 if (x, y) in edge else .012, 5)
