"""python oldrooms.py <rooms folder in> <rooms folder out> : the floors of the first four rooms in the one metre slabs of the dungeon, and its ruined pillar."""
import sys, os, random, math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H, os.path.join(H, '../../pipeline')]
from PIL import Image, ImageDraw
import stone as S
from gates import gate
from room import inlay
from floors import overgrow
I, O = sys.argv[1:3]
def slabs(w, h, tint, seed, k=1.0):
    im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); W, Hh = w//16, h//16; used = set(); t = lambda c: tuple(min(255, int(a*b*k)) for a, b in zip(c, tint))
    for y in range(Hh):
        for x in range(W):
            if (x, y) in used: continue
            q = random.Random(x*7919+y*104729+seed); a = b = 1; z = q.random()
            if z < .16 and x+1 < W and (x+1, y) not in used: a = 2
            elif z < .26 and y+1 < Hh: b = 2
            used |= {(x+i, y+j) for i in range(a) for j in range(b)}; x0, y0, x1, y1 = x*16, y*16, (x+a)*16-1, (y+b)*16-1; z = q.random(); f = .18 if z < .6 else .25 if z < .8 else .11 if z < .93 else .31
            m = lambda i, e=0: t(S.mix(i, f+e)); J = t((30, 26, 43)); d.rectangle((x0, y0, x1, y1), fill=m(3)); d.line((x0, y0, x1, y0), fill=J); d.line((x0, y0, x0, y1), fill=J); d.line((x0+1, y0+1, x1-1, y0+1), fill=m(4, .06)); d.line((x0+1, y0+1, x0+1, y1-1), fill=m(3, -.06)); d.line((x0+2, y1, x1, y1), fill=m(2, -.02)); d.line((x1, y0+2, x1, y1), fill=m(2, -.02))
            if q.random() < .35: u, v = q.randrange(x0+3, x1-6), q.randrange(y0+4, y1-4); c = m(3, q.choice((.07, -.05))); d.rectangle((u, v, u+q.randrange(3, 6), v+1), fill=c)
            if q.random() < .1: d.point(((x0+1, y0+1), (x0+2, y0+1), (x0+1, y0+2)), fill=J)
            if q.random() < (.14 if min(x, y, W-1-x, Hh-1-y) < 2 else .025):
                u, v = q.randrange(x0+4, x1-3), y0+2
                for i in range(q.randrange(6, 12)): d.point((u, v+i), fill=J); u += q.choice((-1, 0, 1, 0))
    return im
V = (.95, .97, 1.2)
for n, box, tint, mark in (('Courtyard', (224, 192, 992, 640), V, (608, 414, 'sun')), ('BossHall', (192, 160, 736, 544), (1, .97, 1.1), None), ('Chapel', (192, 160, 704, 576), V, None), ('Graveyard', (192, 160, 768, 544), (.62, 1.16, .86), (480, 280, 'round', 1.1))):
    im = Image.open(f'{I}/{n}.png').convert('RGB'); f = slabs(box[2]-box[0], box[3]-box[1], tint, len(n))
    if n == 'Graveyard': f = overgrow(f, 13)
    im.paste(f.convert('RGB'), box[:2])
    if mark: inlay(im, *mark)
    if n == 'BossHall':  # the brass bell seal, drawn by the function in bosshall.py
        t = open(os.path.join(H, '../../pipeline/bosshall.py'), encoding='utf-8').read(); g = dict(math=math); exec(t[t.index('def seal'):t.index('CANDLE')], g); g['seal'](im, 464, 304, 92)
    gate(im, n); im.save(f'{O}/{n}.png')
p = Image.open(os.path.join(H, '../masonry/pillar.png')).convert('RGBA'); c = Image.new('RGBA', (44, 72)); c.paste(p, (0, 72-56)); S.regrade(c, 1).save(f'{O}/Pillar1.png')
