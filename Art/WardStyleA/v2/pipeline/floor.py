"""Builds one floor: layer pictures, floor.json and a picture with everything in it.
python floor.py <package folder> <layout module> <out folder>"""
import sys, os, json, importlib, random, math
from PIL import Image, ImageChops, ImageDraw, ImageFilter
V, MOD, OUT = sys.argv[1:4]; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import stone as S
from floorlife import dress
import landmarks as LM
L = importlib.import_module(MOD).L; W, H = L['size']; PX, PY, PR, PB = L['pad']; T = 16; R = random.Random(7)
def sh4(r): return [r[0]+PX, r[1]+PY, r[2]+PX, r[3]+PY]
def sh2(p): return (p[0]+PX, p[1]+PY)
# the camera stops 9 m beside and 7 m above and below the floor: move everything by the padding
W += PX+PR; H += PY+PB
L['surfaces'] = [(z, [sh4(r) for r in rs]) for z, rs in L['surfaces']]; L['props'] = [(k, x+PX, y+PY) for k, x, y in L['props']]
for k in ('start', 'exit'): L[k] = sh2(L[k])
for k in ('roses', 'graves'): L[k] = [sh2(p) for p in L.get(k, ())]
L['seals'] = [(x+PX, y+PY, r) for x, y, r in L.get('seals', ())]
L['landmarks'] = [dict(m, at=sh2(m['at']), **({'gable': (m['gable'][0]+PX, m['gable'][1]+PX, m['gable'][2]+PY)} if 'gable' in m else {})) for m in L.get('landmarks', ())]; GHOSTS = {(k, x+PX, y+PY) for k, x, y in L.get('ghosts', ())}; L['props'] += sorted(GHOSTS)
for k in ('route_long', 'route_short'): L[k] = [sh2(p) for p in L[k]]
for r in L['rooms']: r['rect'] = sh4(r['rect']); r['entry'] = sh2(r['entry'])
for r in L['openings']: r['rect'] = sh4(r['rect'])
for r in L['stairs']: r['at'] = sh2(r['at'])
for e in L['encounters']: e['zone'] = sh4(e['zone'])
for g in L['gates'].values():
    g['cells'] = [sh2(c) for c in g['cells']]
    if 'door' in g: g['door'] = sh2(g['door'])
L['weight'] = dict(prop=sh2(L['weight']['prop']), danger=sh4(L['weight']['danger']))
meta = {s['id']: s for f in ('sprites.json', 'maps/art.json') for s in json.load(open(f'{V}/{f}', encoding='utf-8'))}
tex = {n: Image.open(f'{V}/textures/{n}.png').convert('RGBA') for n in ('slate', 'water')}
body = {}
for z, rs in L['surfaces']:
    for x, y, u, v in rs:
        for b in range(y, v+1):
            for a in range(x, u+1): body[a, b] = z
wet = lambda t: t == 'pool'
stone = lambda c: body.get(c) is not None and not wet(body[c])
N = ((0, -1), (1, 0), (0, 1), (-1, 0))
ground = Image.new('RGBA', (W*T, H*T), '#0f0c1b'); d = ImageDraw.Draw(ground)
def tile(t, x, y, mul=1.0):
    im = tex[t].crop((x % 4*T, y % 4*T, x % 4*T+T, y % 4*T+T))
    if mul != 1: im = im.point(lambda v: int(v*mul) if v < 255 else v) if False else Image.merge('RGBA', [c.point(lambda v: int(v*mul)) for c in im.split()[:3]]+[im.split()[3]])
    ground.paste(im, (x*T, y*T))
# wall fronts: three high and a top; a thinner wall keeps its top and gets a lower front
front = {}
for (x, y) in body:
    if (x, y-1) in body: continue
    n = next((j for j in range(1, 5) if (x, y-j-1) in body), 4)
    for j in range(1, min(3, n-1)+1): front[x, y-j] = j
