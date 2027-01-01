"""python columns.py : draws the abbey pier (whole and ruined) into masonry/, in the common stone. Light from the upper left."""
import os, random
from PIL import Image, ImageDraw
import stone as S
M = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'masonry'); C = S.RAMP; W, H = 38, 80
def shaft(d, x0, x1, y0, y1, tones):
    for i, x in enumerate(range(x0, x1+1)): d.line((x, y0, x, y1), fill=C[tones[i]])
def slab(d, x0, y0, x1, y1, t):
    """moulded stone ring: outline, lit top, shaded right and underside"""
    d.rectangle((x0, y0, x1, y1), fill=C[0]); d.rectangle((x0+1, y0+1, x1-1, y1-1), fill=C[t]); d.line((x0+1, y0+1, x1-1, y0+1), fill=C[t+3]); d.line((x0+1, y0+1, x0+1, y1-1), fill=C[t+2]); d.rectangle((x1-5, y0+2, x1-1, y1-1), fill=C[t-1]); d.line((x0+1, y1-1, x1-1, y1-1), fill=C[t-2])
def ivy(d, x, y, n, q):
    L = ('#18211c', '#263626', '#364a2c', '#52623a')
    for i in range(n):
        r = 2 if i < n*.6 else 1; d.rectangle((x-r, y-2, x+r, y), fill=L[0]); d.rectangle((x-r+1, y-2, x+r-1, y-1), fill=L[1]); d.point((x-r+1, y-1), fill=L[2]); d.point((x+q.randrange(-1, 2), y-2), fill=L[3]); y -= 3; x += q.choice((-1, 0, 0, 1))
def pier(seed):
    im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im); q = random.Random(seed)
    d.rectangle((4, 12, 33, 66), fill=C[0])
    shaft(d, 5, 11, 12, 66, (6, 8, 7, 6, 5, 4, 2)); shaft(d, 26, 32, 12, 66, (4, 6, 5, 4, 3, 3, 2)); shaft(d, 12, 25, 12, 66, (1, 6, 8, 9, 8, 7, 7, 6, 6, 5, 5, 4, 3, 1))
    for y in (27, 51):  # joints of the drums
        d.line((13, y, 24, y), fill=C[2]); d.line((14, y+1, 20, y+1), fill=C[9]); d.line((5, y-5, 11, y-5), fill=C[3]); d.line((26, y-5, 32, y-5), fill=C[2])
    for a, b, c, e in ((16, 22, 18, 23), (20, 45, 22, 46), (15, 56, 16, 58), (7, 31, 8, 32), (28, 57, 29, 58)): d.rectangle((a, b, c, e), fill=C[5])
    d.line((21, 29, 21, 31), fill=C[3]); d.line((20, 32, 20, 34), fill=C[3])
    slab(d, 3, 37, 34, 42, 5)                                                              # ring in the middle
    slab(d, 3, 62, 34, 68, 5); slab(d, 1, 67, 36, 79, 5); d.line((18, 70, 18, 77), fill=C[3]); d.line((19, 70, 19, 77), fill=C[7]); d.rectangle((6, 73, 9, 74), fill=C[4])   # base
    d.polygon(((4, 17), (33, 17), (36, 8), (1, 8)), fill=C[5], outline=C[0])                # capital with pointed leaves
    for x, t in ((3, 7), (10, 8), (17, 8), (24, 6), (30, 5)): d.polygon(((x, 9), (x+5, 9), (x+2, 16)), fill=C[t]); d.line((x+2, 10, x+2, 14), fill=C[t-3])
    d.line((5, 17, 32, 17), fill=C[1]); slab(d, 0, 0, 37, 9, 5); d.line((12, 2, 12, 7), fill=C[3]); d.line((26, 2, 26, 7), fill=C[3]); d.rectangle((5, 4, 8, 5), fill=C[7])
    return im, d, q
im, d, q = pier(3); ivy(d, 6, 78, 7, q); ivy(d, 31, 79, 4, q); im.save(f'{M}/column.png')
im, d, q = pier(4); p = im.load(); top = {}
y = 33
for x in range(W):  # broken off in steps, lower on the right
    if x % 4 == 0: y = 27+int(max(0, x-9)*1.05)+q.choice((-2, 0, 1, 2))
    top[x] = y
for x in range(W):
    for v in range(0, top[x]): p[x, v] = (0, 0, 0, 0)
    for v, c in ((0, 0), (1, 9 if x < 22 else 7), (2, 7 if x < 22 else 5), (3, 6 if x < 22 else 4)):
        if 4 < x < 33: p[x, top[x]+v] = S.RGB[c]+(255,)
    if 4 < x < 33 and x+1 < W and abs(top.get(x+1, y)-top[x]) > 1: p[x, max(top[x], top[x+1])] = S.RGB[1]+(255,)
n = Image.new('RGBA', (44, 56)); n.paste(im.crop((0, H-56, W, H)), (3, 0), im.crop((0, H-56, W, H))); d = ImageDraw.Draw(n)
for x, y, w, h in ((0, 48, 9, 8), (33, 50, 10, 6), (28, 45, 8, 7)): d.rectangle((x+1, y, x+w-2, y+h-1), fill=C[0]); d.rectangle((x, y+1, x+w-1, y+h-2), fill=C[0]); d.rectangle((x+1, y+1, x+w-2, y+h-2), fill=C[6]); d.line((x+1, y+1, x+w-3, y+1), fill=C[9]); d.line((x+2, y+h-2, x+w-2, y+h-2), fill=C[4]); d.line((x+w-2, y+2, x+w-2, y+h-2), fill=C[4])
ivy(d, 33, 47, 9, q); n.save(f'{M}/pillar.png')
