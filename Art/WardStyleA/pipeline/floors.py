"""Quiet stone floors, drawn in code so that gates, edges and brightness stay exact. 16 px = 1 m."""
import random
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
def overgrow(im, seed, share=.26):
    """Graveyard: earth and short grass come up between the slabs in large soft islands. Quiet: three near tones."""
    R = random.Random(seed); w, h = im.size; px = im.load(); E, G, B = rgb('182625'), rgb('1f322e'), rgb('2a433a')
    isl = [(R.randrange(w), R.randrange(h), R.randrange(26, 70)) for _ in range(round(w*h*share/5200))]
    fuzz = {(i, j): R.uniform(-.22, .22) for i in range(w//6+2) for j in range(h//6+2)}; IN = set()
    for y in range(h):
        for x in range(w):
            m = max(1-(((x-a)/1.5)**2+(y-b)**2)**.5/r for a, b, r in isl)+fuzz[x//6, y//6]*.5+fuzz[(x+3)//6, (y+3)//6]*.5
            joint = sum(px[x, y][:3]) < 80
            if m > .30 or (joint and m > .05): IN.add((x, y))
    for q in IN: px[q] = E
    for x, y in IN:
        if (x, y-1) not in IN and R.random() < .6: px[x, y] = rgb('101c20')
    todo = sorted(IN); R.shuffle(todo)
    for x, y in todo[:len(todo)//26]:                                     # tufts: 2 to 4 blades of 2 to 3 pixels
        for i in range(R.randrange(2, 5)):
            t = R.randrange(2, 4)
            for j in range(t):
                q = (x+i*2+(j == t-1)*R.choice((0, 1)), y-j)
                if 0 <= q[0] < w and 0 <= q[1] < h: px[q] = B if j == t-1 and R.random() < .5 else G
    return im