kept = set(body) | set(front)
def far(x, y, m=7): return min((max(abs(a), abs(b)) for a in range(-m, m+1) for b in range(-m, m+1) if (x+a, y+b) in kept), default=99)
top = {(x, y): far(x, y) for y in range(H) for x in range(W) if (x, y) not in kept}
cap = {c for c, e in top.items() if e == 1}
# --- wall tops: one closed mass, a coping along every edge, fading into the dark
VOID = (15, 12, 27)
def mix(c, k): return tuple(int(v+(w-v)*k) for v, w in zip(c, VOID))
# rough core of the wall behind the coping: uneven courses that sink into the dark in dithered steps
BAYER = (0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5)
depth = Image.new('L', ground.size, 255); near = Image.new('L', ground.size, 0); q = ImageDraw.Draw(near)
for (x, y) in kept | cap: q.rectangle((x*T, y*T, x*T+15, y*T+15), fill=255)
DEEP = 44
for i in range(DEEP): wide = near.filter(ImageFilter.MaxFilter(7)); depth.paste(i, mask=ImageChops.subtract(wide, near)); near = wide
deep = depth.load(); g_ = ground.load(); q = random.Random(4711); y = 0
while y < ground.height:
    h_ = q.choice((7, 8, 9, 11)); x = -q.randrange(14)
    while x < ground.width:
        w_ = q.choice((8, 11, 13, 17, 21)); t = q.choice((2, 3, 3, 4)); cut = q.choice((0, 1, 1, 2))
        for v in range(y, min(y+h_, ground.height)):
            for u in range(max(x, 0), min(x+w_, ground.width)):
                if deep[u, v] >= DEEP or (u//T, v//T) not in top: continue
                i, j = u-x, v-y; side = min(i, w_-2-i); up = min(j, h_-2-j); c = 1 if side < 0 or up < 0 or side+up < cut else t+1 if j == 0 else t-1 if j == h_-2 else t
                k = int((1-deep[u, v]/DEEP)**1.7*5+BAYER[v % 4*4+u % 4]/16)/5*.5
                if k > 0: g_[u, v] = mix(S.RGB[c], 1-k)+(255,)
        x += w_
    y += h_
# blocked arches and niches deep in the masonry: the abbey goes on outside the rooms
q = random.Random(815); arches = []
def bell(cx, cy):
    """a cracked bell that hangs in front of the masonry, its chain lost in the dark"""
    B = [tuple(int(h[i:i+2], 16) for i in (0, 2, 4)) for h in ('1a0c22', '3a2430', '5c3c34', '7e5638', 'a87842', 'd8aa62')]; put = lambda x, y, c, k=0: g_.__setitem__((cx+x, cy+y), mix(c, k)+(255,))
    for i in range(9):
        k = .15+i*.09; y = -32-i*7
        if cy+y-4 < 0: break
        for a, b in ((-2, 0), (-2, 1), (-2, 2), (2, 0), (2, 1), (2, 2), (-1, -1), (0, -1), (1, -1), (-1, 3), (0, 3), (1, 3)) if i % 2 else ((0, b) for b in range(-2, 5)): put(a, y+b, B[3 if a < 1 else 2], k)
    for v in range(-29, 22):
        w = 3 if v < -25 else 9+(v+25)*1.5 if v < -20 else 16.5+(v+20)*.1 if v < 4 else 19+(v-4)**1.35*.17; w = min(w, 23.5)
        for u in range(-int(w)-1, int(w)+2):
            e = abs(u)-w; crack = abs(u-7-(v//4*3 % 5-2)) < (v+2)*.13 and v > 0
            if v > 17 and (u*7 % 5+v) % 7 == 0 and abs(u) < 14: continue
            z = (u+w*.38)/w; c = 5 if abs(z) < .13 else 4 if abs(z) < .34 else 3 if z < .62 and z > -.5 else 2 if z < 1 else 1
            if v in (-17, -16, 6, 12): c = max(1, c-1) if v in (-17, 12) else min(5, c+1)
            if -8 < v < 2 and abs(u+1) < 2 or v == -5 and abs(u+1) < 5: c = max(1, c-2)
            put(u, v, B[0] if e > 0 or crack else B[c], .42)
    for a in range(-20, 21): put(a, 21, B[2 if a < 4 else 1], .42); put(a, 22, B[0])
BAYW, STOREY = 52, 124
MIST = ((24, 19, 41), (33, 27, 56), (45, 36, 76), (60, 48, 100), (80, 64, 128)); GLASS = ((46, 46, 102), (60, 62, 134), (82, 90, 176))
def pointed(a, half, rise): return rise*(1-(min(1, abs(a)/half))**1.7)**.62 if abs(a) <= half else -1
def nave(u, v):
    """the abbey around the rooms: storeys of open arches in the mist, piers between them, here and there a lit window or a saint. Returns a colour"""
    fl, y = divmod(v+20, STOREY); off = 26*(fl % 2); bay, x = divmod(u+off, BAYW); a = x-BAYW/2+.5; kind = random.Random(bay*7919+fl*104729+5).choice('mmmmmwsmmw'); by_ = BAYER[v % 4*4+u % 4]/16
    if y < 9: return S.RGB[(7, 5, 4, 3, 2, 4, 3, 2, 1)[y]] if not (y == 5 and u % 6 < 2) else S.RGB[2]  # cornice with a row of teeth
    if y > STOREY-9: return S.RGB[(1, 6, 4, 3, 3, 3, 2, 1)[y-(STOREY-8)]]
    half, spring = 17, 58; h_ = pointed(a, half, 34); inside = abs(a) <= half-.5 and (y > spring or spring-y < h_)
    if not inside:
        o = pointed(a, half+5, 40); ring = spring-y < o if y <= spring else False
        if ring: return S.RGB[6 if spring-y > o-1.3 and a < 6 else 5 if a < -4 else 4] if (spring-y+abs(int(a))) % 9 else S.RGB[2]  # stones of the arch
        if y > spring-4:  # pier: three round shafts, a capital, a foot
            p = BAYW/2-abs(a); e = p if a < 0 else -p; e = -p if a > 0 else p
            if y < spring+4: return S.RGB[6 if y == spring-3 else 4 if y < spring+2 else 2]
            if y > STOREY-16: return S.RGB[5 if y == STOREY-15 else 3]
            return S.RGB[(2, 3, 4, 5, 3, 1, 2, 4, 6, 5, 4, 3, 2, 1, 2, 3, 4, 3, 2, 1)[int(min(19, max(0, e+9.5)))]]
        if 20 < y < 34 and math.hypot(BAYW/2-abs(a), y-27) < 6.2: r = math.hypot(BAYW/2-abs(a), y-27); return S.RGB[5] if r > 5 else MIST[2 if r > 1.6 else 1]  # a round opening over the pier
        return S.RGB[3 if (y % 11 and (u+(y//11 % 2)*9) % 19) else 2]
    edge = half-.5-abs(a); t = (y-24)/(STOREY-32)
    if edge < 1 or y <= spring and h_-(spring-y) < 1.3: return S.RGB[1]
    if kind == 'w' and y < 98:
        if y > 94: return S.RGB[6 if y == 95 else 3]
        if int(abs(a)) == 6 or y % 13 == 0 or y < spring and abs(math.hypot(a, y-44)-7) < .7: return (24, 20, 42)
        return GLASS[min(2, max(0, int(2.6-(y-24)/34+((int(a+30)//6*3+y//13*5) % 4-1.5)*.35+by_*.5)))]
    c = MIST[min(4, max(0, int(t*3.6+by_*.9+.35*math.sin(u*.13+v*.05))))]
    for x0, hf, top_, k in ((-7, 5, 52, 1), (6, 5, 52, 1), (-1, 3, 40, 0)):  # other arches far behind, each row paler
        e = pointed(a-x0, hf, 9)
        if abs(abs(a-x0)-hf) < .8 and y > top_ or e >= 0 and abs(top_-y-e) < 1: c = MIST[max(0, min(4, int(t*3.6))-1)]
    if kind == 's' and y > 62:  # a saint on a foot, a dark shape against the mist
        z = y-62; w = 2.4 if z < 6 else 1.4 if z < 7 else 4.5+(z-7)*.11 if z < 34 else 7 if z < 37 else 5.5 if z < 52 else 8
        if abs(a) < w: return S.RGB[5 if a < -w+1.3 else 3 if a < 1 else 2]
        if 5 < z < 24 and abs(a) < 10-abs(z-12)*.35: return S.RGB[2]
    return c
for v in range(ground.height):
    for u in range(ground.width):
        e = deep[u, v]
        if 4 <= e < DEEP and (u//T, v//T) in top:
            k = .42+.58*max(0, (e-16)/(DEEP-16)); k = min(1, math.floor(k*9+BAYER[v % 4*4+u % 4]/16)/9+.06); g_[u, v] = mix(tuple(int(z) for z in nave(u, v)), k)+(255,)
            if e == 4: g_[u, v] = mix(S.RGB[1], .3)+(255,)
for cx, cy in L.get('bells', ()): cx, cy = int((cx+PX)*T), int((cy+PY)*T); bell(cx, cy)
# --- floors
for (x, y), t in body.items():
    tile('water' if t == 'pool' else 'slate', x, y, 1 if t == 'pool' else 1.02 if t == 'bridge' else .87)
    px, py = x*T, y*T
    if t == 'tiles':  # laid abbey floor: two slab tones with small corner stones
        c = 3 if (x+y) % 2 else 2; d.rectangle((px, py, px+15, py+15), fill=S.mix(c)); d.line((px+1, py+1, px+14, py+1), fill=S.mix(c+1)); d.line((px, py+15, px+15, py+15), fill=S.RAMP[1]); d.line((px+15, py, px+15, py+15), fill=S.RAMP[1])
        for a, b in ((0, 0), (15, 0), (0, 15), (15, 15)):
            for i in range(4): d.line((px+a, py+b+(i if b == 0 else -i), px+a+(3-i if a == 0 else i-3), py+b+(i if b == 0 else -i)), fill='#373148')
        for k, (a, b) in enumerate(N):
            if body.get((x+a, y+b), 'tiles') != 'tiles': q = ((px, py, px+15, py+10), (px+5, py, px+15, py+15), (px, py+5, px+15, py+15), (px, py, px+10, py+15))[k]; d.rectangle(q, fill=S.RAMP[1]); S.block(d, q[0]+(k == 1), q[1]+(k == 2), q[2]-(k == 3), q[3]-(k == 0), 4, random.Random(x+y))
    if t == 'rug':
        d.rectangle((px, py, px+15, py+15), fill='#3d1f35')
        for i in range(0, 16, 2): d.point((px+(i*5+y*3) % 16, py+i), fill='#44233b')
        for k, (a, b) in enumerate(N):
            if body.get((x+a, y+b)) != 'rug':
                for o, c in ((0, '#21142b'), (1, '#7a5240'), (3, '#542a45')):
                    d.line({0: (px, py+o, px+15, py+o), 1: (px+15-o, py, px+15-o, py+15), 2: (px, py+15-o, px+15, py+15-o), 3: (px+o, py, px+o, py+15)}[k], fill=c)
# flagstones: hard joints, four tones, some slabs two long or two high, cracks near the walls
free = {c for c, t in body.items() if t in ('stone', 'dark', 'bridge')}; used = set()
for (x, y) in sorted(free, key=lambda c: (c[1], c[0])):
    if (x, y) in used: continue
    q = random.Random(x*7919+y*104729); w = h = 1; z = q.random()
    if z < .16 and (x+1, y) in free-used and body[x+1, y] == body[x, y]: w = 2
    elif z < .26 and (x, y+1) in free-used and body[x, y+1] == body[x, y]: h = 2
    used |= {(x+a, y+b) for a in range(w) for b in range(h)}; x0, y0, x1, y1 = x*T, y*T, (x+w)*T-1, (y+h)*T-1
    up = .03 if body[x, y] != 'bridge' else -.32; z = q.random(); f = .15+up if z < .6 else .22+up if z < .8 else .08+up if z < .93 else .28+up; m = lambda i, e=0: (lambda c: (int(c[0]*.95), int(c[1]*.97), min(255, int(c[2]*1.2))))(S.mix(i, f+e))
    d.rectangle((x0, y0, x1, y1), fill=m(3)); d.line((x0, y0, x1, y0), fill='#201c33'); d.line((x0, y0, x0, y1), fill='#201c33'); d.line((x0+1, y0+1, x1-1, y0+1), fill=m(4, .06)); d.line((x0+1, y0+1, x0+1, y1-1), fill=m(3, -.06)); d.line((x0+2, y1, x1, y1), fill=m(2, -.02)); d.line((x1, y0+2, x1, y1), fill=m(2, -.02))
    if q.random() < .35:
        a, b = q.randrange(x0+3, x1-6), q.randrange(y0+4, y1-4); c = m(3, q.choice((.07, -.05))); d.rectangle((a, b, a+q.randrange(3, 6), b+1), fill=c); d.rectangle((a+1, b+2, a+q.randrange(2, 4), b+2), fill=c)
    if q.random() < .1: d.point(((x0+1, y0+1), (x0+2, y0+1), (x0+1, y0+2)), fill='#201c33')
    wall = any((x+a, y+b) not in body for a in range(-2, 3) for b in range(-2, 3))
    if q.random() < (.14 if wall else .025):
        cx, cy = q.randrange(x0+4, x1-3), y0+2
        for i in range(q.randrange(6, 12)): d.point((cx, cy+i), fill='#201c33'); cx += q.choice((-1, 0, 1, 0))
# carpets are dull violet: red on the floor is only for warnings
# carpets: cloth with folds, a woven border, torn and fringed ends
for x0, y0, x1, y1 in dict(L['surfaces']).get('rug', []):
    a, b, c, e = x0*T, y0*T, x1*T+15, y1*T+15; q = random.Random(a+b); d.rectangle((a, b, c, e), fill='#1d1929'); wine = ('#1e1428', '#291a31', '#34223a', '#413044', '#54404f')
    for v in range(b+3, e-2):
        for u in range(a+1, c):
            dx = min(u-a, c-u); dy = min(v-b-3, e-3-v); i = min(dx, dy)
            if i in (3, 7): col = '#644c40' if (u+v) % 6 else '#8a6c4c'
            elif 3 < i < 7: col = wine[1] if (u+v) % 4 else wine[3]
            elif i < 1: col = wine[0]
            else:  # woven lozenges with a small flower, cloth worn paler along the middle
                mu, mv = (u-a-(c-a)//2) % 16-8, (v-(b+e)//2) % 24-12; z = abs(mu)*3+abs(mv)*2; worn = abs(u-(a+c)/2) < (c-a)*.17+math.sin(v*.11+a)*3
                col = wine[2] if z in (23, 24, 25) else wine[3] if abs(abs(mu)-8)+abs(abs(mv)-12) in (1, 2) else wine[1] if abs(abs(mu)-8)+abs(abs(mv)-12) == 0 else None
                if col is None: col = '#33233b' if worn else '#2d1e36'
            d.point((u, v), fill=col)
    for u in range(a+1, c, 2): d.line((u, b+1, u, b+2), fill='#644c40'); d.line((u, e-2, u, e-1), fill='#644c40')
# the seal of an arena: worn brass let into the slabs, dark enough to stay below every warning
for cx, cy, rad in L.get('seals', ()):
    cx, cy = cx*T+8, cy*T+8; rad *= T; q = random.Random(cx); wear = [[q.random() for _ in range(40)] for _ in range(40)]
    for v in range(int(cy-rad)-9, int(cy+rad)+10):
        for u in range(int(cx-rad)-9, int(cx+rad)+10):
            x, y = u-cx, v-cy; e = math.hypot(x, y); a = math.atan2(y, x); n = wear[(v//5) % 40][(u//5) % 40]; spoke = min(abs(x), abs(y)); dg = abs(abs(x)-abs(y))*.707; on = 0
            if abs(e-rad) < .7 or abs(e-rad+7) < .7 or abs(e-rad*.56) < .7 or abs(e-rad*.52) < .5: on = 1
            elif rad-7 < e < rad and abs((a*24/math.tau) % 1-.5) < 1.4/rad*3.8: on = 1
            elif spoke < .7 and rad*.14 < e < rad-7 or dg < .5 and rad*.56 < e < rad-7: on = 1
            for bx, by in ((0, -1), (1, 0), (0, 1), (-1, 0)):
                m_, n_ = abs(x-bx*rad*.78), abs(y-by*rad*.78)
                if m_+n_ < 7: on = 1 if m_+n_ > 5 or m_ < .7 or n_ < .7 else 2
            w = (0, 0, 3, 4, 5, 5.5, 6, 6.5, 7, 8, 10, 11)[int(y+6)] if -6 <= y < 6 else 0  # a small bell in the middle
            if e < rad*.14+2: on = 1 if abs(e-rad*.14-1) < .8 or w and abs(x) <= w*.8 else 2
            if on == 1 and n > .14: ground.putpixel((u, v), ((104, 80, 66) if n > .55 else (82, 64, 62))+(255,)); g_[u, v+1] = (24, 20, 36, 255) if g_[u, v+1][0] < 80 else g_[u, v+1]
            elif on == 2: g_[u, v] = (34, 27, 48, 255)
dress(ground, body, L)
for m in L['landmarks']:
    if m['art'] in LM.FLOOR: LM.FLOOR[m['art']](ground, int(m['at'][0]*T), int(m['at'][1]*T))
# --- wall fronts, drawn per run so that the courses go on without a seam
left = set(front)
while left:
    c = min(left, key=lambda c: (c[1], c[0])); x0 = x1 = c[0]; y0 = y1 = c[1]
    while front.get((x0, y1+1)) and (x0, y1+1) not in body and front[x0, y1+1] < front[x0, y1]: y1 += 1
    col = lambda x: [(x, y) for y in range(y0, y1+1)]
    while all(q in left for q in col(x1+1)) and front[x1+1, y1] == 1 and (x1+1, y0-1) not in front: x1 += 1
    left -= {q for x in range(x0, x1+1) for q in col(x)}
    S.face(ground, x0*T, y0*T, x1*T+15, y1*T+15, R)
    if (x0-1, y1) in body: S.quoin(ground, x0*T, y0*T, y1*T+15, -1)
    if (x1+1, y1) in body: S.quoin(ground, x1*T+15, y0*T, y1*T+15, 1)
# a front that stands behind its neighbour lies in its shadow
for (x, y) in front:
    for a in (-1, 1):
        if (x+a, y) in top:
            for o, k in ((0, .3), (1, .5), (2, .7), (3, .85)):
                u = x*T+(o if a < 0 else 15-o)
                for v in range(y*T, y*T+16): r, g, bl, _ = ground.getpixel((u, v)); ground.putpixel((u, v), (int(r*k), int(g*k), int(bl*k), 255))
# --- coping: closed around every corner
for (x, y) in cap:
    px, py = x*T, y*T; near8 = lambda a, b: (x+a, y+b) in kept
    flat = near8(0, -1) or near8(0, 1); up = near8(-1, 0) or near8(1, 0); corner = not flat and not up or flat and up
    d.rectangle((px, py, px+15, py+15), fill=S.RAMP[5])
    if corner: d.rectangle((px+3, py+3, px+12, py+12), fill=S.RAMP[6]); d.line((px+3, py+3, px+12, py+3), fill=S.RAMP[7]); d.line((px+3, py+13, px+12, py+13), fill=S.RAMP[3]); d.line((px+13, py+3, px+13, py+13), fill=S.RAMP[3])
    else:
        run, line, o, lo = (x*T, y, px, py) if flat else (y*T, x, py, px); q = random.Random(line*131+(7 if flat else 0)); at = -q.randrange(0, 20)
        while at < run+T:
            w = q.choice((11, 14, 18, 22, 27)); tone = q.choice((4, 5, 5, 5, 6)); chip = q.random()
            for i in range(max(at, run), min(at+w, run+T)):
                e_ = 2 if i == at else tone+1 if i == at+1 else tone-1 if i == at+w-1 else tone; u = o+i-run
                d.line((u, py, u, py+15) if flat else (px, u, px+15, u), fill=S.RAMP[e_])
                if chip < .22 and 3 < i-at < 7:  # broken edge
                    v = (i-at) % 3; d.line((u, py+10+v, u, py+15) if flat else (px+10+v, u, px+15, u), fill=S.RAMP[2])
                elif chip > .8 and 4 < i-at < 9: d.line((u, py+5, u, py+6) if flat else (px+5, u, px+6, u), fill=S.RAMP[tone+1])
            at += w
    for k, (a, b) in enumerate(N):
        ed = lambda o, c: d.line({0: (px, py+o, px+15, py+o), 1: (px+15-o, py, px+15-o, py+15), 2: (px, py+15-o, px+15, py+15-o), 3: (px+o, py, px+o, py+15)}[k], fill=S.RAMP[c])
        if near8(a, b): ed(0, 0); ed(1, 8 if k in (0, 3) else 7); ed(2, 6)
        elif (x+a, y+b) not in cap: ed(0, 1); ed(1, 4)
for (x, y) in cap:  # the same lines around corners that only touch diagonally
    px, py = x*T, y*T; k2 = lambda a, b: (x+a, y+b) in kept
    for a in (-1, 1):
        for b in (-1, 1):
            if k2(a, b) and not k2(a, 0) and not k2(0, b):
                for o, c in ((2, 6), (1, 8), (0, 0)):
                    u = px if a < 0 else px+15; v = py if b < 0 else py+15; d.rectangle((min(u, u-a*o), min(v, v-b*o), max(u, u-a*o), max(v, v-b*o)), fill=S.RAMP[c])
            if (x+a, y+b) not in cap and not k2(a, b) and (x+a, y) in cap and (x, y+b) in cap: d.point((px if a < 0 else px+15, py if b < 0 else py+15), fill=S.RAMP[1])
IVY = ('#18211c', '#263626', '#364a2c', '#52623a')
for (x, y) in sorted(cap):
    if (x, y+1) in front and random.Random(x*17+y*5).random() < .1:
        q = random.Random(x+y*50)
        for s_ in range(q.randrange(2, 5)):
            u = x*T+q.randrange(0, 20); v = y*T+q.randrange(0, 6); n = q.randrange(4, 9)
            for i in range(n):
                r = 3 if i < n*.45 else 2 if i < n*.8 else 1; d.rectangle((u-r, v, u+r, v+2), fill=IVY[0]); d.rectangle((u-r+1, v-1, u+r-1, v+1), fill=IVY[1])
                d.point(((u-r+1, v), (u+r-2, v-1)), fill=IVY[2]); d.point((u+q.randrange(-1, 2), v), fill=IVY[3]); v += 3; u += q.choice((-1, 0, 0, 1))
# --- water: a stone edge with depth, and stone bridges with kerbs and an arch
for (x, y), t in body.items():
    px, py = x*T, y*T
    if wet(t) and not wet(body.get((x, y-1))) and body.get((x, y-1)) != 'bridge':
        S.face(ground, px, py, px+15, py+9, R, mould=False, base=False, shade=(2, 2, 2, 2)); d.line((px, py+10, px+15, py+10), fill='#3f5f8f')
    if t == 'bridge':
        for k, b in ((0, -1), (1, 1)):
            if wet(body.get((x, y+b))) or wet(body.get((x-1, y+b))) or wet(body.get((x+1, y+b))) or body.get((x, y+b)) is not None and body.get((x, y+b)) != 'bridge':
                v = py if b < 0 else py+10; d.rectangle((px, v, px+15, v+5), fill=S.RAMP[6]); d.line((px, v, px+15, v), fill=S.RAMP[9 if b > 0 else 8]); d.line((px, v+5, px+15, v+5), fill=S.RAMP[1]); d.line((px, v+1, px, v+4), fill=S.RAMP[3])
for (x, y), t in body.items():
    if wet(t) or t == 'bridge': continue
    px, py = x*T, y*T; w4 = [wet(body.get((x+a, y+b))) for a, b in N]
    for k, r in enumerate(((px, py, px+15, py+6), (px+9, py, px+15, py+15), (px, py+9, px+15, py+15), (px, py, px+6, py+15))):
        if w4[k]: S.block(d, *r, 5, random.Random(x*3+y)); d.rectangle({0: (px, py+7, px+15, py+7), 1: (px+8, py, px+8, py+15), 2: (px, py+8, px+15, py+8), 3: (px+7, py, px+7, py+15)}[k], fill=S.RAMP[1])
    for a in (-1, 1):
        for b in (-1, 1):
            if wet(body.get((x+a, y+b))) and not wet(body.get((x+a, y))) and not wet(body.get((x, y+b))) and 'bridge' not in (body.get((x+a, y)), body.get((x, y+b))):
                u = px if a < 0 else px+9; v = py if b < 0 else py+9; d.rectangle((u-(a > 0), v-(b > 0), u+6+(a < 0), v+6+(b < 0)), fill=S.RAMP[1]); S.block(d, u, v, u+6, v+6, 6, R)
spans = {}
for (x, y), t in body.items():
    if wet(t) and body.get((x, y-1)) == 'bridge': spans.setdefault(y, []).append(x)
for y, xs in spans.items():
    x0, x1 = min(xs)*T, max(xs)*T+15; S.face(ground, x0, y*T, x1, y*T+17, R, mould=False, base=False, shade=(3, 3, 3, 3)); m = (x0+x1)/2; rx = (x1-x0)/2-7
    d.ellipse((m-rx-3, y*T+1, m+rx+3, y*T+34), fill=S.RAMP[7]); d.rectangle((x0, y*T+18, x1, y*T+36), fill=(0, 0, 0)); im_ = tex['water']
    for c_ in range(min(xs), max(xs)+1):
        for r_ in (1, 2): tile('water', c_, y+r_)
    for v in range(y*T+4, y*T+18):
        h = (y*T+18-v)/14; w = int(rx*math.sqrt(max(0, 1-h*h))); d.line((m-w, v, m+w, v), fill=S.RAMP[0])
        for q in (m-w-1, m+w+1): z = 1 if q > m else -1; d.line((int(q), v, int(q)+2*z, v), fill=S.RAMP[7 if v % 5 else 2])
    d.line((x0, y*T+18, x1, y*T+18), fill='#3f5f8f')
# --- contact shadows, shores
sh = Image.new('RGBA', ground.size); s = ImageDraw.Draw(sh)
for (x, y), t in body.items():
    px, py = x*T, y*T
    for k, (a, b) in sorted(enumerate(N), key=lambda t_: t_[0] == 2):
        out = (x+a, y+b) not in body if not wet(t) else not wet(body.get((x+a, y+b))) and k != 0 and body.get((x+a, y+b)) != 'bridge'
        if not out: continue
        line = lambda o, c, w=1: s.rectangle({0: (px, py+o, px+15, py+o+w-1), 1: (px+16-o-w, py, px+15-o, py+15), 2: (px, py+16-o-w, px+15, py+15-o), 3: (px+o, py, px+o+w-1, py+15)}[k], fill=c)
        if wet(t): line(0, '#171329ee', 3); line(3, '#6a6486'); line(4, '#100b1b70', 3)
        else: line(0, '#100b1bb0', 2); line(2, '#100b1b60', 3); line(5, '#100b1b30', 3)
ground.alpha_composite(sh)
for (x, y), t in body.items():  # sills where the bridge meets the floor
    if t != 'bridge': continue
    for a in (-1, 1):
        if body.get((x+a, y)) == 'stone': u = x*T if a < 0 else x*T+9; d.rectangle((u-(a > 0), y*T, u+6+(a < 0), y*T+15), fill=S.RAMP[1]); S.block(d, u, y*T, u+6, y*T+14, 4, R)
# parapets
for x0, y0, x1, y1 in dict(L['surfaces']).get('bridge', []):
    for v, b in ((y0*T, -1), (y1*T+15, 1)):
        if not any((x, (y0-1) if b < 0 else y1+1) in body for x in range(x0, x1+1)): continue
        t = v-8 if b < 0 else v-11; a, c = x0*T+4, x1*T+11; S.face(ground, a, t+5, c, t+13, R, mould=False, base=False, shade=(3, 3, 3, 4)); d.rectangle((a, t, c, t+5), fill=S.RAMP[6]); d.line((a, t, c, t), fill=S.RAMP[9]); d.line((a, t+5, c, t+5), fill=S.RAMP[2]); d.line((a, t+14, c, t+14), fill=S.RAMP[0])
        for u in range(a+20, c-8, 20): d.line((u, t+1, u, t+4), fill=S.RAMP[3])
        for u in (a-4, c-7):
            d.rectangle((u, t-6, u+11, t+15), fill=S.RAMP[0]); S.block(d, u+1, t+3, u+10, t+14, 4, R); d.rectangle((u+1, t-5, u+10, t+2), fill=S.RAMP[6]); d.line((u+1, t-5, u+10, t-5), fill=S.RAMP[9]); d.rectangle((u+4, t-3, u+7, t), fill=S.RAMP[8])
# --- landmarks: one large thing per room. The wall steps up behind it where the room has nothing above
def gable(x0, x1, top_, foot):
    """the wall between two cells rises to a low point, with the same coping as everywhere"""
    a, c, b, e = x0*T, x1*T+15, foot*T-1, (foot-3)*T; m_ = (a+c)/2; w = c-a+1; h = b-top_*T+1; im = Image.new('RGBA', (w, h)); S.face(im, 0, -24, w-1, h-1, R, mould=False); rise = min(20, (c-a)//7)
    sh_ = Image.new('L', (w, h)); q = ImageDraw.Draw(sh_); q.polygon(((0, h-1), (0, rise), (w*.3, rise*.45), (w/2-5, 0), (w/2+4, 0), (w*.7, rise*.45), (w-1, rise), (w-1, h-1)), fill=255)
    for v in range(h):  # over the old coping and above: new coping along the edge
        for u in range(w):
            if sh_.getpixel((u, v)) and v+top_*T < e:
                o = next((j for j in range(10) if u-j < 0 or u+j >= w or v-j < 0 or not sh_.getpixel((u, v-j)) or not sh_.getpixel((max(0, u-j), v)) or not sh_.getpixel((min(w-1, u+j), v))), 99)
                if o < 11: side = u-o <= 0 or u+o >= w-1; joint = (v if side and v > rise+9 else u) % 17 == 5; im.putpixel((u, v), S.RGB[1 if o < 2 else 8 if o == 2 else 2 if o == 9 or joint else 7 if o == 8 else 5]+(255,))
    ground.paste(im, (a, top_*T), sh_); SOLID.append((a, top_*T, c, b))
for x, y in L.get('hooks', ()):  # a beam in the wall that carries a chain
    x = int((x+PX)*T); y = (y+PY)*T; d.rectangle((x-13, y-9, x+12, y+3), fill=S.RGB[0]); S.block(d, x-12, y-8, x+11, y+1, 5, R); d.rectangle((x-4, y+2, x+3, y+9), fill=S.RGB[0]); d.rectangle((x-3, y+2, x+2, y+7), outline=S.BRONZE[5]); d.line((x-3, y+2, x-3, y+7), fill=S.BRONZE[6])
SOLID = []; SKULL = Image.open(os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'masonry', 'stair_skull.png')).convert('RGBA')
for m in L['landmarks']:
    if m['art'] in LM.FLOOR or m['art'] == 'seal': continue  # the seal of the boss is drawn with the floor
    x, y = m['at']; im = LM.skull_stair(SKULL.crop((18, 40, 54, 96))) if m['art'] == 'skull_stair' else LM.WALL[m['art']]()
    if 'gable' in m: gable(*m['gable'], y)
    u, v = int(x*T)-im.width//2, int((y-m.get('lift', 0))*T)-im.height+m.get('drop', 0)
    sh_ = Image.new('RGBA', im.size, (8, 6, 16, 0)); sh_.putalpha(im.getchannel('A').point(lambda v: v*110//255))  # its shadow on the wall
    for o in ((2, 3), (4, 5)):
        if not m.get('drop') and not m.get('flat'): ground.alpha_composite(sh_.crop((0, 0, im.width, im.height-o[1])), (u+o[0], v+o[1]))
    ground.alpha_composite(im, (u, v))
# --- enemy passages: stairs that go down into the dark, with a stone sill at the room
for x0, y0, x1, y1 in dict(L['surfaces'])['dark']:
    my, mx = (y0+y1)//2, (x0+x1)//2; side = next(k for k, c in enumerate(((mx, y0-1), (x1+1, my), (mx, y1+1), (x0-1, my))) if body.get(c) not in (None, 'dark', 'pool'))
    a, b, c, e = x0*T, y0*T, x1*T+15, y1*T+15; deep = (c-a if side in (1, 3) else e-b)+1; n = 0; at = 0
    while at < deep:
        w = 9 if at == 0 else 7; k = max(0, 1-at/(deep*.92)); col = lambda i: mix(S.RGB[i], 1-k); u, v = at, min(at+w, deep)-1
        r = lambda u, v: {3: (a+u, b, a+v, e), 1: (c-v, b, c-u, e), 0: (a, b+u, c, b+v), 2: (a, e-v, c, e-u)}[side]
        d.rectangle(r(u, v), fill=col(6 if at == 0 else 3)); d.rectangle(r(u, u+1), fill=col(8 if at == 0 else 7)); d.rectangle(r(v-1, v), fill=col(1) if k else VOID)
        q = min(15, 2+n*3)  # the walls close in on the lower steps
        if n:
            for o in (0, 1): u_ = r(u, v); d.rectangle((u_[0], u_[1] if not o else u_[3]-q, u_[2], u_[1]+q if not o else u_[3]) if side in (1, 3) else (u_[0] if not o else u_[2]-q, u_[1], u_[0]+q if not o else u_[2], u_[3]), fill=mix(S.RGB[1], .4))
        for z in range(13+n*5 % 11, (e-b if side in (1, 3) else c-a), 23):
            q = r(u+1, v-2); d.line((q[0], b+z, q[2], b+z) if side in (1, 3) else (a+z, q[1], a+z, q[3]), fill=col(2))
        at += w; n += 1
# --- props
FLAT = {'coins', 'chips', 'moss', 'leaves', 'pages', 'bones', 'planks', 'drain', 'sconce', 'banner', 'window', 'spout', 'rose', 'lion', 'hatch', 'books'}
WALL = {'sconce', 'banner', 'window', 'spout', 'rose', 'lion'}
block = {(x, y): not stone((x, y)) for y in range(H) for x in range(W)}
MUTE = {'banner', 'pew', 'pew_broken', 'barrel', 'crate'}
def mute(im):
    # red belongs to attack warnings: wine instead of red
    im = im.copy(); p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = p[x, y]
            if a and r > 1.7*g and r > 1.25*b and r > 60: p[x, y] = (int(r*.72), int(g*.9), int(b*.95+6), a)
    return im
OLD = {'pump', 'gear', 'winch', 'hoist', 'valve', 'hatch', 'drain', 'lion', 'weight_raised', 'wheel', 'pipes', 'pulley'}  # brass and orange chains become old bronze
HERE = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'masonry')
def art(k):
    f = f'{HERE}/{k}.png'
    im = S.regrade(Image.open(f if os.path.exists(f) else f"{V}/{meta[k]['src']}"), 1 if os.path.exists(f) else .92)
    return S.age(im) if k in OLD else im
def portal(cx, by, w, h):
    """the wall steps up around a door, so that the arch stands in masonry"""
    x0, y0, x1, y1 = cx-w//2-6, by-h-4, cx+w//2+5, by-7
    if any((x//T, y//T) in body for x in (x0, x1) for y in range(y0, y1-T, 8)): return False
    row = (y1-8)//T; l = x0//T; r = x1//T; fl = fr = True
    while (l-1, row) in front: l -= 1
    while (r+1, row) in front: r += 1
    if x0-l*T < 30: x0 = l*T; fl = (l-1, row) in body
    if r*T+15-x1 < 30: x1 = r*T+15; fr = (r+1, row) in body
    S.face(ground, x0, y0, x1, y1, R); S.quoin(ground, x0, y0, y1, -1); S.quoin(ground, x1, y0, y1, 1); a, c = x0-(2 if fl else 0), x1+(2 if fr else 0)
    d.rectangle((a, y0-9, c, y0), fill=S.RAMP[0]); d.rectangle((a+fl, y0-8, c-fr, y0-1), fill=S.RAMP[5]); d.line((a+fl, y0-8, c-fr, y0-8), fill=S.RAMP[8]); d.line((a+fl, y0-2, c-fr, y0-2), fill=S.RAMP[7])
    for x in range(x0+12, x1, 16): d.line((x, y0-7, x, y0-3), fill=S.RAMP[3])
    for ok, u, c_ in ((fl, x0-16, l-1), (fr, x1+1, r+1)):
        if ok or (c_, row) not in cap: continue
        e_ = row
        while (c_, e_-1) in cap: e_ -= 1
        v = e_*T-1; d.rectangle((u, y0-9, u+15, v), fill=S.RAMP[1])
        while v > y0-8: w = max(v-random.Random(v).choice((11, 14, 18)), y0-8); w = y0-8 if w-(y0-8) < 6 else w; S.block(d, u+1, w, u+14, v-1, 5, R); v = w
    return True
def lit(u, v, col, f):
    t = body.get((u//T, v//T))
    if t == 'tiles' or t == 'stone' and v % 16 and u % 16: c = ground.getpixel((u, v)); ground.putpixel((u, v), tuple(int(a+(b-a)*f) for a, b in zip(c, col))+(255,))
def catch(cx, cy, reach, col, k):
    """firelight on dry slabs: rings that fade from the fire outwards, strongest on the slab edges that face it. Nothing mirrors: the stones are not wet"""
    for v in range(int(cy-reach*.3), int(cy+reach*.8)+1):
        for u in range(int(cx-reach), int(cx+reach)+1):
            e = math.hypot((u-cx)/reach, (v-cy)/(reach*.8))
            if e >= 1: continue
            f = math.floor((1-e)**1.5*6+BAYER[v % 4*4+u % 4]/16)/6*k; x, y = u % 16, v % 16
            if body.get((u//T, v//T)) == 'stone' and (y == 1 and v > cy or x == 1 and u > cx+6 or x == 15 and u < cx-6): f = min(.5, f*1.9+.05*(1-e))
            if f > 0: lit(u, v, col, f)
SLANT = .3  # the moon stands in the same place for the whole abbey: every window throws its light a little to the right
def throw(cx, y0, half, rise, length, slant, k, panes, col=(112, 142, 226)):
    """the light of an opening on the floor in front of it: its own shape, the sill at the wall and the pointed top farthest away, paler the farther it falls. Returns the middle of the patch, or None"""
    hit = []
    for j in range(length):
        left_ = length-1-j; top_ = half if left_ > rise else half*(1-((rise-left_)/rise)**1.8)**.7; f = k*(1-.6*j/length); f = math.floor(f*20+.5)/20; sh_ = int(j*slant)
        for i in range(-half, half+1):
            if abs(i) > top_: continue
            u, v = cx+i+sh_, y0+j
            if body.get((u//T, v//T)) not in ('stone', 'tiles', 'rug'): continue
            q_ = .2 if panes and (abs(i) == half//3+1 or j % 15 == 14) else 1  # lead and bars keep most of the light back
            if panes and left_ < rise*1.1 and abs(math.hypot(i, left_-rise*.62)-4.2) < .6: q_ = .3
            if v % 16 == 0 or u % 16 == 0: q_ *= .5
            o = ground.getpixel((u, v)); ground.putpixel((u, v), tuple(int(x_+(w_-x_)*f*q_) for x_, w_ in zip(o, col))+(255,)); hit.append((u, v))
    return (sum(u for u, v in hit)//len(hit), sum(v for u, v in hit)//len(hit)) if hit else None
def litter():
    """what gathers along the walls and never in the middle of a room: small stones, dry petals, moss in the joints"""
    for (x, y), t in sorted(body.items()):
        side = [(a, b) for a, b in N if (x+a, y+b) in cap or (x+a, y+b) in front]
        q = random.Random(x*6151+y*3079)
        if t != 'stone' or not side or random.Random(x//3*911+y//3*577).random() > .34 or q.random() > .8: continue  # in patches, with bare wall between
        a, b = q.choice(side); kind = random.Random(x//3*37+y//3*53).choice(('stones', 'petals', 'moss', 'moss'))
        for _ in range(q.randrange(3, 8)):
            o = 2+int(abs(q.gauss(0, 3.2))); z = q.randrange(1, 14); u, v = (x*T+(o if a < 0 else 14-o), y*T+z) if a else (x*T+z, y*T+(o if b < 0 else 14-o))
            if kind == 'stones':
                w = q.randrange(1, 4); d.rectangle((u-1, v, u+w, v+2), fill='#15111f'); d.rectangle((u, v, u+w-1, v+1), fill=S.RAMP[4]); d.line((u, v, u+w-1, v), fill=S.RAMP[6])
            elif kind == 'petals': d.line((u, v, u+1, v), fill=q.choice(('#54283c', '#6a3346', '#472338'))); d.point((u+1, v+1), fill='#1d1526')
            else: d.line((u, v, u+q.randrange(1, 4), v), fill=q.choice(('#26332c', '#31422f', '#1f2a29'))); d.point((u, v-1), fill='#3c4f35')
litter()
MAT_W = LM.MAT['water'][0]; LONG = {}; props = []; light = Image.new('RGBA', ground.size); LIGHTS = []
def glow(x, y, r, c, top=62):
    global light
    LIGHTS.append(dict(x=x, y=y, r=r, colour='#%02x%02x%02x' % c))
    g = Image.new('RGBA', (2*r, 2*r)); p = g.load()
    for b in range(2*r):
        for a in range(2*r):
            e = math.hypot((a-r)/r, (b-r)/(r*.8))
            if e < 1: p[a, b] = c+(int(round(top*(1-e)**1.6/3)*3),)
    light.alpha_composite(g, (max(0, x-r), max(0, y-r)), (max(0, r-x), max(0, r-y)))
for k, x, y in sorted(L['props'], key=lambda p: p[2]):
    m = meta[k]; w, h = m['width'], m['height']; cx = x*T+8; by = y*T+14; solidc = []
    wallp = k in WALL or k.startswith(('iron_', 'oak_', 'seal_', 'stair_')) and not k.endswith('_side') or k in ('bookcase', 'burial_bay', 'ossuary')
    if wallp: by = y*T+(6 if k not in WALL else 2)
    if k.endswith('_side'): by += 21
    im = art(k); w, h = im.size; ghost = (k, x, y) in GHOSTS
    hang = k == 'weight_raised'
    if k in MUTE: im = mute(im)
    if k.startswith(('iron_', 'oak_', 'seal_', 'stair_skull', 'stair_light')) and not ghost and not k.endswith('_side') and not portal(cx, by, w, h):  # no room above: shorter posts
        n_ = Image.new('RGBA', (w, h)); n_.paste(im.crop((0, 0, w, h-30)), (0, 8)); n_.paste(im.crop((0, h-22, w, h)), (0, h-22)); im = n_
    if k not in FLAT and not hang and not ('_open' in k or k.startswith('stair')):
        half = 1 if w >= 48 else 0
        for a in range(-half, half+1):
            if stone((x+a, y)): block[x+a, y] = True; solidc.append([x+a, y])
    e = dict(name=k, x=cx-w//2, y=by-h, w=w, h=h, foot=by, solid=solidc, layer='ground' if k in FLAT or wallp or ghost else 'sorted')
    if hang:  # the chain runs up into the dark, so the weight can hang high before it falls
        c = im.crop((0, 17, w, 27)); l = Image.new('RGBA', (w, h+80)); l.paste(im.crop((0, 17, w, h)), (0, 97))
        for i in range(10): l.paste(c, (0, 87-10*i))
        a = l.getchannel('A').load(); q = l.load()
        for b in range(48):
            for t in range(w): q[t, b] = q[t, b][:3]+(int(a[t, b]*(b//6)/8),)
        im = l; e.update(y=by-h-80, h=h+80, layer='above'); LONG[k] = im
    props.append(e)
    if k == 'banner': continue  # waves in the game, see animated
    if e['layer'] == 'ground' and not ghost: ground.alpha_composite(im, (e['x'], e['y']))
    if k == 'spout':  # its water falls all the way into the pool
        q_ = MAT_W; y1 = by
        while body.get((cx//T, y1//T)) != 'pool' and y1 < by+40: y1 += 1
        y1 += 13
        for u in range(-3, 3):
            for v in range(by-3, y1+1): ground.putpixel((cx+u, v), q_[2 if u in (-3, 2) else 5 if (v*3+u*5) % 11 < 3 else 4]+(255,))
        d.line((cx-7, y1+1, cx+6, y1+1), fill=q_[4]); d.line((cx-4, y1, cx+3, y1), fill=q_[6]); d.line((cx-9, y1+3, cx-4, y1+3), fill=q_[3]); d.line((cx+3, y1+3, cx+9, y1+3), fill=q_[3])
    floor0 = by  # first row of floor in front of a thing on the wall
    while floor0 < by+60 and (cx//T, floor0//T) not in body: floor0 += 1
    if k == 'window':
        at = throw(cx, floor0+5, 12, 20, 66, SLANT, .42, True)
        if at: glow(*at, 50, (104, 134, 232), 50)  # also lights whoever stands in it
    if k == 'stair_light':  # the way out: daylight falls down the stairs straight into the hall
        at = throw(cx, floor0+2, 15, 24, 74, SLANT, .4, False, (136, 160, 232))
        if at: glow(*at, 64, (122, 150, 236), 54)
    if k == 'seal_shut': glow(cx, by-h//2+6, 30, (70, 170, 190), 40)  # only the stone in the seal glows
    fire = dict(brazier=(50, .3), candelabra=(34, .26), waypost=(32, .24), bell_frame=(30, .2), sconce=(36, .26), candles=(24, .24)).get(k)
    if fire: catch(cx, floor0+2 if k == 'sconce' else by-2, fire[0], (255, 150, 74), fire[1])
    if k in ('sconce', 'brazier', 'candles', 'candelabra', 'waypost', 'bell_frame'): glow(cx, by-12, (84 if k == 'brazier' else 52), (255, 150, 60), 78 if k == 'brazier' else 62)
for m_ in L['landmarks']:  # the round window throws its own shape: petals of light, a little to the right like every other
    if m_['art'] != 'rose_window': continue
    im = LM.rose_window(); n = im.width; cx, y0 = int(m_['at'][0]*T), m_['at'][1]*T+8; hit = []
    for v in range(72):
        for u in range(-50, 51):
            a, b = int(n/2+u), int(n-1-v*n/72); r_, g, b_, al = im.getpixel((min(n-1, max(0, a)), b)); x, y = cx+u+int(v*SLANT), y0+v
            if not al or b_ < 100 or b_ < r_*1.25 or body.get((x//T, y//T)) not in ('stone', 'tiles', 'rug'): continue
            k = math.floor(.6*(1-.45*v/72)*20)/20*(.5 if x % 16 == 0 or y % 16 == 0 else 1); o = ground.getpixel((x, y)); ground.putpixel((x, y), tuple(int(p_+(q_-p_)*k) for p_, q_ in zip(o, (112, 142, 226) if g > r_ else (140, 122, 206)))+(255,)); hit.append((x, y))
    glow(sum(x for x, y in hit)//len(hit), sum(y for x, y in hit)//len(hit), 84, (104, 134, 232), 54)
os.makedirs(OUT, exist_ok=True); ground.convert('RGB').save(f'{OUT}/Ground.png')
# light falls on floor and walls only, not into the void
m = Image.new('L', ground.size, 0); q = ImageDraw.Draw(m)
for (x, y) in list(kept)+list(cap): q.rectangle((x*T, y*T, x*T+15, y*T+15), fill=255)
for s_ in SOLID: q.rectangle(s_, fill=255)
blank = Image.new('RGBA', ground.size); light = Image.composite(light, blank, m); light.save(f'{OUT}/Light.png')
full = ground.copy(); os.makedirs(f'{OUT}/props', exist_ok=True)
for e in sorted(props, key=lambda e: e['foot']):
    if e['layer'] != 'ground':
        im = LONG.get(e['name']) or art(e['name']); im = mute(im) if e['name'] in MUTE else im
        im.save(f"{OUT}/props/{e['name']}.png"); full.alpha_composite(im, (e['x'], e['y']))
if any(e['name'] == 'chest_locked' for e in props): art('chest_open').save(f'{OUT}/props/chest_open.png')
# --- what moves: strips from ../animated, drawn over the still picture
ALIVE = json.load(open(os.path.join(os.path.dirname(HERE), 'animated', 'animated.json'))); moving = []
for e in props:
    n = e['name'] if e['name'] == 'banner' else 'fire_'+e['name']
    if n not in ALIVE: continue
    i = ALIVE[n]; cw, ch = i['cell']; moving.append(dict(strip=n, layer='ground' if e['layer'] == 'ground' else 'sorted', foot=[e['x']+e['w']/2, e['foot']])); f = Image.open(os.path.join(os.path.dirname(HERE), 'animated', i['sheet'])); full.alpha_composite(f.crop((0, 0, cw, ch)), (e['x']+e['w']//2-cw//2, e['foot']-ch))
pools = []
for a, b, c, e in dict(L['surfaces']).get('pool', []):  # only open water, without the edges and the rows under a bridge
    for run in [[y for y in range(b, e+1) if body.get((a, y)) == 'pool']]:
        while run:
            n = next((j for j in range(1, len(run)) if run[j] != run[j-1]+1), len(run)); u, v = run[0], run[n-1]; run = run[n:]
            x0, x1 = a*T+7, c*T+9; y0 = u*T+(20 if body.get((a, u-1)) == 'bridge' else 12); y1 = (v+1)*T-(10 if body.get((a, v+1)) == 'bridge' else 7); pools.append([x0, y0, x1, y1])
full.alpha_composite(light); full.convert('RGB').save(f'{OUT}/Preview.png')
# --- file for the game: metres, x right, y up, origin bottom left
LOW = {'pew', 'pew_broken', 'candles', 'candelabra', 'urns', 'desk', 'lectern', 'grave', 'coffin', 'chest_locked', 'pilgrim_closed', 'crate', 'barrel', 'scroll_crate', 'brazier'}
pt = lambda c: [c[0]+.5, H-c[1]-.5]
rc = lambda r: dict(x=r[0], y=H-r[3]-1, w=r[2]-r[0]+1, h=r[3]-r[1]+1)
px = lambda x, y: [round(x/T, 3), round(H-y/T, 3)]
js = dict(id=L['id'], name=L['name'], units='metres, x right, y up, origin bottom left, 16 px = 1 m', size=[W, H], start=pt(L['start']), exit=pt(L['exit']), route_long=[pt(p) for p in L['route_long']], route_short=[pt(p) for p in L['route_short']])
js['rooms'] = [dict(r, rect=rc(r['rect']), entry=pt(r['entry'])) for r in L['rooms']]
ok4 = lambda c: all(not block.get((c[0]+a, c[1]+b), True) for a in (0, 1) for b in (0, 1))
for r, q in zip(js['rooms'], L['rooms']):
    ex, ey = q['entry']; x0, y0, x1, y1 = q['rect']
    c = sorted(((x, y) for x in range(x0, x1) for y in range(y0, y1) if ok4((x, y))), key=lambda c: (c[0]-ex)**2+(c[1]-ey)**2); four = []
    for a in c:
        if all(max(abs(a[0]-b[0]), abs(a[1]-b[1])) >= 2 for b in four): four.append(a)
        if len(four) == 4: break
    r['places'] = [[a+1, H-b-1] for a, b in four]
js['openings'] = [dict(o, rect=rc(o['rect'])) for o in L['openings']]; js['stairs'] = [dict(s, at=pt(s['at'])) for s in L['stairs']]
def walkdist(c0):
    d = {c0: 0}; q = [c0]
    for c in q:
        for a, b in N:
            n = (c[0]+a, c[1]+b)
            if n not in d and not block.get(n, True) and body.get(n) != 'dark': d[n] = d[c]+1; q.append(n)
    return d
def sleepers(e, n=14):
    """places for the first group, asleep: room for a brute, at least 9 m of walking from the entry, 5 m from the other openings, 3 m from where later groups come in"""
    x0, y0, x1, y1 = e['zone']; room = next(r for r in L['rooms'] if r['id'] == e['id']); w = walkdist(tuple(room['entry']))
    far = [((o['rect'][0]+o['rect'][2])/2, (o['rect'][1]+o['rect'][3])/2) for o in L['openings'] if e['id'] in (o['a'], o['b'])]
    gate = [c for g in e['gates'] for c in L['gates'][g]['cells']]; near = lambda c, ps, m: any(math.hypot(c[0]-p[0], c[1]-p[1]) < m for p in ps)
    c = [(x, y) for x in range(x0, x1+1) for y in range(y0, y1+1) if all(not block.get((x+a, y+b), True) for a in (-1, 0, 1) for b in (-1, 0, 1)) and w.get((x, y), 0) >= 9 and math.hypot(x-room['entry'][0], y-room['entry'][1]) >= 8.2 and not near((x, y), far, 5) and not near((x, y), gate, 3)]
    mx, my = sum(a for a, b in c)/len(c), sum(b for a, b in c)/len(c); out = []
    for a in sorted(c, key=lambda a: (a[0]-mx)**2+(a[1]-my)**2):
        if not near(a, out, 2.2): out.append(a)
        if len(out) == n: break
    return out
js['encounters'] = [dict(e, **({'boss': pt(sh2(e['boss']))} if 'boss' in e else {}), zone=rc(e['zone']), sleepers=[pt(c) for c in sleepers(e)]) for e in L['encounters']]
js['gates'] = [dict(id=k, kind=g['kind'], facing=g['facing'], points=[pt(c) for c in g['cells']], **({'door': pt(g['door'])} if 'door' in g else {})) for k, g in L['gates'].items()]
js['weight'] = dict(chain=pt(L['weight']['prop']), landing=rc(L['weight']['danger']))
js['props'] = [dict(name=e['name'], layer=e['layer'], foot=px(e['x']+e['w']/2, e['foot']), size=[e['w'], e['h']], blocks=[dict(x=a, y=H-b-1, w=1, h=1) for a, b in e['solid']], blocks_shots=bool(e['solid']) and e['name'] not in LOW) for e in props]
js['lights'] = [dict(at=px(l['x'], l['y']), radius=round(l['r']/T, 2), colour=l['colour']) for l in LIGHTS]
js['strips'] = {k: {q: v for q, v in i.items() if q != 'above'} for k, i in ALIVE.items() if any(m['strip'] == k for m in moving) or k == 'water' and pools}
js['animated'] = [dict(m, foot=px(*m['foot'])) for m in moving]
js['landmarks'] = [dict(name=m['art'], room=m['room'], foot=[round(float(m['at'][0]), 3), round(float(H-m['at'][1]), 3)]) for m in L['landmarks']]
js['water'] = [dict(x=round(a/T, 4), y=round(H-e/T, 4), w=round((c-a)/T, 4), h=round((e-b)/T, 4)) for a, b, c, e in pools]
js['walk'] = dict(cell=.5, rows_from='top', meaning='1 everybody, 2 enemies only, 0 blocked', rows=[''.join(('0' if block[x, y] else '2' if body.get((x, y)) == 'dark' else '1')*2 for x in range(W)) for y in range(H) for _ in (0, 1)])
# half cells under the stone kerb of a pool: people may stand there, puddles and spells may not be drawn there
kerb = set()
for (x, y), t in body.items():
    if wet(t) or t == 'bridge': continue
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            if (a or b) and wet(body.get((x+a, y+b))): kerb |= {(x*2+i, y*2+j) for i in (0, 1) for j in (0, 1) if (not a or i == (a > 0)) and (not b or j == (b > 0))}
js['kerb'] = dict(cell=.5, rows_from='top', meaning='1 stone kerb of a pool: draw no puddle or spell here, walking is allowed', rows=[''.join('1' if (x, y) in kerb else '0' for x in range(W*2)) for y in range(H*2)])
json.dump(js, open(f'{OUT}/floor.json', 'w'), indent=1)
print('props', len(props), 'size m', W, H)
