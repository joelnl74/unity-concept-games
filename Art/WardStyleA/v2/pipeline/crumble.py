"""Earth spikes break into pieces that drop, instead of being pressed flat. Replaces frames 5 and 6 of a strip of 8.
python crumble.py <strip before> <strip after>"""
import sys, random
from PIL import Image
INK = (26, 12, 34, 255); im = Image.open(sys.argv[1]).convert('RGBA'); W = im.width//8; H = im.height; src = im.crop((3*W, 0, 4*W, H)); s = src.load(); q = random.Random(W)
size = 6 if W < 60 else 8; seeds = [(x+q.uniform(-.4, .4)*size, y+q.uniform(-.4, .4)*size) for y in range(0, H+size, size) for x in range(0, W+size, size)]; cells = {}
for y in range(H):
    for x in range(W):
        if s[x, y][3]: cells.setdefault(min(range(len(seeds)), key=lambda i: (seeds[i][0]-x)**2+(seeds[i][1]-y)**2), []).append((x, y))
box = src.getbbox(); base = {}
for x in range(W):  # the lowest stone of each column is where its pieces land
    c = [y for y in range(H) if s[x, y][3]]; base[x] = max(c) if c else 0
def draw(stage):
    o = Image.new('RGBA', (W, H)); p = o.load(); r = random.Random(7+stage)
    for i, c in sorted(cells.items(), key=lambda t: seeds[t[0]][1]):
        cx = sum(x for x, y in c)/len(c); cy = sum(y for x, y in c)/len(c); high = (box[3]-cy)/(box[3]-box[1]); ground = max(base[x] for x, y in c)-cy
        if len(c) < 5 or r.random() < (high*.95 if stage == 1 else .35+high*.7): continue
        drop = int(min(ground*.55, 2+high*12) if stage == 1 else min(ground*.85, 3+high*16)); side = round((cx-W/2)*(.05 if stage == 1 else .11)+r.uniform(-1, 1)); side = max(1-min(x for x, y in c), min(W-2-max(x for x, y in c), side)); body = {(x+side, y+drop) for x, y in c}
        if stage == 2: body = {(x, y) for x, y in body if (x-side+y-drop-cx-cy) < size*.55 and y > cy+drop-size*.45}
        for x, y in body:
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if (x+a, y+b) not in body and 0 <= x+a < W and 0 <= y+b < H: p[x+a, y+b] = INK
        for x, y in body:
            if 0 <= x < W and 0 <= y < H:
                k = s[x-side, y-drop]; p[x, y] = k if sum(k[:3]) > 110 else tuple(int(v*.5+w) for v, w in zip(k[:3], (48, 40, 44)))+(255,)
    return o
for f, stage in ((4, 1), (5, 2)): im.paste(draw(stage), (f*W, 0))
im.save(sys.argv[2])
