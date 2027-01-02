"""Earth spikes: a low ring around an open middle, so the one who stands there stays visible. ImpactEarth1 to 3, 8 frames each, in three variants ('', b, c).
The stone is dark by itself: no tint in the game.
python spikes.py <out folder>; then run crumble.py over each strip for frames 5 and 6."""
import sys, math, random
from PIL import Image, ImageDraw
INK = '#1a0c22'; LIGHT, MID, DARK, DEEP = '#968a90', '#6e6672', '#4a4456', '#332c40'; MOSS, MOSS2, MOSS3 = '#5a7838', '#3e5a30', '#2c4424'
def spike(d, x, y, w, h, lean, moss, q):
    if h < 3: d.ellipse((x-w*.5, y-2, x+w*.5, y+1), fill=DEEP, outline=INK); return
    tip = (x+lean, y-h); l, r = (x-w*.5, y-1), (x+w*.5, y-1); b = (x+w*.08, y+2); k = q.uniform(.45, .6); el = (x-w*.36+lean*(1-k)*.4, y-h*k*.8); er = (x+w*.34+lean*(1-k)*.5, y-h*k*.62); ridge = (x+w*.02+lean*.4, y-h*.45)
    body = [l, el, tip, er, r, b]; d.line(body+[l], fill=INK, width=3); d.polygon(body, fill=MID); d.polygon([tip, er, r, b, ridge], fill=DARK); d.polygon([tip, ridge, (x-w*.1+lean*.5, y-h*.5), el], fill=LIGHT); d.line([ridge, b], fill=DEEP)
    if moss: d.polygon([el, ridge, (ridge[0]-1, ridge[1]+h*.22), (el[0]+w*.14, el[1]+h*.12), (el[0], el[1]+h*.26)], fill=MOSS); d.polygon([ridge, er, (er[0], er[1]+h*.16), (ridge[0]+w*.12, ridge[1]+h*.1), (ridge[0], ridge[1]+h*.2)], fill=MOSS2)
def strip(W, H, rings, top, seed):
    q = random.Random(seed); S = []; cx, cy = W/2, H*.6; rx, ry = W*.5-7, H*.4-5
    for r, k, size in rings:
        for i in range(k):
            a = math.tau*(i+q.uniform(-.22, .22))/k+r*3; c, s = math.cos(a), math.sin(a); S.append((cx+rx*r*c, cy+ry*r*s, size*q.uniform(.85, 1.2), top*size/rings[0][2]*q.uniform(.72, 1.05)*(1 if s < .3 else .78), c*3.5*size/10, q.random() < .55, q.uniform(0, .25)))
    S.sort(key=lambda e: e[1]); bits = [(q.uniform(0, math.tau), q.uniform(.3, 1), q.uniform(5, 16), q.choice((1, 2, 2, 3))) for _ in range(W//5)]; o = Image.new('RGBA', (W*8, H))
    for f in range(8):
        im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im)
        if f < 5:
            for x, y, w, h, lean, moss, late in S: spike(d, x, y, w, h*max(.1, min(1, (.35, .8, 1.12, 1, 1)[f]-late*(f < 2))), lean, moss and f > 0, random.Random(int(x*y)))
        for a, r, h, z in bits:
            g = (f+1)/8*1.15-.1
            if not 0 < g < 1: continue
            x = int(cx+rx*r*math.cos(a)*(.5+.5*g)); y = int(cy+ry*r*math.sin(a)*(.5+.5*g)-h*4*g*(1-g)); d.rectangle((x-1, y-1, x+z, y+z), fill=INK); d.rectangle((x, y, x+z-1, y+z-1), fill=MID); d.line((x, y, x+z-1, y), fill=LIGHT)
        o.paste(im, (f*W, 0))
    return o
if __name__ == '__main__':
    for n, W, H, rings, top in ((1, 48, 48, ((.8, 7, 9),), 15), (2, 80, 72, ((.84, 10, 11), (.5, 4, 7)), 20), (3, 128, 112, ((.88, 14, 13), (.62, 8, 9)), 25)): [strip(W, H, rings, top, seed+n).save(f'{sys.argv[1]}/ImpactEarth{n}{mark}.png') for mark, seed in (('', 90), ('b', 190), ('c', 290))]
