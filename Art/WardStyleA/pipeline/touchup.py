"""python touchup.py <rooms in> <rooms out> : small repairs after the room scripts, each one named by a reviewer. Left side first, then mirrored."""
import sys; from room import *
INK = (26, 14, 34)
C = dict(f=(255, 226, 140), F=(240, 156, 64), w=(222, 206, 178), W=(160, 138, 124), g=(44, 34, 46), G=(104, 92, 98), h=(146, 134, 138), o=INK)
def draw(im, rows, x, y):
    for j, r in enumerate(rows):
        for i, c in enumerate(r):
            if c in C: im.putpixel((x+i, y+j), C[c])
CANDLES = ["......f......", "......F......", ".f....w....f.", ".F...owWo..F.", "owWo.owWo.owo", "owWo.owWo.oWo", "owWooowWoooWo", "oghhhhhhhhhgo", ".ooooooooooo."]
BOWL = [".....f.....f.....", "..f..F..f..F..f..", "..F..w..F..w..F..", "..w..w..w..w..w..", "..wW.wW.wW.wW.wW.", ".owWowWowWowWowWo", "ohhhhhhhhhhhhhhho", "oGGGGGGGGGGGGGGgo", ".oGhGGhGGhGGhGgo.", "..ogGGGGGGGGGgo..", "...ooggggggoo....", ".....oGGGgo......", "....oGGGGGgo....."]
def mirror(im, box):
    a, b, c, d = box; im.paste(im.crop(box).transpose(Image.FLIP_LEFT_RIGHT), (im.width-c, b))
warm = lambda c, lo=.02, hi=.17: lo < c[0] < hi
def courtyard(im):
    W = 1216; tex = im.crop((184, 516, 223, 604)); k = im.crop((184, 516, 223, 592))
    im.paste(tex, (184, 129)); im.paste(k, (184, 217)); im.paste(im.crop((184, 514, 225, 523)), (184, 501))
    for x in (305, 351): each(im, (x, 138, x+7, 186), lambda x, y, p, c: hls(.05, .2, .22) if warm(c) and p[0] > 90 else None)
    for x in (320, 442): each(im, (x, 166, x+32, 176), lambda x, y, p, c: (206, 186, 156) if p[0] > 200 and y > 167 else None)
    for x in range(160, 1056):                                                    # back row of houses: walls reach down to what stands before them
        wall = im.getpixel((x, 38)); sky = lambda q: lum(q) < 24
        if lum(wall) < 23 or x in range(300, 354) and lum(wall) < 24: continue
        for y in range(40, 100):
            q = im.getpixel((x, y))
            if y > 44 and not sky(q): break
            if lum(q) < 34: im.putpixel((x, y), tuple(int(v*max(.72, 1-(y-40)*.03)) for v in wall))
    each(im, (355, 44, 516, 100), lambda x, y, p, c: im.getpixel((x-14 if x < 440 else x+14, y)) if p[0] > p[2]*.95 and lum(p) < 34 and 424 < x < 456 else None)
    dark = im.crop((578, 72, 589, 88))                                            # unlit windows in the bare rear walls
    for x in (392, 424, 492): im.paste(dark.point(lambda v: int(v*.85)), (x, 46))
    for y in range(36, 46):                                                       # no dither on the houses
        for x in range(170, 516):
            p = im.getpixel((x, y))
            if lum(p) < 34 and p[2] > p[0] and im.getpixel((x, 37))[2] > 30: im.putpixel((x, y), tuple(int(v*(.95 if y < 41 else .88)) for v in im.getpixel((x, 37))))
    for y in range(88, 100):
        for x in range(526, 608):
            p = im.getpixel((x, y))
            if p[2] > p[0]*1.1 and lum(p) < 46: im.putpixel((x, y), (33, 35, 56) if y < 91 else (29, 31, 50) if y < 94 else (26, 27, 45) if y < 97 else (23, 23, 40))
    each(im, (858, 686, 904, 768), lambda x, y, p, c: hls(.47, c[1]*.85, .22) if (.6 < c[0] or c[0] < .1) and c[2] > .05 and (y > 704 or c[1] < .2) else None)
    mirror(im, (355, 36, 608, 100))
    for b in ((184, 127, 225, 292), (184, 498, 225, 524), (300, 136, 480, 192)): mirror(im, b)
