"""Builds one floor: layer pictures, floor.json and a picture with everything in it.
python floor.py <package folder> <layout module> <out folder>"""
import sys, os, json, importlib, random
from PIL import Image, ImageDraw
V, MOD, OUT = sys.argv[1:4]; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
L = importlib.import_module(MOD).L; W, H = L['size']; PX, PY, PR, PB = L['pad']; T = 16; R = random.Random(7)
def sh4(r): return [r[0]+PX, r[1]+PY, r[2]+PX, r[3]+PY]
def sh2(p): return (p[0]+PX, p[1]+PY)
# the camera stops 9 m beside and 7 m above and below the floor: move everything by the padding
W += PX+PR; H += PY+PB
L['surfaces'] = [(z, [sh4(r) for r in rs]) for z, rs in L['surfaces']]; L['props'] = [(k, x+PX, y+PY) for k, x, y in L['props']]
for k in ('start', 'exit'): L[k] = sh2(L[k])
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
tex = {n: Image.open(f'{V}/textures/{n}.png').convert('RGBA') for n in ('slate', 'ashlar', 'water', 'oak')}
q = tex['oak'].load()  # oak was nearly as red as an attack warning
for y in range(tex['oak'].height):
    for x in range(tex['oak'].width):
        r, g, b, a = q[x, y]; l = .3*r+.59*g+.11*b; q[x, y] = (int(r*.62+l*.38), int(g*.75+l*.3), int(b*.75+l*.28), a)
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
solid = {}
for (x, y) in body:
    for j in range(1, 5):
        if (x, y-j) in body: break
        solid[x, y-j] = j
cap = {(x, y) for y in range(H) for x in range(W) if (x, y) not in body and (solid.get((x, y), 4) == 4) and ((x, y) in solid or any((x+a, y+b) in body for a, b in N))}
# --- rock around the floor, fading into the dark
import math
near = [(x, y) for (x, y) in list(body)+list(solid)+list(cap)]; ns = set(near)
for y in range(H):
    for x in range(W):
        if (x, y) in ns: continue
        e = min((max(abs(a), abs(b)) for a in range(-3, 4) for b in range(-3, 4) if (x+a, y+b) in ns), default=9)
        if e <= 3:
            im = tex['ashlar'].crop((x % 4*T, y % 4*T, x % 4*T+T, y % 4*T+T)); k = {1: .3, 2: .2, 3: .1}[e]
            ground.paste(Image.merge('RGBA', [c.point(lambda v, b=b: int(b*(1-k)*.9+v*k)) for c, b in zip(im.split()[:3], (15, 12, 27))]+[im.split()[3]]), (x*T, y*T))
# --- floors
for (x, y), t in body.items():
    tile({'wood': 'oak', 'pool': 'water'}.get(t, 'slate'), x, y, .78 if t == 'wood' else 1 if t == 'pool' else .87)
    px, py = x*T, y*T
    if t == 'rug':
        d.rectangle((px, py, px+15, py+15), fill='#3d1f35')
        for i in range(0, 16, 2): d.point((px+(i*5+y*3) % 16, py+i), fill='#44233b')
        for k, (a, b) in enumerate(N):
            if body.get((x+a, y+b)) != 'rug':
                for o, c in ((0, '#21142b'), (1, '#7a5240'), (3, '#542a45')):
                    d.line({0: (px, py+o, px+15, py+o), 1: (px+15-o, py, px+15-o, py+15), 2: (px, py+15-o, px+15, py+15-o), 3: (px+o, py, px+o, py+15)}[k], fill=c)
# worn slabs: single slabs one step lighter or darker, never next to each other, so the floor is not a checker pattern
for (x, y), t in body.items():
    if t == 'stone' and R.random() < .07:
        im = ground.crop((x*T+1, y*T+1, x*T+15, y*T+15)); k = R.choice((.9, .93, 1.08))
        ground.paste(Image.merge('RGBA', [c.point(lambda v: min(255, int(v*k))) for c in im.split()[:3]]+[im.split()[3]]), (x*T+1, y*T+1))
    if t == 'stone' and R.random() < .035:  # hairline crack
        cx, cy = x*T+R.randrange(3, 9), y*T+2
        for i in range(R.randrange(5, 11)): d.point((cx, cy+i), fill='#241f33'); cx += R.choice((-1, 0, 1, 0))
