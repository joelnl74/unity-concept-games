"""python bosshall.py <folder with bt.png, bl.png> out.png : the boss hall, 928 x 704, floor x 192..736, y 160..544."""
import sys, math; from room import *
S = sys.argv[1]; L = halves(Image.open(f'{S}/bt.png'), Image.open(f'{S}/bl.png'), (928, 704), at=192, seam=300)
each(L, (100, 40, 464, 620), no_red); each(L, (168, 544, 410, 568), lambda x, y, p, c: [v*.78 for v in p] if p[0] < 190 else None)
each(L, (104, 228, 192, 272), lambda x, y, p, c: [v*.72 for v in p]); dim(L, (104, 390, 192, 434), .8)
im = mirrored(L); lay(im, (192, 160, 736, 544), 'hall', 11)
def seal(im, cx, cy, r, ink=(70, 56, 52), lit=(84, 68, 58)):
    """The bell seal in the floor: dull brass lines, one pixel, no brighter than the brightest slab edge."""
    px = im.load()
    def ring(R):
        for a in range(0, 3600): x, y = round(cx+R*math.cos(a/1800*math.pi)), round(cy+R*math.sin(a/1800*math.pi)); px[x, y] = lit if 1900 < a < 3000 else ink
    for R in (r, r-7, r*.42): ring(R)
    pts = [(cx+(r-8)*math.cos(math.pi*(k/4-.5)), cy+(r-8)*math.sin(math.pi*(k/4-.5))) for k in range(8)]
    for k in range(8):
        (a, b), (c, d) = pts[k], pts[(k+3) % 8]
        for t in range(400): x, y = round(a+(c-a)*t/400), round(b+(d-b)*t/400); px[x, y] = ink if (x-cx)**2+(y-cy)**2 > (r*.42)**2 else px[x, y]
    bell = ["....1....", "...111...", "..11111..", "..11111..", "..11111..", ".1111111.", ".1111111.", "111111111", "....1...."]
    for j, row in enumerate(bell):
        for i, ch in enumerate(row):
            if ch == '1': px[cx-9+i*2, cy-9+j*2] = px[cx-8+i*2, cy-9+j*2] = px[cx-9+i*2, cy-8+j*2] = px[cx-8+i*2, cy-8+j*2] = ink
seal(im, 464, 352-48, 92); im.save(sys.argv[2])