def graveyard(im):
    lit, mid, back = (132, 168, 156), (78, 110, 106), (44, 68, 68)
    for y0, y1 in ((139, 228), (436, 531)):
        for y in range(y0, y1):
            r = (y-y0) % 8; row = {0: '.mlm.', 1: 'm.o.m', 2: 'l.o.m', 3: 'l.o.m', 4: '.mmm.', 5: '..l..', 6: '..l..', 7: '..m..'}[r]
            for i, c in enumerate(row): im.putpixel((180+i, y), {'m': mid, 'l': lit, 'o': (20, 32, 36), '.': back}[c])
    for x in range(100, 192):
        for y in list(range(225, 231))+list(range(432, 438)):
            if lum(im.getpixel((x, y))) < 16: im.putpixel((x, y), im.getpixel((x, 221 if y < 300 else 441)) if x < 176 else (24, 38, 42))
    for y in range(225, 438):
        for x in range(101, 108):
            if lum(im.getpixel((x, y))) < 16 and not 312 <= y < 392: im.putpixel((x, y), im.getpixel((98, y)))
    fill(im, (104, 310, 150, 393), 'graveyard', 31, .45, 16)
    each(im, (436, 540, 460, 572), lambda x, y, p, c: [v*.62 for v in p] if warm(c, .04, .2) and 70 < p[0] < 205 else None)
    for x in range(324, 394):                                                     # ground behind the breach, no leftover strip
        for y in range(545, 548):
            if lum(im.getpixel((x, y))) > 30 and not (x < 334 and y > 544): im.putpixel((x, y), im.getpixel((x, 543)) if y == 545 else (24, 38, 42))
    for b in ((176, 136, 192, 232), (176, 432, 192, 534), (98, 222, 192, 440), (326, 540, 462, 574)): mirror(im, b)
def chapel(im):
    stone = lambda x, y, p, c: hls(.78, .15+.03*((x*7+y*3) % 5 == 0), .16) if warm(c, 0, .2) and (p[0] > 78 or c[2] > .3) else None
    base, shaft = im.crop((160, 144, 185, 160)), im.crop((165, 130, 181, 144))          # a clean column foot replaces the smeared candle heap
    for cx, wide in ((110, 25), (211, 25), (260, 25), (344, 16), (396, 25)):
        im.paste(shaft.crop((0, 0, min(16, wide-5), 14)), (cx-7, 130)); im.paste(base.crop((0, 0, wide, 16)), (cx-12, 144)); draw(im, CANDLES, cx-6-(wide < 20)*3, 151)
    for x in range(100, 121): im.putpixel((x, 160), im.getpixel((x+62, 160))); im.putpixel((x, 161), im.getpixel((x+62, 161)))
    for a, b in (((156, 70, 172, 168), 0), ((244, 70, 252, 80), 0), ((328, 70, 336, 80), 0), ((120, 136, 130, 142), 0)): each(im, a, lambda x, y, p, c: hls(.77, min(c[1], .3), .14) if .42 < c[0] < .62 and c[2] > .15 else None)
    for x in range(263, 294): im.putpixel((x, 71), (150, 104, 62)); im.putpixel((x, 72), (94, 62, 48))
    for x in (262, 294): im.putpixel((x, 71), (214, 168, 92)); im.putpixel((x, 72), (150, 104, 62))
    for a in ((203, 110, 212, 131), (286, 108, 300, 131)):                         # lamp light as brown blocks: plain column again
        for y in range(a[1], a[3]):
            for x in range(a[0], a[2]):
                p = im.getpixel((x, y))
                if p[0] > p[2]*1.15: im.putpixel((x, y), im.getpixel((x, 104)))
    for a in ((122, 88, 127, 116), (560, 72, 567, 82), (644, 72, 657, 82)): each(im, a, lambda x, y, p, c: hls(.8, min(c[1], .36), .15) if .25 < c[0] < .72 and c[2] > .28 else None)
    for a in ((376, 105, 390, 132), (404, 100, 420, 132)): each(im, a, lambda x, y, p, c: hls(.8, min(.34, c[1]*.62), .15) if warm(c, .01, .14) and 70 < p[0] < 196 and p[2] > 40 and p[0] > p[2]*1.25 and not 388 < x < 404 else None)
    for b in ((376, 105, 392, 132), (404, 100, 420, 132), (110, 480, 160, 512), (100, 622, 385, 682)): mirror(im, b)
    fill(im, (80, 294, 184, 334), 'chapel', 5, .6, 26); mirror(im, (80, 290, 192, 336))
    for b in ((90, 136, 448, 166), (116, 66, 340, 136)): 
        glass = im.crop((b[0], b[1], b[2], b[3])); mirror(im, b) if b[1] > 130 else None
    for a in ((263, 70, 296, 74),): mirror(im, a)
    for b in ((156, 70, 172, 136), (203, 110, 212, 131), (286, 108, 300, 131)): mirror(im, b)
    for q in ((560, 72, 567, 82), (644, 72, 657, 82)): each(im, q, lambda x, y, p, c: hls(.8, min(c[1], .36), .15) if .25 < c[0] < .72 and c[2] > .28 else None)
