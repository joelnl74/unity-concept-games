"""Gives the small hooded figures a light upper edge, so that two of them beside each other stay two. python -I rim.py <in> <out> <cell>"""
import sys
from PIL import Image
im = Image.open(sys.argv[1]).convert('RGBA'); n = int(sys.argv[3]); p = im.load(); old = im.copy().load(); W, H = im.size
dark = lambda c: c[3] and max(c[:3]) < 56
cloth = lambda c: c[3] and not dark(c) and c[0] > c[1]*1.5 and c[2] > c[1]*1.05
def out(x, y): return not (0 <= x < W and 0 <= y < H) or not old[x, y][3]
for y in range(H):
    for x in range(W):
        if not cloth(old[x, y]): continue
        for a, b, c in ((0, -1, (196, 128, 148)), (-1, 0, (150, 78, 104))):  # an outline pixel in between, then air
            u, v = x+a, y+b
            if u//n == x//n and v//n == y//n and u >= 0 and v >= 0 and (out(u, v) or dark(old[u, v]) and out(u+a, v+b)): p[x, y] = c+(255,); break
im.save(sys.argv[2])