# --- walls: cornice, three courses, plinth
for (x, y), j in solid.items():
    if (x, y) in cap: continue
    tile('ashlar', x, y, {1: .92, 2: 1, 3: .86}[j]); px, py = x*T, y*T
    if j == 1:
        d.rectangle((px, py+10, px+15, py+15), fill='#3a3350'); d.line((px, py+10, px+15, py+10), fill='#655a7c'); d.line((px, py+15, px+15, py+15), fill='#171124')
        if x % 2: d.line((px, py+11, px, py+14), fill='#241d36')
    if j == 3: d.rectangle((px, py, px+15, py+2), fill='#1b1529'); d.line((px, py+3, px+15, py+3), fill='#2a2340')
for (x, y) in cap:
    px, py = x*T, y*T; d.rectangle((px, py, px+15, py+15), fill='#4b435c')
    d.line((px+2, py+2, px+14, py+2), fill='#5d5473'); d.line((px+15, py, px+15, py+15), fill='#393248'); d.line((px, py+15, px+15, py+15), fill='#393248')
    for k, (a, b) in enumerate(N):
        if (x+a, y+b) not in cap:
            for o, c in ((0, '#1c1326'), (1, '#77698a' if k in (0, 3) else '#3b3450')):
                d.line({0: (px, py+o, px+15, py+o), 1: (px+15-o, py, px+15-o, py+15), 2: (px, py+15-o, px+15, py+15-o), 3: (px+o, py, px+o, py+15)}[k], fill=c)
    if R.random() < .16:
        cx, cy = px+R.randrange(4, 11), py+R.randrange(4, 10); d.line((cx, cy, cx+2, cy+3), fill='#332c42'); d.point((cx+3, cy+1), fill='#665d7d')
# --- contact shadows, shores
sh = Image.new('RGBA', ground.size); s = ImageDraw.Draw(sh)
for (x, y), t in body.items():
    px, py = x*T, y*T
    for k, (a, b) in enumerate(N):
        out = (x+a, y+b) not in body if not wet(t) else not wet(body.get((x+a, y+b)))
        if not out: continue
        line = lambda o, c, w=1: s.rectangle({0: (px, py+o, px+15, py+o+w-1), 1: (px+16-o-w, py, px+15-o, py+15), 2: (px, py+16-o-w, px+15, py+15-o), 3: (px+o, py, px+o+w-1, py+15)}[k], fill=c)
        if wet(t): line(0, '#171329ee', 3); line(3, '#6a6486'); line(4, '#100b1b70', 3)
        else: line(0, '#100b1bb0', 2); line(2, '#100b1b60', 3); line(5, '#100b1b30', 3)
