"""Quiet stone floors, drawn in code so that gates, edges and brightness stay exact. 16 px = 1 m."""
import math, random
from PIL import Image
from kit import rgb
THEMES = dict(chapel=dict(joint='18122a', low='241c37', mid='29203f', high='2c2343', edge='33294c', moss='26332f'),
              courtyard=dict(joint='19152a', low='241e36', mid='2a2340', high='322a4a', edge='3c3356', moss='26352f'),
              hall=dict(joint='16131f', low='211d2c', mid='282336', high='302a40', edge='3a324a', moss='33283a'),
              graveyard=dict(joint='101c20', low='18282c', mid='1d2f33', high='24383b', edge='2d4446', moss='1f3a2c'))
def floor(w, h, theme, seed, unit=(32, 16), worn=.16):
    """Courses of flagstones of 1 m high and 1 to 3 m wide. Each stone has one tone, a lit upper left edge that is
    broken up, a dark joint, and now and then a chipped corner or a crack. Large calm patches instead of even noise."""
    R = random.Random(seed); c = {k: rgb(v) for k, v in THEMES[theme].items()}; im = Image.new('RGBA', (w, h), c['joint']); px = im.load()
    spots = [(R.randrange(w), R.randrange(h), R.randrange(50, 120), R.choice((-1, 1))) for _ in range(w*h//26000)]
    def put(x, y, q):
        if 0 <= x < w and 0 <= y < h: px[x, y] = q
    y = 0
    while y < h:
        H = R.choice((16, 16, 24, 32)); x = -R.randrange(0, 32)
        while x < w:
            W = R.choice((24, 32, 32, 40, 48)); cx, cy = x+W/2, y+H/2
            m = sum(s*max(0, 1-(((cx-a)**2+(cy-b)**2)**.5)/r) for a, b, r, s in spots)+R.uniform(-.45, .45)
            tone = c['low' if m < -.3 else 'high' if m > .55 else 'mid']; lit = c['mid' if m < -.3 else 'edge' if m > .55 else 'high']
            for j in range(1, H):
                for i in range(1, W): put(x+i, y+j, tone)
            a, b = sorted((R.randrange(2, W-2), R.randrange(2, W-2)))          # broken light on the top edge
            for i in range(1, W-1):
                if not a <= i <= b or b-a > W*.7: put(x+i, y+1, lit)
            for j in range(1, R.randrange(3, H)): put(x+1, y+j, lit)
            for i, j in ((1, 1), (W-1, 1), (1, H-1), (W-1, H-1)): put(x+i, y+j, c['joint'])
            if R.random() < worn:                                                # chipped corner
                n = R.randrange(3, 6); sx = R.random() < .5
                for j in range(n):
                    for i in range(n-j): put(x+(1+i if sx else W-1-i), y+H-1-j, c['joint'])
                    put(x+(1+n-j if sx else W-1-n+j), y+H-1-j, lit)
            elif R.random() < worn*.8:                                           # crack, two steps
                X, Y = x+R.randrange(6, W-6), y+2
                while Y < y+H-2:
                    put(X, Y, c['joint']); put(X+1, Y, lit if R.random() < .5 else tone); Y += 1; X += R.choice((-1, 0, 0, 1))
            x += W
        y += H
    for _ in range(w*h//9000):                                                   # moss in the joints, mostly at the edges
        X, Y = (R.randrange(w), R.choice((R.randrange(0, 20), h-1-R.randrange(0, 20)))) if R.random() < .5 else (R.choice((R.randrange(0, 20), w-1-R.randrange(0, 20))), R.randrange(h))
        for _ in range(R.randrange(8, 30)): 
            put(X, Y, c['moss']); put(X+1, Y, c['moss']); X += R.choice((-1, 0, 1, 1)); Y += R.choice((-1, 0, 0, 1))
    return im
def overgrow(im, seed, share=.2):
    """Graveyard: earth and short grass between the slabs, mostly near the edges. Flat clusters of 3 to 6 pixels in two near tones."""
    R = random.Random(seed); w, h = im.size; px = im.load(); E, G = rgb('1a2a29'), rgb('1f332f'); IN = set(); isl = []
    while len(isl) < w*h*share/3600:
        x, y = R.randrange(w), R.randrange(h)
        if min(x, y, w-x, h-y) < 75 or R.random() < .18: isl.append((x, y, R.randrange(22, 54)))
    for a, b, r in isl:                                                    # an island is a heap of small ellipses: ragged, never straight
        for _ in range(r*2):
            t, d = R.uniform(0, 6.283), r*R.random()**.6; cx, cy = a+1.5*d*math.cos(t), b+.8*d*math.sin(t); rx, ry = R.uniform(4, 11), R.uniform(2, 5)
            for y in range(int(cy-ry), int(cy+ry)+1):
                for x in range(int(cx-rx), int(cx+rx)+1):
                    if 0 <= x < w and 0 <= y < h and ((x-cx)/rx)**2+((y-cy)/ry)**2 < 1: IN.add((x, y))
    for q in IN: px[q] = E
    todo = sorted(IN); R.shuffle(todo)
    for x, y in todo[:len(todo)//85]:                                     # leaf clusters
        for dx, dy in ((0, 0), (1, 0), (2, 0), (1, -1), (2, -1), (3, -1))[:R.randrange(3, 7)]:
            if (x+dx, y+dy) in IN: px[x+dx, y+dy] = G
    return im