def bosshall(im):
    im.paste(im.crop((206, 544, 232, 572)), (251, 544)); draw(im, BOWL, 256, 545)
    each(im, (100, 224, 192, 276), lambda x, y, p, c: hls(.68, c[1]*.78, .13) if c[1] > .09 else None)
    for y in range(214, 282):                                                     # no dark frame around the gate tower
        for x in range(96, 190):
            p = im.getpixel((x, y))
            if (100 <= x < 105 and 221 < y < 280 or x < 179 and 222 < y < 228) and lum(p) < 27: im.putpixel((x, y), im.getpixel((94, y)) if x < 105 else im.getpixel((x, 213)))
    for x in range(430, 444):
        for y in range(661, 666): im.putpixel((x, y), im.getpixel((x, 667)))
    for y in range(558, 563):                                                     # iron bracket under the fire bowl, and its contact line
        for x in range(262, 268): im.putpixel((x, y), (104, 100, 118) if x == 262 else (66, 62, 80) if x < 266 else (40, 36, 52))
    for x in range(260, 270): im.putpixel((x, 563), (20, 16, 28))
    old = im.copy()
    for x in range(183, 410):                                                     # cloud edges behind the arches curve and run on from arch to arch
        for y in range(586, 631):
            p = old.getpixel((x, y)); d = round(3*math.sin(x/11)+2*math.sin(x/5+1)); q = old.getpixel((x, max(586, min(629, y+d))))
            if all(v[2] > v[0]*1.5 and v[2] > 38 for v in (p, q)): im.putpixel((x, y), q)
    for x in range(488, 502):
        for y in range(659, 666): im.putpixel((x, y), im.getpixel((x, 667)))
    each(im, (192, 160, 736, 544), lambda x, y, p, c: hls(.72, c[1], .13) if p[0] > p[2] and (x-464)**2+(y-304)**2 > 102**2 else None)
    mirror(im, (183, 583, 410, 631))
    for y in range(103, 107): im.paste(im.crop((417, 101, 436, 102)), (417, y))
    for x in range(459, 470):
        for y in range(133, 139):
            if (x-464)**2/22+(y-134)**2/14 < 1: im.putpixel((x, y), (214, 168, 84) if x < 464 and y < 136 else (150, 100, 56))
    for b in ((250, 543, 278, 573), (94, 212, 192, 284), (416, 101, 437, 108)): mirror(im, b)
if __name__ == '__main__':
    for n, fn in (('Courtyard', courtyard), ('Graveyard', graveyard), ('Chapel', chapel), ('BossHall', bosshall)):
        im = Image.open(f'{sys.argv[1]}/{n}.png').convert('RGB'); fn(im); im.save(f'{sys.argv[2]}/{n}.png')
