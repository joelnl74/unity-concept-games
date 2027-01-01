"""Calms a large figure: loose warm pixels on steel join the steel around them, warm edges stay where they form a line.
python -I flat.py <in.png> <out.png> <cell>"""
import sys
from collections import Counter
from PIL import Image
src, out, cell = sys.argv[1], sys.argv[2], int(sys.argv[3]); im = Image.open(src).convert('RGBA'); W, H = im.size; p = im.load()
lum = lambda c: .3*c[0]+.59*c[1]+.11*c[2]; warm = lambda c: c[3] and (c[0]-c[2])/(max(c[:3])+12) > .3 and lum(c) > 40
body = {(x, y) for y in range(H) for x in range(W) if p[x, y][3]}; same = lambda a, b: a[0]//cell == b[0]//cell and a[1]//cell == b[1]//cell
def near(s, diagonal=True): return [n for a in (-1, 0, 1) for b in (-1, 0, 1) if (a or b) and (diagonal or not (a and b)) and (n := (s[0]+a, s[1]+b)) in body and same(s, n)]
seen = set(); joined = 0
for s in sorted(body):
    if s in seen or not warm(p[s]): continue
    g = [s]; seen.add(s)
    for t in g:
        for n in near(t):
            if n not in seen and warm(p[n]): seen.add(n); g.append(n)
    if len(g) >= 7: continue
    steel = [p[n] for t in g for n in near(t) if not warm(p[n]) and lum(p[n]) > 34]
    if len(steel) < 3: continue
    for t in g: p[t] = min(Counter(steel), key=lambda c: abs(lum(c)-lum(p[t]))); joined += 1
for _ in range(1):  # single odd pixels join the tone most of their neighbours have
    new = {}
    for s in body:
        n = Counter(p[i] for i in near(s)); c, k = n.most_common(1)[0] if n else (None, 0)
        if n and n[p[s]] == 0 and k >= 4 and abs(lum(c)-lum(p[s])) < 60: new[s] = c
    for s, c in new.items(): p[s] = c
im.save(out); print(out, 'warm pixels joined', joined, 'single', len(new), 'colours', len(im.getcolors(9999)))
