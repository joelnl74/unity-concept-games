"""Repaints a large figure in flat clusters: every material gets one ramp of five tones with hard steps.
The dark splits between fingers, plates and links are kept. python -I flat.py <in.png> <out.png> <cell>"""
import sys
from collections import Counter
from PIL import Image
src, out, cell = sys.argv[1], sys.argv[2], int(sys.argv[3]); INK = (26, 12, 34)
h = lambda s: [tuple(int(c[i:i+2], 16) for i in (0, 2, 4)) for c in s.split()]
RAMP = {'s': h('241c2e 453d54 6c6580 a49db4 ece6ee'), 'g': h('3c2024 754634 b47a44 e6b468 fff0bc'), 'r': h('1c0e1b 2e1424 431c2e 5a2a38 5a2a38')}
CUT = {'s': (40, 74, 118, 178), 'g': (48, 86, 130, 178), 'r': (26, 46, 72, 999)}
im = Image.open(src).convert('RGBA'); W, H = im.size; p = im.load(); lum = lambda c: .3*c[0]+.59*c[1]+.11*c[2]
body = {(x, y) for y in range(H) for x in range(W) if p[x, y][3]}; same = lambda a, b: a[0]//cell == b[0]//cell and a[1]//cell == b[1]//cell
around = lambda x, y: [(x+a, y+b) for b in (-1, 0, 1) for a in (-1, 0, 1) if (a or b) and (x+a, y+b) in body and same((x, y), (x+a, y+b))]
def kind(c):
    r, g, b = c[:3]; w = (r-b)/(max(c[:3])+12)
    return 's' if w < .2 or lum(c) < 16 else 'r' if g < r*.6 and g-b < 12 else 'g'
mat = {s: kind(p[s]) for s in body}
for _ in range(2): mat = {s: Counter([mat[s]]*3+[mat[n] for n in around(*s)]).most_common(1)[0][0] for s in body}
def groups(key, least, change):  # parts smaller than `least` join what surrounds them
    seen = set()
    for s in list(body):
        if s in seen: continue
        g = [s]; seen.add(s)
        for t in g:
            for n in around(*t):
                if n not in seen and key(n) == key(s): seen.add(n); g.append(n)
        if len(g) < least: change(g, [n for t in g for n in around(*t) if key(n) != key(s)])
def settle(g, n):  # the bell is the only large brass part, the star on the cloth the only small one; warm glints on armour are still steel
    if not n: return
    k = mat[g[0]]; c = Counter(mat[i] for i in n); most = c.most_common(1)[0][0]
    if k == 'g' and len(g) < 130 and c['r'] < len(n)*.5: new = 's'
    elif k == 'g' and len(g) >= 130 and sum(lum(p[t]) for t in g)/len(g) < 78: new = 'r'  # brown folds of the cape
    elif k == 'r' and len(g) < 260 and c['g'] > len(n)*.3 and sum(size.get(i, 0) >= 130 for i in n) > len(n)*.3: new = 'g'
    elif k == 'r' and len(g) < 40 or k == 's' and len(g) < 30: new = most
    else: return
    for t in g: mat[t] = new
size = {}
for _ in range(2): groups(mat.get, 99999, lambda g, n: [size.__setitem__(t, len(g) if mat[t] == 'g' else 0) for t in g]); groups(mat.get, 99999, settle)
size.clear(); groups(mat.get, 99999, lambda g, n: [size.__setitem__(t, len(g) if mat[t] == 'g' else 0) for t in g]); ember = set()
for cy in range(H//cell):
    for cx in range(W//cell):
        here = [s for s in body if s[0]//cell == cx and s[1]//cell == cy]; big = max((size[s] for s in here), default=0)
        if big < 130: continue
        bell = [s for s in here if size[s] == big]; x0, x1, y0, y1 = min(s[0] for s in bell), max(s[0] for s in bell), min(s[1] for s in bell), max(s[1] for s in bell)
        for s in here:
            if mat[s] == 'g' and size[s] != big and lum(p[s]) < 132: mat[s] = 'r'  # lit folds of the cloth, only the star stays gold
            if x0 <= s[0] <= x1 and y0-16 <= s[1] <= y0+6 and kind(p[s]) != 's': mat[s] = 'g'  # ring and crown
            if x0 <= s[0] <= x1 and y0 <= s[1] <= y1 and mat[s] == 'g' and p[s][0] > 195 and p[s][1] < 150 and p[s][2] < 80: ember.add(s)
orig = {s: (p[s][0]-p[s][2])/(max(p[s][:3])+12) > .3 and lum(p[s]) > 88 for s in body}; L = {s: lum(p[s]) for s in body}; soft = {}
for s in body:
    if len([1 for a in range(-2, 3) for b in range(-2, 3) if (s[0]+a, s[1]+b) in body]) < 17: soft[s] = L[s]; continue  # spikes, links and fingers stay sharp
    v = sorted([L[s]]*3+[L[n] for n in around(*s)]); soft[s] = v[len(v)//2] if abs(L[s]-v[len(v)//2]) < 24 else L[s]
tone = {s: sum(soft[s] > c for c in CUT[mat[s]]) if soft[s] > (21 if mat[s] != 's' else 27) else -1 for s in body}
groups(lambda s: (tone[s], mat[s]), 4, lambda g, n: [tone.__setitem__(t, Counter(tone[i] for i in n).most_common(1)[0][0]) for t in g] if n and tone[g[0]] not in (4, -1) else None)
for s in body: p[s] = (INK if tone[s] < 0 else RAMP[mat[s]][tone[s]])+(255,)
import math
if H//cell > 3:  # seen from behind: the cape hangs in folds from the shoulders, dark wine, so that it never reads as a warning
    for cx in range(W//cell):
        cape = [s for s in body if s[0]//cell == cx and s[1]//cell == 3 and mat[s] == 'r']
        if len(cape) < 200: continue
        y0, y1 = min(y for _, y in cape), max(y for _, y in cape); rows = {}
        for x, y in cape: rows.setdefault(y, []).append(x)
        for x, y in cape:
            a, b = min(rows[y]), max(rows[y]); u = (x-a)/max(1, b-a); t = (y-y0)/max(1, y1-y0)
            w = math.sin(u*math.pi*7+math.sin(t*2.6+cx)*.9)*(.35+.65*t); z = 2 if w > .52 else 0 if w < -.5 else 1
            if u < .07 or u > .93: z = 0
            if t < .1: z = 2 if z else 1
            if t > .9 and z < 2: z = 0
            if tone[x, y] >= 0: p[x, y] = RAMP['r'][z+(1 if z == 2 and u < .5 else 0)]+(255,)
for s in ember: p[s] = (255, 122, 36, 255)
for x, y in body:
    if any((x+a, y+b) not in body or not same((x, y), (x+a, y+b)) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))): p[x, y] = INK+(255,)
im.save(out); print(out, len(im.getcolors(999)), 'colours')