ground.alpha_composite(sh)
# --- dark passages fade to black away from the room
for x0, y0, x1, y1 in dict(L['surfaces'])['dark']:
    for y in range(y0*T, (y1+1)*T):
        for x in range(x0*T, (x1+1)*T):
            best = 0
            for (a, b), e, n in (((x0-1, (y0+y1)//2), (x-x0*T), x1-x0+1), ((x1+1, (y0+y1)//2), ((x1+1)*T-1-x), x1-x0+1), (((x0+x1)//2, y0-1), y-y0*T, y1-y0+1), (((x0+x1)//2, y1+1), (y1+1)*T-1-y, y1-y0+1)):
                if stone((a, b)) and body[a, b] != 'dark': best = min(1, e/(n*T*.62))
            k = 1-best; k = round(k*6)/6
            r, g, bl, _ = ground.getpixel((x, y)); ground.putpixel((x, y), (int(15+(r-15)*k), int(12+(g-12)*k), int(27+(bl-27)*k), 255))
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
LONG = {}; props = []; light = Image.new('RGBA', ground.size); LIGHTS = []
def glow(x, y, r, c):
    global light
    LIGHTS.append(dict(x=x, y=y, r=r, colour='#%02x%02x%02x' % c))
    g = Image.new('RGBA', (2*r, 2*r)); p = g.load()
    for b in range(2*r):
        for a in range(2*r):
            e = math.hypot((a-r)/r, (b-r)/(r*.8))
            if e < 1: p[a, b] = c+(int(round(62*(1-e)**1.6/3)*3),)
    light.alpha_composite(g, (x-r, y-r))
for k, x, y in sorted(L['props'], key=lambda p: p[2]):
    m = meta[k]; w, h = m['width'], m['height']; cx = x*T+8; by = y*T+14; solidc = []
    wallp = k in WALL or k.startswith(('iron_', 'oak_', 'seal_', 'stair_')) and not k.endswith('_side') or k in ('bookcase', 'burial_bay', 'ossuary')
    if wallp: by = y*T+(6 if k not in WALL else 2)
    if k.endswith('_side'): by += 21
    im = Image.open(f"{V}/{m['src']}").convert('RGBA')
    hang = k == 'weight_raised'
    if k in MUTE: im = mute(im)
    if k not in FLAT and not hang and not ('_open' in k or k.startswith('stair')):
        half = 1 if w >= 48 else 0
        for a in range(-half, half+1):
            if stone((x+a, y)): block[x+a, y] = True; solidc.append([x+a, y])
    e = dict(name=k, x=cx-w//2, y=by-h, w=w, h=h, foot=by, solid=solidc, layer='ground' if k in FLAT or wallp else 'sorted')
    if hang:  # the chain runs up into the dark, so the weight can hang high before it falls
        c = im.crop((0, 17, w, 27)); l = Image.new('RGBA', (w, h+80)); l.paste(im.crop((0, 17, w, h)), (0, 97))
        for i in range(10): l.paste(c, (0, 87-10*i))
        a = l.getchannel('A').load(); q = l.load()
        for b in range(48):
            for t in range(w): q[t, b] = q[t, b][:3]+(int(a[t, b]*(b//6)/8),)
        im = l; e.update(y=by-h-80, h=h+80, layer='above'); LONG[k] = im
    props.append(e)
    if e['layer'] == 'ground': ground.alpha_composite(im, (e['x'], e['y']))
    if k in ('sconce', 'brazier', 'candles', 'candelabra', 'waypost', 'bell_frame'): glow(cx, by-12, 46 if k != 'brazier' else 62, (255, 150, 60))
    if k in ('window', 'seal_shut'): glow(cx, by+14, 46, (98, 123, 255))
os.makedirs(OUT, exist_ok=True); ground.convert('RGB').save(f'{OUT}/Ground.png')
# light falls on floor and walls only, not into the void
m = Image.new('L', ground.size, 0); q = ImageDraw.Draw(m)
for (x, y) in list(body)+list(solid): q.rectangle((x*T, y*T, x*T+15, y*T+15), fill=255)
blank = Image.new('RGBA', ground.size); light = Image.composite(light, blank, m); light.save(f'{OUT}/Light.png')
full = ground.copy(); os.makedirs(f'{OUT}/props', exist_ok=True)
for e in sorted(props, key=lambda e: e['foot']):
    if e['layer'] != 'ground':
        im = LONG.get(e['name']) or Image.open(f"{V}/{meta[e['name']]['src']}").convert('RGBA'); im = mute(im) if e['name'] in MUTE else im
        im.save(f"{OUT}/props/{e['name']}.png"); full.alpha_composite(im, (e['x'], e['y']))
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
js['walk'] = dict(cell=.5, rows_from='top', meaning='1 everybody, 2 enemies only, 0 blocked', rows=[''.join(('0' if block[x, y] else '2' if body.get((x, y)) == 'dark' else '1')*2 for x in range(W)) for y in range(H) for _ in (0, 1)])
json.dump(js, open(f'{OUT}/floor.json', 'w'), indent=1)
print('props', len(props), 'size m', W, H)
