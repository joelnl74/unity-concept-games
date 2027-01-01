"""Gives figures of the package the hard pixel clusters of our own: few colours, no lone pixels, a closed dark contour, and a light rim on figures that sink into the floor.
python -I crisp.py <in.png> <out.png> <cell> <colours> [rim]"""
import sys
from PIL import Image
src, out, cell, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); rim = len(sys.argv) > 5; INK = (26, 12, 34)
im = Image.open(src).convert('RGBA'); W, H = im.size; p = im.load(); solid = lambda x, y: 0 <= x < W and 0 <= y < H and p[x, y][3]
lum = lambda c: .3*c[0]+.59*c[1]+.11*c[2]
from collections import Counter
def hard(c): f = (lum(c)-62)*.28; return tuple(max(0, min(255, int(v+f*(.6+v/300)))) for v in c[:3])  # lights lighter, darks darker
if not rim:
    for y in range(H):
        for x in range(W):
            if p[x, y][3]: p[x, y] = hard(p[x, y])+(255,)
count = Counter(p[x, y][:3] for y in range(H) for x in range(W) if p[x, y][3])
many = [c for c, k in count.items() for _ in range(max(1, int(k**.5)))]  # rare accents count too
strip = Image.new('RGB', (len(many), 1)); strip.putdata(many); pal = strip.quantize(n, Image.Quantize.MEDIANCUT, kmeans=12).convert('RGB'); few = {pal.getpixel((i, 0)) for i in range(len(many))}
glow = [c for c in count if c[0] > 185 and c[1] < 150 and c[2] < 75 and c[0]-c[1] > 80]  # embers in a crack stay orange
if glow: few.add(max(glow, key=count.get))
best = {c: min(few, key=lambda f: 2*(f[0]-c[0])**2+4*(f[1]-c[1])**2+3*(f[2]-c[2])**2) for c in count}
for y in range(H):
    for x in range(W):
        if p[x, y][3]: p[x, y] = best[p[x, y][:3]]+(255,)
for turn in range(2):  # a pixel that agrees with none of its neighbours joins the commonest one, unless it is a highlight, an eye or a line
    q = im.copy().load()
    for y in range(H):
        for x in range(W):
            if not solid(x, y): continue
            near = [q[x+a, y+b][:3] for a in (-1, 0, 1) for b in (-1, 0, 1) if (a or b) and 0 <= x+a < W and 0 <= y+b < H and q[x+a, y+b][3]]; c = q[x, y][:3]
            if near and c not in near:
                most = max(set(near), key=near.count)
                if abs(lum(most)-lum(c)) < 42: p[x, y] = most+(255,)
if not rim:  # lone warm specks on steel take the steel tone of the same brightness
    warm = lambda c: c[0]-c[2] > 38 and lum(c) > 45; cold = [c for c in few if not warm(c)]; seen = set()
    for y in range(H):
        for x in range(W):
            if (x, y) in seen or not solid(x, y) or not warm(p[x, y]): continue
            group = [(x, y)]; seen.add((x, y))
            for u, v in group:
                for a in (-1, 0, 1):
                    for b in (-1, 0, 1):
                        t = (u+a, v+b)
                        if t not in seen and solid(*t) and warm(p[t]): seen.add(t); group.append(t)
            if len(group) < 5:
                for t in group: l = lum(p[t]); p[t] = min(cold, key=lambda c: abs(lum(c)-l))+(255,)
edge = {(x, y) for y in range(H) for x in range(W) if solid(x, y) and any(not (0 <= x+a < W and 0 <= y+b < H) or (x+a)//cell != x//cell or (y+b)//cell != y//cell or not p[x+a, y+b][3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))}
for x, y in edge:
    if lum(p[x, y]) < 70: p[x, y] = INK+(255,)
if rim:
    for x, y in [(x, y) for y in range(H) for x in range(W) if solid(x, y) and (x, y) not in edge]:
        c = p[x, y]
        if ((x-1, y) in edge or (x, y-1) in edge) and 18 < lum(c) < 95 and c[:3] != INK: p[x, y] = tuple(min(255, int(v*1.45+k)) for v, k in zip(c, (22, 12, 20)))+(255,)
im.save(out); print(out, len(im.getcolors(9999)), 'colours')
